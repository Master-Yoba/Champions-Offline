using System.Text.RegularExpressions;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

internal static class ShadowcatForms
{
    public const string Solid = "32031a", Phased = "32031b";
}

// Shadowcat (32030a): Selective Intangibility — while in Phased mass form, ignores guard, patrol, and crisis icons.
[Card("32030a")]
internal sealed class ShadowcatHero : CardScript
{
    public override bool IdentityIgnores(GameEngine e, GameState s, string id, string what) =>
        id == s.Player.IdentityId && s.Player.Form == Form.Hero && MassForms.In(s, id, ShadowcatForms.Phased)
        && what is "guard" or "patrol" or "crisis";
}

// Kitty Pryde (32030b): Setup puts Solid into play after the mulligan. Phase Control (once per round) flips mass form.
[Card("32030b")]
internal sealed class KittyPryde : CardScript
{
    static string Key(string id) => "phase-control:" + id;
    public override void SetupBeforeDraw(GameEngine e, GameState s, string id) => MassForms.SetAside(s);
    public override void PlayerSetup(GameEngine e, GameState s, string id) => MassForms.Setup(e, s);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.IdentityId == id && s.Player.Form == Form.AlterEgo && MassForms.Of(s, s.CurrentPlayer) is not null
        && MassForms.CanFlip(s, s.CurrentPlayer) && s.RoundUses.GetValueOrDefault(Key(id)) == 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        UseLimit(s.RoundUses, Key(id));
        if (MassForms.Change(e, s, id) is { } after) e.Prepend(s, after);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Phase Control: flip mass form";
}

// Solid (32031a): Hero Resource for attack/defense event; Response after attacking or defending in Solid mass form.
[Card(ShadowcatForms.Solid)]
internal sealed class SolidForm : CardScript
{
    public override bool ResourceFor(GameEngine e, GameState s, string id, string? payingFor) =>
        payingFor is not null && e.Definition(s, payingFor).Type == "event"
        && (e.HasTrait(s, payingFor, "Attack") || e.HasTrait(s, payingFor, "Defense"));
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && s.Cards[id].Ready ? ["Physical"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        (w.Kind == WindowKind.HeroAttackResolved && w.Detail?.EndsWith("|ally") != true || w.Kind == WindowKind.HeroDefended)
        && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id)
        && MassForms.CanFlip(s, s.CurrentPlayer) && !s.Cards[id].Counters.ContainsKey(GameEngine.FlippedToSolid);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (MassForms.Change(e, s, id, ShadowcatForms.Phased) is { } after) e.Prepend(s, after);
        return false;
    }
    public override CardPresentation Presentation => new(
        OfferDescription: "Solid: flip to Phased mass form.",
        ResourceAbility: new("Physical", "Exhaust: generate a [physical] resource for an Attack or Defense event.", "Requires hero form, a ready Solid upgrade, and an Attack or Defense event payment."));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { }
}

// Phased (32031b): Cannot take damage while defending; Forced Response flips to Solid after attacking or defending.
[Card(ShadowcatForms.Phased)]
internal sealed class PhasedForm : CardScript
{
    public override bool BlocksDamageTo(GameEngine e, GameState s, string id, string target) =>
        target == MassForms.Player(s, id)?.IdentityId && MassForms.Player(s, id)?.Form == Form.Hero
        && s.Cards[id].Zone == Zone.Upgrades && s.Activation is { Attack: true } a && a.DefenderId == target;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if ((ev.Kind == EventKind.AttackResolved && ev.ByIdentity || ev.Kind == EventKind.HeroDefended && ev.TargetId == s.Player.IdentityId)
            && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && MassForms.CanFlip(s, s.CurrentPlayer))
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "phased-flip")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (s.Cards[id].DefinitionId != ShadowcatForms.Phased || !MassForms.CanFlip(s, s.CurrentPlayer)) return;
        s.Cards[id].Counters[GameEngine.FlippedToSolid] = 1;
        if (MassForms.Change(e, s, id, ShadowcatForms.Solid) is { } after) e.Prepend(s, after);
    }
}

// Lockheed (32032): Response after entering play: Solid -> 2 damage to an enemy; Phased -> remove 2 threat from a scheme.
[Card("32032")]
internal sealed class Lockheed : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.SourceId != id) yield break;
        if (MassForms.In(s, id, ShadowcatForms.Solid) && e.EnemyTargets(s).Count > 0)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id, Detail: "damage")],
                Offer: ("Lockheed — deal 2 damage to an enemy?", "damage", "Deal 2 damage"));
        else if (MassForms.In(s, id, ShadowcatForms.Phased) && e.SchemeTargets(s, id).Count > 0)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id, Detail: "threat")],
                Offer: ("Lockheed — remove 2 threat from a scheme?", "threat", "Remove 2 threat"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "damage") e.QueueTarget(s, effect.SourceId, EffectKind.Damage, 2, "damage");
        else if (effect.Detail == "threat") e.QueueTarget(s, effect.SourceId, EffectKind.RemoveThreat, 2, "scheme");
    }
}

