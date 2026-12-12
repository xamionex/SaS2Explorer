using System;
using System.Collections.Generic;
using Common;
using ProjectMage;
using ProjectMage.config;
using ProjectMage.gamestate;
using SaS2Explorer.Config;
using SaS2Explorer.CSConsole;
using SaS2Explorer.Inspectors;
using SaS2Explorer.UI.Panels;
using SaS2Explorer.UI.Widgets.AutoComplete;
using Color = Common.Color;
using Keys = Common.Keys;
using Vector2 = Common.Vector2;

namespace SaS2Explorer.UI;

/// <summary>
/// Central UI manager. Renders a full-screen overlay in virtual 1080p
/// coordinates on top of the game via a GameDraw.DrawGame postfix, and
/// processes input from GlobalInputMgr / MouseMgr via a GameState.Update
/// postfix. When the explorer is open, gameplay input is blocked by a
/// prefix on InputProfile.Update.
/// </summary>
public static class UIManager
{
    public static UIObject Root { get; private set; }
    public static bool ExplorerActive { get; private set; }

    public static float VirtualScale = 1f;
    public static int VirtualWidth = 1920;
    public static int VirtualHeight = 1080;

    // Input state (virtual coords)
    public static Vector2 MousePos;
    public static bool Clicked;      // rising edge this frame
    public static bool MouseDown;    // held

    /// <summary>
    /// Marks the current frame's click as handled so a widget that destroys or
    /// relayouts siblings (e.g. closing an inspector tab) does not cascade the
    /// same click into the widget that shifts into its place.
    /// </summary>
    public static void ConsumeClick() => Clicked = false;
    public static bool ScrolledUp;
    public static bool ScrolledDown;

    /// <summary>Object under the mouse this frame (for hover effects).</summary>
    public static UIObject HoveredObject;

    // Tab bar
    private static readonly List<TabInfo> _tabs = [];
    private static int _selectedTab;

    private sealed class TabInfo
    {
        public string Name;
        public PanelBase Panel;
    }

    public static bool Initialized { get; private set; }

    public static void InitUI()
    {
        if (Initialized) return;
        Initialized = true;

        Root = new UIObject("SaS2Explorer_Root", null)
        {
            Rect = new UIRect(0, 0, VirtualWidth, VirtualHeight)
        };

        RegisterPanel(new LogPanel(), "Log", true);
        RegisterPanel(new CSConsolePanel(), "Console", false);
        RegisterPanel(new InspectorPanel(), "Inspector", false);
        RegisterPanel(new ObjectExplorerPanel(), "Object Explorer", false);
        RegisterPanel(new MouseInspector(), "Mouse Inspect", false);
        RegisterPanel(new HookManagerPanel(), "Hooks", false);
        RegisterPanel(new OptionsPanel(), "Options", false);

        ConsoleController.Init();

        ExplorerCore.Log("UI created.");
    }

    public static void RegisterPanel(PanelBase panel, string tabName, bool isDefault)
    {
        panel.Name = tabName;
        panel.UIRoot.parent = Root;
        panel.SetPanelRect(new UIRect(0, 40, VirtualWidth, VirtualHeight - 40));
        panel.Construct();
        panel.UIRoot.SetActive(false);
        _tabs.Add(new TabInfo { Name = tabName, Panel = panel });

        if (isDefault)
            _selectedTab = _tabs.Count - 1;
    }

    public static T GetPanel<T>(int index) where T : PanelBase
    {
        if (index < 0 || index >= _tabs.Count) return null;
        return _tabs[index].Panel as T;
    }

    public static T GetPanel<T>() where T : PanelBase
    {
        foreach (var tab in _tabs)
        {
            if (tab.Panel is T t) return t;
        }
        return null;
    }

    public static void SelectTab(int index)
    {
        if (index < 0 || index >= _tabs.Count) return;
        if (_selectedTab == index) return;

        _tabs[_selectedTab].Panel.SetActive(false);
        _selectedTab = index;
        _tabs[_selectedTab].Panel.SetActive(true);
        PlaySelectSound();

        // Mouse inspect auto-starts when its tab is opened and stops when
        // the user leaves the tab.
        var mouse = MouseInspector.Instance;
        if (mouse != null)
        {
            if (_tabs[_selectedTab].Panel == mouse)
                mouse.StartInspect(MouseInspectMode.Entities);
            else
                mouse.StopInspect();
        }
    }

    public static void SetExplorerActive(bool active)
    {
        if (ExplorerActive == active) return;
        ExplorerActive = active;

        if (active)
        {
            InitUI();
            foreach (var tab in _tabs)
                tab.Panel.SetActive(tab.Panel == _tabs[_selectedTab].Panel);
        }
        else
        {
            foreach (var tab in _tabs)
                tab.Panel.SetActive(false);
            // Unfocus any input field so the game does not eat typed keys
            FocusedInputField = null;
        }
    }

