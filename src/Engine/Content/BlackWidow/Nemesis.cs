using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.BlackWidow;

[Card("08025")]
internal sealed class BurnNotice : ObligationCard
{
    protected override string ConsequenceLabel=>"Discard your highest-cost Preparation card, or surge if none";
    protected override void Consequence(GameEngine e,GameState s,string id)
    {
        var cards=Preparation.InPlay(e,s);
        if(cards.Count==0){e.Surge(s,id);return;}
        var highest=cards.Max(c=>e.Definition(s,c).Cost);var tied=cards.Where(c=>e.Definition(s,c).Cost==highest).ToList();
        if(tied.Count==1){e.Discard(s,tied[0]);return;}
        e.Pause(s,id,"Burn Notice: discard the Preparation card with the highest cost.",tied.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Discard,id,c)})).ToList());
    }
}
internal static class Upgrades
{
    public static int Controlled(GameState s)=>s.Zones[Zone.Upgrades].Count(c=>Controls(s, c));
}
[Card("08026")]
internal sealed class Taskmaster : CardScript
{
    // Taskmaster gets +1 SCH and +1 ATK for each upgrade you control. Boost: for this activation, the
    // villain gets +1 SCH and +1 ATK for each upgrade you control.
    // "Each upgrade you control": the player he is engaged with.
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>source==target&&s.Zones[Zone.Minions].Contains(source)&&stat is Stat.Attack or Stat.Scheme?GameEngine.AsEngagedPlayer(s,source,()=>Upgrades.Controlled(s)):0;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a){if(GameEngine.IsVillain(s,a.EnemyId))a.Amount+=Upgrades.Controlled(s);}
    // During his attack another player defended, "you" is the defending player (RR Defend: constant "you"; Q3.4 a): the
    // attack moves by the difference from the engaged player's upgrades (the player acting now is the defender's).
    public override int ActivationAttackBonus(GameEngine e,GameState s,string id)=>s.Activation is {Attack:true,DefenderId:not null} a&&a.EnemyId==id&&a.Home is not null
        ?Upgrades.Controlled(s)-GameEngine.AsEngagedPlayer(s,id,()=>Upgrades.Controlled(s)):0;
}
[Card("08027")]
internal sealed class KillerForHire : CardScript
{
    public override int InitialThreatPerPlayer=>1;
}
[Card("08029")]
internal sealed class DeadlyShot : CardScript
{
    // When Revealed (Alter-Ego): discard an upgrade you control and place 1 threat on the main scheme.
    // When Revealed (Hero): discard an upgrade you control and take 1 damage.
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var then=s.Player.Form==Form.Hero?new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,1):new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,1);
        var upgrades=s.Zones[Zone.Upgrades].Where(c=>Controls(s, c)&&e.CanLeavePlay(s,c)).ToList();
        if(upgrades.Count==0){e.Prepend(s,then);return;}
        if(upgrades.Count==1){e.Discard(s,upgrades[0]);e.Prepend(s,then);return;}
        e.Pause(s,id,"Deadly Shot: discard an upgrade you control.",upgrades.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Discard,id,c),then})).ToList());
    }
}
