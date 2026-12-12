using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace SaS2Explorer.Utility;

/// <summary>
/// Replacement for UniverseLib.Utility.ReflectionUtility.
/// </summary>
public static class ReflectionUtility
{
    public const BindingFlags FLAGS = BindingFlags.Instance | BindingFlags.Static |
                                      BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;

    public static IEnumerable<string> AllNamespaces
    {
        get
        {
            var namespaces = new HashSet<string>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    foreach (var type in asm.GetTypes())
                    {
                        if (type.Namespace != null)
                            namespaces.Add(type.Namespace);
                    }
                }
                catch
                {
                    // assembly has unloadable types, skip
                }
            }
            return namespaces;
        }
    }

    /// <summary>Finds a type by name across all loaded assemblies. Supports simple names and full names.</summary>
    public static Type GetTypeByName(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;

        var type = Type.GetType(name);
        if (type != null) return type;

        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            try
            {
                type = asm.GetType(name);
                if (type != null) return type;
            }
            catch
            {
                // skip
            }
        }

        // Try simple name matching
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try
            {
                types = asm.GetTypes();
            }
            catch
            {
                continue;
            }

            foreach (var t in types)
            {
                if (t.Name == name || t.FullName == name || t.FullName?.Contains(name) == true)
                    return t;
            }
        }

        return null;
    }

    /// <summary>Returns all base types of a type, from the type itself upward.</summary>
    public static Type[] GetAllBaseTypes(Type type)
    {
        var types = new List<Type>();
        while (type != null && type != typeof(object))
        {
            types.Add(type);
            type = type.BaseType;
        }
        return types.ToArray();
    }

    public static void GetImplementationsOf(Type baseType, Action<HashSet<Type>> callback, bool includeAbstract = false, bool includeInterfaces = false, bool sort = true)
    {
        var result = new HashSet<Type>();
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try
            {
                types = asm.GetTypes();
            }
            catch
            {
                continue;
            }

            foreach (var type in types)
            {
                try
                {
                    if (type == baseType) continue;
                    if (baseType.IsAssignableFrom(type) &&
                        (includeAbstract || !type.IsAbstract) &&
                        (includeInterfaces || !type.IsInterface))
                    {
                        result.Add(type);
                    }
                }
                catch
                {
                    // skip
                }
            }
        }

        callback?.Invoke(result);
    }

    public static bool IsDictionary(Type type)
    {
        return TryGetEntryTypes(type, out _, out _);
    }

    public static bool IsEnumerable(Type type)
    {
        if (type == typeof(string)) return false;
        return typeof(IEnumerable).IsAssignableFrom(type);
    }

    public static bool TryGetEntryType(Type type, out Type entryType)
    {
        if (type.IsArray)
        {
            entryType = type.GetElementType();
            return true;
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
        {
            entryType = type.GetGenericArguments()[0];
            return true;
        }

        entryType = null;
        return false;
    }

    public static bool TryGetEntryTypes(Type type, out Type keyType, out Type valueType)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Dictionary<,>))
        {
            var args = type.GetGenericArguments();
            keyType = args[0];
            valueType = args[1];
            return true;
        }

        keyType = null;
        valueType = null;
        return false;
    }

    public static bool TryGetEnumerator(object obj, out IEnumerator enumerator)
    {
        enumerator = null;
        if (obj == null) return false;

        var method = obj.GetType().GetMethod("GetEnumerator", Type.EmptyTypes);
        if (method != null)
        {
            try
            {
                enumerator = method.Invoke(obj, null) as IEnumerator;
                return enumerator != null;
            }
            catch
            {
                return false;
            }
        }

        return false;
    }

    public static bool TryGetDictEnumerator(object obj, out IEnumerator<DictionaryEntry> enumerator)
    {
        enumerator = null;
        if (obj == null) return false;

        var method = obj.GetType().GetMethod("GetEnumerator", Type.EmptyTypes);
        if (method != null)
        {
            try
            {
                var raw = method.Invoke(obj, null) as IEnumerator;
                if (raw == null) return false;
                var list = new List<DictionaryEntry>();
                while (raw.MoveNext())
                {
                    var entry = raw.Current;
                    var de = new DictionaryEntry(
                        entry.GetType().GetProperty("Key")?.GetValue(entry, null),
                        entry.GetType().GetProperty("Value")?.GetValue(entry, null));
                    list.Add(de);
                }
                enumerator = list.GetEnumerator();
                return true;
            }
            catch
            {
                return false;
            }
        }

        return false;
    }

    /// <summary>
    /// Finds "singleton-like" static instances of a type: static fields or properties
    /// on any type that hold an instance of the searched type, plus (for Unity ports)
    /// object finders. SaS2 has no Unity Object.FindObjectsOfType, so we rely on
    /// static members and registered managers.
    /// </summary>
    public static void FindSingleton(string[] names, Type type, BindingFlags flags, List<object> results)
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try
            {
                types = asm.GetTypes();
            }
            catch
            {
                continue;
            }

            foreach (var t in types)
            {
                try
                {
                    foreach (var field in t.GetFields(FLAGS))
                    {
                        if (!field.IsStatic) continue;
                        if (names != null && names.Length > 0 && !names.Contains(field.Name)) continue;
                        var value = field.GetValue(null);
                        if (value != null && type.IsInstanceOfType(value))
                            results.Add(value);
                    }

                    foreach (var prop in t.GetProperties(FLAGS))
                    {
                        if (!prop.GetGetMethod(true)?.IsStatic ?? true) continue;
                        if (names != null && names.Length > 0 && !names.Contains(prop.Name)) continue;
                        try
                        {
                            var value = prop.GetValue(null, null);
                            if (value != null && type.IsInstanceOfType(value))
                                results.Add(value);
                        }
                        catch
                        {
                            // skip
                        }
                    }
                }
                catch
                {
                    // skip
                }
            }
        }
    }
}
