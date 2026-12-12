using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.Hooks
{
    public class HookCell : ICell
    {
        public bool Enabled => UIRoot != null && UIRoot.ActiveInHierarchy();

        public UIObject UIRoot { get; set; }
        public int CurrentDataIndex { get; set; }

        public float DefaultHeight => 30;

        public Text MethodNameLabel;
        public ButtonRef EditPatchButton;
        public ButtonRef ToggleActiveButton;
        public ButtonRef DeleteButton;

        public int CurrentDisplayedIndex;

        private void OnToggleActiveClicked()
        {
            HookList.EnableOrDisableHookClicked(CurrentDisplayedIndex);
        }

        private void OnDeleteClicked()
        {
            HookList.DeleteHookClicked(CurrentDisplayedIndex);
        }

        private void OnEditPatchClicked()
        {
            HookList.EditPatchClicked(CurrentDisplayedIndex);
        }

        public UIObject CreateContent(UIObject parent)
        {
            UIRoot = parent;
            if (MethodNameLabel != null)
                return UIRoot; // already built

            // The pool sizes the cell to the content width; buttons are
            // right-aligned inside it so they never overflow the panel.
            UIRoot.Rect = new UIRect(0, 0, 700, 30);

            MethodNameLabel = UIFactory.CreateLabel(UIRoot, "MethodName", "NOT SET", TextAnchor.MiddleLeft);
            MethodNameLabel.gameObject.Rect = new UIRect(4, 2, 480, 26);

            ToggleActiveButton = UIFactory.CreateButton(UIRoot, "ToggleActiveBtn", "On", new Color(0.15f, 0.2f, 0.15f));
            ToggleActiveButton.GameObject.Rect = new UIRect(490, 3, 60, 24);
            ToggleActiveButton.OnClick += OnToggleActiveClicked;

            EditPatchButton = UIFactory.CreateButton(UIRoot, "EditButton", "Edit", new Color(0.15f, 0.15f, 0.15f));
            EditPatchButton.GameObject.Rect = new UIRect(556, 3, 60, 24);
            EditPatchButton.OnClick += OnEditPatchClicked;

            DeleteButton = UIFactory.CreateButton(UIRoot, "DeleteButton", "X", new Color(0.2f, 0.15f, 0.15f));
            DeleteButton.GameObject.Rect = new UIRect(622, 3, 40, 24);
            DeleteButton.OnClick += OnDeleteClicked;

            return UIRoot;
        }

        public void Disable()
        {
            UIRoot?.SetActive(false);
        }

        public void Enable()
        {
            UIRoot?.SetActive(true);
        }

        public void SetData(int index) { }
    }
}
