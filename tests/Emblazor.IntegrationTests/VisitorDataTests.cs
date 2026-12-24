using System.Net;
using Emblazor.Sample.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.IntegrationTests;

public sealed class VisitorDataTests
{
    private static readonly Guid First = Guid.NewGuid();
    private static readonly Guid Second = Guid.NewGuid();
    private static readonly Guid Third = Guid.NewGuid();

    private readonly Clock _clock = new();

    [Fact]
    public async Task A_visitor_keeps_their_changes_and_nobody_else_sees_them()
    {
        using var gallery = new WebApplicationFactory<Program>();
        var visitor = new PageSession(gallery.CreateClient());
        var other = new PageSession(gallery.CreateClient());
        await visitor.GetAsync("/components/grid");
        await other.GetAsync("/components/grid");

        var result = await visitor.ActionAsync("egrid-editing", ("e.action", "update"), ("e.key", "1"), ("v.Name", "Only Mine"));

        Assert.True(result.Ok, result.Body);
        Assert.Contains("Only Mine", await visitor.GetAsync("/components/grid"));
        Assert.DoesNotContain("Only Mine", await other.GetAsync("/components/grid"));
    }

    [Fact]
    public async Task An_image_is_served_only_to_the_visitor_who_added_it()
    {
        using var gallery = new WebApplicationFactory<Program>();
        var visitor = gallery.CreateClient();
        var home = await visitor.GetAsync("/", TestContext.Current.CancellationToken);
        var id = home.Headers.GetValues("Set-Cookie").Single(c => c.StartsWith(VisitorDataSets.Cookie, StringComparison.Ordinal)).Split('=', ';')[1];
        var sets = gallery.Services.GetRequiredService<VisitorDataSets>();
        var url = sets.For(Guid.Parse(id), posted: 0).Images.Add("image/png", [0x89, 0x50, 0x4E, 0x47]);

        Assert.True((await visitor.GetAsync(url, TestContext.Current.CancellationToken)).IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await gallery.CreateClient().GetAsync(url, TestContext.Current.CancellationToken)).StatusCode);
    }

    [Fact]
    public async Task A_made_up_visitor_cookie_is_replaced()
    {
        using var gallery = new WebApplicationFactory<Program>();
        var client = gallery.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        client.DefaultRequestHeaders.Add("Cookie", $"{VisitorDataSets.Cookie}=someone");

        var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith(VisitorDataSets.Cookie, StringComparison.Ordinal));
    }

    [Fact]
    public void Data_is_dropped_once_its_visitor_has_been_away_too_long()
    {
        var sets = Sets(new VisitorLimits { Idle = TimeSpan.FromHours(1) });
        var data = sets.For(First, 0);

        _clock.Now += TimeSpan.FromMinutes(59);
        Assert.Same(data, sets.For(First, 0));

        _clock.Now += TimeSpan.FromMinutes(61);
        Assert.NotSame(data, sets.For(First, 0));
    }

    [Fact]
    public void The_visitor_away_longest_makes_room_for_a_new_one()
    {
        var sets = Sets(new VisitorLimits { Visitors = 2 });
        var first = Visit(sets, First);
        var second = Visit(sets, Second);
        Visit(sets, First);
        Visit(sets, Third);

        Assert.Same(first, Visit(sets, First));
        Assert.NotSame(second, Visit(sets, Second));
    }

    [Fact]
    public void A_visitor_who_posts_too_much_starts_over()
    {
        var sets = Sets(new VisitorLimits { BytesPerVisitor = 100 });
        var data = sets.For(First, 60);

        Assert.Same(data, sets.For(First, 40));
        Assert.NotSame(data, sets.For(First, 1));
    }

    [Fact]
    public void Everyone_together_stays_within_the_total()
    {
        var sets = Sets(new VisitorLimits { TotalBytes = 100 });
        var first = Visit(sets, First, 60);
        var second = Visit(sets, Second, 60);

        Assert.Same(second, Visit(sets, Second));
        Assert.NotSame(first, Visit(sets, First));
    }

    private VisitorDataSets Sets(VisitorLimits limits) => new(new ConfigurationBuilder().Build(), limits, _clock);

    private VisitorData Visit(VisitorDataSets sets, Guid visitor, long posted = 0)
    {
        _clock.Now += TimeSpan.FromSeconds(1);
        return sets.For(visitor, posted);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