// Kitty's Room (32033): Alter-Ego Action: exhaust -> Solid: heal 2 from Kitty Pryde; Phased: draw 1 card.
[Card("32033")]
internal sealed class KittysRoom : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready
        && (MassForms.In(s, id, ShadowcatForms.Solid) && s.Player.Health < s.Player.MaxHealth || MassForms.In(s, id, ShadowcatForms.Phased));
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (MassForms.In(s, id, ShadowcatForms.Solid)) e.Heal(s, s.Player.IdentityId, 2);
        else if (MassForms.In(s, id, ShadowcatForms.Phased)) e.DrawCards(s, 1);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        MassForms.In(s, id, ShadowcatForms.Phased) ? "Kitty's Room: draw 1 card" : "Kitty's Room: heal 2 damage";
}

// Acute Control (32034): Hero Response after you ignore guard or patrol on a minion -> exhaust, deal 2 damage to that minion.
[Card("32034")]
internal sealed class AcuteControl : CardScript
{
    static List<string> IgnoredMinions(GameEngine e, GameState s, string kind)
    {
        var kw = kind == nameof(EventKind.GuardIgnored) ? Keyword.Guard : Keyword.Patrol;
        return s.Zones[Zone.Minions].Where(m => GameEngine.EngagedPlayer(s, m) == s.Player && e.HasKeyword(s, m, kw)).ToList();
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is not (EventKind.GuardIgnored or EventKind.PatrolIgnored) || s.Player.Form != Form.Hero
            || !s.Zones[Zone.Upgrades].Contains(id) || !Controls(s, id) || !s.Cards[id].Ready) yield break;
        var kind = ev.Kind.ToString();
        var minions = IgnoredMinions(e, s, kind);
        if (minions.Count > 0)
            yield return new(id, AbilityType.Response,
                Effects: [new(EffectKind.Chosen, id, minions.Count == 1 ? minions[0] : null, Detail: kind)],
                Offer: ("Acute Control — exhaust to deal 2 damage to an ignored minion?", "damage", "Deal 2 damage"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (!s.Zones[Zone.Upgrades].Contains(id) || !s.Cards[id].Ready) return;
        if (effect.TargetId is { } minion)
        {
            if (!s.Zones[Zone.Minions].Contains(minion)) return;
            Exhaust(s, id);
            e.Prepend(s, new Effect(EffectKind.Damage, id, minion, 2, Detail: "damage"));
            return;
        }
        var minions = IgnoredMinions(e, s, effect.Detail ?? "");
        if (minions.Count > 0)
            e.Pause(s, id, "Acute Control — choose an ignored minion", minions.Select(m =>
                (m, e.TargetName(s, m), new List<Effect> { effect with { TargetId = m } })).ToList());
    }
}

// Intangible Interference (32035): Hero Response after you ignore a crisis icon on a scheme -> exhaust, remove 2 threat.
[Card("32035")]
internal sealed class IntangibleInterference : CardScript
{
    static List<string> CrisisSchemes(GameEngine e, GameState s, string source) =>
        s.Zones[Zone.SideSchemes].Where(c => e.Definition(s, c).Crisis > 0 && e.SchemeTargets(s, source, ignoreThwart: true).Contains(c)).ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CrisisIgnored || s.Player.Form != Form.Hero
            || !s.Zones[Zone.Upgrades].Contains(id) || !Controls(s, id) || !s.Cards[id].Ready) yield break;
        var schemes = CrisisSchemes(e, s, id);
        if (schemes.Count > 0)
            yield return new(id, AbilityType.Response,
                Effects: [new(EffectKind.Chosen, id, schemes.Count == 1 ? schemes[0] : null)],
                Offer: ("Intangible Interference — exhaust to remove 2 threat from a crisis scheme?", "thwart", "Remove 2 threat"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (!s.Zones[Zone.Upgrades].Contains(id) || !s.Cards[id].Ready) return;
        if (effect.TargetId is { } scheme)
        {
            if (!s.Zones[Zone.SideSchemes].Contains(scheme)) return;
            Exhaust(s, id);
            e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, scheme, 2));
            return;
        }
        var schemes = CrisisSchemes(e, s, id);
        if (schemes.Count > 0)
            e.Pause(s, id, "Intangible Interference — choose a crisis scheme", schemes.Select(c =>
                (c, e.TargetName(s, c), new List<Effect> { effect with { TargetId = c } })).ToList());
    }
}

// Phased and Confused (32036): Hero form only, attach to enemy (max 1 per enemy). Forced Interrupt replaces attack & confuses.
[Card("32036")]
internal sealed class PhasedAndConfused : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        e.EnemyTargets(s).Where(t => !e.AllTriggerSources(s).Any(u => s.Cards[u].DefinitionId == "32036" && s.Cards[u].AttachedTo == t)).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackInitiated || ev.SourceId != s.Cards[id].AttachedTo || !s.Zones[Zone.Upgrades].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, Resolve: () =>
        {
            e.Discard(s, id);
            if (e.EnemyTargets(s).Contains(ev.SourceId!))
            {
                e.EnemyStatus(s, ev.SourceId!).Confused = 1;
                Emit(s, "Status", $"Phased and Confused confuses {e.TargetName(s, ev.SourceId!)}.", id, ev.SourceId);
            }
        });
    }
}

