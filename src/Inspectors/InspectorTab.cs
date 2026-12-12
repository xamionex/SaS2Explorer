using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.Inspectors
{
    public class InspectorTab : IPooledObject
    {
        public UIObject UIRoot { get; set; }
        public float DefaultHeight => 25f;

        public ButtonRef TabButton;
        public Text TabText;
        public ButtonRef CloseButton;

        private static readonly Color enabledTabColor = new(0.15f, 0.22f, 0.15f);
        private static readonly Color disabledTabColor = new(0.13f, 0.13f, 0.13f);

        public void SetTabColor(bool active)
        {
            Color color = active ? enabledTabColor : disabledTabColor;
            TabButton.Button.normalColor = color;
            TabButton.Button.highlightColor = color;
        }

        public UIObject CreateContent(UIObject parent)
        {
            // Build into the pool-provided root; never create a second object
            // (the first would linger in the navbar as an empty placeholder
            // and break tab layout).
            UIRoot = parent;
            if (TabButton != null)
                return UIRoot; // already built

            UIRoot.Rect = new UIRect(0, 0, 260, 25);

            TabButton = UIFactory.CreateButton(UIRoot, "TabButton", "");
            TabButton.GameObject.Rect = new UIRect(0, 1, 225, 23);

            TabText = TabButton.GameObject.AddComponent<Text>();
            TabText.text = TabButton.Text;
            TabText.fontSize = 12;
            TabText.alignment = TextAnchor.MiddleLeft;
            TabText.gameObject.Rect = new UIRect(0, 0, 225, 23);

            CloseButton = UIFactory.CreateButton(UIRoot, "CloseButton", "X", new Color(0.15f, 0.15f, 0.15f, 1));
            CloseButton.GameObject.Rect = new UIRect(230, 1, 28, 23);
            CloseButton.Button.textColor = Color.Red;

            return UIRoot;
        }

        public void OnBorrowedFromPool(object owner) { }

        public void OnReturnToPool()
        {
            // The tab is pooled: clear the widget refs so the next borrow
            // rebuilds the UI. Without this, CreateContent early-returns on
            // the stale TabButton and the new tab is invisible.
            TabButton = null;
            TabText = null;
            CloseButton = null;
        }
    }
}
