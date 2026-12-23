# Chart

Bar, line, area, pie and donut charts drawn as SVG on the server. Screen readers get a data table; with JavaScript, marks show tooltips on hover and focus.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/chart) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/ChartDemo.razor)

## Bar chart

Two or more series make grouped bars and a legend. Hover or tab to a bar for its value, use the arrow keys to move between bars, and click a legend entry to hide its series.

```razor
<EChart Items="_departments" Type="EChartType.Bar" Label="d => d.Name" Title="Headcount by department" LabelTitle="Department">
    <EChartSeries Title="Active" Value="d => d.Active" />
    <EChartSeries Title="Inactive" Value="d => d.Inactive" />
</EChart>
```

## Formatting

ValueFormat formats tooltips and the data table, and AxisFormat the axis. A single series needs no legend: the title names it.

```razor
<EChart Items="_departments" Type="EChartType.Bar" Label="d => d.Name" Title="Average salary by department" LabelTitle="Department"
        ValueFormat="C0" AxisFormat="$#,##0,K" Height="240">
    <EChartSeries Title="Average salary" Value="d => d.AverageSalary" />
</EChart>
```

## Line chart

Hovering anywhere over a year shows every series at that year. Long axes thin or rotate their labels so they never overlap.

```razor
<EChart Items="_years" Type="EChartType.Line" Label="y => y.Year" Title="Hires per year" LabelTitle="Year"
        Description="Engineering hiring compared with every other department combined.">
    <EChartSeries Title="Engineering" Value="y => y.Engineering" />
    <EChartSeries Title="Everyone else" Value="y => y.Others" />
</EChart>
```

## Area chart

Color pins a series to a color, here the theme's third chart color, so it stays the same wherever the series appears.

```razor
<EChart Items="_years" Type="EChartType.Area" Label="y => y.Year" Title="Total headcount" LabelTitle="Year" Height="220">
    <EChartSeries Title="Headcount" Value="y => y.Total" Color="var(--e-chart-3)" />
</EChart>
```

## Pie and donut

Pie and donut charts plot the first series, with a legend of categories, and the donut shows the total in the middle. Charts side by side with the same categories can share a legend: ShowLegend hides the pie's.

```razor
<div class="demo-grid">
    <EChart Items="_departments" Type="EChartType.Pie" Label="d => d.Name" Title="Share of headcount" LabelTitle="Department" Height="240"
            ShowLegend="false">
        <EChartSeries Title="People" Value="d => d.Headcount" />
    </EChart>
    <EChart Items="_departments" Type="EChartType.Donut" Label="d => d.Name" Title="Share of headcount" LabelTitle="Department" Height="240">
        <EChartSeries Title="People" Value="d => d.Headcount" />
    </EChart>
</div>
```

## No data

With no items, the chart says so instead of drawing empty axes.

```razor
<EChart Items="Array.Empty<DepartmentStats>()" Type="EChartType.Bar" Label="d => d.Name" Title="Open positions by department">
    <EChartSeries Title="Open positions" Value="d => d.Active" />
</EChart>
```

## EChart parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Label` (required) | `Func<object, string>` |  | The category of an item: the x-axis label, or the slice name of a pie. |
| `Title` (required) | `string` |  | Names the chart for assistive technology and captions its data table. |
| `AxisFormat` | `string` |  | A format string for axis ticks, e.g. $#,##0,K. Defaults to ValueFormat, or compact numbers (10K) on axes past 10,000. |
| `ChildContent` | `RenderFragment` |  | The chart's EChartSeries children. |
| `Classes` | `ChartClasses` |  | Classes added to the theme's, per slot. |
| `Description` | `string` |  | A longer description read after the title, e.g. the takeaway. |
| `Height` | `int` | `300` | The height in pixels when the chart is 640 pixels wide. The chart scales with its container, and in one narrower than 520 pixels it switches to a taller layout with the same text size. |
| `Items` | `IEnumerable<object>` |  | One item per category (or slice). Never enumerated while the page answers a server action. |
| `LabelTitle` | `string` |  | The heading of the category column in the data table, e.g. Department. |
| `ShowLegend` | `bool` | `true` | Shows a legend for charts with several series, and for pie and donut charts. |
| `Type` | `EChartType` | `EChartType.Bar` | Bar (grouped when there are several series), line, area, pie or donut. |
| `ValueFormat` | `string` |  | A .NET format string for values in tooltips and the data table, e.g. N0 or C0. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |

## EChartSeries parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Title` (required) | `string` |  | Names the series in the legend, tooltips and data table. |
| `Value` (required) | `Func<object, int>` |  | The value plotted for an item, e.g. d => d.Headcount. |
| `Color` | `string` |  | Any CSS color, e.g. #0f766e or var(--brand). Defaults to the theme's next chart color (--e-chart-1 to --e-chart-6). |
