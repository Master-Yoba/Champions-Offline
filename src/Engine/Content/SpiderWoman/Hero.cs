using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.SpiderWoman;

// Spider-Woman (The Rise of Red Skull, C6.7). She builds with two aspects (Double Agent; DeckRules), and her
// aspect-coloured signature events are aspect cards (FFG ruling, Boggs).
internal static class Agility
{
    public static bool IsAspectCard(GameEngine e, GameState s, string card) => DeckRules.Aspects.Contains(e.Definition(s, card).Aspect);
}

// "Superhuman Agility" — Interrupt: when you play an aspect card, Spider-Woman gets +1 THW, +1 ATK and +1 DEF until
// the end of the round (limit once per round for each aspect). It has no cost or drawback, so it is applied as the
// card is played, before it resolves (it counts for the same basic attack: FFG ruling 100).
[Card("04031a")]
internal sealed class SpiderWomanHero : CardScript
{
    public override void OnCardPlaying(GameEngine e, GameState s, string id, string card)
    {
        if (!Agility.IsAspectCard(e, s, card)) return;
        var aspect = e.Definition(s, card).Aspect; var key = "superhuman-agility:" + aspect;
        if (s.RoundUses.GetValueOrDefault(key) > 0) return;
        UseLimit(s.RoundUses, key);
        foreach (var stat in new[] { Stat.Thwart, Stat.Attack, Stat.Defense }) s.LastingEffects.Add(new(LastingKind.StatModifier, id, 1, Expiry.EndOfRound, id, stat));
        Emit(s, "Interrupt", $"Superhuman Agility ({aspect}): +1 THW, +1 ATK and +1 DEF until the end of the round.", id);
    }
}
// Jessica Drew. Double Agent (deck-building). Action: look at the top card of any deck (limit once per round).
[Card("04031b")]
internal sealed class JessicaDrew : CardScript
{
    const string Limit = "double-agent";
    public override bool AbilityExhausts => false;
    static List<(string Value, string Label, string? Top)> Decks(GameEngine e, GameState s) =>
        [("player", "Your deck", s.Zones[Zone.PlayerDeck].FirstOrDefault()),
         .. GameEngine.AreaPlayers(s).Where(p=>p!=s.Player).Select(p=>(p.Id, e.DisplayName(s,p.IdentityId)+"'s deck", s.ZonesOf(s.Players.IndexOf(p))[Zone.PlayerDeck].FirstOrDefault())),
         ("encounter", "The encounter deck", GameEngine.EncounterPile(s, Zone.EncounterDeck, s.Villain.Pile).FirstOrDefault())];
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.RoundUses.GetValueOrDefault(Limit) == 0 && Decks(e, s).Any(d => d.Top is not null);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Limit);
        e.Pause(s, id, "Jessica Drew: look at the top card of which deck?", Decks(e, s).Where(d => d.Top is not null).Select(d => (d.Value, d.Label, new List<Effect> { new(EffectKind.Chosen, id, d.Top) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        e.Notify(s, "LookAtCards", "Jessica Drew looks at the top card: " + e.Definition(s, effect.TargetId!).Name + ".", effect.TargetId!);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Double Agent: look at the top card of a deck";
}

// Response: after Captain Marvel uses a basic power, draw 1 card.
[Card("04032")]
internal sealed class CaptainMarvelAlly : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackResolved && ev.SourceId == id && !ev.ByIdentity)
            yield return new(id, AbilityType.Response, Offer: ("Captain Marvel: draw 1 card?", "draw", "Draw 1 card"), Effects: [new(EffectKind.Draw, id, Amount: 1)]);
    }
    public override void QueueThwartConsequence(GameEngine e, GameState s, string id, CardDefinition d)
    {
        base.QueueThwartConsequence(e, s, id, d);
        s.Queue.Add(new(EffectKind.Chosen, id, Detail: "offer"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "offer") { if (s.Zones[Zone.Allies].Contains(effect.SourceId)) e.Pause(s, effect.SourceId, "Captain Marvel: draw 1 card?", [("draw", "Draw 1 card", [new(EffectKind.Draw, effect.SourceId, Amount: 1)])], true); }
    }
}
// Hero Resource: exhaust Finesse → generate a [wild] resource for an aspect card.
[Card("04033")]
internal sealed class Finesse : CardScript
{
    public override bool ResourceFor(GameEngine e, GameState s, string id, string? payingFor) => payingFor is not null && Agility.IsAspectCard(e, s, payingFor);
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Cards[id].Ready ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
    public override CardPresentation Presentation => new(ResourceAbility: new("Wild", "Generate a wild resource for an aspect card.", "Requires hero form, an aspect card payment and a ready Finesse."));
}
// Alter-Ego Action: exhaust Jessica Drew's Apartment → search the top 5 cards of your deck for an aspect card and add
// it to your hand. Shuffle your deck.
[Card("04034")]
internal sealed class JessicaDrewsApartment : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var found = s.Zones[Zone.PlayerDeck].Take(5).Where(c => Agility.IsAspectCard(e, s, c)).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
        if (found.Count == 0) { Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Search", "Jessica Drew's Apartment found no aspect card.", id); return; }
        e.Pause(s, id, "Jessica Drew's Apartment: choose an aspect card.", found.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    { if (s.Zones[Zone.PlayerDeck].Contains(effect.TargetId!)) Move(s, effect.TargetId!, Zone.Hand); Shuffle(s, Zone.PlayerDeck, e.Rng); }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Search the top 5 cards for an aspect card";
}
// Hero Action (attack): deal 5 damage to an enemy.
[Card("04035")] internal sealed class VenomBlast() : AttackEvent(5);
// Hero Action: stun and confuse an enemy.
[Card("04036")]
internal sealed class Pheromones : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (target is null) { e.Pause(s, id, "Pheromones: choose an enemy.", PlayTargets(e, s, id).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t) })).ToList()); return; }
        Daze(e, s, id, target);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Daze(e, s, effect.SourceId, effect.TargetId!);
    static void Daze(GameEngine e, GameState s, string id, string target)
    {
        if (!e.EnemyTargets(s).Contains(target)) return;
        var status = e.EnemyStatus(s, target); status.Stunned = 1; status.Confused = 1;
        Emit(s, "Status", e.TargetName(s, target) + " is stunned and confused.", id, target);
    }
}
// Hero Action: heal 3 damage from Spider-Woman and give her a tough status card.
[Card("04037")]
internal sealed class ContaminantImmunity : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Health < s.Player.MaxHealth) e.Heal(s, s.Player.IdentityId, 3);
        s.Player.Status.Tough = 1; Emit(s, "Status", "Spider-Woman is tough.", id);
    }
}
// Hero Action (thwart): remove a total of 3 threat from among schemes in play (one at a time).
[Card("04038")]
internal sealed class Inconspicuous : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); return; }
        for (var i = 0; i < 3; i++) s.Queue.Add(new(EffectKind.Target, id, Amount: 1, Detail: "scheme"));
    }
}
// Hero Action: ready Spider-Woman. She gains aerial until the end of the round.
[Card("04039")]
internal sealed class SelfPropelledGlide : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        Ready(s, s.Player.IdentityId);
        s.LastingEffects.Add(new(LastingKind.Trait, id, 0, Expiry.EndOfRound, s.Player.IdentityId, Trait: "Aerial"));
        Emit(s, "Ready", "Spider-Woman is ready and gains aerial until the end of the round.", id);
    }
}

// Obligation (no flip). Choose: exhaust Jessica Drew → remove this card from the game; or place 3 threat on the main
// scheme and discard this obligation.
[Card("04053")]
internal sealed class UncertainLoyalties : ObligationCard
{
    protected override bool OffersFlip => false;
    protected override string ConsequenceLabel => "Place 3 threat on the main scheme";
    protected override void Consequence(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 3));
}
// While The Viper is engaged with you, your hand size is reduced by 1.
[Card("04054")]
internal sealed class TheViper : CardScript
{
    // Minions are shared by the game area: only the player she is engaged with (M1, Q2 LC-84).
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HandSize && target == s.Player.IdentityId && s.Zones[Zone.Minions].Contains(source) && GameEngine.EngagedPlayer(s, source) == s.Player ? -1 : 0;
}
// When Revealed: place an additional 1 [per hero] threat here.
[Card("04055")]
internal sealed class TheVipersAmbition : CardScript
{
    public override int InitialThreatPerPlayer => 1;
}
