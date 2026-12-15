using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

internal abstract class ExhaustHeroAttachment : CardScript
{
    protected abstract string Symbol { get; }
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&s.Cards[s.Player.IdentityId].Ready&&e.CanPaySymbols(s,[Symbol,Symbol]);
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>2;
    public override string? AbilityRequiredSymbol=>Symbol;
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&s.Cards[s.Player.IdentityId].Ready&&s.Zones[Zone.Attachments].Contains(id);
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id){Exhaust(s,s.Player.IdentityId);e.Discard(s,id);}
}
[Card("01151")]
internal sealed class UnderAttack : CardScript
{
    // Each player chooses, in player order (M1.4).
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)=>e.Prepend(s,[.. GameEngine.EachPlayerEffects(s,id,()=>[new Effect(EffectKind.Chosen,id,Detail:"choose")])]);
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        var choices=new List<(string,string,List<Effect>)>{("threat","Place 2 threat here",[new(EffectKind.AddThreat,id,id,2)])};
        if(s.Player.Form==Form.Hero)choices.Add(("damage","Deal 3 damage to your hero",[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,3)]));
        e.Pause(s,id,"Under Attack: choose threat or damage to your hero.",choices);
    }
}
[Card("01152")]
internal sealed class VibraniumArmor : ExhaustHeroAttachment
{
    protected override string Symbol=>"Physical";
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyDamaged&&ev.TargetId==s.Cards[id].AttachedTo&&ev.Amount>0)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>s.Villain.Status.Tough=1);
    }
}
[Card("01153")]
internal sealed class ConcussionBlasters : ExhaustHeroAttachment
{
    protected override string Symbol=>"Energy";
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>s.Cards[source].AttachedTo==target&&keyword==Keyword.Retaliate?1:0;
}
[Card("01154")]
internal sealed class ConcussiveBlast : CardScript
{
    private static void DamageAll(GameEngine e,GameState s,string id)=>e.Prepend(s,s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(t=>new Effect(EffectKind.DamageFriendly,id,t,1)).ToArray());
    // "Each friendly character": every player's (RR "Friendly", D039); the boost names "each character you control".
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>e.Prepend(s,[..GameEngine.EachPlayerEffects(s,id,()=>s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(t=>new Effect(EffectKind.DamageFriendly,id,t,1)))]);
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>DamageAll(e,s,id);
}
