using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Angel;

[Card("42001b")]
internal sealed class Warren : CardScript
{
    static string Limit(GameState s) => $"regrowth:{s.Player.Id}";
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        e.HealTargets(s).Contains(id) && !s.RoundUses.ContainsKey(Limit(s));
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        s.RoundUses[Limit(s)] = 1;
        e.Heal(s, id, 1);
    }
}

[Card("42001a", "42001c")]
internal sealed class AngelHero : CardScript
{
    internal static bool Death(GameState s) => s.Cards[s.Player.IdentityId].DefinitionId == "42001c";
    static string Limit(GameState s, string id) => $"{s.Cards[id].DefinitionId}:{id}:{s.Phase}";
    public override int AccelerationIcons(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId == "42001c" ? 1 : 0;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EventPlayed && w.TargetId == id && e.HasTrait(s, w.SourceId, "Aerial") &&
        !s.RoundUses.ContainsKey(Limit(s, id)) &&
        (!Death(s) || e.Definition(s, w.SourceId).Cost > 0 && e.EnemyTargets(s).Count > 0);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        s.RoundUses[Limit(s, id)] = 1;
        e.Prepend(s, Death(s) ? new Effect(EffectKind.Target, id, Amount: e.Definition(s, w.SourceId).Cost, Detail: "damage")
            : new Effect(EffectKind.Draw, id, Amount: 1));
        return false;
    }
}

[Card("42002")]
internal sealed class PsylockeAlly : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackResolved || ev.SourceId != id || s.Player.Form != Form.Hero) yield break;
        if (AngelHero.Death(s) && !s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId))
            yield return new(id, AbilityType.Response, Offer: ("Ready Archangel?", "ready", "Ready"), Effects: [new(EffectKind.ReadyHero, id)]);
        else if (s.Cards[s.Player.IdentityId].DefinitionId == "42001a" && e.HealTargets(s).Contains(id))
            yield return new(id, AbilityType.Response, Offer: ("Heal Psylocke?", "heal", "Heal"), Effects: [new(EffectKind.Heal, id, id, 1)]);
    }
}

[Card("42003", "42006", "42007")]
internal sealed class Flight : CardScript
{
    static bool Attack(GameState s, string id) => s.Cards[id].DefinitionId == "42007" ||
        s.Cards[id].DefinitionId == "42003" && AngelHero.Death(s);
    public override string[] PlayLabels(GameEngine e, GameState s, string id) => [Attack(s, id) ? "attack" : "thwart"];
    public override bool RequiresPlayTarget => true;
    public override bool BypassSchemeProtection(GameState s, string id) =>
        s.Cards[id].DefinitionId == "42006" && s.Cards[s.Player.IdentityId].DefinitionId == "42001a";
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        Attack(s, id) ? e.EnemyTargets(s, true) : e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (e.CancelLabelled(s, id)) return;
        if (target is null)
        {
            var choices = PlayTargets(e, s, id).Select(c => (c, e.TargetName(s, c), new List<Effect>
                { new(EffectKind.Chosen, id, c, Detail: "resolve") })).ToList();
            if (choices.Count > 0) e.Pause(s, id, "Choose a target", choices);
            return;
        }
        Resolve(e, s, id, target);
    }
    static void Resolve(GameEngine e, GameState s, string id, string target)
    {
        var adaptive = s.Cards[id].DefinitionId == "42003";
        if (Attack(s, id))
        {
            if (adaptive) e.Prepend(s, new Effect(EffectKind.Chosen, id, target, Detail: "stun"));
            e.Prepend(s, new Effect(EffectKind.Damage, id, target, adaptive ? 4 : 6,
                Detail: !adaptive && AngelHero.Death(s) ? "attack-overkill-piercing" : "attack"));
        }
        else
        {
            if (adaptive) e.Prepend(s, new Effect(EffectKind.Chosen, id));
            e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, target, adaptive ? 3 : 4));
        }
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "resolve") Resolve(e, s, effect.SourceId, effect.TargetId!);
        else if (effect.Detail == "stun")
        {
            if (e.EnemyTargets(s).Contains(effect.TargetId!))
                Psylocke.PsiEnergy.StunEnemy(e, s, effect.TargetId!);
        }
        else if (effect.TargetId is {} target) Psylocke.PsiEnergy.ConfuseEnemy(e, s, target);
        else if (e.EnemyTargets(s) is { Count: > 0 } enemies)
            e.Pause(s, effect.SourceId, "Confuse an enemy", enemies.Select(c =>
                (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, effect.SourceId, c) })).ToList());
    }
}

