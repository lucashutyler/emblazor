# Handlers run on a fresh request

Emblazor holds no circuit. Every interaction with the server is an HTTP POST to the page, and Blazor builds the page
and its components again to answer it. A handler therefore sees only what this request can rebuild. Fields that an
earlier request set are at their defaults.

```csharp
// Works: everything comes from the request.
private async Task SaveAsync(RowUpdate<Person> update)
{
    var person = await db.People.FindAsync(update.Key);
    update.ApplyTo(person!);
    await db.SaveChangesAsync();
}

// Doesn't work: selectedPerson was set on an earlier request, whose component is gone.
private void Select(RowAction<Person> action) => selectedPerson = db.People.Find(action.Key)!;

private async Task SaveAsync(RowUpdate<Person> update)
{
    update.ApplyTo(selectedPerson);
    await db.SaveChangesAsync();
}
```

## Where state comes from

| You need | Take it from |
|---|---|
| Which row or item | The handler's argument, such as `update.Key` or `action.Key` |
| What the page is about | A route parameter or `[SupplyParameterFromQuery]` |
| A choice that should survive a reload or be shared | The query string, which `ETabs`, `EPagination`, `EStepper` and a paged `EGrid` already use |
| What earlier steps of a wizard collected | [`EStepper`'s `Data`](components/stepper.md) |
| Who is asking | The signed-in user, on this request |
| Everything else | Your database |

Load in `OnInitialized` or `OnParametersSet`, which run on every request before the handler.

## Skipping work whose result is thrown away

An action request discards the page's HTML. Components such as `EGrid` already don't enumerate their data on one. You
can skip your own display-only queries too:

```csharp
[Inject] private EmblazorPageRequest PageRequest { get; set; } = default!;

protected override async Task OnInitializedAsync()
{
    if (!PageRequest.IsAction)
    {
        recent = await db.Orders.OrderByDescending(o => o.PlacedOn).Take(10).ToListAsync();
    }
}
```

Skip only what's displayed. A component that has a handler must still render, or the handler can't be found, so don't
let skipped data decide whether it does. Keep loading whatever a handler or an `EForm`'s `Model` needs.

The [EMB0001](analyzers/EMB0001.md) analyzer warns about most handlers that read state from an earlier request.
