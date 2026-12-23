using System.Globalization;

namespace Emblazor;

/// <summary>
/// Where everything goes in a chart's <c>viewBox</c>: the value axis with 1-2-5 ticks, category bands, bars,
/// line and area paths and pie slices. The SVG scales with its container, so a layout is computed in viewBox units,
/// once for wide containers and once for narrow ones, and labels are rotated or thinned here so they never overlap.
/// </summary>
internal sealed class ChartPlot
{
    public const double WideWidth = 640;
    public const double CompactWidth = 360;
    public const double FontSize = 12;

    private const double CharWidth = FontSize * 0.6;
    private const double BarGap = 2;
    private const double MaxBarWidth = 24;
    private const int MaxRotatedChars = 16;

    private readonly double _min;
    private readonly double _max;

    public ChartPlot(EChartType type, double width, double height, IReadOnlyList<string> labels, IReadOnlyList<double[]> series, string? axisFormat, EmblazorStrings strings)
    {
        Width = width;
        Height = height;
        Labels = labels;
        Series = series;
        IsRound = type is EChartType.Pie or EChartType.Donut;
        if (IsRound)
        {
            return;
        }

        var values = series.SelectMany(s => s).ToList();
        var includeZero = type is EChartType.Bar or EChartType.Area;
        (_min, _max, Step) = Domain(values.Min(), values.Max(), includeZero, Math.Clamp((int)Math.Round((height - 40) / 50), 2, 8));

        var ticks = new List<double>();
        for (var tick = _min; tick <= _max + Step / 2; tick += Step)
        {
            ticks.Add(Math.Round(tick / Step) * Step);
        }

        var tickText = ticks.Select(t => FormatTick(t, axisFormat, strings)).ToList();
        Left = Math.Max(24, tickText.Max(t => t.Length) * CharWidth + 10);
        Right = Width - 12;
        Top = 10;
        Band = (Right - Left) / labels.Count;

        var widest = labels.Max(l => l.Length) * CharWidth;
        RotateLabels = widest > Band - 4;
        if (RotateLabels)
        {
            var overhang = Math.Min(labels[0].Length, MaxRotatedChars) * CharWidth * Math.Sqrt(0.5) - (Left + Band / 2) + 4;
            if (overhang > 0)
            {
                Left += overhang;
                Band = (Right - Left) / labels.Count;
            }
        }

        LabelStep = RotateLabels ? Math.Max(1, (int)Math.Ceiling(FontSize * 1.5 / Band)) : 1;
        var labelDepth = RotateLabels ? Math.Min(widest, MaxRotatedChars * CharWidth) * Math.Sqrt(0.5) + FontSize : FontSize;
        Bottom = height - 10 - labelDepth;

        Ticks = ticks.Select((t, i) => new ChartTick(t, Y(t), tickText[i])).ToList();
        BaselineY = Y(Math.Clamp(0, _min, _max));
    }

    public double Width { get; }

    public double Height { get; }

    public IReadOnlyList<string> Labels { get; }

    public IReadOnlyList<double[]> Series { get; }

    public bool IsRound { get; }

    public double Step { get; }

    public double Left { get; }

    public double Right { get; }

    public double Top { get; }

    public double Bottom { get; }

    public double Band { get; }

    public double BaselineY { get; }

    public bool RotateLabels { get; }

    /// <summary>Every how many categories a label is shown, so rotated labels stay apart.</summary>
    public int LabelStep { get; }

    public IReadOnlyList<ChartTick> Ticks { get; } = [];

    public double X(int category) => Left + Band * (category + 0.5);

    public double Y(double value) => Bottom - (value - _min) / (_max - _min) * (Bottom - Top);

    public string CategoryLabel(int category)
    {
        var label = Labels[category];
        return RotateLabels && label.Length > MaxRotatedChars ? label[..(MaxRotatedChars - 1)] + "…" : label;
    }

    /// <summary>A column with a rounded data end and a square end on the baseline.</summary>
    public string BarPath(int category, int series)
    {
        var count = Series.Count;
        var width = Math.Max(1, Math.Min(MaxBarWidth, (Band * 0.7 - (count - 1) * BarGap) / count));
        var group = count * width + (count - 1) * BarGap;
        var x = Left + Band * category + (Band - group) / 2 + series * (width + BarGap);
        var top = Y(Series[series][category]);
        var height = Math.Abs(top - BaselineY);
        var radius = Math.Min(Math.Min(4, width / 2), height);
        var toward = top < BaselineY ? 1 : -1;
        var shoulder = top + toward * radius;
        return $"M{F(x)} {F(BaselineY)} L{F(x)} {F(shoulder)} Q{F(x)} {F(top)} {F(x + radius)} {F(top)} " +
               $"L{F(x + width - radius)} {F(top)} Q{F(x + width)} {F(top)} {F(x + width)} {F(shoulder)} L{F(x + width)} {F(BaselineY)} Z";
    }

    public string LinePath(int series) =>
        string.Join(' ', Series[series].Select((value, i) => $"{(i == 0 ? 'M' : 'L')}{F(X(i))} {F(Y(value))}"));

