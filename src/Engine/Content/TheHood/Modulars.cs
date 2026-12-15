using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.TheHood;

// The Hood pack's modular sets for C11.3: Beasty Boys, Brothers Grimm, Crossfire's Crew and Mister Hyde. Each joins every
// scenario with a module count (content/supported.json modularSets), and The Hood's set-aside sets.
internal static class Friendly
{
    // The friendly characters in this game area, with their remaining hit points (identities as their players).
    public static List<(string Id, int Remaining)> WithRemaining(GameEngine e, GameState s) =>
        GameEngine.FriendlyCharacters(s).Select(c => (c, GameEngine.OfCharacter(s, c, () => c == s.Player.IdentityId ? s.Player.Health : e.HitPoints(s, c) - s.Cards[c].Damage))).ToList();
    public static bool InPlay(GameState s, string id) => GameEngine.FriendlyCharacters(s).Contains(id);
    // The characters you control: your identity and allies.
    public static List<string> Yours(GameState s) => s.Zones[Zone.Allies].Where(c => Controls(s, c)).Prepend(s.Player.IdentityId).ToList();
}

// --- Beasty Boys ------------------------------------------------------------------------------------------------------

// Beast Mode. Forced Interrupt: when a stunned or confused friendly character would take any amount of damage, increase
// that amount by 1.
[Card("24014")]
internal sealed class BeastMode : CardScript
{
    public override int FriendlyDamageIncrease(GameEngine e, GameState s, string id, string target) =>
        s.Zones[Zone.SideSchemes].Contains(id) && GameEngine.CharacterStatus(s, target) is { } status && (status.Stunned > 0 || status.Confused > 0) ? 1 : 0;
}
// Griffin. Quickstrike. [star] Forced Response: after Griffin attacks and damages a character, stun that character. When
// Defeated: if there is a stunned friendly character in play, shuffle Griffin into the encounter deck.
[Card("24015")]
internal sealed class Griffin : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id && ev.Amount > 0 && ev.TargetId is { } hit && Friendly.InPlay(s, hit))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { GameEngine.CharacterStatus(s, hit).Stunned = 1; Emit(s, "Status", "Griffin stuns " + e.TargetName(s, hit) + ".", id, hit); });
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id && GameEngine.FriendlyCharacters(s).Any(c => GameEngine.CharacterStatus(s, c).Stunned > 0))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (s.Cards[id].Zone != Zone.EncounterDiscard) return;
                e.ShuffleEncounterCard(s, id); Emit(s, "Shuffle", "Griffin is shuffled into the encounter deck.", id);
            });
    }
}
// Mandrill. Mandrill gains retaliate X, where X is the number of confused characters (friendly or enemy) in play. When
// Revealed: confuse each character you control.
[Card("24016")]
internal sealed class Mandrill : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword)
    {
        if (keyword != Keyword.Retaliate || source != target || !s.Zones[Zone.Minions].Contains(source)) return 0;
        var friendly = GameEngine.FriendlyCharacters(s).Count(c => GameEngine.CharacterStatus(s, c).Confused > 0);
        return friendly + e.EnemyTargets(s).Count(c => e.EnemyStatus(s, c).Confused > 0);
    }
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        foreach (var c in Friendly.Yours(s)) GameEngine.CharacterStatus(s, c).Confused = 1;
        Emit(s, "Status", "Mandrill confuses each character you control.", id);
    }
}
// Double Trouble. When Revealed: stun a character you control; confuse a character you control. [star] Boost: resolve
// this card's When Revealed ability.
[Card("24017")]
internal sealed class DoubleTrouble : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Ask(e, s, id, "stun");
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Ask(e, s, id, "stun");
    static void Ask(GameEngine e, GameState s, string id, string status) =>
        e.Pause(s, id, $"Double Trouble: {status} a character you control.", Friendly.Yours(s).Select(c => (c, e.TargetName(s, c),
            status == "stun" ? new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "stun"), new(EffectKind.Chosen, id, Detail: "ask-confuse") } : [new(EffectKind.Chosen, id, c, Detail: "confuse")])).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        switch (effect.Detail)
        {
            case "stun": GameEngine.CharacterStatus(s, effect.TargetId!).Stunned = 1; Emit(s, "Status", "Double Trouble stuns " + e.TargetName(s, effect.TargetId!) + ".", effect.SourceId); break;
            case "confuse": GameEngine.CharacterStatus(s, effect.TargetId!).Confused = 1; Emit(s, "Status", "Double Trouble confuses " + e.TargetName(s, effect.TargetId!) + ".", effect.SourceId); break;
            case "ask-confuse": Ask(e, s, effect.SourceId, "confuse"); break;
            default: base.HandleEffect(e, s, effect); break;
        }
    }
}

