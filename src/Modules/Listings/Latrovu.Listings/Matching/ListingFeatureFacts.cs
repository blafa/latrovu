using System.Text.Json.Nodes;
using Latrovu.Core.Listings;

namespace Latrovu.Listings.Matching;

public static class ListingFeatureFacts
{
    private const string FeaturesPath = "features.";
    private const string ParkingPath = "parking";
    private static readonly string[] OutdoorSpaces = [ListingFeatures.Balcony, ListingFeatures.Terrace, ListingFeatures.Loggia];

    public static IReadOnlyList<string> Present(JsonObject data)
    {
        ArgumentNullException.ThrowIfNull(data);

        HashSet<string> present = ListingFeatures.All.Where(key => Flag(data, key) == true).ToHashSet();
        if (OutdoorSpaces.Any(key => Flag(data, key) == true))
        {
            present.Add(ListingFeatures.Balcony);
        }

        if (JsonPaths.Get(data, ParkingPath) is JsonArray { Count: > 0 })
        {
            present.Add(ListingFeatures.Parking);
        }

        return ListingFeatures.All.Where(present.Contains).ToList();
    }

    public static IReadOnlyList<string> Denied(JsonObject data)
    {
        ArgumentNullException.ThrowIfNull(data);

        IReadOnlyList<string> present = Present(data);
        return ListingFeatures.All.Where(key => Flag(data, key) == false && !present.Contains(key)).ToList();
    }

    private static bool? Flag(JsonObject data, string key) =>
        JsonPaths.Get(data, FeaturesPath + key) is JsonValue value && value.TryGetValue(out bool flag) ? flag : null;
}
