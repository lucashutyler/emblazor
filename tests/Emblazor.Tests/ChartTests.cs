using System.Globalization;
using System.Text.RegularExpressions;

namespace Emblazor.Tests;

public sealed partial class ChartTests : EmblazorTestContext
{
    private sealed record Sales(string Region, int Units, int Returns);

    private static readonly Sales[] Data = [new("North", 10, 1), new("South", 20, 2), new("West", 40, 4)];

    private IRenderedComponent<EChart<Sales>> RenderChart(EChartType type, bool twoSeries = false, IEnumerable<Sales>? items = null, string? color = null) =>
        Render<EChart<Sales>>(p =>
        {
            p.Add(c => c.Items, items ?? Data)
                .Add(c => c.Type, type)
                .Add(c => c.Label, s => s.Region)
                .Add(c => c.Title, "Units by region")
                .Add(c => c.LabelTitle, "Region")
                .AddChildContent<EChartSeries<Sales, int>>(s => s.Add(x => x.Title, "Units").Add(x => x.Value, x => x.Units).Add(x => x.Color, color));
            if (twoSeries)
            {
                p.AddChildContent<EChartSeries<Sales, int>>(s => s.Add(x => x.Title, "Returns").Add(x => x.Value, x => x.Returns));
            }
        });

    private static double[] Numbers(string path) =>
        NumberPattern().Matches(path).Select(m => double.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();

    [Fact]
    public void Value_ticks_are_round_steps_from_zero_past_the_largest_value()
    {
        var chart = RenderChart(EChartType.Bar);

        Assert.Equal(["0", "10", "20", "30", "40"], chart.FindAll("[data-e-plot=wide] text[data-e-tick]").Select(t => t.TextContent));
    }

    [Fact]
    public void Nice_steps_follow_1_2_5()
    {
        Assert.Equal(0.5, ChartPlot.NiceStep(0.37), 9);
        Assert.Equal(20, ChartPlot.NiceStep(13), 9);
        Assert.Equal(50, ChartPlot.NiceStep(42), 9);
        Assert.Equal(100, ChartPlot.NiceStep(51), 9);
        Assert.Equal((-20d, 60d, 20d), ChartPlot.Domain(-12, 47, includeZero: true, tickCount: 4));
    }

    [Fact]
    public void Bar_heights_are_proportional_to_their_values()
    {
        var chart = RenderChart(EChartType.Bar);

        var heights = chart.FindAll("[data-e-plot=wide] path[data-e-mark]").Select(bar =>
        {
            var ys = Numbers(bar.GetAttribute("d")!).Where((_, i) => i % 2 == 1).ToArray();
            return ys.Max() - ys.Min();
        }).ToArray();

        Assert.Equal(3, heights.Length);
        Assert.Equal(2, heights[1] / heights[0], 1);
        Assert.Equal(4, heights[2] / heights[0], 1);
    }

    [Fact]
    public void Bars_of_several_series_are_grouped_side_by_side_with_a_legend()
    {
        var chart = RenderChart(EChartType.Bar, twoSeries: true);

        var north = chart.FindAll("[data-e-plot=wide] path[data-e-mark][data-e-i='0']").Select(bar => Numbers(bar.GetAttribute("d")!)[0]).ToArray();
        Assert.Equal(2, north.Length);
        Assert.True(north[1] > north[0]);
        Assert.Equal(["Units", "Returns"], chart.FindAll("[data-e-legend-item]").Select(li => li.TextContent.Trim()));
        Assert.Equal("2", chart.Find("[data-e-plot=wide] g[data-e-series='2']").GetAttribute("data-e-color"));
    }

    [Fact]
    public void Marks_and_toggling_legend_items_are_elements_that_may_carry_their_aria()
    {
        var chart = RenderChart(EChartType.Bar, twoSeries: true);

        Assert.All(chart.FindAll("[data-e-plot=wide] path[data-e-mark]"), mark => Assert.Equal("img", mark.GetAttribute("role")));
        Assert.All(chart.FindAll("[data-e-legend-item]"), item => Assert.Equal("SPAN", item.TagName));
    }

    [Fact]
    public void A_single_series_has_no_legend()
    {
        Assert.Empty(RenderChart(EChartType.Line).FindAll("[data-e-legend]"));
    }

    [Fact]
    public void Pie_slices_sweep_one_full_circle_in_proportion()
    {
        var chart = RenderChart(EChartType.Pie);
        var svg = chart.Find("svg[data-e-plot=wide]");
        var (cx, cy) = (320d, 150d);
        double Angle(double x, double y) => (Math.Atan2(x - cx, cy - y) + Math.Tau) % Math.Tau;

        var sweeps = chart.FindAll("[data-e-plot=wide] path[data-e-mark]").Select(slice =>
        {
            var n = Numbers(slice.GetAttribute("d")!);
            Assert.Equal((cx, cy), (n[0], n[1]));
            var start = Angle(n[2], n[3]);
            var end = Angle(n[9], n[10]);
            var sweep = (end - start + Math.Tau) % Math.Tau;
            Assert.Equal(sweep > Math.PI ? 1 : 0, n[7]);
            return sweep;
        }).ToArray();

        Assert.Equal(Math.Tau, sweeps.Sum(), 2);
        Assert.Equal(Math.Tau * 4 / 7, sweeps[2], 2);
        Assert.Equal("0 0 640 300", svg.GetAttribute("viewBox"));
        Assert.Equal("40 (57%)", chart.Find("[data-e-plot=wide] path[data-e-i='2']").GetAttribute("data-e-value"));
    }

    [Fact]
    public void A_donut_shows_the_total_in_the_middle()
    {
        var chart = RenderChart(EChartType.Donut);

        Assert.Equal("70", chart.Find("[data-e-plot=wide] text[data-e-total]").TextContent);
        Assert.Equal(["North", "South", "West"], chart.FindAll("[data-e-legend] li").Select(li => li.TextContent.Trim()));
    }

    [Fact]
    public void Line_charts_draw_a_path_and_a_focusable_point_per_value()
    {
        var chart = RenderChart(EChartType.Area, twoSeries: true);

        Assert.Equal(6, chart.FindAll("[data-e-plot=wide] circle[data-e-mark]").Count);
        Assert.Equal("North, Units: 10", chart.Find("[data-e-plot=wide] circle[data-e-i='0'][data-e-s='0']").GetAttribute("aria-label"));
        Assert.NotNull(chart.Find("[data-e-plot=wide] [data-e-crosshair]"));
        Assert.Equal(2, chart.FindAll("[data-e-plot=wide] path[fill-opacity]").Count);
    }

    [Fact]
    public void Screen_readers_get_a_titled_image_and_a_data_table()
    {
        var chart = RenderChart(EChartType.Bar, twoSeries: true);

        var svg = chart.Find("svg[data-e-plot=wide]");
        Assert.Equal("group", svg.GetAttribute("role"));
        Assert.Equal("Units by region", chart.Find($"title#{svg.GetAttribute("aria-labelledby")}").TextContent);
        var table = chart.Find("table[data-e-chart-table]");
        Assert.True(table.HasAttribute("data-e-sr-only"));
        Assert.Equal("Units by region", table.QuerySelector("caption")!.TextContent);
        Assert.Equal(["Region", "Units", "Returns"], table.QuerySelectorAll("thead th").Select(th => th.TextContent));
        Assert.Equal(["West", "40", "4"], table.QuerySelectorAll("tbody tr:last-child > *").Select(cell => cell.TextContent));
    }

    [Fact]
    public void Crowded_category_labels_rotate_and_thin_out()
    {
        var items = Enumerable.Range(1, 60).Select(i => new Sales($"Territory number {i}", i, 0)).ToList();

        var chart = RenderChart(EChartType.Bar, items: items);

        var labels = chart.FindAll("[data-e-plot=wide] text[data-e-category-label]");
        Assert.InRange(labels.Count, 2, 59);
        Assert.All(labels, label => Assert.StartsWith("rotate(-45", label.GetAttribute("transform")));
        Assert.EndsWith("…", labels[0].TextContent);
    }

    [Fact]
    public void Without_items_the_chart_says_there_is_nothing_to_show()
    {
        var chart = RenderChart(EChartType.Bar, items: []);

        Assert.Empty(chart.FindAll("svg"));
        Assert.Equal("No items to display.", chart.Find("[role=note]").TextContent);
    }

    [Fact]
    public void Series_colors_that_could_escape_the_style_attribute_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => RenderChart(EChartType.Bar, color: "red; background: url(x)"));
    }

    [Fact]
    public void A_series_color_overrides_the_palette()
    {
        var chart = RenderChart(EChartType.Bar, color: "#0f766e");

        Assert.Equal("#0f766e", chart.Find("[data-e-plot=wide] g[data-e-series='1']").GetAttribute("color"));
        Assert.Null(chart.Find("[data-e-plot=wide] g[data-e-series='1']").GetAttribute("data-e-color"));
    }

    [Theory]
    [InlineData(EChartType.Bar)]
    [InlineData(EChartType.Pie)]
    public void A_chart_comes_with_a_layout_for_wide_and_for_narrow_containers(EChartType type)
    {
        var chart = RenderChart(type);

        Assert.Equal(["0 0 640 300", "0 0 360 240"], chart.FindAll("svg[data-e-plot]").Select(svg => svg.GetAttribute("viewBox")));
        Assert.Single(chart.FindAll("table[data-e-chart-table]"));
        var ids = chart.FindAll("[id]").Select(element => element.Id).ToArray();
        Assert.Equal(ids.Distinct(), ids);
    }

    [GeneratedRegex(@"-?\d+(\.\d+)?")]
    private static partial Regex NumberPattern();
}
