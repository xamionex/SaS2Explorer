using Color = Common.Color;

namespace SaS2Explorer.UI;

/// <summary>
/// Base class for explorer panels, mirroring UniverseLib.UI.Panels.PanelBase.
/// Each panel owns a UIObject tree rooted at UIRoot.
/// </summary>
public abstract class PanelBase
{
    public string Name { get; set; }
    public UIObject UIRoot { get; protected set; }
    public UIObject ContentRoot { get; protected set; }

    public bool Enabled { get; private set; }

    protected PanelBase()
    {
        UIRoot = new UIObject("Panel_" + GetType().Name, null);
        ContentRoot = new UIObject("Content_" + GetType().Name, UIRoot);
    }

    /// <summary>
    /// Fills the panel rect. Called by UIManager.RegisterPanel after the root
    /// rect is assigned, so ContentRoot children resolve correct absolute coords.
    /// </summary>
    public void SetPanelRect(UIRect rect)
    {
        UIRoot.Rect = rect;
        ContentRoot.Rect = new UIRect(0, 0, rect.Width, rect.Height);
    }

    /// <summary>Build the panel's widget tree. Called once at registration.</summary>
    public abstract void Construct();

    /// <summary>Per-frame update.</summary>
    public virtual void Update() { }

    /// <summary>
    /// Optional custom draw pass (called for the active panel after the widget
    /// tree is drawn). Used by panels that render text rows manually, e.g. LogPanel.
    /// </summary>
    public virtual void DrawContent(float scale) { }

    public void SetActive(bool active)
    {
        if (Enabled == active) return;
        Enabled = active;
        UIRoot.SetActive(active);
        if (active)
            OnEnable();
        else
            OnDisable();
    }

    protected virtual void OnEnable() { }
    protected virtual void OnDisable() { }
}
