using MarvelChampions.Local.Engine.Content.GhostSpider;
using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// Sinister Motives' aspect and basic cards (C12.6): Web-Warrior allies and S.H.I.E.L.D. cards. Bait and Switch reprints The
// Once and Future Kang's (15030) and Surveillance Team the Core Set's (01064), on their scripts.
internal static class Box
{
    public static bool WebWarrior(GameEngine e, GameState s, string id) => e.HasTrait(s, id, "Web-Warrior");
    public static bool Shield(GameEngine e, GameState s, string id) => e.HasTrait(s, id, "S.H.I.E.L.D");
    public static List<string> Yours(GameState s) => Reflexes.Yours(s).ToList();
    public static int WebWarriors(GameEngine e, GameState s) => Yours(s).Count(c => WebWarrior(e, s, c));
    public static List<string> ReadyShield(GameEngine e, GameState s, string? except = null) => Yours(s).Where(c => c != except && s.Cards[c].Ready && Shield(e, s, c)).ToList();
    // "After [this ally] attacks or thwarts" (Agent 13, Peter Parker's Spider-Man).
    public static bool AttackedOrThwarted(GameEvent ev, string id) =>
        ev.SourceId == id && (ev.Kind == EventKind.AttackResolved && !ev.ByIdentity || ev.Kind == EventKind.AllyThwarted);
    public static Effect Offer(string id, string detail) => new(EffectKind.Chosen, id, Detail: detail);
}
// Silk. Response: after you play Silk from your hand, if you control another [[Web-Warrior]] card, search the encounter deck
// for a treachery and discard it (shuffle).
[Card("27010")]
internal sealed class Silk : CardScript
{
    static List<string> Treacheries(GameEngine e, GameState s) => s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == s.Villain.Pile && e.Definition(s, c).Type == "treachery").ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.SourceId != id || ev.Amount != 1 || !Box.Yours(s).Any(c => c != id && Box.WebWarrior(e, s, c))) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Silk: search the encounter deck for a treachery and discard it?", "use", "Discard a treachery"), Effects: [Box.Offer(id, "search")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "search")
        {
            var found = Treacheries(e, s).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
            if (found.Count == 0) { ShufflePile(e, s); Emit(s, "Search", "Silk found no treachery.", id); return; }
            e.Pause(s, id, "Silk: discard a treachery from the encounter deck.", found.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "discard") })).ToList());
        }
        else if (effect.Detail == "discard" && s.Zones[Zone.EncounterDeck].Contains(effect.TargetId!))
        {
            Move(s, effect.TargetId!, Zone.EncounterDiscard); ShufflePile(e, s);
            Emit(s, "Discard", $"Silk discards {e.Definition(s, effect.TargetId!).Name} from the encounter deck.", id, effect.TargetId);
        }
    }
    static void ShufflePile(GameEngine e, GameState s) => Shuffle(s, Zone.EncounterDeck, e.Rng);
}
// Spider-Man (Miles Morales). Response: after you play Spider-Man from your hand, stun and confuse an enemy if you control at
// least 3 [[Web-Warrior]] cards (him included).
[Card("27011")]
internal sealed class SpiderManMilesAlly : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.SourceId != id || ev.Amount != 1 || Box.WebWarriors(e, s) < 3 || e.EnemyTargets(s).Count == 0) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Spider-Man: stun and confuse an enemy?", "use", "Stun and confuse an enemy"), Effects: [Box.Offer(id, "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "choose")
            e.Pause(s, effect.SourceId, "Spider-Man: stun and confuse an enemy.", e.EnemyTargets(s).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, effect.SourceId, t, Detail: "status") })).ToList());
        else if (effect.Detail == "status" && e.EnemyTargets(s).Contains(effect.TargetId!))
        {
            var status = e.EnemyStatus(s, effect.TargetId!); status.Stunned = Math.Max(status.Stunned, 1); status.Confused = Math.Max(status.Confused, 1);
            Emit(s, "Status", $"Spider-Man stuns and confuses {e.TargetName(s, effect.TargetId!)}.", effect.SourceId, effect.TargetId);
        }
    }
}
// Spider-UK. Interrupt: when Spider-UK defends against an attack, deal damage to the attacking enemy equal to the number of
// [[Web-Warrior]] cards you control (as he is declared the defender: FFG ruling 23).
[Card("27012")]
internal sealed class SpiderUK : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CharacterDefending || ev.TargetId != id || ev.SourceId is not { } enemy || !e.EnemyTargets(s).Contains(enemy)) yield break;
        var amount = Box.WebWarriors(e, s);
        yield return new(id, AbilityType.Interrupt, Offer: ($"Spider-UK: deal {amount} damage to {e.TargetName(s, enemy)}?", "use", $"Deal {amount} damage"),
            Effects: [new(EffectKind.Damage, id, enemy, amount, Detail: "damage")]);
    }
}
// Jump Flip (defense). Hero Interrupt: when you would take any amount of damage (an attack's or not: ruling 14), prevent 2 of
// it. If you paid for it with an [energy] resource, remove 2 threat from the main scheme.
[Card("27014")]
internal sealed class JumpFlip : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.TargetId == s.Player.IdentityId && w.Amount > 0 && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w, List<string> symbols)
    {
        w.Amount = Math.Max(0, w.Amount - 2);
        if (SpiderManMiles.Spider.PaidWith(symbols, "Energy") && e.SchemeTargets(s, id).Contains(s.MainScheme.CardId)) e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 2));
        return false;
    }
}
// Return the Favor (attack). Hero Action: discard cards from the top of the encounter deck until you discard a treachery.
// Reveal that treachery → deal 5 damage to the villain. The reveal is the cost; stunned by then (even by that treachery),
// the stun is removed instead (FFG ruling, April 2026).
[Card("27015")]
internal sealed class ReturnTheFavor : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => GameEngine.VillainsInPlay(s).Any();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var limit = s.Zones[Zone.EncounterDeck].Count + s.Zones[Zone.EncounterDiscard].Count;
        for (var i = 0; i < limit; i++)
        {
            if (e.DiscardEncounterCards(s, 1).FirstOrDefault() is not { } card) break;
            if (e.Definition(s, card).Type != "treachery") continue;
            Emit(s, "Reveal", $"Return the Favor reveals {e.Definition(s, card).Name}.", id, card);
            e.Prepend(s, new Effect(EffectKind.RevealCard, card), Box.Offer(id, "punch"));
            return;
        }
        Emit(s, "Discard", "Return the Favor found no treachery.", id);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "punch" && !Sting.Stunned(s, effect.SourceId) && GameEngine.VillainsInPlay(s).Any())
            e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, s.Villain.CardId, 5, Detail: "attack"));
    }
}
// What Doesn't Kill Me. Requirement ([physical]). Hero Action: heal 2 damage from your hero → ready your hero.
[Card("27016")]
internal sealed class WhatDoesntKillMe : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        e.HealTargets(s).Contains(s.Player.IdentityId) && !s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (e.HealTargets(s).Contains(s.Player.IdentityId)) e.Heal(s, s.Player.IdentityId, 2);
        if (CanReady(s, s.Player.IdentityId)) { Ready(s, s.Player.IdentityId); Emit(s, "Ready", "What Doesn't Kill Me readies your hero.", id); }
    }
}
// Spider-Man (Hobie Brown). Play only if you control a [[Web-Warrior]] card. Interrupt: when Spider-Man leaves play, discard
// the top 3 cards of the encounter deck; deal damage to the villain equal to the boost icons discarded this way.
[Card("27017")]
internal sealed class SpiderManHobie : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Box.Yours(s).Any(c => Box.WebWarrior(e, s, c));
    public override void BeforeLeavingPlay(GameEngine e, GameState s, string id)
    {
        var cards = e.DiscardEncounterCards(s, 3);
        Emit(s, "Discard", $"Spider-Man discards the top {cards.Count} cards of the encounter deck.", id);
        e.CountBoostIconsThen(s, id, cards, "hobie");
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "hobie") return;
        var icons = e.CountedIcons(s, effect.Cards);
        if (icons > 0 && GameEngine.VillainsInPlay(s).Any()) e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, s.Villain.CardId, icons, Detail: "damage"));
    }
}
// Across the Spider-Verse. Max 1 per deck. Hero Action: exhaust a [[Web-Warrior]] card you control → search your discard
// pile for a [[Web-Warrior]] ally and put it into play (its Requirement does not apply: ruling 90), then choose a player.
// That player may spend 3 resources of any type to repeat this ability (an ability cost: ruling 17). The ally must be in the
// discard pile before paying (ruling, December 2023). The repeat is offered to you.
[Card("27018","52023")]
internal sealed class AcrossTheSpiderVerse : CardScript
{
    static List<string> Exhaustible(GameEngine e, GameState s) => Box.Yours(s).Where(c => s.Cards[c].Ready && Box.WebWarrior(e, s, c)).ToList();
    static List<string> Allies(GameEngine e, GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s, c).Type == "ally" && Box.WebWarrior(e, s, c) && e.CanPutAlly(s, c)).ToList();
    static bool Usable(GameEngine e, GameState s) => Exhaustible(e, s).Count > 0 && Allies(e, s).Count > 0;
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Usable(e, s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => Begin(e, s, id);
    static void Begin(GameEngine e, GameState s, string id) =>
        e.Pause(s, id, "Across the Spider-Verse: exhaust a Web-Warrior card you control.", Exhaustible(e, s).Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "exhaust") })).ToList());
    static int Available(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Hand].Where(c => c != id && e.CanSpendFromHand(s, c)).Sum(c => e.ResourceValue(s, c, id)) + e.ResourceAbilities(s, id).Count();
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "exhaust":
                if (!s.Cards[effect.TargetId!].Ready) return;
                Exhaust(s, effect.TargetId!);
                var allies = Allies(e, s);
                if (allies.Count == 0) return;
                e.Pause(s, id, "Across the Spider-Verse: put a Web-Warrior ally from your discard pile into play.", allies.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "ally") })).ToList());
                break;
            case "ally":
                if (s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!) && e.CanPutAlly(s, effect.TargetId!)) e.PutAlly(s, effect.TargetId!);
                e.Prepend(s, Box.Offer(id, "repeat-offer"));
                break;
            case "repeat-offer":
                if (!Usable(e, s) || Available(e, s, id) < 3) return;
                e.Pause(s, id, "Across the Spider-Verse: spend 3 resources to repeat it?", [("repeat", "Spend 3 resources and repeat", [new(EffectKind.Chosen, id, Amount: 3, Detail: "pay")]), ("pass", "Do not repeat", [])]);
                break;
            case "pay":
                if (effect.Amount <= 0) { Begin(e, s, id); return; }
                var sources = s.Zones[Zone.Hand].Where(c => c != id && e.CanSpendFromHand(s, c) && e.ResourceValue(s, c, id) > 0).Select(c => (c, e.Definition(s, c).Name))
                    .Concat(e.ResourceAbilities(s, id).Select(a => a.Id).Distinct().Select(c => (c, e.TargetName(s, c) + "'s resource"))).ToList();
                if (sources.Count == 0) return;
                e.Pause(s, id, $"Across the Spider-Verse: spend a resource ({effect.Amount} left).", sources.Select(x => (x.Item1, x.Item2, new List<Effect> { new(EffectKind.Chosen, id, x.Item1, effect.Amount, Detail: "spend") })).ToList());
                break;
            case "spend":
                var left = effect.Amount;
                if (s.Zones[Zone.Hand].Contains(effect.TargetId!)) { left -= e.ResourceValue(s, effect.TargetId!, id); Move(s, effect.TargetId!, Zone.PlayerDiscard); }
                else { e.SpendAbilityResource(s, effect.TargetId!); left--; }
                e.Prepend(s, new Effect(EffectKind.Chosen, id, Amount: Math.Max(0, left), Detail: "pay"));
                break;
        }
    }
}
// Young Love. Team-Up (Gwen Stacy and Miles Morales). Max 1 per deck. Alter-Ego Action: heal 3 damage each from Gwen Stacy and
// Miles Morales (identities by their current face, allies by title or subtitle).
[Card("27019", "27050")]
internal sealed class YoungLove : CardScript
{
    static readonly string[] Names = ["Gwen Stacy", "Miles Morales"];
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        foreach (var name in Names)
            foreach (var character in GameEngine.FriendlyCharacters(s).Where(c => Controls(s, c) && (e.Definition(s, c).Name == name || e.Definition(s, c).Subname == name)).ToList())
                if (e.HealTargets(s).Contains(character)) e.Heal(s, character, 3);
    }
}
// Web of Life and Destiny. Ignore its resource cost if your identity has the [[Web-Warrior]] trait. Response: after a
// [[Web-Warrior]] ally leaves play, choose a player → that player draws 1 card.
[Card("27023", "30023")]
internal sealed class WebOfLifeAndDestiny : CardScript
{
    public override int OwnCostModifier(GameEngine e, GameState s, string id) => Box.WebWarrior(e, s, s.Player.IdentityId) ? -e.Definition(s, id).Cost : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AllyLeftPlay || !s.Zones[Zone.Supports].Contains(id) || !Controls(s, id) || ev.SourceId is not { } ally || !Box.WebWarrior(e, s, ally)) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Web of Life and Destiny: a player draws 1 card?", "use", "A player draws 1 card"), Effects: [Box.Offer(id, "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "choose")
        {
            if (s.Players.Count == 1) { e.DrawCards(s, 1); return; }
            e.Pause(s, effect.SourceId, "Web of Life and Destiny: choose a player to draw 1 card.", GameEngine.PlayerOrder(s).Select(p => ("player:" + s.Players.IndexOf(p), e.DisplayName(s, p.IdentityId), new List<Effect> { new(EffectKind.Chosen, effect.SourceId, Amount: s.Players.IndexOf(p), Detail: "draw") })).ToList());
        }
        else if (effect.Detail == "draw") AsPlayer(s, effect.Amount, () => e.DrawCards(s, 1));
    }
}
// Plan B. Play under any player's control. Max 1 per player. Hero Action: exhaust Plan B and discard 1 random card from your
// hand → deal 2 damage to an enemy (System Shock too: FFG ruling 5, August 2024).
[Card("27024")]
internal sealed class PlanB : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && s.Cards[id].Ready && s.Zones[Zone.Hand].Count > 0 && e.EnemyTargets(s).Count > 0;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Discard a random card: deal 2 damage to an enemy";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (e.RandomDiscard(s) is { } card) Emit(s, "Discard", $"Plan B: {e.Definition(s, card).Name} is discarded at random.", id, card);
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 2, Detail: "damage"));
    }
}
// Monica Chang. Response: after she enters play, search your deck, hand and discard pile for a Surveillance Team and put it
// into play. Place 1 snoop counter on each Surveillance Team you control.
[Card("27040")]
internal sealed class MonicaChang : CardScript
{
    const string Team = "Surveillance Team";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.SourceId != id) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Monica Chang: put a Surveillance Team into play?", "use", "Find a Surveillance Team"), Effects: [Box.Offer(id, "search")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "search") return;
        var found = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.Hand]).Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c => e.Definition(s, c).Name == Team);
        if (found is not null) { Move(s, found, Zone.Supports); s.Cards[found].Ready = true; e.EntersPlay(s, found); Emit(s, "PutIntoPlay", "Monica Chang puts a Surveillance Team into play.", effect.SourceId, found); }
        Shuffle(s, Zone.PlayerDeck, e.Rng);
        foreach (var team in s.Zones[Zone.Supports].Where(c => Controls(s, c) && e.Definition(s, c).Name == Team)) s.Cards[team].Counters["snoop"] = s.Cards[team].Counters.GetValueOrDefault("snoop") + 1;
    }
}
// Spider-Woman (Jessica Drew). Reduce the cost to play her by 1 for each confused enemy in play.
[Card("27041")]
internal sealed class SpiderWomanAlly : CardScript
{
    public override int OwnCostModifier(GameEngine e, GameState s, string id) => -e.EnemyTargets(s).Count(t => e.EnemyStatus(s, t).Confused > 0);
}
// Homeland Intervention. Action: exhaust up to 3 [[S.H.I.E.L.D.]] cards you control and choose a scheme → remove 2 threat
// from that scheme for each card exhausted this way (one scheme: ruling 93).
[Card("27042")]
internal sealed class HomelandIntervention : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Box.ReadyShield(e, s).Count > 0 && e.SchemeTargets(s, id).Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => Next(e, s, id, 0);
    static void Next(GameEngine e, GameState s, string id, int exhausted)
    {
        var ready = Box.ReadyShield(e, s);
        if (exhausted == 3 || ready.Count == 0) { Finish(e, s, id, exhausted); return; }
        var options = ready.Select(c => (c, $"Exhaust {e.TargetName(s, c)}", new List<Effect> { new(EffectKind.Chosen, id, c, exhausted, Detail: "exhaust") })).ToList();
        if (exhausted > 0) options.Add(("done", $"Done ({exhausted} exhausted)", [new(EffectKind.Chosen, id, null, exhausted, Detail: "done")]));
        e.Pause(s, id, $"Homeland Intervention: exhaust up to 3 S.H.I.E.L.D. cards ({exhausted} so far).", options);
    }
    static void Finish(GameEngine e, GameState s, string id, int exhausted) { if (exhausted > 0) e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 2 * exhausted, Detail: "scheme")); }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "exhaust" && s.Cards[effect.TargetId!].Ready) { Exhaust(s, effect.TargetId!); Next(e, s, effect.SourceId, effect.Amount + 1); }
        else if (effect.Detail == "done") Finish(e, s, effect.SourceId, effect.Amount);
    }
}
// Global Logistics. Action: exhaust 1 [[S.H.I.E.L.D.]] card you control → look at the top 4 cards of a player deck or the
// encounter deck. Discard any number of those, and put the others on the top and/or bottom of that deck in any order. Each card
// is placed in turn: on top (above those placed before), at the bottom, or discarded.
[Card("27043","50049")]
internal sealed class GlobalLogistics : CardScript
{
    const string Encounter = "encounter";
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Box.ReadyShield(e, s).Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var ready = Box.ReadyShield(e, s);
        if (ready.Count == 1) { e.Prepend(s, new Effect(EffectKind.Chosen, id, ready[0], Detail: "exhaust")); return; }
        e.Pause(s, id, "Global Logistics: exhaust a S.H.I.E.L.D. card you control.", ready.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "exhaust") })).ToList());
    }
    static List<string> Deck(GameState s, string deck) =>
        deck == Encounter ? s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == s.Villain.Pile).ToList() : s.ZonesOf(int.Parse(deck))[Zone.PlayerDeck];
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var parts = (effect.Detail ?? "").Split(':');
        switch (parts[0])
        {
            case "exhaust":
                if (!s.Cards[effect.TargetId!].Ready) return;
                Exhaust(s, effect.TargetId!);
                var decks = Enumerable.Range(0, s.Players.Count).Where(p => !s.Players[p].Eliminated)
                    .Select(p => ("deck:" + p, (p == s.CurrentPlayer ? "Your deck" : e.DisplayName(s, s.Players[p].IdentityId) + "'s deck"), new List<Effect> { new(EffectKind.Chosen, id, Detail: "look:" + p) })).ToList();
                decks.Add(("deck:" + Encounter, "The encounter deck", [new(EffectKind.Chosen, id, Detail: "look:" + Encounter)]));
                e.Pause(s, id, "Global Logistics: look at the top 4 cards of a deck.", decks);
                break;
            case "look":
                var top = Deck(s, parts[1]).Take(4).ToList();
                if (top.Count == 0) return;
                Emit(s, "Look", $"Global Logistics looks at {string.Join(", ", top.Select(c => e.Definition(s, c).Name))}.", id);
                e.Prepend(s, new Effect(EffectKind.Chosen, id, Cards: top, Detail: "place:" + parts[1]));
                break;
            case "place":
                if (effect.Cards is not { Count: > 0 } left) return;
                var card = left[0]; var rest = left.Skip(1).ToList(); var deck = parts[1];
                List<Effect> Then(string where) => [new(EffectKind.Chosen, id, card, Cards: rest, Detail: $"put:{deck}:{where}")];
                e.Pause(s, id, $"Global Logistics: {e.Definition(s, card).Name}.", [("top", "Put it on top", Then("top")), ("bottom", "Put it at the bottom", Then("bottom")), ("discard", "Discard it", Then("discard"))]);
                break;
            case "put":
                var target = effect.TargetId!; var owner = parts[1];
                void Place()
                {
                    var list = owner == Encounter ? s.Zones[Zone.EncounterDeck] : s.Zones[Zone.PlayerDeck];
                    if (!list.Contains(target)) return;
                    if (parts[2] == "discard") { Move(s, target, owner == Encounter || s.Cards[target].OwnerId == "encounter" ? Zone.EncounterDiscard : Zone.PlayerDiscard); return; }
                    list.Remove(target);
                    if (parts[2] == "top") list.Insert(0, target); else list.Add(target);
                }
                if (owner == Encounter) Place(); else AsPlayer(s, int.Parse(owner), Place);
                Emit(s, "Place", $"Global Logistics: {e.Definition(s, target).Name} {(parts[2] == "discard" ? "discarded" : "to the " + parts[2])}.", id);
                e.Prepend(s, new Effect(EffectKind.Chosen, id, Cards: effect.Cards, Detail: "place:" + owner));
                break;
        }
    }
}
// Field Agent. Uses (3 backup counters). Hero Interrupt: when a [[S.H.I.E.L.D.]] ally would take any amount of consequential
// damage, exhaust it and remove 1 backup counter → prevent 1 of that damage. Used whenever it can prevent some.
[Card("27044")]
internal sealed class FieldAgent : CardScript
{
    public override int PreventConsequentialDamage(GameEngine e, GameState s, string id, string ally, int amount)
    {
        if (amount <= 0 || s.Player.Form != Form.Hero || !s.Zones[Zone.Supports].Contains(id) || !Controls(s, id) || !s.Cards[id].Ready
            || s.Cards[id].Counters.GetValueOrDefault("backup") == 0 || !Box.Shield(e, s, ally)) return 0;
        Exhaust(s, id); Emit(s, "Prevent", $"Field Agent prevents 1 consequential damage to {e.TargetName(s, ally)}.", id, ally);
        e.SpendCounter(s, id, "backup");
        return 1;
    }
}
// Agent 13. [star] Response: after Agent 13 attacks or thwarts, choose a [[S.H.I.E.L.D.]] support → ready that support.
[Card("27046","29022")]
internal sealed class Agent13 : CardScript
{
    static List<string> Supports(GameEngine e, GameState s) => s.Zones[Zone.Supports].Where(c => Box.Shield(e, s, c) && !s.Cards[c].Ready && CanReady(s, c)).ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!Box.AttackedOrThwarted(ev, id) || Supports(e, s).Count == 0) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Agent 13: ready a S.H.I.E.L.D. support?", "use", "Ready a S.H.I.E.L.D. support"), Effects: [Box.Offer(id, "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "choose")
            e.Pause(s, effect.SourceId, "Agent 13: ready a S.H.I.E.L.D. support.", Supports(e, s).Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, effect.SourceId, c, Detail: "ready") })).ToList());
        else if (effect.Detail == "ready" && CanReady(s, effect.TargetId!)) Ready(s, effect.TargetId!);
    }
}
// Dum Dum Dugan. Interrupt: when you use one of his basic powers, exhaust up to 3 [[S.H.I.E.L.D.]] cards you control; he gets
// +1 to that power for this use for each one (chosen before he exhausts, as Machine Man's).
[Card("27047","50021")]
internal sealed class DumDumDugan : CardScript
{
    const string Boost = "internal:dum-dum";
    public override bool OffersPowerCost(GameEngine e, GameState s, string id, string target, bool attack)
    {
        s.Cards[id].Counters.Remove(Boost);
        var status = s.Cards[id].Status;
        if ((attack ? status.Stunned : status.Confused) > 0 || Box.ReadyShield(e, s, id).Count == 0) return false;
        Ask(e, s, id, target, attack); return true;
    }
    static void Ask(GameEngine e, GameState s, string id, string target, bool attack)
    {
        var count = s.Cards[id].Counters.GetValueOrDefault(Boost); var power = attack ? "attack" : "thwart";
        var options = Box.ReadyShield(e, s, id).Select(c => (c, $"Exhaust {e.TargetName(s, c)} (+1)", new List<Effect> { new(EffectKind.Chosen, id, target, Detail: power, Cards: [c]) })).ToList();
        options.Insert(0, ("done", count == 0 ? "Exhaust none" : $"Done (+{count})", [new(EffectKind.Chosen, id, target, Detail: power, Cards: [])]));
        e.Pause(s, id, $"Dum Dum Dugan {(attack ? "attacks" : "thwarts")}: exhaust up to 3 S.H.I.E.L.D. cards for +1 each?", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var attack = effect.Detail == "attack";
        if (!s.Zones[Zone.Allies].Contains(id) || !s.Cards[id].Ready) return;
        if (effect.Cards is [var card] && s.Cards[card].Ready)
        {
            Exhaust(s, card); s.Cards[id].Counters[Boost] = s.Cards[id].Counters.GetValueOrDefault(Boost) + 1;
            if (s.Cards[id].Counters[Boost] < 3 && Box.ReadyShield(e, s, id).Count > 0) { Ask(e, s, id, effect.TargetId!, attack); return; }
        }
        e.ResumeAllyPower(s, id, effect.TargetId!, attack);
    }
    public override int AllyPowerBonus(GameEngine e, GameState s, string id, bool attack) => s.Cards[id].Counters.Remove(Boost, out var n) ? n : 0;
}
// Ghost-Spider (ally). Play only if you control a [[Web-Warrior]] card. Interrupt: when she leaves play, search your deck for an
// identity-specific event and add it to your hand (shuffle).
[Card(Reflexes.Ally)]
internal sealed class GhostSpiderAlly : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Box.Yours(s).Any(c => Box.WebWarrior(e, s, c));
    public override void BeforeLeavingPlay(GameEngine e, GameState s, string id) => e.Prepend(s, Box.Offer(id, "search"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "search")
        {
            var events = s.Zones[Zone.PlayerDeck].Where(c => e.Definition(s, c).Type == "event" && DownToEarth.IdentitySpecific(e, s, c)).DistinctBy(c => s.Cards[c].DefinitionId).ToList();
            if (events.Count == 0) { Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Search", "Ghost-Spider found no identity-specific event.", id); return; }
            e.Pause(s, id, "Ghost-Spider: add an identity-specific event from your deck to your hand.", events.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "take") })).ToList());
        }
        else if (effect.Detail == "take" && s.Zones[Zone.PlayerDeck].Contains(effect.TargetId!)) { Move(s, effect.TargetId!, Zone.Hand); Shuffle(s, Zone.PlayerDeck, e.Rng); }
    }
}
// Spider-Man (Peter Parker). Requirement ([energy] [mental] [physical]). Response: after Spider-Man attacks or thwarts,
// choose another [[Web-Warrior]] character → ready that character.
[Card("27049","52022")]
internal sealed class SpiderManPeterAlly : CardScript
{
    static List<string> Others(GameEngine e, GameState s, string id) => GameEngine.FriendlyCharacters(s).Where(c => c != id && !s.Cards[c].Ready && Box.WebWarrior(e, s, c) && CanReady(s, c)).ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!Box.AttackedOrThwarted(ev, id) || Others(e, s, id).Count == 0) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Spider-Man: ready another Web-Warrior character?", "use", "Ready a Web-Warrior"), Effects: [Box.Offer(id, "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "choose")
            e.Pause(s, effect.SourceId, "Spider-Man: ready another Web-Warrior character.", Others(e, s, effect.SourceId).Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, effect.SourceId, c, Detail: "ready") })).ToList());
        else if (effect.Detail == "ready" && CanReady(s, effect.TargetId!)) Ready(s, effect.TargetId!);
    }
}
// Government Liaison. Hero Action: exhaust Government Liaison → play a [[S.H.I.E.L.D.]] card from your hand, reducing its
// resource cost by 1.
[Card("27054")]
internal sealed class GovernmentLiaison : CardScript
{
    static IEnumerable<string> Eligible(GameEngine e, GameState s) => s.Zones[Zone.Hand].Where(c =>
        e.Definition(s, c).Type != "resource" && Box.Shield(e, s, c)
        && (e.CanPlay(s, c, out var why) || why == "Insufficient available resources." && e.CanAfford(s, c, Math.Max(0, e.Cost(s, c) - 1)))
        && !(GameEngine.Script(s, c).RequiresPlayTarget && e.PlayTargets(s, c).Count != 1));
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && Eligible(e, s).Any();
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Government Liaison: play a S.H.I.E.L.D. card (1 less).", Eligible(e, s).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (s.Zones[Zone.Hand].Contains(effect.TargetId!)) e.OpenPayment(s, effect.TargetId!, 1); }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Play a S.H.I.E.L.D. card, 1 less";
}
// Sky-Destroyer. Response: after you play a [[S.H.I.E.L.D.]] card (Sky-Destroyer itself included: ruling 139), exhaust
// Sky-Destroyer → deal 2 damage to an enemy.
[Card("27055","50057")]
internal sealed class SkyDestroyer : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardPlayed || ev.SourceId is not { } card || !s.Cards.ContainsKey(card) || !Box.Shield(e, s, card)
            || !s.Zones[Zone.Supports].Contains(id) || !Controls(s, id) || !s.Cards[id].Ready || e.EnemyTargets(s).Count == 0) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Sky-Destroyer: exhaust it to deal 2 damage to an enemy?", "use", "Deal 2 damage"), Effects: [Box.Offer(id, "fire")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "fire" || !s.Cards[effect.SourceId].Ready) return;
        Exhaust(s, effect.SourceId); e.Prepend(s, new Effect(EffectKind.Target, effect.SourceId, Amount: 2, Detail: "damage"));
    }
}
// Venom (Eddie Brock). Hazard icon. Response: after you reveal an encounter card, deal 1 damage to Venom → deal damage to an
// enemy equal to the icons ([star] and [boost]) in that card's boost area (offered once the card has resolved).
[Card("27190")]
internal sealed class VenomAlly : CardScript
{
    // Snitches Get Stitches (campaign): defeated by a villain's attack, Venom and it go to the victory display.
    public override void BeforeLeavingPlay(GameEngine e, GameState s, string id) => SnitchesGetStitches.VenomLeaving(e, s, id);
    public override void OnEncounterRevealed(GameEngine e, GameState s, string id, string card)
    {
        if (s.Zones[Zone.Allies].Contains(id) && Controls(s, id) && Icons(e, s, card) > 0) e.Prepend(s, new Effect(EffectKind.Chosen, id, card, Detail: "offer"));
    }
    static int Icons(GameEngine e, GameState s, string card) => e.BoostIcons(s, card) + (e.Definition(s, card).BoostStar ? 1 : 0);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "offer")
        {
            if (!s.Zones[Zone.Allies].Contains(id) || e.EnemyTargets(s).Count == 0) return;
            var icons = Icons(e, s, effect.TargetId!);
            e.Pause(s, id, $"Venom: deal 1 damage to him to deal {icons} damage to an enemy?", [("use", $"Deal {icons} damage", [new(EffectKind.Chosen, id, effect.TargetId, icons, Detail: "strike")]), ("pass", "Pass", [])]);
        }
        else if (effect.Detail == "strike" && s.Zones[Zone.Allies].Contains(id))
            e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, id, 1), new Effect(EffectKind.Target, id, Amount: effect.Amount, Detail: "damage"));
    }
}
// Symbiote Suit. Max 1 per deck. Hazard icon. Your identity gets +1 to each of its basic powers, +1 hand size and +10 hit
// points.
[Card("27191")]
internal sealed class SymbioteSuit : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        !s.Zones[Zone.Upgrades].Contains(source) || !Controls(s, source) || target != s.Player.IdentityId ? 0 : stat switch
        {
            Stat.Attack or Stat.Thwart or Stat.Defense or Stat.Recovery or Stat.HandSize => 1,
            Stat.HitPoints => 10,
            _ => 0,
        };
}
// Energy, Genius and Strength (both precons' reprints). Max 1 per deck: a deckbuilding limit only.
[Card("27020", "27021", "27022", "27051", "27052", "27053")] internal sealed class BasicResources : CardScript;
