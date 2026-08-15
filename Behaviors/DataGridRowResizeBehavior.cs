using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace FinanceFlow.Presentation.Behaviors;

public static class DataGridRowResizeBehavior
{
    public static readonly AttachedProperty<bool> EnableRowResizeProperty =
        AvaloniaProperty.RegisterAttached<DataGrid, bool>(
            "EnableRowResize",
            typeof(DataGridRowResizeBehavior));

    public static bool GetEnableRowResize(DataGrid grid) => grid.GetValue(EnableRowResizeProperty);

    public static void SetEnableRowResize(DataGrid grid, bool value) => grid.SetValue(EnableRowResizeProperty, value);

    private const double HitZone = 6;
    private const double MinRowHeight = 30;
    private const double MaxRowHeight = 600;

    private sealed class GridState
    {
        public bool Hooking;
        public bool IsResizing;
        public DataGridRow? Row;
        public double StartY;
        public double StartHeight;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DataGrid, GridState> _states = new();

    static DataGridRowResizeBehavior()
    {
        EnableRowResizeProperty.Changed.AddClassHandler<DataGrid>((grid, e) =>
        {
            if (e.NewValue is true)
                Hook(grid);
            else
                Unhook(grid);
        });
    }

    private static GridState State(DataGrid grid) => _states.GetOrCreateValue(grid);

    private static void Hook(DataGrid grid)
    {
        var state = State(grid);
        if (state.Hooking) return;
        state.Hooking = true;
        grid.PointerMoved += OnPointerMoved;
        grid.PointerPressed += OnPointerPressed;
        grid.PointerReleased += OnPointerReleased;
        grid.PointerCaptureLost += OnPointerCaptureLost;
    }

    private static void Unhook(DataGrid grid)
    {
        var state = State(grid);
        if (!state.Hooking) return;
        state.Hooking = false;
        state.IsResizing = false;
        state.Row = null;
        grid.PointerMoved -= OnPointerMoved;
        grid.PointerPressed -= OnPointerPressed;
        grid.PointerReleased -= OnPointerReleased;
        grid.PointerCaptureLost -= OnPointerCaptureLost;
    }

    private static void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        var grid = (DataGrid)sender!;
        var state = State(grid);

        if (state.IsResizing && state.Row is not null && e.Pointer.Captured == grid)
        {
            var delta = e.GetPosition(grid).Y - state.StartY;
            var height = Math.Clamp(state.StartHeight + delta, MinRowHeight, MaxRowHeight);
            state.Row.Height = height;
            return;
        }

        var row = FindRow(e.Source);
        if (row is null)
        {
            grid.Cursor = Cursor.Default;
            return;
        }

        var p = e.GetPosition(row);
        var overBoundary = p.X <= grid.RowHeaderWidth + 2 && p.Y >= row.Bounds.Height - HitZone;
        grid.Cursor = overBoundary ? new Cursor(StandardCursorType.SizeNorthSouth) : Cursor.Default;
    }

    private static void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var grid = (DataGrid)sender!;
        var state = State(grid);

        if (!e.GetCurrentPoint(grid).Properties.IsLeftButtonPressed)
            return;

        var row = FindRow(e.Source);
        if (row is null)
            return;

        var p = e.GetPosition(row);
        var overBoundary = p.X <= grid.RowHeaderWidth + 2 && p.Y >= row.Bounds.Height - HitZone;
        if (!overBoundary)
            return;

        state.IsResizing = true;
        state.Row = row;
        state.StartY = e.GetPosition(grid).Y;
        state.StartHeight = double.IsNaN(row.Height) ? row.Bounds.Height : row.Height;
        row.MinHeight = MinRowHeight;
        row.MaxHeight = MaxRowHeight;
        e.Pointer.Capture(grid);
        e.Handled = true;
    }

    private static void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        var grid = (DataGrid)sender!;
        var state = State(grid);
        if (!state.IsResizing)
            return;
        state.IsResizing = false;
        state.Row = null;
        e.Pointer.Capture(null);
    }

    private static void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        var grid = (DataGrid)sender!;
        var state = State(grid);
        state.IsResizing = false;
        state.Row = null;
    }

    private static DataGridRow? FindRow(object? source)
    {
        if (source is not Visual visual)
            return null;

        while (visual is not null)
        {
            if (visual is DataGridRow row)
                return row;
            visual = visual.GetVisualParent();
        }

        return null;
    }
}
