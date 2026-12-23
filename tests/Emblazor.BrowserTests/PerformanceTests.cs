using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using static Microsoft.Playwright.Assertions;

namespace Emblazor.BrowserTests;

/// <summary>
/// Measures the advanced tools at the sizes in docs/performance.md against the budgets there. Counts and sizes have to
/// be within budget. Times have to be within a few times the budget, because a shared machine is slow and uneven; set
/// EMBLAZOR_BUDGET_FACTOR to 1 to hold them to it.
/// </summary>
[Collection(nameof(SampleServer))]
[Trait("Category", "Performance")]
public sealed class PerformanceTests(SampleServer server, ITestOutputHelper output)
{
    private static readonly double Factor = double.Parse(Environment.GetEnvironmentVariable("EMBLAZOR_BUDGET_FACTOR") ?? "4", CultureInfo.InvariantCulture);
    private const string Typed = "measured key by key";
    private static readonly Lock LogLock = new();

    [Theory]
    [InlineData("sheet", "/probe/spreadsheet?large=true", "[data-state=saved] [data-e-sheet-cell]", 330)]
    [InlineData("document", "/probe/document?blocks=5000", "[data-state=saved] [data-e-slot=surface] > *", 205)]
    [InlineData("deck", "/probe/presentation?slides=200", "[data-state=saved] [data-e-deck-canvas] [data-e-element]", 280)]
    public async Task Opens_soon_and_downloads_little(string tool, string path, string ready, int kilobytes)
    {
        var page = await server.OpenAsync("/probe");
        var times = new List<double>();
        for (var i = 0; i < 4; i++)
        {
            await page.GotoAsync($"{path}&doc={tool}-{Guid.NewGuid():N}");
            times.Add(await page.EvaluateAsync<double>("""
                selector => new Promise(resolve => {
                    const look = () => document.querySelector(selector) ? requestAnimationFrame(() => setTimeout(() => resolve(performance.now()))) : setTimeout(look, 4);
                    look();
                })
                """, ready));
        }

        // The first visit also fills the browser's cache and starts the server's code.
        CheckTime($"{tool}: until it can be used", Median(times[1..]), 1000);

        var downloaded = await page.EvaluateAsync<double>("""
            async () => {
                const scripts = performance.getEntriesByType('resource').map(entry => entry.name).filter(name => /_content\/Emblazor\/.*\.js/.test(name));
                const sizes = await Promise.all([...new Set(scripts)].map(async name => (await (await fetch(name)).arrayBuffer()).byteLength));
                return sizes.reduce((sum, size) => sum + size, 0) / 1024;
            }
            """);
        Check($"{tool}: scripts, uncompressed", downloaded, kilobytes, "KB");

        // Only Chromium says what its scripts hold.
        if (!TestBrowser.IsChromium)
        {
            return;
        }

        var session = await page.Context.NewCDPSessionAsync(page);
        await session.SendAsync("HeapProfiler.collectGarbage");
        var heap = (await session.SendAsync("Runtime.getHeapUsage"))!.Value.GetProperty("usedSize").GetDouble();
        Check($"{tool}: memory for scripts", heap / 1024 / 1024, 20, "MB");
    }

    [Fact]
    public async Task Typing_is_drawn_at_once()
    {
        var sheet = await server.OpenAsync("/probe/spreadsheet?rows=5000&doc=" + Guid.NewGuid());
        await Expect(sheet.Locator("[data-e-sheet-cell]").First).ToBeVisibleAsync();
        await sheet.Locator("[data-e-sheet-cell][aria-colindex='3']").First.ClickAsync();
        CheckTime("sheet: key to paint", await KeyToPaintAsync(sheet), 50);
        await Expect(sheet.Locator("[data-e-sheet-editor]")).ToHaveValueAsync(Typed);

        var document = await DocumentPage.OpenAsync(server, blocks: 5000);
        await document.Surface.Locator("p").First.ClickAsync();
        CheckTime("document: key to paint", await KeyToPaintAsync(document.Page), 50);
        await Expect(document.Surface).ToContainTextAsync(Typed);

        var deck = await PresentationPage.OpenAsync(server, slides: 200);
        await deck.Elements.Nth(1).DblClickAsync();
        CheckTime("deck: key to paint", await KeyToPaintAsync(deck.Page), 50);
        await Expect(deck.Elements.Nth(1)).ToContainTextAsync(Typed);
    }

