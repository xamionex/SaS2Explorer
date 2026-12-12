using System;
using System.Collections.Generic;
using System.Text;
using Color = Common.Color;
using Vector2 = Common.Vector2;
using Common;

namespace SaS2Explorer.UI;

/// <summary>
/// Single-line text entry field. Text comes from PlayerKeyboard.Instance
/// (the game's OS-level text input queue), Backspace/Enter/Escape handled
/// directly, arrow keys move the caret, Delete removes the next char.
/// </summary>
public class InputField : UIBehaviour
{
    public string text = "";
    public string placeholder = "";
    public int fontSize = 14;
    public Color textColor = Color.White;
    public Color placeholderColor = new(0.6f, 0.6f, 0.6f, 1f);
    public int characterLimit = 1024;
    public bool interactable = true;
    public bool focused;

    /// <summary>When true, Enter inserts a newline instead of submitting.</summary>
    public bool multiline;

    public int CaretIndex { get; set; }

    /// <summary>Plain multicast delegates (assignable, unlike C# events) so the ref wrapper can rewire them.</summary>
    public Action<string> OnValueChanged;
    public Action<string> OnEndEdit;

    private bool _wasFocused;
    private bool _backHeld;
    private float _backHoldTimer;

    public override void Draw(float scale)
    {
        if (!enabled || !ActiveInHierarchy) return;
        var rect = AbsoluteRect;
        if (rect.Width <= 0 || rect.Height <= 0) return;

        var bg = focused ? new Color(0.3f, 0.35f, 0.3f, 1f) : new Color(0.18f, 0.18f, 0.18f, 1f);
        // Small boxes use a plain fill: UIRender.DrawRect's 9-slice borders
        // (16px per side at scale 1) overflow a 26px box into the rows above
        // and below. A flat rect stays exactly inside the box.
        SpriteTools.sprite.Draw(ProjectMage.Game1.nullTex,
            new Common.Rectangle((int)(rect.X * scale), (int)(rect.Y * scale),
                Math.Max(1, (int)(rect.Width * scale)), Math.Max(1, (int)(rect.Height * scale))),
            bg);

        if (string.IsNullOrEmpty(text) && !focused)
        {
            var ph = new StringBuilder(placeholder);
            var size = fontSize / 14f * 0.6f;
            // Text baseline sits 5px below the box's 0.72 line: the box was
            // nudged up 5px to match the row, so the glyph must come back
            // down to the row text baseline.
            Menumancer.hud.Text.DrawText(ph, new Vector2((rect.X + 8) * scale, (rect.Y + rect.Height * 0.72f + 5f) * scale),
                placeholderColor, size, 0);
            return;
        }

        var sb = new StringBuilder(text);
        var textSize = fontSize / 14f * 0.6f;
        if (multiline)
        {
            // Draw with wrapping inside the box; the game's DrawText handles
            // \n line breaks and word-wraps at the max width. The text is
            // shifted down 5px so it sits nicely inside the box.
            Menumancer.hud.Text.DrawText(sb,
                new Vector2((rect.X + 8) * scale, (rect.Y + 11) * scale),
                textColor, textSize, 0, (rect.Width - 16) * scale, true, true);
        }
        else
        {
            Menumancer.hud.Text.DrawText(sb, new Vector2((rect.X + 8) * scale, (rect.Y + rect.Height * 0.72f + 5f) * scale),
                textColor, textSize, 0);
        }

        if (focused)
        {
            if (multiline)
            {
                // The text and caret share one Y basis: text starts at
                // (rect.Y + 11) and each visual row advances by lineH.
                var effSize = textSize * 0.8f;
                var lineH = 60f * effSize;
                var inkH = 34f * effSize;
                float maxTextW = rect.Width - 16;

                int lineStart = 0;
                int visualRow = 0;
                for (int i = 0; i < text.Length && i < CaretIndex; i++)
                {
                    if (text[i] == '\n')
                    {
                        // Completed lines: the caret sits below all their rows.
                        visualRow += WrappedRowCount(text, lineStart, i, textSize * 0.8f, maxTextW);
                        lineStart = i + 1;
                    }
                }
                // The caret is inside the LAST row of the current line, so
                // subtract one from the rows that line occupies.
                visualRow += Math.Max(0, WrappedRowCount(text, lineStart, Math.Min(CaretIndex, text.Length), textSize * 0.8f, maxTextW) - 1);

                var before = new StringBuilder(text.Substring(lineStart, Math.Min(CaretIndex, text.Length) - lineStart));
                var textLeft = (rect.X + 8) * scale;
                var caretX = textLeft + Menumancer.hud.Text.GetStringSpace(before, textSize * 0.8f, null, 0) * scale;

                // Block caret: cover the character at the caret exactly, using
                // the same measurement the text renderer uses, then draw the
                // character on top in the focused color. This keeps the caret
                // aligned with the glyph by construction for ANY metrics.
                if (CaretIndex < text.Length && text[CaretIndex] != '\n')
                {
                    var cSb = new StringBuilder(1);
                    cSb.Append(text[CaretIndex]);
                    float charW = Menumancer.hud.Text.GetStringSpace(cSb, textSize * 0.8f, null, 0);
                    charW = Math.Max(2f, charW);

                    var lineCenterY = (rect.Y + 11 + visualRow * lineH) * scale;
                    var caretY = lineCenterY - lineH * scale * 0.5f;

                    if ((Environment.TickCount / 400) % 2 == 0)
                    {
                        // Dark block over the glyph
                        SpriteTools.sprite.Draw(ProjectMage.Game1.nullTex,
                            new Common.Rectangle((int)caretX, (int)caretY,
                                Math.Max(1, (int)charW), Math.Max(1, (int)lineH)),
                            new Color(0.1f, 0.1f, 0.1f, 1f));

                        // Redraw the character on top so it stays visible
                        var c2 = new StringBuilder(1);
                        c2.Append(text[CaretIndex]);
                        Menumancer.hud.Text.DrawText(c2,
                            new Vector2(caretX, caretY + lineH * scale * 0.5f),
                            Color.White, textSize, 0);
                    }
                }
                else
                {
                    // Caret at end of text / line: thin bar at the advance.
                    var caretY = (rect.Y + 11 + visualRow * lineH) * scale - inkH * scale * 0.5f;
                    if ((Environment.TickCount / 400) % 2 == 0)
                    {
                        SpriteTools.sprite.Draw(ProjectMage.Game1.nullTex,
                            new Common.Rectangle((int)caretX, (int)caretY, 2, Math.Max(1, (int)(inkH * scale))),
                            new Color(1f, 1f, 1f, 1f));
                    }
                }
            }
            else
            {
                // Single-line caret
                var before = new StringBuilder(text.Substring(0, Math.Min(CaretIndex, text.Length)));
                var caretX = (rect.X + 8) * scale + Menumancer.hud.Text.GetStringSpace(before, textSize * 0.8f, null, 0);
                if ((Environment.TickCount / 400) % 2 == 0)
                {
                    SpriteTools.sprite.Draw(ProjectMage.Game1.nullTex,
                        new Common.Rectangle((int)caretX, (int)((rect.Y + 6) * scale), 2, Math.Max(1, (int)((rect.Height - 12) * scale))),
                        new Color(1f, 1f, 1f, 1f));
                }
            }
        }
    }

