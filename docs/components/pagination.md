# Pagination

Accessible page links driven by the query string. EGrid uses it for server paging; use it on its own for any paged list.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/pagination) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/PaginationDemo.razor)

## Paging a list

Every page is a plain link, so paging works without JavaScript and each page has its own URL. Target names the ERegion that shows the list: with JavaScript, a page link fetches just that region and the pager for the new page and swaps them in.

```razor
<ERegion Name="people">
    <ul class="demo-list">
        @foreach (var person in People.Query().OrderBy(p => p.Name).Skip((Page - 1) * PageSize).Take(PageSize))
        {
            <li>@person.Name <span class="demo-muted">· @OrgNode.DisplayName(person.Department)</span></li>
        }
    </ul>
</ERegion>
<EPagination Page="Page" PageSize="PageSize" TotalItems="People.Query().Count()" Target="people" />
```

## Window and query key

Window sets how many page links show on each side of the current one. QueryKey lets two paginated lists share a page.

```razor
<div class="demo-stack demo-stack--wide">
    <EPagination Page="OtherPage" PageSize="2" TotalItems="60" QueryKey="other" Window="1" AriaLabel="Wide list pages" />
    <EPagination Page="OtherPage" PageSize="2" TotalItems="60" QueryKey="other" Window="4" AriaLabel="Wider list pages"
                 Classes="@(new PaginationClasses { Root = "demo-pagination-centered" })" />
</div>
```

## EPagination parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Page` (required) | `int` |  | The current page, starting at 1. |
| `PageSize` (required) | `int` |  | How many items a page holds. |
| `TotalItems` (required) | `int` |  | How many items there are across every page. |
| `AriaLabel` | `string` |  | Names the pagination for assistive technology. |
| `Classes` | `PaginationClasses` |  | Classes added to the theme's for this instance. |
| `QueryKey` | `string` | `"page"` | The query string parameter that holds the page number. |
| `Target` | `string` |  | The Name of the region that shows the paged content. With JavaScript, a page link then fetches just that region for the new page, and this pager too when it's outside the region, and swaps them in instead of loading the page. Only one pager outside a region can target it; put others inside the region. |
| `Window` | `int` | `2` | How many page numbers to show around the current one. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |

## ERegion parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Name` (required) | `string` |  | Identifies the region on the page, for Target. Unique on the page. |
| `ChildContent` | `RenderFragment` |  | The content that is updated together when the URL's state changes. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |
