using System;
using System.IO;

namespace SaS2Explorer.Utility;

public static class IOUtility
{
    /// <summary>
    /// Makes a string a valid file name, replacing path-illegal characters.
    /// </summary>
    public static string EnsureValidFilePath(string input)
    {
        if (string.IsNullOrEmpty(input)) return "null";

        var invalid = Path.GetInvalidFileNameChars();
        var chars = input.ToCharArray();
        for (var i = 0; i < chars.Length; i++)
        {
            if (Array.IndexOf(invalid, chars[i]) >= 0)
                chars[i] = '_';
        }

        return new string(chars);
    }
}

public static class ArgumentUtility
{
    public static readonly Type[] EmptyTypes = [];
    public static readonly object[] EmptyArgs = [];
}
