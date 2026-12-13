using System.Numerics;

namespace KindlingUI;

/// <summary>One series of the enclosing <see cref="KChart{TItem}"/>: a value per item. Pie and donut charts use the first series.</summary>
public sealed class KChartSeries<TItem, TValue> : ComponentBase, IChartSeries<TItem>, IDisposable
    where TValue : INumberBase<TValue>
{
    [CascadingParameter] private KChart<TItem>? Chart { get; set; }

    /// <summary>Names the series in the legend, tooltips and data table.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>The value plotted for an item, e.g. <c>d => d.Headcount</c>.</summary>
    [Parameter, EditorRequired] public Func<TItem, TValue> Value { get; set; } = default!;

    /// <summary>
    /// Any CSS color, e.g. <c>#0f766e</c> or <c>var(--brand)</c>. Defaults to the theme's next chart color
    /// (<c>--k-chart-1</c> to <c>--k-chart-6</c>).
    /// </summary>
    [Parameter] public string? Color { get; set; }

    string IChartSeries<TItem>.Title => Title;

    string? IChartSeries<TItem>.Color => Color;

    double IChartSeries<TItem>.ValueOf(TItem item) => double.CreateSaturating(Value(item));

    protected override void OnInitialized()
    {
        if (Chart is null)
        {
            throw new InvalidOperationException("KChartSeries must be placed inside a KChart.");
        }

        Chart.AddSeries(this);
    }

    protected override void OnParametersSet()
    {
        if (Color is not null && !ChartColor.IsSafe(Color))
        {
            throw new ArgumentException($"'{Color}' isn't a CSS color KChartSeries accepts. Use a hex, rgb(), hsl(), oklch(), named color or var(--name).", nameof(Color));
        }
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
    }

    public void Dispose() => Chart?.RemoveSeries(this);
}

/// <summary>What a chart needs from a series, whatever its value type.</summary>
internal interface IChartSeries<TItem>
{
    string Title { get; }

    string? Color { get; }

    double ValueOf(TItem item);
}

internal static class ChartColor
{
    /// <summary>A color ends up inside a style attribute, so only characters a color value needs are allowed.</summary>
    public static bool IsSafe(string color) =>
        color.Length is > 0 and <= 64 && color.All(c => char.IsAsciiLetterOrDigit(c) || c is '#' or '(' or ')' or ',' or '.' or '%' or ' ' or '-' or '/');
}
