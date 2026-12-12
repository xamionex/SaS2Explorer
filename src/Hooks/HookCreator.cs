using HarmonyLib;
using SaS2Explorer.CSConsole;
using SaS2Explorer.Runtime;
using SaS2Explorer.UI;
using SaS2Explorer.UI.Panels;
using SaS2Explorer.Utility;
using Color = Common.Color;

namespace SaS2Explorer.Hooks
{
    /// <summary>
    /// Method selector and patch-source editor for creating Harmony hooks.
    /// Game-native UI port of the UnityExplorer HookCreator.
    /// </summary>
    public class HookCreator : ICellPoolDataSource<AddHookCell>
    {
        public int ItemCount => filteredEligibleMethods.Count;

        public float GetItemHeight(int index) => 0f;


        static readonly List<MethodInfo> currentAddEligibleMethods = new();
        static readonly List<MethodInfo> filteredEligibleMethods = new();
        static readonly List<string> currentEligibleNamesForFiltering = new();

        // hook editor
        static readonly LexerBuilder Lexer = new();
        internal static HookInstance CurrentEditedHook;

        // Add Hooks UI
        internal static UIObject AddHooksRoot;
        internal static ScrollPool<AddHookCell> AddHooksScrollPool;
        internal static Text AddHooksLabel;
        internal static InputFieldRef AddHooksMethodFilterInput;
        internal static InputFieldRef ClassSelectorInputField;

        // Hook Source Editor UI
        public static UIObject EditorRoot { get; private set; }
        public static Text EditingHookLabel { get; private set; }
        public static InputFieldRef EditorInput { get; private set; }

        // ~~~~~~ New hook method selector ~~~~~~~

        public void OnClassSelectedForHooks(string typeFullName)
        {
            Type type = ReflectionUtility.GetTypeByName(typeFullName);
            if (type == null)
            {
                ExplorerCore.LogWarning($"Could not find any type by name {typeFullName}!");
                return;
            }

            ShowMethodsForType(type);
        }

        void ShowMethodsForType(Type type)
        {
            SetAddHooksLabelType(SignatureHighlighter.Parse(type, true));

            if (AddHooksMethodFilterInput != null)
                AddHooksMethodFilterInput.Text = string.Empty;

            filteredEligibleMethods.Clear();
            currentAddEligibleMethods.Clear();
            currentEligibleNamesForFiltering.Clear();
            foreach (MethodInfo method in type.GetMethods(ReflectionUtility.FLAGS))
            {
                if (RuntimeHelper.IsBlacklisted(method))
                    continue;
                currentAddEligibleMethods.Add(method);
                currentEligibleNamesForFiltering.Add(SignatureHighlighter.RemoveHighlighting(SignatureHighlighter.ParseMethod(method)));
                filteredEligibleMethods.Add(method);
            }

            AddHooksScrollPool?.Refresh(true, true);
        }

        public void SetAddHooksLabelType(string typeText)
        {
            if (AddHooksLabel == null) return;
            AddHooksLabel.text = $"Adding hooks to: {typeText}";

            AddHooksMethodFilterInput?.GameObject.SetActive(true);
            AddHooksScrollPool?.UIRoot.SetActive(true);
        }

        public static void AddHookClicked(int index)
        {
            if (index >= filteredEligibleMethods.Count)
                return;

            MethodInfo method = filteredEligibleMethods[index];
            if (HookList.hookedSignatures.Contains(method.FullDescription()))
            {
                ExplorerCore.Log("Non-generic methods can only be hooked once.");
                return;
            }

            AddHook(filteredEligibleMethods[index]);
        }

        public static void AddHook(MethodInfo method)
        {
            string sig = method.FullDescription();
            if (HookList.hookedSignatures.Contains(sig))
            {
                ExplorerCore.LogWarning("Method is already hooked!");
                return;
            }

            HookInstance hook = new(method);
            HookList.hookedSignatures.Add(sig);
            HookList.currentHooks.Add(sig, hook);

            AddHooksScrollPool?.Refresh(true, false);
            HookList.HooksScrollPool?.Refresh(true, false);
        }

        public void OnAddHookFilterInputChanged(string input)
        {
            filteredEligibleMethods.Clear();

            if (string.IsNullOrEmpty(input))
                filteredEligibleMethods.AddRange(currentAddEligibleMethods);
            else
            {
                for (int i = 0; i < currentAddEligibleMethods.Count; i++)
                {
                    MethodInfo eligible = currentAddEligibleMethods[i];
                    string sig = currentEligibleNamesForFiltering[i];
                    if (sig.ContainsIgnoreCase(input))
                        filteredEligibleMethods.Add(eligible);
                }
            }

            AddHooksScrollPool?.Refresh(true, true);
        }

        // Set eligible method cell

        public void OnCellBorrowed(AddHookCell cell)
        {
            cell.CreateContent(cell.UIRoot);
        }

        public void SetCell(AddHookCell cell, int index)
        {
            if (index >= filteredEligibleMethods.Count)
            {
                cell.Disable();
                return;
            }

            cell.CurrentDisplayedIndex = index;
            MethodInfo method = filteredEligibleMethods[index];

            cell.MethodNameLabel.text = SignatureHighlighter.ParseMethod(method);
        }

        // ~~~~~~~~ Hook source editor ~~~~~~~~

