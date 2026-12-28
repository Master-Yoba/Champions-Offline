using System.Text.Json;
using System.Text.Json.Serialization;

namespace MarvelChampions.Local.Compatibility;

// Narrow pinned-client boundary. Extra snapshot fields are retained verbatim, not
// interpreted as domain state. Request casing below is what this client sends.
public sealed record PlayerAction(string ActionType, string PlayerId, string? ActAsPlayerId,
    string? SourceCardId, string? TargetCardId, List<string>? ResourceCardIds,
    int? AbilityIndex, Dictionary<string, JsonElement>? Parameters);
public sealed record MulliganRequest(List<string> CardIdsToMulligan, string? DecisionId = null);
public sealed record InterruptRequest(string? InterruptId, List<string>? ResourceCardIds, List<string>? ResourceAbilityIds, string? TargetId);
public sealed record DefenderRequest(string DefenderId);
public sealed record IndirectDamageRequest(string AllocationJson);
public sealed record ChoiceRequest(string ChoiceId, string? PlayerId);
public sealed record PresetRequest(string Name, string HeroId, string VillainId,
    List<string> ModuleIds, string Difficulty, long DeckId, string Aspect,
    string? MainSchemeStage1, string? MainSchemeStage2, List<SeatRequest>? ExtraSeats,
    Dictionary<string,int>? DeckSlots = null, string? OneShotId = null, string? OneShotScenarioId = null,
    string? EndeavorVtChallengeId = null, bool EndeavorExpert = false, int EndeavorStandardTier = 1, int EndeavorExpertTier = 0, JsonElement? Competitive = null);
// Another seat of a local multiplayer game (the client's SeatSetup). Since I9 each seat repeats the setup's first player
// (1 is the setup's own hero).
public sealed record SeatRequest(string HeroId, string? Aspect, long? DeckId, int? FirstPlayerSeat = null, bool IsBot = false, string? BotFocus = null);
// The setup screen's Multi-handed start (M1.2): the client picks the game ID and lists every seat in order.
public sealed record CreateLocalGameRequest(string GameId, List<LocalPlayerSetup> Players, string VillainId, List<string> Modules, string Difficulty,
    string? MainSchemeStage1 = null, string? MainSchemeStage2 = null, int? FirstPlayerSeat = null, JsonElement? Competitive = null);
public sealed record LocalPlayerSetup(string PlayerId, string HeroId, string? Aspect, long? MarvelCdbDeckId, string? PreconId, bool IsBot = false, string? BotFocus = null);
// G2 campaign pages (the client's campaign contracts).
public sealed record StartCampaignRequest(string CampaignId, bool Expert, bool DeckRestrictions, string? Name, int? StandardTier, int? ExpertTier, bool AnotherRun);
public sealed record CampaignSeatRequest(string? HeroName, string? Aspect, long? DeckId, string? PreconId, Dictionary<string, string>? Picks);
public sealed record LaunchChapterRequest(string? CampaignId, List<CampaignSeatRequest> Seats);
public sealed record CampaignChoiceRequest(string Key, int Seat, string? Value);
public sealed record RenameCampaignRunRequest(string? Name);
public sealed record CampaignMarketRequest(int Seat, string? Action, string? Code);
public sealed record DeleteCampaignRunRequest(string? Confirm);
// G4 deck builder (the client's deck builder contracts). Slots exclude the identity kit, which the host adds. The I9
// client adds the live card-pool environment (Legacy, Current, Limited) and its products; local decks use every card.
public sealed record DeckDraftRequest(string? HeroName, string? Aspect, List<string>? Aspects, string? Name, Dictionary<string, int>? Slots,
    JsonElement? Environment = null, List<string>? LimitedProducts = null, Dictionary<string,int>? DraftSlots = null);
public sealed record SaveDraftRequest(Guid? Id, DeckDraftRequest? Draft);
public sealed record BuilderImportRequest(long DeckId);
public sealed record PresetResponse([property: JsonPropertyName("gameSessionId")] string GameSessionId);
public sealed class GameStateSnapshot
{
    [JsonPropertyName("gameId")] public required string GameId { get; set; }
    [JsonPropertyName("currentPhase")] public required string CurrentPhase { get; set; }
    [JsonPropertyName("players")] public required Dictionary<string, JsonElement> Players { get; set; }
    [JsonPropertyName("availableActions")] public required List<JsonElement> AvailableActions { get; set; }
    [JsonPropertyName("pendingDecision")] public JsonElement? PendingDecision { get; set; }
    [JsonExtensionData] public Dictionary<string, JsonElement> Fields { get; set; } = [];
}
public static class WireJson
{
    public static readonly JsonSerializerOptions Requests = new() { PropertyNameCaseInsensitive = true, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };
    public static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);
}
