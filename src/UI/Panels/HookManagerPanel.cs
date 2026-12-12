using SaS2Explorer.Hooks;
using SaS2Explorer.UI;

namespace SaS2Explorer.UI.Panels
{
    public class HookManagerPanel : PanelBase
    {
        public static HookManagerPanel Instance { get; private set; }

        public enum Pages
        {
            ClassMethodSelector,
            HookSourceEditor,
        }

        public static HookCreator hookCreator;
        public static HookList hookList;

        public Pages CurrentPage { get; private set; } = Pages.ClassMethodSelector;

        public HookManagerPanel() : base()
        {
            Instance = this;
        }

        public void SetPage(Pages page)
        {
            switch (page)
            {
                case Pages.ClassMethodSelector:
                    HookCreator.AddHooksRoot?.SetActive(true);
                    HookCreator.EditorRoot?.SetActive(false);
                    // Restore the two-column layout and put the editor back
                    // inside the right group.
                    if (HookCreator.EditorRoot != null)
                        HookCreator.EditorRoot.parent = _rightGroup;
                    if (_leftGroup != null) _leftGroup.SetActive(true);
                    if (_rightGroup != null) _rightGroup.SetActive(true);
                    break;

                case Pages.HookSourceEditor:
                    HookCreator.AddHooksRoot?.SetActive(false);
                    HookCreator.EditorRoot?.SetActive(true);
                    // Fullscreen the editor: hide the left column and reparent
                    // the editor to the panel root so its rect is panel-relative
                    // (it was inside the right group at x=780, which pushed it
                    // offscreen).
                    if (_leftGroup != null) _leftGroup.SetActive(false);
                    if (_rightGroup != null) _rightGroup.SetActive(true);
                    if (HookCreator.EditorRoot != null)
                    {
                        HookCreator.EditorRoot.parent = ContentRoot;
                        HookCreator.EditorRoot.Rect = new UIRect(0, 0, 1900, 1000);
                    }
                    break;
            }

            CurrentPage = page;
        }

        private UIObject _leftGroup;
        private UIObject _rightGroup;

        public override void Construct()
        {
            hookList = new();
            hookCreator = new();

            // Left group: current hooks
            _leftGroup = new UIObject("LeftGroup", ContentRoot);
            _leftGroup.Rect = new UIRect(10, 10, 740, 980);
            hookList.ConstructUI(_leftGroup);

            // Right group: add hooks + editor
            _rightGroup = new UIObject("RightGroup", ContentRoot);
            _rightGroup.Rect = new UIRect(780, 10, 1120, 980);
            hookCreator.ConstructAddHooksView(_rightGroup);
            hookCreator.ConstructEditor(_rightGroup);
            HookCreator.EditorRoot.SetActive(false);
        }
    }
}
