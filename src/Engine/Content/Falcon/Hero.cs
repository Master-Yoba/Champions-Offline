using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Falcon;

[Card("53001a")]
internal sealed class EagleEyed : CardScript
{
    public override bool RevealsEncounterTop=>true;
    internal static int Icons(GameEngine e,GameState s,string c)
    {
        var card=e.Definition(s,c);
        return card.Boost+(card.BoostStar?1:0);
    }
    internal static int DiscardTop(GameEngine e,GameState s)=>
        e.DiscardEncounterCards(s,1).FirstOrDefault() is {} c?Icons(e,s,c):0;
    internal static List<(string,string,List<Effect>)> Targets(GameEngine e,GameState s,string id,int n)
    {
        var options=e.EnemyTargets(s).Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Damage,id,c,n,Detail:"damage")})).ToList();
        options.AddRange(e.SchemeTargets(s,id).Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.RemoveThreat,id,c,n)})));
        return options;
    }
    // EventPlayed opens after the event's entire effect queue, including target choices.
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.EventPlayed && e.HasTrait(s,w.SourceId,"Aerial") &&
        w.TargetId==id;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Prepend(s,new Effect(EffectKind.Chosen,id));
        return false;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ConcernsYou(s) && ev.Kind==EventKind.CardPlayed && ev.SourceId is {} card && e.Definition(s,card).Type!="event" && e.HasTrait(s,card,"Aerial"))
            yield return new(id,AbilityType.Response,Offer:("Eagle-Eyed: discard the top encounter card?","discard","Discard"),
                Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var n=DiscardTop(e,s);
        if(n==0 || s.Player.Form!=Form.Hero)return;
        var line=s.Zones[Zone.Upgrades].FirstOrDefault(c=>s.Cards[c].DefinitionId=="53012");
        if(line!=null)e.Pause(s,line,"Discard Talon Line for "+n+" choices?",[
            ("line","Discard",[new(EffectKind.Discard,line,line),new(EffectKind.Chosen,line,Amount:n)])],true);
    }
}

[Card("53001b")]
internal sealed class Sam : CardScript
{
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.RoundUses.GetValueOrDefault(id)==0 && s.Zones[Zone.Hand].Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        UseLimit(s.RoundUses,id);
        e.Pause(s,id,"Discard a card to search for a Bird.",s.Zones[Zone.Hand].Select(c=>
            (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.DiscardFromHand,id,c),new(EffectKind.Chosen,id)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="take")
        {
            if(x.TargetId is {} c)Move(s,c,Zone.Hand);
            Shuffle(s,Zone.PlayerDeck,e.Rng);return;
        }
        var options=s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c=>e.HasTrait(s,c,"Bird"))
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{x with {TargetId=c,Detail="take"}})).ToList();
        options.Add(("skip","Finish search",[x with {Detail="take"}]));
        e.Pause(s,x.SourceId,"Add a Bird to hand.",options);
    }
}

[Card("53002")]
internal sealed class Redwing : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>
        s.Player.Form==Form.Hero && s.Cards[id].Ready && s.Zones[Zone.EncounterDeck].Count>0 &&
        (GameEngine.VisibleEncounterTop(s) is not {} top || EagleEyed.Icons(e,s,top)>0) &&
        (e.EnemyTargets(s).Count>0 || e.SchemeTargets(s,id).Count>0);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        e.ReturnToHand(s,id);
        var n=EagleEyed.DiscardTop(e,s);
        if(n>0)e.Pause(s,id,"Deal damage or remove threat ("+n+").",EagleEyed.Targets(e,s,id,n));
    }
}

[Card("53003","53004")]
internal sealed class FlightEvents : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>
        s.Cards[id].DefinitionId=="53003"?e.EnemyTargets(s,true):e.SchemeTargets(s,id);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var attack=s.Cards[id].DefinitionId=="53003";
        if(attack && s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        if(!attack && s.Player.Status.Confused>0){s.Player.Status.Confused--;return;}
        e.Pause(s,id,"Discard the top encounter card for a bonus?",[
            ("discard","Discard",[new(EffectKind.Chosen,id,target,Detail:"discard")]),
            ("keep","Keep",[new(EffectKind.Chosen,id,target)])]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var n=x.Detail=="discard"?EagleEyed.DiscardTop(e,s):0;
        var prior=s.Queue.Count;
        if(s.Cards[x.SourceId].DefinitionId=="53003") e.QueueAttack(s,x.SourceId,4+n,new(DamageOrigin.Ability),x.TargetId);
        else e.QueueTarget(s,x.SourceId,EffectKind.RemoveThreat,3+n,x.TargetId==null?"scheme":GameEngine.Thwarting,x.TargetId);
        // Keep the complete event ahead of responses to playing it.
        if(s.Queue.Count>prior){var effect=s.Queue[^1];s.Queue.RemoveAt(s.Queue.Count-1);e.Prepend(s,effect);}
    }
}

[Card("53012")]
internal sealed class TalonLine : CardScript
{
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId is {} target)Ready(s,target);
        if(x.Amount==0)return;
        var options=s.Zones[Zone.Allies].Append(s.Player.IdentityId).Where(c=>!s.Cards[c].Ready && CanReady(s,c))
            .Select(c=>(c,"Ready "+e.TargetName(s,c),new List<Effect>{x with {TargetId=c,Amount=x.Amount-1}})).ToList();
        options.AddRange(e.EnemyTargets(s).Select(c=>(c,"Stun "+e.TargetName(s,c),new List<Effect>{
            new(EffectKind.Stun,x.SourceId,c),x with {TargetId=null,Amount=x.Amount-1}})));
        if(options.Count>0)e.Pause(s,x.SourceId,"Ready or stun ("+x.Amount+" remaining).",options);
    }
}
