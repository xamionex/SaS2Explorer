using HarmonyLib;
using System.Collections.Specialized;
using SaS2Explorer.UI;
using SaS2Explorer.UI.Panels;
using SaS2Explorer.Utility;
using Color = Common.Color;

namespace SaS2Explorer.Hooks
{
    public class HookList : ICellPoolDataSource<HookCell>
    {
        public int ItemCount => currentHooks.Count;

        public float GetItemHeight(int index) => 0f;


        internal static readonly HashSet<string> hookedSignatures = new();
        internal static readonly OrderedDictionary currentHooks = new();

        internal static UIObject UIRoot;
        internal static ScrollPool<HookCell> HooksScrollPool;

        public static void EnableOrDisableHookClicked(int index)
        {
            HookInstance hook = (HookInstance)currentHooks[index];
            hook.TogglePatch();

            HooksScrollPool?.Refresh(true, false);
        }

        public static void DeleteHookClicked(int index)
        {
            HookInstance hook = (HookInstance)currentHooks[index];

            if (HookCreator.CurrentEditedHook == hook)
                HookCreator.EditorInputCancel();

            hook.Unpatch();
            currentHooks.RemoveAt(index);
            hookedSignatures.Remove(hook.TargetMethod.FullDescription());

            HooksScrollPool?.Refresh(true, false);
        }

        public static void EditPatchClicked(int index)
        {
            HookManagerPanel.Instance?.SetPage(HookManagerPanel.Pages.HookSourceEditor);
            HookInstance hook = (HookInstance)currentHooks[index];
            HookCreator.SetEditedHook(hook);
        }

        // Set current hook cell

        public void OnCellBorrowed(HookCell cell)
        {
            cell.CreateContent(cell.UIRoot);
        }

        public void SetCell(HookCell cell, int index)
        {
            if (index >= currentHooks.Count)
            {
                cell.Disable();
                return;
            }

            cell.CurrentDisplayedIndex = index;
            HookInstance hook = (HookInstance)currentHooks[index];

            cell.MethodNameLabel.text = SignatureHighlighter.ParseMethod(hook.TargetMethod);

            cell.ToggleActiveButton.Text = hook.Enabled ? "On" : "Off";
            cell.ToggleActiveButton.Button.normalColor = hook.Enabled ? new Color(0.15f, 0.2f, 0.15f) : new Color(0.2f, 0.2f, 0.15f);
        }

        // UI

        internal void ConstructUI(UIObject leftGroup)
        {
            UIRoot = UIFactory.CreateUIObject("CurrentHooksPanel", leftGroup);
            UIRoot.Rect = new UIRect(0, 0, 700, 800);

            Text hooksLabel = UIFactory.CreateLabel(UIRoot, "HooksLabel", "Current Hooks", TextAnchor.MiddleCenter);
            hooksLabel.gameObject.Rect = new UIRect(0, 4, 700, 30);

            HooksScrollPool = UIFactory.CreateScrollPool<HookCell>(UIRoot, "HooksScrollPool",
                out _, out _);
            HooksScrollPool.Viewport.Rect = new UIRect(4, 40, 692, 750);
            HooksScrollPool.Content.Rect = new UIRect(0, 0, 692, 750);
            HooksScrollPool.CellHeight = 30f;
            HooksScrollPool.Initialize();
            HooksScrollPool.SetDataSource(this);
        }
    }
}
