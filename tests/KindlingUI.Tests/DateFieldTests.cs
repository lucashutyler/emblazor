using KindlingUI.Tests.Fixtures;

namespace KindlingUI.Tests;

public sealed class DateFieldTests : KindlingTestContext
{
    [Fact]
    public void A_date_field_shows_an_iso_date_with_its_range_label_and_required_state()
    {
        var rendered = Render<ProfileForm>();

        var birthday = rendered.Find("input[name='Model.Birthday']");
        Assert.Equal("date", birthday.GetAttribute("type"));
        Assert.Equal("1990-05-17", birthday.GetAttribute("value"));
        Assert.Equal("1900-01-01", birthday.GetAttribute("min"));
        Assert.Equal("2030-12-31", birthday.GetAttribute("max"));
        Assert.True(birthday.HasAttribute("required"));
        Assert.Equal("Birthday", rendered.Find($"label[for='{birthday.Id}']").TextContent.Replace("*", "").Trim());
    }

    [Fact]
    public void A_date_time_field_shows_local_minutes_and_reformats_range_bounds_for_its_input_type()
    {
        var meeting = Render<ProfileForm>().Find("input[name='Model.Meeting']");

        Assert.Equal("datetime-local", meeting.GetAttribute("type"));
        Assert.Equal("2026-03-04T09:30", meeting.GetAttribute("value"));
        Assert.Equal("2026-01-01T00:00", meeting.GetAttribute("min"));
        Assert.Equal("2026-12-31T00:00", meeting.GetAttribute("max"));
    }

    [Fact]
    public void A_time_field_shows_hours_and_minutes()
    {
        var alarm = Render<ProfileForm>().Find("input[name='Model.Alarm']");

        Assert.Equal("time", alarm.GetAttribute("type"));
        Assert.Equal("06:45", alarm.GetAttribute("value"));
    }

    [Fact]
    public void A_date_field_shows_only_the_date_of_a_DateTime_or_DateTimeOffset()
    {
        var dateTime = Render<KDateField<DateTime>>(p => p.Add(f => f.Value, new DateTime(2026, 7, 1, 23, 15, 0)));
        var offset = Render<KDateField<DateTimeOffset>>(p => p.Add(f => f.Value, new DateTimeOffset(2026, 7, 2, 1, 0, 0, TimeSpan.FromHours(9))));

        Assert.Equal("2026-07-01", dateTime.Find("input").GetAttribute("value"));
        Assert.Equal("2026-07-02", offset.Find("input").GetAttribute("value"));
    }

    [Fact]
    public void A_time_field_binds_a_TimeSpan_as_a_time_of_day()
    {
        var input = Render<KTimeField<TimeSpan?>>(p => p.Add(f => f.Value, new TimeSpan(17, 5, 0))).Find("input");

        Assert.Equal("17:05", input.GetAttribute("value"));
    }

    [Fact]
    public void Min_and_Max_parameters_override_Range_in_the_inputs_format()
    {
        var date = Render<KDateField<DateOnly>>(p => p
            .Add(f => f.Min, new DateOnly(2026, 1, 1))
            .Add(f => f.Max, new DateOnly(2026, 6, 30))).Find("input");
        var dateTime = Render<KDateTimeField<DateTime?>>(p => p.Add(f => f.Min, new DateTime(2026, 1, 1, 8, 0, 0))).Find("input");
        var time = Render<KTimeField<TimeOnly>>(p => p
            .Add(f => f.Min, new TimeOnly(9, 0))
            .Add(f => f.Max, new TimeOnly(17, 30))).Find("input");

        Assert.Equal(("2026-01-01", "2026-06-30"), (date.GetAttribute("min"), date.GetAttribute("max")));
        Assert.Equal("2026-01-01T08:00", dateTime.GetAttribute("min"));
        Assert.Equal(("09:00", "17:30"), (time.GetAttribute("min"), time.GetAttribute("max")));
    }

    [Fact]
    public void Each_field_rejects_types_its_input_cannot_show()
    {
        Assert.Contains("KDateTimeField can't edit DateOnly", Assert.Throws<InvalidOperationException>(() => Render<KDateTimeField<DateOnly>>()).Message);
        Assert.Contains("KTimeField can't edit DateTime", Assert.Throws<InvalidOperationException>(() => Render<KTimeField<DateTime>>()).Message);
        Assert.Contains("KDateField can't edit Int32", Assert.Throws<InvalidOperationException>(() => Render<KDateField<int>>()).Message);
    }
}