    public override void Update()
    {
        if (!enabled || !ActiveInHierarchy || !interactable) return;

        // Focus by click
        if (UIManager.Clicked)
        {
            var over = UIManager.MouseOver(AbsoluteRect);
            if (over && !focused)
                Focus();
            else if (!over && focused)
                Unfocus();
        }

        if (!focused) return;

        var kb = ProjectMage.gamestate.GlobalInputMgr.ks;

        // Keyboard navigation and editing via PlayerKeyboard queue
        var pk = ProjectMage.player.menu.PlayerKeyboard.Instance;
        if (pk != null && pk.hasKey)
        {
            var key = pk.curKey;
            var c = pk.curChar;

            if (key == Common.Keys.Back)
            {
                if (CaretIndex > 0 && text.Length > 0)
                {
                    var removeAt = Math.Min(CaretIndex, text.Length) - 1;
                    text = text.Remove(removeAt, 1);
                    CaretIndex = Math.Max(0, CaretIndex - 1);
                    NotifyChanged();
                }
            }
            else if (key == Common.Keys.Delete)
            {
                if (CaretIndex < text.Length)
                {
                    text = text.Remove(CaretIndex, 1);
                    NotifyChanged();
                }
            }
            else if (key == Common.Keys.Enter)
            {
                if (multiline)
                {
                    if (text.Length < characterLimit)
                    {
                        text = text.Insert(Math.Min(CaretIndex, text.Length), "\n");
                        CaretIndex++;
                        NotifyChanged();
                    }
                }
                else
                {
                    OnSubmit?.Invoke();
                }
            }
            else if (key == Common.Keys.Escape)
            {
                OnEscapePressed?.Invoke();
                Unfocus();
            }
            else if (key == Common.Keys.Up)
            {
                OnArrowUp?.Invoke();
            }
            else if (key == Common.Keys.Down)
            {
                OnArrowDown?.Invoke();
            }
            else if (key == Common.Keys.Left)
            {
                CaretIndex = Math.Max(0, CaretIndex - 1);
            }
            else if (key == Common.Keys.Right)
            {
                CaretIndex = Math.Min(text.Length, CaretIndex + 1);
            }
            else if (key == Common.Keys.Home)
            {
                CaretIndex = 0;
            }
            else if (key == Common.Keys.End)
            {
                CaretIndex = text.Length;
            }
            else if (!char.IsControl(c) && text.Length < characterLimit)
            {
                text = text.Insert(Math.Min(CaretIndex, text.Length), c.ToString());
                CaretIndex++;
                NotifyChanged();
            }
        }

        // Hold-repeat backspace
        var backDown = kb.IsKeyDown(Common.Keys.Back);
        if (backDown && !_backHeld)
        {
            _backHeld = true;
            _backHoldTimer = 0f;
        }
        else if (backDown && _backHeld)
        {
            _backHoldTimer += 0.016f;
            if (_backHoldTimer > 0.5f && (int)(_backHoldTimer * 20f) % 3 == 0 && text.Length > 0)
            {
                if (CaretIndex > 0)
                {
                    text = text.Remove(Math.Min(CaretIndex, text.Length) - 1, 1);
                    CaretIndex = Math.Max(0, CaretIndex - 1);
                    NotifyChanged();
                }
            }
        }
        else if (!backDown)
        {
            _backHeld = false;
        }

        if (focused != _wasFocused)
        {
            _wasFocused = focused;
            if (focused)
                CaretIndex = text.Length;
        }
    }

