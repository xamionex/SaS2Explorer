using System;
using System.Collections.Generic;
using System.Linq;

namespace SaS2Explorer.Config;

/// <summary>
/// Static registry of explorer settings, ported from UnityExplorer.Config.
/// UniverseLib.Config dependency replaced with a plain dictionary so any
/// ConfigHandler implementation can back it.
/// </summary>
public static class ConfigManager
{
    internal static Dictionary<string, IConfigElement> ConfigElements = [];

    private static ConfigHandler _handler;

    public static bool Startup_Delay_Time_Initialized { get; internal set; }

    public static readonly BoolConfigElement Toggle_Explorer_Hotkey = new(
        "toggle_explorer_hotkey",
        true,
        "Whether the F4 hotkey toggles the explorer on/off.");

    public static readonly StringConfigElement Explorer_Hotkey = new(
        "explorer_hotkey",
        "F4",
        "The key used to toggle the explorer. F4 does not conflict with DevTools (F5-F8) or Tweaks (F1-F3).");

    public static void Init(ConfigHandler handler)
    {
        _handler = handler;
        _handler.Init();

        RegisterConfigElement(Toggle_Explorer_Hotkey);
        RegisterConfigElement(Explorer_Hotkey);

        _handler.LoadConfig();
        _handler.SaveConfig();
    }

    public static void RegisterConfigElement<T>(ConfigElement<T> element)
    {
        ConfigElements[element.Name] = element;
        _handler.RegisterConfigElement(element);
    }

    public static T GetConfigValue<T>(ConfigElement<T> element)
    {
        if (_handler != null)
            return _handler.GetConfigValue(element);
        return element.Value;
    }

    public static void SetConfigValue<T>(ConfigElement<T> element, T value)
    {
        element.Value = value;
        _handler?.SetConfigValue(element, value);
    }

    public static void SaveConfig()
        => _handler?.SaveConfig();
}