// --- Brothers Grimm ---------------------------------------------------------------------------------------------------

// Brothers Grimm. [star] Forced Interrupt: when Brothers Grimm activates against you, discard cards from the top of the
// encounter deck until an attachment is discarded; reveal it. [star] Boost: after this activation ends, put Brothers Grimm
// into play engaged with the first player.
[Card("24018")]
internal sealed class BrothersGrimm : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is EventKind.AttackInitiated or EventKind.SchemeInitiated && ev.SourceId == id && !ev.AtAlly && s.Zones[Zone.Minions].Contains(id))
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => { if (e.DiscardUntil(s, d => d.Type == "attachment") is { } found) e.Prepend(s, new Effect(EffectKind.RevealCard, found)); });
    }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (!asBoost || s.Cards[id].Zone != Zone.EncounterDiscard) return;
        AsPlayer(s, s.FirstPlayer, () => e.PutMinionIntoPlay(s, id));
    }
}
// The Brothers Grimm's Items. Attach to a [[Mystic]] minion; if you cannot, attach to the villain. [star] Forced Response:
// after attached enemy activates against you, discard this card → its effect, then deal yourself 1 facedown encounter card.
internal abstract class GrimmItem : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id)
    {
        var mystic = s.Zones[Zone.Minions].Where(m => e.HasTrait(s, m, "Mystic")).ToList();
        return mystic.Count > 0 ? mystic : [s.Villain.CardId];
    }
    protected abstract List<Effect> Effects(GameEngine e, GameState s, string id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is not (EventKind.EnemyAttacked or EventKind.EnemySchemed) || ev.AtAlly || !s.Zones[Zone.Attachments].Contains(id) || ev.SourceId != s.Cards[id].AttachedTo) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            e.Discard(s, id);
            e.Prepend(s, [.. Effects(e, s, id), new Effect(EffectKind.Chosen, id, Detail: "deal")]);
        });
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "deal") { e.DealEncounter(s); Emit(s, "Deal", e.Definition(s, effect.SourceId).Name + ": deal yourself a facedown encounter card.", effect.SourceId); }
        else base.HandleEffect(e, s, effect);
    }
}
// Blackbird Pellets: discard 1 card at random from your hand.
[Card("24019")]
internal sealed class BlackbirdPellets : GrimmItem
{
    protected override List<Effect> Effects(GameEngine e, GameState s, string id) => [new(EffectKind.RandomDiscard, id)];
}
// Corrosive Egg Bomb: take 3 indirect damage.
[Card("24020")]
internal sealed class CorrosiveEggBomb : GrimmItem
{
    protected override List<Effect> Effects(GameEngine e, GameState s, string id) => [new(EffectKind.IndirectDamage, id, Amount: 3)];
}
// Paralytic Stardust: stun your identity.
[Card("24021")]
internal sealed class ParalyticStardust : GrimmItem
{
    protected override List<Effect> Effects(GameEngine e, GameState s, string id) => [new(EffectKind.Chosen, id, Detail: "stun")];
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "stun") { s.Player.Status.Stunned = 1; Emit(s, "Status", "Paralytic Stardust: you are stunned.", effect.SourceId); }
        else base.HandleEffect(e, s, effect);
    }
}
// Unbreakable Thread: choose and discard 1 ally, support, or upgrade you control.
[Card("24022")]
internal sealed class UnbreakableThread : GrimmItem
{
    protected override List<Effect> Effects(GameEngine e, GameState s, string id) => [new(EffectKind.Chosen, id, Detail: "choose")];
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "choose") { base.HandleEffect(e, s, effect); return; }
        var cards = s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]).Where(c => Controls(s, c) && !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
        if (cards.Count > 0) e.Pause(s, effect.SourceId, "Unbreakable Thread: discard an ally, support or upgrade you control.", cards.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, effect.SourceId, c) })).ToList());
    }
}

