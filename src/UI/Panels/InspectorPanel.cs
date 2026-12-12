using SaS2Explorer.Inspectors;
using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.UI.Panels
{
    public class InspectorPanel : PanelBase
    {
        public static InspectorPanel Instance { get; private set; }

        public UIObject NavbarHolder;
        public UIObject ContentHolder;

        public static float CurrentPanelWidth => 1880f;
        public static float CurrentPanelHeight => 1040f;

        public InspectorPanel() : base()
        {
            Instance = this;
        }

        public override void Update()
        {
            InspectorManager.Update();

            // Hide the empty-state hint once something is inspected.
            if (_hint != null)
                _hint.gameObject.SetActive(InspectorManager.Inspectors.Count == 0);
        }

        private Text _hint;

        public override void Construct()
        {
            // Close All button
            var closeAllBtn = UIFactory.CreateButton(ContentRoot, "CloseAllBtn", "Close All", new Color(0.3f, 0.2f, 0.2f));
            closeAllBtn.GameObject.Rect = new UIRect(1700, 6, 130, 26);
            closeAllBtn.OnClick += InspectorManager.CloseAllTabs;

            // Navbar (inspector tabs) - a horizontal auto-layout row
            NavbarHolder = new UIObject("Navbar", ContentRoot);
            var navLayout = NavbarHolder.AddComponent<HorizontalLayoutGroup>();
            navLayout.spacing = 4;
            NavbarHolder.Rect = new UIRect(10, 6, 1680, 26);

            // Content holder (inspector bodies)
            ContentHolder = new UIObject("ContentHolder", ContentRoot);
            ContentHolder.Rect = new UIRect(10, 40, 1880, 1000);

            // Hint shown when no inspector is open
            _hint = UIFactory.CreateLabel(ContentHolder, "EmptyHint",
                "Inspect an object from the Object Explorer, Mouse Inspect, or Console to see its members here.",
                TextAnchor.MiddleCenter, Color.Gray);
            _hint.gameObject.Rect = new UIRect(0, 400, 1880, 40);

            // Re-layout the tab row whenever inspectors are added/removed.
            InspectorManager.OnInspectedTabsChanged += RelayoutTabs;
        }

        private void RelayoutTabs()
        {
            if (NavbarHolder == null) return;

            const int tabW = 260;
            const int tabH = 25;
            const int gap = 4;
            const int rowGap = 2;
            int maxX = NavbarHolder.Rect.Width;

            int x = 0;
            int y = 0;
            foreach (var child in NavbarHolder.children)
            {
                if (x + tabW > maxX && x > 0)
                {
                    // Wrap to the next row
                    x = 0;
                    y += tabH + rowGap;
                }
                child.Rect = new UIRect(x, y, tabW, tabH);
                x += tabW + gap;
            }

            // Push the content holder below the last tab row so wrapped tabs
            // never overlap the inspector bodies. A single row stays at the
            // existing position; extra rows shift it down.
            int extraRows = Math.Max(0, y);
            ContentHolder.Rect = new UIRect(10, 40 + extraRows, 1880, 1000 - extraRows);
        }
    }
}
