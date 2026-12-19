using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50001b")]
internal sealed class DirectorHill : CardScript
{
    static IEnumerable<string> Matches(GameEngine e, GameState s) =>
        s.Zones[Zone.PlayerDeck].Where(c => e.Definition(s,c).Type == "support" && e.HasTrait(s,c,"S.H.I.E.L.D"));

    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        id == s.Player.IdentityId && s.Cards[id].Ready && Matches(e,s).Any();

    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s,id,"Choose a S.H.I.E.L.D. support to add to your hand.",
            Matches(e,s).DistinctBy(c => s.Cards[c].DefinitionId)
                .Select(c => (c,e.DisplayName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Move(s,effect.TargetId!,Zone.Hand);
        Shuffle(s,Zone.PlayerDeck,e.Rng);
        Emit(s,"Search","Maria Hill found a S.H.I.E.L.D. support.",effect.SourceId,effect.TargetId);
    }
}

[Card("50003")]
internal sealed class Bulletin : CardScript
{
    static int Count(GameEngine e, GameState s) =>
        s.Zones[Zone.Supports].Count(c => e.HasTrait(s,c,"S.H.I.E.L.D"));

    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && Count(e,s) > 0 && (e.EnemyTargets(s).Count > 0 || e.SchemeTargets(s,id).Count > 0);

    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        e.Prepend(s,Enumerable.Repeat(new Effect(EffectKind.Chosen,id),Count(e,s)).ToArray());

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        var options = e.EnemyTargets(s).Select(c => (c,"Deal 1 damage to "+e.TargetName(s,c),
            new List<Effect>{new(EffectKind.Damage,id,c,1,Detail:"damage")}))
            .Concat(e.SchemeTargets(s,id).Select(c => (c,"Remove 1 threat from "+e.TargetName(s,c),
                new List<Effect>{new(EffectKind.RemoveThreat,id,c,1)}))).ToList();
        if (options.Count > 0) e.Pause(s,id,"Choose one effect for this support.",options);
    }
}

[Card("50004","50005")]
internal sealed class SupportOrders : CardScript
{
    static bool Readying(GameState s, string id) => s.Cards[id].DefinitionId == "50004";
    static IEnumerable<string> Eligible(GameEngine e, GameState s, string id, int remaining, List<string> chosen) =>
        Reassignment.Supports(e,s).Where(c => !chosen.Contains(c) && e.Definition(s,c).Cost <= remaining &&
            (!Readying(s,id) || !s.Cards[c].Ready && CanReady(s,c)));

    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => Eligible(e,s,id,6,[]).Any();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        HandleEffect(e,s,new(EffectKind.Chosen,id,Amount:6));

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        var chosen = effect.Cards ?? [];
        if (effect.Detail != "resolve")
        {
            var options = Eligible(e,s,id,effect.Amount,chosen).Select(c => (c,e.TargetName(s,c),
                new List<Effect>{new(EffectKind.Chosen,id,c,effect.Amount-e.Definition(s,c).Cost,Cards:[..chosen,c])})).ToList();
            if (options.Count > 0)
            {
                options.Add(("done","Done",[new(EffectKind.Chosen,id,Detail:"resolve",Cards:chosen)]));
                e.Pause(s,id,$"Choose supports ({effect.Amount} printed cost remaining).",options);
                return;
            }
        }
        foreach (var card in chosen)
            if (Readying(s,id)) Ready(s,card);
            else e.PlaceCounters(s,id,card,1);
    }
}

