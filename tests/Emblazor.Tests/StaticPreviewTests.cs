namespace Emblazor.Tests;

public sealed class StaticPreviewTests : EmblazorTestContext
{
    [Fact]
    public void A_static_preview_marks_the_page_for_the_runtime_and_sends_it_the_preview_messages()
    {
        Services.Configure<EmblazorOptions>(options =>
        {
            options.StaticPreview = true;
            options.Strings = new() { StaticPreviewNotSaved = "Nur eine Vorschau." };
        });

        var region = Render<EButton>(p => p.AddChildContent("Save")).Find("[data-e-toasts]");

        Assert.True(region.HasAttribute("data-e-static-preview"));
        Assert.Contains("Nur eine Vorschau.", region.GetAttribute("data-e-strings"));
    }

    [Fact]
    public void Without_the_option_pages_send_their_actions_to_the_server()
    {
        var region = Render<EButton>(p => p.AddChildContent("Save")).Find("[data-e-toasts]");

        Assert.False(region.HasAttribute("data-e-static-preview"));
    }
}