    [Fact]
    public async Task An_edit_recalculates_thousands_of_formulas()
    {
        var page = await server.OpenAsync("/probe");

        var times = await page.EvaluateAsync<double[]>("""
            async () => {
                const { Engine } = await import('/_content/Emblazor/components/spreadsheet/engine.js');
                const rows = Array.from({ length: 5000 }, (_, i) => [`r${i}`, { a: { v: i }, b: { v: 2 }, c: { f: `=SUM({a.r${i}}:{b.r${i}})*{a.r0}` } }]);
                const engine = new Engine([{ id: 's', name: 'S', rowCount: 5000, columns: ['a', 'b', 'c'].map(id => ({ id })) }], { need() {}, total() {} });
                const time = run => { const start = performance.now(); run(); return performance.now() - start; };
                const open = time(() => { engine.place('s', 0, rows, true); engine.recalculate(); });
                const edits = [1, 2, 3, 4, 5].map(v => time(() => { engine.write([{ key: 's/r0/a', value: { v } }]); if (engine.recalculate().length !== 5000) throw new Error('not all'); }));
                return [open, edits.sort((a, b) => a - b)[2]];
            }
            """);

        CheckTime("sheet: first calculation of 5,000 formulas", times[0], 200);
        CheckTime("sheet: an edit 5,000 formulas depend on", times[1], 100);
    }

    [Fact]
    public async Task Scrolling_a_million_rows_keeps_up_and_asks_for_nothing_until_it_slows()
    {
        var page = await server.OpenAsync("/probe/spreadsheet?large=true&doc=ledger");
        await Expect(page.Locator("[data-e-sheet-cell]").First).ToBeVisibleAsync();
        await Expect(page.Locator("[data-e-sheet-row][data-state=loading]")).ToHaveCountAsync(0);
        await page.SettleAsync();
        // Opening the sheet can leave a read of its own still to be sent, which isn't one the scroll caused.
        await page.WaitForFunctionAsync("() => performance.now() - Math.max(...performance.getEntriesByType('resource').map(e => e.responseEnd)) > 500");
        var reads = 0;
        page.Request += (_, request) => reads += request.PostData?.Contains("\"e.action\"\r\n\r\nrange", StringComparison.Ordinal) == true ? 1 : 0;

        // Counted in the page at the last step: by the time the frames are back here, the scroll may have been over long
        // enough for the sheet to have rightly asked for where it stopped.
        await page.EvaluateAsync("""
            () => {
                const send = window.fetch;
                window.reads = 0;
                window.fetch = (address, options) => {
                    window.reads += options?.body?.get?.('e.action') === 'range' ? 1 : 0;
                    return send(address, options);
                };
            }
            """);

        var frames = await page.Locator("[data-e-sheet-scroll]").EvaluateAsync<double[]>(FramesWhile("i => { window.readsWhileScrolling = window.reads; element.scrollTop += 3000; }"));

        // A frame a loaded machine holds back this long is a real pause, after which the sheet is right to ask.
        Check("sheet: reads during a fast scroll", await page.EvaluateAsync<int>("() => window.readsWhileScrolling"), frames.Count(frame => frame >= 150), "requests");
        CheckTime("sheet: 95th percentile frame while scrolling", Percentile(frames, 0.95), 25);
        await Expect(page.Locator("[data-e-sheet-row][data-state=loading]")).ToHaveCountAsync(0);
        Assert.NotEqual(0, reads);
        Check("sheet: cells as elements", await page.Locator("[data-e-sheet-cell]").CountAsync(), 1000, "elements");
    }

