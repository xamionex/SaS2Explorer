using System;
using System.Collections.Generic;
using Color = Common.Color;
using Vector2 = Common.Vector2;

namespace SaS2Explorer.UI;

/// <summary>
/// Static factory mirroring UniverseLib.UI.UIFactory. Creates the game-native
/// widgets used by the ported panels.
/// </summary>
public static class UIFactory
{
    public const float DEFAULT_FONT_SIZE = 0.6f;

    public static UIObject CreateUIObject(string name, UIObject parent, Vector2? preferredSize = null)
    {
        var obj = new UIObject(name, parent);
        if (preferredSize.HasValue)
            obj.PreferredSize = preferredSize.Value;
        return obj;
    }

    public static Text CreateLabel(UIObject parent, string name, string text, int fontSize = 14,
        TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        var obj = CreateUIObject(name, parent);
        var textComp = obj.AddComponent<Text>();
        textComp.text = text ?? "";
        textComp.fontSize = fontSize;
        textComp.alignment = anchor;
        return textComp;
    }

    public static Text CreateLabel(UIObject parent, string name, string text, TextAnchor anchor)
        => CreateLabel(parent, name, text, 14, anchor);

    public static Text CreateLabel(UIObject parent, string name, string text, TextAnchor anchor,
        Color color)
    {
        var textComp = CreateLabel(parent, name, text, 14, anchor);
        textComp.color = color;
        return textComp;
    }

    public static ButtonRef CreateButton(UIObject parent, string name, string text, Color? normalColor = null,
        Color? highlightColor = null)
    {
        var obj = CreateUIObject(name, parent);
        var btn = obj.AddComponent<Button>();
        btn.label = text ?? "";
        if (normalColor.HasValue) btn.normalColor = normalColor.Value;
        if (highlightColor.HasValue) btn.highlightColor = highlightColor.Value;
        var bRef = new ButtonRef { GameObject = obj, Button = btn };
        btn.OnClick += () => bRef.OnClick?.Invoke();
        return bRef;
    }

    public static InputFieldRef CreateInputField(UIObject parent, string name, string placeholder, int fontSize = 14)
    {
        var obj = CreateUIObject(name, parent);
        var input = obj.AddComponent<InputField>();
        input.placeholder = placeholder ?? "";
        input.fontSize = fontSize;
        return new InputFieldRef { GameObject = obj, InputField = input };
    }

    /// <summary>
    /// Creates a toggle box and a separate sibling label object. Both are
    /// children of <paramref name="parent"/>; callers position them with
    /// independent rects (box is small, label spans the text area).
    /// </summary>
    public static UIObject CreateToggle(UIObject parent, string name, out Toggle toggle, out Text text,
        string labelText = "")
    {
        var box = CreateUIObject(name, parent);
        toggle = box.AddComponent<Toggle>();
        var labelObj = CreateUIObject(name + "_Label", parent);
        text = labelObj.AddComponent<Text>();
        text.text = labelText;
        text.fontSize = 14;
        text.alignment = TextAnchor.MiddleLeft;
        return box;
    }

    public static UIObject CreateDropdown(UIObject parent, string name, out Dropdown dropdown,
        string startingValue = "", List<string> options = null)
    {
        var obj = CreateUIObject(name, parent);
        dropdown = obj.AddComponent<Dropdown>();
        dropdown.options = options ?? [];
        if (options != null)
        {
            var idx = options.IndexOf(startingValue);
            dropdown.selectedIndex = idx < 0 ? 0 : idx;
        }
        return obj;
    }

    public static UIObject CreateSlider(UIObject parent, string name, out Slider slider)
    {
        var obj = CreateUIObject(name, parent);
        slider = obj.AddComponent<Slider>();
        return obj;
    }

    public static UIObject CreateVerticalGroup(UIObject parent, string name, bool expandWidth = true,
        bool expandHeight = false, TextAnchor anchor = TextAnchor.UpperLeft, Vector4 padding = default,
        int spacing = 0, Color? bg = null)
    {
        var obj = CreateUIObject(name, parent);
        var group = obj.AddComponent<VerticalLayoutGroup>();
        group.expandWidth = expandWidth;
        group.expandHeight = expandHeight;
        group.anchor = anchor;
        group.padding = padding;
        group.spacing = spacing;
        if (bg.HasValue)
        {
            var img = obj.AddComponent<Image>();
            img.color = bg.Value;
        }
        return obj;
    }

    public static UIObject CreateHorizontalGroup(UIObject parent, string name, bool expandWidth = true,
        bool expandHeight = false, TextAnchor anchor = TextAnchor.MiddleLeft, Vector4 padding = default,
        int spacing = 0, Color? bg = null)
    {
        var obj = CreateUIObject(name, parent);
        var group = obj.AddComponent<HorizontalLayoutGroup>();
        group.expandWidth = expandWidth;
        group.expandHeight = expandHeight;
        group.anchor = anchor;
        group.padding = padding;
        group.spacing = spacing;
        if (bg.HasValue)
        {
            var img = obj.AddComponent<Image>();
            img.color = bg.Value;
        }
        return obj;
    }

    public static void SetLayoutGroup<T>(UIObject obj) where T : LayoutGroup, new()
    {
        if (obj.GetComponent<T>() != null) return;
        obj.AddComponent<T>();
    }

    public static LayoutElement SetLayoutElement(UIObject obj, int minWidth = 0, int minHeight = 0,
        int preferredWidth = 0, int preferredHeight = 0, int flexibleWidth = 0, int flexibleHeight = 0,
        bool ignoreLayout = false)
    {
        var el = obj.GetComponent<LayoutElement>();
        if (el == null) el = obj.AddComponent<LayoutElement>();
        el.minWidth = minWidth;
        el.minHeight = minHeight;
        el.preferredWidth = preferredWidth;
        el.preferredHeight = preferredHeight;
        el.flexibleWidth = flexibleWidth;
        el.flexibleHeight = flexibleHeight;
        el.ignoreLayout = ignoreLayout;
        return el;
    }

    public static ScrollPool<TCell> CreateScrollPool<TCell>(UIObject parent, string name, out UIObject contentObj,
        out UIObject viewportObj, Color? bg = null, bool showScrollbar = true) where TCell : ICell, new()
    {
        var root = CreateUIObject(name, parent);
        var viewport = CreateUIObject("Viewport", root);
        viewportObj = viewport;
        var content = CreateUIObject("Content", viewport);
        contentObj = content;

        var pool = new ScrollPool<TCell>();
        pool.UIRoot = root;
        pool.Viewport = viewport;
        pool.Content = content;
        pool.Initialize();
        // Register for mouse-wheel routing; the rect is refreshed each frame
        // by the pool itself.
        UIManager.RegisterScrollPool(pool, new UIRect(0, 0, 0, 0));
        return pool;
    }

    public static ScrollView CreateScrollView(UIObject parent, string name, out UIObject contentObj,
        out UIObject viewportObj, Color? bg = null)
    {
        var root = CreateUIObject(name, parent);
        var viewport = CreateUIObject("Viewport", root);
        viewportObj = viewport;
        var content = CreateUIObject("Content", viewport);
        contentObj = content;

        var sv = new ScrollView { UIRoot = root, Viewport = viewport, Content = content };
        return sv;
    }
}