    /// <summary>Optional handlers for Up/Down arrow keys (e.g. console history).</summary>
    public Action OnArrowUp;
    public Action OnArrowDown;

    /// <summary>Fired on Enter; the field keeps focus for consecutive entries.</summary>
    public Action OnSubmit;

    /// <summary>Fired on Escape before unfocusing.</summary>
    public Action OnEscapePressed;

    public void Focus()
    {
        focused = true;
        CaretIndex = text.Length;
        UIManager.FocusedInputField = this;
    }

    public void Unfocus()
    {
        if (!focused) return;
        focused = false;
        UIManager.FocusedInputField = null;
        OnEndEdit?.Invoke(text);
    }

    /// <summary>Commits without losing focus (used by the console input).</summary>
    public void Submit()
    {
        OnSubmit?.Invoke();
    }

    /// <summary>
    /// Number of visual rows the text [start, end) occupies at the given font
    /// size when wrapped at maxTextW. Word wrap only breaks at spaces, matching
    /// the game's DrawText wordWrap behavior.
    /// </summary>
    private static int WrappedRowCount(string text, int start, int end, float size, float maxTextW)
    {
        if (start >= end) return 1;
        if (maxTextW <= 0f) return 1;

        int rows = 1;
        float lineW = 0f;
        int lastSpace = -1;
        float spaceW = 0f;

        for (int i = start; i < end; i++)
        {
            char c = text[i];
            if (c == '\n')
            {
                rows++;
                lineW = 0f;
                lastSpace = -1;
                continue;
            }

            var sb = new StringBuilder(1);
            sb.Append(c);
            float cw = Menumancer.hud.Text.GetStringSpace(sb, size, null, 0);

            if (char.IsWhiteSpace(c))
            {
                lastSpace = i;
                spaceW = lineW;
            }

            if (lineW + cw > maxTextW)
            {
                if (lastSpace >= start && lastSpace < i)
                {
                    // wrap at the last space, restart measuring after it
                    rows++;
                    lineW = lineW - spaceW;
                    lastSpace = -1;
                }
                else
                {
                    rows++;
                    lineW = 0f;
                }
            }
            lineW += cw;
        }

        return rows;
    }

