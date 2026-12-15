using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Cyclops;

[Card("33027")]
internal sealed class LostVisor : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        Move(s,id,Zone.Supports);e.EntersPlay(s,id);
        var visor=s.Zones[Zone.Hand].Concat(s.Zones[Zone.PlayerDeck]).Concat(s.Zones[Zone.PlayerDiscard]).Concat(s.Zones[Zone.Upgrades])
            .FirstOrDefault(c=>s.Cards[c].DefinitionId=="33003");
        if(visor is null)return;
        var deck=s.Cards[visor].Zone==Zone.PlayerDeck;
        Move(s,visor,Zone.Captured);s.Cards[visor].AttachedTo=id;
        if(deck)Shuffle(s,Zone.PlayerDeck,e.Rng);
        Emit(s,"Capture","The visor is facedown under Lost Visor.",id,visor);
    }
    public override bool PreventsIdentityAttacking(GameState s,string id)=>true;
    public override bool PreventsIdentityAttack(GameEngine e,GameState s,string source,string target)=>true;
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>
        s.Player.Form==Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready && s.Zones[Zone.Supports].Contains(id);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        Exhaust(s,s.Player.IdentityId);
        if(s.Zones[Zone.Captured].FirstOrDefault(c=>s.Cards[c].AttachedTo==id) is {} visor)
        {s.Cards[visor].AttachedTo=null;Move(s,visor,Zone.Hand);}
        Move(s,id,Zone.Removed);
    }
}
[Card("33028")]
internal sealed class MisterSinister : CardScript
{
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if(s.Player.Status.Stunned>0)e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,2));
        else s.Player.Status.Stunned=1;
    }
}
[Card("33029")]
internal sealed class GeneticManipulation : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var card=GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Concat(s.Zones[Zone.EncounterDiscard])
            .FirstOrDefault(c=>s.Cards[c].DefinitionId=="33030");
        RedSkull.ZolaLab.Reveal(e,s,card);
    }
}
[Card("33030")]
internal sealed class GeneTherapy : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e,GameState s,string id) =>
        e.EnemyTargets(s).Where(t=>!s.Zones[Zone.Attachments].Any(a=>s.Cards[a].AttachedTo==t && s.Cards[a].DefinitionId=="33030"))
            .GroupBy(t=>e.Definition(s,t).Attack).OrderBy(g=>g.Key).FirstOrDefault()?.ToList()??[];
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        keyword is Keyword.Piercing or Keyword.Overkill && s.Cards[source].AttachedTo==target ? 1:0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked && ev.SourceId==s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.Discard(s,id));
    }
}
[Card("33031")]
internal sealed class ConcussiveForce : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(s.Zones[Zone.Minions].FirstOrDefault(c=>s.Cards[c].DefinitionId=="33028") is {} enemy)
            e.Prepend(s,new Effect(EffectKind.Activate,enemy,id,Detail:"normal"));
        else if(s.Player.Form==Form.Hero)e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,2));
        else e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,2));
    }
}
