using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Silk;

[Card("52021")]
internal sealed class MadameWeb : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id)
            yield return new(id,AbilityType.Response,Offer:("Look at the encounter deck?","look","Look"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var deck=s.Zones[Zone.EncounterDeck];
        if(x.Cards==null)
        {
            var n=new[]{Zone.Identity,Zone.Allies,Zone.Supports,Zone.Upgrades}.SelectMany(z=>s.Zones[z]).Count(c=>e.HasTrait(s,c,"Web-Warrior"));
            var cards=deck.Take(n).ToList();
            var options=cards.Select(c=>(c,e.TargetName(s,c),new List<Effect>{x with {Cards=cards,TargetId=c,Detail="discard"}})).ToList();
            options.Add(("keep","Keep all",[x with {Cards=cards}]));
            e.Pause(s,x.SourceId,"Discard one of these cards?",options);
            return;
        }
        if(x.TargetId is {} target)
        {
            if(x.Detail=="discard")Move(s,target,Zone.EncounterDiscard);
            else {deck.Remove(target);deck.Insert(0,target);}
        }
        var rest=x.Cards.Where(c=>c!=x.TargetId).ToList();
        if(rest.Count>0)e.Pause(s,x.SourceId,"Place on top. Last placed is drawn first.",rest.Select(c=>
            (c,e.TargetName(s,c),new List<Effect>{x with {Cards=rest,TargetId=c,Detail="top"}})).ToList());
    }
}

[Card("52032","52033")]
internal sealed class Warriors : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(s.Cards[id].DefinitionId=="52032" && (ev.Kind is EventKind.AttackResolved or EventKind.AllyThwarted && ev.SourceId==id ||
            ev.Kind==EventKind.CharacterDefending && ev.TargetId==id))
            yield return new(id,AbilityType.Response,Offer:("Return a Web-Warrior ally?","return","Return"),Effects:[new(EffectKind.Chosen,id)]);
        if(s.Cards[id].DefinitionId=="52033" && ev.Kind==EventKind.CardEnteredPlay && ev.SourceId is {} c &&
            s.Cards[c].Zone==Zone.Allies && e.HasTrait(s,c,"Web-Warrior"))
            yield return new(id,AbilityType.Response,Offer:("Deal one damage?","hit","Deal damage"),Effects:[new(EffectKind.Chosen,id,Detail:"hit")]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="hit"){e.QueueTarget(s,x.SourceId,EffectKind.Damage,1,"damage",null);return;}
        if(x.TargetId is {} t){e.ReturnToHand(s,t);return;}
        var options=GameEngine.FriendlyCharacters(s).Where(c=>s.Cards[c].Zone==Zone.Allies && e.HasTrait(s,c,"Web-Warrior"))
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{x with {TargetId=c}})).ToList();
        if(options.Count>0)e.Pause(s,x.SourceId,"Return a Web-Warrior ally.",options);
    }
}

[Card("52034")]
internal sealed class QuickQuip : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>s.Zones[Zone.Allies].Append(s.Player.IdentityId)
        .Where(c=>e.HasTrait(s,c,"Web-Warrior")).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>
        e.Pause(s,id,"Damage a Web-Warrior.",PlayTargets(e,s,id).Where(c=>target==null || target==c).Select(c=>
            (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.DamageFriendly,id,c,1),new(EffectKind.Chosen,id,Amount:2)})).ToList());
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId is {} c)e.EnemyStatus(s,c).Confused++;
        if(x.Amount==0)return;
        var choices=e.EnemyTargets(s).Where(t=>e.EnemyStatus(s,t).Confused<(e.HasKeyword(s,t,Keyword.Steady)?2:1))
            .Select(t=>(t,e.TargetName(s,t),new List<Effect>{x with {TargetId=t,Amount=x.Amount-1}})).ToList();
        if(choices.Count>0)e.Pause(s,x.SourceId,"Choose an enemy to confuse.",choices);
    }
}