    public string AreaPath(int series)
    {
        var values = Series[series];
        return $"M{F(X(0))} {F(BaselineY)} L{LinePath(series)[1..]} L{F(X(values.Length - 1))} {F(BaselineY)} Z";
    }

    public double CenterX => Width / 2;

    public double CenterY => Height / 2;

    public double Radius => Height / 2 - 8;

    /// <summary>Pie or donut slices for the first series, clockwise from twelve o'clock. Negative values count as zero.</summary>
    public IReadOnlyList<ChartSlice> Slices(bool donut)
    {
        var values = Series[0].Select(v => Math.Max(0, v)).ToArray();
        var total = values.Sum();
        var inner = donut ? Radius * 0.6 : 0;
        var slices = new List<ChartSlice>(values.Length);
        var start = 0d;
        for (var i = 0; i < values.Length; i++)
        {
            var sweep = total == 0 ? 0 : values[i] / total * Math.Tau;
            slices.Add(new ChartSlice(i, values[i], total == 0 ? 0 : values[i] / total, SlicePath(start, sweep, inner)));
            start += sweep;
        }

        return slices;
    }

    private string SlicePath(double start, double sweep, double inner)
    {
        if (sweep <= 0)
        {
            return "";
        }

        if (sweep >= Math.Tau - 1e-9)
        {
            var ring = Circle(Radius);
            return inner > 0 ? ring + " " + Circle(inner) : ring;
        }

        var end = start + sweep;
        var large = sweep > Math.PI ? 1 : 0;
        var (ox1, oy1) = Point(start, Radius);
        var (ox2, oy2) = Point(end, Radius);
        if (inner <= 0)
        {
            return $"M{F(CenterX)} {F(CenterY)} L{F(ox1)} {F(oy1)} A{F(Radius)} {F(Radius)} 0 {large} 1 {F(ox2)} {F(oy2)} Z";
        }

        var (ix2, iy2) = Point(end, inner);
        var (ix1, iy1) = Point(start, inner);
        return $"M{F(ox1)} {F(oy1)} A{F(Radius)} {F(Radius)} 0 {large} 1 {F(ox2)} {F(oy2)} " +
               $"L{F(ix2)} {F(iy2)} A{F(inner)} {F(inner)} 0 {large} 0 {F(ix1)} {F(iy1)} Z";
    }

    private string Circle(double radius) =>
        $"M{F(CenterX)} {F(CenterY - radius)} A{F(radius)} {F(radius)} 0 1 1 {F(CenterX)} {F(CenterY + radius)} " +
        $"A{F(radius)} {F(radius)} 0 1 1 {F(CenterX)} {F(CenterY - radius)} Z";

    private (double X, double Y) Point(double angle, double radius) =>
        (CenterX + radius * Math.Sin(angle), CenterY - radius * Math.Cos(angle));

    /// <summary>Rounds the domain out to whole 1-2-5 steps, so every tick is a clean number.</summary>
    internal static (double Min, double Max, double Step) Domain(double min, double max, bool includeZero, int tickCount)
    {
        if (includeZero)
        {
            min = Math.Min(0, min);
            max = Math.Max(0, max);
        }

        if (min == max)
        {
            var pad = min == 0 ? 1 : Math.Abs(min) * 0.1;
            (min, max) = includeZero && min >= 0 ? (min, max + pad) : (min - pad, max + pad);
        }

        var step = NiceStep((max - min) / tickCount);
        return (Math.Floor(min / step + 1e-9) * step, Math.Ceiling(max / step - 1e-9) * step, step);
    }

    internal static double NiceStep(double raw)
    {
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var residual = raw / magnitude;
        var nice = residual <= 1 + 1e-9 ? 1 : residual <= 2 + 1e-9 ? 2 : residual <= 5 + 1e-9 ? 5 : 10;
        return nice * magnitude;
    }

    private string FormatTick(double value, string? format, EmblazorStrings strings)
    {
        if (format is not null)
        {
            return value.ToString(format, CultureInfo.CurrentCulture);
        }

        var largest = Math.Max(Math.Abs(_min), Math.Abs(_max));
        if (largest < 10_000)
        {
            return value.ToString("N" + Decimals(Step), CultureInfo.CurrentCulture);
        }

        var (divisor, template) = largest >= 1e9 ? (1e9, strings.Billions) : largest >= 1e6 ? (1e6, strings.Millions) : (1e3, strings.Thousands);
        var scaled = (value / divisor).ToString("N" + Decimals(Step / divisor), CultureInfo.CurrentCulture);
        return string.Format(CultureInfo.CurrentCulture, template, scaled);
    }

    private static int Decimals(double step) => Math.Clamp((int)Math.Ceiling(-Math.Log10(step) - 1e-9), 0, 4);

    internal static string F(double value) => Math.Round(value, 2).ToString(CultureInfo.InvariantCulture);
}

internal sealed record ChartTick(double Value, double Y, string Text);

internal sealed record ChartSlice(int Index, double Value, double Share, string Path);
