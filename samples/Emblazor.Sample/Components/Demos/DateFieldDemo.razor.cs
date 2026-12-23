using System.ComponentModel.DataAnnotations;
using Emblazor;
using Microsoft.AspNetCore.Components;

namespace Emblazor.Sample.Components.Demos;

public partial class DateFieldDemo
{
    [Inject] private EmblazorToasts Toasts { get; set; } = default!;

    private TripInput Trip { get; } = new();

    private void Book(FormSubmission submission) =>
        Toasts.Success($"Booked from {Trip.CheckIn:d}, arriving {Trip.Arrival:g}, wake-up at {Trip.WakeUp:t}.");

    private void SaveDue(ValueChange<DateOnly> change) => Toasts.Success($"Due {change.Value:D}.");

    private void SavePublish(ValueChange<DateTimeOffset?> change) =>
        Toasts.Success(change.Value is { } at ? $"Publishing {at:f}." : "Publishing unscheduled.");

    private void SaveQuiet(ValueChange<TimeSpan> change) => Toasts.Success($"Quiet from {change.Value:hh\\:mm}.");

    public sealed class TripInput
    {
        [Required, Range(typeof(DateOnly), "2026-01-01", "2027-12-31"), Display(Name = "Check-in")]
        public DateOnly? CheckIn { get; set; }

        [Display(Name = "Arrival")]
        public DateTime? Arrival { get; set; }

        [Display(Name = "Wake-up call")]
        public TimeOnly WakeUp { get; set; } = new(7, 30);
    }
}
