using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45184a","45184b","45184c","45185a","45185b","45185c","45186a","45186b","45186c")]
internal sealed class Nur : CardScript
{
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        source==target && keyword==Keyword.Overkill && s.Cards[source].DefinitionId.EndsWith('a') ? 1 : 0;
    internal static bool Change(GameEngine e,GameState s,char face)
    {
        var v=s.Villain;
        var id=v.CardId;
        var code=s.Cards[id].DefinitionId;
        if (code[^1]==face) return false;
        s.Cards[id]=s.Cards[id] with {DefinitionId=code[..^1]+face};
        var n=e.Definition(s,id).Stage switch {"I"=>1,"II"=>2,_=>3};
        Emit(s,"Form","Apocalypse changes to "+e.Definition(s,id).Traits.Last()+".",id);
        switch (face)
        {
            case 'a':
                GameEngine.EachPlayer(s,id,()=>e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:n)));
                break;
            case 'b':
                e.Prepend(s,[..s.Zones[Zone.MainScheme].Concat(s.Zones[Zone.SideSchemes]).Select(c=>new Effect(EffectKind.AddThreat,id,c,n))]);
                break;
            case 'c':
                v.Status.Stunned=v.Status.Confused=0;
                if (e.HealTargets(s).Contains(id)) e.Heal(s,id,n);
                break;
        }
        return true;
    }
}

[Card("45147a","45147b","45148b")]
internal sealed class Pyramid : CardScript
{
    public override void SchemeSetup(GameEngine e,GameState s,string id) => GameEngine.EachPlayer(s,id,()=>e.DealEncounter(s));
    static void Reveal(GameEngine e,GameState s,string id) => GameEngine.AsFirstPlayer(s,id,()=>{
        if (e.DiscardUntil(s,d=>d.Traits.Contains("Superpower")) is {} card)
            e.Prepend(s,new Effect(EffectKind.RevealCard,card));
    });
    public override void MainSchemeRevealed(GameEngine e,GameState s,string id)
    {
        if (s.Cards[id].DefinitionId=="45148b") Reveal(e,s,id);
    }
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e,GameState s,string id)
    {
        var counters=s.Cards[id].Counters;
        counters["power"]=counters.GetValueOrDefault("power")+1;
        if (counters["power"]<4) return;
        counters["power"]-=4;
        Reveal(e,s,id);
    }
}

[Card("45149","45150","45151","45152","45153","45154","45155")]
internal sealed class Superpower : CardScript
{
    static char Face(GameState s,string id) => s.Cards[id].DefinitionId switch {
        "45150" or "45153"=>'a',"45151" or "45154"=>'b',_=>'c' };
    public override void InitializeInPlay(GameEngine e,GameState s,string id)
    {
        if (s.Cards[id].DefinitionId=="45149") Nur.Change(e,s,'c');
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if (!Nur.Change(e,s,Face(s,id))) e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"normal"));
        else if (e.Definition(s,id).Type=="side_scheme") s.Villain.Status.Tough=1;
        else
        {
            var counters=s.Cards[s.MainScheme.CardId].Counters;
            counters["power"]=counters.GetValueOrDefault("power")+1;
        }
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>WhenRevealed(e,s,id));
        if (ev.Kind==EventKind.AttackInitiated && ev.SourceId==s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>{
                s.Player.Status.Stunned=1;
                s.Activation!.ChargeIds.Add(id);
            });
    }
    public override void AfterActivation(GameEngine e,GameState s,string id,Activation a,bool asBoost)
    {
        if (!asBoost || !e.Definition(s,id).BoostStar) return;
        if (s.Cards[id].DefinitionId=="45149") e.Prepend(s,new Effect(EffectKind.RevealCard,id));
        else Nur.Change(e,s,Face(s,id));
    }
}
