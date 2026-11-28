using System.Text.Json.Nodes;

namespace Latrovu.Searches.Tests;

public sealed class SearchCriteriaNormalizerTests
{
    private static readonly DateOnly Today = new(2026, 11, 28);

    [Theory]
    [InlineData("2024-03-01", "2027-03-01")]
    [InlineData("2026-03-01", "2027-03-01")]
    [InlineData("2027-03-01", "2027-03-01")]
    [InlineData("2026-11-28", "2026-11-28")]
    [InlineData("sofort", "sofort")]
    [InlineData("nach Vereinbarung", "nach Vereinbarung")]
    public void NextOccurrence_PastDatesMoveToTheFuture(string value, string expected)
    {
        Assert.Equal(expected, SearchCriteriaNormalizer.NextOccurrence(value, Today));
    }

    [Fact]
    public void Normalize_KeepsOnlyKnownMustHaves()
    {
        const string criteria = """{"availableFrom":"2024-03-01","mustHaves":["balcony","PetsAllowed","Seesicht","balcony"],"priceMaxChf":2500}""";

        JsonObject normalized = (JsonObject)JsonNode.Parse(SearchCriteriaNormalizer.Normalize(criteria, Today))!;

        Assert.Equal("2027-03-01", (string?)normalized["availableFrom"]);
        Assert.Equal(["balcony", "petsAllowed"], normalized["mustHaves"]!.AsArray().Select(item => (string)item!).ToArray());
        Assert.Equal(2500, (int?)normalized["priceMaxChf"]);
    }

    [Fact]
    public void Normalize_WithoutDateOrMustHaves_StaysUnchanged()
    {
        Assert.Equal("""{"priceMaxChf":2500}""", SearchCriteriaNormalizer.Normalize("""{"priceMaxChf":2500}""", Today));
    }
}
