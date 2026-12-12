using Mono.CSharp;
using SaS2Explorer.UI;
using SaS2Explorer.UI.Panels;

#nullable enable

namespace SaS2Explorer.CSConsole;

/// <summary>
/// Game-native C# console. Uses a single-line input field (the game's glyph
/// text + PlayerKeyboard text entry), the Mono.CSharp evaluator (mcs.dll),
/// script files, and the log panel for output.
/// </summary>
public class ConsoleController
{
    private readonly ConsoleScriptEvaluator _evaluator;
    private readonly LexerBuilder _lexer;
    private readonly CSAutoCompleter _completer;
    private readonly HashSet<string> usingDirectives = [];

    private bool sreNotSupported { get; set; }

    private static CSConsolePanel _panel => UIManager.GetPanel<CSConsolePanel>();

    public static string ScriptsFolder => Path.Combine(ExplorerCore.ExplorerFolder, "Scripts");

    private static readonly string[] DefaultUsing =
    [
        "System",
        "System.Linq",
        "System.Text",
        "System.Collections",
        "System.Collections.Generic",
        "System.Reflection",
        "Common",
        "ProjectMage",
        "SaS2Explorer",
    ];

    public static ConsoleController? Instance { get; set; }

    public ConsoleController()
    {
        _evaluator = new ConsoleScriptEvaluator();
        _lexer = new LexerBuilder();
        _completer = new CSAutoCompleter();

        SetupHelpInteraction();

        try
        {
            ResetConsole(false);
            // ensure the compiler is supported (if this fails then SRE is probably stripped)
            _evaluator.Compile("0 == 0");
        }
        catch (Exception ex)
        {
            DisableConsole(ex);
            return;
        }

        // Run startup script
        try
        {
            if (!Directory.Exists(ScriptsFolder))
            {
                Directory.CreateDirectory(ScriptsFolder);
            }

            string startupPath = Path.Combine(ScriptsFolder, "startup.cs");
            if (File.Exists(startupPath))
            {
                int index = codes.FindIndex(x => x.Label == "startup.cs");
                if (index <= 0)
                {
                    throw new Exception("Can't loaded script");
                }
                SelectedDropDown(index);
                Evaluate();
            }
        }
        catch (Exception ex)
        {
            ExplorerCore.LogWarning($"Exception executing startup script: {ex}");
        }
    }

    public static void Init()
    {
        Instance = new ConsoleController();
    }

    public static InputFieldRef Input => _panel?.Input ?? null!;

    public static string[]? GetCompletions(string inputs, out string prefix)
    {
        prefix = "";
        return Instance?._evaluator.GetCompletions(inputs, out prefix);
    }

    public static void Update()
        => Instance?.UpdateImp();

    #region Evaluating

    public void ResetConsole() => ResetConsole(true);

    public void ResetConsole(bool logSuccess = true)
    {
        if (sreNotSupported)
        {
            return;
        }

        _evaluator.Recreate();

        usingDirectives.Clear();
        foreach (string use in DefaultUsing)
        {
            AddUsing(use);
        }

        ReloadAndRefreshScript();

        if (logSuccess)
        {
            ExplorerCore.Log("C# Console reset.");
        }
    }

    public void AddUsing(string assemblyName)
    {
        if (!usingDirectives.Contains(assemblyName))
        {
            Evaluate($"using {assemblyName};", true);
            usingDirectives.Add(assemblyName);
        }
    }

    public void Evaluate()
    {
        if (sreNotSupported)
        {
            return;
        }

        string text = _panel?.Input.Text ?? "";
        Evaluate(text);
        AddToHistory(text);
    }

    public void Evaluate(string input, bool supressLog = false)
    {
        if (sreNotSupported)
            return;

        _evaluator.Initialize();

        try
        {
            Compile(input, supressLog);
        }
        catch (FormatException fex)
        {
            if (!supressLog)
            {
                ExplorerCore.LogWarning(fex.Message);
            }
        }
        catch (Exception ex)
        {
            if (!supressLog)
            {
                ExplorerCore.LogWarning(ex);
            }
        }
    }

