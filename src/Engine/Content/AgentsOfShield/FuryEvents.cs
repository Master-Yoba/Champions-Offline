using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50036")]
internal sealed class HillAlly : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyThwarting && w.SourceId == id && Intel.Suit(s) != null;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        s.Cards[id].Counters["internal:transfer"] = 1;
        return false;
    }
    public override void AfterRemovingThreat(GameEngine e, GameState s, string source, int removed)
    {
        if (s.Cards[source].Counters.Remove("internal:transfer")) Intel.Add(e,s,source,removed);
    }
}

[Card("50037")]
internal sealed class ConcentratedFire : CoreSet.AttackEvent
{
    public ConcentratedFire() : base(4) { }
    public override bool RangedAttack(GameState s, string id) => true;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var stunned = s.Player.Status.Stunned > 0;
        base.OnPlayed(e,s,id,target,symbols);
        if (!stunned && target != null)
            s.Queue.Add(new(EffectKind.Chosen,id,target,GameEngine.VillainOf(s,target)?.Stage ?? 0,Detail:e.Definition(s,target).Id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "stealth") { Intel.Stealth(e,s,id); return; }
        if (effect.Detail == "place") { Intel.Add(e,s,id,effect.Amount); return; }
        var target = effect.TargetId!;
        if (GameEngine.VillainOf(s,target) is { } v ? !v.Defeated && v.Stage == effect.Amount : s.Zones[Zone.Minions].Contains(target)) return;
        var scheme = e.Catalog.Definitions.TryGetValue(effect.Detail!,out var card) ? card.Scheme : 1;
        var options = new List<(string,string,List<Effect>)>
            {("stealth","Change to Stealth",[new(EffectKind.Chosen,id,Detail:"stealth")])};
        if (scheme > 0) options.Add(("place",$"Place {scheme} threat on the suit",[new(EffectKind.Chosen,id,Amount:scheme,Detail:"place")]));
        e.Pause(s,id,"Choose an effect.",options);
    }
}

[Card("50038")]
internal sealed class CovertSurveillance : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s,id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        e.QueueTarget(s,id,EffectKind.RemoveThreat,2,target == null ? "scheme" : GameEngine.Thwarting,target);
    public override void AfterRemovingThreat(GameEngine e, GameState s, string source, int removed)
    {
        if (Intel.Suit(s) is not { } form) return;
        var stealth = s.Cards[form].DefinitionId == "50035b";
        var label = stealth ? $"Place {removed} threat on Stealth" : "Change to Stealth";
        var offer = new TriggerOffer(source,label+"?","use",label,[new(EffectKind.Chosen,source,Amount:removed,Detail:stealth?"place":"change")]);
        e.Prepend(s,new Effect(EffectKind.OfferTriggers,source,Detail:"single",Offers:[offer]));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "place") Intel.Add(e,s,effect.SourceId,effect.Amount);
        else Intel.Stealth(e,s,effect.SourceId);
    }
}

[Card("50039")]
internal sealed class SprayFire : CardScript
{
    public override bool RangedAttack(GameState s, string id) => true;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; return; }
        var options = GameEngine.AreaPlayers(s).Select(p => (p.Id,e.TargetName(s,p.IdentityId),
            new List<Effect>{new(EffectKind.Chosen,id,p.Id)})).ToList();
        if (options.Count == 1) e.Prepend(s,options[0].Item3.Single());
        else e.Pause(s,id,"Choose a player.",options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var enemies = s.Zones[Zone.Minions].Where(m => GameEngine.EngagedPlayer(s,m).Id == effect.TargetId).Prepend(s.Villain.CardId);
        e.Prepend(s,enemies.Select(c => new Effect(EffectKind.Damage,effect.SourceId,c,3,Detail:"attack")).ToArray());
    }
}
