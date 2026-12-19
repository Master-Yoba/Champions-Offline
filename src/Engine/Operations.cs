using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace MarvelChampions.Local.Engine;

public interface IRandomSource { int Next(RandomState state, int exclusiveMaximum); }
public sealed class DeterministicRandom : IRandomSource
{
    public int Next(RandomState state, int exclusiveMaximum)
    {
        if (exclusiveMaximum <= 0) throw new ArgumentOutOfRangeException(nameof(exclusiveMaximum));
        if (state.Tape is { } tape)
        {
            if (state.Position >= tape.Length) throw new RuleViolation("Random outcome tape exhausted");
            var result = tape[state.Position++];
            if (result < 0 || result >= exclusiveMaximum) throw new RuleViolation("Random outcome outside requested bounds");
            return result;
        }
        var bound = (uint)exclusiveMaximum;
        var threshold = unchecked(0u - bound) % bound;
        uint x;
        do
        {
            x = state.State == 0 ? 0x9e3779b9 : state.State;
            x ^= x << 13; x ^= x >> 17; x ^= x << 5;
            state.State = x; state.Position++;
        } while (x < threshold);
        return (int)(x % bound);
    }
}
public static class Operations
{
    public static string NextId(GameState state)
    {
        var text = state.Seed.ToString(CultureInfo.InvariantCulture) + ":" + (++state.NextId).ToString(CultureInfo.InvariantCulture);
        return new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(text)).AsSpan(0, 16)).ToString();
    }
    public static void Count(GameState s, string stat, int amount = 1) { s.Stats ??= []; s.Stats[stat] = s.Stats.GetValueOrDefault(stat) + amount; }
    public static void Emit(GameState s, string kind, string message, string? source = null, string? target = null, int amount = 0) =>
        s.Events.Add(new(s.Events.Count + 1, kind, message, source, target, amount));
    public static void Move(GameState s, string id, Zone destination)
    {
        if (!s.Cards.TryGetValue(id, out var card) || !ZoneList(s, card).Remove(id)) throw new RuleViolation("Card is not in its declared zone");
        // Mystique's Shapeshifter treacheries, discarded from a hand or deck, go to the encounter discard pile (Mutant Genesis).
        if (destination == Zone.PlayerDiscard && card.OwnerId == "encounter" && card.Zone is Zone.Hand or Zone.PlayerDeck && CardRegistry.For(card.DefinitionId).DiscardsToEncounterPile)
            destination = Zone.EncounterDiscard;
        var moved = card with { Zone = destination, PaymentExhaustions = null, AllySourceId = destination == Zone.Allies ? card.AllySourceId : null, FacedownSourceId = destination == Zone.Minions ? card.FacedownSourceId : null, MinionSourceId = destination == Zone.Minions ? card.MinionSourceId : null,
            ControllerId = destination is Zone.Allies or Zone.Upgrades or Zone.Supports ? card.ControllerId : null,
            // An area zone's card is in the game area of the player acting now (M1.5).
            Area = GameState.AreaZones.Contains(destination) ? s.Player.Area : null,
            // A minion engages, and a dealt card is dealt to, the player acting now unless already assigned; an encounter card
            // in a player zone (an obligation in play) belongs to the player acting now.
            AssignedTo = destination is Zone.Minions or Zone.DealtEncounter ? card.AssignedTo ?? s.Player.Id
                : GameState.PlayerZones.Contains(destination) && Controller(s, card) is null ? s.Player.Id : null };
        s.Cards[id] = moved;
        ZoneList(s, moved).Add(id);
    }
    // The list holding a card: a player zone's of its controller (its owner, else the player it is assigned to, else the
    // player acting now), a shared zone's otherwise.
    public static List<string> ZoneList(GameState s, CardInstance card) =>
        GameState.AreaZones.Contains(card.Zone) ? s.AreaStorage(card.Area)[card.Zone] :
        s.Storage(GameState.PlayerZones.Contains(card.Zone) ? Controller(s, card) ?? (card.AssignedTo is { } a ? PlayerIndex(s, a) : null) ?? s.CurrentPlayer : 0)[card.Zone];
    static int? Controller(GameState s, CardInstance card) => PlayerIndex(s, card.ControllerId ?? card.OwnerId);
    // The player acting now controls this card (its controller, else its owner).
    public static bool Controls(GameState s, string id) => s.Cards.TryGetValue(id, out var card) && (card.ControllerId ?? card.OwnerId) == s.Player.Id;
    public static int? PlayerIndex(GameState s, string playerId) { for (var i = 0; i < s.Players.Count; i++) if (s.Players[i].Id == playerId) return i; return null; }
    // Local multiplayer (M1.3): read or act as another player, so "you" in card scripts is that player.
    public static T AsPlayer<T>(GameState s, int player, Func<T> read)
    {
        var current = s.CurrentPlayer; s.CurrentPlayer = player;
        try { return read(); } finally { s.CurrentPlayer = current; }
    }
    public static void AsPlayer(GameState s, int player, Action act) => AsPlayer(s, player, () => { act(); return 0; });
    // Read another player's cards for an event or window that concerns the player acting now.
    public static T AsOtherPlayer<T>(GameState s, int player, Func<T> read)
    {
        var concerned = s.Concerned; s.Concerned ??= s.CurrentPlayer;
        try { return AsPlayer(s, player, read); } finally { s.Concerned = concerned; }
    }
    // Whether the event or window being read concerns "you": always for the player acting now's own cards, never
    // for another player's (text such as "when you reveal", "an attack against you").
    public static bool ConcernsYou(GameState s) => s.Concerned is not { } concerned || concerned == s.CurrentPlayer;
    // The other players still in the game, in player order after the one acting now.
    // ...in the same game area (M1.5: cards in one game area cannot affect another).
    public static IEnumerable<int> OtherPlayers(GameState s) =>
        Enumerable.Range(1, s.Players.Count - 1).Select(i => (s.CurrentPlayer + i) % s.Players.Count).Where(i => !s.Players[i].Eliminated && s.Players[i].Area == s.Player.Area);
    public static void Shuffle(GameState s, Zone zone, IRandomSource random)
    {
        var cards = s.Zones[zone];
        for (var i = cards.Count - 1; i > 0; i--) { var j = random.Next(s.Random, i + 1); (cards[i], cards[j]) = (cards[j], cards[i]); }
    }
    public static void Draw(GameState s, int count)
    {
        if (count < 0 || count > s.Zones[Zone.PlayerDeck].Count) throw new RuleViolation("Deck recycling requires the later encounter-phase implementation");
        for (var i = 0; i < count; i++) Move(s, s.Zones[Zone.PlayerDeck][0], Zone.Hand);
        Emit(s, "Draw", $"Drew {count} card(s).", amount: count);
    }
    public static void Exhaust(GameState s, string id)
    {
        if (!s.Cards[id].Ready) throw new RuleViolation("Card is exhausted");
        s.Cards[id].Ready = false;
    }
    // byRules: the ready step at the end of the player phase, not a card's effect (Unnatural Storm blocks only effects).
    // A card in the player's own area can block it too (Weight of the World: Supernova Helmet cannot ready).
    public static bool CanReady(GameState s,string id,bool byRules=false) => !s.Zones[Zone.Attachments].Any(a=>s.Cards[a].AttachedTo==id&&CardRegistry.For(s.Cards[a].DefinitionId).PreventsReady||CardRegistry.For(s.Cards[a].DefinitionId).BlocksReadying(s,a,id))
        && !s.Zones[Zone.Supports].Any(c=>CardRegistry.For(s.Cards[c].DefinitionId).BlocksReadying(s,c,id))
        && !s.Zones[Zone.SideSchemes].Any(c=>CardRegistry.For(s.Cards[c].DefinitionId).BlocksReadying(s,c,id))
        && !(id==s.Player.IdentityId&&GameEngine.ReadyLocked(s))
        && (byRules||!s.Zones[Zone.SideSchemes].Any(c=>CardRegistry.For(s.Cards[c].DefinitionId).BlocksReadyByEffects(s,id)));
    // What blocks an identity's change of form: an attachment that stops both (All Tied Up) or the ready lock, as
    // before Restrained, which stops only readying.
    public static bool FormChangeBlocked(GameState s,string id) => s.Zones[Zone.Attachments].Any(a=>s.Cards[a].AttachedTo==id&&CardRegistry.For(s.Cards[a].DefinitionId).PreventsReadyAndFormChange)
        || id==s.Player.IdentityId&&s.Player.Form==Form.AlterEgo&&s.Zones[Zone.Supports].Any(c=>GameEngine.Script(s,c).BlocksHeroChange)
        || id==s.Player.IdentityId&&GameEngine.ReadyLocked(s)
        || id==s.Player.IdentityId&&s.Player.Form==Form.Hero&&s.Zones[Zone.Attachments].Any(a=>s.Cards[a].AttachedTo==id&&CardRegistry.For(s.Cards[a].DefinitionId).BlocksAlterEgoChange(s,a));
    public static void Ready(GameState s, string id, bool byRules = false)
    {
        if(!CanReady(s,id,byRules))return;
        // "When attached character would ready, discard this card instead" (Frozen in Time).
        if(!s.Cards[id].Ready&&s.Zones[Zone.Attachments].FirstOrDefault(a=>s.Cards[a].AttachedTo==id&&CardRegistry.For(s.Cards[a].DefinitionId).DiscardedInsteadOfReady) is {} instead)
        { s.Cards[instead].AttachedTo=null; Move(s,instead,Zone.EncounterDiscard); Emit(s,"ForcedInterrupt","An attachment is discarded instead of the character readying.",instead); return; }
        var readied = !s.Cards[id].Ready;
        // An additional cost to ready (Mister Fear): the card stays exhausted, marked, and its player is asked to pay
        // (GameEngine.AskReadyCosts) before anything else resolves.
        if (readied && !s.Cards[id].Counters.ContainsKey(ReadyCostPaid) && ReadyCost(s, id) is not null) { s.Cards[id].Counters[ReadyCostOwed] = 1; return; }
        s.Cards[id].Counters.Remove(ReadyCostPaid);
        s.Cards[id].Ready = true;
        // "After you ready your hero, ready this card" (Friction Resistance).
        if (readied && id == s.Player.IdentityId && s.Player.Form == Form.Hero)
            foreach (var upgrade in s.Zones[Zone.Upgrades].Where(u => !s.Cards[u].Ready && Controls(s, u) && CardRegistry.For(s.Cards[u].DefinitionId).ReadiesWithHero).ToArray())
            { s.Cards[upgrade].Ready = true; Emit(s, "Response", "Readied with your hero.", upgrade); }
    }
    public const string ReadyCostOwed = "internal:ready-cost", ReadyCostPaid = "internal:ready-cost-paid";
    // The enemy whose additional cost applies to readying this card, if any: one engaged with its player that names a symbol.
    public static string? ReadyCost(GameState s, string id) =>
        s.Zones[Zone.SideSchemes].FirstOrDefault(c=>CardRegistry.For(s.Cards[c].DefinitionId).ReadyCostSymbol(s,c,id)!=null) ??
        s.Zones[Zone.Minions].FirstOrDefault(m => (s.Cards[m].AssignedTo ?? s.Players[s.FirstPlayer].Id) == (s.Cards[id].ControllerId ?? s.Cards[id].OwnerId) && CardRegistry.For(s.Cards[m].DefinitionId).ReadyCostSymbol(s, m, id) is not null);
    public static int Damage(EnemyState enemy, int amount)
    {
        if (amount < 0) throw new RuleViolation("Negative damage");
        if (amount == 0) return 0;
        if (enemy.Status.Tough > 0) { enemy.Status.Tough--; return 0; }
        var dealt = Math.Min(enemy.Health, amount); enemy.Health -= dealt; return dealt;
    }
    public static int RemoveThreat(SchemeState scheme, int amount)
    {
        if (amount < 0) throw new RuleViolation("Negative threat removal");
        var removed = Math.Min(scheme.Threat, amount); scheme.Threat -= removed; return removed;
    }
    public static void PlaceThreat(SchemeState scheme, int amount)
    {
        if (amount < 0) throw new RuleViolation("Negative threat placement");
        scheme.Threat = checked(scheme.Threat + amount);
    }
    public static void UseLimit(Dictionary<string, int> limits, string key, int maximum = 1)
    {
        var uses = limits.GetValueOrDefault(key);
        if (uses >= maximum) throw new RuleViolation("Usage limit reached");
        limits[key] = uses + 1;
    }
    public static void StartTurnLimits(GameState s) => s.TurnUses.Clear();
    public static void StartRoundLimits(GameState s) => s.RoundUses.Clear();
}