    private void Compile(string input, bool supressLog = false)
    {
        // Compile the code. If it returned a CompiledMethod, it is REPL.
        CompiledMethod? repl = _evaluator.Compile(input);

        if (repl != null)
        {
            REPLInvoke(repl);
        }
        else
        {
            CsCompile(supressLog);
        }
    }

    private void REPLInvoke(CompiledMethod repl)
    {
        // Valid REPL, we have a delegate to the evaluation.
        try
        {
            object? ret = null;
            repl.Invoke(ref ret);
            string? result = ret?.ToString();
            if (!string.IsNullOrEmpty(result))
            {
                ExplorerCore.Log($"Invoked REPL, result: {ret}");
            }
            else
            {
                ExplorerCore.Log("Invoked REPL (no return value)");
            }
        }
        catch (Exception ex)
        {
            ExplorerCore.LogWarning($"Exception invoking REPL: {ex}");
        }
    }

    private void CsCompile(bool supressLog = false)
    {
        // The compiled code was not REPL, so it was a using directive or it defined classes.

        string? output = _evaluator.ToString();
        if (output == null ||
            string.IsNullOrEmpty(output))
        {
            return;
        }

        string[] outputSplit = output.Split('\n');
        if (outputSplit.Length >= 2)
        {
            output = outputSplit[outputSplit.Length - 2];
        }

        _evaluator.ClearOutput();

        if (ScriptEvaluator._reportPrinter?.ErrorsCount > 0)
        {
            throw new FormatException($"Unable to compile the code. Evaluator's last output was:\r\n{output}");
        }
        else if (!supressLog)
        {
            ExplorerCore.Log("Code compiled without errors.");
        }
    }

    #endregion

    #region History

    private readonly List<string> _history = [];
    private int _historyIndex = -1;

    private void AddToHistory(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _history.Add(text);
        _historyIndex = _history.Count;
    }

    public void HistoryUp()
    {
        if (_history.Count == 0) return;
        _historyIndex = Math.Max(0, _historyIndex - 1);
        _panel.Input.Text = _history[_historyIndex];
        _panel.Input.CaretIndex = _panel.Input.Text.Length;
    }

    public void HistoryDown()
    {
        if (_history.Count == 0) return;
        _historyIndex++;
        if (_historyIndex >= _history.Count)
        {
            _historyIndex = _history.Count;
            _panel.Input.Text = "";
            return;
        }
        _panel.Input.Text = _history[_historyIndex];
        _panel.Input.CaretIndex = _panel.Input.Text.Length;
    }

    #endregion

    public void UpdateAutocomplete()
    {
        if (sreNotSupported) return;
        _completer.CheckAutocompletes();
    }

    /// <summary>Current dropdown selection's full text (help or script).</summary>
    public string GetCurrentCodePreview()
    {
        var panel = _panel;
        if (panel == null) return "";
        int idx = panel.DropdownValue;
        if (idx < 0 || idx >= codes.Count) return "";
        return codes[idx].Code ?? "";
    }

    #region Update loop

    public void UpdateImp()
    {
        if (sreNotSupported)
        {
            return;
        }

        var input = _panel?.Input;
        if (input == null || !input.InputField.focused) return;

        // Enter evaluates (handled by the input field's OnEndEdit), up/down
        // arrows navigate history via the game's PlayerKeyboard.
    }

    #endregion

    #region Autocompletes

    public static void InsertSuggestionAtCaret(string suggestion)
        => Instance?.InsertSuggestionAtCaretImp(suggestion);

    private void InsertSuggestionAtCaretImp(string suggestion)
    {
        var input = _panel?.Input;
        if (input == null) return;
        input.Text = input.Text.Insert(input.CaretIndex, suggestion);
        input.CaretIndex = input.CaretIndex + suggestion.Length;
    }

    #endregion

    #region "Help" interaction

    private void DisableConsole(Exception ex)
    {
        sreNotSupported = true;
        ExplorerCore.LogError($"The C# Console has been disabled. {ex}");
    }

    private class CodeInfo(string label, string code)
    {
        public string Label { get; } = label;
        public string Code { get; set; } = code;
    }

