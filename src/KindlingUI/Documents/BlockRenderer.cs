using KindlingUI.Theming;
using Microsoft.AspNetCore.Components.Rendering;

namespace KindlingUI.Documents;

/// <summary>Blocks as plain, semantic HTML: what is shown and printed without JavaScript.</summary>
internal static class BlockRenderer
{
    public static RenderFragment Render(IReadOnlyList<DocumentBlock> blocks, DocumentClasses theme, DocumentClasses? own) => builder =>
    {
        var renderer = new Writer(builder, slot => Css.Join(slot(theme), own is null ? null : slot(own)));
        for (var i = 0; i < blocks.Count;)
        {
            if (blocks[i].Kind == BlockKind.ListItem)
            {
                i = renderer.List(blocks, i, blocks[i].Level ?? 0);
                continue;
            }

            renderer.Block(blocks[i++]);
        }
    };

    // A document is rendered once per request and never compared with an earlier render, so one sequence number will do.
    private sealed class Writer(RenderTreeBuilder builder, Func<Func<DocumentClasses, string?>, string?> classes)
    {
        public int List(IReadOnlyList<DocumentBlock> blocks, int start, int indent)
        {
            var list = blocks[start].List ?? BlockList.Bullet;
            Open(list == BlockList.Numbered ? "ol" : "ul", c => c.List);
            builder.AddAttribute(0, "data-list", list.ToString().ToLowerInvariant());
            var i = start;
            while (i < blocks.Count && blocks[i].Kind == BlockKind.ListItem && (blocks[i].Level ?? 0) >= indent && (blocks[i].List ?? BlockList.Bullet) == list)
            {
                var item = blocks[i++];
                Open("li", c => c.ListItem);
                if (list == BlockList.Check)
                {
                    builder.OpenElement(0, "input");
                    builder.AddAttribute(0, "type", "checkbox");
                    builder.AddAttribute(0, "disabled", true);
                    builder.AddAttribute(0, "checked", item.Checked == true);
                    builder.CloseElement();
                    builder.AddContent(0, " ");
                }

                Runs(item.Text);
                while (i < blocks.Count && blocks[i].Kind == BlockKind.ListItem && (blocks[i].Level ?? 0) > indent)
                {
                    i = List(blocks, i, blocks[i].Level ?? 0);
                }

                builder.CloseElement();
            }

            builder.CloseElement();
            return i;
        }

        public void Block(DocumentBlock block)
        {
            switch (block.Kind)
            {
                case BlockKind.Heading: Text("h" + block.Level, c => c.Heading, block); break;
                case BlockKind.Quote: Text("blockquote", c => c.Quote, block); break;
                case BlockKind.Code:
                    Open("pre", c => c.CodeBlock);
                    builder.OpenElement(0, "code");
                    Runs(block.Text);
                    builder.CloseElement();
                    builder.CloseElement();
                    break;
                case BlockKind.Divider:
                    Open("hr", c => c.Divider);
                    builder.CloseElement();
                    break;
                case BlockKind.Image: Image(block.Image!, block.Align); break;
                case BlockKind.Table: Table(block.Table!); break;
                default: Text("p", c => c.Paragraph, block); break;
            }
        }

        private void Text(string tag, Func<DocumentClasses, string?> slot, DocumentBlock block)
        {
            Open(tag, slot);
            builder.AddAttribute(0, "data-level", block.Kind == BlockKind.Heading ? block.Level : null);
            Align(block.Align);
            Runs(block.Text);
            builder.CloseElement();
        }

        private void Image(DocumentImage image, BlockAlign? align)
        {
            Open("figure", c => c.Figure);
            Align(align);
            Open("img", c => c.Image);
            builder.AddAttribute(0, "src", image.Source);
            builder.AddAttribute(0, "alt", image.Alt ?? "");
            builder.AddAttribute(0, "width", image.Width);
            builder.AddAttribute(0, "loading", "lazy");
            builder.CloseElement();
            builder.CloseElement();
        }

        private void Table(DocumentTable table)
        {
            Open("table", c => c.Table);
            for (var r = 0; r < table.Rows.Count; r++)
            {
                var isHeader = r == 0 && table.Header == true;
                builder.OpenElement(0, "tr");
                foreach (var cell in table.Rows[r])
                {
                    Open(isHeader ? "th" : "td", c => isHeader ? c.TableHeaderCell : c.TableCell);
                    builder.AddAttribute(0, "scope", isHeader ? "col" : null);
                    Runs(cell);
                    builder.CloseElement();
                }

                builder.CloseElement();
            }

            builder.CloseElement();
        }

        private void Runs(IReadOnlyList<TextRun>? runs)
        {
            foreach (var run in runs ?? [])
            {
                var tags = new List<(string Tag, Func<DocumentClasses, string?> Slot)>();
                if (run.Link is not null)
                {
                    tags.Add(("a", c => c.Link));
                }

                AddIf(run.Bold, "strong");
                AddIf(run.Italic, "em");
                AddIf(run.Underline, "u");
                AddIf(run.Strike, "s");
                if (run.Code == true)
                {
                    tags.Add(("code", c => c.InlineCode));
                }

                foreach (var (tag, slot) in tags)
                {
                    Open(tag, slot);
                    if (tag == "a")
                    {
                        builder.AddAttribute(0, "href", run.Link);
                        builder.AddAttribute(0, "rel", "noopener nofollow");
                    }
                }

                builder.AddContent(0, run.Text);
                tags.ForEach(_ => builder.CloseElement());

                void AddIf(bool? on, string tag)
                {
                    if (on == true)
                    {
                        tags.Add((tag, _ => null));
                    }
                }
            }
        }

        private void Open(string tag, Func<DocumentClasses, string?> slot)
        {
            builder.OpenElement(0, tag);
            builder.AddAttribute(0, "class", classes(slot));
        }

        private void Align(BlockAlign? align) => builder.AddAttribute(0, "data-align", align?.ToString().ToLowerInvariant());
    }
}
