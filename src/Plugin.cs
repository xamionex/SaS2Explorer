using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using BepInEx.NET.Common;
using HarmonyLib;
using SaS2Explorer.UI;

namespace SaS2Explorer;

[BepInPlugin(PluginInfo.PluginGuid, PluginInfo.PluginName, PluginInfo.PluginVersion)]
// ReSharper disable once ClassNeverInstantiated.Global
public class SaS2ExplorerPlugin : BasePlugin
{
    internal static SaS2ExplorerPlugin Instance;

    private Harmony _harmony;
    private FileSystemWatcher _configWatcher;
    private System.Timers.Timer _debounceTimer;

    public override void Load()
    {
        Instance = this;

        _harmony = new Harmony(PluginInfo.PluginGuid);

        try
        {
            ExplorerCore.Init(new ExplorerLoader(this));
        }
        catch (Exception ex)
        {
            Log.LogError($"SaS2Explorer failed to initialize: {ex}");
            return;
        }

        _harmony.PatchAll();
        StartConfigWatcher();
        Log.LogInfo($"{PluginInfo.PluginName} v{PluginInfo.PluginVersion} loaded.");
    }

    // Reloading raises SettingChanged on each changed entry, which updates the explorer's copy of the value.
    private void StartConfigWatcher()
    {
        var directory = Path.GetDirectoryName(Config.ConfigFilePath);
        var file = Path.GetFileName(Config.ConfigFilePath);
        if (string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(file))
            return;

        _debounceTimer = new System.Timers.Timer(1000) { AutoReset = false };
        _debounceTimer.Elapsed += (_, _) =>
        {
            try
            {
                Config.Reload();
                Log.LogInfo("Configuration reloaded.");
            }
            catch (Exception ex)
            {
                Log.LogError("Configuration reload failed: " + ex);
            }
        };

        _configWatcher = new FileSystemWatcher(directory, file)
        {
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size,
            EnableRaisingEvents = true
        };
        _configWatcher.Changed += (_, _) =>
        {
            _debounceTimer.Stop();
            _debounceTimer.Start();
        };
    }

    public override bool Unload()
    {
        _configWatcher?.Dispose();
        _debounceTimer?.Dispose();
        ExplorerCore.OnUnload();
        _harmony?.UnpatchSelf();
        Instance = null;
        return base.Unload();
    }
}

/// <summary>
/// Adapter between the BepInEx plugin and ExplorerCore. Mirrors the original
/// UnityExplorer IExplorerLoader responsibilities (folders, logging) without
/// the UniverseLib dependency.
/// </summary>
public class ExplorerLoader
{
    private readonly SaS2ExplorerPlugin _plugin;

    public ExplorerLoader(SaS2ExplorerPlugin plugin)
    {
        _plugin = plugin;
    }

    public string ExplorerFolderDestination =>
        Path.GetDirectoryName(_plugin.Config.ConfigFilePath) ?? "BepInEx/config";

    public string ExplorerFolderName => "SaS2Explorer";

    public void OnLogMessage(string message) => _plugin.Log.LogInfo(message);

    public void OnLogWarning(string message) => _plugin.Log.LogWarning(message);

    public void OnLogError(string message) => _plugin.Log.LogError(message);
}