    [Fact]
    public async Task Rows_deep_in_a_large_sheet_arrive_soon_after_stopping_there()
    {
        var page = await server.OpenAsync("/probe/spreadsheet?large=true&doc=ledger");
        await Expect(page.Locator("[data-e-sheet-cell]").First).ToBeVisibleAsync();

        var times = await page.Locator("[data-e-sheet-scroll]").EvaluateAsync<double[]>("""
            async element => {
                const times = [];
                for (const part of [0.5, 0.9, 0.2, 0.7, 0.4]) {
                    const start = performance.now();
                    element.scrollTop = element.scrollHeight * part;
                    const isThere = () => {
                        const rows = [...element.querySelectorAll('[data-e-sheet-row]')].filter(row => Math.abs(row.ariaRowIndex / 1000000 - part) < 0.02);
                        return rows.length > 0 && rows.every(row => row.dataset.state !== 'loading');
                    };
                    while (!isThere()) await new Promise(requestAnimationFrame);
                    times.push(performance.now() - start);
                }
                return times;
            }
            """);

        CheckTime("sheet: jumping somewhere in a million rows", Percentile(times, 0.5), 500);
    }

    [Theory]
    [InlineData("sheet", "/probe/spreadsheet?rows=5000")]
    [InlineData("document", "/probe/document?blocks=5000")]
    [InlineData("deck", "/probe/presentation?slides=200")]
    public async Task Saves_and_heartbeats_are_answered_soon(string tool, string path)
    {
        var page = await server.OpenAsync("/probe");
        await page.GotoAsync($"{path}&doc={tool}-{Guid.NewGuid():N}");
        var posts = new ConcurrentBag<double>();
        page.RequestFinished += (_, request) =>
        {
            if (request.Method == "POST")
            {
                posts.Add(request.Timing.ResponseEnd - request.Timing.RequestStart);
            }
        };
        var root = page.Locator("[data-e-document]");
        await Expect(root).ToHaveAttributeAsync("data-state", "saved");
        var target = tool switch
        {
            "sheet" => root.Locator("[data-e-sheet-cell][aria-colindex='3']").First,
            "document" => root.Locator("[data-e-slot=surface] p").First,
            _ => root.Locator("[data-e-deck-canvas] [data-e-element]").Nth(1),
        };
        await target.DblClickAsync();
        await page.Keyboard.TypeAsync("7");
        await page.Keyboard.PressAsync(tool == "sheet" ? "Enter" : "Escape");
        await Expect(root).Not.ToHaveAttributeAsync("data-state", "saved");
        await Expect(root).ToHaveAttributeAsync("data-state", "saved", new() { Timeout = 10000 });
        await page.WaitForRequestFinishedAsync(new() { Predicate = request => SpreadsheetPage.IsAction(request, "sync"), Timeout = 30000 });

        Assert.NotEmpty(posts);
        CheckTime($"{tool}: slowest save or heartbeat", posts.Max(), 250);
    }

    [Fact]
    public async Task Dragging_on_a_slide_keeps_up()
    {
        var deck = await PresentationPage.OpenAsync(server, slides: 200);

        var before = await deck.Elements.Nth(5).BoundingBoxAsync();

        var frames = await deck.Elements.Nth(5).EvaluateAsync<double[]>(FramesWhile("""
            i => {
                const { left, top } = window.start ??= element.getBoundingClientRect();
                const at = { bubbles: true, clientX: left + 10 + i * 2, clientY: top + 10 + i, button: 0, pointerId: 1, isPrimary: true };
                (document.querySelector('[data-e-deck-canvas] [data-selected]') ?? element).dispatchEvent(new PointerEvent(i === 0 ? 'pointerdown' : 'pointermove', at));
            }
            """, capture: true));

        Assert.NotEqual(before!.X, (await deck.Elements.Nth(5).BoundingBoxAsync())!.X, 5d);
        CheckTime("deck: 95th percentile frame while dragging", Percentile(frames, 0.95), 25);
        Check("deck: slides drawn of 200", await deck.Root.Locator("[data-e-slot=app] [data-e-slide]").CountAsync(), 30, "slides");
    }

