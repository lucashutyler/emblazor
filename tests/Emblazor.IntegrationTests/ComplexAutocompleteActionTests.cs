using System.Text.Json;
using System.Text.RegularExpressions;
using Emblazor.Sample.Data;

namespace Emblazor.IntegrationTests;

[Collection(nameof(SampleApp))]
public sealed class ComplexAutocompleteActionTests(SampleApp app)
{
    private const string Page = "/probe/complex-autocomplete";

    private Person Someone => app.Data.People.Query().OrderBy(p => p.Id).First();

    [Fact]
    public async Task Posted_keys_bind_the_whole_values()
    {
        var session = app.Open();
        await session.GetAsync(Page);
        var person = Someone;

        var result = await session.ActionAsync("eform-assign", ("Input.Product", "B-2"), ("Input.Owner", $"{person.Id}"));

        Assert.True(result.Ok, result.Body);
        Assert.Contains($"Saved Bellows for {person.Name}.", result.Body);
    }

    [Theory]
    [InlineData("Z-9", "1", "Input.Product")]
    [InlineData("A-1", "999999", "Input.Owner")]
    public async Task A_key_nothing_has_is_refused_or_binds_nothing(string product, string owner, string field)
    {
        var session = app.Open();
        await session.GetAsync(Page);

        var result = await session.ActionAsync("eform-assign", ("Input.Product", product), ("Input.Owner", owner));

        Assert.False(result.Ok, result.Body);
        Assert.NotEmpty(result.ErrorsFor(field));
    }

    [Fact]
    public async Task A_standalone_change_hands_the_value_to_the_handler_and_answers_with_its_key()
    {
        var session = app.Open();
        await session.GetAsync(Page);

        var result = await session.ActionAsync("eautocomplete-spare", ("spare", "A-1"));

        Assert.True(result.Ok, result.Body);
        Assert.Equal("A-1", result.Data.GetProperty("value").GetString());
        Assert.Contains("Spare is Anvil.", result.Body);
    }

    [Fact]
    public async Task A_server_search_answers_with_the_option_values()
    {
        var session = app.Open();
        await session.GetAsync(Page);
        var person = Someone;

        var token = Regex.Match(session.Html, """<template data-e-search-form><form[^>]*>.*?name="__RequestVerificationToken" value="([^"]+)""", RegexOptions.Singleline).Groups[1].Value;
        var response = await session.PostAsync("eautocomplete-search-Input-Owner",
            [("__RequestVerificationToken", token), ("e.action", "search"), ("e.query", person.Name)], action: true, includeToken: false);
        var options = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).RootElement.GetProperty("data").GetProperty("options");

        var option = options[0];
        Assert.Equal($"{person.Id}", option.GetProperty("value").GetString());
        Assert.Equal(person.Name, option.GetProperty("text").GetString());
    }
}
