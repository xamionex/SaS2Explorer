using System.Collections.Generic;
using System.Reflection;
using Common;
using HarmonyLib;
using ProjectMage.config;
using ProjectMage.director;
using ProjectMage.gamestate;
using ProjectMage.player;
using ProjectMage.player.menu;
using ProjectMage.player.menu.levels;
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

    // Typed keys and mouse clicks reach the game by other routes than InputProfile, and the explorer reads the same ones.
    // They are hidden from the game while it updates and handed back for the explorer's own update afterwards.
    private static bool _hidKey;

    private static bool _leftClick, _rightClick, _middleClick, _x1Click, _x2Click, _scrollUp, _scrollDown;

    [HarmonyPrefix]
    [HarmonyPatch(typeof(GameState), "Update", typeof(float), typeof(float), typeof(bool))]
    public static void GameStateUpdatePrefix()
    {
        _hidKey = false;
        var keyboard = PlayerKeyboard.Instance;
        if (!UIManager.ExplorerActive || keyboard is not { hasKey: true }) return;

        _hidKey = true;
        keyboard.hasKey = false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(MouseMgr), "Update", typeof(float), typeof(Player))]
    public static void MouseMgrUpdatePostfix()
    {
        if (!UIManager.ExplorerActive) return;

        _leftClick |= MouseMgr.isLeftClick;
        _rightClick |= MouseMgr.isRightClick;
        _middleClick |= MouseMgr.isMiddleClick;
        _x1Click |= MouseMgr.isX1Click;
        _x2Click |= MouseMgr.isX2Click;
        _scrollUp |= MouseMgr.isScrollUp;
        _scrollDown |= MouseMgr.isScrollDown;
        SetMouse(false, false, false, false, false, false, false);
    }

    // Update hook: drive the explorer UI every frame.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(GameState), "Update", typeof(float), typeof(float), typeof(bool))]
    // ReSharper disable once InconsistentNaming
    public static void GameStateUpdatePostfix()
    {
        if (_hidKey)
            PlayerKeyboard.Instance.hasKey = true;

        var hidden = UIManager.ExplorerActive;
        if (hidden)
            SetMouse(_leftClick, _rightClick, _middleClick, _x1Click, _x2Click, _scrollUp, _scrollDown);
        _leftClick = _rightClick = _middleClick = _x1Click = _x2Click = _scrollUp = _scrollDown = false;

        if (UIManager.ExplorerActive || ExplorerCore.Initialized)
            UIManager.Update();

        // The game's draw pass also handles clicks, so they are cleared again.
        if (hidden)
            SetMouse(false, false, false, false, false, false, false);
    }

    private static void SetMouse(bool left, bool right, bool middle, bool x1, bool x2, bool up, bool down)
    {
        MouseMgr.isLeftClick = left;
        MouseMgr.isRightClick = right;
        MouseMgr.isMiddleClick = middle;
        MouseMgr.isX1Click = x1;
        MouseMgr.isX2Click = x2;
        MouseMgr.isScrollUp = up;
        MouseMgr.isScrollDown = down;
    }

    // Menus select whatever the pointer is over, including a menu hidden behind the explorer.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(MouseMgr), "IsMouseInRect")]
    // ReSharper disable once InconsistentNaming
    public static bool IsMouseInRectPrefix(ref bool __result)
    {
        if (!UIManager.ExplorerActive) return true;

        __result = false;
        return false;
    }

    // The title screen reads the gamepads directly.
    [HarmonyPrefix]
    [HarmonyPatch(typeof(LevelPressStart), "Update")]
    public static bool PressStartUpdatePrefix() => !UIManager.ExplorerActive;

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