// Shadowcat Surprise (32037): Hero Action (attack): deal 3 damage to an enemy. Ready your hero.
[Card("32037")]
internal sealed class ShadowcatSurprise : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (e.CancelLabelled(s, id)) return;
        e.QueueTarget(s, id, EffectKind.Damage, 3, "attack", target);
        s.Queue.Add(new(EffectKind.ReadyHero, id));
    }
}

// Phased Strike (32038): Hero Action (attack): deal 6 damage to an enemy. If Phased, may discard a Hero Action/Response attachment.
[Card("32038")]
internal sealed class PhasedStrike : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    static bool HasHeroTrigger(string text) =>
        Regex.IsMatch(Regex.Replace(text, "<[^>]+>", ""), @"(?m)^\s*Hero (Action|Response)\b");
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (e.CancelLabelled(s, id)) return;
        var phased = MassForms.In(s, s.Player.IdentityId, ShadowcatForms.Phased);
        e.QueueTarget(s, id, EffectKind.Damage, 6, "attack", target);
        if (phased) s.Queue.Add(new(EffectKind.Chosen, id, target));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "discard")
        {
            if (effect.TargetId is { } att && s.Zones[Zone.Attachments].Contains(att))
            {
                e.Discard(s, att);
                Emit(s, "Discard", $"Phased Strike discards {e.Definition(s, att).Name}.", id, att);
            }
            return;
        }
        if (effect.TargetId is not { } enemy || !e.EnemyTargets(s).Contains(enemy)) return;
        var attachments = s.Zones[Zone.Attachments].Where(a => s.Cards[a].AttachedTo == enemy && HasHeroTrigger(e.Definition(s, a).Text)).ToList();
        if (attachments.Count > 0)
            e.Pause(s, id, $"Phased Strike: discard an attachment from {e.TargetName(s, enemy)}?",
                attachments.Select(a => (a, e.Definition(s, a).Name, new List<Effect> { new(EffectKind.Chosen, id, a, Detail: "discard") })).ToList(),
                optional: true);
    }
}

// Airwalk (32039): Hero Action (thwart): remove 2 threat from a scheme (4 instead if in Phased mass form).
[Card("32039")]
internal sealed class Airwalk : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (e.CancelLabelled(s, id)) return;
        var amount = MassForms.In(s, s.Player.IdentityId, ShadowcatForms.Phased) ? 4 : 2;
        e.QueueTarget(s, id, EffectKind.RemoveThreat, amount, "scheme", target);
    }
}

// Quick Shift (32040): Hero Interrupt (defense): Solid -> change to Phased; Phased -> draw 2 cards.
[Card("32040")]
internal sealed class QuickShift : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => false;
    public override bool UsesAttackInitiationWindow => true;
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero && s.Activation is { Attack: true };
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (e.CancelLabelled(s, id)) return false;
        var attack = s.Activation!;
        if (attack.DefenderId is null)
        {
            attack.TargetId = attack.DefenderId = s.Player.IdentityId;
            attack.DefenderSelected = true;
        }
        if (MassForms.In(s, s.Player.IdentityId, ShadowcatForms.Solid))
        {
            if (MassForms.Change(e, s, id, ShadowcatForms.Phased) is { } after) e.Prepend(s, after);
        }
        else if (MassForms.In(s, s.Player.IdentityId, ShadowcatForms.Phased))
            e.Prepend(s, new Effect(EffectKind.Draw, id, Amount: 2));
        return false;
    }
}

// Permanently Phased (32055): Obligation. Flip to Phased; cannot attack, defend, or change mass form.
[Card("32055")]
internal sealed class PermanentlyPhased : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports);
        s.Cards[id].Ready = true;
        e.EntersPlay(s, id);
        if (MassForms.In(s, s.Player.IdentityId, ShadowcatForms.Solid) && MassForms.Of(s, s.CurrentPlayer) is { } form)
        {
            s.Cards[form] = s.Cards[form] with { DefinitionId = ShadowcatForms.Phased };
            Emit(s, "MassForm", "Shadowcat changes to Phased mass form.", form);
            e.Prepend(s, new Effect(EffectKind.AfterWindow, s.Player.IdentityId, s.Player.IdentityId, Detail: nameof(WindowKind.FormChanged) + "|" + GameEngine.MassFormDetail + form));
        }
        Emit(s, "Obligation", "Permanently Phased stays in your play area: you cannot attack, defend or change mass form.", id);
    }
    public override bool PreventsIdentityAttacking(GameState s, string id) => s.Zones[Zone.Supports].Contains(id);
    public override bool PreventsIdentityDefending(GameState s, string id) => s.Zones[Zone.Supports].Contains(id);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, s.Player.IdentityId);
        Move(s, id, Zone.Removed);
        Emit(s, "Obligation", "Kitty Pryde exhausts: Permanently Phased is removed from the game.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust Kitty Pryde → remove Permanently Phased from the game";
}
