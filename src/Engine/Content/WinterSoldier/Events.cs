using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WinterSoldier;

[Card("54014")]
internal sealed class Firepower : CardScript
{
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    static IEnumerable<string> Weapons(GameEngine e,GameState s)=>s.Zones[Zone.Upgrades].Where(c=>s.Cards[c].Ready&&e.HasTrait(s,c,"Weapon"));
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>Weapons(e,s).Any()&&e.EnemyTargets(s,true).Count>0;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>HandleEffect(e,s,new(EffectKind.Chosen,id));
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        if(x.Detail=="fire")
        {
            if(x.Amount>0&&e.EnemyTargets(s,true).Count>0)
                e.Prepend(s,new Effect(EffectKind.Target,id,Amount:3,Detail:"attack"){Damage=new(DamageOrigin.Ability,Ranged:true)},x with {Amount=x.Amount-1});
            return;
        }
        var n=x.Amount;
        if(x.TargetId is {} weapon){Exhaust(s,weapon);n++;}
        var options=Weapons(e,s).Select(c=>(c,e.TargetName(s,c),new List<Effect>{x with {TargetId=c,Amount=n}})).ToList();
        if(x.Detail!="finish"&&n<3&&options.Count>0)
        {
            if(n>0)options.Add(("finish","Finish exhausting weapons",[x with {TargetId=null,Amount=n,Detail="finish"}]));
            e.Pause(s,id,"Exhaust a Weapon.",options);
            return;
        }
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        e.Prepend(s,new Effect(EffectKind.Chosen,id,Amount:n,Detail:"fire"));
    }
}

[Card("54016")]
internal sealed class Spoiling : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>!s.Cards[s.Player.IdentityId].Ready&&CanReady(s,s.Player.IdentityId)&&s.Zones[Zone.EncounterDeck].Any(c=>e.Definition(s,c).Type=="minion");
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(e.DiscardUntil(s,d=>d.Type=="minion") is not {} minion)return;
        e.Prepend(s,new Effect(EffectKind.ReadyHero,id,s.Player.IdentityId));
        e.PutMinionIntoPlay(s,minion);
    }
}

[Card("54017")]
internal sealed class Stance : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.MinionEntered&&s.Player.Form==Form.Hero&&GameEngine.EngagedWithYou(s,w.TargetId);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Discard(s,id);
        e.Prepend(s,new Effect(EffectKind.Chosen,id),BlackWidow.Preparation.Resolved(id));
        return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId is {} t)Move(s,t,Zone.Hand);
        else
        {
            var options=s.Zones[Zone.PlayerDeck].Where(c=>Arm.Attack(e,s,c)).Select(c=>(c,e.TargetName(s,c),new List<Effect>{x with {TargetId=c}})).ToList();
            if(options.Count>0){e.Pause(s,x.SourceId,"Choose an Attack event.",options);return;}
        }
        Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}

[Card("54022","54023")]
internal sealed class Team : CardScript
{
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        if(s.Cards[id].DefinitionId=="54022")
        {
            e.QueueAttack(s,id,6,new(DamageOrigin.Ability),target);
            s.Queue.Add(new(EffectKind.Chosen,id));
            return;
        }
        var options=s.Zones[Zone.PlayerDiscard].Where(c=>e.Definition(s,c).Type=="upgrade"&&e.HasTrait(s,c,"Preparation")&&e.CanPutPermanent(s,c))
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList();
        if(options.Count>0)e.Pause(s,id,"Put a Preparation into play.",options);
        e.QueueAttack(s,id,4,new(DamageOrigin.Ability),target);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId is {} t)e.PutPlayerCard(s,t);
        else foreach(var c in GameEngine.FriendlyCharacters(s).Where(c=>e.Definition(s,c).Name is "Winter Soldier" or "Captain America"))e.GiveTough(s,c);
    }
}
