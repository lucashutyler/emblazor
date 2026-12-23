# Accordion

Collapsible sections built on details and summary, so they work without JavaScript and the browser's find-in-page can open them.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/accordion) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/AccordionDemo.razor)

## Accordion

Any number of items can be open. Open starts an item expanded.

```razor
<EAccordion>
    <EAccordionItem Title="What is static server-side rendering?" Open>
        Every request renders HTML on the server and the connection ends there. No circuit stays open.
    </EAccordionItem>
    <EAccordionItem Title="Does it need JavaScript?">
        No. The browser opens and closes each item by itself.
    </EAccordionItem>
    <EAccordionItem Title="Can I put components inside?">
        <div class="demo-row">
            <EButton Variant="ButtonVariant.Outline" Href="/components/tabs">Try the tabs</EButton>
        </div>
    </EAccordionItem>
</EAccordion>
```

## Exclusive

Only one item is open at a time. The items share a details name, so the browser closes the others.

```razor
<EAccordion Exclusive>
    <EAccordionItem Title="Shipping" Open>Orders ship within two business days.</EAccordionItem>
    <EAccordionItem Title="Returns">Return anything within 30 days, no questions asked.</EAccordionItem>
    <EAccordionItem Title="Warranty">Every product carries a two-year warranty.</EAccordionItem>
</EAccordion>
```

## EAccordion parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` | `RenderFragment` |  | The EAccordionItem children. |
| `Classes` | `AccordionClasses` |  | Classes for the accordion and every item in it. |
| `Exclusive` | `bool` |  | Lets only one item be open at a time; opening one closes the others. The browser enforces it. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |

## EAccordionItem parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Title` (required) | `string` |  | The text of the item's toggle. |
| `ChildContent` | `RenderFragment` |  | What the item shows while it's open. |
| `Classes` | `AccordionClasses` |  | Extra classes for this one, added to the theme's and the parent's. |
| `Open` | `bool` |  | Starts expanded. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
