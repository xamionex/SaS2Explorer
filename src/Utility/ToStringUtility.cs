using System;
using System.Text;

namespace SaS2Explorer.Utility;

/// <summary>
/// String formatting helpers, ported from UniverseLib.Utility.ToStringUtility.
/// </summary>
public static class ToStringUtility
{
    /// <summary>
    /// Returns the ToString of the object, prefixed with its type name
    /// (e.g. "int: 5"). Uses the fallback type when the object is null.
    /// </summary>
    public static string ToStringWithType(object obj, Type fallbackType, bool includeNamespace = false)
    {
        // A Type value (e.g. inspecting a static class) prints as its own
        // name, not "RuntimeType: <full name>".
        if (obj is Type typeValue)
            return GetTypeName(typeValue, includeNamespace);

        string typeName = obj == null
            ? (fallbackType != null ? GetTypeName(fallbackType, includeNamespace) : "null")
            : GetTypeName(obj.GetType(), includeNamespace);

        string valueStr;
        if (obj == null)
            valueStr = "null";
        else
        {
            try
            {
                valueStr = obj.ToString() ?? "";
            }
            catch (Exception ex)
            {
                valueStr = $"<color=#eb4034>{ex.Message}</color>";
            }
        }

        return $"{typeName}: {valueStr}";
    }

    private static string GetTypeName(Type type, bool includeNamespace)
    {
        if (type == null) return "null";
        if (type.IsGenericType)
        {
            var name = type.Name;
            var tick = name.IndexOf('`');
            if (tick > 0) name = name.Substring(0, tick);

            var args = type.GetGenericArguments();
            var sb = new StringBuilder();
            sb.Append(name).Append('<');
            for (var i = 0; i < args.Length; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append(GetTypeName(args[i], includeNamespace));
            }
            sb.Append('>');
            return sb.ToString();
        }

        if (type.IsArray)
            return GetTypeName(type.GetElementType(), includeNamespace) + "[]";

        if (type == typeof(void)) return "void";
        if (type == typeof(string)) return "string";
        if (type == typeof(int)) return "int";
        if (type == typeof(float)) return "float";
        if (type == typeof(double)) return "double";
        if (type == typeof(bool)) return "bool";
        if (type == typeof(byte)) return "byte";
        if (type == typeof(short)) return "short";
        if (type == typeof(long)) return "long";
        if (type == typeof(uint)) return "uint";
        if (type == typeof(ulong)) return "ulong";
        if (type == typeof(ushort)) return "ushort";
        if (type == typeof(sbyte)) return "sbyte";
        if (type == typeof(char)) return "char";
        if (type == typeof(object)) return "object";
        if (type == typeof(decimal)) return "decimal";

        return includeNamespace ? type.FullName ?? type.Name : type.Name;
    }

    /// <summary>
    /// Prunes a string to maxChars, keeping pruneFromEnd chars at the end.
    /// </summary>
    public static string PruneString(string input, int maxChars, int pruneFromEnd)
    {
        if (string.IsNullOrEmpty(input) || input.Length <= maxChars)
            return input;

        int keepAtStart = maxChars - pruneFromEnd;
        if (keepAtStart <= 0) keepAtStart = 1;

        return input.Substring(0, keepAtStart) + "..." + input.Substring(input.Length - pruneFromEnd);
    }
}