    [Fact]
    public async Task Large_pastes_and_files_are_taken_in_soon()
    {
        var sheet = await server.OpenAsync("/probe/spreadsheet?doc=" + Guid.NewGuid());
        await sheet.Locator("[data-e-sheet-cell]").First.ClickAsync();
        var paste = await sheet.EvaluateAsync<double>("""
            async () => {
                const data = new DataTransfer();
                data.setData('text/plain', Array.from({ length: 2500 }, (_, r) => `${r}\tb${r}\t${r * 2}\td`).join('\n'));
                const start = performance.now();
                document.activeElement.dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true }));
                while (document.querySelector('[data-e-sheet-cell][aria-colindex="3"]').textContent !== 'b0') await new Promise(requestAnimationFrame);
                return performance.now() - start;
            }
            """);
        CheckTime("sheet: pasting 10,000 cells", paste, 500);

        var csv = await sheet.EvaluateAsync<double>("""
            async () => {
                const { field, rows } = await import('/_content/Emblazor/components/spreadsheet/csv.js');
                const text = Array.from({ length: 100000 }, (_, r) => `${r},"name ${r}",${r / 4},2024-01-01,x`).join('\n');
                const start = performance.now();
                for (const row of rows(text)) row.map(field);
                return performance.now() - start;
            }
            """);
        CheckTime("sheet: reading a CSV file of 100,000 rows", csv, 1000);

        var firstRows = await sheet.EvaluateAsync<double>("""
            async () => {
                const data = new DataTransfer();
                data.items.add(new File([Array.from({ length: 500000 }, (_, r) => `${r},"name ${r}",${r / 4},2024-01-01,x`).join('\n')], 'large.csv'));
                const cell = document.querySelector('[data-e-sheet-cell]');
                const { left, top } = cell.getBoundingClientRect();
                const start = performance.now();
                cell.dispatchEvent(new DragEvent('drop', { dataTransfer: data, bubbles: true, cancelable: true, clientX: left + 1, clientY: top + 1 }));
                while (document.querySelector('[data-e-sheet-cell][aria-colindex="3"]')?.textContent !== 'name 0') await new Promise(requestAnimationFrame);
                return performance.now() - start;
            }
            """);
        CheckTime("sheet: first rows of a 20 MB CSV file", firstRows, 1000);
    }

    private static async Task<double> KeyToPaintAsync(IPage page)
    {
        await page.EvaluateAsync("""
            () => {
                window.paints = [];
                addEventListener('keydown', () => {
                    const start = performance.now();
                    requestAnimationFrame(() => setTimeout(() => window.paints.push(performance.now() - start)));
                }, true);
            }
            """);
        foreach (var (index, key) in Typed.Index())
        {
            await page.Keyboard.PressAsync(key == ' ' ? "Space" : key.ToString());
            await page.WaitForFunctionAsync("painted => window.paints.length >= painted", index + 1);
        }

        return Percentile(await page.EvaluateAsync<double[]>("window.paints"), 0.75);
    }

    private static string FramesWhile(string step, bool capture = false) => $$"""
        async element => {
            {{(capture ? "Element.prototype.setPointerCapture = () => {};" : "")}}
            const step = {{step}};
            const frames = [];
            let last = await new Promise(requestAnimationFrame);
            for (let i = 0; i < 90; i++) {
                step(i);
                const now = await new Promise(requestAnimationFrame);
                frames.push(now - last);
                last = now;
            }
            return frames;
        }
        """;

    private static double Median(List<double> values) => Percentile([.. values], 0.5);

    private static double Percentile(double[] values, double part) => values.Order().ElementAt((int)(part * (values.Length - 1)));

    private void CheckTime(string name, double actual, double budget) => Check(name, actual, budget, "ms", Factor);

    private void Check(string name, double actual, double budget, string unit, double factor = 1)
    {
        var line = string.Create(CultureInfo.InvariantCulture, $"{name}: {actual:0.#} {unit} (budget {budget} {unit})");
        output.WriteLine(line);
        if (Environment.GetEnvironmentVariable("EMBLAZOR_PERFORMANCE_LOG") is { Length: > 0 } log)
        {
            lock (LogLock)
            {
                File.AppendAllText(log, JsonSerializer.Serialize(new { name, actual = Math.Round(actual, 1), budget, unit }) + "\n");
            }
        }

        Assert.True(actual <= budget * factor, line);
    }
}
