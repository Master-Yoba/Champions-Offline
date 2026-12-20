using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WinterSoldier;

[Card("54003","54012","54013","54021")]
internal sealed class Allies : CardScript
{
    static IEnumerable<string> Shield(GameEngine e,GameState s)=>GameEngine.FriendlyCharacters(s).Where(c=>e.HasTrait(s,c,"S.H.I.E.L.D"));
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        var code=s.Cards[id].DefinitionId;
        if(code=="54021"&&ev.Kind==EventKind.RoundEnded)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Discard,id,id)]);
        if(ev.SourceId!=id||ev.Kind!=(code=="54003"?EventKind.CardPlayed:EventKind.CardEnteredPlay))yield break;
        if(code=="54021")yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
        else yield return new(id,AbilityType.Response,Offer:(e.TargetName(s,id)+"?","use","Use"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        switch(s.Cards[id].DefinitionId)
        {
            case "54013":
                var gun=s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c=>e.Definition(s,c).Name=="S.H.I.E.L.D. Sidearm");
                if(gun!=null&&e.PlayTargets(s,gun).Contains(id))e.PutPlayerCard(s,gun,id);
                Shuffle(s,Zone.PlayerDeck,e.Rng);
                return;
            case "54021":
                if(x.TargetId!=null){e.GiveTough(s,x.TargetId);return;}
                var choices=new List<(string,string,List<Effect>)>{("draw","Draw 2 cards",[new(EffectKind.Draw,id,Amount:2)])};
                choices.AddRange(e.SchemeTargets(s,id).Select(t=>(t,"Remove 3 threat from "+e.TargetName(s,t),new List<Effect>{new(EffectKind.RemoveThreat,id,t,3)})));
                choices.AddRange(Shield(e,s).Where(t=>GameEngine.CharacterStatus(s,t).Tough==0).Select(t=>(t,"Give tough to "+e.TargetName(s,t),new List<Effect>{x with {TargetId=t}})));
                e.Pause(s,id,"Choose an effect.",choices);
                return;
        }
        var widow=s.Cards[id].DefinitionId=="54003";
        if(x.TargetId is {} target){if(widow)Move(s,target,Zone.Hand);else Ready(s,target);return;}
        var targets=widow?s.Zones[Zone.PlayerDiscard].Where(c=>Arm.Attack(e,s,c)):Shield(e,s).Where(c=>!s.Cards[c].Ready&&CanReady(s,c));
        var opts=targets.Select(c=>(c,e.TargetName(s,c),new List<Effect>{x with {TargetId=c}})).ToList();
        if(opts.Count>0)e.Pause(s,id,widow?"Return an Attack event.":"Ready a character.",opts);
    }
}

[Card("54032")]
internal sealed class WhiteWidow : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.PreparationResolved&&s.Cards[id].Damage>0&&e.Definition(s,w.SourceId).Cost>0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Prepend(s,new Effect(EffectKind.Heal,id,id,e.Definition(s,w.SourceId).Cost));
        return false;
    }
}
