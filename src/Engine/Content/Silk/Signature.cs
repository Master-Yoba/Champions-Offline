using static MarvelChampions.Local.Engine.Operations;
using static MarvelChampions.Local.Engine.Content.Silk.SilkSense;
namespace MarvelChampions.Local.Engine.Content.Silk;

[Card("52002","52003","52004")]
internal sealed class SignatureEvents : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) => s.Cards[id].DefinitionId switch
    {
        "52002"=>e.EnemyTargets(s).Concat(s.Zones[Zone.SideSchemes]).Append(s.MainScheme.CardId).ToList(),
        "52003"=>e.EnemyTargets(s,true),
        _=>e.SchemeTargets(s,id)
    };
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(e.CancelLabelled(s,id))return;
        if(target==null)
        {
            var choices=PlayTargets(e,s,id).Select(c=>(c,e.TargetName(s,c),new List<Effect>{
                new(EffectKind.Chosen,id,c,Detail:"target")})).ToList();
            if(choices.Count>0)e.Pause(s,id,"Choose a target.",choices);
            return;
        }
        var t=target;
        switch(s.Cards[id].DefinitionId)
        {
            case "52002":
                var set=e.Definition(s,t).SetCode;
                var count=s.Zones[Zone.EncounterDeck].Count;
                for(int i=0;i<count;i++)
                {
                    if(e.DiscardEncounterCards(s,1).FirstOrDefault() is not {} c) break;
                    if(e.Definition(s,c).SetCode!=set) continue;
                    Tuck(e,s,c);break;
                }
                break;
            case "52003":
                var choices=Matching(e,s,t).Select(c=>(c,e.TargetName(s,c),new List<Effect>{
                    new(EffectKind.Chosen,id,t,Cards:[c])})).ToList();
                if(choices.Count==0){e.QueueAttack(s,id,7,new(DamageOrigin.Ability),t);return;}
                choices.Add(("pass","Keep tucked cards",[new(EffectKind.Chosen,id,t)]));
                e.Pause(s,id,"Spend a matching card for +2 damage and overkill?",choices);
                break;
            case "52004":
                e.Prepend(s,new Effect(EffectKind.RemoveThreat,id,t,2,Detail:GameEngine.Thwarting),new(EffectKind.Chosen,id,Detail:"wall"));
                break;
        }
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        if(x.Detail=="target"){OnPlayed(e,s,id,x.TargetId,[]);return;}
        if(x.Detail=="wall")
        {
            var schemes=e.SchemeTargets(s,id).Where(t=>Matching(e,s,t).Count>0).ToList();
            if(schemes.Count>0)e.Pause(s,id,"Remove three more threat?",schemes.Select(t=>
                (t,e.TargetName(s,t),new List<Effect>{new(EffectKind.Chosen,id,t,Detail:"select")})).ToList(),true);
            return;
        }
        if(x.Detail=="select")
        {
            e.Pause(s,id,"Spend a matching tucked card.",Matching(e,s,x.TargetId!).Select(c=>
                (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,x.TargetId,Detail:"spend",Cards:[c])})).ToList());
            return;
        }
        if(x.Cards is [var card]) Spend(e,s,card);
        if(s.Phase==Phase.GameOver)return;
        if(x.Detail=="spend")e.Prepend(s,new Effect(EffectKind.RemoveThreat,id,x.TargetId,3));
        else e.QueueAttack(s,id,x.Cards==null?7:9,new(DamageOrigin.Ability,Overkill:x.Cards!=null),x.TargetId);
    }
}

[Card("52005","52006","52007","52009")]
internal sealed class Resources : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        s.Cards[source].DefinitionId=="52009" && target==s.Player.IdentityId && stat==Stat.Thwart?1:0;
    private static string? Scoop(GameState s)=>s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId=="52005");
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Cards[id].Ready && s.Cards[id].DefinitionId switch
    {
        "52005"=>s.Player.Form==Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready,
        "52006"=>s.Player.Form==Form.AlterEgo,
        "52007"=>s.Player.Form==Form.AlterEgo && Scoop(s) is {} c && e.CanPutPermanent(s,c) ||
            e.SchemeTargets(s,id).Any(s.Zones[Zone.SideSchemes].Contains),
        _=>s.Player.Form==Form.Hero && Held(s).Count>0
    };
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        if(s.Cards[id].DefinitionId=="52005")
        {
            Exhaust(s,s.Player.IdentityId);
            e.Prepend(s,new Effect(EffectKind.RemoveThreat,id,id,2));return;
        }
        Exhaust(s,id);
        var choices=new List<(string,string,List<Effect>)>();
        switch(s.Cards[id].DefinitionId)
        {
            case "52006":
                choices.Add(("top","Tuck the top encounter card",[new(EffectKind.Chosen,id,Detail:"top")]));
                if(Held(s).Count>0 && s.Player.Health<s.Player.MaxHealth)
                    choices.Add(("heal","Heal Cindy Moon",[new(EffectKind.Heal,id,s.Player.IdentityId,Held(s).Count)]));
                break;
            case "52007":
                if(s.Player.Form==Form.AlterEgo && Scoop(s) is {} scoop && e.CanPutPermanent(s,scoop))
                    choices.Add((scoop,"Find Get the Scoop",[new(EffectKind.Chosen,id,scoop,Detail:"find")]));
                foreach(var c in e.SchemeTargets(s,id).Where(s.Zones[Zone.SideSchemes].Contains))
                    choices.Add((c,e.TargetName(s,c),[new(EffectKind.RemoveThreat,id,c,2)]));
                break;
            default:
                foreach(var c in Held(s))choices.Add((c,e.TargetName(s,c),[new(EffectKind.Chosen,id,c,Detail:"ready")]));
                break;
        }
        if(choices.Count>0)e.Pause(s,id,"Choose an effect or card.",choices);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id &&
            s.Players.FindIndex(p=>!p.Eliminated && p.Id==s.Cards[id].OwnerId) is var owner && owner>=0)
            yield return new(id,AbilityType.ForcedResponse,Effects:GameEngine.AsCharacterPlayerOf(s,owner,
                new Effect(EffectKind.Chosen,id,Detail:"look")));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        switch(x.Detail)
        {
            case "top": if(e.TakeEncounter(s,Zone.Resolving) is {} top)Tuck(e,s,top);break;
            case "look":
                var cards=s.Zones[Zone.EncounterDeck].Take(2).ToList();
                if(cards.Count>0)e.Pause(s,id,"Choose a card to tuck.",cards.Select(c=>
                    (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
                break;
            case "find": e.PutPlayerCard(s,x.TargetId!);Shuffle(s,Zone.PlayerDeck,e.Rng);break;
            case "ready":
                Spend(e,s,x.TargetId!);
                if(s.Phase==Phase.GameOver)return;
                Ready(s,s.Player.IdentityId);
                GameEngine.AddLastingEffect(s,new(LastingKind.Trait,id,0,Expiry.EndOfRound,s.Player.IdentityId,Trait:"Aerial"));
                break;
            default:Tuck(e,s,x.TargetId!);break;
        }
    }
}
