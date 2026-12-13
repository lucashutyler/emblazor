namespace KindlingUI;

public enum ChartType
{
    /// <summary>Vertical bars, grouped side by side when there are several series.</summary>
    Bar,
    Line,

    /// <summary>Lines with a light fill down to zero. Series overlap; they aren't stacked.</summary>
    Area,

    /// <summary>Slices of the first series' total, one per item.</summary>
    Pie,

    /// <summary>A pie with a hole that shows the total.</summary>
    Donut,
}
