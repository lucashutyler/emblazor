namespace KindlingUI.Tests;

public sealed class GridQueryTests
{
    [Fact]
    public void Reads_sort_page_and_filters_for_its_own_prefix_only()
    {
        var query = GridQuery.Parse("https://x/people?staff.sort=-Name&staff.page=3&staff.q.Name=%20ada%20&other.q.Name=x&q.City=y", "staff.");

        Assert.Equal("Name", query.SortBy);
        Assert.True(query.Descending);
        Assert.Equal(3, query.Page);
        Assert.Equal(new Dictionary<string, string> { ["Name"] = "ada" }, query.Filters);
    }

    [Theory]
    [InlineData("https://x/people")]
    [InlineData("https://x/people?page=0")]
    [InlineData("https://x/people?page=abc")]
    public void Missing_or_invalid_pages_mean_the_first(string uri) => Assert.Equal(1, GridQuery.Parse(uri, "").Page);
}
