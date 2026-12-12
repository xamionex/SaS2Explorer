using System;
using SaS2Explorer.UI;
using SaS2Explorer.UI.Panels;
using Color = Common.Color;

namespace SaS2Explorer.CacheObject.Views;

/// <summary>
/// Row cell for a cached reflection object. Layout (virtual 1080p, height 32):
/// [name label 45%] [value label 45%] [eval/copy/paste/inspect/subcontent buttons]
/// Below the row, an optional SubContentHolder for interactive value editors.
/// </summary>
public class CacheObjectCell : ICell
{
    public UIObject UIRoot { get; set; }
    public int CurrentDataIndex { get; set; }

    public CacheObjectBase Occupant;

    // Widgets
    public Text NameLabel;
    public Text ValueLabel;
    public ButtonRef EvaluateButton;
    public ButtonRef CopyButton;
    public ButtonRef PasteButton;
    public ButtonRef InspectButton;
    public ButtonRef SubContentButton;
    public Toggle Toggle;
    public Text ToggleText;
    public InputFieldRef InputField;
    public ButtonRef ApplyButton;
    public UIObject SubContentHolder;
    public UIObject EvaluateHolder;

    // Hidden name label (for filtering) not needed in game port
    public Text HiddenNameLabel;

    private const int RowHeight = 30;
    private const int NameWidth = 700;
    private const int ValueWidth = 600;
    protected const int BtnWidth = 60;
    protected const int BtnHeight = 20;
    protected const int BtnGap = 4;

    /// <summary>X of the first button in the row's button strip.</summary>
    protected int BtnX => NameWidth + ValueWidth + 12;

    public void Enable() { }

    public void Disable() { }

    public void SetData(int index)
    {
        // The data source reuses the occupant pattern via SetDataToCell
    }

    /// <summary>Build the cell UI once when borrowed from the pool.</summary>
    public virtual void BuildUI()
    {
        if (NameLabel != null)
            return; // already built

        var root = UIRoot;
        root.Rect = new UIRect(0, 0, 1800, RowHeight);

        // All row content shares one vertical center line: the text baseline
        // at 0.72 * RowHeight. Everything is sized to fit INSIDE the 30px row
        // so nothing bleeds into the next row.

        // Name label
        var nameObj = UIFactory.CreateUIObject("Name", root);
        nameObj.Rect = new UIRect(4, 0, NameWidth, RowHeight);
        NameLabel = nameObj.AddComponent<Text>();
        NameLabel.fontSize = 12;
        NameLabel.color = Color.White;
        // MiddleLeft: glyph center at 0.72 * row, EXACTLY matching the input,
        // toggle and button baselines (this was the source of the constant
        // ~6px mismatch between the name text and the controls).
        NameLabel.alignment = TextAnchor.MiddleLeft;
        HiddenNameLabel = NameLabel;

        // Value label
        var valObj = UIFactory.CreateUIObject("Value", root);
        valObj.Rect = new UIRect(NameWidth + 8, 0, ValueWidth, RowHeight);
        ValueLabel = valObj.AddComponent<Text>();
        ValueLabel.fontSize = 12;
        ValueLabel.color = Color.White;
        ValueLabel.alignment = TextAnchor.MiddleLeft;

        // Button row (right side): laid out sequentially so each button's
        // actual (auto-sized) width reserves space, and nothing overlaps.
        var btnX = BtnX;
        float curX = btnX;
        EvaluateButton = MakeButton(root, "Eval", (int)curX);
        curX += EvaluateButton.GameObject.Rect.Width + 6;
        CopyButton = MakeButton(root, "Copy", (int)curX);
        curX += CopyButton.GameObject.Rect.Width + 6;
        PasteButton = MakeButton(root, "Paste", (int)curX);
        curX += PasteButton.GameObject.Rect.Width + 15; // more padding before Inspect
        InspectButton = MakeButton(root, "Inspect", (int)curX);
        curX += InspectButton.GameObject.Rect.Width + 25; // shift expand right
        SubContentButton = MakeButton(root, "V", (int)curX);
        curX += SubContentButton.GameObject.Rect.Width + 25; // shift apply right
        ApplyButton = MakeButton(root, "Apply", (int)curX);
        ApplyButton.GameObject.SetActive(false);
        ApplyButton.OnClick += ApplyClicked;

        // Wire the row actions.
        CopyButton.OnClick += () => { if (Occupant != null) ClipboardPanel.Copy(Occupant.Value); };
        PasteButton.OnClick += PasteClicked;
        InspectButton.OnClick += InspectClicked;
        SubContentButton.OnClick += SubContentClicked;

        // Evaluate holder (for arg widgets)
        EvaluateHolder = new UIObject("EvaluateHolder", root);
        EvaluateHolder.Rect = new UIRect(4, RowHeight, 1800, 100);
        EvaluateHolder.SetActive(false);

        // Sub content holder (interactive values): starts right below the row
        // so expanded editors are visible (the pool rows do not grow).
        SubContentHolder = new UIObject("SubContent", root);
        SubContentHolder.Rect = new UIRect(4, RowHeight, 1800, 250);
        SubContentHolder.SetActive(false);

        // Toggle (bools): box vertically centered on the text baseline.
        // Name/Value glyph centers sit at 0.72 * RowHeight = 21.6. An 18px
        // box's own text line is at 0.72 * 18, so y = 21.6 - 13 = 8.6 -> 9.
        // The checkmark ink sits slightly high in its cell, so the box is
        // nudged up 5px to read centered against the row text.
        var toggleObj = UIFactory.CreateUIObject("Toggle", root);
        toggleObj.Rect = new UIRect(NameWidth + 8, 4, 18, 18);
        Toggle = toggleObj.AddComponent<Toggle>();

        var toggleTextObj = UIFactory.CreateUIObject("ToggleText", root);
        toggleTextObj.Rect = new UIRect(NameWidth + 32, 0, 70, RowHeight);
        ToggleText = toggleTextObj.AddComponent<Text>();
        ToggleText.fontSize = 12;
        ToggleText.text = "false";
        ToggleText.alignment = TextAnchor.MiddleLeft;
        Toggle.OnValueChanged += ToggleClicked;
        toggleObj.SetActive(false);
        toggleTextObj.SetActive(false);

        // Input field (numbers/strings): 22px tall, nudged up 5px like the
        // checkbox and buttons so its text reads centered against the row
        // name text.
        var inputObj = UIFactory.CreateUIObject("Input", root);
        inputObj.Rect = new UIRect(NameWidth + 8, 1, 420, 22);
        InputField = new InputFieldRef { GameObject = inputObj, InputField = inputObj.AddComponent<InputField>() };
        inputObj.SetActive(false);

        // Initially hide all optional widgets
        SetValueStateWidgets(false, false, false, false);
    }

