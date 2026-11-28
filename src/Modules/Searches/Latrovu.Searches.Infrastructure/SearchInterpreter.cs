using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Latrovu.BuildingBlocks.Ai;

namespace Latrovu.Searches.Infrastructure;

public sealed class SearchInterpreter(ILlmClient llm, TimeProvider timeProvider, ILogger<SearchInterpreter> logger) : ISearchInterpreter
{
    private const string FallbackLanguage = "en";
    private const int LanguageCodeLength = 2;
    private const int ShortMessageLength = 20;
    private const string IsoDate = "yyyy-MM-dd";

    private const string SystemPrompt = """
        You process messages from people looking for a flat or house in Switzerland. Messages can be in any language,
        may be short, informal or contain spelling mistakes. Many writers are not used to computers: be generous.

        You receive the message and the person's existing searches as JSON. Determine:
        - language: ISO 639-1 code of the message language (e.g. de, fr, it, en, pt, sq, tr, ar, uk). If an
          "Answer language" is given, use exactly that.
        - action: "new" for a new search, "update" to change an existing one, "pause", "resume", "stop",
          or "unclear" if the message contains no recognisable search wish. A message about other places than an
          existing search is a new search, unless the person clearly says to change that search.
          "stop", "end", "cancel", "beenden", "arrêter" mean stop (end for good); use "pause" only if the person
          says pause, break or temporarily.
        - appliesToAll: true only if the person wants to pause, resume or stop all their searches ("stop all",
          "alles stoppen"); otherwise false.
        - searchName: short name after the main place, e.g. "Albisrieden" or "Zürich". For update, pause, resume
          and stop use the exact name of the affected existing search.
        - criteria: the complete criteria after this message. For update: the existing criteria with the changes.
          offerType rent or sale (null if not said), prices in CHF per month for rent and total for sale,
          availableFrom as ISO date or a short phrase. A month or date without a year means its next occurrence after
          "Today" (in November, "from March" is March of next year).
          mustHaves: only features the person clearly requires, as keys from the allowed list. A pet the person brings
          (cat, dog, "Katze", "chien") means petsAllowed; balcony, terrace or loggia wishes mean balcony; a lift means
          elevator; a parking space or garage means parking. Wishes that fit no key go into notes.
          places: every place the person mentions, anywhere in Switzerland, one entry each:
            name: the place itself in its usual local spelling ("Kreis 3", "Länggasse", "Genève", "Zürichsee", "8003").
            within: a larger place the person names with it, e.g. "Länggasse in Bern" gives within "Bern"; else null.
            kind: "canton" only for canton/Kanton, "region" only for a Bezirk (never for a city district like "Kreis 3"),
            "lake" for lakes; else null.
            nearKm: distance in km for "near", "around", "max. 5 km from"; for vague "near X" use 3; for being
            close to a lake ("Seenähe", "am See") name the lake and use 1; else null.
        - summary: one to three short, simple sentences in the language of the message saying what we understood.
          Always name every place of the search, so the person can spot misunderstandings. State what happens;
          never ask questions in the summary (questions belong in refinements). Keep rent or sale exactly as said.
          Address the person formally where the language has a formal form (Sie, vous, Lei, usted).
        - refinements: up to three short suggestions in the language of the message for missing details that would
          improve the search, phrased as a polite question in the formal address. Give each a topic: offerType, place,
          rooms, budget, livingArea, moveIn, features or other. Only ask about a topic the criteria do not contain yet;
          never ask about rooms, budget or anything else the person already stated.
          Empty if nothing important is missing.
        Never invent criteria the person did not mention.
        """;

    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    public async Task<SearchInterpretation?> InterpretAsync(string text, IReadOnlyList<Search> existingSearches, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentNullException.ThrowIfNull(existingSearches);

        Stopwatch stopwatch = Stopwatch.StartNew();
        string? answer = await llm.CompleteAsync(SystemPrompt, UserContent(text, existingSearches), SearchInterpretationSchema.Value, ct);
        logger.LogInformation("Search interpretation took {ElapsedMs} ms", stopwatch.ElapsedMilliseconds);
        return answer is null ? null : Parse(answer);
    }

    private string UserContent(string text, IReadOnlyList<Search> existingSearches)
    {
        JsonArray existing = new(existingSearches
            .Where(search => search.IsOpen)
            .Select(search => (JsonNode)new JsonObject
            {
                ["name"] = search.Name,
                ["status"] = search.Status,
                ["language"] = search.Language,
                ["criteria"] = JsonNode.Parse(search.CriteriaJson)
            })
            .ToArray());
        string? knownLanguage = existingSearches.FirstOrDefault()?.Language;
        string answerLanguage = text.Trim().Length < ShortMessageLength && knownLanguage is not null
            ? $"Answer language: {knownLanguage}\n\n"
            : string.Empty;
        return $"Today: {DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime).ToString(IsoDate, System.Globalization.CultureInfo.InvariantCulture)}\n\n{answerLanguage}Existing searches:\n{existing.ToJsonString(WebJson)}\n\nMessage:\n{text}";
    }

    private SearchInterpretation? Parse(string answer)
    {
        if (JsonNode.Parse(answer) is not JsonObject root || !Enum.TryParse(root["action"]?.GetValue<string>(), true, out SearchAction action))
        {
            logger.LogWarning("Search interpretation could not be parsed");
            return null;
        }

        string criteria = SearchCriteriaNormalizer.Normalize(root["criteria"]?.ToJsonString() ?? "{}", DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime));
        return new SearchInterpretation(
            NormalizeLanguage(root["language"]?.GetValue<string>()),
            action,
            root["searchName"]?.GetValue<string>(),
            criteria,
            root["summary"]?.GetValue<string>() ?? string.Empty,
            RefinementFilter.Keep(ParseRefinements(root["refinements"] as JsonArray), criteria),
            ParsePlaces(root["criteria"]?["places"] as JsonArray),
            root["appliesToAll"]?.GetValue<bool>() ?? false);
    }

    private static List<Refinement> ParseRefinements(JsonArray? refinements) =>
        refinements?.OfType<JsonObject>()
            .Select(item => new Refinement(item["topic"]?.GetValue<string>() ?? string.Empty, item["question"]?.GetValue<string>() ?? string.Empty))
            .ToList() ?? [];

    private static List<PlaceExpression> ParsePlaces(JsonArray? places) =>
        places?.OfType<JsonObject>()
            .Select(place => new PlaceExpression(
                place["name"]?.GetValue<string>() ?? string.Empty,
                place["within"]?.GetValue<string>(),
                place["kind"]?.GetValue<string>(),
                place["nearKm"]?.GetValue<double>()))
            .Where(place => !string.IsNullOrWhiteSpace(place.Name))
            .ToList() ?? [];

    private static string NormalizeLanguage(string? code) =>
        code is { Length: >= LanguageCodeLength } ? code[..LanguageCodeLength].ToLowerInvariant() : FallbackLanguage;
}
