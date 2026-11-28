using System.Text.Json;
using Latrovu.BuildingBlocks.Ai;
using Latrovu.Core.Listings;

namespace Latrovu.Searches.Infrastructure;

public static class SearchInterpretationSchema
{
    private const string MustHavesPlaceholder = "\"__MUST_HAVES__\"";

    public static readonly JsonResponseSchema Value =
        new("search_interpretation", JsonSchemaSealer.Seal(Json.Replace(MustHavesPlaceholder, JsonSerializer.Serialize(ListingFeatures.All))));

    private const string Json = """
        {
          "type": "object",
          "properties": {
            "language": { "type": "string" },
            "action": { "enum": ["new", "update", "pause", "resume", "stop", "unclear"] },
            "appliesToAll": { "type": "boolean" },
            "searchName": { "type": ["string", "null"] },
            "criteria": {
              "type": "object",
              "properties": {
                "offerType": { "enum": ["rent", "sale", null] },
                "places": {
                  "type": "array",
                  "items": {
                    "type": "object",
                    "properties": {
                      "name": { "type": "string" },
                      "within": { "type": ["string", "null"] },
                      "kind": { "enum": ["canton", "region", "lake", null] },
                      "nearKm": { "type": ["number", "null"] }
                    },
                    "required": ["name", "within", "kind", "nearKm"]
                  }
                },
                "roomsMin": { "type": ["number", "null"] },
                "roomsMax": { "type": ["number", "null"] },
                "priceMaxChf": { "type": ["number", "null"] },
                "livingAreaMinM2": { "type": ["number", "null"] },
                "availableFrom": { "type": ["string", "null"] },
                "mustHaves": { "type": "array", "items": { "enum": "__MUST_HAVES__" } },
                "notes": { "type": ["string", "null"] }
              },
              "required": ["offerType", "places", "roomsMin", "roomsMax", "priceMaxChf", "livingAreaMinM2", "availableFrom", "mustHaves", "notes"]
            },
            "summary": { "type": "string" },
            "refinements": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "topic": { "enum": ["offerType", "place", "rooms", "budget", "livingArea", "moveIn", "features", "other"] },
                  "question": { "type": "string" }
                },
                "required": ["topic", "question"]
              }
            }
          },
          "required": ["language", "action", "appliesToAll", "searchName", "criteria", "summary", "refinements"]
        }
        """;
}
