using Common;
using ProjectMage.character;
using ProjectMage.gamestate;
using ProjectMage.particles;
using ProjectMage.player;
using SaS2Explorer.UI;
using SaS2Explorer.Utility;
using Color = Common.Color;
using Keys = Common.Keys;
using Vector2 = Common.Vector2;

namespace SaS2Explorer.Inspectors
{
    /// <summary>Mouse inspect mode selector.</summary>
    public enum MouseInspectMode
    {
        World,
        Entities
    }

    /// <summary>
    /// Inspects objects under the mouse cursor in the game world. The game is
    /// 2D MonoGame, so "world" and "entities" both hit-test against characters
    /// and particles. Left click selects, Escape cancels.
    /// </summary>
    public class MouseInspector : PanelBase
    {
        public static MouseInspector Instance { get; private set; }

        public static bool Inspecting { get; set; }
        public static MouseInspectMode Mode { get; set; }

        private Text inspectorLabelTitle;
        private Text objNameLabel;
        private Text objPathLabel;
        private Text mousePosLabel;

        private object lastHit;
        private float timeOfLastCheck;

        public MouseInspector() : base()
        {
            Instance = this;
        }

        public static void OnDropdownSelect(int index)
        {
            switch (index)
            {
                case 0: return;
                case 1: Instance.StartInspect(MouseInspectMode.Entities); break;
                case 2: Instance.StartInspect(MouseInspectMode.World); break;
            }
        }

        public void StartInspect(MouseInspectMode mode)
        {
            Mode = mode;
            Inspecting = true;

            UIManager.SetExplorerActive(true);
            UIManager.SelectTab(4); // Mouse Inspect panel index
            SetActive(true);

            ClearHitData();
        }

        internal void ClearHitData()
        {
            lastHit = null;
            if (objNameLabel != null)
            {
                objNameLabel.text = "No hits...";
                objPathLabel.text = "";
            }
        }

        public void StopInspect()
        {
            ClearHitData();
            Inspecting = false;
            // Keep the panel visible so the user can restart; only the
            // inspecting state ends.
        }

        public bool TryUpdate()
        {
            if (Inspecting)
                UpdateInspect();

            return Inspecting;
        }

        private void UpdateInspect()
        {
            var ks = ProjectMage.gamestate.GlobalInputMgr.ks;

            if (ks.IsKeyDown(Keys.Escape))
            {
                StopInspect();
                return;
            }

            var mouse = ProjectMage.config.MouseMgr.mLoc;
            if (mousePosLabel != null)
                mousePosLabel.text = $"<color=grey>Mouse Position:</color> ({mouse.X}, {mouse.Y})";

            if (ProjectMage.config.MouseMgr.isLeftClick)
            {
                object hit = HitTest(mouse);
                if (hit != null)
                {
                    InspectorManager.Inspect(hit);
                    StopInspect();
                }
                return;
            }

            // Throttle the hit test to a few times per second
            timeOfLastCheck += 0.016f;
            if (timeOfLastCheck < 0.1f)
                return;
            timeOfLastCheck = 0f;

            object hover = HitTest(mouse);
            if (hover != null && hover != lastHit)
            {
                lastHit = hover;
                SetHitLabels(hover);
            }
            else if (hover == null && lastHit != null)
            {
                lastHit = null;
                if (objNameLabel != null)
                {
                    objNameLabel.text = "No hits...";
                    objPathLabel.text = "";
                }
            }
        }

        private void SetHitLabels(object hit)
        {
            if (objNameLabel == null) return;

            if (hit is Character c)
            {
                var typeName = c.monsterIdx > -1 ? "Monster" : "Character";
                var idx = c.ID >= 0 ? c.ID : -1;
                objNameLabel.text = $"{typeName} (id {idx})";
                objPathLabel.text = $"loc: ({c.loc.X:0}, {c.loc.Y:0})  hp: {c.hp:0}  state: {c.state}";
            }
            else
            {
                objNameLabel.text = SignatureHighlighter.Parse(hit.GetActualType(), false);
                objPathLabel.text = hit.ToString();
            }
        }

        /// <summary>
        /// Finds the character or particle closest to the mouse position
        /// (within a tolerance radius).
        /// </summary>
        private object HitTest(Vector2 mouseScreenPos)
        {
            if (GameSessionMgr.gameSession == null)
                return null;

            // The game renders in a virtual 1080p space; mouse is in window pixels.
            // ScrollManager.GetScreenLoc returns virtual coords, so scale to window.
            float scale = FrameworkImpl.GraphicsDevice.Viewport.Height / ScrollManager.screenSize.Y;

