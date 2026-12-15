using MarvelChampions.Local.Engine.Content.CoreSet;
using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SpiderHam;

// Spider-Ham / Peter Porker (C13.3). Toon counters sit on his identity card in both forms; each one on Spider-Ham can be spent
// as a [wild] resource, a payment source of its own ("card#n": GameEngine.ResourceCard). Gesture effects are optional and need
// no choice (rulesheet, New Rule: Gesture Effects): the log names them.
internal static class Toon
{
    public const string Counter = "toon", Hero = "30001a", AlterEgo = "30001b", Set = "spiderham";
    public static int Count(GameState s) => s.Cards[s.Player.IdentityId].Counters.GetValueOrDefault(Counter);
    public static bool IsSpiderHam(GameState s) => s.Cards[s.Player.IdentityId].DefinitionId is Hero or AlterEgo;
    public static bool InHeroForm(GameState s) => IsSpiderHam(s) && s.Player.Form == Form.Hero;
    // "Place 1 toon counter on your identity": a counter of the type the identity's card defines (FFG ruling, January 26, 2026:
    // Drax's becomes a vengeance counter), past any maximum of the identity's own abilities (FFG ruling, March 2026).
    public static void Place(GameEngine e, GameState s, string source)
    {
        var identity = s.Player.IdentityId; var type = e.Identity(s).Counter ?? Counter;
        s.Cards[identity].Counters[type] = s.Cards[identity].Counters.GetValueOrDefault(type) + 1;
        Emit(s, "Counter", $"{e.DisplayName(s, identity)}: {s.Cards[identity].Counters[type]} {type} counter(s).", source, identity);
    }
    public static bool Remove(GameState s, string? identity = null)
    {
        identity ??= s.Player.IdentityId;
        if (s.Cards[identity].Counters.GetValueOrDefault(Counter) == 0) return false;
        if (--s.Cards[identity].Counters[Counter] == 0) s.Cards[identity].Counters.Remove(Counter);
        return true;
    }
    public static void Gesture(GameEngine e, GameState s, string id, string gesture) => Emit(s, "Gesture", $"{e.Definition(s, id).Name}: {gesture} (optional).", id);
    public static Trigger Offer(string id, string prompt) => new(id, AbilityType.Response, Offer: (prompt, "toon", "Place a toon counter"), Effects: [new(EffectKind.Chosen, id, Detail: "toon")]);
}
// Spider-Ham. Each toon counter on Spider-Ham can be spent as if it were a [wild] resource. Spider-Nonsense — Response: after
// Spider-Ham takes any amount of damage, place 1 toon counter on him. A toon counter placed while paying a cost cannot pay that
// same cost (FFG ruling 81: costs are paid at once, before responses).
[Card(Toon.Hero)]
internal sealed class SpiderHamHero : CardScript
{
    public override bool SpendsResourcesSeparately => true;
    // Keep the counter required by the event separate from the resources paying its cost.
    public override IEnumerable<string> ResourcesForPayment(GameEngine e, GameState s, string id, string? payingFor) =>
        ResourceAbilitySymbols(e,s,id).Skip(payingFor is not null && GameEngine.Script(s,payingFor) is Hogwashed or IDontThinkSo ? 1 : 0);
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        id == s.Player.IdentityId && s.Player.Form == Form.Hero ? Enumerable.Repeat("Wild", Toon.Count(s)) : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id)
    {
        if (Toon.Remove(s, GameEngine.ResourceCard(id))) Emit(s, "Counter", "Spider-Ham spends a toon counter as a wild resource.", GameEngine.ResourceCard(id));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.IdentityDamaged && ev.SourceId == id && id == s.Player.IdentityId && s.Player.Form == Form.Hero)
            yield return Toon.Offer(id, "Spider-Nonsense: place a toon counter on Spider-Ham?");
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "toon") Toon.Place(e, s, effect.SourceId); }
    public override CardPresentation Presentation => new(OfferDescription: "Place 1 toon counter on Spider-Ham.",
        ResourceAbility: new("Wild", "Spend a toon counter as a wild resource.", "Requires hero form and a toon counter."));
}
// Peter Porker. Cartoon Power — Response: after you make a basic recovery, place 1 toon counter on Peter Porker. (He cannot
// recover at full health to place one: FFG ruling 12, May 2023.)
[Card(Toon.AlterEgo)]
internal sealed class PeterPorker : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.Recovered && ev.SourceId == id && id == s.Player.IdentityId)
            yield return Toon.Offer(id, "Cartoon Power: place a toon counter on Peter Porker?");
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "toon") Toon.Place(e, s, effect.SourceId); }
    public override CardPresentation Presentation => new(OfferDescription: "Place 1 toon counter on Peter Porker.");
}
// Captain Americat. Response: after Captain Americat enters play, give someone a high five. Place 1 toon counter on your
// identity and shuffle 1 Spider-Ham card from your discard pile into your deck.
[Card("30002")]
internal sealed class CaptainAmericat : CardScript
{
    static List<string> SpiderHamCards(GameEngine e, GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s, c).SetCode == Toon.Set).ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Allies].Contains(id))
            yield return new(id, AbilityType.Response, Offer: ("Captain Americat: place a counter on your identity and shuffle a Spider-Ham card back?", "use", "High five!"),
                Effects: [new(EffectKind.Chosen, id, Detail: "five")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "five")
        {
            Toon.Gesture(e, s, id, "give someone a high five");
            Toon.Place(e, s, id);
            var cards = SpiderHamCards(e, s);
            if (cards.Count == 1) Shuffled(e, s, id, cards[0]);
            else if (cards.Count > 1)
                e.Pause(s, id, "Captain Americat: shuffle a Spider-Ham card from your discard pile into your deck.", cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "shuffle") })).ToList());
        }
        else if (effect.Detail == "shuffle" && SpiderHamCards(e, s).Contains(effect.TargetId!)) Shuffled(e, s, id, effect.TargetId!);
    }
    static void Shuffled(GameEngine e, GameState s, string id, string card)
    {
        Move(s, card, Zone.PlayerDeck); Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Shuffle", $"Captain Americat shuffles {e.Definition(s, card).Name} into your deck.", id, card);
    }
}
// Ham It Up. Hero Action (thwart): remove 1 threat from a scheme for each toon counter on Spider-Ham (one scheme: FFG ruling,
// September 2024, on "for each").
[Card("30003")]
internal sealed class HamItUp : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Confused(s, id)) return;
        var amount = Toon.IsSpiderHam(s) ? Toon.Count(s) : 0;
        if (amount > 0) e.QueueTarget(s, id, EffectKind.RemoveThreat, amount, "scheme");
        else Emit(s, "Thwart", "Ham It Up: no toon counters, no threat removed.", id);
    }
}
// Hogwashed. Hero Action: remove 1 toon counter from Spider-Ham → loudly read this card's flavor text. Choose to either deal 5
// damage to a minion or remove 5 threat from a side scheme.
[Card("30004")]
internal sealed class Hogwashed : CardScript
{
    static List<string> Minions(GameEngine e, GameState s) => e.EnemyTargets(s).Where(t => s.Zones[Zone.Minions].Contains(t)).ToList();
    static List<string> Schemes(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Where(t => s.Zones[Zone.SideSchemes].Contains(t)).ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Toon.InHeroForm(s) && Toon.Count(s) > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!Toon.Remove(s)) return;
        Toon.Gesture(e, s, id, "loudly read this card's flavor text");
        var choices = Minions(e, s).Select(m => (m, $"Deal 5 damage to {e.TargetName(s, m)}", new List<Effect> { new(EffectKind.Damage, id, m, 5, Detail: "damage") }))
            .Concat(Schemes(e, s, id).Select(c => (c, $"Remove 5 threat from {e.TargetName(s, c)}", new List<Effect> { new(EffectKind.RemoveThreat, id, c, 5) }))).ToList();
        if (choices.Count > 0) e.Pause(s, id, "Hogwashed: deal 5 damage to a minion or remove 5 threat from a side scheme.", choices);
        else Emit(s, "Event", "Hogwashed: no minion or side scheme.", id);
    }
}
// "I Don't Think So!". Hero Interrupt: when you reveal a card from the encounter deck, remove 1 toon counter from Spider-Ham →
// say "I don't think so!" in your best Spider-Ham voice. Cancel the effects of that card and discard it (its surge too).
[Card("30005")]
internal sealed class IDontThinkSo : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EncounterReveal && Toon.InHeroForm(s) && Toon.Count(s) > 0 && s.Cards.TryGetValue(w.SourceId, out var card) && card.OwnerId == "encounter";
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (!Toon.Remove(s)) return false;
        Toon.Gesture(e, s, id, "say \"I don't think so!\" in your best Spider-Ham voice");
        s.Cards[w.SourceId].Counters["internal:effects-cancelled"] = 1;
        Emit(s, "Cancel", $"\"I Don't Think So!\" cancels {e.Definition(s, w.SourceId).Name}.", id, w.SourceId);
        return false;
    }
}
// Petulant Pig. Hero Action: stick your tongue out at the villain. The villain attacks you. Draw 3 cards.
[Card("30006")]
internal sealed class PetulantPig : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        Toon.Gesture(e, s, id, "stick your tongue out at the villain");
        var effects = new List<Effect>();
        if (GameEngine.VillainsInPlay(s).Any()) effects.Add(new(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack"));
        effects.Add(new(EffectKind.Draw, id, Amount: 3));
        e.Prepend(s, [.. effects]);
    }
}
// Swinging Web Pig. Hero Action (attack): deal 6 damage to an enemy. Confuse that enemy (the enemy the damage targeted, whether
// or not it took it: FFG ruling, November 2022).
[Card("30007")]
internal sealed class SwingingWebPig() : AttackEvent(6)
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id)) return;
        if (target is not null) s.Queue.AddRange(Hit(id, target));
        else s.Queue.Add(new(EffectKind.Chosen, id, Detail: "target"));
    }
    static List<Effect> Hit(string id, string target) => [new(EffectKind.Damage, id, target, 6, Detail: "attack"), new(EffectKind.Chosen, id, target, Detail: "confuse")];
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "target" && PlayTargets(e, s, id) is { Count: > 0 } targets)
            e.Pause(s, id, "Swinging Web Pig: choose a target.", targets.Select(t => (t, e.TargetName(s, t), Hit(id, t))).ToList());
        else if (effect.Detail == "confuse" && e.EnemyTargets(s).Contains(effect.TargetId!))
        {
            e.EnemyStatus(s, effect.TargetId!).Confused = 1;
            Emit(s, "Status", $"Swinging Web Pig confuses {e.TargetName(s, effect.TargetId!)}.", id, effect.TargetId);
        }
    }
}
// The Daily Beagle. Alter-Ego Action: exhaust The Daily Beagle → place 1 toon counter on Peter Porker.
[Card("30008")]
internal sealed class TheDailyBeagle : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && Toon.IsSpiderHam(s) && s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Place 1 toon counter on Peter Porker";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) => Toon.Place(e, s, id);
}
// Cartoon Physics. Interrupt: when your identity would take any amount of damage, discard this card → wiggle your body and
// prevent all but 1 of that damage.
[Card("30009")]
internal sealed class CartoonPhysics : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.TargetId == s.Player.IdentityId && w.Amount > 1 && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id);
        Toon.Gesture(e, s, id, "wiggle your body");
        Emit(s, "Prevent", $"Cartoon Physics prevents {w.Amount - 1} damage.", id);
        w.Amount = 1;
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Discard Cartoon Physics: prevent all but 1 of that damage.");
}
// Huge Wooden Hammer. Spider-Ham gets +1 ATK. Hero Interrupt: when Spider-Ham makes a basic attack, exhaust Huge Wooden Hammer
// and remove 1 toon counter from Spider-Ham → Spider-Ham gets +2 ATK for that attack. That attack gains overkill.
[Card("30010")]
internal sealed class HugeWoodenHammer : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && target == s.Player.IdentityId && Toon.IsSpiderHam(s) && s.Zones[Zone.Upgrades].Contains(source) && Controls(s, source) ? 1 : 0;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPower && w.Detail == "attack" && Toon.InHeroForm(s) && Toon.Count(s) > 0 && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && s.Cards[id].Ready;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (!Toon.Remove(s)) return false;
        Exhaust(s, id); w.Amount += 2; w.Overkill = true;
        Emit(s, "Interrupt", "Huge Wooden Hammer: +2 ATK and overkill for this attack.", id);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust and spend a toon counter: +2 ATK and overkill for this attack.");
}
// Organic Webbing. Spider-Ham gets +1 THW. Hero Action: exhaust Organic Webbing and remove 1 toon counter from Spider-Ham →
// ready Spider-Ham. He gains the [[Aerial]] trait until the end of the phase.
[Card("30011")]
internal sealed class OrganicWebbing : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Thwart && target == s.Player.IdentityId && Toon.IsSpiderHam(s) && s.Zones[Zone.Upgrades].Contains(source) && Controls(s, source) ? 1 : 0;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        Toon.InHeroForm(s) && Toon.Count(s) > 0 && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && s.Cards[id].Ready;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Spend a toon counter: ready Spider-Ham; he is Aerial this phase";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (!Toon.Remove(s)) return;
        var identity = s.Player.IdentityId;
        if (CanReady(s, identity)) Ready(s, identity);
        GameEngine.AddLastingEffect(s, new(LastingKind.Trait, id, 0, Expiry.EndOfPhase, identity, Trait: "Aerial"));
        Emit(s, "Ready", "Organic Webbing: Spider-Ham readies and is Aerial until the end of the phase.", id, identity);
    }
}
// "I Really Want a Hot Dog!". Give to the Peter Porker player. You may flip to alter-ego form. Choose: exhaust Peter Porker and
// remove 1 toon counter from him → remove this card from the game; or you are stunned (if you already are, this card gains
// surge). Discard this obligation.
[Card("30024")]
internal sealed class IReallyWantAHotDog : ObligationCard
{
    protected override bool RemoveAvailable(GameEngine e, GameState s) => Toon.Count(s) > 0;
    protected override string RemoveLabel(GameEngine e, GameState s, string id) => "Exhaust Peter Porker and remove a toon counter: remove this card from the game";
    protected override void Remove(GameEngine e, GameState s, string id) { Toon.Remove(s); base.Remove(e, s, id); }
    protected override string ConsequenceLabel => "You are stunned";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Stunned > 0) { e.Surge(s, id); return; }
        s.Player.Status.Stunned = 1; Emit(s, "Status", "\"I Really Want a Hot Dog!\": you are stunned.", id);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Kind != EffectKind.Chosen) base.HandleEffect(e, s, effect); }
}