    private void NotifyChanged()
    {
        OnValueChanged?.Invoke(text);
    }
}

public class Toggle : UIBehaviour
{
    public bool isOn;
    public bool interactable = true;
    public Color onColor = new(0.2f, 0.55f, 0.25f, 1f);
    public Color offColor = new(0.12f, 0.12f, 0.12f, 1f);

    public event Action<bool> OnValueChanged;

    public override void Draw(float scale)
    {
        if (!enabled || !ActiveInHierarchy) return;
        var rect = AbsoluteRect;
        if (rect.Width <= 0 || rect.Height <= 0) return;

        // Read-only toggles render dimmed so it is obvious they cannot be
        // changed (e.g. get-only properties like CanPlayerOnline).
        var bg = isOn ? onColor : offColor;
        if (!interactable)
        {
            bg = new Color(bg.R / 255f * 0.45f, bg.G / 255f * 0.45f, bg.B / 255f * 0.45f, 1f);
        }
        // Small box: plain fill so the frame stays inside the row (the game's
        // 9-slice borders would overflow an 18px box).
        SpriteTools.sprite.Draw(ProjectMage.Game1.nullTex,
            new Common.Rectangle((int)(rect.X * scale), (int)(rect.Y * scale),
                Math.Max(1, (int)(rect.Width * scale)), Math.Max(1, (int)(rect.Height * scale))),
            bg);

        // Clear checkmark so on/off is obvious at a glance. The check glyph
        // is centered horizontally, and vertically it sits 5px below the box
        // center (the box was nudged up 5px, so the glyph comes back down to
        // the row text line).
        if (isOn)
        {
            var check = new StringBuilder("x");
            Menumancer.hud.Text.DrawText(check,
                new Vector2((rect.X + rect.Width / 2f) * scale, (rect.Y + rect.Height * 0.5f + 5f) * scale),
                interactable ? Color.White : new Color(0.6f, 0.6f, 0.6f, 1f), 0.5f, 1);
        }
    }

    public override void Update()
    {
        if (!enabled || !ActiveInHierarchy || !interactable) return;
        if (UIManager.Clicked && UIManager.MouseOver(AbsoluteRect))
        {
            isOn = !isOn;
            OnValueChanged?.Invoke(isOn);
        }
    }
}

public class Dropdown : UIBehaviour
{
    public List<string> options = [];
    public int selectedIndex;
    public bool interactable = true;
    public int fontSize = 14;
    public bool IsOpen { get; private set; }

    private float _openTimer;
    private int _hoverIndex = -1;

    public event Action<int> OnValueChanged;

    public string SelectedOption =>
        selectedIndex >= 0 && selectedIndex < options.Count ? options[selectedIndex] : "";

    public override void Draw(float scale)
    {
        if (!enabled || !ActiveInHierarchy) return;
        var rect = AbsoluteRect;

        Menumancer.UIFormat.UIRender.DrawRect(
            new Common.Rectangle((int)(rect.X * scale), (int)(rect.Y * scale),
                Math.Max(1, (int)(rect.Width * scale)), Math.Max(1, (int)(rect.Height * scale))),
            0.9f, 1, 0.4f, 1f, Menumancer.UIFormat.UIRender.interfaceTex);

        if (!string.IsNullOrEmpty(SelectedOption))
        {
            var sb = new StringBuilder(SelectedOption);
            var size = fontSize / 14f * 0.6f;
            Menumancer.hud.Text.DrawText(sb, new Vector2((rect.X + 8) * scale, (rect.Y + rect.Height * 0.72f) * scale),
                Color.White, size, 0);
        }

        // Dropdown arrow (chevron drawn as text)
        var arrow = new StringBuilder("v");
        Menumancer.hud.Text.DrawText(arrow, new Vector2((rect.Right - 14) * scale, (rect.Y + rect.Height * 0.72f) * scale),
            Color.White, 0.5f, 0);

        // Open option list
        if (IsOpen)
        {
            var listRect = GetListRect();
            Menumancer.UIFormat.UIRender.DrawRect(
                new Common.Rectangle((int)(listRect.X * scale), (int)(listRect.Y * scale),
                    (int)(listRect.Width * scale), (int)(listRect.Height * scale)),
                0.95f, 1, 0.35f, 1f, Menumancer.UIFormat.UIRender.interfaceTex);

            for (var i = 0; i < options.Count; i++)
            {
                var itemY = listRect.Y + i * ItemHeight;
                if (i == _hoverIndex)
                {
                    Menumancer.UIFormat.UIRender.DrawRect(
                        new Common.Rectangle((int)(listRect.X * scale), (int)(itemY * scale),
                            (int)(listRect.Width * scale), (int)(ItemHeight * scale)),
                        1f, 8, 0.8f, 1f, Menumancer.UIFormat.UIRender.interfaceTex);
                }

                var itemSb = new StringBuilder(options[i]);
                Menumancer.hud.Text.DrawText(itemSb,
                    new Vector2((listRect.X + 8) * scale, (itemY + ItemHeight * 0.72f) * scale),
                    i == selectedIndex ? Color.Yellow : Color.White,
                    fontSize / 14f * 0.6f, 0);
            }
        }
    }

