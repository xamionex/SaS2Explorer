using System;
using ProjectMage.config;
using System.Collections.Generic;
using System.Text;
using Color = Common.Color;
using Vector2 = Common.Vector2;

namespace SaS2Explorer.UI.Panels;

/// <summary>
/// Log panel. Collects explorer log messages and renders them with color
/// coding (white = log, yellow = warning, red = error).
/// </summary>
public class LogPanel : PanelBase
{
    public sealed class LogItem
    {
        public string Message;
        public LogType Type;
        public float Time;

        // Measuring wraps the whole message, so the result is kept until the font or language changes.
        public int LineCount;
        public int LineCountKey = -1;
    }

    private static readonly List<LogItem> Logs = [];
    private static readonly List<LogItem> FilteredLogs = [];

    private static bool _filterLog = true;
    private static bool _filterWarning = true;
    private static bool _filterError = true;
    private static bool _autoScroll = true;
    private static string _search = "";

    private float _scrollOffset;
    private float _contentHeight;

    private const float RowHeight = 20f;
    private const float SearchHeight = 30f;
    private const float FilterHeight = 28f;
    private const float ButtonWidth = 90f;
    private const float Margin = 10f;

    // The game's Text.DrawText advances wrapped lines by 60 * size pixels;
    // at the 0.45 scale used here that is 27px per line.
    private const float LogFontSize = 0.45f;
    private const float LineHeight = 60f * LogFontSize;
    private const float LogMaxWidth = 1880f;

    public LogPanel() : base() { }

    public static void Log(string message, LogType logType)
    {
        Logs.Add(new LogItem
        {
            Message = message,
            Type = logType,
            Time = Environment.TickCount
        });
        if (Logs.Count > 5000)
            Logs.RemoveRange(0, Logs.Count - 5000);

        RebuildFiltered();
    }

    private static void RebuildFiltered()
    {
        FilteredLogs.Clear();
        foreach (var item in Logs)
        {
            bool matchesType = (_filterLog && item.Type == LogType.Log) ||
                               (_filterWarning && item.Type == LogType.Warning) ||
                               (_filterError && (item.Type == LogType.Error || item.Type == LogType.Exception));
            if (!matchesType) continue;

            if (!string.IsNullOrEmpty(_search) &&
                item.Message.IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0)
                continue;

            FilteredLogs.Add(item);
        }
    }

    public override void Construct()
    {
        // Search bar
        var searchRow = UIFactory.CreateHorizontalGroup(ContentRoot, "SearchRow", true, false,
            TextAnchor.UpperLeft, new Vector4(Margin, Margin, Margin, 0), 6);
        searchRow.Rect = new UIRect(0, 0, 1920, (int)SearchHeight);

        var searchLabel = UIFactory.CreateLabel(searchRow, "SearchLabel", "Search: ");
        searchLabel.gameObject.Rect = new UIRect(0, 0, 90, (int)SearchHeight);

        var searchInput = UIFactory.CreateInputField(searchRow, "SearchInput", "filter logs...");
        searchInput.GameObject.Rect = new UIRect(96, 0, 500, (int)SearchHeight);
        searchInput.OnValueChanged = s =>
        {
            _search = s;
            RebuildFiltered();
        };

        // Filter buttons (below the search bar, not over it)
        var filterRow = UIFactory.CreateHorizontalGroup(ContentRoot, "FilterRow", true, false,
            TextAnchor.UpperLeft, new Vector4(Margin, SearchHeight + Margin, Margin, 0), 6);
        filterRow.Rect = new UIRect(0, (int)SearchHeight, 1920, (int)FilterHeight);

        var logBtn = UIFactory.CreateButton(filterRow, "LogBtn", "Log");
        logBtn.GameObject.Rect = new UIRect(0, 0, (int)ButtonWidth, (int)FilterHeight);
        logBtn.OnClick = () => { _filterLog = !_filterLog; RebuildFiltered(); };

        var warnBtn = UIFactory.CreateButton(filterRow, "WarnBtn", "Warning");
        warnBtn.GameObject.Rect = new UIRect((int)(ButtonWidth + 6), 0, (int)ButtonWidth, (int)FilterHeight);
        warnBtn.OnClick = () => { _filterWarning = !_filterWarning; RebuildFiltered(); };

        var errBtn = UIFactory.CreateButton(filterRow, "ErrBtn", "Error");
        errBtn.GameObject.Rect = new UIRect((int)((ButtonWidth + 6) * 2), 0, (int)ButtonWidth, (int)FilterHeight);
        errBtn.OnClick = () => { _filterError = !_filterError; RebuildFiltered(); };

        var clearBtn = UIFactory.CreateButton(filterRow, "ClearBtn", "Clear");
        clearBtn.GameObject.Rect = new UIRect((int)((ButtonWidth + 6) * 3), 0, (int)ButtonWidth, (int)FilterHeight);
        clearBtn.OnClick = () =>
        {
            Logs.Clear();
            RebuildFiltered();
        };

        // Auto scroll toggle (checkbox + label)
        var autoToggleObj = UIFactory.CreateToggle(filterRow, "AutoScrollToggle", out var autoToggle, out var autoToggleText,
            "Auto Scroll");
        autoToggleObj.Rect = new UIRect((int)((ButtonWidth + 6) * 4) + 20, 5, 18, 18);
        autoToggleText.gameObject.Rect = new UIRect((int)((ButtonWidth + 6) * 4) + 44, 0, 120, (int)FilterHeight);
        autoToggle.isOn = _autoScroll;
        autoToggle.OnValueChanged += v => _autoScroll = v;
    }