// --- Crossfire's Crew -------------------------------------------------------------------------------------------------

// Out for Blood. When Revealed: deal 1 damage to the friendly character with the fewest remaining hit points (you choose
// among a tie); if that character is defeated this way, repeat this effect. [star] Boost: resolve its When Revealed.
[Card("24023")]
internal sealed class OutForBlood : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) => Strike(e, s, id);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Strike(e, s, id);
    static void Strike(GameEngine e, GameState s, string id)
    {
        var all = Friendly.WithRemaining(e, s);
        if (all.Count == 0) return;
        var fewest = all.Where(x => x.Remaining == all.Min(y => y.Remaining)).Select(x => x.Id).ToList();
        List<Effect> Hit(string c) => [.. GameEngine.AsCharacterPlayer(s, c, new Effect(EffectKind.DamageFriendly, id, c, 1)), new Effect(EffectKind.Chosen, id, c, Detail: "repeat")];
        if (fewest.Count == 1) e.Prepend(s, [.. Hit(fewest[0])]);
        else e.Pause(s, id, "Out for Blood: deal 1 damage to a friendly character with the fewest remaining hit points.", fewest.Select(c => (c, e.TargetName(s, c), Hit(c))).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "repeat") { base.HandleEffect(e, s, effect); return; }
        if (!Friendly.InPlay(s, effect.TargetId!) && s.Phase != Phase.GameOver) Strike(e, s, effect.SourceId);
    }
}
// Controller. [star] Forced Interrupt: when Controller's attack would deal any amount of damage to a character, increase
// that amount by that character's ATK.
[Card("24024")]
internal sealed class Controller : CardScript
{
    public override int AttackDamageIncrease(GameEngine e, GameState s, string id, string target) =>
        GameEngine.OfCharacter(s, target, () => e.Value(s, target, Stat.Attack));
}
// Corruptor. When Revealed: exhaust each ally you control; place 1 threat on the main scheme for each ally exhausted this
// way. [star] Boost: choose and exhaust a character you control.
[Card("24025")]
internal sealed class Corruptor : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        var ready = s.Zones[Zone.Allies].Where(c => Controls(s, c) && s.Cards[c].Ready).ToList();
        foreach (var c in ready) Exhaust(s, c);
        Emit(s, "Exhaust", $"Corruptor exhausts {ready.Count} all{(ready.Count == 1 ? "y" : "ies")}.", id);
        if (ready.Count > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, ready.Count));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var ready = Friendly.Yours(s).Where(c => s.Cards[c].Ready).ToList();
        if (ready.Count > 0) e.Pause(s, id, "Corruptor: exhaust a character you control.", ready.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "exhaust") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "exhaust") { if (s.Cards[effect.TargetId!].Ready) Exhaust(s, effect.TargetId!); }
        else base.HandleEffect(e, s, effect);
    }
}
// Crossfire. Quickstrike. [star] Forced Interrupt: when Crossfire attacks, he attacks the friendly character with the fewest
// remaining hit points (you choose among a tie); that attack gains overkill and ranged. The attacked player's characters
// (local multiplayer: see docs/progress/c11.3.md, Limits).
[Card("24026")]
internal sealed class Crossfire : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && ev.SourceId == id && s.Zones[Zone.Minions].Contains(id))
            yield return new(id, AbilityType.ForcedInterrupt, Effects: [new(EffectKind.Chosen, id, Detail: "aim")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Activation is not { } a || a.EnemyId != effect.SourceId) { if (effect.Detail is not ("aim" or "target")) base.HandleEffect(e, s, effect); return; }
        if (effect.Detail == "target") { Aim(e, s, a, effect.TargetId!); return; }
        if (effect.Detail != "aim") { base.HandleEffect(e, s, effect); return; }
        var mine = Friendly.Yours(s).Select(c => (Id: c, Remaining: c == s.Player.IdentityId ? s.Player.Health : e.HitPoints(s, c) - s.Cards[c].Damage)).ToList();
        var fewest = mine.Where(x => x.Remaining == mine.Min(y => y.Remaining)).Select(x => x.Id).ToList();
        if (fewest.Count == 1) Aim(e, s, a, fewest[0]);
        else e.Pause(s, effect.SourceId, "Crossfire attacks the character with the fewest remaining hit points: choose one.", fewest.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, effect.SourceId, c, Detail: "target") })).ToList());
    }
    static void Aim(GameEngine e, GameState s, Activation a, string target)
    {
        a.TargetId = target; a.AtAlly = target != s.Player.IdentityId; a.Overkill = true; a.Ranged = true;
        Emit(s, "Attack", "Crossfire attacks " + e.TargetName(s, target) + ", with overkill and ranged.", a.EnemyId, target);
    }
}
// Mister Fear. As an additional cost for the engaged player to ready a hero or ally they control, the player must spend a
// [mental] resource (they may leave it exhausted instead: FFG ruling, Apr 2025). [star] Boost: discard cards from the top
// of your deck until you discard an ally.
[Card("24027")]
internal sealed class MisterFear : CardScript
{
    public override string? ReadyCostSymbol(GameState s, string id, string target) =>
        s.Cards.TryGetValue(target, out var card) && (card.Zone == Zone.Allies || card.Zone == Zone.Identity && s.Players.Any(p => p.IdentityId == target && p.Form == Form.Hero)) ? "Mental" : null;
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        switch (effect.Detail)
        {
            case GameEngine.ReadyCostAsk: e.AskReadyCost(s, effect.SourceId, effect.TargetId!); break;
            case GameEngine.ReadyCostPay: e.PayReadyCost(s, effect.SourceId, effect.TargetId!, effect.Cards![0]); break;
            default: base.HandleEffect(e, s, effect); break;
        }
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        for (var limit = s.Zones[Zone.PlayerDeck].Count; limit > 0; limit--)
        {
            if (e.DiscardTopOfDeck(s, 1) is not [var card]) break;
            if (e.Definition(s, card).Type == "ally") break;
        }
    }
}
// Caught in the Crossfire. When Revealed: discard from the encounter deck until a [[Crossfire's Crew]] minion is
// discarded; reveal it; then take indirect damage equal to the number of Crossfire's Crew minions in play.
[Card("24028")]
internal sealed class CaughtInTheCrossfire : CardScript
{
    const string Crew = "Crossfire's Crew";
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var then = new Effect(EffectKind.Chosen, id, Detail: "indirect");
        if (e.DiscardUntil(s, d => d.Type == "minion" && d.Traits.Contains(Crew)) is { } minion) e.Prepend(s, new Effect(EffectKind.RevealCard, minion), then); else e.Prepend(s, then);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "indirect") { base.HandleEffect(e, s, effect); return; }
        var crew = s.Zones[Zone.Minions].Count(m => e.HasTrait(s, m, Crew));
        if (crew > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, effect.SourceId, Amount: crew));
    }
}

