using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Nebula;

// Nebula (MC22, Justice starter). Technique upgrades have a constant ability while Nebula is in hero form and a "Special"
// ability that Combat Protocols, Lethal Intent, Combat Ready and the Gamora ally resolve. A Special that cannot resolve,
// or that a stunned or confused status card replaces, does not count as resolved: Combat Protocols does not discard that
// Technique (FFG rulings 71, July 2022, and October 18, 2024). A Special's "(attack)" or "(thwart)" is Nebula's.
internal static class Techniques
{
    public const string Trait = "Technique";
    const string Resolved = "internal:special-resolved";
    public static bool Is(GameEngine e, GameState s, string id) => e.HasTrait(s, id, Trait);
    public static List<string> Controlled(GameEngine e, GameState s) => s.Zones[Zone.Upgrades].Where(c => Is(e, s, c) && Controls(s, c)).ToList();
    // The Technique's controller is in hero form (its constant ability).
    public static bool Active(GameState s, string id, out PlayerState owner)
    {
        owner = s.Players.FirstOrDefault(p => p.Id == (s.Cards[id].ControllerId ?? s.Cards[id].OwnerId))!;
        return owner is { Form: Form.Hero } && s.Zones[Zone.Upgrades].Contains(id);
    }
    // Resolve the Specials of `techniques` in the order the player chooses; `discard` then discards those that resolved.
    public static void ResolveInOrder(GameEngine e, GameState s, string source, List<string> techniques, bool discard)
    {
        foreach (var t in techniques) s.Cards[t].Counters.Remove(Resolved);
        Next(e, s, source, techniques, techniques, discard);
    }
    static void Next(GameEngine e, GameState s, string source, List<string> left, List<string> all, bool discard)
    {
        left = left.Where(t => s.Zones[Zone.Upgrades].Contains(t)).ToList();
        var finish = new Effect(EffectKind.Chosen, source, Detail: "techniques-done", Amount: discard ? 1 : 0, Cards: all);
        if (left.Count == 0) { e.Prepend(s, finish); return; }
        // Amount packs the discard flag (bit 0) and how many of Cards are still to resolve (the rest are all of them).
        List<Effect> Step(string t) { var rest = left.Where(x => x != t).ToList(); return [new(EffectKind.Chosen, t, Detail: "special"), new(EffectKind.Chosen, source, Detail: "techniques-next", Amount: rest.Count * 2 + (discard ? 1 : 0), Cards: [.. rest, .. all])]; }
        if (left.Count == 1) { e.Prepend(s, [.. Step(left[0])]); return; }
        e.Pause(s, source, e.Definition(s, source).Name + ": choose the next Technique's Special to resolve.", left.Select(t => (t, e.Definition(s, t).Name, Step(t))).ToList());
    }
    // A source script's continuation; true when the effect was one of these.
    public static bool Continue(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "techniques-next")
        {
            var split = effect.Amount / 2;
            Next(e, s, effect.SourceId, effect.Cards!.Take(split).ToList(), effect.Cards!.Skip(split).ToList(), effect.Amount % 2 == 1);
            return true;
        }
        if (effect.Detail != "techniques-done") return false;
        foreach (var t in effect.Cards!)
            if (s.Cards[t].Counters.Remove(Resolved) && effect.Amount == 1 && s.Zones[Zone.Upgrades].Contains(t)) e.Discard(s, t);
        return true;
    }
    public static void MarkResolved(GameState s, string id) => s.Cards[id].Counters[Resolved] = 1;
}

// A Technique upgrade: Special (the script's own effects), and its hero-form constant ability in each subclass.
internal abstract class Technique : CardScript
{
    // Starts the Special; returns false when it cannot resolve (or a status card replaced it).
    protected abstract bool Special(GameEngine e, GameState s, string id);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "special") { if (s.Zones[Zone.Upgrades].Contains(effect.SourceId) && Special(e, s, effect.SourceId)) Techniques.MarkResolved(s, effect.SourceId); return; }
        Step(e, s, effect);
    }
    protected virtual void Step(GameEngine e, GameState s, Effect effect) { }
    protected static bool Hero(GameState s, string id, string target, out PlayerState owner) => Techniques.Active(s, id, out owner) && owner.IdentityId == target;
}

