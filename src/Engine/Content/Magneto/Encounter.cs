using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Magneto;

[Card("49028","49031")]
internal sealed class Acolytes : CardScript
{
    public override void AfterAttacking(GameEngine e,GameState s,string id,Activation a) =>
        e.DiscardTopOfDeck(s,s.Cards[id].DefinitionId=="49028" ? Math.Max(0,a.Amount) : 2);
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if(s.Cards[id].DefinitionId=="49031") e.DiscardTopOfDeck(s,4);
    }
}

[Card("49029","49030")]
internal sealed class Martyrs : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind is EventKind.SchemeDefeated or EventKind.EnemyDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect) =>
        e.DiscardTopOfDeck(s,s.Cards[effect.SourceId].DefinitionId=="49029"?9:4);
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if(s.Cards[id].DefinitionId=="49030") e.DiscardTopOfDeck(s,4);
    }
}

[Card("49038")]
internal sealed class SebastianShaw : CardScript
{
    static string Key(GameState s,string id)=>DoctorStrange.Mystic.PhaseKey(s,"attacked:"+id);
    public override bool PreventsAttack(GameEngine e,GameState s,string source,string target) =>
        source==target && s.RoundUses.ContainsKey(Key(s,source));
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AttackResolved && ev.TargetId==id && ev.Amount==0)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(!s.Zones[Zone.Minions].Contains(id)) return;
        UseLimit(s.RoundUses,Key(s,id));
        if(e.TakeEncounter(s,Zone.Boost) is {} boost) s.Cards[boost].AttachedTo=id;
    }
}

[Card("49039")]
internal sealed class Selene : CardScript
{
    public override bool PreventsAllyAttack(GameEngine e,GameState s,string source,string target) => source==target;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        var choices=s.Zones[Zone.Allies].Where(c=>e.CanLeavePlay(s,c)).Select(c=>
            (c,e.TargetName(s,c),new List<Effect>{ new(EffectKind.Discard,id,c) })).ToList();
        if(choices.Count>0) e.Pause(s,id,"Discard an ally.",choices);
    }
}

[Card("49040")]
internal sealed class Pawn : CardScript
{
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a) => e.PutMinionIntoPlay(s,id);
}

[Card("49041")]
internal sealed class InnerCircle : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        var count=s.Zones[Zone.Minions].Concat(s.Zones[Zone.SideSchemes]).Concat(s.Zones[Zone.Attachments])
            .Concat(s.Zones[Zone.Environments]).Concat(s.Zones[Zone.Villain]).Count(c=>e.HasTrait(s,c,"Hellfire"));
        if(count>0) e.Prepend(s,new Effect(EffectKind.AddThreat,id,id,2*count));
    }
}

[Card("49042")]
internal sealed class PowerAndDecadence : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        e.GiveTough(s,s.Villain.CardId);
        Move(s,id,Zone.Boost);
        s.Cards[id].AttachedTo=s.Villain.CardId;
    }
    public override void AfterActivation(GameEngine e,GameState s,string id,Activation a,bool asBoost)
    {
        if(asBoost) e.Prepend(s,new Effect(EffectKind.Activate,a.EnemyId,id,Detail:"normal",Optional:true));
    }
}
