using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.StarLord;

// The Star-Lord pack's aspect and basic cards (MC17). Get Ready, The Power of Leadership and Enhanced Awareness are
// reprints sharing their originals' scripts.
internal static class Guardians
{
    public static bool Guardian(GameEngine e, GameState s, string id) => e.HasTrait(s, id, "Guardian");
    // Characters you control: your identity and allies.
    public static IEnumerable<string> Yours(GameState s) => s.Zones[Zone.Allies].Prepend(s.Player.IdentityId);
    public static int Aerial(GameEngine e, GameState s) => Yours(s).Count(c => e.HasTrait(s, c, "Aerial"));
    public static List<(string, string, List<Effect>)> Choices(GameEngine e, GameState s, IEnumerable<string> ids, string source, string? detail = null) =>
        ids.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, source, c, Detail: detail) })).ToList();
}
// Response: after Adam Warlock attacks or thwarts, discard 1 card at random from your hand. If its printed resource has
// [physical]: remove 3 threat from a scheme; [energy]: heal 3 damage from an identity; [mental]: deal 3 damage to an
// enemy; [wild]: choose one of these. A card with several different resources resolves each (FFG ruling 125).
[Card("17011","53014")]
internal sealed class AdamWarlockAlly : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.AllyAttackResolved && w.SourceId == id && s.Zones[Zone.Hand].Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { Discard(e, s, id); return false; }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AllyThwarted && ev.SourceId == id && s.Zones[Zone.Hand].Count > 0)
            yield return new(id, AbilityType.Response, Offer: ("Adam Warlock: discard a card at random for its resource's effect?", "discard", "Discard at random"), Effects: [new(EffectKind.Chosen, id, Detail: "discard")]);
    }
    public override CardPresentation Presentation => new(OfferDescription: "Discard a card at random for its resource's effect.");
    static void Discard(GameEngine e, GameState s, string id)
    {
        var hand = s.Zones[Zone.Hand];
        if (hand.Count == 0) return;
        var card = hand[e.Rng.Next(s.Random, hand.Count)];
        Move(s, card, Zone.PlayerDiscard); Emit(s, "Discard", "Adam Warlock discarded " + e.Definition(s, card).Name + " at random.", id, card);
        foreach (var symbol in e.Definition(s, card).Resources.Where(r => r.Amount > 0).Select(r => r.Symbol).Distinct().ToList())
            e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: symbol));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "discard": Discard(e, s, id); break;
            case "Physical": e.QueueTarget(s, id, EffectKind.RemoveThreat, 3, "scheme"); break;
            case "Mental": e.QueueTarget(s, id, EffectKind.Damage, 3, "damage"); break;
            case "Energy":
                var hurt = s.Players.Where(p => !p.Eliminated && p.Health < p.MaxHealth).Select(p => s.Players.IndexOf(p)).ToList();
                if (hurt.Count > 0) e.Pause(s, id, "Adam Warlock: heal 3 damage from an identity.", hurt.Select(p => (s.Players[p].IdentityId, e.DisplayName(s, s.Players[p].IdentityId), GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.Heal, id, s.Players[p].IdentityId, 3)))).ToList());
                break;
            case "Wild":
                e.Pause(s, id, "Adam Warlock: choose an effect.", [("Physical", "Remove 3 threat from a scheme", [effect with { Detail = "Physical" }]),
                    ("Energy", "Heal 3 damage from an identity", [effect with { Detail = "Energy" }]), ("Mental", "Deal 3 damage to an enemy", [effect with { Detail = "Mental" }])]);
                break;
        }
    }
}
// Response: after Beta Ray Bill attacks and defeats a minion, remove 2 threat from the main scheme.
[Card("17012")]
internal sealed class BetaRayBill : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyAttackResolved && w.SourceId == id && w.Defeated && e.Definition(s, w.TargetId).Type == "minion" && e.SchemeTargets(s, id).Contains(s.MainScheme.CardId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 2)); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Remove 2 threat from the main scheme.");
}
// Yondu's attacks gain ranged.
[Card("17013")]
internal sealed class Yondu : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Ranged && source == target ? 1 : 0;
}
// Hero Action: choose up to X enemies, where X is the number of Aerial characters you control → deal 3 damage to each.
[Card("17014")]
internal sealed class AirSupremacy : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Guardians.Aerial(e, s) > 0 && e.EnemyTargets(s).Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var x = Guardians.Aerial(e, s);
        e.PauseMulti(s, id, $"Air Supremacy: choose up to {x} enemies to deal 3 damage to.", Guardians.Choices(e, s, e.EnemyTargets(s), id), 0, x);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } enemy && e.EnemyTargets(s).Contains(enemy)) e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, enemy, 3, Detail: "damage"));
    }
}
// Max 1 per round. Hero Action: each Guardian character gets +2 THW and +2 ATK this phase. At the end of the phase, deal 1
// damage to each Guardian character.
[Card("17015")]
internal sealed class BlazeOfGlory : CardScript
{
    const string Limit = "blaze-of-glory";
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit) == 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        UseLimit(s.RoundUses, Limit);
        // "Each Guardian character": every player's (as Avengers Assemble!'s "each Avenger character").
        foreach (var stat in new[] { Stat.Thwart, Stat.Attack }) GameEngine.AddLastingEffect(s, new(LastingKind.StatModifier, id, 2, Expiry.EndOfPhase, Stat: stat, FriendlyCharacters: true, Trait: "Guardian") { Player = GameEngine.AnyPlayer });
        GameEngine.AddLastingEffect(s, new(LastingKind.Ability, id, 1, Expiry.EndOfPhase));
    }
    public override IEnumerable<Effect> PhaseEnds(GameEngine e, GameState s, LastingEffect effect) =>
        s.Players.Where(p => !p.Eliminated).SelectMany(p => AsPlayer(s, s.Players.IndexOf(p), () =>
            Guardians.Yours(s).Where(c => Guardians.Guardian(e, s, c)).SelectMany(c => GameEngine.AsCharacterPlayer(s, c, new Effect(EffectKind.DamageFriendly, effect.SourceId, c, 1))).ToList())).ToList();
}
// Interrupt: when an ally with a Weapon attachment upgrade makes an attack, discard Target Practice → that ally gets +2 ATK
// for that attack.
[Card("17017")]
internal sealed class TargetPractice : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyAttacking && s.Zones[Zone.Supports].Contains(id) && s.Zones[Zone.Upgrades].Any(u => s.Cards[u].AttachedTo == w.SourceId && e.HasTrait(s, u, "Weapon"));
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.Discard(s, id); w.Amount += 2; return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Discard Target Practice: the ally gets +2 ATK for this attack.");
}
// Attach to a Guardian ally. Max 1 per ally. Attached ally gets +1 ATK and its attacks gain overkill.
[Card("17019")]
internal sealed class LaserBlaster : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Allies].Where(a => Guardians.Guardian(e, s, a) && !s.Zones[Zone.Upgrades].Any(u => s.Cards[u].AttachedTo == a && s.Cards[u].DefinitionId == s.Cards[id].DefinitionId)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => s.Cards[source].AttachedTo == target && stat == Stat.Attack ? 1 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Overkill && s.Cards[source].AttachedTo == target ? 1 : 0;
}
// Interrupt: when Cosmo attacks or thwarts, name a card type, then discard the top card of a player deck or the encounter
// deck. If that card is of the named type, Cosmo does not take consequential damage for this use. Any deck in play may be
// chosen, a player's Invocation deck too (FFG ruling 105).
[Card("17020", "22020")]
internal sealed class Cosmo : CardScript
{
    static readonly string[] Types = ["ally", "event", "resource", "support", "upgrade", "player_side_scheme", "minion", "treachery", "attachment", "side_scheme", "environment", "obligation"];
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.AllyAttacking && w.SourceId == id;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { Name(e, s, id, optional: false); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Name a card type and discard a deck's top card: on a match, no consequential damage.");
    // The thwart: an interrupt, offered before the threat is removed (Q3.3 P17).
    public override void QueueThwartInterrupt(GameEngine e, GameState s, string id) => s.Queue.Add(new(EffectKind.Chosen, id, Detail: "offer"));
    static void Name(GameEngine e, GameState s, string id, bool optional) =>
        e.Pause(s, id, "Cosmo: name a card type.", Types.Select(t => (t, t.Replace('_', ' '), new List<Effect> { new(EffectKind.Chosen, id, Detail: "type:" + t) })).ToList(), optional);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "offer") { if (s.Zones[Zone.Allies].Contains(id)) Name(e, s, id, optional: true); return; }
        if (effect.Detail!.StartsWith("type:", StringComparison.Ordinal))
        {
            var named = effect.Detail[5..];
            var decks = s.Players.Where(p => !p.Eliminated).Select(p => s.Players.IndexOf(p)).Where(p => AsPlayer(s, p, () => s.Zones[Zone.PlayerDeck].Count) > 0)
                .Select(p => ("player:" + p, e.DisplayName(s, s.Players[p].IdentityId) + "'s deck", new List<Effect> { new(EffectKind.Chosen, id, Detail: $"deck:{p}:{named}") })).ToList();
            // "A player deck or the encounter deck" (RR v1.8 errata), not an Invocation deck (Q3.3 P10).
            decks.Add(("encounter", "The encounter deck", [new(EffectKind.Chosen, id, Detail: "deck:encounter:" + named)]));
            e.Pause(s, id, "Cosmo: discard the top card of which deck?", decks);
            return;
        }
        var parts = effect.Detail.Split(':');
        string? top;
        if (parts[1] == "encounter") top = e.TakeEncounter(s, Zone.EncounterDiscard);
        else if (parts[1].StartsWith("invocation", StringComparison.Ordinal))
            top = AsPlayer(s, int.Parse(parts[1]["invocation".Length..], System.Globalization.CultureInfo.InvariantCulture), () =>
            { if (s.Zones[Zone.InvocationDeck].FirstOrDefault() is not { } card) return null; Move(s, card, Zone.InvocationDiscard); return card; });
        else top = AsPlayer(s, int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture), () => e.DiscardTopOfDeck(s, 1).FirstOrDefault());
        if (top is null) return;
        var match = e.Definition(s, top).Type == parts[2];
        Emit(s, "Discard", $"Cosmo discarded {e.Definition(s, top).Name}" + (match ? ": a match, no consequential damage." : "."), id, top);
        if (match) s.Cards[id].Counters[GameEngine.NoConsequentialDamage] = 1;
    }
}
// Hero Action: exhaust C.I.T.T. and spend 2 resources of any type → ready a Guardian character.
[Card("17021")]
internal sealed class Citt : CardScript
{
    static List<string> Exhausted(GameEngine e, GameState s) => GameEngine.FriendlyCharacters(s).Where(c => Guardians.Guardian(e, s, c) && !s.Cards[c].Ready).ToList();
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => CanResolvePaidAbility(e, s, id) && Exhausted(e, s).Count > 0 && e.CanAfford(s, id, 2);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        Exhaust(s, id);
        if (Exhausted(e, s) is { Count: > 0 } exhausted) e.Pause(s, id, "C.I.T.T.: ready a Guardian character.", Guardians.Choices(e, s, exhausted, id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var c = effect.TargetId!;
        if (!s.Cards[c].Ready && GameEngine.OfCharacter(s, c, () => CanReady(s, c))) { GameEngine.OfCharacter(s, c, () => { Ready(s, c); return 0; }); Emit(s, "Ready", "C.I.T.T. readied " + e.TargetName(s, c) + ".", effect.SourceId, c); }
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "C.I.T.T.: ready a Guardian character";
}
// Play only if your identity has the Guardian trait. Increase your ally limit by 1. Response: after a player plays a
// Guardian ally, exhaust Knowhere → that player draws 1 card.
[Card("17022", "22021")]
internal sealed class Knowhere : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Guardians.Guardian(e, s, s.Player.IdentityId);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => stat == Stat.AllyLimit && target == s.Player.IdentityId && s.Zones[Zone.Supports].Contains(source) ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.Amount != 1 || !s.Zones[Zone.Supports].Contains(id) || !s.Cards[id].Ready || ev.SourceId is not { } ally
            || e.Definition(s, ally).Type != "ally" || !GameEngine.OfCharacter(s, ally, () => Guardians.Guardian(e, s, ally))) yield break;
        var player = GameEngine.CharacterPlayer(s, ally);
        yield return new(id, AbilityType.Response, Offer: ("Knowhere: exhaust it so that player draws 1 card?", "draw", "Exhaust Knowhere: draw 1"),
            Effects: [new(EffectKind.Chosen, id, Amount: player)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Cards[effect.SourceId].Ready) return;
        Exhaust(s, effect.SourceId);
        AsPlayer(s, Math.Max(0, effect.Amount), () => { e.DrawCards(s, 1); return 0; });
    }
}
// Hero Action (attack): discard Pulse Grenade and choose an enemy → discard the top 2 cards of the encounter deck. Deal 1
// damage to the chosen enemy for each boost icon discarded this way.
[Card("17023")]
internal sealed class PulseGrenade : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && e.EnemyTargets(s, true).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.Discard(s, id);
        if (Sting.Stunned(s, id)) return;
        e.Pause(s, id, "Pulse Grenade: choose an enemy.", Guardians.Choices(e, s, e.EnemyTargets(s, true), id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "pulse")
        {
            var cards = new List<string>();
            for (var i = 0; i < 2; i++) if (e.TakeEncounter(s, Zone.EncounterDiscard) is { } card) cards.Add(card);
            e.CountBoostIconsThen(s, effect.SourceId, cards, "pulse", effect.TargetId);
            return;
        }
        var icons = e.CountedIcons(s, effect.Cards);
        Emit(s, "Discard", $"Pulse Grenade: {icons} boost icon(s) discarded.", effect.SourceId);
        if (icons > 0 && e.EnemyTargets(s).Contains(effect.TargetId!)) e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, effect.TargetId, icons, Detail: "attack"));
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Pulse Grenade: damage for boost icons";
}
// Play only if your identity has the Aerial trait. Hero Action (attack): deal 7 damage to an enemy; deal 1 damage to each
// other enemy.
[Card("17028")]
internal sealed class DiveBomb : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "Aerial");
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id) || target is null) return;
        s.Queue.Add(new(EffectKind.Damage, id, target, 7, Detail: "attack"));
        s.Queue.Add(new(EffectKind.Chosen, id, target, Detail: "each-other"));
    }
    // One sentence at a time: "each other enemy" is read after the 7 damage, so a Guard minion still engaged with you keeps
    // the villain out (RR v1.8 FAQ, Dive Bomb; Q3.3 P11).
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        e.Prepend(s, e.EnemyTargets(s, attack: true).Where(t => t != effect.TargetId).Select(other => new Effect(EffectKind.Damage, effect.SourceId, other, 1, Detail: "damage")).ToArray());
}
// Play only if your identity has the Aerial trait. Hero Action (thwart): remove a total of up to 5 threat from among
// schemes (as you choose).
[Card("17029")]
internal sealed class AgileFlight : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "Aerial") && (e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        e.Divide(s, id, 5, Sting.Each(e.SchemeTargets(s, id), EffectKind.RemoveThreat, id, null), "Agile Flight: divide up to 5 threat removal among schemes.");
    }
}
// Play only if your identity has the Aerial trait. Hero Action: ready your hero and remove 2 threat from the main scheme.
[Card("17030", "42015")]
internal sealed class EverVigilant : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "Aerial");
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId)) Ready(s, s.Player.IdentityId);
        if (e.SchemeTargets(s, id).Contains(s.MainScheme.CardId)) s.Queue.Add(new(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 2));
    }
}