    public static void ToggleExplorer()
    {
        SetExplorerActive(!ExplorerActive);
    }

    /// <summary>Called each frame from the GameState.Update postfix.</summary>
    public static void Update()
    {
        // Hotkey toggle works before the UI is built (builds it on first toggle)
        if (ConfigManager.Toggle_Explorer_Hotkey.Value)
        {
            var key = ParseHotkey(ConfigManager.Explorer_Hotkey.Value);
            if (key != Keys.None && GlobalInputMgr.ks.IsKeyDown(key) && !_hotkeyHeld)
            {
                _hotkeyHeld = true;
                ToggleExplorer();
            }
            else if (!GlobalInputMgr.ks.IsKeyDown(key))
            {
                _hotkeyHeld = false;
            }
        }

        if (!Initialized) return;
        if (!ExplorerActive) return;

        // Input state from game mouse (window pixels -> virtual coords)
        var vp = FrameworkImpl.GraphicsDevice.Viewport;
        VirtualScale = vp.Height / (float)VirtualHeight;
        var mouse = MouseMgr.mLoc;
        MousePos = new Vector2(mouse.X / VirtualScale, mouse.Y / VirtualScale);

        Clicked = MouseMgr.isLeftClick;
        MouseDown = MouseMgr.preState.LeftButton == ButtonState.Pressed;
        ScrolledUp = MouseMgr.isScrollUp;
        ScrolledDown = MouseMgr.isScrollDown;

        // Block gameplay input while open (handled by InputProfile.Update prefix, but
        // also close menus the player may have opened before toggling)
        if (Clicked)
            HoveredObject = null;

        // Update widgets (buttons, inputs, dropdowns) and panels
        UpdateWidgets(Root);
        foreach (var tab in _tabs)
            tab.Panel.Update();

        // Mouse inspector runs while it is active, regardless of the selected tab.
        MouseInspector.Instance?.TryUpdate();

        // Console per-frame update (autocomplete suggestions)
        ConsoleController.Update();

        // Autocomplete keyboard navigation
        if (AutocompleteOpen)
        {
            var ks = GlobalInputMgr.ks;
            if (ks.IsKeyDown(Keys.Down) && !_acDownHeld)
            {
                _acDownHeld = true;
                AutocompleteNavigate(1);
            }
            else if (!ks.IsKeyDown(Keys.Down))
            {
                _acDownHeld = false;
            }

            if (ks.IsKeyDown(Keys.Up) && !_acUpHeld)
            {
                _acUpHeld = true;
                AutocompleteNavigate(-1);
            }
            else if (!ks.IsKeyDown(Keys.Up))
            {
                _acUpHeld = false;
            }

            if (ks.IsKeyDown(Keys.Tab) && !_acTabHeld)
            {
                _acTabHeld = true;
                AutocompleteSelect();
            }
            else if (!ks.IsKeyDown(Keys.Tab))
            {
                _acTabHeld = false;
            }
        }
        else
        {
            _acDownHeld = _acUpHeld = _acTabHeld = false;
        }

        // Mouse scroll -> the scroll pool under the cursor (or the focused one)
        if (ScrolledUp || ScrolledDown)
        {
            var amount = (ScrolledUp ? 1f : -1f) * 40f;
            var target = FindScrollHandlerAt(MousePos);
            target?.OnScroll(amount);
            FocusedScrollView?.HandleScroll(amount);
        }
    }

    // Scroll pool registry for wheel routing.
    private sealed class ScrollEntry
    {
        public IScrollHandler Handler;
        public UIRect Rect;
        public UIObject Viewport;
    }

    private static readonly List<ScrollEntry> _scrollEntries = [];

    public static void RegisterScrollPool(IScrollHandler handler, UIRect rect, UIObject viewport = null)
    {
        _scrollEntries.RemoveAll(e => e.Handler == handler);
        _scrollEntries.Add(new ScrollEntry { Handler = handler, Rect = rect, Viewport = viewport });
    }

    public static void UnregisterScrollPool(IScrollHandler handler)
        => _scrollEntries.RemoveAll(e => e.Handler == handler);

    private static IScrollHandler FindScrollHandlerAt(Common.Vector2 pos)
    {
        for (int i = _scrollEntries.Count - 1; i >= 0; i--)
        {
            var entry = _scrollEntries[i];
            // Skip pools whose panel is not visible: their rects would
            // otherwise steal the wheel from the active tab.
            if (entry.Viewport != null && !entry.Viewport.ActiveInHierarchy())
                continue;
            if (entry.Rect.Contains(pos))
                return entry.Handler;
        }
        return null;
    }

    private static bool _hotkeyHeld;
    private static bool _acDownHeld;
    private static bool _acUpHeld;
    private static bool _acTabHeld;

