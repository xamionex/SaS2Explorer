using System;
using System.Collections.Generic;
using Color = Common.Color;
using Vector2 = Common.Vector2;

namespace SaS2Explorer.UI;

/// <summary>
/// A UI element in the SaS2Explorer widget tree. Layout is in virtual 1080p
/// coordinates; UIManager scales to the actual viewport when drawing.
/// </summary>
public class UIObject
{
    public string name;

    private UIObject _parent;
    private readonly List<UIObject> _children = [];

    /// <summary>
    /// Parent object. Setting this reparents correctly (removes from the old
    /// parent's children, adds to the new one), so trees always stay in sync
    /// with the draw recursion.
    /// </summary>
    public UIObject parent
    {
        get => _parent;
        set
        {
            if (_parent == value) return;
            _parent?.children.Remove(this);
            _parent = value;
            value?.children.Add(this);
        }
    }

    public List<UIObject> children => _children;

    public UIRect Rect = new(0, 0, 0, 0);
    public bool Active = true;
    public Vector2 PreferredSize = new(0, 0);

    private readonly List<UIBehaviour> _components = [];

    public UIObject(string name, UIObject parent)
    {
        this.name = name;
        this.parent = parent;
    }

    public T AddComponent<T>() where T : UIBehaviour, new()
    {
        var c = new T { gameObject = this };
        _components.Add(c);
        return c;
    }

    public T GetComponent<T>() where T : UIBehaviour
    {
        foreach (var c in _components)
            if (c is T t) return t;
        return null;
    }

    public T GetComponentInChildren<T>() where T : UIBehaviour
    {
        var c = GetComponent<T>();
        if (c != null) return c;
        foreach (var child in children)
        {
            c = child.GetComponentInChildren<T>();
            if (c != null) return c;
        }
        return null;
    }

    public List<UIBehaviour> GetComponents() => _components;

    public void Destroy()
    {
        parent?.children.Remove(this);
        foreach (var child in children.ToArray())
            child.Destroy();
        children.Clear();
        _components.Clear();
    }

    public void SetActive(bool active)
    {
        Active = active;
        if (!active)
            UIManager.HoveredObject = null;
    }

    /// <summary>Draw this object and its active children.</summary>
    public void Draw(float scale)
    {
        if (!Active) return;
        // Snapshot: drawing can destroy objects (e.g. a click handler closing
        // a panel), which mutates these lists mid-iteration.
        foreach (var c in _components.ToArray())
            c.Draw(scale);
        foreach (var child in children.ToArray())
            child.Draw(scale);
    }

    public bool ActiveInHierarchy()
    {
        var obj = this;
        while (obj != null)
        {
            if (!obj.Active) return false;
            obj = obj.parent;
        }
        return true;
    }

    /// <summary>Absolute (screen, virtual coords) rect of this object.</summary>
    public UIRect GetAbsoluteRect()
    {
        if (parent == null) return Rect;
        var pr = parent.GetAbsoluteRect();
        return new UIRect(pr.X + Rect.X, pr.Y + Rect.Y, Rect.Width, Rect.Height);
    }

    /// <summary>Recursively recompute layout based on layout-group components.</summary>
    public void RebuildLayout()
    {
        if (!Active) return;
        foreach (var child in children.ToArray())
            child.RebuildLayout();

        var group = GetComponent<LayoutGroup>();
        group?.ApplyLayout(children);
    }
}

public abstract class UIBehaviour
{
    public UIObject gameObject;
    public bool enabled = true;

    public UIRect Rect => gameObject.Rect;
    public UIRect AbsoluteRect => gameObject.GetAbsoluteRect();
    public bool ActiveInHierarchy => gameObject.ActiveInHierarchy();

    /// <summary>Returns the owning UIObject (for code that writes widget.gameObject.Rect).</summary>
    public UIObject GameObject => gameObject;

    /// <summary>Convenience: sets the owning object's rect directly.</summary>
    public UIRect UIRect
    {
        get => gameObject.Rect;
        set => gameObject.Rect = value;
    }

    public void SetActive(bool active) => gameObject.SetActive(active);

    public abstract void Draw(float scale);

    /// <summary>Optional per-frame update (input processing etc).</summary>
    public virtual void Update() { }
}

/// <summary>Integer rect in virtual coordinates.</summary>
public struct UIRect
{
    public int X, Y, Width, Height;
    public int Right => X + Width;
    public int Bottom => Y + Height;

    public UIRect(int x, int y, int w, int h)
    {
        X = x; Y = y; Width = w; Height = h;
    }

    public bool Contains(Vector2 p)
        => p.X >= X && p.X <= Right && p.Y >= Y && p.Y <= Bottom;
}