// --- Mister Hyde ------------------------------------------------------------------------------------------------------

internal static class Hyde
{
    public const string Zabo = "24034", MisterHyde = "24035";
    public static string? InPlay(GameState s, string code) => s.Zones[Zone.Minions].FirstOrDefault(m => s.Cards[m].DefinitionId == code);
}
// Self-Experimentation. When Revealed: search the encounter deck and discard pile for Mister Hyde and reveal him. Forced
// Interrupt: when a [[Brute]] enemy would take any amount of damage, remove that much threat from this scheme instead
// (all of it, excess included: FFG ruling, Jan 2025).
[Card("24033")]
internal sealed class SelfExperimentation : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) => e.SearchAndReveal(s, d => d.Id == Hyde.MisterHyde, discardPile: true);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.DamageWouldBeDealt || ev.Amount <= 0 || ev.TargetId is not { } target || !s.Zones[Zone.SideSchemes].Contains(id)
            || !e.EnemyTargets(s).Contains(target) || !e.HasTrait(s, target, "Brute")) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, Resolve: () =>
        {
            var removed = Math.Min(ev.Amount, s.Cards[id].Counters.GetValueOrDefault("threat"));
            Emit(s, "Thwart", $"Self-Experimentation: {e.TargetName(s, target)} takes no damage; {removed} threat is removed from it instead.", id, target, removed);
            e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, id, ev.Amount, Detail: GameEngine.ByEncounterCard));
        });
    }
}
// Calvin Zabo. When Revealed: if Mister Hyde is in play, discard this card → Mister Hyde attacks you with +2 ATK; that
// attack gains overkill. When Defeated: search the encounter deck and discard pile for Mister Hyde and put him into play
// engaged with the player who was engaged with Calvin Zabo.
[Card(Hyde.Zabo)]
internal sealed class CalvinZabo : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (Hyde.InPlay(s, Hyde.MisterHyde) is not { } hyde) return;
        e.Discard(s, id);
        e.Prepend(s, new Effect(EffectKind.Activate, hyde, id, 2, Detail: "attack-overkill"));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyDefeated || ev.TargetId != id) yield break;
        var engaged = s.Players.IndexOf(GameEngine.EngagedPlayer(s, id));
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            var hyde = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == Hyde.MisterHyde);
            if (hyde is not null) AsPlayer(s, engaged, () => e.PutMinionIntoPlay(s, hyde));
            Shuffle(s, Zone.EncounterDeck, e.Rng);
        });
    }
}
// Mister Hyde. When Revealed: if Calvin Zabo is engaged with a player, discard Calvin Zabo → Mister Hyde engages that
// player; give him a tough status card and deal 1 damage to each hero and ally in play (only when Zabo is discarded: FFG
// ruling, Aug 2022).
[Card(Hyde.MisterHyde)]
internal sealed class MisterHyde : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (Hyde.InPlay(s, Hyde.Zabo) is not { } zabo) return;
        var player = GameEngine.EngagedPlayer(s, zabo).Id;
        e.Discard(s, zabo);
        s.Cards[id] = s.Cards[id] with { AssignedTo = player };
        e.EnemyStatus(s, id).Tough = 1;
        Emit(s, "Minion", "Mister Hyde discards Calvin Zabo, engages his player and is tough.", id);
        var targets = GameEngine.PlayerOrder(s).Select(p => s.Players.IndexOf(p)).SelectMany(p => s.ZonesOf(p)[Zone.Allies].Concat(s.Players[p].Form == Form.Hero ? [s.Players[p].IdentityId] : []));
        e.Prepend(s, [.. targets.SelectMany(c => GameEngine.AsCharacterPlayer(s, c, new Effect(EffectKind.DamageFriendly, id, c, 1)))]);
    }
}
// Hyde Formula. When Revealed: if Calvin Zabo is in play, he schemes with +3 SCH, then he takes 4 damage. If Mister Hyde is
// in play, give him a tough status card and he attacks you (even in alter-ego form). If neither is in play, surge.
[Card("24036")]
internal sealed class HydeFormula : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var zabo = Hyde.InPlay(s, Hyde.Zabo); var hyde = Hyde.InPlay(s, Hyde.MisterHyde);
        if (zabo is null && hyde is null) { e.Surge(s, id); return; }
        var effects = new List<Effect>();
        if (zabo is not null) effects.AddRange([new(EffectKind.Activate, zabo, id, 3, Detail: "scheme"), new(EffectKind.Chosen, id, zabo, Detail: "zabo")]);
        if (hyde is not null) effects.Add(new(EffectKind.Chosen, id, hyde, Detail: "hyde"));
        e.Prepend(s, [.. effects]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        switch (effect.Detail)
        {
            case "zabo": if (s.Zones[Zone.Minions].Contains(effect.TargetId!)) e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, effect.TargetId, 4)); break;
            case "hyde":
                if (!s.Zones[Zone.Minions].Contains(effect.TargetId!)) break;
                e.EnemyStatus(s, effect.TargetId!).Tough = 1;
                e.Prepend(s, new Effect(EffectKind.Activate, effect.TargetId!, effect.SourceId, Detail: "attack"));
                break;
            default: base.HandleEffect(e, s, effect); break;
        }
    }
}
