using System.Reflection;
using SaS2Explorer.UI;
using Color = Common.Color;

namespace SaS2Explorer.CacheObject.IValues;

/// <summary>
/// Editor for method/constructor arguments. Shows one input row per
/// parameter, prefilled from the member's ArgInputTexts, plus Run and Reset
/// buttons. Run parses the inputs and evaluates the member.
/// </summary>
public class InteractiveArgs : InteractiveValue
{
    private CacheMember _member;
    private readonly List<InputFieldRef> _inputs = [];
    private UIObject _content;

    public override void OnBorrowed(CacheObjectBase owner)
    {
        base.OnBorrowed(owner);
        _member = owner as CacheMember;
    }

    public override void SetValue(object value)
    {
        // Args editor has no value; the member reference is the state.
    }

    public override UIObject CreateContent(UIObject parent)
    {
        UIRoot = new UIObject("InteractiveArgs", parent);
        UIRoot.Rect = new UIRect(0, 0, 1310, 120);
        _content = new UIObject("ArgsContent", UIRoot);
        _content.Rect = new UIRect(4, 4, 1300, 100);
        return UIRoot;
    }

    /// <summary>(Re)builds the parameter rows. Called after borrow so the
    /// member's arguments are known. Idempotent: destroys old rows first.</summary>
    public void BuildRows()
    {
        if (_member == null || UIRoot == null) return;

        _content?.Destroy();
        _content = new UIObject("ArgsContent", UIRoot);
        _content.Rect = new UIRect(4, 4, 1300, 100);
        _inputs.Clear();

        var parameters = _member.Arguments;
        var y = 4;
        for (int i = 0; i < parameters.Length; i++)
        {
            var pi = parameters[i];
            Type pt = pi.ParameterType;
            if (pt.IsByRef) pt = pt.GetElementType();

            var label = UIFactory.CreateLabel(_content, "ArgLabel" + i,
                $"{pt.Name} {pi.Name}:", TextAnchor.MiddleLeft);
            label.gameObject.Rect = new UIRect(0, y, 340, 26);

            var input = UIFactory.CreateInputField(_content, "ArgInput" + i, GetExample(pt));
            input.GameObject.Rect = new UIRect(350, y, 700, 26);
            if (_member.ArgInputTexts.Count > i)
                input.Text = _member.ArgInputTexts[i];
            _inputs.Add(input);

            y += 30;
        }

        // Run and Reset below the rows
        var run = UIFactory.CreateButton(_content, "RunButton", "Run", new Color(0.2f, 0.3f, 0.2f));
        run.GameObject.Rect = new UIRect(0, y + 4, 120, 26);
        run.OnClick += () =>
        {
            SyncTexts();
            var args = _member.ParseArgs();
            if (args == null)
            {
                ExplorerCore.LogWarning("Cannot evaluate: argument parse failed.");
                return;
            }
            _member.EvaluateAndSetCell();
        };

        var reset = UIFactory.CreateButton(_content, "ResetButton", "Reset", new Color(0.25f, 0.25f, 0.25f));
        reset.GameObject.Rect = new UIRect(140, y + 4, 120, 26);
        reset.OnClick += () =>
        {
            for (int i = 0; i < _inputs.Count; i++)
            {
                _inputs[i].Text = "";
                if (i < _member.ArgInputTexts.Count) _member.ArgInputTexts[i] = "";
            }
        };

        var h = y + 4 + 30 + 8;
        _content.Rect = new UIRect(4, 4, 1300, h);
        UIRoot.Rect = new UIRect(0, 0, 1310, h + 8);
    }

    private void SyncTexts()
    {
        for (int i = 0; i < _inputs.Count; i++)
        {
            if (i < _member.ArgInputTexts.Count)
                _member.ArgInputTexts[i] = _inputs[i].Text;
            else
                _member.ArgInputTexts.Add(_inputs[i].Text);
        }
    }

    private static string GetExample(Type t)
    {
        if (t == null) return "...";
        if (t == typeof(string)) return "...";
        if (t.IsEnum) return "Enum value";
        if (t == typeof(bool)) return "true/false";
        if (t == typeof(int) || t == typeof(float) || t == typeof(double) ||
            t == typeof(long) || t == typeof(short) || t == typeof(byte))
            return "0";
        return "...";
    }
}