    private readonly List<CodeInfo> codes =
    [
        new CodeInfo("Welcome", STARTUP_TEXT),
        new CodeInfo("Usings", HELP_USINGS),
        new CodeInfo("REPL", HELP_REPL),
        new CodeInfo("Classes", HELP_CLASSES),
        new CodeInfo("Coroutines", HELP_COROUTINES)
    ];

    public void SetupHelpInteraction()
    {
        if (_panel == null) return;
        _panel.SetupDropdown(codes.Select(c => c.Label).ToList());
        ReloadAndRefreshScript();
    }

    public void SelectedDropDown(int index)
    {
        if (codes.Count <= index)
        {
            return;
        }

        if (_panel != null) _panel.Input.Text = codes[index].Code;
    }

    public void ReloadAndRefreshScript()
    {
        if (!Directory.Exists(ScriptsFolder))
        {
            return;
        }

        string[] files = Directory.GetFiles(ScriptsFolder, "*.cs", SearchOption.AllDirectories);
        if (files.Length == 0)
        {
            return;
        }

        ExplorerCore.Log("Reloading all scripts...");

        int prevSelect = _panel != null ? _panel.DropdownValue : 0;

        if (codes.Count > 5)
        {
            codes.RemoveRange(5, codes.Count - 5);
        }

        foreach (string file in files)
        {
            try
            {
                string label = Path.GetFileName(file);
                string code = File.ReadAllText(file);
                codes.Add(new CodeInfo(label, code));
            }
            catch
            {
                ExplorerCore.LogWarning($"fail load : {file}");
            }
        }

        _panel?.SetupDropdown(codes.Select(c => c.Label).ToList());
        SelectedDropDown(prevSelect);
    }

    internal const string STARTUP_TEXT = @"// Welcome to the SaS2Explorer C# Console!

// It is recommended to use the Log panel (or a console log window) while using this tool.
// Use the Help dropdown to see detailed examples of how to use the console.

// To execute a script automatically on startup, put the script at 'SaS2Explorer\Scripts\startup.cs'";

    internal const string HELP_USINGS = @"// You can add a using directive to any namespace, but you must compile for it to take effect.
// It will remain in effect until you Reset the console.
using System.Collections.Generic;

// To see your current usings, use the ""GetUsing();"" helper.
// Note: You cannot add usings and evaluate REPL at the same time.";

    internal const string HELP_REPL = @"/* REPL (Read-Evaluate-Print-Loop) is a way to execute code immediately.
 * REPL code cannot contain any using directives or classes.
 * The return value of the last line of your REPL will be printed to the log.
 * Variables defined in REPL will exist until you Reset the console.
*/

// eg: This code would print 'Hello, World!', and then print 6 as the return value.
Log(""Hello, world!"");
var x = 5;
++x;

/* The following helpers are available in REPL mode:
 * CurrentTarget;     - System.Object, the target of the active Inspector tab
 * AllTargets;        - System.Object[], the targets of all Inspector tabs
 * Log(obj);          - prints a message to the console log
 * Inspect(obj);      - inspect the object with the Inspector
 * Inspect(someType); - inspect a Type with static reflection
 * Copy(obj);         - copies the object to the Explorer Clipboard
 * Paste();           - System.Object, the contents of the Clipboard.
 * GetUsing();        - prints the current using directives to the console log
 * GetVars();         - prints the names and values of the REPL variables you have defined
 * GetClasses();      - prints the names and members of the classes you have defined
 * help;              - the default REPL help command, contains additional helpers.
*/";

    internal const string HELP_CLASSES = @"// Classes you compile will exist until the application closes.
// You can soft-overwrite a class by compiling it again with the same name. The old class will still technically exist in memory.

// Compiled classes can be accessed from both inside and outside this console.

public class HelloWorld
{
    public static void Main()
    {
        SaS2Explorer.ExplorerCore.Log(""Hello, world!"");
    }
}

// In REPL, you could call the example method above with ""HelloWorld.Main();""
// Note: The compiler does not allow you to run REPL code and define classes at the same time.

// In REPL, use the ""GetClasses();"" helper to see the classes you have defined since the last Reset.";

    internal const string HELP_COROUTINES = @"// Coroutines are not supported by the MonoGame port; use the game's own update loop
// via a Harmony patch instead. This console supports everything else.";

    #endregion
}
