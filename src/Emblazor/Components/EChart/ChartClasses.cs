namespace Emblazor;

/// <summary>
/// Slots of <see cref="EChart{TItem}"/>. Marks paint with <c>currentColor</c>, and each series sets its color to
/// <c>var(--e-chart-N)</c>, so a theme recolors charts by defining <c>--e-chart-1</c> to <c>--e-chart-6</c>
/// (for example on <see cref="Root"/>) and colors axes, labels and grid lines through their text color.
/// </summary>
public sealed record ChartClasses
{
    /// <summary>The chart. A good place to map <c>--e-chart-1</c> to <c>--e-chart-6</c> onto the theme's palette.</summary>
    public string? Root { get; init; }

    /// <summary>Wraps the SVG and the tooltip, which is positioned within it.</summary>
    public string? Canvas { get; init; }

    public string? Svg { get; init; }

    /// <summary>Horizontal grid lines, stroked with <c>currentColor</c>.</summary>
    public string? GridLine { get; init; }

    /// <summary>The zero line, stroked with <c>currentColor</c>.</summary>
    public string? AxisLine { get; init; }

    /// <summary>Tick and category labels, filled with <c>currentColor</c>.</summary>
    public string? AxisLabel { get; init; }

    /// <summary>Bars. Focusable with JavaScript; <c>data-active</c> while the pointer or focus is on them.</summary>
    public string? Bar { get; init; }

    public string? Line { get; init; }

    public string? Area { get; init; }

    /// <summary>Data points on lines and areas. Give them a stroke in the surface color so they stand off the line.</summary>
    public string? Point { get; init; }

    /// <summary>Pie and donut slices. A stroke in the surface color separates them.</summary>
    public string? Slice { get; init; }

    /// <summary>The vertical line that follows the pointer on line and area charts.</summary>
    public string? Crosshair { get; init; }

    /// <summary>The total in the middle of a donut.</summary>
    public string? CenterLabel { get; init; }

    public string? Empty { get; init; }

    public string? Legend { get; init; }

    /// <summary>A legend entry. Series entries become toggles with JavaScript, with <c>aria-pressed</c>.</summary>
    public string? LegendItem { get; init; }

    /// <summary>A legend key with <c>background: currentColor</c>. <c>data-shape="line"</c> on line charts.</summary>
    public string? Swatch { get; init; }

    public string? Tooltip { get; init; }

    public string? TooltipLabel { get; init; }

    public string? TooltipRow { get; init; }

    /// <summary>A tooltip row's series key, with <c>background: currentColor</c>.</summary>
    public string? TooltipKey { get; init; }

    public string? TooltipValue { get; init; }

    public string? TooltipSeries { get; init; }

    internal static readonly ChartClasses Default = new()
    {
        Root = "e-chart",
        Canvas = "e-chart__canvas",
        Svg = "e-chart__svg",
        GridLine = "e-chart__grid",
        AxisLine = "e-chart__axis",
        AxisLabel = "e-chart__label",
        Bar = "e-chart__bar",
        Line = "e-chart__line",
        Area = "e-chart__area",
        Point = "e-chart__point",
        Slice = "e-chart__slice",
        Crosshair = "e-chart__crosshair",
        CenterLabel = "e-chart__center",
        Empty = "e-chart__empty",
        Legend = "e-chart__legend",
        LegendItem = "e-chart__legend-item",
        Swatch = "e-chart__swatch",
        Tooltip = "e-chart__tooltip",
        TooltipLabel = "e-chart__tooltip-label",
        TooltipRow = "e-chart__tooltip-row",
        TooltipKey = "e-chart__tooltip-key",
        TooltipValue = "e-chart__tooltip-value",
        TooltipSeries = "e-chart__tooltip-series",
    };

    internal static readonly ChartClasses Bootstrap = new()
    {
        Root = "e-bs-chart",
        Canvas = "",
        Svg = "",
        GridLine = "e-bs-chart__grid",
        AxisLine = "e-bs-chart__axis",
        AxisLabel = "e-bs-chart__label",
        Bar = "e-bs-chart__mark",
        Line = "",
        Area = "",
        Point = "e-bs-chart__point e-bs-chart__mark",
        Slice = "e-bs-chart__slice e-bs-chart__mark",
        Crosshair = "e-bs-chart__grid",
        CenterLabel = "e-bs-chart__center fw-semibold",
        Empty = "text-body-secondary text-center py-5 mb-0",
        Legend = "list-unstyled d-flex flex-wrap gap-3 small mb-0 mt-2",
        LegendItem = "e-bs-chart__legend-item d-inline-flex align-items-center gap-2 rounded",
        Swatch = "e-bs-chart__swatch rounded-1",
        Tooltip = "bg-body text-body border rounded shadow-sm small px-2 py-1",
        TooltipLabel = "fw-semibold d-block mb-1",
        TooltipRow = "d-flex align-items-center gap-2",
        TooltipKey = "e-bs-chart__key",
        TooltipValue = "fw-semibold",
        TooltipSeries = "text-body-secondary",
    };

