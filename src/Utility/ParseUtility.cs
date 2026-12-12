using System;
using System.Globalization;
using System.Reflection;

namespace SaS2Explorer.Utility;

/// <summary>
/// Parsing helpers, ported from UniverseLib.Utility.ParseUtility.
/// </summary>
public static class ParseUtility
{
    public static bool CanParse(Type type)
    {
        if (type == null) return false;
        if (type.IsPrimitive || type.IsEnum) return true;
        if (type == typeof(string) || type == typeof(decimal) || type == typeof(DateTime)) return true;
        return type == typeof(Guid);
    }

    public static bool TryParse(string input, Type type, out object value, out Exception exception)
    {
        exception = null;
        value = null;

        if (input == null) return false;

        try
        {
            if (type.IsEnum)
            {
                value = Enum.Parse(type, input, true);
                return true;
            }

            if (type == typeof(string))
            {
                value = input;
                return true;
            }

            if (type == typeof(bool))
            {
                if (bool.TryParse(input, out var b))
                {
                    value = b;
                    return true;
                }
                value = input == "1";
                return (bool)value == (input == "1");
            }

            if (type == typeof(int))
            {
                var ok = int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i);
                value = i;
                return ok;
            }

            if (type == typeof(float))
            {
                var ok = float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out var f);
                value = f;
                return ok;
            }

            if (type == typeof(double))
            {
                var ok = double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out var d);
                value = d;
                return ok;
            }

            if (type == typeof(long))
            {
                var ok = long.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l);
                value = l;
                return ok;
            }

            if (type == typeof(short))
            {
                var ok = short.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var s);
                value = s;
                return ok;
            }

            if (type == typeof(byte))
            {
                var ok = byte.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var b);
                value = b;
                return ok;
            }

            if (type == typeof(uint))
            {
                var ok = uint.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var u);
                value = u;
                return ok;
            }

            if (type == typeof(ulong))
            {
                var ok = ulong.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ul);
                value = ul;
                return ok;
            }

            if (type == typeof(ushort))
            {
                var ok = ushort.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var us);
                value = us;
                return ok;
            }

            if (type == typeof(sbyte))
            {
                var ok = sbyte.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var sb);
                value = sb;
                return ok;
            }

            if (type == typeof(char))
            {
                var ok = char.TryParse(input, out var c);
                value = c;
                return ok;
            }

            if (type == typeof(decimal))
            {
                var ok = decimal.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out var d);
                value = d;
                return ok;
            }

            // Fall back to Convert, which handles most other primitives
            value = Convert.ChangeType(input, type, CultureInfo.InvariantCulture);
            return true;
        }
        catch (Exception ex)
        {
            exception = ex;
            value = null;
            return false;
        }
    }

    public static bool TryParse<T>(string input, out T value, out Exception exception)
    {
        if (TryParse(input, typeof(T), out var obj, out exception))
        {
            value = (T)obj;
            return true;
        }

        value = default;
        return false;
    }

    public static string ToStringForInput(object obj, Type type)
    {
        if (obj == null) return "null";
        return obj.ToString();
    }

    public static string ToStringForInput<T>(T obj)
        => obj?.ToString() ?? "null";

    public static string GetExampleInput(Type type)
    {
        if (type == null) return "";

        if (type.IsEnum)
            return "Enum value";

        if (type == typeof(string))
            return "text";

        if (type == typeof(bool))
            return "true/false";

        if (type == typeof(int) || type == typeof(short) || type == typeof(long) ||
            type == typeof(byte) || type == typeof(sbyte))
            return "123";

        if (type == typeof(float) || type == typeof(double) || type == typeof(decimal))
            return "1.5";

        return type.Name;
    }
}