    private static void UpdateWidgets(UIObject obj)
    {
        // Snapshot the lists: widget updates can destroy objects (e.g. closing
        // an inspector), which mutates children/components mid-iteration.
        foreach (var c in obj.GetComponents().ToArray())
            c.Update();
        foreach (var child in obj.children.ToArray())
            UpdateWidgets(child);
    }

    /// <summary>Called from the GameDraw.DrawGame postfix (inside the frame's final alpha batch).</summary>
    public static void Draw()
    {
        if (!Initialized || !ExplorerActive) return;

        var vp = FrameworkImpl.GraphicsDevice.Viewport;
        VirtualScale = vp.Height / (float)VirtualHeight;
        Root.Rect = new UIRect(0, 0, VirtualWidth, VirtualHeight);

        SpriteTools.BeginAlpha();

        // Dim background so the game is clearly behind the explorer
        SpriteTools.sprite.Draw(Game1.nullTex,
            new Common.Rectangle(0, 0, vp.Width, vp.Height),
            new Color(0f, 0f, 0f, 0.6f));

        // Draw the tab bar
        DrawTabBar(vp);

        // Rebuild layout then draw the selected panel content
        Root.RebuildLayout();
        Root.Draw(VirtualScale);
        _tabs[_selectedTab].Panel.DrawContent(VirtualScale);
        DrawAutocomplete();

        // Draw our own cursor on top, using the same tile and orientation as
        // the vanilla gameplay cursor (rotation -45 deg, pointing up-left),
        // so it matches the in-game cursor and lines up with clicks.
        if (MouseMgr.isActive)
        {
            var vpH = vp.Height;
            var scale = vpH / 1080f;
            // Same as the vanilla menu cursor (MouseMgr.Draw fallback branch):
            // rotation 3.926991 (225 deg, pointing up-left), origin (126,64).
            SpriteTools.sprite.Draw(Menumancer.UIFormat.UIRender.interfaceTex, MouseMgr.mLoc,
                new Common.Rectangle?(new Common.Rectangle(128, 320, 128, 128)),
                new Color(1f, 1f, 1f, MouseMgr.activeFrame),
                3.926991f, new Common.Vector2(126f, 64f), scale * 0.5f,
                Common.SpriteEffects.None, 1f);
        }

        SpriteTools.End();
    }

    private static void DrawTabBar(Common.Viewport vp)
    {
        var scale = vp.Height / (float)VirtualHeight;
        const int tabHeight = 30;
        const int tabWidth = 180;
        var x = 10;

        for (var i = 0; i < _tabs.Count; i++)
        {
            var tab = _tabs[i];
            var rect = new Common.Rectangle((int)(x * scale), 5, (int)(tabWidth * scale), (int)(tabHeight * scale));
            var selected = i == _selectedTab;

            Menumancer.UIFormat.UIRender.DrawRect(rect, selected ? 1f : 0.4f, selected ? 8 : 1, selected ? 1f : 0.4f, 1f, Menumancer.UIFormat.UIRender.interfaceTex);

            var sb = new System.Text.StringBuilder(tab.Name);
            var loc = new Common.Vector2((float)(rect.X + rect.Width / 2), (float)(rect.Y + rect.Height * 0.72f));
            Menumancer.hud.Text.DrawText(sb, loc, selected ? Color.Yellow : Color.White, 0.55f, 1);

            // Hit-test
            if (MouseOver(rect) && Clicked)
                SelectTab(i);

            x += tabWidth + 6;
        }

        // Close button
        var closeRect = new Common.Rectangle(vp.Width - 60, 5, 50, (int)(tabHeight * scale));
        Menumancer.UIFormat.UIRender.DrawRect(closeRect, MouseOver(closeRect) ? 1f : 0.5f, 8, MouseOver(closeRect) ? 1f : 0.4f, 1f, Menumancer.UIFormat.UIRender.interfaceTex);
        var closeSb = new System.Text.StringBuilder("X");
        Menumancer.hud.Text.DrawText(closeSb, new Common.Vector2(closeRect.X + closeRect.Width / 2, closeRect.Y + closeRect.Height * 0.72f),
            Color.White, 0.6f, 1);
        if (MouseOver(closeRect) && Clicked)
            SetExplorerActive(false);
    }

    /// <summary>Mouse position in virtual coords.</summary>
    public static Vector2 GetMousePos()
        => MousePos;

    public static bool MouseOver(UIRect rect)
        => rect.Contains(MousePos);

    public static bool MouseOver(Common.Rectangle rect)
    {
        var sx = MousePos.X * VirtualScale;
        var sy = MousePos.Y * VirtualScale;
        return sx >= rect.X && sx <= rect.Right && sy >= rect.Y && sy <= rect.Bottom;
    }