    internal static readonly ChartClasses Tailwind = new()
    {
        Root = "grid gap-3 [--e-chart-1:var(--color-blue-500)] [--e-chart-2:var(--color-orange-500)] [--e-chart-3:var(--color-teal-500)] [--e-chart-4:var(--color-amber-500)] [--e-chart-5:var(--color-pink-400)] [--e-chart-6:var(--color-green-700)] dark:[--e-chart-2:var(--color-orange-600)] dark:[--e-chart-3:var(--color-teal-600)] dark:[--e-chart-4:var(--color-amber-600)] dark:[--e-chart-5:var(--color-pink-500)] dark:[--e-chart-6:var(--color-green-600)]",
        Canvas = "",
        Svg = "",
        GridLine = "text-zinc-200 dark:text-zinc-800",
        AxisLine = "text-zinc-300 dark:text-zinc-700",
        AxisLabel = "text-xs text-zinc-500 dark:text-zinc-400",
        Bar = "focus-visible:outline-hidden data-[active]:opacity-80 focus-visible:stroke-zinc-900 focus-visible:stroke-2 dark:focus-visible:stroke-white",
        Line = "",
        Area = "",
        Point = "stroke-white stroke-2 focus-visible:outline-hidden focus-visible:stroke-zinc-900 dark:stroke-zinc-950 dark:focus-visible:stroke-white",
        Slice = "stroke-white stroke-2 focus-visible:outline-hidden data-[active]:opacity-80 focus-visible:stroke-zinc-900 dark:stroke-zinc-950 dark:focus-visible:stroke-white",
        Crosshair = "text-zinc-300 dark:text-zinc-700",
        CenterLabel = "text-2xl font-semibold text-zinc-900 dark:text-zinc-100",
        Empty = "py-12 text-center text-sm text-zinc-500 dark:text-zinc-400",
        Legend = "flex flex-wrap gap-x-4 gap-y-1 text-sm",
        LegendItem = "inline-flex items-center gap-2 rounded text-zinc-700 aria-[pressed]:cursor-pointer aria-[pressed=false]:opacity-50 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-blue-600 dark:text-zinc-300",
        Swatch = "size-3 shrink-0 rounded-sm bg-current data-[shape=line]:h-0.5 data-[shape=line]:w-4",
        Tooltip = "z-10 min-w-32 rounded-md border border-zinc-200 bg-white px-2.5 py-1.5 text-xs shadow-lg dark:border-zinc-800 dark:bg-zinc-900",
        TooltipLabel = "mb-1 block font-medium text-zinc-900 dark:text-zinc-100",
        TooltipRow = "flex items-center gap-2",
        TooltipKey = "h-0.5 w-3 shrink-0 rounded-full bg-current",
        TooltipValue = "font-semibold tabular-nums text-zinc-900 dark:text-zinc-100",
        TooltipSeries = "text-zinc-500 dark:text-zinc-400",
    };

    internal static readonly ChartClasses Shadcn = new()
    {
        Root = "grid gap-3 [--e-chart-1:var(--chart-1)] [--e-chart-2:var(--chart-2)] [--e-chart-3:var(--chart-3)] [--e-chart-4:var(--chart-4)] [--e-chart-5:var(--chart-5)] [--e-chart-6:var(--primary)]",
        Canvas = "",
        Svg = "",
        GridLine = "text-border",
        AxisLine = "text-border",
        AxisLabel = "text-xs text-muted-foreground",
        Bar = "focus-visible:outline-hidden data-[active]:opacity-80 focus-visible:stroke-ring focus-visible:stroke-2",
        Line = "",
        Area = "",
        Point = "stroke-background stroke-2 focus-visible:outline-hidden focus-visible:stroke-ring",
        Slice = "stroke-background stroke-2 focus-visible:outline-hidden data-[active]:opacity-80 focus-visible:stroke-ring",
        Crosshair = "text-border",
        CenterLabel = "text-2xl font-bold text-foreground",
        Empty = "py-12 text-center text-sm text-muted-foreground",
        Legend = "flex flex-wrap items-center justify-center gap-4 text-sm",
        LegendItem = "inline-flex items-center gap-1.5 rounded-sm focus-visible:outline-hidden aria-[pressed]:cursor-pointer aria-[pressed=false]:opacity-50 focus-visible:ring-[3px] focus-visible:ring-ring/50",
        Swatch = "size-2.5 shrink-0 rounded-[2px] bg-current data-[shape=line]:h-0.5 data-[shape=line]:w-3",
        Tooltip = "z-10 grid min-w-32 gap-1.5 rounded-lg border border-border/50 bg-background px-2.5 py-1.5 text-xs shadow-xl",
        TooltipLabel = "font-medium",
        TooltipRow = "flex items-center gap-2",
        TooltipKey = "h-0.5 w-3 shrink-0 rounded-[2px] bg-current",
        TooltipValue = "font-mono font-medium tabular-nums text-foreground",
        TooltipSeries = "text-muted-foreground",
    };
}

public partial record EmblazorTheme
{
    public ChartClasses Chart { get; init; } = new();
}
