using SaS2Explorer.Config;
using SaS2Explorer.UI;
using SaS2Explorer.Utility;
using Color = Common.Color;

namespace SaS2Explorer.CacheObject.IValues
{
    /// <summary>Interactive string editor: input field + apply + save-to-file for huge strings.</summary>
    public class InteractiveString : InteractiveValue
    {
        private string RealValue;
        public string EditedValue = "";

        public InputFieldRef inputField;
        public ButtonRef ApplyButton;

        public UIObject SaveFileRow;
        public InputFieldRef SaveFilePath;

        private const int MaxInputChars = 5000;

        public override void OnBorrowed(CacheObjectBase owner)
        {
            base.OnBorrowed(owner);

            bool canWrite = owner.CanWrite && owner.State != ValueState.Exception;
            if (inputField?.InputField != null)
                inputField.InputField.interactable = canWrite;
            if (ApplyButton?.GameObject != null)
                ApplyButton.GameObject.SetActive(canWrite);

            if (SaveFilePath != null)
                SaveFilePath.Text = Path.Combine(ExplorerCore.ExplorerFolder, "untitled.txt");
        }

        private bool IsStringTooLong(string s)
            => s != null && s.Length >= MaxInputChars;

        public override void SetValue(object value)
        {
            if (CurrentOwner.State == ValueState.Exception)
                value = CurrentOwner.LastException.ToString();

            RealValue = value as string;
            if (SaveFileRow != null)
                SaveFileRow.SetActive(IsStringTooLong(RealValue));

            if (value == null)
            {
                inputField.Text = "";
                EditedValue = "";
            }
            else
            {
                EditedValue = (string)value;
                inputField.Text = EditedValue;
            }
        }

        private void OnApplyClicked()
        {
            CurrentOwner.SetUserValue(EditedValue);
        }

        private void OnInputChanged(string input)
        {
            EditedValue = input;
            if (SaveFileRow != null)
                SaveFileRow.SetActive(IsStringTooLong(EditedValue));
        }

        private void OnSaveFileClicked()
        {
            if (RealValue == null)
                return;

            if (string.IsNullOrEmpty(SaveFilePath.Text))
            {
                ExplorerCore.LogWarning("Cannot save an empty file path!");
                return;
            }

            string path = SaveFilePath.Text;
            if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                ExplorerCore.LogWarning("Invalid file path!");
                return;
            }

            try
            {
                File.WriteAllText(path, RealValue);
                ExplorerCore.Log($"Saved to {path}");
            }
            catch (Exception ex)
            {
                ExplorerCore.LogWarning($"Exception saving file: {ex.Message}");
            }
        }

        public override UIObject CreateContent(UIObject parent)
        {
            UIRoot = new UIObject("InteractiveString", parent);
            UIRoot.Rect = new UIRect(0, 0, 1400, 120);

            // Save to file helper
            SaveFileRow = new UIObject("SaveFileRow", UIRoot);
            SaveFileRow.Rect = new UIRect(4, 4, 1392, 34);

            var info = UIFactory.CreateLabel(SaveFileRow, "Info",
                "<color=red>String is too long! Save to file if you want to see the full string.</color>");
            info.gameObject.Rect = new UIRect(0, 0, 900, 26);

            ButtonRef saveButton = UIFactory.CreateButton(SaveFileRow, "SaveButton", "Save file");
            saveButton.GameObject.Rect = new UIRect(900, 2, 130, 26);
            saveButton.OnClick += OnSaveFileClicked;

            SaveFilePath = UIFactory.CreateInputField(SaveFileRow, "SaveInput", "...");
            SaveFilePath.GameObject.Rect = new UIRect(1040, 2, 350, 26);
            SaveFileRow.SetActive(false);

            // Apply button
            ApplyButton = UIFactory.CreateButton(UIRoot, "ApplyButton", "Apply", new Color(0.2f, 0.27f, 0.2f));
            ApplyButton.GameObject.Rect = new UIRect(4, 44, 130, 26);
            ApplyButton.OnClick += OnApplyClicked;

            // Main input
            inputField = UIFactory.CreateInputField(UIRoot, "InputField", "empty");
            inputField.GameObject.Rect = new UIRect(4, 78, 1392, 34);
            inputField.OnValueChanged += OnInputChanged;

            return UIRoot;
        }
    }
}
