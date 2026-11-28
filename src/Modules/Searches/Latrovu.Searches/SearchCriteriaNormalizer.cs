using System.Globalization;
using System.Text.Json.Nodes;
using Latrovu.Core.Listings;

namespace Latrovu.Searches;

public static class SearchCriteriaNormalizer
{
    private const string AvailableFromKey = "availableFrom";
    private const string MustHavesKey = "mustHaves";
    private const string IsoDate = "yyyy-MM-dd";
    private const int MaxYearsForward = 10;

    public static string Normalize(string criteriaJson, DateOnly today)
    {
        if (JsonNode.Parse(string.IsNullOrWhiteSpace(criteriaJson) ? "{}" : criteriaJson) is not JsonObject criteria)
        {
            return criteriaJson;
        }

        if (criteria[AvailableFromKey] is JsonValue date && date.TryGetValue(out string? text))
        {
            criteria[AvailableFromKey] = NextOccurrence(text, today);
        }

        if (criteria[MustHavesKey] is JsonArray mustHaves)
        {
            criteria[MustHavesKey] = new JsonArray(KnownFeatures(mustHaves).Select(key => (JsonNode)JsonValue.Create(key)!).ToArray());
        }

        return criteria.ToJsonString();
    }

    public static string NextOccurrence(string value, DateOnly today)
    {
        if (!DateOnly.TryParseExact(value, IsoDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly date))
        {
            return value;
        }

        for (int year = 0; date < today && year < MaxYearsForward; year++)
        {
            date = date.AddYears(1);
        }

        return date.ToString(IsoDate, CultureInfo.InvariantCulture);
    }

    private static IEnumerable<string> KnownFeatures(JsonArray mustHaves) =>
        mustHaves
            .OfType<JsonValue>()
            .Select(item => item.TryGetValue(out string? key) ? key : null)
            .Select(key => ListingFeatures.All.FirstOrDefault(feature => string.Equals(feature, key, StringComparison.OrdinalIgnoreCase)))
            .OfType<string>()
            .Distinct();
}
