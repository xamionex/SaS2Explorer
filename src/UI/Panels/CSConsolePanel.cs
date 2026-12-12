using System;
using System.Collections.Generic;
using System.Text;
using SaS2Explorer.CSConsole;
using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.UI.Panels
{
    /// <summary>
    /// C# console panel. Dropdown selects a help/script, the preview pane
    /// shows it read-only, and a single-line input evaluates REPL code.
    /// </summary>
    public class CSConsolePanel : PanelBase
    {
        public static CSConsolePanel Instance { get; private set; }

        public InputFieldRef Input { get; private set; }
        public Dropdown Dropdown { get; private set; }
        public int DropdownValue => Dropdown?.selectedIndex ?? 0;

        private ButtonRef compileButton;
        private ButtonRef resetButton;
        private Text statusLabel;
        private Text previewText;

        private const int DropdownH = 30;
        private const int InputH = 36;
        private const int StatusH = 24;
        private const int Margin = 10;
        private const int PreviewTop = 560;

        public CSConsolePanel() : base()
        {
            Instance = this;
        }

        private bool _dropdownWired;

        public void SetupDropdown(List<string> options)
        {
            if (Dropdown == null) return;
            Dropdown.options = options ?? [];
            Dropdown.selectedIndex = 0;
            if (!_dropdownWired)
            {
                Dropdown.OnValueChanged += OnDropdownChanged;
                _dropdownWired = true;
            }
        }

        private void OnDropdownChanged(int index)
        {
            ConsoleController.Instance?.SelectedDropDown(index);
            UpdatePreview();
        }

        public override void Construct()
        {
            // Help/script dropdown row
            var helpRow = new UIObject("HelpRow", ContentRoot);
            helpRow.Rect = new UIRect(Margin, Margin, 1900, DropdownH);

            var helpLabel = UIFactory.CreateLabel(helpRow, "HelpLabel", "Help / Script:", TextAnchor.MiddleLeft);
            helpLabel.gameObject.Rect = new UIRect(0, 2, 140, DropdownH - 4);

            var dropObj = UIFactory.CreateDropdown(helpRow, "HelpDropdown", out Dropdown dropdown, "Welcome");
            dropObj.Rect = new UIRect(150, 2, 500, DropdownH - 4);
            Dropdown = dropdown;

            // Reset button
            resetButton = UIFactory.CreateButton(helpRow, "ResetButton", "Reset Console", new Color(0.2f, 0.2f, 0.2f));
            resetButton.GameObject.Rect = new UIRect(700, 2, 180, DropdownH - 4);
            resetButton.OnClick += OnResetClicked;

            // Compile button
            compileButton = UIFactory.CreateButton(helpRow, "CompileButton", "Compile & Run", new Color(0.2f, 0.3f, 0.2f));
            compileButton.GameObject.Rect = new UIRect(900, 2, 180, DropdownH - 4);
            compileButton.OnClick += OnCompileClicked;

            // Script preview pane (shows the selected help/script text)
            var previewRow = new UIObject("PreviewRow", ContentRoot);
            previewRow.Rect = new UIRect(Margin, Margin + DropdownH + 6, 1900, PreviewTop);

            var previewBg = previewRow.AddComponent<Image>();
            previewBg.color = new Color(0.08f, 0.08f, 0.08f, 1f);
            previewBg.alpha = 0.9f;
            previewBg.boxIndex = 1;

            var previewObj = UIFactory.CreateUIObject("Preview", previewRow);
            previewObj.Rect = new UIRect(10, 8, 1880, PreviewTop - 20);
            previewText = previewObj.AddComponent<Text>();
            previewText.fontSize = 13;
            previewText.color = Color.White;
            previewText.alignment = TextAnchor.UpperLeft;
            previewText.horizontalOverflow = HorizontalWrapMode.Wrap;

            // Editor input (multiline, like the Hooks editor)
            var editorRow = new UIObject("EditorRow", ContentRoot);
            editorRow.Rect = new UIRect(Margin, Margin + DropdownH + 6 + PreviewTop + 6, 1900, 400);

            Input = UIFactory.CreateInputField(editorRow, "Input", "Enter C# code...");
            Input.GameObject.Rect = new UIRect(0, 0, 1900, 400);
            Input.InputField.multiline = true;
            Input.InputField.characterLimit = 20000;
            Input.OnEndEdit += OnInputEndEdit;
            Input.InputField.OnArrowUp += () => ConsoleController.Instance?.HistoryUp();
            Input.InputField.OnArrowDown += () => ConsoleController.Instance?.HistoryDown();
            Input.InputField.OnSubmit += OnCompileClicked;
            Input.InputField.OnEscapePressed += () => UIManager.CloseAutocomplete();
            Input.InputField.OnValueChanged += OnInputChanged;

            // Status / hint
            statusLabel = UIFactory.CreateLabel(ContentRoot, "StatusLabel",
                "Enter evaluates the code. Use the Help dropdown for examples. Scripts: SaS2Explorer/Scripts",
                TextAnchor.MiddleLeft, Color.Gray);
            statusLabel.gameObject.Rect = new UIRect(Margin, Margin + DropdownH + 6 + PreviewTop + 6 + 400 + 4, 1900, StatusH);

            UpdatePreview();
        }

        private void UpdatePreview()
        {
            if (previewText == null || ConsoleController.Instance == null) return;
            // The controller writes the selected code into the input; mirror
            // it in the preview pane.
            previewText.text = ConsoleController.Instance.GetCurrentCodePreview() ?? "";
            previewText.gameObject.Rect = new UIRect(10, 8, 1860, PreviewTop - 20);
        }

        public override void Update()
        {
            if (!Enabled || previewText == null) return;
            // Scroll the preview with the mouse wheel
            if (UIManager.ScrolledUp) previewScroll -= 24f;
            if (UIManager.ScrolledDown) previewScroll += 24f;

            float maxScroll = 600f;
            previewScroll = Math.Max(0f, Math.Min(maxScroll, previewScroll));

            previewText.gameObject.Rect = new UIRect(10, 8 - (int)previewScroll, 1860, PreviewTop - 20);
        }

        private float previewScroll;

        private void OnCompileClicked()
        {
            ConsoleController.Instance?.Evaluate();
        }

        private void OnInputChanged(string value)
        {
            if (ConsoleController.Instance is { } ctrl)
                ctrl.UpdateAutocomplete();
        }

        private void OnResetClicked()
        {
            ConsoleController.Instance?.ResetConsole();
        }

        private void OnInputEndEdit(string value)
        {
            ConsoleController.Instance?.Evaluate();
        }
    }
}
