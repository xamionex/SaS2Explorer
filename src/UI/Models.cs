using System;
using System.Collections.Generic;
using Color = Common.Color;

namespace SaS2Explorer.UI;

/// <summary>Reference wrapper for Button components, mirroring UniverseLib.UI.Models.ButtonRef.</summary>
public class ButtonRef
{
    public UIObject GameObject;
    public Button Button;

    public string Text
    {
        get => Button?.label;
        set { if (Button != null) Button.label = value; }
    }

    /// <summary>Multicast click handler; wired to the Button's internal event by UIFactory.</summary>
    public Action OnClick;

    public void SetActive(bool active)
    {
        GameObject?.SetActive(active);
    }
}

/// <summary>Reference wrapper for InputField components, mirroring UniverseLib.UI.Models.InputFieldRef.</summary>
public class InputFieldRef
{
    public UIObject GameObject;
    public InputField InputField;

    public string Text
    {
        get => InputField?.text;
        set { if (InputField != null) InputField.text = value ?? ""; }
    }

    private Action<string> _onValueChanged;
    private Action<string> _onEndEdit;

    public Action<string> OnValueChanged
    {
        get => _onValueChanged;
        set
        {
            _onValueChanged = value;
            if (InputField != null)
            {
                InputField.OnValueChanged = null;
                if (value != null) InputField.OnValueChanged += value;
            }
        }
    }

    public Action<string> OnEndEdit
    {
        get => _onEndEdit;
        set
        {
            _onEndEdit = value;
            if (InputField != null)
            {
                InputField.OnEndEdit = null;
                if (value != null) InputField.OnEndEdit += value;
            }
        }
    }

    public int CaretIndex
    {
        get => InputField?.CaretIndex ?? 0;
        set { if (InputField != null) InputField.CaretIndex = value; }
    }

    public void Focus()
        => InputField?.Focus();

    public void Unfocus()
        => InputField?.Unfocus();

    public void SetActive(bool active)
        => GameObject?.SetActive(active);
}
