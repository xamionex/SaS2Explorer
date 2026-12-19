using SaS2Explorer.Config;
using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.UI.Panels;

/// <summary>
/// Explorer options panel: hotkey, toggles, misc settings.
/// </summary>
public class OptionsPanel : PanelBase
{
    public OptionsPanel() : base() { }

    public override void Construct()
    {
        var y = 10;
        const int rowH = 34;
        const int labelW = 500;
        const int ctrlW = 300;

        // Hotkey input
        var hotkeyLabel = UIFactory.CreateLabel(ContentRoot, "HotkeyLabel", "Toggle Explorer Hotkey:",
            TextAnchor.MiddleLeft);
        hotkeyLabel.gameObject.Rect = new UIRect(30, y, labelW, rowH);

        var hotkeyInput = UIFactory.CreateInputField(ContentRoot, "HotkeyInput",
            ConfigManager.Explorer_Hotkey.Value);
        hotkeyInput.GameObject.Rect = new UIRect(560, y + 4, ctrlW, 26);
        hotkeyInput.OnEndEdit += s =>
        {
            if (!string.IsNullOrEmpty(s))
                ConfigManager.SetConfigValue(ConfigManager.Explorer_Hotkey, s);
        };
        y += rowH + 6;

        // Hotkey enabled toggle
        var hotkeyToggleObj = UIFactory.CreateToggle(ContentRoot, "HotkeyToggle", out var hotkeyToggle, out var hotkeyToggleText,
            "Hotkey Enabled");
        hotkeyToggleObj.Rect = new UIRect(30, y + 4, 24, 24);
        hotkeyToggle.isOn = ConfigManager.Toggle_Explorer_Hotkey.Value;
        hotkeyToggleText.gameObject.Rect = new UIRect(62, y, 300, 30);
        hotkeyToggleText.text = "Hotkey Enabled";
        hotkeyToggle.OnValueChanged += v => ConfigManager.SetConfigValue(ConfigManager.Toggle_Explorer_Hotkey, v);
        y += rowH + 12;

        // Save button
        var saveBtn = UIFactory.CreateButton(ContentRoot, "SaveButton", "Save Settings", new Color(0.2f, 0.3f, 0.2f));
        saveBtn.GameObject.Rect = new UIRect(30, y, 200, 30);
        saveBtn.OnClick += () =>
        {
            ConfigManager.SaveConfig();
            ExplorerCore.Log("Settings saved.");
        };
    }
}