[Card("42004")]
internal sealed class AerialAgility : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero && s.Activation is { Attack: true, DefenderSelected: false, AtAlly: false } a && (!a.OnlyTargetDefends || a.TargetId == s.Player.IdentityId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w, List<string> symbols)
    {
        var a = s.Activation!;
        a.DefenderSelected = true;
        a.DefenderId = a.TargetId = s.Player.IdentityId;
        if (AngelHero.Death(s))
        {
            e.GiveTough(s, s.Player.IdentityId);
            a.RetaliateBonus++;
        }
        else a.IgnoreBoostEffects = true;
        return false;
    }
}

[Card("42005")]
internal sealed class Metamorphosis : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => GameEngine.CanChangeFormByEffect(s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        e.Pause(s, id, "Change form", e.FormTargets(s).Select(face =>
            (face, e.FormLabel(face), new List<Effect> { new(EffectKind.Chosen, id, face) })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!GameEngine.CanChangeFormByEffect(s)) return;
        e.ChangeFace(s, effect.TargetId!, responses: false);
        var id = effect.SourceId;
        e.Prepend(s, s.Player.Form == Form.AlterEgo ? new Effect(EffectKind.Draw, id, Amount: 1)
            : AngelHero.Death(s) ? new Effect(EffectKind.Target, id, Amount: 3, Detail: "damage")
            : new Effect(EffectKind.Target, id, Amount: 2, Detail: "scheme"),
            new Effect(EffectKind.AfterWindow, s.Player.IdentityId, s.Player.IdentityId,
                Detail: nameof(WindowKind.FormChanged) + "|" + s.Player.Form));
    }
}

[Card("42008")]
internal sealed class AvianAnatomy : CardScript
{
    public override void OnSpent(GameEngine e, GameState s, string id, string payingFor)
    {
        if (e.Definition(s, payingFor).Type != "event" || !e.HasTrait(s, payingFor, "Aerial")) return;
        var offer = new TriggerOffer(id, "Return the event to hand after resolution?", "return", "Return to hand",
            [new(EffectKind.Chosen, id, payingFor)]);
        e.Prepend(s, new Effect(EffectKind.OfferTriggers, id, payingFor, Detail: "single", Offers: [offer]));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        s.Cards[effect.TargetId!].Counters["event:return"] = 1;
}

[Card("42009")]
internal sealed class Industries : CardScript
{
    static IEnumerable<string> Cards(GameEngine e, GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => e.HasTrait(s, c, "Aerial"));
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && Cards(e, s).Any();
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Shuffle an Aerial card into your deck", Cards(e, s).Select(c =>
            (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Move(s, effect.TargetId!, Zone.PlayerDeck);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
        if (s.Player.Form == Form.AlterEgo) e.Prepend(s, new Effect(EffectKind.Draw, effect.SourceId, Amount: 1));
    }
}

[Card("42010")]
internal sealed class Wings : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready &&
        s.Player.Form == Form.Hero && (AngelHero.Death(s) || !s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId));
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (!AngelHero.Death(s)) Ready(s, s.Player.IdentityId);
        else GameEngine.AddLastingEffect(s, new(LastingKind.CostReduction, id, 2, Expiry.EndOfPhase,
            Trait: "Aerial", CardType: "event", ConsumeOnPlay: true) { Player = s.Player.Id });
    }
}
