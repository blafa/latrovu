using Latrovu.Core.Listings;

namespace Latrovu.Searches.Infrastructure;

internal static class SearchCriteria
{
    private const string PriceTolerance = "1.05";

    private static readonly string Vocabulary = TextArray(ListingFeatures.All);
    private static readonly string Permissions = TextArray(ListingFeatures.Permissions);

    public static string Condition(string offerType, string rooms, string price, string livingArea, string features, string deniedFeatures) => $"""
        (s.criteria->>'offerType' IS NULL OR {offerType} IS NULL OR s.criteria->>'offerType' = {offerType})
          AND ({rooms} IS NULL OR s.criteria->>'roomsMin' IS NULL OR {rooms} >= (s.criteria->>'roomsMin')::numeric)
          AND ({rooms} IS NULL OR s.criteria->>'roomsMax' IS NULL OR {rooms} <= (s.criteria->>'roomsMax')::numeric)
          AND ({price} IS NULL OR s.criteria->>'priceMaxChf' IS NULL OR {price} <= (s.criteria->>'priceMaxChf')::numeric * {PriceTolerance})
          AND ({livingArea} IS NULL OR s.criteria->>'livingAreaMinM2' IS NULL OR {livingArea} >= (s.criteria->>'livingAreaMinM2')::numeric)
          AND NOT EXISTS (
              SELECT 1
              FROM jsonb_array_elements_text(
                  CASE WHEN jsonb_typeof(s.criteria->'mustHaves') = 'array' THEN s.criteria->'mustHaves' ELSE '[]'::jsonb END) AS must(key)
              WHERE must.key = ANY({Vocabulary})
                AND CASE WHEN must.key = ANY({Permissions})
                         THEN must.key = ANY({deniedFeatures})
                         ELSE NOT (must.key = ANY({features})) END)
        """;

    private static string TextArray(IEnumerable<string> values) =>
        $"ARRAY[{string.Join(", ", values.Select(value => $"'{value}'"))}]::text[]";
}
