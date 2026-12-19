using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Magneto;

[Card("49008")]
internal sealed class Blast : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(!Wasp.Sting.Confused(s,id)) e.QueueTarget(s,id,EffectKind.RemoveThreat,3,"scheme",target);
    }
    public override void ClearedByThwart(GameEngine e,GameState s,string id,string scheme)
    {
        var choices=s.Zones[Zone.Attachments].Where(c=>e.CanLeavePlay(s,c) &&
            (e.Definition(s,c).Text.Contains("Hero Action") || e.Definition(s,c).Text.Contains("Hero Response")))
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{ new(EffectKind.Discard,id,c) })).ToList();
        if(choices.Count>0) e.Pause(s,id,"Discard an attachment?",choices,true);
    }
}

[Card("49009")]
internal sealed class Shards : CoreSet.AttackEvent
{
    public Shards():base(7) {}
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AttackResolved && ev.SourceId==id && ev.Amount>0)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.GainTough(s,s.Player.IdentityId));
    }
}

[Card("49010")]
internal sealed class Missile : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) =>
        s.Zones[Zone.Minions].Where(m=>s.Cards.Values.Any(c=>c.DefinitionId=="49007" && c.AttachedTo==m)).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(target==null || !e.CanLeavePlay(s,target)) return;
        e.Discard(s,target);
        // A replacement can redirect the discard to the Collection. Only stop if the minion stayed in play.
        if(s.Cards[target].Zone==Zone.Minions || s.Phase==Phase.GameOver) return;
        var choices=e.EnemyTargets(s).Select(t=>(t,e.TargetName(s,t),new List<Effect>{
            new(EffectKind.Damage,id,t,5),new(EffectKind.Chosen,id,t)})).ToList();
        if(choices.Count>0) e.Pause(s,id,"Deal 5 damage and stun an enemy.",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.TargetId is {} target && e.EnemyTargets(s).Contains(target)) Psylocke.PsiEnergy.StunEnemy(e,s,target);
    }
}

[Card("49017")]
internal sealed class SquaredOff : CardScript
{
    static IEnumerable<string> Allies(GameEngine e,GameState s,string id) =>
        s.Zones[Zone.Hand].Where(c=>e.Definition(s,c).Type=="ally" && e.CanPlayByEffect(s,c,true) &&
            e.CanAfford(s,c,Math.Max(0,e.Cost(s,c)-3),id));
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => Allies(e,s,id).Any();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(e.DiscardUntil(s,d=>d.Type=="minion") is not {} m) return;
        e.PutMinionIntoPlay(s,m);
        s.Queue.Add(new(EffectKind.Chosen,id));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.TargetId is {} ally) { e.OpenPayment(s,ally,3); return; }
        var options=Allies(e,s,effect.SourceId).Select(c=>(c,e.TargetName(s,c),new List<Effect>{effect with{TargetId=c}})).ToList();
        if(options.Count>0) e.Pause(s,effect.SourceId,"Play an ally at a discount of 3.",options);
    }
}

[Card("49018")]
internal sealed class NobleSacrifice : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) => s.Zones[Zone.Allies].Where(c=>e.CanLeavePlay(s,c)).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(target==null) return;
        var hp=e.Definition(s,target).Health;
        e.Discard(s,target);
        e.Prepend(s,new Effect(EffectKind.Heal,id,s.Player.IdentityId,hp,Optional:true));
        e.GainTough(s,s.Player.IdentityId);
    }
}

[Card("49019")]
internal sealed class YouGotThis : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind==WindowKind.BasicPower && w.Detail is "attack" or "thwart" && w.SourceId==s.Player.IdentityId &&
        s.Zones[Zone.Allies].Any(c=>e.CanLeavePlay(s,c));
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Pause(s,id,"Discard an ally to add its matching power.",s.Zones[Zone.Allies].Where(c=>e.CanLeavePlay(s,c))
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var w=GameEngine.PendingWindow(s)!;
        w.Amount+=e.Value(s,effect.TargetId!,w.Detail=="attack"?Stat.Attack:Stat.Thwart);
        e.Discard(s,effect.TargetId!);
        if(CanReady(s,s.Player.IdentityId)) Ready(s,s.Player.IdentityId);
    }
}

[Card("49022")]
internal sealed class FaceThePast : CardScript
{
    static string? Nemesis(GameEngine e,GameState s)
    {
        var set=e.Identity(s).NemesisSet;
        var nemesis=e.Catalog.Definitions.Values.FirstOrDefault(d=>d.SetCode==set && d.Type=="minion");
        return s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.SetAside])
            .FirstOrDefault(c=>s.Cards[c].DefinitionId==nemesis?.Id && !e.MatchesUniqueInPlay(s,c));
    }
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => Nemesis(e,s)!=null;
    public override Zone EventDestination(GameEngine e,GameState s,string id) => Zone.Removed;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(Nemesis(e,s) is not {} m) return;
        e.Prepend(s,new Effect(EffectKind.Chosen,id));
        e.RevealEffects(s,m);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var me=s.Player.IdentityId;
        if(CanReady(s,me)) Ready(s,me);
        e.DrawCards(s,3);
        GameEngine.AddLastingEffect(s,new(LastingKind.Ability,effect.SourceId,1,Expiry.EndOfPhase));
    }
    public override bool PreventsIdentityAttack(GameEngine e,GameState s,string source,string target) =>
        s.Cards[source].OwnerId==s.Player.Id && GameEngine.IsVillain(s,target);
}
