using MarvelChampions.Local.Engine.Content.GreenGoblin;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MadTitansShadow;

// Scenario #5 of The Mad Titan's Shadow (rulebook pp. 24–25): five stage-I Lokis, all set aside, one revealed at random at
// setup (scenarios.json names 21160 as the villain stage and sets the others aside; 1A then picks among all five). A
// defeated Loki goes to the victory display (Victory 1) and a random set-aside one enters with every attachment, status card
// and counter moved over, at full hit points. "Swap Loki with a random set-aside Loki" replaces the card in play without it
// leaving or entering play: the same moves, his damage kept, and the swapped-out Loki set aside. The players win when the
// Lokis in the victory display reach the victory condition: the rulebook's suggestion, 2 in Standard and 3 in Expert. A
// stalwart Loki loses his stun and confused cards (the rulebook clarification: the state check does it).
internal static class LokiScenario
{
    public static readonly string[] Versions = ["21160", "21161", "21162", "21163", "21164"];
    public static bool IsLoki(GameState s, string id) => Versions.Contains(s.Cards[id].DefinitionId);
    public static List<string> SetAside(GameState s) => s.Zones[Zone.SetAside].Where(c => IsLoki(s, c)).ToList();
    public static int Defeated(GameState s) => s.Zones[Zone.VictoryDisplay].Count(c => IsLoki(s, c));
    public static int VictoryCondition(GameState s) => s.Setup.Difficulty == "expert" ? 3 : 2;
    // Replace the Loki in play by `next` (a random set-aside Loki when null). The old card goes to `destination`.
    public static string? Replace(GameEngine e, GameState s, Zone destination, bool keepDamage, string? next = null)
    {
        var pool = SetAside(s);
        if (next is null) { if (pool.Count == 0) return null; next = pool[e.Rng.Next(s.Random, pool.Count)]; }
        var villain = s.Villain; var old = villain.CardId; var damage = villain.MaxHealth - villain.Health;
        Move(s, next, Zone.Villain);
        foreach (var counter in s.Cards[old].Counters) s.Cards[next].Counters[counter.Key] = counter.Value;
        s.Cards[old].Counters.Clear();
        foreach (var card in s.Cards.Values.Where(c => c.AttachedTo == old)) card.AttachedTo = next;
        Move(s, old, destination);
        villain.CardId = next; villain.MaxHealth = e.VillainHitPoints(s, next);
        villain.Health = keepDamage ? Math.Max(1, villain.MaxHealth - damage) : villain.MaxHealth;
        if (s.Activation is { } a && a.EnemyId == old) a.EnemyId = next;
        for (var i = 0; i < s.Queue.Count; i++)
        {
            var effect = s.Queue[i];
            s.Queue[i] = effect with { SourceId = effect.SourceId == old && effect.Kind != EffectKind.Chosen ? next : effect.SourceId, TargetId = effect.TargetId == old ? next : effect.TargetId };
        }
        return next;
    }
    public static void Swap(GameEngine e, GameState s, string source)
    {
        if (Replace(e, s, Zone.SetAside, keepDamage: true) is not { } next) { Emit(s, "Swap", "No set-aside Loki is left to swap with.", source); return; }
        Emit(s, "Swap", "Loki is swapped with a random set-aside Loki.", source, next);
        // Loki's Cape: Forced Response after Loki is swapped with a set-aside Loki villain, give him a tough status card.
        if (s.Zones[Zone.Attachments].Any(c => s.Cards[c].AttachedTo == next && s.Cards[c].DefinitionId == LokisCape.Code) && e.EnemyStatus(s, next).Tough == 0)
        { e.EnemyStatus(s, next).Tough = 1; Emit(s, "Status", "Loki's Cape: Loki gains a tough status card.", next); }
    }
}
// Every Loki. Victory 1. When Defeated: discard cards from the top of the encounter deck until a side scheme is discarded;
// reveal it. All Hail King Loki's Forced Interrupt (resolved here): when Loki is defeated, advance to a random set-aside Loki.
internal class LokiVillain : CardScript
{
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id)
    {
        // Jormungand (the campaign's Open the Dungeons, flipped): Forced Interrupt: when Loki is defeated, remove this card from the game.
        foreach (var serpent in s.Zones[Zone.Attachments].Where(c => s.Cards[c].AttachedTo == id && s.Cards[c].DefinitionId == MadTitanCampaign.Jormungand).ToList())
        { Move(s, serpent, Zone.Removed); s.Cards[serpent].AttachedTo = null; Emit(s, "Remove", "Jormungand is removed from the game.", serpent); }
        // The last Loki the victory condition needs: an ordinary defeat of the last villain stage, and the players win.
        if (LokiScenario.Defeated(s) + 1 >= LokiScenario.VictoryCondition(s) || LokiScenario.Replace(e, s, Zone.VictoryDisplay, keepDamage: false) is not { } next) return false;
        Emit(s, "Victory", "Loki is defeated and goes to the victory display.", id);
        Emit(s, "VillainStage", $"Another Loki enters play with {s.Villain.Health} health.", next);
        if (e.DiscardUntil(s, d => d.Type == "side_scheme") is { } scheme) e.Prepend(s, new Effect(EffectKind.RevealCard, scheme));
        return true;
    }
}
// Loki cannot take damage while a side scheme is in play.
[Card("21160")]
internal sealed class LokiUntouchable : LokiVillain
{
    public override bool BlocksDamageTo(GameEngine e, GameState s, string id, string target) => target == id && s.Zones[Zone.Villain].Contains(id) && s.Zones[Zone.SideSchemes].Count > 0;
}
// Retaliate 1 (21161); Stalwart (21162, 21163): keywords.
[Card("21161", "21162", "21163")] internal sealed class LokiPrinted : LokiVillain;
// [star] Loki's attacks gain piercing.
[Card("21164")]
internal sealed class LokiPiercing : LokiVillain
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Piercing && source == target ? 1 : 0;
}
// All Hail King Loki 1A. Setup: set each Loki aside (data), put War in Asgard into play, shuffle the encounter deck, reveal 1
// set-aside Loki at random (the five are the pool: the one game setup put in play is among them), and reveal the top card of
// the Infinity Stone deck (the Gauntlet was attached as setup began, so it moves with Loki).
[Card("21165a")]
internal sealed class AllHailKingLokiSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == WarInAsgard.Code) is { } war) e.PutSideSchemeIntoPlay(s, war);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        var pool = LokiScenario.SetAside(s).Prepend(s.Villain.CardId).ToList();
        var pick = pool[e.Rng.Next(s.Random, pool.Count)];
        if (pick != s.Villain.CardId) LokiScenario.Replace(e, s, Zone.SetAside, keepDamage: false, pick);
        Emit(s, "VillainStage", "A random Loki is revealed.", s.Villain.CardId);
        InfinityStones.PutTopIntoPlay(e, s, id);
    }
}
// All Hail King Loki 1B. The players win when the Lokis in the victory display reach the victory condition; completing it loses.
[Card("21165b")]
internal sealed class AllHailKingLoki : CardScript
{
    public override string? WinCondition(GameEngine e, GameState s, string id) =>
        LokiScenario.Defeated(s) >= LokiScenario.VictoryCondition(s) ? $"{LokiScenario.Defeated(s)} Lokis are in the victory display. The players win." : null;
}
// The four side schemes. Hinder 1 per player. When Defeated: reveal the top card of the Infinity Stone deck; swap Loki with a
// random set-aside Loki.
internal class LokiSideScheme : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { InfinityStones.PutTopIntoPlay(e, s, id); LokiScenario.Swap(e, s, id); });
    }
}
[Card("21166", "21168", "21169")] internal sealed class LokiSchemes : LokiSideScheme;
[Card(Code)] internal sealed class WarInAsgard : LokiSideScheme { public const string Code = "21167"; }
// Loki's Staff (+1 ATK) and Loki's Crown (+1 SCH). Attach to Loki. Hero Response: after you make a basic attack against Loki,
// spend the symbols → discard this card. [star] Boost: attach this card to Loki.
internal abstract class LokiRegalia : BasicAttackDiscard
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.AttachEncounterCard(s, id, s.Villain.CardId);
}
[Card("21170")] internal sealed class LokisStaff : LokiRegalia { protected override string Symbols => "Energy,Physical"; }
[Card("21171")] internal sealed class LokisCrown : LokiRegalia { protected override string Symbols => "Mental,Physical"; }
// Loki's Cape. Forced Response: after Loki is swapped, give him a tough status card (LokiScenario.Swap). Hero Response: spend
// [energy][mental] → discard this card.
[Card(Code)]
internal sealed class LokisCape : BasicAttackDiscard
{
    public const string Code = "21172";
    protected override string Symbols => "Energy,Mental";
}
// Master of Illusions. Attach to Loki. Forced Interrupt: when Loki would take damage from an attack, discard the top card of
// the encounter deck; if it is a treachery, prevent all damage from this attack and discard this card. (The top card is
// known as the interrupt triggers; an empty deck is reset first by the discard and counts as no treachery.)
[Card("21173")]
internal sealed class MasterOfIllusions : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.DamageWouldBeDealt || !ev.Attack || ev.Amount <= 0 || !s.Zones[Zone.Attachments].Contains(id) || ev.TargetId != s.Cards[id].AttachedTo) yield break;
        var top = GameEngine.EncounterPile(s, Zone.EncounterDeck, s.Villain.Pile).FirstOrDefault();
        var treachery = top is not null && e.Definition(s, top).Type == "treachery";
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: treachery, Resolve: () =>
        {
            var discarded = e.DiscardEncounterCards(s, 1);
            Emit(s, "Discard", "Master of Illusions discards " + string.Join(", ", discarded.Select(c => e.Definition(s, c).Name)) + ".", id);
            if (!treachery) return;
            Emit(s, "Prevent", "Master of Illusions: a treachery — all damage from this attack is prevented.", id);
            e.Discard(s, id);
        });
    }
}
// Devious Sorcery. When Revealed: you are stunned; if you were already stunned, place 2 threat on the main scheme (alter-ego)
// or take 2 damage (hero).
[Card("21174")]
internal sealed class DeviousSorcery : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Stunned == 0) { s.Player.Status.Stunned = 1; Emit(s, "Status", "Devious Sorcery: you are stunned.", id); return; }
        e.Prepend(s, s.Player.Form == Form.Hero ? new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2) : new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
    }
}
// Infinite Mischief. When Revealed: shuffle the Infinity Stone discard pile into the Infinity Stone deck and reveal the top
// card. [star] Boost: discard the top card of the Infinity Stone deck and apply its boost icons as a boost card ("I Am
// Inevitable").
[Card("21175")]
internal sealed class InfiniteMischief : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) { InfinityStones.ShuffleDiscardIntoDeck(e, s); InfinityStones.PutTopIntoPlay(e, s, id); }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (InfinityStones.DiscardTop(e, s, id) is { } stone) a.BoostIds.Add(stone); }
}
// The Trickster. When Revealed: swap Loki with a random set-aside Loki; Loki activates against you. [star] Boost: give Loki an
// additional boost card and a tough status card.
[Card("21176")]
internal sealed class TheTrickster : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        LokiScenario.Swap(e, s, id);
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: s.Player.Form == Form.Hero ? "attack" : "scheme"));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (!GameEngine.IsVillain(s, a.EnemyId)) return;
        e.GiveBoostCard(s, a);
        if (e.EnemyStatus(s, a.EnemyId).Tough == 0) { e.EnemyStatus(s, a.EnemyId).Tough = 1; Emit(s, "Status", "The Trickster: Loki gains a tough status card.", id); }
    }
}

