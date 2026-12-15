using System.Globalization;

namespace KindlingUI;

/// <summary>Shapes as SVG paths in an element's own units. The browser's <c>presentation/render.js</c> draws the same ones.</summary>
internal static class SlideOutline
{
    public static string PathOf(SlideShape shape, ElementBox box, double strokeWidth)
    {
        // Half the outline lies outside the path, so the path keeps that far from the edge.
        var inset = strokeWidth / 2;
        var (left, top, right, bottom) = (inset, inset, box.Width - inset, box.Height - inset);
        var (centerX, middle) = (box.Width / 2, box.Height / 2);
        switch (shape)
        {
            case SlideShape.Rounded:
                var corner = Math.Min(box.Width, box.Height) / 8;
                return Path($"M{left + corner} {top}H{right - corner}Q{right} {top} {right} {top + corner}V{bottom - corner}Q{right} {bottom} {right - corner} {bottom}H{left + corner}Q{left} {bottom} {left} {bottom - corner}V{top + corner}Q{left} {top} {left + corner} {top}Z");
            case SlideShape.Ellipse:
                var (radiusX, radiusY) = (Math.Max(centerX - inset, 0), Math.Max(middle - inset, 0));
                return Path($"M{left} {middle}A{radiusX} {radiusY} 0 1 1 {right} {middle}A{radiusX} {radiusY} 0 1 1 {left} {middle}Z");
            case SlideShape.Triangle:
                return Path($"M{centerX} {top}L{right} {bottom}H{left}Z");
            case SlideShape.Line:
                return Path($"M0 {middle}H{box.Width}");
            case SlideShape.Arrow:
                var head = Math.Min(box.Height / 2, box.Width / 2);
                return Path($"M0 {middle}H{box.Width - inset}M{box.Width - head} {middle - head + inset}L{box.Width - inset} {middle}L{box.Width - head} {middle + head - inset}");
            default:
                return Path($"M{left} {top}H{right}V{bottom}H{left}Z");
        }
    }

    public static string FillOf(ElementStyle style) => style.Shape is SlideShape.Line or SlideShape.Arrow ? "none" : style.Fill ?? "none";

    private static string Path(FormattableString path) => path.ToString(CultureInfo.InvariantCulture);
}
