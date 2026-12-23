using Emblazor.TestHost;
using Emblazor.Sample.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.BrowserTests;

/// <summary>A tab on the presentation probe: "Title" and "Body text" on the first slide, a blue shape on the second, and an empty third.</summary>
public sealed class PresentationPage(SampleServer server, IPage page, string document)
{
    public IPage Page => page;

    public ILocator Root => page.Locator("[data-e=presentation]");

    public ILocator Stage => Root.Locator("[data-e-slot=stage]");

    public ILocator Canvas => Stage.Locator("[data-e-deck-canvas]");

    public ILocator Elements => Stage.Locator("[data-e-element]");

    public ILocator Slides => Root.Locator("[data-e-deck-item]");

    public ILocator Notice => Root.Locator("[data-e-slot=notice]");

    public static async Task<PresentationPage> OpenAsync(SampleServer server, string? document = null, string? editor = null, int slides = 0)
    {
        document ??= Guid.NewGuid().ToString("N");
        var page = await server.OpenAsync("/probe");
        var opened = new PresentationPage(server, page, document);
        await page.GotoReadyAsync($"/probe/presentation?doc={document}&editor={editor}&slides={slides}");
        await Assertions.Expect(opened.Canvas).ToBeVisibleAsync();
        await Assertions.Expect(opened.Root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 15000 });
        return opened;
    }

    public Task<PresentationPage> OpenAnotherAsync(string editor) => OpenAsync(server, document, editor);

    public ILocator Element(string id) => Stage.Locator($"[data-e-element={id}]");

    public ILocator Handle(string name) => Stage.Locator($"[data-e-deck-handle={name}]");

    /// <summary>Drags from the middle of something by a distance on the slide.</summary>
    public async Task DragAsync(ILocator from, double dx, double dy, string? holding = null)
    {
        var box = (await from.BoundingBoxAsync())!;
        var scale = (await Canvas.BoundingBoxAsync())!.Width / Deck.Width;
        var (x, y) = ((float)(box.X + (box.Width / 2)), (float)(box.Y + (box.Height / 2)));
        await page.Mouse.MoveAsync(x, y);
        await page.Mouse.DownAsync();
        if (holding is not null)
        {
            await page.Keyboard.DownAsync(holding);
        }

        await page.Mouse.MoveAsync(x + (float)(dx * scale), y + (float)(dy * scale), new() { Steps = 5 });
        await page.Mouse.UpAsync();
        if (holding is not null)
        {
            await page.Keyboard.UpAsync(holding);
        }
    }

    public Task PasteAsync(string text, string html = "") => page.EvaluateAsync("""
        ([text, html]) => {
            const data = new DataTransfer();
            data.setData('text/plain', text);
            if (html) data.setData('text/html', html);
            document.activeElement.dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true }));
        }
        """, new[] { text, html });

    public async Task RunAsync(string menu, string item)
    {
        await page.ClickAsync($"[data-e-menu-button={menu}]");
        await page.GetByRole(AriaRole.Menuitem, new() { Name = item, Exact = true }).ClickAsync();
    }

    public async Task<IReadOnlyList<Slide>> SavedAsync()
    {
        await page.SettleAsync();
        await Assertions.Expect(Root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 10000 });
        return Deck.Load(server.Data.Documents.Read($"deck/{document}", TestDocuments.SmallDeck)).Slides;
    }

    public async Task<SlideElement> SavedElementAsync(string slide, string element) =>
        (await SavedAsync()).Single(s => s.Id == slide).Elements.Single(e => e.Id == element);

    public static string TextOf(SlideElement element) => string.Join('|', element.Text?.Select(b => DocumentPage.TextOf(b.Text)) ?? []);

    public async Task NoErrorsAsync()
    {
        await page.SettleAsync();
        Assert.Empty(server.ErrorsOn(page));
    }
}
