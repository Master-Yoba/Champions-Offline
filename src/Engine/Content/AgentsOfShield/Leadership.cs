using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50015")]
internal sealed class Agents : CardScript
{
    public override bool CanControl(GameEngine e, GameState s, string id) =>
        !s.Zones[Zone.Supports].Any(c => c != id && Controls(s,c) && e.HasTrait(s,c,"Team"));
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => CanControl(e,s,id);
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EncounterReveal && w.TargetId == s.Player.IdentityId && s.Cards[id].Ready &&
        s.Zones[Zone.Supports].Contains(id) && s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).All(c => e.HasTrait(s,c,"S.H.I.E.L.D"));
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s,id);
        s.Queue.RemoveAll(x => x.Kind == EffectKind.FinishReveal && x.SourceId == w.SourceId);
        e.Discard(s,w.SourceId);
        w.Cancelled = true;
        e.FinishWindow(s);
        if (e.TakeEncounter(s,Zone.Resolving) is { } next) e.Prepend(s,new Effect(EffectKind.RevealCard,next));
        return true;
    }
}

[Card("50022")]
internal sealed class GrantWard : CardScript
{
    public override bool CannotDefend => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.TreacheryRevealed && ev.TargetId == s.Player.IdentityId && s.Zones[Zone.Allies].Contains(id))
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (!s.Zones[Zone.Allies].Contains(id)) return;
        if (effect.TargetId is { } source) { e.SpendOne(s,id,source,"Mental"); return; }
        if (effect.Detail == null)
        {
            var options = e.SingleResourceSources(s,id,"Mental").Select(x => (x.Id,x.Label,
                new List<Effect>{new(EffectKind.Chosen,id,x.Id)})).ToList();
            if (options.Count > 0)
            {
                options.Add(("decline","Take damage and remove Grant Ward",[new(EffectKind.Chosen,id,Detail:"decline")]));
                e.Pause(s,id,"Spend a mental resource?",options);
                return;
            }
        }
        var attack = e.Value(s,id,Stat.Attack);
        e.RemoveFromPlay(s,id);
        e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,attack));
    }
}

[Card("50023")]
internal sealed class MelindaMay : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CharacterDefending && ev.TargetId == id ||
            ev.Kind is EventKind.AttackResolved or EventKind.AllyThwarted && ev.SourceId == id)
            yield return new(id,AbilityType.Response,Offer:("Look at the top encounter card?","look","Look"),
                Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault() is not { } top) return;
        if (effect.TargetId == top) { e.DiscardEncounterCards(s,1); return; }
        e.Pause(s,effect.SourceId,"Discard "+e.DisplayName(s,top)+"?",
            [("discard","Discard",[new(EffectKind.Chosen,effect.SourceId,top)]),("keep","Keep",[])]);
    }
}

[Card("50013")]
internal sealed class Slingshot : CardScript
{
    public override bool ActionFromHand => true;
    public override bool AbilityExhausts => false;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string AbilityRequiredSymbol => "Energy";
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        CanResolvePaidAbility(e,s,id) && e.SingleResourceSources(s,id,"Energy").Any(x => x.Id != id);
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Hand].Contains(id) && e.CanPutAlly(s,id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) =>
        e.ChoosePlayer(s,id,"Who will control Slingshot?",() => [new(EffectKind.Chosen,id,s.Player.Id)]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "return")
        {
            if (s.Cards[id].Zone == Zone.Allies) e.ReturnToHand(s,id);
            return;
        }
        GameEngine.AddLastingEffect(s,new(LastingKind.Ability,id,1,Expiry.EndOfPhase,id));
        e.PutAlly(s,id,controller:effect.TargetId!);
    }
    public override IEnumerable<Effect> PhaseEnds(GameEngine e, GameState s, LastingEffect effect) =>
        s.Cards[effect.SourceId].Zone == Zone.Allies ? [new(EffectKind.Chosen,effect.SourceId,Detail:"return")] : [];
}

[Card("50024")]
internal sealed class SuperSpies : CardScript
{
    static IEnumerable<string> Targets(GameEngine e, GameState s) => Reassignment.Supports(e,s)
        .Concat(GameEngine.AreaPlayers(s).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades])
            .Where(c => s.Cards[c].DefinitionId is "50035a" or "50035b"));
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && Targets(e,s).Any();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        HandleEffect(e,s,new(EffectKind.Chosen,id,Amount:3));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } target) e.PlaceCounters(s,effect.SourceId,target,1);
        if (effect.Amount == 0) return;
        var options = Targets(e,s).Select(c => (c,e.TargetName(s,c),
            new List<Effect>{new(EffectKind.Chosen,effect.SourceId,c,effect.Amount-1)})).ToList();
        if (options.Count > 0) e.Pause(s,effect.SourceId,$"Place a token ({effect.Amount} remaining).",options);
    }
}

[Card("50028")]
internal sealed class FrontOrganization : CardScript
{
    public override bool CanControl(GameEngine e, GameState s, string id) =>
        !s.Zones[Zone.Supports].Any(c => c != id && s.Cards[c].DefinitionId == "50028");
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => CanControl(e,s,id);
    public override bool OfferEncounterDiscardReplacement(GameEngine e, GameState s, string id, string card)
    {
        if (!Controls(s,id) || !Controls(s,card) || !s.Zones[Zone.Supports].Contains(id)) return false;
        e.Pause(s,id,"Discard Front Organization instead of "+e.TargetName(s,card)+"?",
            [("replace","Discard Front Organization",[new(EffectKind.Discard,id,id)]),
             ("pass","Discard "+e.TargetName(s,card),[new(s.Cards[card].Zone==Zone.Hand?EffectKind.DiscardFromHand:EffectKind.Discard,id,card)])]);
        return true;
    }
}

[Card("50014")]
internal sealed class OrganizationalSupport : CardScript
{
    // Record a payment selection without exhausting cards until the payment is committed.
    static IEnumerable<string> Eligible(GameEngine e, GameState s) =>
        s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Where(c => s.Cards[c].Ready && Controls(s,c) &&
            e.Definition(s,c).Resources.Length > 0 && e.Traits(s,c).Intersect(e.Traits(s,s.Player.IdentityId)).Any());
    public override bool ActionFromHand => true;
    public override bool AbilityExhausts => false;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        "Choose cards to exhaust when spending Organizational Support";
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Hand].Contains(id) && (s.Cards[id].PaymentExhaustions != null || Eligible(e,s).Any());
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        HandleEffect(e,s,new(EffectKind.Chosen,id));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        var selected = effect.Cards ?? [];
        if (effect.Detail != "done" && selected.Count < 3)
        {
            var options = Eligible(e,s).Except(selected).Select(c => (c,e.TargetName(s,c),
                new List<Effect>{new(EffectKind.Chosen,id,Cards:[..selected,c])})).ToList();
            if (options.Count > 0)
            {
                options.Add(("done","Done",[new(EffectKind.Chosen,id,Detail:"done",Cards:selected)]));
                e.Pause(s,id,"Choose up to three cards to exhaust when paying.",options);
                return;
            }
        }
        s.Cards[id].PaymentExhaustions = selected.Count == 0 ? null : selected;
    }
    public override IEnumerable<string> PaymentExhaustions(GameEngine e, GameState s, string id) =>
        s.Cards[id].PaymentExhaustions?.Intersect(Eligible(e,s)).Take(3) ?? [];
    public override Resource[] DynamicResources(GameEngine e, GameState s, string id) =>
        [..e.Definition(s,id).Resources,..PaymentExhaustions(e,s,id).SelectMany(c => e.Definition(s,c).Resources)];
}