            if (!SplitView.TryGet(out var halfScroll))
                return HitTestWorld(mouseScreenPos, scale);

            // SaS2SplitScreen renders each player full size and shows the middle of that render in their half.
            var halfWidth = ScrollManager.screenSize.X / 2f;
            var half = mouseScreenPos.X >= halfWidth * scale ? 1 : 0;
            mouseScreenPos.X += (halfWidth / 2f - half * halfWidth) * scale;

            var saved = ScrollManager.scroll;
            ScrollManager.scroll = halfScroll(half);
            ScrollManager.UpdateCannedValues();
            try
            {
                return HitTestWorld(mouseScreenPos, scale);
            }
            finally
            {
                ScrollManager.scroll = saved;
                ScrollManager.UpdateCannedValues();
            }
        }

        private object HitTestWorld(Vector2 mouseScreenPos, float scale)
        {
            float bestDist = 90000f;
            object best = null;

            // Characters
            var chars = CharMgr.character;
            if (chars != null)
            {
                foreach (var c in chars)
                {
                    if (c == null || !c.exists) continue;

                    try
                    {
                        var screenLoc = ScrollManager.GetScreenLoc(c.loc, 0) * scale;
                        float dx = screenLoc.X - mouseScreenPos.X;
                        float dy = screenLoc.Y - mouseScreenPos.Y;
                        float dist = dx * dx + dy * dy;
                        if (dist < bestDist && dist < 14400f) // 120px radius
                        {
                            bestDist = dist;
                            best = c;
                        }
                    }
                    catch
                    {
                        // skip
                    }
                }
            }

            // Particles (coarse: only check a subset via particleList positions)
            var lists = ParticleManager.particleList;
            if (lists != null)
            {
                foreach (var list in lists)
                {
                    if (list == null) continue;
                    try
                    {
                        foreach (var p in list.particle)
                        {
                            if (p == null || !p.exists) continue;
                            var screenLoc = ScrollManager.GetScreenLoc(p.loc, 0) * scale;
                            float dx = screenLoc.X - mouseScreenPos.X;
                            float dy = screenLoc.Y - mouseScreenPos.Y;
                            float dist = dx * dx + dy * dy;
                            if (dist < bestDist && dist < 6400f) // 80px radius
                            {
                                bestDist = dist;
                                best = p;
                            }
                        }
                    }
                    catch
                    {
                        // skip
                    }
                }
            }

            return best;
        }

        public override void Construct()
        {
            var inspectContent = new UIObject("InspectContent", ContentRoot);
            inspectContent.Rect = new UIRect(10, 10, 900, 340);

            inspectorLabelTitle = UIFactory.CreateLabel(inspectContent, "InspectLabel", "Inspect under mouse",
                TextAnchor.MiddleCenter);
            inspectorLabelTitle.gameObject.Rect = new UIRect(0, 0, 900, 30);

            // Start / stop buttons
            var startBtn = UIFactory.CreateButton(inspectContent, "StartButton", "Start Inspect",
                new Color(0.2f, 0.3f, 0.2f));
            startBtn.GameObject.Rect = new UIRect(0, 34, 180, 28);
            startBtn.OnClick += () => StartInspect(MouseInspectMode.Entities);

            var stopBtn = UIFactory.CreateButton(inspectContent, "StopButton", "Stop",
                new Color(0.3f, 0.2f, 0.2f));
            stopBtn.GameObject.Rect = new UIRect(190, 34, 120, 28);
            stopBtn.OnClick += StopInspect;

            mousePosLabel = UIFactory.CreateLabel(inspectContent, "MousePosLabel", "Mouse Position:",
                TextAnchor.MiddleLeft);
            mousePosLabel.gameObject.Rect = new UIRect(0, 70, 900, 26);

            objNameLabel = UIFactory.CreateLabel(inspectContent, "HitLabelObj", "No hits...",
                TextAnchor.MiddleLeft);
            objNameLabel.gameObject.Rect = new UIRect(0, 102, 900, 26);

            objPathLabel = UIFactory.CreateLabel(inspectContent, "PathLabel", "", TextAnchor.MiddleLeft);
            objPathLabel.gameObject.Rect = new UIRect(0, 132, 900, 60);

            // Instructions
            var info = UIFactory.CreateLabel(inspectContent, "InfoLabel",
                "Start inspect, then move the mouse over the world. Left click to inspect the object under the cursor. Escape cancels.",
                TextAnchor.MiddleLeft, Color.Gray);
            info.gameObject.Rect = new UIRect(0, 200, 900, 60);

            SetActive(false);
        }
    }
}