// Combat Protocols — Forced Response: after your turn begins, resolve the "Special" ability on each Technique upgrade you
// control, then discard each Technique upgrade resolved this way.
[Card("22001a")]
internal sealed class NebulaHero : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.PlayerTurnBegan || s.Player.IdentityId != id || s.Player.Form != Form.Hero || Techniques.Controlled(e, s).Count == 0) yield break;
        yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "protocols")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "protocols") { Techniques.ResolveInOrder(e, s, effect.SourceId, Techniques.Controlled(e, s), discard: true); return; }
        Techniques.Continue(e, s, effect);
    }
}
// Cybernetic Upgrades — Response: after you play a Technique upgrade, draw 2 cards. (Limit once per round.)
[Card("22001b")]
internal sealed class NebulaAlterEgo : CardScript
{
    static string Limit(GameState s) => "cybernetic-upgrades:" + s.Player.Id;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.Amount != 1 || s.Player.IdentityId != id || ev.SourceId is null || !Techniques.Is(e, s, ev.SourceId) || !Controls(s, ev.SourceId)
            || s.RoundUses.GetValueOrDefault(Limit(s)) > 0) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Cybernetic Upgrades: draw 2 cards?", "draw", "Draw 2 cards"), Effects: [new(EffectKind.Chosen, id, Detail: "draw")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "draw" || s.RoundUses.GetValueOrDefault(Limit(s)) > 0) return;
        UseLimit(s.RoundUses, Limit(s)); e.DrawCards(s, 2);
    }
}

// Gamora (ally). Response: after you play Gamora, choose a Technique upgrade you control, then resolve its "Special" ability.
[Card("22002")]
internal sealed class GamoraAlly : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.Amount != 1 || ev.SourceId != id || Techniques.Controlled(e, s).Count == 0) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Gamora: resolve a Technique's Special?", "special", "Resolve a Special"), Effects: [new(EffectKind.Chosen, id, Detail: "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "choose")
        {
            var techniques = Techniques.Controlled(e, s);
            if (techniques.Count > 0) e.Pause(s, effect.SourceId, "Gamora: choose a Technique upgrade.", techniques.Select(t => (t, e.Definition(s, t).Name, new List<Effect> { new(EffectKind.Chosen, t, Detail: "special") })).ToList());
        }
    }
}
// Nebula's Ship. Resource: exhaust Nebula's Ship → generate a [wild] resource.
[Card("22003")]
internal sealed class NebulasShip : CardScript
{
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => s.Cards[id].Ready ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
}