    private static InputField _focusedInputField;
    public static InputField FocusedInputField
    {
        get => _focusedInputField;
        set
        {
            if (_focusedInputField != null && _focusedInputField != value)
                _focusedInputField.Unfocus();
            _focusedInputField = value;
        }
    }

    private static IScrollHandler _focusedScrollPool;
    public static IScrollHandler FocusedScrollPool
    {
        get => _focusedScrollPool;
        set => _focusedScrollPool = value;
    }

    private static ScrollView _focusedScrollView;
    public static ScrollView FocusedScrollView
    {
        get => _focusedScrollView;
        set => _focusedScrollView = value;
    }

    private static Keys ParseHotkey(string s)
    {
        if (string.IsNullOrEmpty(s)) return Keys.F4;
        try
        {
            return (Keys)Enum.Parse(typeof(Keys), s, true);
        }
        catch
        {
            return Keys.F4;
        }
    }

    public static int ScreenWidth => FrameworkImpl.GraphicsDevice.Viewport.Width;
    public static int ScreenHeight => FrameworkImpl.GraphicsDevice.Viewport.Height;

    public static void PlaySelectSound()
    {
        try
        {
            AccessToolsMethodInvoke("PlaySelect");
        }
        catch
        {
            // no sound available
        }
    }

    private static void AccessToolsMethodInvoke(string method)
    {
        // Sounds are played through the level system; the explorer is not a level,
        // so we simply skip sound feedback for now.
    }

    // Autocomplete list
    private static List<Suggestion> _suggestions = [];
    private static int _selectedSuggestion = -1;
    private static ISuggestionProvider _suggestionProvider;

    public static void OpenAutocomplete(ISuggestionProvider provider, List<Suggestion> suggestions)
    {
        _suggestionProvider = provider;
        _suggestions = suggestions;
        _selectedSuggestion = suggestions.Count > 0 ? 0 : -1;
    }

    public static void CloseAutocomplete()
    {
        _suggestionProvider = null;
        _suggestions = [];
        _selectedSuggestion = -1;
    }

    public static bool AutocompleteOpen => _suggestionProvider != null && _suggestions.Count > 0;

    public static void AutocompleteNavigate(int delta)
    {
        if (_suggestions.Count == 0) return;
        _selectedSuggestion = (_selectedSuggestion + delta + _suggestions.Count) % _suggestions.Count;
    }

    public static void AutocompleteSelect()
    {
        if (_selectedSuggestion < 0 || _selectedSuggestion >= _suggestions.Count) return;
        var prov = _suggestionProvider;
        if (prov == null) return;
        prov.OnSuggestionClicked(_suggestions[_selectedSuggestion]);
    }

    private static void DrawAutocomplete()
    {
        if (!AutocompleteOpen || _suggestionProvider == null) return;
        var input = _suggestionProvider.InputField?.InputField;
        if (input == null || !input.focused) return;

        var rect = input.AbsoluteRect;
        var x = rect.X;
        var y = rect.Bottom + 4;

        var itemH = 22;
        var listW = 520;
        var listH = Math.Min(_suggestions.Count * itemH, 220);

        Menumancer.UIFormat.UIRender.DrawRect(new Common.Rectangle((int)(x * VirtualScale), (int)(y * VirtualScale),
            (int)(listW * VirtualScale), (int)(listH * VirtualScale)),
            0.95f, 1, 0.3f, 1f, Menumancer.UIFormat.UIRender.interfaceTex);

        for (var i = 0; i < _suggestions.Count && i * itemH < listH; i++)
        {
            var itemY = y + i * itemH;
            if (i == _selectedSuggestion)
            {
                Menumancer.UIFormat.UIRender.DrawRect(new Common.Rectangle((int)(x * VirtualScale), (int)(itemY * VirtualScale),
                    (int)(listW * VirtualScale), (int)(itemH * VirtualScale)),
                    1f, 8, 0.8f, 1f, Menumancer.UIFormat.UIRender.interfaceTex);
            }

            var sb = new StringBuilder(_suggestions[i].DisplayText);
            Menumancer.hud.Text.DrawText(sb,
                new Common.Vector2((x + 6) * VirtualScale, (itemY + itemH * 0.72f) * VirtualScale),
                i == _selectedSuggestion ? Color.Yellow : Color.White, 0.45f, 0);
        }

        // Click selection
        if (UIManager.Clicked)
        {
            var mouse = GetMousePos();
            for (var i = 0; i < _suggestions.Count && i * itemH < listH; i++)
            {
                var itemRect = new UIRect(x, y + i * itemH, listW, itemH);
                if (itemRect.Contains(mouse))
                {
                    _selectedSuggestion = i;
                    AutocompleteSelect();
                    return;
                }
            }
        }
    }

    public static void DestroyUI()
    {
        Root?.Destroy();
        Root = null;
        Initialized = false;
        ExplorerActive = false;
        _tabs.Clear();
    }
}
