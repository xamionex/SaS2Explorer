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

    public static readonly FloatConfigElement Startup_Delay_Time = new(
        "startup_delay_time",
        1f,
        "The amount of time in seconds to wait after loading before initializing.");

    public static readonly BoolConfigElement Force_Unlock_Mouse = new(
        "force_unlock_mouse",
        false,
        "Whether to force unlock the mouse cursor on startup.");

    public static readonly BoolConfigElement Disable_EventSystem_Override = new(
        "disable_event_system_override",
        false,
        "Whether to disable the EventSystem override.");

    public static readonly BoolConfigElement Disable_Setup_Force_ReLoad_ManagedAssemblies = new(
        "disable_setup_force_reload_managed_assemblies",
        false,
        "Whether to disable forcing reload of managed assemblies during setup.");

    public static readonly BoolConfigElement Bypass_UniverseLib_ICall = new(
        "bypass_universelib_icall",
        false,
        "Whether to bypass the UniverseLib ICall.");

    public static readonly BoolConfigElement Log_Unity_Debug = new(
        "log_unity_debug",
        false,
        "Whether to log Unity's Debug.Log messages to the explorer log panel.");

    public static readonly BoolConfigElement Show_Explorer_Notification = new(
        "show_explorer_notification",
        true,
        "Whether to show a notification popup on startup.");

    public static readonly BoolConfigElement Toggle_Explorer_Hotkey = new(
        "toggle_explorer_hotkey",
        true,
        "Whether the F4 hotkey toggles the explorer on/off.");

    public static readonly StringConfigElement Explorer_Hotkey = new(
        "explorer_hotkey",
        "F4",
        "The key used to toggle the explorer. F4 does not conflict with DevTools (F5-F8) or Tweaks (F1-F3).");

    public static readonly IntConfigElement Default_Inspector_Tab = new(
        "default_inspector_tab",
        0,
        "Which inspector tab to select by default.");

    public static readonly BoolConfigElement Auto_Close_Inspector = new(
        "auto_close_inspector",
        false,
        "Whether to auto-close the inspector panel when it is deselected.");

    public static void Init(ConfigHandler handler)
    {
        _handler = handler;
        _handler.Init();

        RegisterConfigElement(Startup_Delay_Time);
        RegisterConfigElement(Force_Unlock_Mouse);
        RegisterConfigElement(Disable_EventSystem_Override);
        RegisterConfigElement(Disable_Setup_Force_ReLoad_ManagedAssemblies);
        RegisterConfigElement(Bypass_UniverseLib_ICall);
        RegisterConfigElement(Log_Unity_Debug);
        RegisterConfigElement(Show_Explorer_Notification);
        RegisterConfigElement(Toggle_Explorer_Hotkey);
        RegisterConfigElement(Explorer_Hotkey);
        RegisterConfigElement(Default_Inspector_Tab);
        RegisterConfigElement(Auto_Close_Inspector);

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
