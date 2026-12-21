using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.TricksterTakeover;

[Card("55035")]
internal sealed class Chains : GreenGoblin.RemoveAttachment
{
    protected override string Symbols=>"Same";
    public override string AttachmentTarget(GameEngine e,GameState s,string id)=>s.Player.IdentityId;
    public override bool PreventsReady=>true;
    public override void InitializeInPlay(GameEngine e,GameState s,string id)=>s.Cards[s.Player.IdentityId].Ready=false;
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>2;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Cards[id].AttachedTo==s.Player.IdentityId && s.Player.Form==Form.Hero && e.CanPaySame(s,2);
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)
    {
        e.Discard(s,id);
        Avatar.Shatter(s,1);
    }
}

[Card("55036")]
internal sealed class Scepter : CardScript
{
    public override bool PreventsTreacheryCancellation=>true;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        keyword==Keyword.Stalwart && target==s.Villain.CardId?1:0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.TreacheryRevealed && s.Player.Form==Form.Hero && e.CanPaySame(s,2))
            yield return new(id,AbilityType.Response,Offer:("Discard Dark Scepter?","pay","Spend two matching resources"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>
        s.Payment=new(NextId(s),s.Player.Id,effect.SourceId,2,Ability:true,Required:"Same"){ByEffect=true};
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>s.Cards[id].Zone==Zone.Attachments;
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)=>e.Discard(s,id);
}

[Card("55037","55038","55039","55040","55041","55042","55043","55044","55045","55046","55047","55048")]
internal sealed class Entourage : CardScript
{
    public override void Activating(GameEngine e,GameState s,string id,Activation a)
    {
        if(a.Attack && s.Cards[id].DefinitionId=="55038")a.Amount+=Avatar.Treacheries(e,s,3);
    }
    public override void AfterAttacking(GameEngine e,GameState s,string id,Activation a)
    {
        if(s.Cards[id].DefinitionId=="55039" && e.DiscardEncounterCards(s,1).FirstOrDefault() is {} card && e.Definition(s,card).Type=="treachery")
            Move(s,card,Zone.DealtEncounter);
    }
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        if(s.Cards[id].DefinitionId=="55040" && s.Zones[Zone.EncounterDiscard].Count(c=>e.Definition(s,c).Type=="treachery")>=5)
            e.Prepend(s,new Effect(EffectKind.Activate,id,id,Detail:"normal"));
        if(s.Cards[id].DefinitionId=="55043" && Avatar.Treacheries(e,s,3)>0)
            e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:2));
    }
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        if(s.Cards[id].DefinitionId=="55045" && Avatar.Treacheries(e,s,s.Setup.Difficulty=="expert"?3:2)>0)
            s.Cards[s.Player.IdentityId].Ready=false;
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>
        e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:1+s.Zones[Zone.Allies].Count));
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.TargetId!=id)yield break;
        if(ev.Kind==EventKind.AttackResolved && s.Cards[id].DefinitionId=="55044")
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{
                if(Avatar.Treacheries(e,s,1)>0)GameEngine.CharacterStatus(s,ev.ByIdentity?s.Player.IdentityId:ev.SourceId!).Stunned=1;
            });
        if(ev.Kind is EventKind.EnemyDefeated or EventKind.SchemeDefeated && s.Cards[id].DefinitionId!="55045")
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(effect.TargetId is {} target){Synergy.Add(s,s.Cards[target].DefinitionId,1);return;}
        var code=s.Cards[id].DefinitionId;
        if(code=="55037")
        {
            if(Avatar.Treacheries(e,s,1)>0)Move(s,id,Zone.DealtEncounter);
            return;
        }
        Avatar.Shatter(s,code is "55039" or "55040" or "55047"?2:3);
        if(code is "55041" or "55046")
            Enchantment.Pick(e,s,id,"Place a synergy counter.",s.Zones[Zone.Environments].Where(c=>GameEngine.Script(s,c) is Synergy &&
                s.Cards[c].Counters.GetValueOrDefault("synergy")<GameEngine.PlayerCount(s)),EffectKind.Chosen);
        else if(code is "55042" or "55043" or "55044" or "55048")
            Synergy.Add(s,code switch {"55042"=>"55054","55043"=>"55052","55044"=>"55055",_=>"55053"},1);
    }
}

[Card("55049","55050","55051")]
internal sealed class Lies : CardScript
{
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        var count=1+s.Zones[Zone.Allies].Count;
        e.Prepend(s,s.Cards[id].DefinitionId=="55049"?new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,count):
            new Effect(EffectKind.IndirectDamage,id,Amount:count));
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var bonus=s.Setup.Difficulty=="expert"?1:0;
        switch(s.Cards[id].DefinitionId)
        {
            case "55049":
                e.Prepend(s,new Effect(EffectKind.Chosen,id));
                if(bonus>0)e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,1));
                break;
            case "55050":
                Avatar.Shatter(s,-1);
                e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,2+bonus));
                break;
            case "55051":
                var scheme=Avatar.Swap(e,s) is "55030a" or "55031a";
                e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,bonus,Detail:scheme?"scheme":"attack"));
                break;
        }
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var cards=s.Zones[Zone.EncounterDiscard].Where(c=>e.Definition(s,c).Type=="minion").ToList();
        if(cards.Count==0)e.Prepend(s,new Effect(EffectKind.AddThreat,effect.SourceId,s.MainScheme.CardId,3));
        else e.Pause(s,effect.SourceId,"Reveal a discarded minion.",cards.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.RevealCard,c)})).ToList());
    }
}
