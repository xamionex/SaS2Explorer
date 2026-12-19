using System;
using System.Text;
using Common;
using SaS2Explorer.Utility;
using Color = Common.Color;
using Vector2 = Common.Vector2;

namespace SaS2Explorer.UI;

public enum TextAnchor
{
    UpperLeft,
    UpperCenter,
    UpperRight,
    MiddleLeft,
    MiddleCenter,
    MiddleRight,
    LowerLeft,
    LowerCenter,
    LowerRight
}

public enum HorizontalWrapMode
{
    Wrap,
    Overflow
}

public enum FontStyle
{
    Normal,
    Bold,
    Italic,
    BoldAndItalic
}

/// <summary>
/// Glyph-text label rendered with the game's Text.DrawText. Text may contain
/// the game's inline color markup chars (U+02EF etc.) for coloring.
/// </summary>
public class Text : UIBehaviour
{
    public string text = "";
    public int fontSize = 14;
    public TextAnchor alignment = TextAnchor.UpperLeft;
    public Color color = Color.White;
    public FontStyle fontStyle = FontStyle.Normal;
    public HorizontalWrapMode horizontalOverflow = HorizontalWrapMode.Overflow;

    private const float LINE_HEIGHT = 34f; // glyph row height at scale 1

    /// <summary>
    /// Converts Unity-style rich text tags to the game's inline color markup
    /// chars (U+02EF yellow, U+02F2 blue, U+02F6 green, U+02EC red, U+02F4
    /// gray, U+02F0 reset). The game's DrawText renders those chars as colors;
    /// unknown tags are stripped.
    /// </summary>
    public static string ConvertRichText(string input)
    {
        if (string.IsNullOrEmpty(input) || input.IndexOf('<') < 0)
            return input;

        var sb = new StringBuilder(input.Length);
        int i = 0;
        while (i < input.Length)
        {
            char c = input[i];
            if (c == '<')
            {
                int end = input.IndexOf('>', i);
                if (end < 0)
                {
                    sb.Append(input, i, input.Length - i);
                    break;
                }
                string tag = input.Substring(i + 1, end - i - 1).Trim();
                string lower = tag.ToLowerInvariant();
                if (lower is "i" or "/i" or "b" or "/b" or "/size" || lower.StartsWith("size="))
                {
                    // Italic, bold and size are unsupported, so these tags are dropped.
                }
                else if (lower == "/color")
                {
                    sb.Append(SignatureHighlighter.CLOSE_COLOR);
                }
                else if (lower.StartsWith("color="))
                {
                    string name = lower.Substring(6).Trim('#');
                    switch (name)
                    {
                        case "grey":
                        case "gray":
                            sb.Append(SignatureHighlighter.GRAY);
                            break;
                        case "red":
                            sb.Append(SignatureHighlighter.RED);
                            break;
                        case "cyan":
                        case "blue":
                            sb.Append(SignatureHighlighter.BLUE);
                            break;
                        case "green":
                            sb.Append(SignatureHighlighter.GREEN);
                            break;
                        case "yellow":
                            sb.Append(SignatureHighlighter.YELLOW);
                            break;
                        default:
                            // hex color: approximate with the closest markup
                            sb.Append(SignatureHighlighter.GRAY);
                            break;
                    }
                }
                else
                {
                    // Not a tag, for example the arguments of a generic type name. Keep it as text.
                    sb.Append(c);
                    i++;
                    continue;
                }

                i = end + 1;
            }
            else
            {
                sb.Append(c);
                i++;
            }
        }
        return sb.ToString();
    }

    public override void Draw(float scale)
    {
        if (!enabled || !ActiveInHierarchy) return;
        if (string.IsNullOrEmpty(text)) return;

        var rect = AbsoluteRect;
        var sb = new StringBuilder(ConvertRichText(text));

        var size = fontSize / 14f * 0.6f;
        var lineH = LINE_HEIGHT * size;
        var loc = new Vector2(rect.X * scale, rect.Y * scale);
        var w = rect.Width * scale;
        var h = rect.Height * scale;

        // Width measurement for alignment (color markup chars are stripped by the game)
        var width = Menumancer.hud.Text.GetStringSpace(sb, size, null, 0);

        switch (alignment)
        {
            case TextAnchor.UpperCenter:
            case TextAnchor.MiddleCenter:
            case TextAnchor.LowerCenter:
                loc.X += (w - width) / 2f;
                break;
            case TextAnchor.UpperRight:
            case TextAnchor.MiddleRight:
            case TextAnchor.LowerRight:
                loc.X += w - width;
                break;
        }

        switch (alignment)
        {
            case TextAnchor.UpperLeft:
            case TextAnchor.UpperCenter:
            case TextAnchor.UpperRight:
                loc.Y += 0f;
                break;
            // Middle anchors place the glyph center at 72% of the row height,
            // matching the buttons/inputs next to them.
            case TextAnchor.MiddleLeft:
            case TextAnchor.MiddleCenter:
            case TextAnchor.MiddleRight:
                loc.Y += h * 0.72f;
                break;
            case TextAnchor.LowerLeft:
            case TextAnchor.LowerCenter:
            case TextAnchor.LowerRight:
                loc.Y += h - lineH;
                break;
        }

        if (rect.Width > 0 && horizontalOverflow == HorizontalWrapMode.Wrap)
            Menumancer.hud.Text.DrawText(sb, loc, color, size, 0, rect.Width * scale, true, true);
        else
            Menumancer.hud.Text.DrawText(sb, loc, color, size, 0);
    }
}

