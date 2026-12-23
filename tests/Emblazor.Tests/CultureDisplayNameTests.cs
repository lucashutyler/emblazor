using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Emblazor.Binding;

namespace Emblazor.Tests;

public sealed class CultureDisplayNameTests : EmblazorTestContext
{
    public static class Names
    {
        public static string Colour => German ? "Farbe" : "Colour";

        public static string Red => German ? "Rot" : "Red";

        private static bool German => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";
    }

    public enum Paint
    {
        [Display(Name = nameof(Names.Red), ResourceType = typeof(Names))]
        Red,

        [TranslatedDescription]
        Blue,
    }

    public sealed class TranslatedDescriptionAttribute : DescriptionAttribute
    {
        public override string Description => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de" ? "Blau" : "Blue";
    }

    public sealed class Room
    {
        [Display(Name = nameof(Names.Colour), ResourceType = typeof(Names))]
        public Paint Wall { get; set; }
    }

    [Fact]
    public void Display_names_follow_each_requests_UI_culture()
    {
        var english = Under("en-US", () => Render<ESelect<Paint>>(p => p.Add(s => s.Name, "english").Add(s => s.Label, FieldMetadata.For(typeof(Room), "Wall")!.Label)).Markup);
        var german = Under("de-DE", () => Render<ESelect<Paint>>(p => p.Add(s => s.Name, "wall").Add(s => s.Label, FieldMetadata.For(typeof(Room), "Wall")!.Label)).Markup);

        Assert.Contains("Colour", english);
        Assert.Contains(">Red<", english);
        Assert.Contains(">Blue<", english);
        Assert.Contains("Farbe", german);
        Assert.Contains(">Rot<", german);
        Assert.Contains(">Blau<", german);
    }

    [Fact]
    public void A_grid_column_header_follows_each_requests_UI_culture()
    {
        string Header(string name) => Render<EGrid<Room>>(p => p
            .Add(g => g.Name, name)
            .Add(g => g.Items, new[] { new Room() }.AsQueryable())
            .AddChildContent<EColumn<Room, Paint>>(c => c.Add(x => x.Property, r => r.Wall))).Find("th").TextContent;

        Assert.Contains("Colour", Under("en-US", () => Header("english")));
        Assert.Contains("Farbe", Under("de-DE", () => Header("german")));
    }

    private static T Under<T>(string culture, Func<T> render)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            return render();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
