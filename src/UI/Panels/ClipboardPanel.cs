namespace SaS2Explorer.UI.Panels;

/// <summary>
/// Explorer clipboard. In the game port this is an in-memory holder for a
/// single copied object; no OS clipboard integration (the game is MonoGame).
/// </summary>
public static class ClipboardPanel
{
    private static object _current;

    public static object Current => _current;

    public static void Copy(object obj)
    {
        _current = obj;
        ExplorerCore.Log($"Copied to clipboard: {obj}");
    }
}
