using Emblazor.TestHost;
using Emblazor.Sample.Data;
using Microsoft.Extensions.DependencyInjection;

namespace Emblazor.BrowserTests;

/// <summary>A tab on the document probe: "Title", "First paragraph.", "Second paragraph.", and items one and two.</summary>
public sealed class DocumentPage(SampleServer server, IPage page, string document)
{
    public IPage Page => page;

    public ILocator Root => page.Locator("[data-e=document-editor]");

    public ILocator Surface => Root.Locator("[data-e-slot=surface]");

    public ILocator Notice => Root.Locator("[data-e-slot=notice]");

    public static async Task<DocumentPage> OpenAsync(SampleServer server, string? document = null, string? editor = null, int blocks = 0)
    {
        document ??= Guid.NewGuid().ToString("N");
        var page = await server.OpenAsync("/probe");
        var opened = new DocumentPage(server, page, document);
        await page.GotoReadyAsync($"/probe/document?doc={document}&editor={editor}&blocks={blocks}");
        await Assertions.Expect(opened.Surface).ToBeVisibleAsync();
        await Assertions.Expect(opened.Root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 15000 });
        return opened;
    }

    public Task<DocumentPage> OpenAnotherAsync(string editor) => OpenAsync(server, document, editor);

    public ILocator Block(string text) => Surface.Locator(":scope > *").Filter(new() { HasText = text });

    /// <summary>Puts the caret at an offset of the first block with this text, or selects up to an offset of another.</summary>
    public async Task CaretAsync(string text, int offset, string? toText = null, int? toOffset = null)
    {
        await page.EvaluateAsync("""
            ([text, offset, toText, toOffset]) => {
                const surface = document.querySelector('[data-e-slot=surface]');
                const place = (text, offset) => {
                    const holder = [...surface.querySelectorAll('[data-e-runs]')].find(e => e.textContent === text);
                    const walker = document.createTreeWalker(holder, NodeFilter.SHOW_TEXT);
                    while (walker.nextNode()) {
                        if (offset <= walker.currentNode.length) return [walker.currentNode, offset];
                        offset -= walker.currentNode.length;
                    }
                    return [holder, 0];
                };
                surface.focus();
                getSelection().setBaseAndExtent(...place(text, offset), ...place(toText ?? text, toOffset ?? offset));
            }
            """, new object?[] { text, offset, toText, toOffset });
        await page.SettleAsync();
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

    public Task SavedAsync() => Assertions.Expect(Root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 10000 });

    public TextDocument Stored() => TextDocument.Load(server.Data.Documents.Read($"text/{document}", TestDocuments.SmallDocument));

    /// <summary>What is stored, a block per line with its kind, once everything is saved.</summary>
    public async Task<string[]> SavedBlocksAsync()
    {
        await SavedAsync();
        return Stored().Blocks.Select(b => $"{b.Kind}{(b.Level is { } level ? $" {level}" : "")}: {TextOf(b.Text)}").ToArray();
    }

    /// <summary>The blocks' text as drawn.</summary>
    public async Task ShowsAsync(params string[] texts) =>
        await Assertions.Expect(Surface.Locator(":scope > *")).ToHaveTextAsync(texts, new() { Timeout = 15000 });

    public static string TextOf(IReadOnlyList<TextRun>? runs) => string.Concat(runs?.Select(r => r.Text) ?? []);

    public async Task NoErrorsAsync()
    {
        await page.SettleAsync();
        Assert.Empty(server.ErrorsOn(page));
    }
}