        internal static void SetEditedHook(HookInstance hook)
        {
            CurrentEditedHook = hook;
            if (EditingHookLabel != null)
                EditingHookLabel.text = $"Editing: {SignatureHighlighter.Parse(hook.TargetMethod.DeclaringType, false, hook.TargetMethod)}";
            if (EditorInput != null)
                EditorInput.Text = hook.PatchSourceCode;
        }

        internal static void EditorInputCancel()
        {
            CurrentEditedHook = null;
            HookManagerPanel.Instance?.SetPage(HookManagerPanel.Pages.ClassMethodSelector);
        }

        internal static void EditorInputSave()
        {
            string input = EditorInput.Text;
            bool wasEnabled = CurrentEditedHook.Enabled;
            if (CurrentEditedHook.CompileAndGenerateProcessor(input))
            {
                if (wasEnabled)
                    CurrentEditedHook.Patch();

                CurrentEditedHook.PatchSourceCode = input;
                CurrentEditedHook = null;
                HookManagerPanel.Instance?.SetPage(HookManagerPanel.Pages.ClassMethodSelector);
            }

            HookList.HooksScrollPool?.Refresh(true, false);
        }

        // UI Construction

        internal void ConstructAddHooksView(UIObject rightGroup)
        {
            AddHooksRoot = UIFactory.CreateUIObject("AddHooksPanel", rightGroup);
            AddHooksRoot.Rect = new UIRect(0, 0, 900, 800);

            // Class selector row
            var addRow = new UIObject("AddRow", AddHooksRoot);
            addRow.Rect = new UIRect(4, 4, 892, 30);

            ClassSelectorInputField = UIFactory.CreateInputField(addRow, "ClassInput", "Enter a class to add hooks to...");
            ClassSelectorInputField.GameObject.Rect = new UIRect(0, 2, 700, 26);

            ButtonRef addButton = UIFactory.CreateButton(addRow, "AddButton", "View Methods");
            addButton.GameObject.Rect = new UIRect(710, 2, 180, 26);
            addButton.OnClick += () => { OnClassSelectedForHooks(ClassSelectorInputField.Text); };

            AddHooksLabel = UIFactory.CreateLabel(AddHooksRoot, "AddLabel", "Choose a class to begin...", TextAnchor.MiddleCenter);
            AddHooksLabel.gameObject.Rect = new UIRect(4, 40, 892, 30);

            AddHooksMethodFilterInput = UIFactory.CreateInputField(AddHooksRoot, "FilterInputField", "Filter method names...");
            AddHooksMethodFilterInput.GameObject.Rect = new UIRect(4, 74, 892, 30);
            AddHooksMethodFilterInput.OnValueChanged += OnAddHookFilterInputChanged;

            AddHooksScrollPool = UIFactory.CreateScrollPool<AddHookCell>(AddHooksRoot, "MethodAddScrollPool",
                out _, out _);
            AddHooksScrollPool.Viewport.Rect = new UIRect(4, 110, 892, 680);
            AddHooksScrollPool.Content.Rect = new UIRect(0, 0, 892, 680);
            AddHooksScrollPool.CellHeight = 30f;
            AddHooksScrollPool.Initialize();
            AddHooksScrollPool.SetDataSource(this);

            AddHooksMethodFilterInput.GameObject.SetActive(false);
            AddHooksScrollPool.UIRoot.SetActive(false);
        }

        public void ConstructEditor(UIObject parent)
        {
            EditorRoot = UIFactory.CreateUIObject("HookSourceEditor", parent);
            EditorRoot.Rect = new UIRect(0, 0, 1400, 900);

            EditingHookLabel = UIFactory.CreateLabel(EditorRoot, "EditingHookLabel", "NOT SET", TextAnchor.MiddleCenter);
            EditingHookLabel.gameObject.Rect = new UIRect(4, 4, 1392, 30);

            Text editorLabel = UIFactory.CreateLabel(EditorRoot,
                "EditorLabel",
                "* Accepted method names are Prefix, Postfix, Finalizer and Transpiler (can define multiple).\n" +
                "* Your patch methods must be static.\n" +
                "* Hooks are temporary! Copy the source into your IDE to avoid losing work if you wish to keep it!",
                TextAnchor.MiddleLeft);
            editorLabel.gameObject.Rect = new UIRect(4, 40, 1392, 90);

            var editorButtonRow = new UIObject("ButtonRow", EditorRoot);
            editorButtonRow.Rect = new UIRect(4, 140, 1392, 30);

            ButtonRef editorSaveButton = UIFactory.CreateButton(editorButtonRow, "DoneButton", "Save and Return", new Color(0.2f, 0.3f, 0.2f));
            editorSaveButton.GameObject.Rect = new UIRect(0, 2, 680, 26);
            editorSaveButton.OnClick += EditorInputSave;

            ButtonRef editorCancelButton = UIFactory.CreateButton(editorButtonRow, "CancelButton", "Cancel and Return", new Color(0.2f, 0.2f, 0.2f));
            editorCancelButton.GameObject.Rect = new UIRect(700, 2, 680, 26);
            editorCancelButton.OnClick += EditorInputCancel;

            EditorInput = UIFactory.CreateInputField(EditorRoot, "EditorInput", "");
            EditorInput.GameObject.Rect = new UIRect(4, 180, 1392, 700);
            EditorInput.InputField.multiline = true;
            EditorInput.InputField.characterLimit = 20000;
            EditorInput.OnValueChanged += OnEditorInputChanged;
        }

        internal static void OnEditorInputChanged(string value)
        {
            // Highlighting is applied via the game's color markup on the input's
            // displayed text; keep the raw text in the field.
        }
    }
}
