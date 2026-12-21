using System.Text.Json.Serialization;
namespace MarvelChampions.Local.Engine;

public enum Zone { Identity, Villain, MainScheme, PlayerDeck, Hand, PlayerDiscard, Allies, Upgrades, Supports, EncounterDeck, EncounterDiscard, SetAside, Minions, SideSchemes, DealtEncounter, Removed, Attachments, Resolving, Boost, Captured, MainSchemeDeck, Environments, InvocationDeck, InvocationDiscard, Collection, VictoryDisplay, WeatherDeck, Mission }
public enum Form { AlterEgo, Hero }
public enum Phase { Mulligan, Player, Discard, VillainBoundary, GameOver, Villain }
public enum CommandKind { Mulligan, ChangeForm, Attack, Thwart, Recover, InitiatePlay, CancelPayment, PlayCard, Choose, UseAbility, AllyAttack, AllyThwart, EndTurn, DiscardCard, ConfirmDiscard, Interrupt, Defend, Acknowledge, Undo, Concede }
public enum EffectKind { FuryResponse, FuryTarget, Damage, RemoveThreat, Draw, Heal, Stun, Target, BlackCat, Consequence, Discard, AllyLimit, Interrogation, ResolveWindow, BeginWindow, ReadyHero, AddThreat, Activate, SelectDefender, RevealBoost, ResolveActivation, FinishActivation, DealEncounters, RevealNext, RevealCard, WhenRevealed, FinishReveal, RoundEnd, StageSetup, DamageFriendly, ObligationChoice, ObligationResolve, ShuffleNemesis, AssignDamage, ResolveAssigned, RandomDiscard, Acknowledge, StartVillainPhase, AfterWindow, Chosen, DiscardFromHand, ResumeWindow, ActivateMinions, AttachEncounter, IndirectDamage, CompleteScheme, RepeatReveal, RestoreActivation, AllyAttackPaid, RestrictedLimit, DefeatScheme, OfferTriggers, ResolveEvent, FinishEvent, BoostCard, FinishBoostCard, FinishBoosts, CancelDefeatedAttack, OfferAttackInitiation, FinishInvocation, VillainPhaseStepOneEnded, Divide, CountBoost, SetPlayer, PlayerSetup, GiveControl, CampaignStep, DividedRetaliate, BasicRecovery, PlayerSchemeLimit, RecheckCompletion, DeckDiscardResponses, EndGrantedPower, FinishOverkillDefeat, BeginVillainPhase, EnterMinion }
public enum TimingWindow { Action, Response, Resolution }
public sealed record Resource(string Symbol, int Amount);
public sealed record CardDefinition(string Id, string Name, string Type, string Aspect, int Cost,
    bool Unique, int Health, int Attack, int Thwart, int Defense, int Recovery, int HandSize,
    string Text, string[] Traits, Resource[] Resources, int AttackConsequence = 0, int ThwartConsequence = 0, int Scheme = 0, int Boost = 0, bool BoostStar = false, int BaseThreat = 0, int Hazard = 0, int Acceleration = 0, int Crisis = 0,
    bool HealthPerHero = false, int TargetThreat = 0, int EscalationThreat = 0, PrintedRules? Printed = null,
    string SetCode = "", int Quantity = 1, string Stage = "", string PackCode = "", string Subname = "",
    int DeckLimit = 3, string OctgnId = "", bool Permanent = false, int Amplify = 0, bool BaseThreatFixed = false, bool EscalationFixed = false, bool CostPerHero = false)
{
    public PrintedRules Rules => Printed ?? PrintedRules.None;
}
public sealed record CardInstance(string Id, string DefinitionId, string OwnerId, Zone Zone)
{
    // In play under another player's control (M1.4: "Play under any player's control", Make the Call); its owner keeps it otherwise.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? ControllerId { get; set; }
    // In a game area of its own (M1.5: index into GameState.Areas) when in one of its zones.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Area { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<string>? PaymentExhaustions { get; set; }
    // A deferred attack can pause between hits. Presence means defeated, even with zero excess.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Dictionary<string,int>? DeferredDefeats { get; set; }
    public string? FacedownSourceId { get; set; }
    // A faceup card treated as a minion while an attachment says so (Fallen Warrior: an ally as an Undead minion); that
    // attachment's script supplies its definition, and its own text is blank.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? MinionSourceId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? AllySourceId { get; set; }
    public bool Ready { get; set; } = true;
    public string? AttachedTo { get; set; }
    public Statuses Status { get; set; } = new();
    public int Damage { get; set; }
    public Dictionary<string, int> Counters { get; set; } = [];
    // The villain whose encounter deck this card belongs to (Villain.Pile); null for the shared deck.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Pile { get; set; }
    // The player a minion is engaged with, or a dealt encounter card was dealt to.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? AssignedTo { get; set; }
}
// Times: how often each status card was received (G4 History). A setter counts increases; a checkpoint writes the
// counts after the statuses, so restoring sets them back exactly (and omits them while zero).
// Steady (The Hood insert): a steady character's first stunned or confused card is held (HeldStun, HeldConfuse) and does
// not stun or confuse it; Stunned and Confused count the cards that do. Removing them removes the held card too: a
// replaced activation "removes all status cards of that type". GameEngine.ApplySteady holds and releases them.
public sealed class Statuses
{
    int stunned, confused, tough;
    public int Stunned { get => stunned; set { if (value > stunned) StunnedTimes += value - stunned; if (value < stunned || value == 0) HeldStun = 0; stunned = value; } }
    public int Confused { get => confused; set { if (value > confused) ConfusedTimes += value - confused; if (value < confused || value == 0) HeldConfuse = 0; confused = value; } }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int HeldStun { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int HeldConfuse { get; set; }
    // The status cards of each type on the character, held ones included (the client draws the count).
    [JsonIgnore] public int StunCards => stunned + HeldStun;
    [JsonIgnore] public int ConfuseCards => confused + HeldConfuse;
    // A steady character's newly received card is held while it has none; a second one stuns it (with both cards).
    internal void Hold(bool steady)
    {
        if (steady) { if (stunned > 0 && HeldStun == 0 && stunned < 2) { HeldStun = 1; stunned = 0; } if (confused > 0 && HeldConfuse == 0 && confused < 2) { HeldConfuse = 1; confused = 0; } return; }
        // Losing steady with one card of a type leaves it stunned or confused; with two, it discards down to one (FFG ruling, Mar 2025).
        if (HeldStun > 0) { HeldStun = 0; stunned = 1; }
        if (HeldConfuse > 0) { HeldConfuse = 0; confused = 1; }
    }
    public int Tough { get => tough; set { if (value > tough) ToughTimes += value - tough; tough = value; } }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int StunnedTimes { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ConfusedTimes { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ToughTimes { get; set; }
}
// A player's view of the zones: their own player zones, their game area's (M1.5) and the shared ones.
public readonly struct ZoneView(GameState state, int player)
{
    public List<string> this[Zone zone] => GameState.PlayerZones.Contains(zone) ? state.Storage(player)[zone]
        : GameState.AreaZones.Contains(zone) ? state.AreaStorage(state.Players[player].Area)[zone] : state.StoredZones[zone];
}
// A game area of its own (M1.5, Kang's stage 3): its main scheme, villain and area zones; the encounter deck stays shared.
public sealed class GameArea
{
    public SchemeState MainScheme { get; set; } = new();
    public List<EnemyState> Villains { get; set; } = [];
    public int ActiveVillain { get; set; }
    public Dictionary<Zone, List<string>> Zones { get; set; } = GameState.AreaZones.ToDictionary(z => z, _ => new List<string>());
    // Joined to another game area: empty, kept so other areas keep their indexes.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Closed { get; set; }
}
public sealed class PlayerState
{
    public string Id { get; set; } = "";
    public string IdentityId { get; set; } = "";
    public Form Form { get; set; }
    public int Health { get; set; }
    public int MaxHealth { get; set; }
    // The hit points this identity started the game with (Fighting Fit, Dauntless: "starting hit points"); 0 in older saves,
    // where the maximum stands in.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int StartingHealth { get; set; }
    public Statuses Status { get; set; } = new();
    public bool Eliminated { get; set; }
    // This player's identity and deck (M1): the setup's own for the first player, each extra seat's for the others.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Identity { get; set; }
    // A second or later player's own zones (GameState.PlayerZones); the first player's are GameState.StoredZones.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Dictionary<Zone, List<string>>? Zones { get; set; }
    // The game area of their own this player is in (M1.5: index into GameState.Areas); null: the central one.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Area { get; set; }
    // A progressing identity's current version (Ironheart: 0 for Version 1); its identity card keeps everything on it.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Version { get; set; }
}
// One villain. Key names the scenario's villain; Order is its activation order; Pile names its own
// encounter deck (null: the shared encounter deck). A defeated villain stays listed, out of play.
public sealed class EnemyState
{
    public string Key { get; set; } = ScenarioVillain.SingleKey;
    public int Order { get; set; } = 1;
    public string? Pile { get; set; }
    public bool Defeated { get; set; }
    public string CardId { get; set; } = "";
    public int Stage { get; set; } = 1;
    public int Health { get; set; }
    public int MaxHealth { get; set; }
    public Statuses Status { get; set; } = new();
}
public sealed class SchemeState
{
    public string CardId { get; set; } = "";
    public int Threat { get; set; }
    public int Limit { get; set; }
}
public sealed class RandomState
{
    public uint State { get; set; }
    public int[]? Tape { get; set; }
    public int Position { get; set; }
}
public sealed record ResponseRotation(string NextPlayerId, List<string> Passed);
public sealed record Effect(EffectKind Kind, string SourceId, string? TargetId = null, int Amount = 0, TimingWindow Window = TimingWindow.Resolution, string? Detail = null, bool Optional = false, List<string>? Cards = null, InterruptWindow? Resume = null, Activation? Suspended = null, List<TriggerOffer>? Offers = null, List<string>? Symbols = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? SelectedEncounter { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public DamageSpec? Damage { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ResponseRotation? Rotation { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool AttackChecked { get; init; }
}
public sealed record TriggerOffer(string SourceId, string Prompt, string Value, string Label, List<Effect> Effects)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? PlayerId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public OfferedAbility? Presentation { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Zone? PersonalZone { get; init; }
}
public sealed record DecisionOption(string Id, string Label, string Value, List<Effect>? Effects = null);
// MaxSelections > 1: answered with comma-separated option ids; the chosen options' effects run in
// order, then an EffectKind.Chosen effect (Amount = number chosen) goes to the source card's script.
public sealed record PendingDecision(string Id, string OwnerId, string SourceId, string Prompt, TimingWindow Window, EffectKind Continuation, List<DecisionOption> Options, bool AllowPass = false, OfferedAbility? Offered = null, int MinSelections = 1, int MaxSelections = 1, int? IndirectAmount = null);
// An optional triggered ability of a card in play or the identity, offered as use/pass.
public sealed record OfferedAbility(string Description, string AbilityText, string TriggerText, string? TriggerSourceId);
// Required: for paid abilities, the resource symbol every paid resource must have (wild also counts).
public sealed record PendingPayment(string Id, string OwnerId, string CardId, int Cost, string? TargetId = null, bool Ability = false, string? Required = null, bool Variable = false, string? RecruitSource = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool FromDeckTop { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool ByEffect { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? PlaySourceId { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool ToMission { get; init; }
}
// "Would" windows (before the event resolves) and "after" windows (responses once it has).
public enum WindowKind { AttackDamage, VillainScheme, ThreatPlacement, Treachery, HeroAttackResolved, AllyAttackResolved, FormChanged, CharacterDamage, MinionEntered, EncounterReveal, HeroDefended, CharacterDefeat, HeroDefending, EventPlaying, EventPlayed, BoostRevealed, AttackInitiated, BasicPower, PreparationResolved, Surge, EnemyAttackResolved, AllyPlayed, BoostCounted, SchemeCleared, AllyAttacking, HeroThwartResolved, MinionEngaging, BoostTurning, EnemyActivating, BasicPowerUsed, AbilityAttack, AllyThwarting, MinionBoostRevealed, MinionWouldEngage }
// One option offered in the current window: a card in hand (paid when used) or an ability of
// the identity or a card in play.
public sealed record WindowOption(string CardId, bool FromHand, int Cost, string? Required = null);
public sealed class InterruptWindow
{
    // Distinct resources actually spent, before wild substitution or cost multipliers.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? PaidTypes { get; set; }
    public string Id { get; set; } = "";
    public WindowKind Kind { get; set; }
    public string SourceId { get; set; } = "";
    public string TargetId { get; set; } = "";
    public int Amount { get; set; }
    // The live game opens one more zero-threat placement window after the phase-start threat (VAL-006); the rules do
    // not (placing no threat is not placing threat), so none opens since Q1. Kept so older saves load.
    public bool AllowZeroThreat { get; set; }
    public bool OfferZeroContinuation { get; set; }
    public bool Cancelled { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Overkill { get; set; }
    // A basic attack that gains piercing (Knife Leap).
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Ranged { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Piercing { get; set; }
    // After windows: what happened ("basic"/"event" attack, new form) and whether the attack defeated its target.
    public string? Detail { get; set; }
    public bool Defeated { get; set; }
    public List<string> UsedCards { get; set; } = [];
    public List<Effect> After { get; set; } = [];
    public List<TriggerOffer> Offers { get; set; } = [];
    // Local multiplayer (M1.3): the player the window opened for, once another player is asked (play returns to them
    // when it closes), and the players who have passed since the last ability used.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Home { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<int>? Passed { get; set; }
}
public sealed record DomainEvent(long Sequence, string Kind, string Message, string? SourceId = null, string? TargetId = null, int Amount = 0);
public sealed record Command(CommandKind Kind, string PlayerId, string? SourceId = null, string? TargetId = null,
    List<string>? CardIds = null, string? DecisionId = null, string? ChoiceId = null, long? ExpectedRevision = null, List<string>? ResourceAbilityIds = null, int? AbilityIndex = null);
public sealed record CommandEntry(long Revision, Command Command, int RandomPosition);
public sealed record LegalAction(CommandKind Kind, string? SourceId = null, List<string>? Targets = null, string? Description = null, int? AbilityIndex = null);
public sealed record EvidenceState(List<string> Sealed, List<string> Remaining, List<string> RuledOut)
{
    public string? MoleName { get; set; }
}

public sealed class GameState
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public EvidenceState? Evidence { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public MissionState? Mission { get; set; }
    // A reference to the existing undo frame on a session read, never nested in a save.
    [JsonIgnore] public string? PreviousCheckpoint { get; internal set; }
    [System.Text.Json.Serialization.JsonIgnore] public IReadOnlyList<UndoStep> UndoHistory { get; internal set; } = [];
    [System.Text.Json.Serialization.JsonIgnore] public string? UndoDescription => UndoHistory.FirstOrDefault()?.Description;
    // The enemy a hero attack is aimed at while its ATK is read (Dragonfang: "+2 ATK instead while attacking the enemy with
    // Death-Glow attached"); set only for that synchronous read.
    [System.Text.Json.Serialization.JsonIgnore] public string? AttackingTarget { get; set; }
    // A card being played from outside its player's hand (The Bifrost's ally: not "played from your hand", FFG ruling, July
    // 6, 2022); set only while it is put into play.
    [System.Text.Json.Serialization.JsonIgnore] public bool PlayingOutsideHand { get; set; }
    public int SchemaVersion { get; set; } = GameEngine.SchemaVersion;
    public int RulesVersion { get; set; } = GameEngine.RulesVersion;
    public GameSetup Setup { get; set; } = GameSetup.Default;
    public string GameId { get; set; } = "";
    public uint Seed { get; set; }
    public long NextId { get; set; }
    public long Revision { get; set; }
    public int Turn { get; set; } = 1;
    public int Round { get; set; } = 1;
    public Phase Phase { get; set; }
    // Players in player order, and the villains (R7). FirstPlayer holds the first player token;
    // CurrentPlayer is the player acting now; ActiveVillain holds the active villain counter.
    public List<PlayerState> Players { get; set; } = [new()];
    public int FirstPlayer { get; set; }
    // Snapshot the turn-order change at phase start. Playing or losing its source mid-phase cannot give a second turn.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? PrioritySeat { get; set; }
    public int CurrentPlayer { get; set; }
    // The villains, active villain counter and main scheme: the central game area's (stored), or, while the player acting
    // now is in a game area of their own (M1.5: Kang's stage 3), that area's.
    [JsonPropertyName("Villains")] public List<EnemyState> StoredVillains { get; set; } = [new()];
    [JsonPropertyName("ActiveVillain")] public int StoredActiveVillain { get; set; }
    [JsonIgnore] public List<EnemyState> Villains { get => Area is { } a ? a.Villains : StoredVillains; set { if (Area is { } a) a.Villains = value; else StoredVillains = value; } }
    [JsonIgnore] public int ActiveVillain { get => Area is { } a ? a.ActiveVillain : StoredActiveVillain; set { if (Area is { } a) a.ActiveVillain = value; else StoredActiveVillain = value; } }
    [JsonIgnore] public PlayerState Player => Players[CurrentPlayer];
    // While another player's cards are read for an event or window (M1.3): the player it concerns. Not saved.
    [JsonIgnore] public int? Concerned { get; set; }
    // Players to return to after another player's queued part resolves (EffectKind.SetPlayer "perspective" begins one,
    // "perspective-end" returns to the last): play returns to whoever was acting when the part began.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<int>? Perspectives { get; set; }
    [JsonIgnore] public EnemyState Villain => Villains[ActiveVillain];
    [JsonPropertyName("MainScheme")] public SchemeState StoredMainScheme { get; set; } = new();
    [JsonIgnore] public SchemeState MainScheme { get => Area is { } a ? a.MainScheme : StoredMainScheme; set { if (Area is { } a) a.MainScheme = value; else StoredMainScheme = value; } }
    // Tower Defense (C10.2): a second main scheme in play at once. MainScheme is the one the Focused Defense attachment is
    // on ("the main scheme" for players' constant effects); the two swap as it moves.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SchemeState? OtherMainScheme { get; set; }
    // Venom Goblin (C12.5): the main schemes without the glider counter. MainScheme is the one with it, the main scheme
    // encounter cards refer to; moving the glider swaps it with one of these.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<SchemeState>? GliderlessMainSchemes { get; set; }
    public Dictionary<string, CardInstance> Cards { get; set; } = [];
    // Zone lists. A player zone (PlayerZones) belongs to one player: the first player's are stored here, as before local
    // multiplayer (M1), and each other player's in their PlayerState.Zones; the other zones are shared. Zones is the view
    // of the player acting now (CurrentPlayer), so "your hand" is s.Zones[Zone.Hand].
    [JsonPropertyName("Zones")] public Dictionary<Zone, List<string>> StoredZones { get; set; } = [];
    [JsonIgnore] public ZoneView Zones => new(this, CurrentPlayer);
    public static readonly IReadOnlySet<Zone> PlayerZones = new HashSet<Zone> { Zone.Identity, Zone.PlayerDeck, Zone.Hand, Zone.PlayerDiscard, Zone.Allies, Zone.Upgrades, Zone.Supports, Zone.InvocationDeck, Zone.InvocationDiscard, Zone.WeatherDeck };
    // Zones a game area of its own holds (M1.5): its villain, main scheme, side schemes, minions and attachments. Environments
    // are in every player's game area while the players are split (RR v1.8 FAQ, The Once and Future Kang; Q3.3 E14).
    public static readonly IReadOnlySet<Zone> AreaZones = new HashSet<Zone> { Zone.Villain, Zone.MainScheme, Zone.SideSchemes, Zone.Minions, Zone.Attachments };
    // Separate game areas (M1.5, Kang's stage 3): null until created. A player in none is in the central game area.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<GameArea>? Areas { get; set; }
    [JsonIgnore] public GameArea? Area => AreaOf(CurrentPlayer);
    public GameArea? AreaOf(int player) => Areas is { } areas && Players[player].Area is { } index ? areas[index] : null;
    internal Dictionary<Zone, List<string>> AreaStorage(int? area) => area is { } index && Areas is { } areas ? areas[index].Zones : StoredZones;
    // A player's view of the zones (index into Players).
    public ZoneView ZonesOf(int player) => new(this, player);
    internal Dictionary<Zone, List<string>> Storage(int player) => player == 0 ? StoredZones : Players[player].Zones ??= PlayerZones.ToDictionary(z => z, _ => new List<string>());
    // Every zone list: the shared and first player's, then each other player's own, then each game area's.
    public IEnumerable<(Zone Zone, List<string> Ids)> AllZoneLists() =>
        StoredZones.Select(p => (p.Key, p.Value)).Concat(Players.Skip(1).SelectMany((p, i) => Storage(i + 1).Select(z => (z.Key, z.Value))))
            .Concat((Areas ?? []).SelectMany(a => a.Zones.Select(z => (z.Key, z.Value))));
    public Dictionary<string, int> TurnUses { get; set; } = [];
    public Dictionary<string, int> RoundUses { get; set; } = [];
    public Dictionary<string, int> Counters { get; set; } = [];
    public RandomState Random { get; set; } = new();
    public List<string> EncounterReveals { get; set; } = [];
    public List<Effect> Queue { get; set; } = [];
    public PendingDecision? Decision { get; set; }
    public PendingPayment? Payment { get; set; }
    public InterruptWindow? Window { get; set; }
    public string? BoundaryReason { get; set; }
    public string Result { get; set; } = "InProgress";
    public Activation? Activation { get; set; }
    public Acknowledgment? Acknowledgment { get; set; }
    public List<LastingEffect> LastingEffects { get; set; } = [];
    public List<DomainEvent> Events { get; set; } = [];
    // Statistics the event log does not hold (G4 History): minions, side schemes and allies defeated, attacks
    // defended and undefended. Absent until the first is counted.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Dictionary<string, int>? Stats { get; set; }
    public List<CommandEntry> Commands { get; set; } = [];
}
public sealed class RuleViolation(string message) : Exception(message);
public sealed record Transition(bool Accepted, GameState State, string? Error);

public sealed class Activation
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? RedirectDamageTo { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? ThwartIfUndamaged { get; set; }
    public string Id { get; set; } = "";
    public string EnemyId { get; set; } = "";
    public string? EncounterCardId { get; set; }
    public bool Attack { get; set; }
    public string TargetId { get; set; } = "";
    public string? DefenderId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? DefenseSource { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<Effect>? UndamagedResponses { get; set; }
    public bool DefenderSelected { get; set; }
    public bool AwaitingDefender { get; set; }
    // The attacked player, while another player's hero or ally defends (M1.3): the attack resolves as the defender's
    // player, then play returns.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? Home { get; set; }
    public bool BoostDealt { get; set; }
    public bool SkipBaseBoost { get; set; }
    public int Amount { get; set; }
    public int Defense { get; set; }
    public int DefenseBonus { get; set; }
    public int DamageDealt { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? IdentityDamageDealt { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? IdentityDamageLimit { get; set; }
    // A card directed this attack at an ally, so it is not an attack against the player (Clash of the Titans).
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? AttackedAllyId { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? SchemeReplacement { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool AtAlly { get; set; }
    // Boost icons each boost card turned faceup during this activation gets (Biting Retort: +1).
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ExtraBoostIcons { get; set; }
    // The attack's damage is being dealt as indirect damage (Starshark, Sandman): the characters it damages count in Damaged.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Indirect { get; set; }
    // "The attack gains piercing / ranged" for this attack only (C6.1 Laser Rifle, Hydra Sidearm);
    // an enemy with the keyword (granted or printed) gives every attack it (GameEngine.Piercing/Ranged).
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Piercing { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Ranged { get; set; }
    // No boost cards at all, not even from other abilities (Hydra Jet-Trooper's boost attack).
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool NoBoostCards { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool IgnoreBoostEffects { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int RetaliateBonus { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool OnlyTargetDefends { get; set; }
    // "Prevent all damage from this attack" (Mockingbird).
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool PreventAll { get; set; }
    // "Cancel that attack" (Grasping Tendrils): it ends after its initiation interrupts.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Cancelled { get; set; }
    // Delayed effects that run after this activation, before its retaliate and responses.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<Effect>? Delayed { get; set; }
    public int ThreatPlaced { get; set; }
    public int DynamicAttackBonus { get; set; }
    public bool Overkill { get; set; }
    public bool StunDamaged { get; set; }
    // "If this activation deals damage to a character, stun that character" (Sweeping Swoop, the Frost Giants): damage dealt,
    // so a tough status card or a prevention does not stop it (Q3.4 b; StunDamaged is "damaged", damage taken).
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool StunDealt { get; set; }
    // Damage the attack dealt, as it was dealt (after defense, before tough or prevention), and to whom (RR Damage; FFG
    // rulings March 6 and August 26, 2026). DamageDealt and Damaged count the damage taken.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int AmountDealt { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<string>? DealtTo { get; set; }
    // Desperate Defense: ready the hero after this attack if it dealt the hero no damage.
    public bool ReadyIfUndamaged { get; set; }
    // Never Back Down: stun the attacker after this attack if it dealt the hero no damage.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool StunIfUndamaged { get; set; }
    public List<string> ChargeIds { get; set; } = [];
    public List<string> BoostIds { get; set; } = [];
    // Effects to resolve after this activation ("that villain attacks you after this attack").
    public List<Effect> Then { get; set; } = [];
    // Characters this attack dealt damage to (for "if this activation deals damage" effects).
    public List<string> Damaged { get; set; } = [];
}
public sealed record Acknowledgment(string Id, string Kind, string Message, List<string> Cards);

// Printed values that constant abilities, attachments and lasting effects can modify.
public enum Stat { Attack, Thwart, Defense, Recovery, Scheme, HandSize, HitPoints, AllyLimit, EscalationThreat, AttackConsequence, ThwartConsequence }
// Ability: a lasting ability its source's script reads while it lasts (Schadenfreude: "until the end of the turn, each time…").
public enum LastingKind { CostReduction, StatModifier, Trait, BlankText, Ability, IgnoreAllyConsequence, AttackDamage }
// NextPaidCard effects end when a card is paid for; other effects expire at their turn or phase boundary.
// UntilUsed: kept until a matching card consumes it (ConsumeOnPlay; Physical Toll).
public enum Expiry { NextPaidCard, EndOfTurn, EndOfPhase, EndOfRound, UntilUsed }
// Trait: TargetId gains the trait (Rocket Boots: Aerial until the end of the phase).
public sealed record LastingEffect(LastingKind Kind, string SourceId, int Amount, Expiry Until, string? TargetId = null, Stat? Stat = null, bool FriendlyCharacters = false, string? Trait = null, string? CardType = null, bool ConsumeOnPlay = false)
{
    // The chosen player (M1.4: Helicarrier's discount, Lead from the Front's characters); else the source's.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Player { get; init; }
}
