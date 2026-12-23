# Grid

Sort, filter, page, edit cells inline, run row actions and select rows, on a static page. Without JavaScript it's still a table with working links and forms.

[Try it in the gallery](https://lucashutyler.github.io/emblazor/components/grid) · [Demo source](https://github.com/lucashutyler/emblazor/blob/main/samples/Emblazor.Sample/Components/Demos/GridDemo.razor)

## Sorting and filtering

With Items and no PageSize, every row is rendered once and sorting and filtering happen in the browser, with the state kept in the URL. Without JavaScript the same links and filter fields work through the query string.

```razor
<EGrid TItem="Person" Name="client" Items="People.Query().Take(20)" ItemKey="p => p.Id" Caption="The first 20 people">
    <EColumn Property="p => p.Name" Sortable Filterable InitialSort="ESortDirection.Ascending" />
    <EColumn Property="p => p.Department" Sortable Filterable />
    <EColumn Property="p => p.HiredOn" Format="MMM d, yyyy" Sortable />
    <EColumn Property="p => p.Salary" Format="C0" Sortable />
</EGrid>
```

## Inline editing

Double-click a cell, press Enter or start typing. The new value shows at once and is saved in the background; the server's validation messages appear on the cell. Try a name containing “bad”, or a salary over 400,000.

```razor
<EGrid TItem="Person" Name="editing" Items="People.Query().Take(8)" ItemKey="p => p.Id" OnRowUpdated="SaveAsync">
    <EColumn Property="p => p.Name" Editable />
    <EColumn Property="p => p.Email" Editable />
    <EColumn Property="p => p.Department" Editable />
    <EColumn Property="p => p.Salary" Format="C0" Editable />
    <EColumn Property="p => p.HiredOn" Format="yyyy-MM-dd" Editable />
    <EColumn Property="p => p.NextReview" Format="yyyy-MM-dd HH:mm" Editable />
    <EColumn Property="p => p.Active" Title="Status" Editable>
        @(context.Active ? "● Active" : "○ Away")
    </EColumn>
</EGrid>
```

## Server paging

Set PageSize and the grid sorts, filters and pages in the query you pass it, so a database only returns one page. Filters apply as you type.

```razor
<EGrid TItem="Person" Name="paged" Items="People.Query()" ItemKey="p => p.Id" PageSize="8" AriaLabel="Everyone">
    <EColumn Property="p => p.Name" Sortable Filterable />
    <EColumn Property="p => p.Email" Filterable />
    <EColumn Property="p => p.Department" Sortable Filterable />
    <EColumn Property="p => p.Active" Sortable Filterable />
</EGrid>
```

## Items provider

To run the query yourself, or to load from a remote API, supply ItemsProvider. It receives the page, sort and filters and returns one page plus the total count. ApplyFilters and ApplySorting apply them to an IQueryable.

```razor
<EGrid TItem="Person" Name="provider" ItemsProvider="LoadPageAsync" ItemKey="p => p.Id" PageSize="5" AriaLabel="People from the provider">
    <EColumn Property="p => p.Name" Sortable Filterable />
    <EColumn Property="p => p.Salary" Format="C0" Sortable />
</EGrid>
```

## Row actions and selection

Row actions run on the server and can remove or refresh their row, and can be hidden or disabled row by row. Selection posts the selected keys; here it decides who is on call.

```razor
<EGrid TItem="Person" Name="actions" Items="People.Query().Take(10)" ItemKey="p => p.Id" OnRowAction="RunActionAsync"
       SelectionMode="ESelectionMode.Multiple" IsRowSelected="p => p.OnCall" OnSelectionChanged="SetOnCall">
    <EColumn Property="p => p.Name" />
    <EColumn Property="p => p.Salary" Format="C0" />
    <EColumn Property="p => p.OnCall" />
    <ERowAction Name="raise" Label="Give a raise" IsDisabled="p => p.Salary >= 400000" />
    <ERowAction Name="profile" Label="Profile" Href="/components/grid?person={0}#row-actions-and-selection" />
    <ERowAction Name="remove" Label="Remove" Danger Confirm="Remove this person from the team?" />
</EGrid>
```

## Toolbar, export and column tools

Export downloads the visible rows as CSV. The column picker, drag-to-reorder and resizing are remembered in this browser. Columns can start hidden, have a width, alignment and their own classes.

```razor
<EGrid TItem="Person" Name="tools" Items="People.Query().Take(12)" ItemKey="p => p.Id" Exportable ColumnPicker ResizableColumns ReorderableColumns
       RowClass="@(p => p.Active ? null : "demo-row-away")">
    <Toolbar>
        <EButton Size="ESize.Small" Variant="ButtonVariant.Outline" Href="/components/grid#toolbar-export-and-column-tools">Reload</EButton>
    </Toolbar>
    <ChildContent>
        <EColumn Property="p => p.Name" Width="14rem" Sortable />
        <EColumn Property="p => p.Email" Visible="false" />
        <EColumn Property="p => p.Department" Sortable />
        <EColumn Property="p => p.HiredOn" Title="Start date" Format="d" Align="ColumnAlign.Center" Sortable />
        <ETemplateColumn Name="Tenure" Title="Tenure" SortBy="p => p.HiredOn" Sortable Class="demo-muted" HeaderClass="demo-muted">
            @Tenure(context)
        </ETemplateColumn>
    </ChildContent>
</EGrid>
```

## Empty and error states

```razor
<div class="demo-stack demo-stack--wide">
    <EGrid TItem="Person" Name="empty" Items="Enumerable.Empty<Person>().AsQueryable()" ItemKey="p => p.Id">
        <EmptyContent>No one has joined yet.</EmptyContent>
        <ChildContent>
            <EColumn Property="p => p.Name" />
        </ChildContent>
    </EGrid>
    <EGrid TItem="Person" Name="broken" ItemsProvider="FailAsync" ItemKey="p => p.Id" PageSize="5">
        <ErrorContent>The people service is down. Try again in a minute.</ErrorContent>
        <ChildContent>
            <EColumn Property="p => p.Name" />
        </ChildContent>
    </EGrid>
    <EGrid TItem="Person" Name="loading" Items="null" ItemKey="p => p.Id">
        <LoadingContent>Fetching people…</LoadingContent>
        <ChildContent>
            <EColumn Property="p => p.Name" />
        </ChildContent>
    </EGrid>
</div>
```

## Custom classes

Every element is a slot on GridClasses. Instance classes are added to the theme's, never replacing them.

```razor
<EGrid TItem="Person" Name="classes" Items="People.Query().Take(3)" ItemKey="p => p.Id"
       Classes="@(new GridClasses { Root = "demo-grid-framed", HeaderCell = "demo-grid-heading" })">
    <EColumn Property="p => p.Name" />
    <EColumn Property="p => p.Department" />
</EGrid>
```

## EGrid parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `AriaLabel` | `string` |  | Names the table and, on a paged grid, its page links. Defaults to the Caption. Set one or the other on every grid of a page that has several. |
| `Caption` | `string` |  | A caption that names the table for assistive technology. |
| `ChildContent` | `RenderFragment` |  | The grid's EColumn, ETemplateColumn and ERowAction children. |
| `Classes` | `GridClasses` |  | Classes added to the theme's for this instance. |
| `ColumnPicker` | `bool` |  | Adds a menu for showing and hiding columns. Choices are remembered in the browser. |
| `EmptyContent` | `RenderFragment` |  | Shown when there are no rows. |
| `ErrorContent` | `RenderFragment` |  | Shown when loading the rows fails. |
| `Exportable` | `bool` |  | Adds a button that downloads the visible rows as CSV. |
| `IsRowSelected` | `Func<Person, bool>` |  | Which rows start selected. |
| `ItemKey` | `Expression<Func<Person, object>>` |  | Identifies a row, e.g. p => p.Id. Required for editing, row actions and selection. |
| `Items` | `IQueryable<Person>` |  | The rows. Without PageSize, every row is loaded and sorting and filtering happen in the browser. |
| `ItemsProvider` | `EGridItemsProvider<Person>` |  | Loads rows from any source. Sorting, filtering and paging are passed to it from the URL. |
| `LoadingContent` | `RenderFragment` |  | Shown while Items is null, as during streaming rendering. Defaults to the Loading string. |
| `Name` | `string` |  | Identifies the grid on the page and prefixes its URL state. Required when a page has more than one grid. |
| `OnRowAction` | `EventCallback<RowAction<Person>>` |  | Runs when someone clicks an ERowAction. |
| `OnRowUpdated` | `EventCallback<RowUpdate<Person>>` |  | Runs when someone edits a cell. Load the item by key, call ApplyTo, and save. |
| `OnSelectionChanged` | `EventCallback<GridSelection>` |  | Runs with every selected key whenever the selection changes. |
| `PageSize` | `int?` |  | Rows per page. Setting it moves sorting, filtering and paging to the server. When no sort is chosen, pages follow the order of Items, or ItemKey when a database query has none. |
| `ReorderableColumns` | `bool` |  | Lets people drag headers to reorder columns. The order is remembered in the browser. |
| `ResizableColumns` | `bool` |  | Lets people drag column edges to resize. Widths are remembered in the browser. |
| `RowClass` | `Func<Person, string>` |  | Extra classes for a row. |
| `SelectionMode` | `ESelectionMode` | `ESelectionMode.None` | Whether rows can be selected, one at a time or several. |
| `Toolbar` | `RenderFragment` |  | Content shown above the table, next to the grid's own buttons. |
| `Class` | `string` |  | Extra classes for the component's root element, added to the theme's. |

## EColumn parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Property` (required) | `Expression<Func<Person, string>>` |  | The property shown in this column, e.g. p => p.Name or p => p.Address.City. |
| `ChildContent` | `RenderFragment<Person>` |  | Custom cell content. The value still drives sorting, filtering and editing; after an edit, the grid re-renders the row on the server so the template shows the new value. |
| `Editable` | `bool` |  | Lets people edit the value in place. Edits arrive in the grid's OnRowUpdated. |
| `Format` | `string` |  | A .NET format string for the value, e.g. yyyy-MM-dd or C2. |
| `Align` | `ColumnAlign?` |  | Text alignment. Numbers default to the end. |
| `Class` | `string` |  | Extra classes for this column's cells. |
| `Filterable` | `bool` |  | Shows a filter input for this column. |
| `HeaderClass` | `string` |  | Extra classes for this column's header cell. |
| `InitialSort` | `ESortDirection?` |  | Sorts by this column when the URL doesn't say otherwise. |
| `Sortable` | `bool` |  | Lets people sort by this column: in the browser for loaded rows, on the server when the grid pages. |
| `Title` | `string` |  | The header text. EColumn defaults it from [Display(Name)] or the property name. |
| `Visible` | `bool` | `true` | False to start hidden; people can show it again from the column picker. |
| `Width` | `string` |  | A CSS width for the column, e.g. 12rem. |

## ETemplateColumn parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `ChildContent` (required) | `RenderFragment<Person>` |  | What each cell of the column shows for its item. |
| `Name` | `string` |  | The column's name in URLs and saved layouts. Defaults to Title. |
| `SortBy` | `Expression<Func<Person, object>>` |  | The value this column sorts and filters by, e.g. p => p.LastName. Must be translatable by your LINQ provider. |
| `Align` | `ColumnAlign?` |  | Text alignment. Numbers default to the end. |
| `Class` | `string` |  | Extra classes for this column's cells. |
| `Filterable` | `bool` |  | Shows a filter input for this column. |
| `HeaderClass` | `string` |  | Extra classes for this column's header cell. |
| `InitialSort` | `ESortDirection?` |  | Sorts by this column when the URL doesn't say otherwise. |
| `Sortable` | `bool` |  | Lets people sort by this column: in the browser for loaded rows, on the server when the grid pages. |
| `Title` | `string` |  | The header text. EColumn defaults it from [Display(Name)] or the property name. |
| `Visible` | `bool` | `true` | False to start hidden; people can show it again from the column picker. |
| `Width` | `string` |  | A CSS width for the column, e.g. 12rem. |

## ERowAction parameters

| Name | Type | Default | Description |
|---|---|---|---|
| `Name` (required) | `string` |  | Identifies the action in RowAction.Name. |
| `Confirm` | `string` |  | Asks for confirmation before running, e.g. Delete this person? |
| `Danger` | `bool` |  | Styles the action as destructive. |
| `Href` | `string` |  | Makes the action a link instead of a server action. {0} is replaced with the row's key, e.g. /people/{0}/edit. |
| `IsDisabled` | `Func<Person, bool>` |  | Which rows show the action disabled. The server refuses it for a row that did, judged when the row was rendered, so check again in OnRowAction if the answer can change while a page is open. |
| `IsVisible` | `Func<Person, bool>` |  | Which rows show the action. The server refuses it for a row that didn't. |
| `Label` | `string` |  | The button text. Defaults to Name. |