// Cutthroat Ambition. While Nebula is in hero form, her attacks gain piercing and overkill. Special (thwart): remove 3 threat
// from a scheme (as much as the scheme has: FFG ruling 71).
[Card("22004")]
internal sealed class CutthroatAmbition : Technique
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword is Keyword.Piercing or Keyword.Overkill && Hero(s, source, target, out _) ? 1 : 0;
    protected override bool Special(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); return false; }
        if (e.SchemeTargets(s, s.Player.IdentityId).Count == 0) return false;
        e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 3, Detail: "scheme"));
        return true;
    }
}
// Evasive Maneuvering. While in hero form, Nebula ignores the guard keyword, the patrol keyword, and the crisis icon.
// Special: choose to either stun or confuse an enemy.
[Card("22005")]
internal sealed class EvasiveManeuvering : Technique
{
    public override bool IdentityIgnores(GameEngine e, GameState s, string id, string what) =>
        what is "guard" or "patrol" or "crisis" && Techniques.Active(s, id, out var owner) && owner == s.Player;
    protected override bool Special(GameEngine e, GameState s, string id)
    {
        var enemies = e.EnemyTargets(s);
        if (enemies.Count == 0) return false;
        e.Pause(s, id, "Evasive Maneuvering: stun or confuse an enemy.",
            enemies.SelectMany(t => new[] { (t + ":stun", "Stun " + e.TargetName(s, t), new List<Effect> { new(EffectKind.Stun, id, t) }), (t + ":confuse", "Confuse " + e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, Detail: "confuse") }) }).ToList());
        return true;
    }
    protected override void Step(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "confuse" && e.EnemyTargets(s).Contains(effect.TargetId!)) { e.EnemyStatus(s, effect.TargetId!).Confused = 1; Emit(s, "Status", "Confused " + e.TargetName(s, effect.TargetId!) + ".", effect.SourceId, effect.TargetId); }
    }
}
// Unyielding Persistence. While in hero form, Nebula gets +1 THW, +1 ATK, and gains stalwart. Special: give Nebula a tough
// status card (not resolved while she already has one: FFG ruling 71).
[Card("22006")]
internal sealed class UnyieldingPersistence : Technique
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat is Stat.Thwart or Stat.Attack && Hero(s, source, target, out _) ? 1 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Stalwart && Hero(s, source, target, out _) ? 1 : 0;
    protected override bool Special(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Tough > 0) return false;
        s.Player.Status.Tough = 1; Emit(s, "Status", "Unyielding Persistence: Nebula gains a tough status card.", id);
        return true;
    }
}
// Weapons Master. While in hero form, Nebula gains retaliate 1. Special (attack): deal 4 damage to an enemy.
[Card("22007")]
internal sealed class WeaponsMaster : Technique
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && Hero(s, source, target, out _) ? 1 : 0;
    protected override bool Special(GameEngine e, GameState s, string id)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); return false; }
        var targets = e.EnemyTargets(s, true);
        if (targets.Count == 0) return false;
        e.Pause(s, id, "Weapons Master: deal 4 damage to an enemy.", targets.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Damage, s.Player.IdentityId, t, 4, Detail: "attack") })).ToList());
        return true;
    }
}
// Wide Stance. While Nebula is in hero form, reduce the amount of damage she takes from each attack by 1 (after a tough
// status card: FFG ruling 83). Special: look at the top 3 cards of the encounter deck. Discard 1 and put the others back in
// any order.
[Card("22008")]
internal sealed class WideStance : Technique
{
    public override int FriendlyAttackDamageReduction(GameEngine e, GameState s, string id, string target) => Hero(s, id, target, out _) ? 1 : 0;
    static List<string> Top(GameState s) => GameEngine.EncounterPile(s, Zone.EncounterDeck, s.Villain.Pile).Take(3).ToList();
    protected override bool Special(GameEngine e, GameState s, string id)
    {
        var top = Top(s);
        if (top.Count == 0) return false;
        e.Pause(s, id, "Wide Stance: discard one of the top encounter cards.", top.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "discard", Cards: top.Where(x => x != c).ToList()) })).ToList());
        return true;
    }
    protected override void Step(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "discard":
                Move(s, effect.TargetId!, Zone.EncounterDiscard); Emit(s, "Discard", "Wide Stance discarded " + e.Definition(s, effect.TargetId!).Name + ".", effect.TargetId);
                var rest = effect.Cards ?? [];
                if (rest.Count == 2 && e.Definition(s, rest[0]).Name != e.Definition(s, rest[1]).Name)
                    e.Pause(s, id, "Wide Stance: choose the card to put on top.", rest.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "top", Cards: rest) })).ToList());
                return;
            case "top":
                var deck = s.Zones[Zone.EncounterDeck]; int first = deck.IndexOf(effect.Cards![0]), second = deck.IndexOf(effect.Cards[1]);
                if (first < 0 || second < 0) return;
                var chosen = effect.TargetId!; var other = effect.Cards.Single(c => c != chosen);
                deck[Math.Min(first, second)] = chosen; deck[Math.Max(first, second)] = other; return;
        }
    }
}
// Combat Ready. Alter-Ego Action: choose one: shuffle up to 2 Technique upgrades from your discard pile into your deck; or
// discard cards from the top of your deck until you discard a Technique upgrade, put that upgrade into play, then resolve
// its "Special" ability.
[Card("22009")]
internal sealed class CombatReady : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var options = new List<(string, string, List<Effect>)>();
        if (s.Zones[Zone.PlayerDiscard].Any(c => Techniques.Is(e, s, c))) options.Add(("shuffle", "Shuffle up to 2 Techniques from your discard pile into your deck", [new(EffectKind.Chosen, id, Detail: "shuffle")]));
        options.Add(("dig", "Discard until a Technique, put it into play and resolve its Special", [new(EffectKind.Chosen, id, Detail: "dig")]));
        e.Pause(s, id, "Combat Ready: choose one.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "shuffle":
                var discarded = s.Zones[Zone.PlayerDiscard].Where(c => Techniques.Is(e, s, c)).ToList();
                if (discarded.Count <= 2) { Shuffle(discarded); return; }
                e.PauseMulti(s, id, "Combat Ready: shuffle up to 2 Techniques into your deck.", discarded.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "back") })).ToList(), 1, 2);
                return;
            case "back": Shuffle([effect.TargetId!]); return;
            case "dig":
                string? found = null;
                while (found is null && e.EnsurePlayerDeck(s))
                {
                    var top = s.Zones[Zone.PlayerDeck][0]; Move(s, top, Zone.PlayerDiscard);
                    if (Techniques.Is(e, s, top)) found = top;
                    if (s.Zones[Zone.PlayerDeck].Count == 0 && found is null && s.Zones[Zone.PlayerDiscard].All(c => !Techniques.Is(e, s, c) || c == top)) break;
                }
                if (found is null) { Emit(s, "Discard", "Combat Ready found no Technique.", id); return; }
                Move(s, found, Zone.Upgrades); s.Cards[found].Ready = true; e.EntersPlay(s, found);
                Emit(s, "Upgrade", "Combat Ready puts " + e.Definition(s, found).Name + " into play.", found);
                e.Prepend(s, new Effect(EffectKind.Chosen, found, Detail: "special"));
                return;
        }
        void Shuffle(List<string> cards)
        {
            foreach (var c in cards.Where(c => s.Zones[Zone.PlayerDiscard].Contains(c))) Move(s, c, Zone.PlayerDeck);
            Operations.Shuffle(s, Zone.PlayerDeck, e.Rng);
            Emit(s, "Shuffle", $"Combat Ready shuffles {cards.Count} Technique(s) into the deck.", id);
        }
    }
}
// Lethal Intent (cost X). Hero Action: choose up to X Technique upgrades you control. Resolve each of their "Special"
// abilities (in the order of your choice).
[Card("22010")]
internal sealed class LethalIntent : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var cost = s.Cards[id].Counters.GetValueOrDefault("internal:cost"); s.Cards[id].Counters.Remove("internal:cost");
        var x = Math.Max(0, symbols.Count - cost);
        Emit(s, "Spend", $"Lethal Intent: X is {x}.", id, amount: x);
        var techniques = Techniques.Controlled(e, s);
        if (x == 0 || techniques.Count == 0) return;
        // "Up to X" in an effect may choose none (user's decision, 2026-10-22; Q3.3 P20).
        e.PauseMulti(s, id, $"Lethal Intent: choose up to {x} Technique upgrades.", techniques.Select(t => (t, e.Definition(s, t).Name, new List<Effect> { new(EffectKind.Chosen, id, t, Detail: "pick") })).ToList(), 0, x);
        s.Queue.Insert(0, new Effect(EffectKind.Chosen, id, Detail: "picked"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "pick") { s.Cards[id].Counters["pick:" + effect.TargetId] = 1; return; }
        if (effect.Detail == "picked")
        {
            var picked = s.Cards[id].Counters.Keys.Where(k => k.StartsWith("pick:", StringComparison.Ordinal)).Select(k => k[5..]).ToList();
            foreach (var k in picked) s.Cards[id].Counters.Remove("pick:" + k);
            Techniques.ResolveInOrder(e, s, id, picked, discard: false);
            return;
        }
        Techniques.Continue(e, s, effect);
    }
}
