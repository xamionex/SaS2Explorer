using System;
using HarmonyLib;
using Vector2 = Common.Vector2;

namespace SaS2Explorer.Inspectors;

/// Reads the split screen camera from SaS2SplitScreen by reflection, so that mod stays optional.
internal static class SplitView
{
    private static bool _resolved;
    private static Func<bool> _hasSecondPlayer;
    private static Func<int, Vector2> _halfScroll;

    public static bool TryGet(out Func<int, Vector2> halfScroll)
    {
        if (!_resolved)
        {
            _resolved = true;
            var type = AccessTools.TypeByName("SaS2SplitScreen.SplitscreenPatch");
            var hasSecond = type == null ? null : AccessTools.PropertyGetter(type, "HasP2");
            var scroll = type == null ? null : AccessTools.Method(type, "HalfScroll");
            if (hasSecond != null && scroll != null)
            {
                _hasSecondPlayer = AccessTools.MethodDelegate<Func<bool>>(hasSecond);
                _halfScroll = AccessTools.MethodDelegate<Func<int, Vector2>>(scroll);
            }
        }

        halfScroll = _halfScroll;
        return _hasSecondPlayer?.Invoke() == true;
    }
}
