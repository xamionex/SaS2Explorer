using System.Collections.Generic;
using Color = Common.Color;

namespace SaS2Explorer.UI;

/// <summary>Base for layout group components.</summary>
public abstract class LayoutGroup : UIBehaviour
{
    public TextAnchor anchor = TextAnchor.UpperLeft;
    public Vector4 padding = new(0, 0, 0, 0); // left, top, right, bottom
    public int spacing;
    public bool expandWidth = true;
    public bool expandHeight;

    public override void Draw(float scale)
    {
        // Layout groups do not draw themselves
    }

    /// <summary>Positions children based on the layout rules.</summary>
    public abstract void ApplyLayout(List<UIObject> children);

    /// <summary>
    /// True when a child has an explicitly assigned size (any dimension
    /// non-zero). Explicitly sized children are left untouched by the layout
    /// pass, so manual row/column layouts stay exactly where set.
    /// </summary>
    protected static bool IsExplicitlyPositioned(UIObject obj)
        => obj.Rect.Width > 0 || obj.Rect.Height > 0;

    /// <summary>Total inner width available for children.</summary>
    protected int InnerWidth => Rect.Width - (int)padding.X - (int)padding.Z;

    /// <summary>Total inner height available for children.</summary>
    protected int InnerHeight => Rect.Height - (int)padding.Y - (int)padding.W;

    /// <summary>Total width required by children with the current spacing.</summary>
    protected int ContentWidth(List<UIObject> children)
    {
        var total = (int)padding.X + (int)padding.Z;
        for (var i = 0; i < children.Count; i++)
        {
            if (!children[i].Active) continue;
            if (i > 0) total += spacing;
            total += GetWidth(children[i]);
        }
        return total;
    }

    /// <summary>Total height required by children with the current spacing.</summary>
    protected int ContentHeight(List<UIObject> children)
    {
        var total = (int)padding.Y + (int)padding.W;
        for (var i = 0; i < children.Count; i++)
        {
            if (!children[i].Active) continue;
            if (i > 0) total += spacing;
            total += GetHeight(children[i]);
        }
        return total;
    }

    protected static int GetWidth(UIObject obj)
    {
        var el = obj.GetComponent<LayoutElement>();
        if (el != null && el.preferredWidth > 0) return el.preferredWidth;
        if (obj.Rect.Width > 0) return obj.Rect.Width;
        return (int)obj.PreferredSize.X;
    }

    protected static int GetHeight(UIObject obj)
    {
        var el = obj.GetComponent<LayoutElement>();
        if (el != null && el.preferredHeight > 0) return el.preferredHeight;
        if (obj.Rect.Height > 0) return obj.Rect.Height;
        return (int)obj.PreferredSize.Y;
    }
}

public class VerticalLayoutGroup : LayoutGroup
{
    public override void ApplyLayout(List<UIObject> children)
    {
        var x = Rect.X + (int)padding.X;
        var y = Rect.Y + (int)padding.Y;

        // Total content height determines if we expand children widths to fill
        var contentH = ContentHeight(children);
        var stretch = expandHeight && contentH < InnerHeight && children.Count > 0;

        var total = 0;
        foreach (var c in children)
        {
            if (!c.Active) continue;
            total += GetHeight(c);
        }
        total += spacing * (children.Count - 1);
        var extra = stretch ? (InnerHeight - total) / children.Count : 0;

        foreach (var c in children)
        {
            if (!c.Active) continue;
            // Explicitly positioned children keep their rects; auto-layout
            // only applies to children that have not been placed manually.
            if (IsExplicitlyPositioned(c)) continue;

            var w = GetWidth(c);
            if (expandWidth) w = InnerWidth;

            var h = GetHeight(c) + extra;
            c.Rect = new UIRect(x, y, w, h);
            c.RebuildLayout();
            y += h + spacing;
        }
    }
}

public class HorizontalLayoutGroup : LayoutGroup
{
    public override void ApplyLayout(List<UIObject> children)
    {
        var x = Rect.X + (int)padding.X;
        var y = Rect.Y + (int)padding.Y;

        var contentW = ContentWidth(children);
        var stretch = expandWidth && contentW < InnerWidth && children.Count > 0;

        var total = 0;
        foreach (var c in children)
        {
            if (!c.Active) continue;
            total += GetWidth(c);
        }
        total += spacing * (children.Count - 1);
        var extra = stretch ? (InnerWidth - total) / children.Count : 0;

        foreach (var c in children)
        {
            if (!c.Active) continue;
            // Respects explicitly positioned children.
            if (IsExplicitlyPositioned(c)) continue;

            var w = GetWidth(c) + extra;
            var h = GetHeight(c);
            if (expandHeight) h = InnerHeight;

            c.Rect = new UIRect(x, y, w, h);
            c.RebuildLayout();
            x += w + spacing;
        }
    }
}

public class LayoutElement : UIBehaviour
{
    public int minWidth;
    public int minHeight;
    public int preferredWidth;
    public int preferredHeight;
    public int flexibleWidth;
    public int flexibleHeight;
    public bool ignoreLayout;

    public override void Draw(float scale)
    {
        // No drawing
    }
}

/// <summary>Padding struct (X=left, Y=top, Z=right, W=bottom).</summary>
public struct Vector4
{
    public float X, Y, Z, W;

    public Vector4(float x, float y, float z, float w)
    {
        X = x; Y = y; Z = z; W = w;
    }
}
