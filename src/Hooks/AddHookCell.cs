using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.Hooks
{
    public class AddHookCell : ICell
    {
        public bool Enabled => UIRoot != null && UIRoot.ActiveInHierarchy();

        public UIObject UIRoot { get; set; }
        public int CurrentDataIndex { get; set; }

        public float DefaultHeight => 30;

        public Text MethodNameLabel;
        public ButtonRef HookButton;

        public int CurrentDisplayedIndex;

        private void OnHookClicked()
        {
            HookCreator.AddHookClicked(CurrentDisplayedIndex);
        }

        public void Enable()
        {
            this.UIRoot?.SetActive(true);
        }

        public void Disable()
        {
            this.UIRoot?.SetActive(false);
        }

        public void SetData(int index) { }

        public UIObject CreateContent(UIObject parent)
        {
            UIRoot = parent;
            if (HookButton != null)
                return UIRoot; // already built

            UIRoot.Rect = new UIRect(0, 0, 1800, 30);

            HookButton = UIFactory.CreateButton(UIRoot, "HookButton", "Hook", new Color(0.2f, 0.25f, 0.2f));
            HookButton.GameObject.Rect = new UIRect(4, 3, 100, 24);
            HookButton.OnClick += OnHookClicked;

            MethodNameLabel = UIFactory.CreateLabel(UIRoot, "MethodName", "NOT SET", TextAnchor.MiddleLeft);
            MethodNameLabel.gameObject.Rect = new UIRect(120, 2, 1650, 26);

            return UIRoot;
        }
    }
}
