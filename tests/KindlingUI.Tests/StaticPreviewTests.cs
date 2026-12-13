namespace KindlingUI.Tests;

public sealed class StaticPreviewTests : KindlingTestContext
{
    [Fact]
    public void A_static_preview_marks_the_page_for_the_runtime_and_sends_it_the_preview_messages()
    {
        Services.Configure<KindlingOptions>(options =>
        {
            options.StaticPreview = true;
            options.Strings = new() { StaticPreviewNotSaved = "Nur eine Vorschau." };
        });

        var region = Render<KButton>(p => p.AddChildContent("Save")).Find("[data-k-toasts]");

        Assert.True(region.HasAttribute("data-k-static-preview"));
        Assert.Contains("Nur eine Vorschau.", region.GetAttribute("data-k-strings"));
    }

    [Fact]
    public void Without_the_option_pages_send_their_actions_to_the_server()
    {
        var region = Render<KButton>(p => p.AddChildContent("Save")).Find("[data-k-toasts]");

        Assert.False(region.HasAttribute("data-k-static-preview"));
    }
}
