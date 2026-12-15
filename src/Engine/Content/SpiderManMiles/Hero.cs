using MarvelChampions.Local.Engine.Content.CoreSet;
using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SpiderManMiles;

// Spider-Man (Miles Morales) (Sinister Motives, C12.7). Venom Blast and Spider Camouflage are Special abilities on his hero
// face that only his cards resolve: Web-Shot and Swing In by the resource paid, Power Within and Defense Mechanism after a
// basic power.
internal static class Spider
{
    // "If you paid for this card using a [type] resource": a wild resource counts as the type it was declared as (FFG ruling,
    // January 2026), so it counts here.
    public static bool PaidWith(List<string> symbols, string symbol) => symbols.Contains(symbol) || symbols.Contains("Wild");
    public const string Hero = "27030a", AlterEgo = "27030b", Set = "spider_man_morales", Ganke = "27035", Jefferson = "27036";
    public static Effect VenomBlast(string source) => new(EffectKind.Chosen, source, Detail: "venom-blast");
    public static Effect SpiderCamouflage(string source) => new(EffectKind.Chosen, source, Detail: "spider-camouflage");
    // Resolved on the card that asked for it: Venom Blast deals 2 damage to an enemy and stuns it; Spider Camouflage gives
    // Spider-Man a tough status card and confuses an enemy.
    public static bool Handle(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "venom-blast" or "spider-camouflage":
                var blast = effect.Detail == "venom-blast";
                if (!blast) { s.Player.Status.Tough = 1; Emit(s, "Status", "Spider Camouflage: Spider-Man is tough.", id); }
                var enemies = e.EnemyTargets(s);
                if (enemies.Count == 0) return true;
                var next = blast ? "blast" : "confuse";
                if (enemies.Count == 1) { e.Prepend(s, new Effect(EffectKind.Chosen, id, enemies[0], Detail: next)); return true; }
                e.Pause(s, id, blast ? "Venom Blast: deal 2 damage to an enemy and stun it." : "Spider Camouflage: confuse an enemy.",
                    enemies.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, Detail: next) })).ToList());
                return true;
            case "blast":
                e.Prepend(s, new Effect(EffectKind.Damage, id, effect.TargetId!, 2, Detail: "damage"), new Effect(EffectKind.Chosen, id, effect.TargetId, Detail: "stun"));
                Emit(s, "Special", "Venom Blast.", id, effect.TargetId);
                return true;
            case "stun":
                if (e.EnemyTargets(s).Contains(effect.TargetId!)) { e.EnemyStatus(s, effect.TargetId!).Stunned = Math.Max(1, e.EnemyStatus(s, effect.TargetId!).Stunned); Emit(s, "Status", $"Venom Blast stuns {e.TargetName(s, effect.TargetId!)}.", id, effect.TargetId); }
                return true;
            case "confuse":
                if (e.EnemyTargets(s).Contains(effect.TargetId!)) { e.EnemyStatus(s, effect.TargetId!).Confused = Math.Max(1, e.EnemyStatus(s, effect.TargetId!).Confused); Emit(s, "Status", $"Spider Camouflage confuses {e.TargetName(s, effect.TargetId!)}.", id, effect.TargetId); }
                return true;
        }
        return false;
    }
    public static bool IsMiles(GameState s) => s.Cards[s.Player.IdentityId].DefinitionId is Hero or AlterEgo;
}
// Venom Blast — Special: deal 2 damage to an enemy, stun it. Spider Camouflage — Special: give Spider-Man a tough status card,
// confuse an enemy. Resolved only by his cards.
[Card(Spider.Hero)]
internal sealed class SpiderManMilesHero : CardScript
{
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (!Spider.Handle(e, s, effect)) base.HandleEffect(e, s, effect); }
}
// Miles Morales. Response: after you change to this form, shuffle 1 Spider-Man card (of his set) from your discard pile into
// your deck.
[Card(Spider.AlterEgo)]
internal sealed class MilesMorales : CardScript
{
    static List<string> Cards(GameEngine e, GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s, c).SetCode == Spider.Set).ToList();
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.FormChanged && id == s.Player.IdentityId && s.Player.Form == Form.AlterEgo && Cards(e, s).Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Pause(s, id, "Miles Morales: shuffle a Spider-Man card from your discard pile into your deck.", Cards(e, s).DistinctBy(c => s.Cards[c].DefinitionId)
            .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "shuffle") })).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "shuffle" && s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!))
        {
            Move(s, effect.TargetId!, Zone.PlayerDeck); Shuffle(s, Zone.PlayerDeck, e.Rng);
            Emit(s, "Shuffle", $"Miles Morales shuffles {e.Definition(s, effect.TargetId!).Name} into his deck.", effect.SourceId, effect.TargetId);
        }
        else if (!Spider.Handle(e, s, effect)) base.HandleEffect(e, s, effect);
    }
    public override CardPresentation Presentation => new(OfferDescription: "Shuffle a Spider-Man card from your discard pile into your deck.");
}
// Arachnobatics (attack). Hero Action: deal 2 damage to an enemy; 3 more if it has a stun status card, 3 more if it has a
// confuse status card.
[Card("27031")]
internal sealed class Arachnobatics : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        if (target is null) { e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "choose")); return; }
        Hit(e, s, id, target);
    }
    static void Hit(GameEngine e, GameState s, string id, string target)
    {
        var status = e.EnemyStatus(s, target);
        e.Prepend(s, new Effect(EffectKind.Damage, id, target, 2 + (status.Stunned > 0 ? 3 : 0) + (status.Confused > 0 ? 3 : 0), Detail: "attack"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "choose")
            e.Pause(s, effect.SourceId, "Arachnobatics: choose an enemy.", PlayTargets(e, s, effect.SourceId).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, effect.SourceId, t, Detail: "hit") })).ToList());
        else if (effect.Detail == "hit" && e.EnemyTargets(s, true).Contains(effect.TargetId!)) Hit(e, s, effect.SourceId, effect.TargetId!);
    }
}
// Double Life. Max 1 per round. Action: change your form (not the turn's own change). If you paid for it with a [physical]
// resource, ready your identity.
[Card("27032")]
internal sealed class DoubleLife : CardScript
{
    static string Limit(GameState s) => "double-life:" + s.Player.Id;
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit(s)) == 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        UseLimit(s.RoundUses, Limit(s));
        e.SetForm(s, s.Player.Form == Form.Hero ? Form.AlterEgo : Form.Hero);
        if (Spider.PaidWith(symbols, "Physical") && CanReady(s, s.Player.IdentityId)) { Ready(s, s.Player.IdentityId); Emit(s, "Ready", "Double Life readies your identity.", id); }
    }
}
// Swing In (thwart). Hero Action: remove 4 threat from a scheme. If you paid for it with a [mental] resource, resolve
// Spider-Man's Spider Camouflage.
[Card("27033")]
internal sealed class SwingIn : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 4, Detail: "scheme"));
        if (Spider.PaidWith(symbols, "Mental")) s.Queue.Insert(1, Spider.SpiderCamouflage(id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (!Spider.Handle(e, s, effect)) base.HandleEffect(e, s, effect); }
}
// Web-Shot (attack). Hero Action: deal 4 damage to an enemy. If you paid for it with an [energy] resource, resolve Spider-Man's
// Venom Blast.
[Card("27034")]
internal sealed class WebShot : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        e.Prepend(s, target is null ? new Effect(EffectKind.Target, id, Amount: 4, Detail: "attack") : new Effect(EffectKind.Damage, id, target, 4, Detail: "attack"));
        if (Spider.PaidWith(symbols, "Energy")) s.Queue.Insert(1, Spider.VenomBlast(id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (!Spider.Handle(e, s, effect)) base.HandleEffect(e, s, effect); }
}
// Ganke Lee. Action: exhaust Ganke Lee → draw 1 card. If you are in hero form, choose and discard 1 card from your hand.
[Card(Spider.Ganke)]
internal sealed class GankeLee : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Draw 1 card (in hero form, then discard 1)";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.DrawCards(s, 1);
        if (s.Player.Form == Form.Hero && s.Zones[Zone.Hand].Count > 0)
            e.Pause(s, id, "Ganke Lee: discard 1 card from your hand.", s.Zones[Zone.Hand].Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
    }
}
// Jefferson Davis. Alter-Ego Action: exhaust Jefferson Davis → remove 1 threat from the scheme with the least threat (ties
// are yours to choose).
[Card(Spider.Jefferson)]
internal sealed class JeffersonDavis : CardScript
{
    // Only the scheme with the least threat, 0 counting as least: with one at 0, nothing is removed (ruling 299).
    static List<string> Least(GameEngine e, GameState s, string id)
    {
        int Threat(string c) => GameEngine.MainSchemeOf(s, c) is { } m ? m.Threat : s.Cards[c].Counters.GetValueOrDefault("threat");
        var schemes = GameEngine.MainSchemes(s).Select(m => m.CardId).Concat(s.Zones[Zone.SideSchemes]).ToList();
        var least = schemes.Min(Threat);
        return least == 0 ? [] : schemes.Where(c => Threat(c) == least && e.SchemeTargets(s, id).Contains(c)).ToList();
    }
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready && Least(e, s, id).Count > 0;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Remove 1 threat from the scheme with the least threat";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var least = Least(e, s, id);
        if (least.Count == 1) { e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, least[0], 1)); return; }
        e.Pause(s, id, "Jefferson Davis: remove 1 threat from the scheme with the least threat.", least.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.RemoveThreat, id, c, 1) })).ToList());
    }
}
// Power Within and Defense Mechanism. Hero Response: after your hero uses a basic power, discard this card → resolve
// Spider-Man's Venom Blast (Power Within) or Spider Camouflage (Defense Mechanism).
internal abstract class SpecialUpgrade : CardScript
{
    protected abstract bool Blast { get; }
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPowerUsed && s.Player.Form == Form.Hero && Spider.IsMiles(s) && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        // The Special is the identity's, resolved after this card is discarded.
        e.Discard(s, id);
        e.Prepend(s, Blast ? Spider.VenomBlast(s.Player.IdentityId) : Spider.SpiderCamouflage(s.Player.IdentityId));
        return false;
    }
}
[Card("27037")]
internal sealed class PowerWithin : SpecialUpgrade
{
    protected override bool Blast => true;
    public override CardPresentation Presentation => new(OfferDescription: "Discard Power Within: Venom Blast (2 damage and stun an enemy).");
}
[Card("27038")]
internal sealed class DefenseMechanism : SpecialUpgrade
{
    protected override bool Blast => false;
    public override CardPresentation Presentation => new(OfferDescription: "Discard Defense Mechanism: Spider Camouflage (tough, and confuse an enemy).");
}
// Keeping Secrets (obligation). Give to the Miles Morales player. You may flip to alter-ego form. Choose: exhaust Miles
// Morales → remove it from the game; or discard Ganke Lee and Jefferson Davis from play (if neither was discarded this way,
// it gains surge). Discard this obligation.
[Card("27056")]
internal sealed class KeepingSecrets : ObligationCard
{
    protected override string ConsequenceLabel => "Discard Ganke Lee and Jefferson Davis (surge if neither)";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        var friends = s.Zones[Zone.Supports].Where(c => s.Cards[c].DefinitionId is Spider.Ganke or Spider.Jefferson).ToList();
        foreach (var friend in friends) e.Discard(s, friend);
        if (friends.Count == 0) { e.Surge(s, id); Emit(s, "Obligation", "Keeping Secrets: neither friend was in play; it gains surge.", id); }
        else Emit(s, "Obligation", $"Keeping Secrets: {string.Join(" and ", friends.Select(c => e.Definition(s, c).Name))} discarded.", id);
    }
}
