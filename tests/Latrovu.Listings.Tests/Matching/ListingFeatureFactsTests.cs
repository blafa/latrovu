using System.Text.Json.Nodes;
using Latrovu.Listings.Matching;

namespace Latrovu.Listings.Tests.Matching;

public sealed class ListingFeatureFactsTests
{
    [Fact]
    public void Present_TrueFlagsAndDerivedFeatures()
    {
        JsonObject data = Parse("""{"features":{"terrace":true,"elevator":true,"petsAllowed":true,"dishwasher":false},"parking":[{"type":"underground"}]}""");

        Assert.Equal(["balcony", "terrace", "elevator", "parking", "petsAllowed"], ListingFeatureFacts.Present(data));
    }

    [Fact]
    public void Denied_OnlyExplicitlyFalseFlags()
    {
        JsonObject data = Parse("""{"features":{"petsAllowed":false,"smokingAllowed":null,"balcony":false,"loggia":true}}""");

        Assert.Equal(["petsAllowed"], ListingFeatureFacts.Denied(data));
    }

    [Fact]
    public void UnknownFeatures_AreNeitherPresentNorDenied()
    {
        JsonObject data = Parse("""{"title":"Wohnung"}""");

        Assert.Empty(ListingFeatureFacts.Present(data));
        Assert.Empty(ListingFeatureFacts.Denied(data));
    }

    private static JsonObject Parse(string json) => (JsonObject)JsonNode.Parse(json)!;
}
