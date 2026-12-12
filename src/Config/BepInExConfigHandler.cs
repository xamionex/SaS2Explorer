using System;
using BepInEx.Configuration;

namespace SaS2Explorer.Config;

/// <summary>
/// BepInEx-backed config handler for the SaS2 game (BepInEx 6 dev,
/// BasePlugin, ConfigFile API).
/// </summary>
public class BepInExConfigHandler : ConfigHandler
{
    private ConfigFile Config => SaS2ExplorerPlugin.Instance?.Config;

    private const string CTG_NAME = "SaS2Explorer";

    public override void Init()
    {
        // Not necessary
    }

    public override void RegisterConfigElement<T>(ConfigElement<T> config)
    {
        if (Config == null) return;
        ConfigEntry<T> entry = Config.Bind(CTG_NAME, config.Name, config.Value, config.Description);

        entry.SettingChanged += (object o, EventArgs e) =>
        {
            config.Value = entry.Value;
        };
    }

    public override T GetConfigValue<T>(ConfigElement<T> element)
    {
        if (Config == null) return element.Value;
        if (Config.TryGetEntry(CTG_NAME, element.Name, out ConfigEntry<T> configEntry))
            return configEntry.Value;
        return element.Value;
    }

    public override void SetConfigValue<T>(ConfigElement<T> element, T value)
    {
        if (Config == null) return;
        if (Config.TryGetEntry(CTG_NAME, element.Name, out ConfigEntry<T> configEntry))
            configEntry.Value = value;
        else
            ExplorerCore.Log("Could not get config entry '" + element.Name + "'");
    }

    public override void LoadConfig()
    {
        if (Config == null) return;
        foreach (KeyValuePair<string, IConfigElement> entry in ConfigManager.ConfigElements)
        {
            string key = entry.Key;
            ConfigDefinition def = new(CTG_NAME, key);
            if (Config.ContainsKey(def) && Config[def] is ConfigEntryBase configEntry)
            {
                IConfigElement config = entry.Value;
                config.BoxedValue = configEntry.BoxedValue;
            }
        }
    }

    public override void SaveConfig()
    {
        Config?.Save();
    }
}
