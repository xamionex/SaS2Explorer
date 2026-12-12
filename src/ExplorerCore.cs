global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Reflection;
global using System.Text;

using SaS2Explorer.Config;
using SaS2Explorer.UI;
using SaS2Explorer.UI.Panels;

namespace SaS2Explorer;

public static class ExplorerCore
{
    public const string NAME = "SaS2Explorer";
    public const string VERSION = "1.0.0";
    public const string AUTHOR = "amione";
    public const string GUID = "com.sinai.unityexplorer.port";

    public static ExplorerLoader Loader { get; private set; }
    public static string ExplorerFolder => Path.Combine(Loader.ExplorerFolderDestination, Loader.ExplorerFolderName);

    public static HarmonyLib.Harmony Harmony { get; } = new(GUID);

    /// <summary>Set once the game is loaded and UIManager is ready.</summary>
    public static bool Initialized { get; private set; }

    public static void Init(ExplorerLoader loader)
    {
        if (Loader != null)
            throw new Exception("SaS2Explorer is already loaded.");

        Loader = loader;

        Log($"{NAME} {VERSION} initializing...");

        try
        {
            Directory.CreateDirectory(ExplorerFolder);
        }
        catch (Exception ex)
        {
            LogError($"Exception creating explorer folder: {ex}");
        }

        ConfigManager.Init(new SaS2Explorer.Config.BepInExConfigHandler());
        Initialized = true;

        Log($"{NAME} {VERSION} initialized.");
    }

    public static void OnUnload()
    {
        Initialized = false;
        UIManager.DestroyUI();
    }

    #region LOGGING

    public static void Log(object message)
        => Log(message, LogType.Log);

    public static void LogWarning(object message)
        => Log(message, LogType.Warning);

    public static void LogError(object message)
        => Log(message, LogType.Error);

    private static void Log(object message, LogType logType)
    {
        string log = message?.ToString() ?? "";

        LogPanel.Log(log, logType);

        switch (logType)
        {
            case LogType.Log:
                Loader?.OnLogMessage(log);
                break;
            case LogType.Warning:
                Loader?.OnLogWarning(log);
                break;
            case LogType.Error:
            case LogType.Exception:
                Loader?.OnLogError(log);
                break;
        }
    }

    #endregion
}

public enum LogType
{
    Log,
    Warning,
    Error,
    Assert,
    Exception
}
