using System;
using System.Collections.Generic;
using Color = Common.Color;
using Vector2 = Common.Vector2;

namespace SaS2Explorer.UI;

/// <summary>Base interface for cells that can be pooled in a ScrollPool.</summary>
public interface ICell
{
    UIObject UIRoot { get; set; }
    int CurrentDataIndex { get; set; }
    void Enable();
    void Disable();
    void SetData(int index);
}

/// <summary>Non-generic scroll handler for the UIManager input routing.</summary>
public interface IScrollHandler
{
    void OnScroll(float amount);
}

/// <summary>Data source for a ScrollPool.</summary>
public interface ICellPoolDataSource<TCell> where TCell : ICell
{
    int ItemCount { get; }
    void OnCellBorrowed(TCell cell);
    void SetCell(TCell cell, int index);

    /// <summary>
    /// Per-item height override. Return 0 to use the pool's CellHeight.
    /// Used for rows that grow (e.g. an expanded value editor).
    /// </summary>
    float GetItemHeight(int index);
}

/// <summary>
/// Virtualized vertical list. Only visible cells are instantiated and reused.
/// Renders via the game-native UI toolkit.
/// </summary>
public class ScrollPool<TCell> : IScrollHandler where TCell : ICell, new()
{
    public UIObject UIRoot;
    public UIObject Viewport;
    public UIObject Content;

    public ICellPoolDataSource<TCell> DataSource { get; private set; }
    public float CellHeight { get; set; } = 28f;

    private readonly List<TCell> _pool = [];
    private readonly List<TCell> _activeCells = [];
    private float _scrollOffset;
    private bool _initialized;

    public void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
    }

    public void SetDataSource(ICellPoolDataSource<TCell> dataSource)
    {
        DataSource = dataSource;
        Refresh(true, false);
    }

    public void Refresh(bool forceRebuild, bool jumpToTop = false)
    {
        if (!_initialized || DataSource == null || Viewport == null) return;

        if (jumpToTop)
            _scrollOffset = 0f;

        // Keep the wheel-routing rect in sync with the viewport.
        UIManager.RegisterScrollPool(this, Viewport.GetAbsoluteRect(), Viewport);

        // Clear all pooled cells
        foreach (var cell in _activeCells)
        {
            cell.UIRoot?.SetActive(false);
            cell.Disable();
            _pool.Add(cell);
        }
        _activeCells.Clear();

        var viewRect = Viewport.GetAbsoluteRect();
        if (viewRect.Height <= 0)
        {
            UpdateContentSize();
            return;
        }

        // Find the first and last visible indices using per-item heights
        // (supports expanded rows that are taller than CellHeight).
        var heights = new List<float>();
        var count = DataSource.ItemCount;
        float acc = 0f;
        int startIndex = 0;
        bool started = false;
        for (int i = 0; i < count; i++)
        {
            float h = GetItemHeight(i);
            heights.Add(h);
            if (!started && acc + h > _scrollOffset)
            {
                startIndex = i;
                started = true;
            }
            acc += h;
        }
        if (count == 0) startIndex = 0;

        float endAcc = 0f;
        int endIndex = count;
        for (int i = 0; i < count; i++)
        {
            endAcc += heights[i];
            if (endAcc > _scrollOffset + viewRect.Height)
            {
                endIndex = i + 1;
                break;
            }
        }

        var contentRect = Content.GetAbsoluteRect();
        float y = 0f;
        for (int i = 0; i < startIndex; i++)
            y += GetItemHeight(i);

        for (var i = startIndex; i < endIndex; i++)
        {
            var cell = BorrowCell();
            if (cell.UIRoot == null)
            {
                // Fresh cell: let the data source build the row UI first.
                cell.UIRoot = new UIObject($"Cell_{i}", Content);
                DataSource.OnCellBorrowed(cell);
            }
            else
            {
                // Reused cell: re-parent under the (possibly rebuilt) content
                // and re-activate.
                cell.UIRoot.parent = Content;
                cell.UIRoot.SetActive(true);
            }

            float h = GetItemHeight(i);
            cell.UIRoot.Rect = new UIRect(0, (int)y, Math.Max(100, contentRect.Width), (int)h);
            cell.CurrentDataIndex = i;
            // Populate the cell via the data source (this is what actually
            // fills names/values/buttons into the row widgets).
            DataSource.SetCell(cell, i);
            cell.Enable();
            _activeCells.Add(cell);
            y += h;
        }

        UpdateContentSize();
    }

    private float GetItemHeight(int index)
    {
        try
        {
            float h = DataSource.GetItemHeight(index);
            return h > 0f ? h : CellHeight;
        }
        catch
        {
            return CellHeight;
        }
    }

    /// <summary>Borrows a pooled cell or creates a fresh one.</summary>
    private TCell BorrowCell()
    {
        if (_pool.Count > 0)
        {
            var cell = _pool[_pool.Count - 1];
            _pool.RemoveAt(_pool.Count - 1);
            return cell;
        }
        return new TCell();
    }

    public void OnScroll(float amount)
    {
        if (DataSource == null || Viewport == null) return;
        var viewRect = Viewport.GetAbsoluteRect();

        // Total content height using per-item heights.
        var count = DataSource.ItemCount;
        float total = 0f;
        for (int i = 0; i < count; i++)
            total += GetItemHeight(i);

        var maxOffset = Math.Max(0f, total - viewRect.Height);
        _scrollOffset = Math.Max(0f, Math.Min(maxOffset, _scrollOffset + amount));
        Refresh(false, false);
    }

    private void UpdateContentSize()
    {
        if (Content == null) return;
        var count = DataSource?.ItemCount ?? 0;
        float height = 0f;
        for (int i = 0; i < count; i++)
            height += GetItemHeight(i);
        // Content is a child of the viewport: its Y is the negative scroll
        // offset so the visible window slides over the virtualized list.
        Content.Rect = new UIRect(Content.Rect.X, -(int)_scrollOffset,
            Math.Max(100, Content.Rect.Width), Math.Max(1, (int)height));
    }

    public void ScrollToTop()
        => Refresh(true, true);
}

/// <summary>Simpler non-virtualized scrollable content container.</summary>
public class ScrollView
{
    public UIObject UIRoot;
    public UIObject Viewport;
    public UIObject Content;

    public Action<float> OnScroll;
    public float ScrollOffset;

    public void UpdateContentHeight(float height)
    {
        if (Content == null) return;
        Content.Rect = new UIRect(Content.Rect.X, Content.Rect.Y, Math.Max(100, Content.Rect.Width), (int)Math.Max(1, height));
    }

    public void HandleScroll(float amount)
    {
        if (Viewport == null) return;
        var viewRect = Viewport.GetAbsoluteRect();
        var contentRect = Content.GetAbsoluteRect();
        var maxOffset = Math.Max(0f, contentRect.Height - viewRect.Height);
        ScrollOffset = Math.Max(0f, Math.Min(maxOffset, ScrollOffset + amount));
        OnScroll?.Invoke(ScrollOffset);
    }
}