    protected virtual void ApplyClicked()
        => Occupant?.OnCellApplyClicked();

    protected virtual void InspectClicked()
    {
        if (Occupant == null) return;
        InspectorManager.Inspect(Occupant.Value, Occupant);
    }

    protected virtual void ToggleClicked(bool value)
    {
        if (ToggleText != null) ToggleText.text = value.ToString();
    }

    protected virtual void SubContentClicked()
        => Occupant?.OnCellSubContentToggle();

    protected virtual void PasteClicked()
    {
        if (Occupant == null || ClipboardPanel.Current == null) return;
        object paste = ClipboardPanel.Current;
        if (Occupant.FallbackType != null && Occupant.FallbackType.IsInstanceOfType(paste))
            Occupant.SetUserValue(paste);
        else
            ExplorerCore.LogWarning($"Cannot paste {paste?.GetType().Name ?? "null"} into {Occupant.FallbackType?.Name}");
    }

    protected ButtonRef MakeButton(UIObject parent, string label, int x)
    {
        var obj = UIFactory.CreateUIObject("Btn_" + label, parent);
        // Auto-size the button to its label so long names (Inspect, Update,
        // Property...) never overflow the frame.
        var sb = new StringBuilder(label);
        float textW = Menumancer.hud.Text.GetStringSpace(sb, 0.6f * 11f / 14f, null, 0);
        int w = Math.Max(BtnWidth, (int)textW + 14);
        // Vertical center on the row text baseline: button text (0.72 * h)
        // lands on 21.6 -> y = 21.6 - 0.72 * 18 = 8.6 -> 9.
        // The button's text baseline matches the checkbox's: both are nudged
        // up 5px from the row baseline so they read centered against the name
        // text (the glyph ink sits slightly high in its cell).
        obj.Rect = new UIRect(x, 4, w, BtnHeight);
        var btn = obj.AddComponent<Button>();
        btn.label = label;
        btn.fontSize = 11;
        var bRef = new ButtonRef { GameObject = obj, Button = btn };
        // Forward the widget click to the ref (same as UIFactory.CreateButton);
        // without this, handlers attached to bRef.OnClick never fire.
        btn.OnClick += () => bRef.OnClick?.Invoke();
        obj.SetActive(false);
        return bRef;
    }

    /// <summary>Show/hide the state widgets (toggle, input, apply).</summary>
    public void SetValueStateWidgets(bool toggleActive, bool inputActive, bool applyActive, bool subContentActive)
    {
        Toggle?.gameObject.SetActive(toggleActive);
        InputField?.GameObject.SetActive(inputActive);
        ApplyButton?.GameObject.SetActive(applyActive);
        SubContentHolder?.SetActive(subContentActive);
        EvaluateHolder?.SetActive(false);
    }

    public void RefreshSubcontentButton()
    {
        if (SubContentButton == null) return;

        // Show the expand button for value editors, AND for methods/ctors
        // that take arguments (so the user can fill them in).
        bool hasEditor = Occupant != null && (
            SaS2Explorer.CacheObject.IValues.InteractiveValue.GetIValueTypeForState(Occupant.State) != null ||
            Occupant is CacheMember cm && cm.HasArguments);
        if (!hasEditor)
        {
            SubContentButton.GameObject.SetActive(false);
            return;
        }
        SubContentButton.Text = SubContentHolder != null && SubContentHolder.Active ? "V" : ">";
        SubContentButton.GameObject.SetActive(true);
    }
}
