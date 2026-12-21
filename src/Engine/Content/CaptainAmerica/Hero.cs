using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CaptainAmerica;

internal static class Shield
{
    public const string Code="03009";
    public static string? InPlay(GameState s)=>s.Zones[Zone.Upgrades].FirstOrDefault(id=>s.Cards[id].DefinitionId==Code);
}
[Card("03001a")]
internal sealed class CaptainAmerica : CardScript
{
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>!s.Cards[id].Ready&&CanReady(s,id)&&s.Zones[Zone.Hand].Count>0&&s.RoundUses.GetValueOrDefault("all-day")==0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>e.Pause(s,id,"I Can Do This All Day: discard a card to ready.",s.Zones[Zone.Hand].Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.DiscardFromHand,id,c),new(EffectKind.Chosen,id)})).ToList());
    public override void HandleEffect(GameEngine e,GameState s,Effect effect){UseLimit(s.RoundUses,"all-day");Ready(s,s.Player.IdentityId);}
}
[Card("03001b")]
internal sealed class SteveRogers : CardScript
{
    public override int PlayCostModifier(GameEngine e,GameState s,string source,string card)=>e.Definition(s,card).Type=="ally"&&s.RoundUses.GetValueOrDefault("allies-played")==0?-1:0;
    public override void PlayerSetup(GameEngine e,GameState s,string id)
    {
        var shield=s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId==Shield.Code);
        if(shield is not null)Move(s,shield,Zone.Hand);Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}
[Card("03002")]
internal sealed class Agent13 : CardScript
{
    public override bool TargetLapsesWhenSourceLeaves=>true;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>e.QueueTarget(s,id,EffectKind.RemoveThreat,2,"scheme",optional:true);
}
[Card("03003")]
internal sealed class FearlessDetermination : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {GameEngine.AddLastingEffect(s,new(LastingKind.StatModifier,id,1,Expiry.EndOfPhase,s.Player.IdentityId,Stat.Thwart));e.DrawCards(s,1);}
}
[Card("03004")]
internal sealed class HeroicStrike : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        e.Pause(s,id,"Heroic Strike: choose an enemy.",(target is null?PlayTargets(e,s,id):new List<string>{target}).Select(t=>(t,e.Definition(s,t).Name,new List<Effect>{new(EffectKind.Damage,id,t,6,Detail:"attack"),new(EffectKind.Chosen,id,t,Amount:symbols.Contains("Physical")||symbols.Contains("Wild")?1:0)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(effect.Amount>0&&e.EnemyTargets(s).Contains(effect.TargetId!))e.EnemyStatus(s,effect.TargetId!).Stunned=1;}
}
[Card("03005")]
internal sealed class ShieldBlock : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage&&w.TargetId==s.Player.IdentityId&&w.Amount>0&&Shield.InPlay(s) is {} shield&&s.Cards[shield].Ready;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w){Exhaust(s,Shield.InPlay(s)!);w.Amount=0;return false;}
}
[Card("03006")]
internal sealed class ShieldToss : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>Shield.InPlay(s) is not null&&s.Zones[Zone.Hand].Count>1&&e.EnemyTargets(s,true).Count>0;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        e.PauseMulti(s,id,"Shield Toss: discard cards, one per enemy to attack.",s.Zones[Zone.Hand].Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.DiscardFromHand,id,c)})).ToList(),1,Math.Min(s.Zones[Zone.Hand].Count,e.EnemyTargets(s,true).Count));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(effect.Detail=="pick")
        {
            var chosen=(effect.Cards??[]).Append(effect.TargetId!).ToList();
            if(chosen.Count==effect.Amount)
            {e.Prepend(s,chosen.Select(t=>new Effect(EffectKind.Damage,id,t,4,Detail:"attack")).ToArray());return;}
            Targets(e,s,id,effect.Amount,chosen);return;
        }
        e.ReturnToHand(s,Shield.InPlay(s)!);
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        Targets(e,s,id,effect.Amount,[]);
    }
    private static void Targets(GameEngine e,GameState s,string id,int count,List<string> chosen)=>e.Pause(s,id,"Shield Toss: choose a different enemy.",e.EnemyTargets(s,true).Where(t=>!chosen.Contains(t)).Select(t=>(t,e.Definition(s,t).Name,new List<Effect>{new(EffectKind.Chosen,id,t,count,Detail:"pick",Cards:chosen)})).ToList());
}
[Card("03007")]
internal sealed class StevesApartment : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo&&s.Cards[id].Ready;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {e.DrawCards(s,1);if(s.Player.Health<s.Player.MaxHealth)e.Heal(s,s.Player.IdentityId,1);}
}
[Card("03008")]
internal sealed class CaptainsHelmet : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.CharacterDefeat&&w.TargetId==s.Player.IdentityId&&s.Player.Form==Form.Hero;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {s.Player.Health=1;w.Cancelled=true;e.Discard(s,id);return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Discard Captain America's Helmet to remain in play with 1 hit point.");
}
[Card("03009","53034")]
internal sealed class CaptainsShield : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId&&s.Player.Form==Form.Hero&&stat==Stat.Defense?1:0;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>target==s.Player.IdentityId&&s.Player.Form==Form.Hero&&keyword==Keyword.Retaliate?1:0;
}
[Card("03010")]
internal sealed class SuperSoldierSerum : CardScript
{
    public override CardPresentation Presentation=>new(ResourceAbility:new("Physical","Exhaust to generate a physical resource.","Super-Soldier Serum is exhausted."));
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Cards[id].Ready?["Physical"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>Exhaust(s,id);
}
