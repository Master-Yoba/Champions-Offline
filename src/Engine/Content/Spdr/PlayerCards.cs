using MarvelChampions.Local.Engine.Content.SinisterMotives;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Spdr;

// The SP//dr pack's aspect and basic cards (C13.4): Protection Web-Warrior and Tech cards, two basic Web-Warrior allies, cards
// for identities with 14 printed hit points, and Clarity of Purpose (Leadership). Energy Barrier is a reprint (its
// original's script).
internal static class Pack
{
    // Characters you control with the [[Web-Warrior]] trait: your identity and allies.
    public static List<string> WebWarriorCharacters(GameEngine e, GameState s) =>
        s.Zones[Zone.Allies].Where(c => Controls(s, c)).Prepend(s.Player.IdentityId).Where(c => Box.WebWarrior(e, s, c)).ToList();
    // "Play only if your identity has at least 14 printed hit points" (SP//dr's cards: both identity cards print 14).
    public static bool Sturdy(GameEngine e, GameState s) => e.Definition(s, s.Player.IdentityId).Health >= 14;
}
// Daredevil. Response: after Daredevil defends against an attack, move 1 damage from him to the attacking enemy (the damage is
// dealt to it: RR Move).
[Card("31014")]
internal sealed class DaredevilAlly : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.TargetId != id || ev.SourceId is not { } enemy || !s.Zones[Zone.Allies].Contains(id) || s.Cards[id].Damage == 0 || !e.EnemyTargets(s).Contains(enemy)) yield break;
        yield return new(id, AbilityType.Response, Offer: ($"Daredevil: move 1 damage from him to {e.TargetName(s, enemy)}?", "move", "Move 1 damage"), Effects: [new(EffectKind.Chosen, id, enemy, Detail: "move")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail != "move" || !s.Zones[Zone.Allies].Contains(id) || s.Cards[id].Damage == 0 || !e.EnemyTargets(s).Contains(effect.TargetId!)) return;
        s.Cards[id].Damage--;
        Emit(s, "Move", $"Daredevil moves 1 damage to {e.TargetName(s, effect.TargetId!)}.", id, effect.TargetId);
        e.Prepend(s, new Effect(EffectKind.Damage, id, effect.TargetId, 1, Detail: "damage"));
    }
}
// Spider-Man Noir. X is the number of facedown cards attached to him (his printed X is a correction to 0). Response: after you
// resolve a treachery, if you control another [[Web-Warrior]] card, attach that treachery facedown here (to a maximum of 3):
// only one some of whose effects resolved (FFG ruling 150). Facedown cards are out of play; they go to the encounter discard
// pile with him.
[Card("31015")]
internal sealed class SpiderManNoir : CardScript
{
    static int Held(GameState s, string id) => s.Zones[Zone.Captured].Count(c => s.Cards[c].AttachedTo == id);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat is Stat.Attack or Stat.Thwart && source == target && s.Zones[Zone.Allies].Contains(source) ? Held(s, source) : 0;
    public override bool DiscardCapturedOnLeave => true;
    public override bool TakesResolvedTreachery(GameEngine e, GameState s, string id, string card)
    {
        if (!s.Zones[Zone.Allies].Contains(id) || !Controls(s, id) || Held(s, id) >= 3 || !Box.Yours(s).Any(c => c != id && Box.WebWarrior(e, s, c))) return false;
        Move(s, card, Zone.Captured); s.Cards[card].AttachedTo = id;
        Emit(s, "Attach", $"Spider-Man Noir takes {e.Definition(s, card).Name} facedown ({Held(s, id)}).", id, card);
        return true;
    }
}
// Repurpose. Hero Action: discard a [[Tech]] upgrade you control → ready your hero and choose THW, ATK or DEF. Until the end of
// the round, your hero gets +X to the chosen power, X being that upgrade's printed cost.
[Card("31016")]
internal sealed class Repurpose : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Upgrades].Where(c => Controls(s, c) && e.HasTrait(s, c, "Tech") && !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (target is null || !PlayTargets(e, s, id).Contains(target)) return;
        var x = Math.Max(0, e.Definition(s, target).Cost);
        e.Discard(s, target);
        if (!s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId)) Ready(s, s.Player.IdentityId);
        e.Pause(s, id, $"Repurpose: your hero gets +{x} to a power this round.", new[] { (Stat.Thwart, "THW"), (Stat.Attack, "ATK"), (Stat.Defense, "DEF") }
            .Select(p => (p.Item2.ToLowerInvariant(), $"+{x} {p.Item2}", new List<Effect> { new(EffectKind.Chosen, id, s.Player.IdentityId, x, Detail: p.Item2) })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var stat = effect.Detail switch { "THW" => Stat.Thwart, "ATK" => Stat.Attack, _ => Stat.Defense };
        if (effect.Amount > 0) GameEngine.AddLastingEffect(s, new(LastingKind.StatModifier, effect.SourceId, effect.Amount, Expiry.EndOfRound, effect.TargetId, stat));
        Emit(s, "Lasting", $"Repurpose: +{effect.Amount} {effect.Detail} until the end of the round.", effect.SourceId);
    }
}
// Thwip Thwip!. Hero Action: deal 1 damage to a [[Web-Warrior]] character you control → place a total of 2 stun status cards on
// up to 2 enemies. The damage is paid even when prevented (FFG ruling 152); a toon counter it gives cannot pay for it (81).
[Card("31017")]
internal sealed class ThwipThwip : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => Pack.WebWarriorCharacters(e, s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        target ??= PlayTargets(e, s, id).FirstOrDefault();
        if (target is null) return;
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, target, 1), new Effect(EffectKind.Chosen, id, Amount: 2, Detail: "stun"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "stun" && effect.Amount > 0 && e.EnemyTargets(s).Count > 0)
            e.Pause(s, id, $"Thwip Thwip!: place a stun status card on an enemy ({effect.Amount} left).",
                [.. e.EnemyTargets(s).Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, effect.Amount, Detail: "stunned") })), ("pass", "Stop", [])]);
        else if (effect.Detail == "stunned" && e.EnemyTargets(s).Contains(effect.TargetId!))
        {
            e.EnemyStatus(s, effect.TargetId!).Stunned = 1;
            Emit(s, "Status", $"Thwip Thwip! stuns {e.TargetName(s, effect.TargetId!)}.", id, effect.TargetId);
            if (effect.Amount > 1) e.Prepend(s, new Effect(EffectKind.Chosen, id, Amount: effect.Amount - 1, Detail: "stun"));
        }
    }
}
// Forcefield Generator. Uses (6 energy counters). Max 1 per player. Forced Interrupt: when you would take any amount of damage,
// remove that many energy counters from here; prevent 1 of that damage for each one removed (as much as it can: FFG ruling
// 241), after a tough status card (RR Status Cards).
[Card("31019")]
internal sealed class ForcefieldGenerator : CardScript
{
    const string Energy = "energy";
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => !s.Zones[Zone.Upgrades].Any(c => c != id && Controls(s, c) && s.Cards[c].DefinitionId == s.Cards[id].DefinitionId);
    public override int ForcedIdentityDamagePrevention(GameEngine e, GameState s, string id, int amount)
    {
        if (!s.Zones[Zone.Upgrades].Contains(id) || !Controls(s, id)) return 0;
        var prevented = Math.Min(amount, s.Cards[id].Counters.GetValueOrDefault(Energy));
        if (prevented == 0) return 0;
        Emit(s, "Prevent", $"Forcefield Generator prevents {prevented} damage.", id);
        for (var i = 0; i < prevented; i++) e.SpendCounter(s, id, Energy);
        return prevented;
    }
}
// Spider-Tingle. Interrupt: when you would reveal an encounter card, deal 1 damage to a [[Web-Warrior]] character you control →
// if that card is a treachery, cancel its "When Revealed" effects and discard Spider-Tingle. Its cost is paid even when the
// damage is prevented (FFG ruling 152).
[Card("31020")]
internal sealed class SpiderTingle : CardScript
{
    public override bool BeforeEncounterReveal(GameEngine e, GameState s, string id, string card)
    {
        if (!s.Zones[Zone.Upgrades].Contains(id) || !Controls(s, id) || Pack.WebWarriorCharacters(e, s) is not { Count: > 0 } characters) return false;
        e.Pause(s, id, "Spider-Tingle: deal 1 damage to a Web-Warrior character you control before you reveal the encounter card?",
            [.. characters.Select(c => (c, $"1 damage to {e.TargetName(s, c)}", new List<Effect> { new(EffectKind.DamageFriendly, id, c, 1), new(EffectKind.Chosen, id, card, Detail: "tingle") })), ("pass", "Pass", [])]);
        return true;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var card = effect.TargetId!;
        if (effect.Detail != "tingle") return;
        if (e.Definition(s, card).Type != "treachery") { Emit(s, "Look", $"Spider-Tingle: {e.Definition(s, card).Name} is no treachery.", id, card); return; }
        s.Cards[card].Counters["internal:effects-cancelled"] = 1;
        Emit(s, "Cancel", $"Spider-Tingle cancels {e.Definition(s, card).Name}'s When Revealed effects.", id, card);
        if (s.Zones[Zone.Upgrades].Contains(id)) e.Discard(s, id);
    }
}
// Spider-Ham (ally). Play only if you control a [[Web-Warrior]] card. [star] Forced Response: after Spider-Ham attacks or
// thwarts, discard the top card of the encounter deck; 1 damage to him for each boost icon discarded this way.
[Card("31021")]
internal sealed class SpiderHamAlly : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Box.Yours(s).Any(c => Box.WebWarrior(e, s, c));
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!Box.AttackedOrThwarted(ev, id) || !s.Zones[Zone.Allies].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            var icons = e.DiscardEncounterCards(s, 1).Sum(c => e.BoostIcons(s, c));
            Emit(s, "Discard", $"Spider-Ham discards the top encounter card: {icons} boost icon(s).", id);
            if (icons > 0 && s.Zones[Zone.Allies].Contains(id)) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, id, icons));
        });
    }
}
// Spider-Man (basic ally). Play only if you control a [[Web-Warrior]] card. Response: after you play Spider-Man from your hand,
// ready an upgrade you control. If that upgrade has the [[Tech]] trait, draw 1 card.
[Card("31022")]
internal sealed class SpiderManBasicAlly : CardScript
{
    static List<string> Exhausted(GameState s) => s.Zones[Zone.Upgrades].Where(c => Controls(s, c) && !s.Cards[c].Ready && CanReady(s, c)).ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Box.Yours(s).Any(c => Box.WebWarrior(e, s, c));
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && ev.Amount == 1 && s.Zones[Zone.Allies].Contains(id) && Exhausted(s).Count > 0)
            yield return new(id, AbilityType.Response, Offer: ("Spider-Man: ready an upgrade you control?", "use", "Ready an upgrade"), Effects: [new(EffectKind.Chosen, id, Detail: "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "choose" && Exhausted(s).Count > 0)
            e.Pause(s, id, "Spider-Man: ready an upgrade you control.", Exhausted(s).Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "ready") })).ToList());
        else if (effect.Detail == "ready" && Exhausted(s).Contains(effect.TargetId!))
        {
            Ready(s, effect.TargetId!);
            var tech = e.HasTrait(s, effect.TargetId!, "Tech");
            if (tech) e.DrawCards(s, 1);
            Emit(s, "Ready", $"Spider-Man readies {e.Definition(s, effect.TargetId!).Name}{(tech ? " and draws 1 card" : "")}.", id, effect.TargetId);
        }
    }
}
// Limitless Stamina. Play only if your identity has at least 14 printed hit points. Hero Action: ready your hero.
[Card("31023")]
internal sealed class LimitlessStamina : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        Pack.Sturdy(e, s) && !s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId)) { Ready(s, s.Player.IdentityId); Emit(s, "Ready", "Limitless Stamina readies your hero.", id); }
    }
}
// Unshakable. Play only if your identity has at least 14 printed hit points. Your identity gains steady.
[Card("31024")]
internal sealed class Unshakable : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Pack.Sturdy(e, s);
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Steady && target == s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(source) && Controls(s, source) ? 1 : 0;
}
// Clarity of Purpose. Attach to a friendly character. Max 1 per character. Hero Resource: exhaust this card and deal 1 damage to
// attached character → generate a [wild] resource (paid even when the damage is prevented: FFG rulings, June and July 2026).
[Card("31029")]
internal sealed class ClarityOfPurpose : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Allies].Where(c => Controls(s, c)).Prepend(s.Player.IdentityId)
            .Where(c => !s.Zones[Zone.Upgrades].Any(a => a != id && s.Cards[a].AttachedTo == c && e.Definition(s, a).Name == e.Definition(s, id).Name)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && s.Cards[id].Ready
            && s.Cards[id].AttachedTo is { } host && (host == s.Player.IdentityId || s.Zones[Zone.Allies].Contains(host)) ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id)
    {
        Exhaust(s, id);
        if (s.Cards[id].AttachedTo is { } host) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, host, 1));
    }
    public override CardPresentation Presentation => new(ResourceAbility: new("Wild", "Exhaust and deal 1 damage to the attached character: generate a wild resource.", "Requires hero form and this card ready."));
}
