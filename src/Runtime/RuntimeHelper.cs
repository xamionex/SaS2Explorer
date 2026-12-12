using System;
using System.Collections.Generic;
using System.Reflection;
using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.Runtime;

/// <summary>
/// Replaces UniverseLib.Runtime and the Unity RuntimeHelper. Provides the
/// blacklist and small helpers the ported code needs.
/// </summary>
public static class RuntimeHelper
{
    // Members that crash the game when reflected on in this MonoGame port.
    private static readonly HashSet<string> Blacklist = [];

    static RuntimeHelper()
    {
        // MonoGame / CommonMonoGame internals that cannot be safely invoked.
        Blacklist.Add("Microsoft.Xna.Framework");
        Blacklist.Add("Microsoft.Xna.Framework.Graphics");
        Blacklist.Add("CommonMonoGame");
    }

    public static bool IsBlacklisted(MemberInfo member)
    {
        if (member == null || member.DeclaringType == null) return false;

        var ns = member.DeclaringType.Namespace ?? "";
        foreach (var prefix in Blacklist)
        {
            if (ns.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static bool IsBlacklisted(Type type)
    {
        if (type == null) return false;
        var ns = type.Namespace ?? "";
        foreach (var prefix in Blacklist)
        {
            if (ns.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public static void SetColorBlock(ButtonRef button, Color normal, Color highlighted)
    {
        if (button?.Button == null) return;
        button.Button.normalColor = normal;
        button.Button.highlightColor = highlighted;
    }
}

/// <summary>Port of UnityExplorer.Runtime.UERuntimeHelper, minimal Mono port.</summary>
public static class UERuntimeHelper
{
    public static bool IsBlacklisted(MemberInfo member)
        => RuntimeHelper.IsBlacklisted(member);

    public static bool IsBlacklisted(Type type)
        => RuntimeHelper.IsBlacklisted(type);
}
