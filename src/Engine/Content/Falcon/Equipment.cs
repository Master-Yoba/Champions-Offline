using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Falcon;

[Card("53005")]
internal sealed class UpAndAway : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.BoostTurning && s.Player.Form==Form.Hero && s.Activation is { Attack:true } &&
        s.Cards[w.SourceId].Zone==Zone.Boost && s.Zones[Zone.EncounterDeck].Count>0;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var boost=w.SourceId;var top=s.Zones[Zone.EncounterDeck][0];
        e.Pause(s,id,"Choose the boost card.",new[]{boost,top}.Select(c=>
            (c,e.TargetName(s,c)+" ("+EagleEyed.Icons(e,s,c)+")",new List<Effect>{
                new(EffectKind.Chosen,id,c,Cards:[boost])})).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var boost=x.Cards![0];var c=x.TargetId!;
        if(c!=boost && s.Activation is {} a)
        {
            var index=a.BoostIds.IndexOf(boost);
            if(index<0)return;
            a.BoostIds[index]=c;
            Move(s,c,Zone.Boost);
            Move(s,boost,Zone.EncounterDeck);
            s.Zones[Zone.EncounterDeck].Remove(boost);
            s.Zones[Zone.EncounterDeck].Insert(0,boost);
            for(var i=0;i<s.Queue.Count;i++)
            {
                var item=s.Queue[i];
                if(item.Kind==EffectKind.FinishBoostCard && item.SourceId==boost)s.Queue[i]=item with {SourceId=c};
                if(item.Resume is {Kind:WindowKind.BoostTurning} resume && resume.SourceId==boost)resume.SourceId=c;
            }
        }
        var n=EagleEyed.Icons(e,s,c);
        if(n>0)e.Prepend(s,new Effect(EffectKind.Draw,x.SourceId,Amount:n));
    }
}

[Card("53006")]
internal sealed class Flock : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>s.Cards[id].Counters["bird"]=5;
    public override bool ResourceFor(GameEngine e,GameState s,string id,string? payingFor)=>
        payingFor!=null && e.HasTrait(s,payingFor,"Aerial");
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>
        s.Cards[id].Counters.GetValueOrDefault("bird")>0?["Energy"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)
    {
        if(--s.Cards[id].Counters["bird"]==0)e.Discard(s,id);
    }
}

[Card("53007")]
internal sealed class SoupKitchen : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>
        s.Player.Form==Form.AlterEgo && s.Cards[id].Ready && s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        Exhaust(s,s.Player.IdentityId);
        GameEngine.AddLastingEffect(s,new(LastingKind.CostReduction,id,2,Expiry.EndOfPhase,CardType:"ally|support",ConsumeOnPlay:true));
        e.Prepend(s,new Effect(EffectKind.Heal,id,s.Player.IdentityId,e.Value(s,s.Player.IdentityId,Stat.Recovery),Optional:true));
    }
}

[Card("53008","53010","53013","53037")]
internal sealed class Defenses : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        s.Cards[source].DefinitionId=="53013" && stat==Stat.Defense && target==s.Player.IdentityId?1:0;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Cards[id].DefinitionId=="53037")s.Cards[id].Counters["alert"]=3;
    }
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var damage=w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.Amount>0;
        if(s.Cards[id].DefinitionId=="53037")return damage && s.Activation?.DefenderId==w.TargetId && s.Cards[id].Counters.GetValueOrDefault("alert")>0;
        if(s.Player.Form!=Form.Hero)return false;
        return s.Cards[id].DefinitionId switch
        {
            "53008"=>damage && w.TargetId!=s.Player.IdentityId && GameEngine.FriendlyCharacters(s).Contains(w.TargetId),
            "53010"=>s.Cards[id].Ready && (w.Kind==WindowKind.BasicPower ||
                w.Kind==WindowKind.HeroDefending && s.Activation?.DefenderId==s.Player.IdentityId),
            _=>damage && w.TargetId==s.Player.IdentityId && s.Cards[id].Ready
        };
    }
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        switch(s.Cards[id].DefinitionId)
        {
            case "53008":
                w.Amount=0;
                e.Discard(s,id);
                e.SetForm(s,Form.AlterEgo);
                var p=s.Players.FindIndex(p=>p.IdentityId==w.TargetId && p.Form==Form.Hero);
                if(p>=0)AsPlayer(s,p,()=>e.SetForm(s,Form.AlterEgo));
                break;
            case "53010":
                Exhaust(s,id);
                var n=EagleEyed.DiscardTop(e,s);
                if(w.Kind==WindowKind.BasicPower)w.Amount+=n;
                else {s.Activation!.Defense+=n;s.Activation.DefenseBonus+=n;}
                break;
            case "53037":
                w.Amount--;
                if(--s.Cards[id].Counters["alert"]==0)e.Discard(s,id);
                if(e.SchemeTargets(s,id).Count>0)e.Prepend(s,new Effect(EffectKind.Target,id,Amount:1,Detail:"scheme"));
                break;
            default:
                Exhaust(s,id);
                w.Amount--;
                e.Prepend(s,new Effect(EffectKind.Target,id,Amount:1,Detail:"damage"));
                break;
        }
        return false;
    }
}

[Card("53011")]
internal sealed class DrawTheirFire : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.VillainPhaseBegan && s.Player.Form==Form.Hero)
            yield return new(id,AbilityType.Response,Offer:("Discard Draw Their Fire?","defend","Defend without exhausting"),
                Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        e.Discard(s,x.SourceId);
        GameEngine.AddLastingEffect(s,new(LastingKind.Ability,x.SourceId,0,Expiry.EndOfPhase,s.Player.IdentityId,CardType:"defend-ready"));
    }
}

[Card("53009")]
internal sealed class Recon : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero && s.Cards[id].Ready;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>
        e.ChoosePlayer(s,id,"Deal a facedown encounter card to whom?",()=>[new(EffectKind.Chosen,id,Detail:"deal")]);
    public override bool CanReplaceDeal(GameState s,string source)=>s.Cards[source].Counters.GetValueOrDefault("recon")>0;
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var counters=s.Cards[x.SourceId].Counters;
        if(x.Detail=="deal")
        {
            e.Prepend(s,x with {Detail="add"});
            e.DealEncounter(s);
        }
        else
        {
            counters["recon"]=counters.GetValueOrDefault("recon")+(x.Detail=="add"?1:-1);
            if(x.Detail=="prevent" && x.TargetId is {} card && s.Cards[card].Zone==Zone.Resolving)
                Move(s,card,Zone.EncounterDiscard);
        }
    }
}