    public override void Update()
    {
        if (!enabled || !ActiveInHierarchy || !interactable) return;

        if (IsOpen)
        {
            _openTimer -= 0.016f;

            // Track hover for highlight while open
            var listRect = GetListRect();
            if (UIManager.MouseOver(listRect))
            {
                var hov = (int)((UIManager.MousePos.Y - listRect.Y) / ItemHeight);
                _hoverIndex = hov >= 0 && hov < options.Count ? hov : -1;
            }

            if (_openTimer <= 0f && UIManager.Clicked)
            {
                var over = UIManager.MouseOver(listRect);
                if (over)
                {
                    var idx = (int)((UIManager.MousePos.Y - listRect.Y) / ItemHeight);
                    if (idx >= 0 && idx < options.Count)
                    {
                        selectedIndex = idx;
                        OnValueChanged?.Invoke(selectedIndex);
                    }
                }
                Close();
            }
            return;
        }

        if (UIManager.Clicked && UIManager.MouseOver(AbsoluteRect))
            Open();
    }

    private const int ItemHeight = 24;

    private UIRect GetListRect()
    {
        var rect = AbsoluteRect;
        return new UIRect(rect.X, rect.Y, rect.Width, Math.Max(rect.Height, options.Count * ItemHeight));
    }

    public void Open()
    {
        IsOpen = true;
        _openTimer = 0.15f; // ignore clicks for a moment so the open click is not consumed
        _hoverIndex = selectedIndex;
    }

    public void Close()
    {
        IsOpen = false;
    }
}

public class Slider : UIBehaviour
{
    public float minValue;
    public float maxValue = 1f;
    public float value;
    public bool interactable = true;

    public event Action<float> OnValueChanged;

    public override void Draw(float scale)
    {
        if (!enabled || !ActiveInHierarchy) return;
        var rect = AbsoluteRect;

        Menumancer.UIFormat.UIRender.DrawRect(
            new Common.Rectangle((int)(rect.X * scale), (int)(rect.Y * scale), Math.Max(1, (int)(rect.Width * scale)), 6),
            0.5f, 1, 0.5f, 1f, Menumancer.UIFormat.UIRender.interfaceTex);

        var t = maxValue > minValue ? (value - minValue) / (maxValue - minValue) : 0f;
        t = Math.Max(0f, Math.Min(1f, t));
        var knobX = (int)((rect.X + rect.Width * t) * scale) - 6;

        Menumancer.UIFormat.UIRender.DrawRect(
            new Common.Rectangle(knobX, (int)((rect.Y - 5) * scale), 12, 16),
            1f, 8, 0.8f, 1f, Menumancer.UIFormat.UIRender.interfaceTex);
    }

    public override void Update()
    {
        if (!enabled || !ActiveInHierarchy || !interactable) return;
        var rect = AbsoluteRect;
        if (UIManager.MouseOver(rect) && UIManager.MouseDown)
        {
            var t = (UIManager.MousePos.X - rect.X) / Math.Max(1f, rect.Width);
            t = Math.Max(0f, Math.Min(1f, t));
            var newVal = minValue + (maxValue - minValue) * t;
            if (Math.Abs(newVal - value) > 0.0001f)
            {
                value = newVal;
                OnValueChanged?.Invoke(value);
            }
        }
    }
}
