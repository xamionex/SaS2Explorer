using System.Collections.Generic;
using System.Reflection;
using Common;
using HarmonyLib;
using ProjectMage.config;
using ProjectMage.director;
using ProjectMage.gamestate;
using ProjectMage.player;
using SaS2Explorer.UI;

namespace SaS2Explorer;

[HarmonyPatch]
public static class ExplorerPatches
{
    // Input blocking while the explorer is open: suppress the game's input
    // resolution for all players. The explorer reads GlobalInputMgr directly.
    private static bool _blocking;

    private static readonly FieldInfo _inputMappingField =
        AccessTools.Field(typeof(InputProfile), "inputMapping");

    [HarmonyPrefix]
    [HarmonyPatch(typeof(InputProfile), "Update", typeof(int))]
    // ReSharper disable once InconsistentNaming
    public static bool InputProfileUpdatePrefix(InputProfile __instance)
    {
        if (!UIManager.ExplorerActive)
        {
            _blocking = false;
            return true;
        }

        // When the explorer is open, do not let the game consume input.
        // Clear the pressed states so nothing sticks while the game loop
        // is bypassed (the game clears them inside Update normally).
        if (_inputMappingField?.GetValue(__instance) is InputMapping[] mappings)
        {
            for (int i = 0; i < mappings.Length; i++)
            {
                mappings[i].pressed = false;
                mappings[i].pressedVal = 0f;
            }
        }

        _blocking = true;
        return false;
    }

    // Update hook: drive the explorer UI every frame.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameState), "Update", typeof(float), typeof(float), typeof(bool))]
    // ReSharper disable once InconsistentNaming
    public static void GameStateUpdatePostfix()
    {
        if (UIManager.ExplorerActive || ExplorerCore.Initialized)
            UIManager.Update();
    }

    // Draw hook: render the explorer overlay on top of everything.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameDraw), "DrawGame")]
    public static void GameDrawDrawGamePostfix()
    {
        if (UIManager.ExplorerActive)
            UIManager.Draw();
    }

    // Hide the game's own cursor while the explorer is open: the explorer
    // draws its own cursor on top (with the same tile/rotation the game uses),
    // so two differently-rotated cursors never overlap.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(MouseMgr), "Draw", typeof(Player))]
    public static bool MouseMgrDrawPrefix()
        => !UIManager.ExplorerActive;

    /// <summary>True while the explorer consumes input.</summary>
    public static bool BlockingInput => _blocking;
}