    /// <summary>Number of wrapped lines a message occupies at the log font size.</summary>
    private static int GetLineCount(LogItem item)
    {
        var key = ConfigMgr.language * 2 + (ConfigMgr.accessiblefont ? 1 : 0);
        if (item.LineCountKey != key)
        {
            item.LineCount = MeasureLineCount(item.Message);
            item.LineCountKey = key;
        }

        return item.LineCount;
    }

    private static int MeasureLineCount(string message)
    {
        if (string.IsNullOrEmpty(message)) return 1;

        int lines = 1;
        var sb = new StringBuilder(message);
        float width = Menumancer.hud.Text.GetStringSpace(sb, LogFontSize, null, 0);

        // The word-wrap in DrawText breaks at spaces at maxLen. Estimate by
        // counting line breaks plus the wrapped width.
        int newlines = 0;
        for (int i = 0; i < message.Length; i++)
        {
            if (message[i] == '\n') newlines++;
        }
        lines += newlines;

        if (width > LogMaxWidth)
            lines += (int)(width / LogMaxWidth);

        return lines;
    }

    public override void Update()
    {
        if (!Enabled) return;
        RebuildFiltered();

        // Content area is below the search + filter rows, inside the panel.
        var contentTop = SearchHeight + FilterHeight + Margin;
        var contentBottom = ContentRoot.Rect.Height - Margin;
        _contentHeight = 0f;
        foreach (var item in FilteredLogs)
            _contentHeight += GetLineCount(item) * LineHeight;

        var visible = contentBottom - contentTop;
        if (_autoScroll)
        {
            _scrollOffset = Math.Max(0f, _contentHeight - visible);
        }
        else
        {
            _scrollOffset = Math.Max(0f, Math.Min(_scrollOffset, Math.Max(0f, _contentHeight - visible)));
        }

        if (UIManager.ScrolledUp) _scrollOffset = Math.Max(0f, _scrollOffset - 40f);
        if (UIManager.ScrolledDown) _scrollOffset = Math.Min(Math.Max(0f, _contentHeight - visible), _scrollOffset + 40f);
    }

    public override void DrawContent(float scale)
    {
        if (!Enabled) return;

        // Draw in absolute screen space: the panel's ContentRoot is offset by
        // the tab bar, so base the log area on its absolute rect.
        var contentRect = ContentRoot.GetAbsoluteRect();
        var contentTop = SearchHeight + FilterHeight + Margin;
        var contentBottom = contentRect.Height - Margin;

        // Find the first item at/after the scroll offset (variable row heights).
        int first = 0;
        float acc = 0f;
        for (int i = 0; i < FilteredLogs.Count; i++)
        {
            float h = GetLineCount(FilteredLogs[i]) * LineHeight;
            if (acc + h > _scrollOffset)
            {
                first = i;
                break;
            }
            acc += h;
        }
        if (FilteredLogs.Count == 0) return;

        var y = (contentRect.Y + contentTop + acc - _scrollOffset) * scale;

        for (var i = first; i < FilteredLogs.Count; i++)
        {
            var item = FilteredLogs[i];
            if (item == null) continue;

            if (y > (contentRect.Y + contentBottom) * scale)
                break;

            var color = item.Type == LogType.Error || item.Type == LogType.Exception
                ? Color.Red
                : item.Type == LogType.Warning ? Color.Yellow : Color.White;

            var sb = new StringBuilder(item.Message);
            var loc = new Vector2((contentRect.X + 20) * scale, y + 14 * scale);
            Menumancer.hud.Text.DrawText(sb, loc, color, LogFontSize, 0, (contentRect.Width - 40) * scale, true, true);

            y += GetLineCount(item) * LineHeight * scale;
        }
    }
}
