namespace KindlingUI;

/// <summary>
/// Slots of <see cref="KChart{TItem}"/>. Marks paint with <c>currentColor</c>, and each series sets its color to
/// <c>var(--k-chart-N)</c>, so a theme recolors charts by defining <c>--k-chart-1</c> to <c>--k-chart-6</c>
/// (for example on <see cref="Root"/>) and colors axes, labels and grid lines through their text color.
/// </summary>
public sealed record ChartClasses
{
    /// <summary>The chart. A good place to map <c>--k-chart-1</c> to <c>--k-chart-6</c> onto the theme's palette.</summary>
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
        Root = "k-chart",
        Canvas = "k-chart__canvas",
        Svg = "k-chart__svg",
        GridLine = "k-chart__grid",
        AxisLine = "k-chart__axis",
        AxisLabel = "k-chart__label",
        Bar = "k-chart__bar",
        Line = "k-chart__line",
        Area = "k-chart__area",
        Point = "k-chart__point",
        Slice = "k-chart__slice",
        Crosshair = "k-chart__crosshair",
        CenterLabel = "k-chart__center",
        Empty = "k-chart__empty",
        Legend = "k-chart__legend",
        LegendItem = "k-chart__legend-item",
        Swatch = "k-chart__swatch",
        Tooltip = "k-chart__tooltip",
        TooltipLabel = "k-chart__tooltip-label",
        TooltipRow = "k-chart__tooltip-row",
        TooltipKey = "k-chart__tooltip-key",
        TooltipValue = "k-chart__tooltip-value",
        TooltipSeries = "k-chart__tooltip-series",
    };

    internal static readonly ChartClasses Bootstrap = new()
    {
        Root = "k-bs-chart",
        Canvas = "",
        Svg = "",
        GridLine = "k-bs-chart__grid",
        AxisLine = "k-bs-chart__axis",
        AxisLabel = "k-bs-chart__label",
        Bar = "k-bs-chart__mark",
        Line = "",
        Area = "",
        Point = "k-bs-chart__point k-bs-chart__mark",
        Slice = "k-bs-chart__slice k-bs-chart__mark",
        Crosshair = "k-bs-chart__grid",
        CenterLabel = "k-bs-chart__center fw-semibold",
        Empty = "text-body-secondary text-center py-5 mb-0",
        Legend = "list-unstyled d-flex flex-wrap gap-3 small mb-0 mt-2",
        LegendItem = "k-bs-chart__legend-item d-inline-flex align-items-center gap-2 rounded",
        Swatch = "k-bs-chart__swatch rounded-1",
        Tooltip = "bg-body text-body border rounded shadow-sm small px-2 py-1",
        TooltipLabel = "fw-semibold d-block mb-1",
        TooltipRow = "d-flex align-items-center gap-2",
        TooltipKey = "k-bs-chart__key",
        TooltipValue = "fw-semibold",
        TooltipSeries = "text-body-secondary",
    };

    internal static readonly ChartClasses Tailwind = new()
    {
        Root = "grid gap-3 [--k-chart-1:var(--color-blue-500)] [--k-chart-2:var(--color-orange-500)] [--k-chart-3:var(--color-teal-500)] [--k-chart-4:var(--color-amber-500)] [--k-chart-5:var(--color-pink-400)] [--k-chart-6:var(--color-green-700)] dark:[--k-chart-2:var(--color-orange-600)] dark:[--k-chart-3:var(--color-teal-600)] dark:[--k-chart-4:var(--color-amber-600)] dark:[--k-chart-5:var(--color-pink-500)] dark:[--k-chart-6:var(--color-green-600)]",
        Canvas = "",
        Svg = "",
        GridLine = "text-zinc-200 dark:text-zinc-800",
        AxisLine = "text-zinc-300 dark:text-zinc-700",
        AxisLabel = "text-xs text-zinc-500 dark:text-zinc-400",
        Bar = "outline-none data-[active]:opacity-80 focus-visible:stroke-zinc-900 focus-visible:stroke-2 dark:focus-visible:stroke-white",
        Line = "",
        Area = "",
        Point = "stroke-white stroke-2 outline-none focus-visible:stroke-zinc-900 dark:stroke-zinc-950 dark:focus-visible:stroke-white",
        Slice = "stroke-white stroke-2 outline-none data-[active]:opacity-80 focus-visible:stroke-zinc-900 dark:stroke-zinc-950 dark:focus-visible:stroke-white",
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
        Root = "grid gap-3 [--k-chart-1:var(--chart-1)] [--k-chart-2:var(--chart-2)] [--k-chart-3:var(--chart-3)] [--k-chart-4:var(--chart-4)] [--k-chart-5:var(--chart-5)] [--k-chart-6:var(--primary)]",
        Canvas = "",
        Svg = "",
        GridLine = "text-border",
        AxisLine = "text-border",
        AxisLabel = "text-xs text-muted-foreground",
        Bar = "outline-none data-[active]:opacity-80 focus-visible:stroke-ring focus-visible:stroke-2",
        Line = "",
        Area = "",
        Point = "stroke-background stroke-2 outline-none focus-visible:stroke-ring",
        Slice = "stroke-background stroke-2 outline-none data-[active]:opacity-80 focus-visible:stroke-ring",
        Crosshair = "text-border",
        CenterLabel = "text-2xl font-bold text-foreground",
        Empty = "py-12 text-center text-sm text-muted-foreground",
        Legend = "flex flex-wrap items-center justify-center gap-4 text-sm",
        LegendItem = "inline-flex items-center gap-1.5 rounded-sm outline-none aria-[pressed]:cursor-pointer aria-[pressed=false]:opacity-50 focus-visible:ring-[3px] focus-visible:ring-ring/50",
        Swatch = "size-2.5 shrink-0 rounded-[2px] bg-current data-[shape=line]:h-0.5 data-[shape=line]:w-3",
        Tooltip = "z-10 grid min-w-32 gap-1.5 rounded-lg border border-border/50 bg-background px-2.5 py-1.5 text-xs shadow-xl",
        TooltipLabel = "font-medium",
        TooltipRow = "flex items-center gap-2",
        TooltipKey = "h-0.5 w-3 shrink-0 rounded-[2px] bg-current",
        TooltipValue = "font-mono font-medium tabular-nums text-foreground",
        TooltipSeries = "text-muted-foreground",
    };
}

public partial record KindlingTheme
{
    public ChartClasses Chart { get; init; } = new();
}