[Card("50006")]
internal sealed class HardCall : CardScript
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Supports].Where(c => e.HasTrait(s,c,"S.H.I.E.L.D") && e.Definition(s,c).Cost > 0).ToList();
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && PlayTargets(e,s,id).Count > 0 && e.EnemyTargets(s).Count > 0;

    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (target == null)
        {
            e.Pause(s,id,"Discard a S.H.I.E.L.D. support.",PlayTargets(e,s,id)
                .Select(c => (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
            return;
        }
        var cost = e.Definition(s,target).Cost;
        e.Discard(s,target);
        e.Prepend(s,e.EnemyTargets(s).Select(c => new Effect(EffectKind.Damage,id,c,cost,Detail:"damage")).ToArray());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        OnPlayed(e,s,effect.SourceId,effect.TargetId,[]);
}

[Card("50007")]
internal sealed class SpecialFunding : CardScript
{
    public override void OnSpent(GameEngine e, GameState s, string id, string payingFor)
    {
        if (e.Definition(s,payingFor).Type != "support" || !e.HasTrait(s,payingFor,"S.H.I.E.L.D")) return;
        var offer = new TriggerOffer(id,"Place a counter on "+e.TargetName(s,payingFor)+"?","fund","Place counter",
            [new(EffectKind.Chosen,id,payingFor)]);
        e.Prepend(s,new Effect(EffectKind.OfferTriggers,id,payingFor,Detail:"single",Offers:[offer]));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Cards[effect.TargetId!].Zone == Zone.Supports)
            e.PlaceCounters(s,effect.SourceId,effect.TargetId!,1);
    }
}

[Card("50008")]
internal sealed class SupportStaff : CardScript
{
    public override CardPresentation Presentation => new(ResourceAbility:new("Wild",
        "Exhaust and spend a staff counter to generate a wild resource.",
        "Requires a S.H.I.E.L.D. identity and ready Support Staff with a staff counter."));
    public override bool ResourceForAnyPlayer => true;
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault("staff") > 0 &&
        e.HasTrait(s,s.Player.IdentityId,"S.H.I.E.L.D") ? ["Wild"] : [];

    public override void SpendResourceAbility(GameEngine e, GameState s, string id)
    {
        Exhaust(s,id);
        e.SpendCounter(s,id,"staff");
    }
}

[Card("50009")]
internal sealed class Iliad : CardScript
{
    static List<(string,string,List<Effect>)> Options(GameEngine e, GameState s, string id)
    {
        var options = new List<(string,string,List<Effect>)>();
        foreach (var c in e.EnemyTargets(s))
            options.Add((c,"Deal 5 damage to "+e.TargetName(s,c),[new(EffectKind.Damage,id,c,5,Detail:"damage")]));
        foreach (var c in e.SchemeTargets(s,id))
            options.Add((c,"Remove 4 threat from "+e.TargetName(s,c),[new(EffectKind.RemoveThreat,id,c,4)]));
        foreach (var c in GameEngine.AreaPlayers(s).Select(p => p.IdentityId))
            if (GameEngine.OfCharacter(s,c,() => e.HealTargets(s).Contains(c)))
                options.Add((c,"Heal 3 damage from "+e.TargetName(s,c),GameEngine.AsCharacterPlayer(s,c,new Effect(EffectKind.Heal,id,c,3))));
        return options;
    }
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault("mission") > 0 && Options(e,s,id).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.SpendCounter(s,id,"mission");
        e.Pause(s,id,"Choose a mission.",Options(e,s,id));
    }
}

[Card("50010")]
internal sealed class LifeModelDecoy : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Zones[Zone.Upgrades].Contains(id) &&
        s.Activation is { AtAlly:false, PreventAll:false } a && a.EnemyId == w.SourceId && a.TargetId == s.Player.IdentityId;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s,id);
        s.Activation!.PreventAll = true;
        return false;
    }
}

[Card("50002","50012")]
internal sealed class SupportAllies : CardScript
{
    static bool Hand(GameState s, string id) => s.Cards[id].DefinitionId == "50012";
    static IEnumerable<string> Targets(GameEngine e, GameState s, string id) =>
        Reassignment.Supports(e,s).Where(c => !Hand(s,id) || !s.Cards[c].Ready && CanReady(s,c));

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        var ready = Hand(s,id);
        var eligible = ready ? ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id :
            ev.Kind == EventKind.CharacterDefending && ev.TargetId == id ||
            ev.Kind is EventKind.AttackResolved or EventKind.AllyThwarted && ev.SourceId == id;
        if (!eligible || !Targets(e,s,id).Any()) yield break;
        var action = ready ? "Ready a support" : "Place a counter";
        yield return new(id,AbilityType.Response,Offer:(action+"?","support",action),
            Effects:[new(EffectKind.Chosen,id)]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.TargetId is { } target)
        {
            if (Hand(s,id)) Ready(s,target);
            else e.PlaceCounters(s,id,target,1);
            return;
        }
        var options = Targets(e,s,id).Select(c => (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList();
        if (options.Count > 0) e.Pause(s,id,"Choose a S.H.I.E.L.D. support.",options);
    }
}
