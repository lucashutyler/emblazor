using System.ComponentModel.DataAnnotations;
using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class NumericFieldDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private OrderInput Order { get; } = new();

    private void Place(FormSubmission submission) =>
        Toasts.Success($"Ordered {Order.Quantity} at {Order.UnitPrice:C}{(Order.Weight is { } kg ? $", {kg} kg" : "")}.");

    private void SaveThreshold(ValueChange<int> change) => Toasts.Success($"Alerts start at {change.Value}%.");

    public sealed class OrderInput
    {
        [Range(1, 99), Display(Name = "Quantity")]
        public int Quantity { get; set; } = 1;

        [Required, Range(typeof(decimal), "0.01", "10000"), Display(Name = "Unit price")]
        public decimal? UnitPrice { get; set; }

        [Display(Name = "Weight")]
        public double? Weight { get; set; }
    }
}
