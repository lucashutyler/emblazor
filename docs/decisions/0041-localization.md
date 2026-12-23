# 0041: How built-in strings follow the request culture

## Context

`EmblazorStrings` was one record on singleton options: one language per app. Counts were single composite formats, so
a grid with one row said "1 rows". Only some strings reached the browser, and the browser supplied its own words and
its own locale for the rest.

## Decision

**Per request.** `EmblazorOptions.StringsFor` takes the request's UI culture and returns the strings for it. It's
called once per request, with `CultureInfo.CurrentUICulture` set to that culture, so a delegate that reads an
`IStringLocalizer` works. Without it, `Strings` is used. The culture is whatever the app's request localization chose;
Emblazor doesn't negotiate languages.

```csharp
builder.Services.AddOptions<EmblazorOptions>().Configure<IStringLocalizer<SharedResource>>((options, text) =>
    options.StringsFor = _ => new() { NoItems = text["NoItems"], Close = text["Close"] });
```

The library ships English only, and no resource files. `IStringLocalizer<EmblazorStrings>` isn't looked up for the
app: it would search Emblazor's assembly for resources, and tie resource keys to property names by convention.

**Plurals.** A count has a string for exactly one (`OneRow`, `OneResult`, `OneItemLoaded`, `OneRowShown`) and a string
for every other number. There are no CLDR plural categories: .NET has no plural rules, so the server would need a
table of its own that had to agree with the browser's `Intl.PluralRules`. A language with more forms words the second
string to suit any number ("Строк: {0}"). The document tools' counts have only that second string. Categories can be
added later as further strings without breaking these.

**Reaching the browser.** The strings the runtime needs are serialized with the toast region, which every page with a
component renders for its request, so they're in that request's language. The formatting culture
(`CultureInfo.CurrentCulture`) goes with them, and the runtime uses it for numbers and dates it writes itself. Loaded
rows are sorted by the language of the nearest `lang` attribute, falling back to that culture. The runtime reads the
strings again when they change, as after enhanced navigation to another language.

**The browser's own words.** The runtime explains invalid input with `EmblazorStrings`, not the browser's
`validationMessage`, except for a message the app set with `setCustomValidity`. Declined: the tooltips and popups a
browser shows by itself, such as before the runtime starts, without JavaScript, or in a native date picker. Those are
in the browser's language and a page can't change that.

**Not translated.** Messages for developers (exceptions, log entries, region-query errors the user never sees) stay in
English.

## Consequences

- Every new built-in string goes on `EmblazorStrings`, and into `EmblazorAssets.ClientStrings` if the runtime says it.
- A new count needs its "exactly one" string.
- Anything that caches text derived from the culture across requests is a bug.