/// <summary>Filled rect drawn with the game's interface atlas box.</summary>
public class Image : UIBehaviour
{
    public Color color = Color.White;
    public int boxIndex = 0; // 0 = BOX_WOOD, 3 = BOX_DIAMONDS, 8 = BOX_SQUARE_ELEGANT
    public float alpha = 1f;

    public override void Draw(float scale)
    {
        if (!enabled || !ActiveInHierarchy) return;
        var rect = AbsoluteRect;
        if (rect.Width <= 0 || rect.Height <= 0) return;

        var brite = color.R / 255f;
        Menumancer.UIFormat.UIRender.DrawRect(
            new Common.Rectangle((int)(rect.X * scale), (int)(rect.Y * scale),
                Math.Max(1, (int)(rect.Width * scale)), Math.Max(1, (int)(rect.Height * scale))),
            alpha, boxIndex, brite, 1f, Menumancer.UIFormat.UIRender.interfaceTex);
    }
}

/// <summary>
/// Clickable button. Drawn as a framed box with centered label. Handles hover
/// and click via the UIManager's input state (game mouse / keyboard focus).
/// </summary>
public class Button : UIBehaviour
{
    public string label = "";
    public Color normalColor = new(0.25f, 0.25f, 0.25f, 1f);
    public Color highlightColor = new(0.45f, 0.45f, 0.45f, 1f);
    public Color textColor = Color.White;
    public int fontSize = 14;
    public bool interactable = true;

    /// <summary>9-slice border scale; smaller for compact row buttons.</summary>
    public float boxScale = 0.25f;

    /// <summary>When true, the label scales down to fit inside the frame.</summary>
    public bool fitTextToBox = true;

    public event Action OnClick;

    public bool Hovered { get; private set; }

    public override void Draw(float scale)
    {
        if (!enabled || !ActiveInHierarchy) return;
        var rect = AbsoluteRect;
        if (rect.Width <= 0 || rect.Height <= 0) return;

        Hovered = UIManager.MouseOver(rect);

        // Plain fill (no 9-slice border): DrawRect's border tiles draw OUTSIDE
        // the rect (16px * scale), spilling into the rows above/below compact
        // row buttons. A flat rect stays exactly inside the box.
        var bg = Hovered ? highlightColor : normalColor;
        SpriteTools.sprite.Draw(ProjectMage.Game1.nullTex,
            new Common.Rectangle((int)(rect.X * scale), (int)(rect.Y * scale),
                Math.Max(1, (int)(rect.Width * scale)), Math.Max(1, (int)(rect.Height * scale))),
            bg);

        if (!string.IsNullOrEmpty(label))
        {
            var sb = new StringBuilder(label);
            var size = fontSize / 14f * 0.6f;
            // Shrink the label if it would overflow the frame (long names like
            // "Update displayed values" or "Instance").
            if (fitTextToBox)
            {
                float textW = Menumancer.hud.Text.GetStringSpace(sb, size, null, 0);
                float boxW = rect.Width * scale;
                if (boxW > 10f && textW > boxW)
                    size *= boxW / textW;
            }
            // loc.Y is the glyph center; 0.72 keeps the text inside the box.
            var loc = new Vector2((rect.X + rect.Width / 2f) * scale, (rect.Y + rect.Height * 0.72f) * scale);
            Menumancer.hud.Text.DrawText(sb, loc, textColor, size, 1);
        }
    }

    public override void Update()
    {
        if (!enabled || !ActiveInHierarchy || !interactable) return;
        // Compute hover directly instead of relying on the previous frame's
        // Draw pass, so clicks register reliably.
        if (UIManager.MouseOver(AbsoluteRect) && UIManager.Clicked)
        {
            UIManager.ConsumeClick();
            OnClick?.Invoke();
        }
    }
}
