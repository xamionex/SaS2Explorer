using System;
using System.Linq;
using System.Reflection;
using System.Text;

namespace SaS2Explorer.Utility;

/// <summary>
/// Misc extension helpers, ported from UniverseLib.Utility and UnityExplorer.
/// </summary>
public static class Extensions
{
    public static bool IsNullOrDestroyed(this object obj)
        => obj == null;

    public static bool IsNullOrDestroyed(this object obj, bool isUnityObject)
        => obj == null;

    public static bool TryCast<T>(this object obj, out T casted)
    {
        casted = default;
        if (obj is T t)
        {
            casted = t;
            return true;
        }
        return false;
    }

    public static T TryCast<T>(this object obj)
    {
        if (obj is T t) return t;
        return default;
    }

    public static object TryCast(this object obj, Type type)
    {
        if (obj == null || type == null) return null;
        if (type.IsInstanceOfType(obj)) return obj;
        return null;
    }

    public static Type GetActualType(this object obj)
        => obj?.GetType();

    public static bool ReferenceEqual(this object obj, object other)
        => ReferenceEquals(obj, other);

    public static bool ContainsIgnoreCase(this string source, string toCheck)
    {
        if (string.IsNullOrEmpty(source)) return false;
        return source.IndexOf(toCheck, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static bool OccuredEarlierThan(this float time, float other)
        => time < other;

    public static bool OccuredEarlierThanDefault(this float time)
        => time < float.MaxValue;

    public static string ReflectionExToString(this Exception ex)
        => ex?.ToString() ?? "null";

    /// <summary>Gets all loadable types of an assembly.</summary>
    public static Type[] TryGetTypes(this Assembly assembly)
    {
        if (assembly == null) return [];
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t != null).ToArray();
        }
        catch
        {
            return [];
        }
    }

    /// <summary>
    /// Returns a C#-ish signature string with the given highlight markers.
    /// Mirrors UniverseLib's SignatureHighlighter colors using the game's
    /// inline color markup chars (U+02EF yellow, U+02F2 light blue,
    /// U+02F6 green, U+02F4 gray).
    /// </summary>
    public static string SignatureHighlight(this Type type)
        => SignatureHighlighter.Parse(type);

    public static string ToColor(this string input)
        => input;
}