// The Enchantress modular set (its three cards are reprinted in the Valkyrie nemesis set, MC25).
// Enchantress. When Revealed: search the encounter deck, discard pile and set-aside area for a Seduced and attach it to your
// identity. Shuffle.
[Card("21177", "25029")]
internal sealed class Enchantress : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        var seduced = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.SetAside])
            .FirstOrDefault(c => Seduced.Codes.Contains(s.Cards[c].DefinitionId));
        if (seduced is not null) e.AttachEncounterCard(s, seduced, s.Player.IdentityId);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Beguiled. Treat attached ally as an Enthralled minion with a blank text box; its SCH is its printed THW and it takes no
// consequential damage. When Revealed: attach to the ally with the highest cost without Beguiled attached (any player's;
// the revealing player chooses among ties); it engages its controller. Otherwise this card gains surge.
[Card("21178", "25031")]
internal sealed class Beguiled : CardScript
{
    public override bool RevealsOwnHost => true;
    public override CardDefinition? MinionDefinition(CardDefinition printed) => printed with
    {
        Type = "minion", Traits = ["Enthralled"], Text = "", Scheme = printed.Thwart, Thwart = 0, Printed = null, Resources = [], Boost = 0, BoostStar = false,
        AttackConsequence = 0, ThwartConsequence = 0, Cost = 0, HealthPerHero = false
    };
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        // An ally that cannot have encounter cards attached (Odin) is not a host.
        var allies = GameEngine.AreaPlayers(s).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Allies]).Where(a => !GameEngine.Script(s, a).RefusesAttachments).ToList();
        if (allies.Count == 0) { e.Surge(s, id); Move(s, id, Zone.EncounterDiscard); Emit(s, "Attach", "Beguiled has no ally to attach to.", id); return; }
        var highest = allies.Max(a => e.Definition(s, a).Cost);
        var targets = allies.Where(a => e.Definition(s, a).Cost == highest).ToList();
        if (targets.Count == 1) { Enthrall(e, s, id, targets[0]); return; }
        e.Pause(s, id, "Beguiled: choose the ally it attaches to.", targets.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Enthrall(e, s, effect.SourceId, effect.TargetId!);
    static void Enthrall(GameEngine e, GameState s, string id, string ally)
    {
        var player = GameEngine.CharacterPlayer(s, ally);
        AsPlayer(s, player, () => Move(s, ally, Zone.Minions));
        Move(s, id, Zone.Attachments); s.Cards[id].AttachedTo = ally; s.Cards[ally].MinionSourceId = id;
        Emit(s, "Minion", e.Definition(s, ally).Name + " is Beguiled: an Enthralled minion engaged with " + e.DisplayName(s, s.Players[player].IdentityId) + ".", ally);
    }
}
// Seduced. Attach to your identity. You cannot make basic attacks or play Attack events. Alter-Ego Action: spend
// [energy][mental] → discard this card.
[Card("21179", "25032", "55015")]
internal sealed class Seduced : RemoveAttachment
{
    // The Mad Titan's Shadow card and the Valkyrie pack's reprint.
    public static readonly string[] Codes = ["21179", "25032"];
    protected override string Symbols => "Energy,Mental";
    protected override bool FormAllowed(GameState s) => s.Player.Form == Form.AlterEgo;
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Player.IdentityId;
    public override bool BlocksBasicAttack => true;
    public override bool PreventsPlaying(GameEngine e, GameState s, string id, string card) =>
        s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == s.Player.IdentityId && e.Definition(s, card).Type == "event" && e.HasTrait(s, card, "Attack");
}
