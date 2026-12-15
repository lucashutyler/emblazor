namespace Emblazor.Tests;

public sealed class CardTests : EmblazorTestContext
{
    [Fact]
    public void A_card_renders_each_part_in_its_slot()
    {
        var card = Render<ECard>(p => p
            .Add(c => c.Title, "Revenue")
            .Add(c => c.Description, "This quarter")
            .Add(c => c.Header, "<span class=\"badge\">New</span>")
            .Add(c => c.Actions, "<button>Edit</button>")
            .Add(c => c.Footer, "<button>Details</button>")
            .AddChildContent("<p>$1,200</p>"));

        var header = card.Find(".e-card__header");
        Assert.Equal(["SPAN", "H3", "P", "DIV"], header.Children.Select(c => c.TagName));
        Assert.Equal("Revenue", card.Find("h3.e-card__title").TextContent.Trim());
        Assert.Equal("This quarter", card.Find(".e-card__description").TextContent);
        Assert.NotNull(card.Find("[data-e-card-actions] button"));
        Assert.Equal("$1,200", card.Find(".e-card__body p").TextContent);
        Assert.NotNull(card.Find("[data-e-card-footer] button"));
        Assert.False(card.Find(".e-card").HasAttribute("data-interactive"));
        Assert.Empty(card.FindAll("a"));
    }

    [Fact]
    public void Href_makes_the_title_the_link_for_the_whole_card()
    {
        var card = Render<ECard>(p => p.Add(c => c.Title, "Ada Lovelace").Add(c => c.Href, "/people/1").AddChildContent("Engineer"));

        var link = Assert.Single(card.FindAll("a"));
        Assert.Equal("/people/1", link.GetAttribute("href"));
        Assert.Equal("Ada Lovelace", link.TextContent);
        Assert.True(link.HasAttribute("data-e-card-link"));
        Assert.Equal("H3", link.ParentElement!.TagName);
        Assert.True(card.Find(".e-card").HasAttribute("data-interactive"));
    }

    [Fact]
    public void A_linked_card_needs_a_title_to_name_the_link()
    {
        Assert.Throws<InvalidOperationException>(() => Render<ECard>(p => p.Add(c => c.Href, "/somewhere")));
    }

    [Fact]
    public void Parts_that_are_not_set_are_left_out()
    {
        var card = Render<ECard>(p => p.AddChildContent("Just a body"));

        Assert.Empty(card.FindAll(".e-card__header, .e-card__footer"));
        Assert.Equal("Just a body", card.Find(".e-card__body").TextContent);
    }
}
