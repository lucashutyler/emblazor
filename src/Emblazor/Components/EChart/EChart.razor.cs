using System.Globalization;

namespace Emblazor;

/// <summary>
/// A bar, line, area, pie or donut chart, rendered on the server as SVG with no client dependencies. Screen
/// readers get the chart's title and a data table with the same numbers; with JavaScript, bars, points and
/// slices show tooltips on hover and focus, and legend entries toggle their series.
/// </summary>
public partial class EChart<TItem> : EmblazorComponentBase
{
    private const int PaletteSize = 6;

    private readonly List<IChartSeries<TItem>> _series = [];
    private IReadOnlyList<TItem> _rows = [];
    private IReadOnlyList<string> _labels = [];
    private double[][] _values = [];

    /// <summary>One item per category (or slice). Never enumerated while the page answers a server action.</summary>
    [Parameter] public IEnumerable<TItem>? Items { get; set; }

    /// <summary>Bar (grouped when there are several series), line, area, pie or donut.</summary>
    [Parameter] public EChartType Type { get; set; }

    /// <summary>The category of an item: the x-axis label, or the slice name of a pie.</summary>
    [Parameter, EditorRequired] public Func<TItem, string> Label { get; set; } = default!;

    /// <summary>The chart's <see cref="EChartSeries{TItem, TValue}"/> children.</summary>
    [Parameter] public RenderFragment? ChildContent { get; set; }

    /// <summary>Names the chart for assistive technology and captions its data table.</summary>
    [Parameter, EditorRequired] public string Title { get; set; } = "";

    /// <summary>A longer description read after the title, e.g. the takeaway.</summary>
    [Parameter] public string? Description { get; set; }

    /// <summary>A .NET format string for values in tooltips and the data table, e.g. <c>N0</c> or <c>C0</c>.</summary>
    [Parameter] public string? ValueFormat { get; set; }

    /// <summary>A format string for axis ticks, e.g. <c>$#,##0,K</c>. Defaults to <see cref="ValueFormat"/>, or compact numbers (10K) on axes past 10,000.</summary>
    [Parameter] public string? AxisFormat { get; set; }

    /// <summary>
    /// The height in pixels when the chart is 640 pixels wide. The chart scales with its container, and in one narrower
    /// than 520 pixels it switches to a taller layout with the same text size.
    /// </summary>
    [Parameter] public int Height { get; set; } = 300;

    /// <summary>Shows a legend for charts with several series, and for pie and donut charts.</summary>
    [Parameter] public bool ShowLegend { get; set; } = true;

    /// <summary>The heading of the category column in the data table, e.g. <c>Department</c>.</summary>
    [Parameter] public string? LabelTitle { get; set; }

    /// <summary>Classes added to the theme's, per slot.</summary>
    [Parameter] public ChartClasses? Classes { get; set; }

    internal void AddSeries(IChartSeries<TItem> series) => _series.Add(series);

    internal void RemoveSeries(IChartSeries<TItem> series) => _series.Remove(series);

    protected override void OnParametersSet()
    {
        if (Height is < 120 or > 2000)
        {
            throw new ArgumentOutOfRangeException(nameof(Height), Height, "EChart Height must be between 120 and 2000.");
        }
    }

    private Task LoadAsync()
    {
        if (!IsActionRequest)
        {
            _rows = Items?.ToList() ?? [];
        }

        return Task.CompletedTask;
    }

    /// <summary>The layout for a chart of the given size, or null when there's nothing to plot.</summary>
    private ChartPlot? BuildPlot(double width, double height)
    {
        if (_rows.Count == 0 || _series.Count == 0)
        {
            return null;
        }

        if (Type is EChartType.Pie or EChartType.Donut)
        {
            return _values[0].Any(v => v > 0) ? new ChartPlot(Type, width, height, _labels, [_values[0]], AxisFormat, Strings) : null;
        }

        return new ChartPlot(Type, width, height, _labels, _values, AxisFormat, Strings);
    }

    private void ReadValues()
    {
        _labels = _rows.Select(row => Label(row) ?? "").ToList();
        _values = _series.Select(series => _rows.Select(row => Finite(series.ValueOf(row))).ToArray()).ToArray();
    }

    private static double Finite(double value) => double.IsFinite(value) ? value : 0;

    private string FormatValue(double value) => value.ToString(ValueFormat ?? "#,##0.##", CultureInfo.CurrentCulture);

    // Palette colors come from the stylesheet by number, so a strict Content-Security-Policy needs no exception for them.
    private static int Palette(int index) => index % PaletteSize + 1;

    private int? PaletteSlot(int series) => _series[series].Color is null ? Palette(series) : null;

    private string? SwatchStyle(int series) => _series[series].Color is { } color ? $"color: {color}" : null;

    private Dictionary<string, object> MarkAttributes(int category, int series, double? share = null)
    {
        var value = FormatValue(_values[series][category]);
        if (share is { } fraction)
        {
            value = $"{value} ({fraction.ToString("P0", CultureInfo.CurrentCulture)})";
        }

        return new()
        {
            ["data-e-mark"] = "",
            ["role"] = "img",
            ["data-e-i"] = category,
            ["data-e-s"] = series,
            ["data-e-category"] = _labels[category],
            ["data-e-value"] = value,
            ["aria-label"] = share is null ? $"{_labels[category]}, {_series[series].Title}: {value}" : $"{_labels[category]}: {value}",
        };
    }
}
