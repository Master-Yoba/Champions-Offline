using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.Thor;

internal static class Engaged
{
    public static IEnumerable<string> Minions(GameState s)=>s.Zones[Zone.Minions].Where(m=>GameEngine.EngagedPlayer(s,m)==s.Player);
}
[Card("06011")]
internal sealed class Hercules : CardScript
{
    public override int OwnCostModifier(GameEngine e,GameState s,string id)=>-Engaged.Minions(s).Count();
}
[Card("06012")]
internal sealed class Valkyrie : CardScript
{
    // Response: after Valkyrie enters play, deal 2 damage to a minion (3 if paid with an energy resource).
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>
        e.Prepend(s,new Effect(EffectKind.Chosen,id,Amount:symbols.Any(v=>v is "Energy" or "Wild")?3:2));
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(!s.Zones[Zone.Allies].Contains(effect.SourceId))return;
        e.Pause(s,effect.SourceId,$"Valkyrie: deal {effect.Amount} damage to a minion?",s.Zones[Zone.Minions].Select(m=>(m,e.DisplayName(s,m),new List<Effect>{new(EffectKind.Damage,effect.SourceId,m,effect.Amount,Detail:"damage")})).ToList(),true);
    }
}
// Get Over Here!: deal 1 damage to a minion. With Aerial, engage that enemy: with one player every
// minion is already engaged with you, so it engages nobody new (RR Engage) until local multiplayer.
[Card("06014")]
internal sealed class GetOverHere() : AttackEvent(1)
{
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>s.Zones[Zone.Minions].Where(m=>e.EnemyTargets(s,true).Contains(m)).ToList();
}
internal abstract class BasicPowerInterrupt : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.BasicPower&&s.Player.Form==Form.Hero&&Eligible(e,s,w);
    protected abstract bool Eligible(GameEngine e,GameState s,InterruptWindow w);
}
[Card("06015","35019")]
internal sealed class MeanSwing : BasicPowerInterrupt
{
    // Hero Interrupt: when your hero makes a basic attack, exhaust a Weapon upgrade on your hero → +3 ATK for this attack.
    private static List<string> Weapons(GameEngine e,GameState s)=>s.Zones[Zone.Upgrades].Where(c=>s.Cards[c].Ready&&Controls(s, c)&&(s.Cards[c].AttachedTo is null||s.Cards[c].AttachedTo==s.Player.IdentityId)&&e.HasTrait(s,c,"Weapon")).ToList();
    protected override bool Eligible(GameEngine e,GameState s,InterruptWindow w)=>w.Detail=="attack"&&Weapons(e,s).Count>0;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        w.Amount+=3;var weapons=Weapons(e,s);
        if(weapons.Count==1)Exhaust(s,weapons[0]);
        else e.Pause(s,id,"Mean Swing: exhaust a Weapon upgrade.",weapons.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>Exhaust(s,effect.TargetId!);
}
[Card("06032", "33017")]
internal sealed class Teamwork : BasicPowerInterrupt
{
    // Hero Interrupt: when you use your basic thwart or attack power, exhaust an ally you control →
    // add that ally's matching power to your hero's power for this use.
    private static List<string> Allies(GameState s)=>s.Zones[Zone.Allies].Where(a=>s.Cards[a].Ready).ToList();
    protected override bool Eligible(GameEngine e,GameState s,InterruptWindow w)=>Allies(s).Count>0;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var allies=Allies(s);
        if(allies.Count==1){Add(e,s,w,allies[0]);return false;}
        e.Pause(s,id,"Teamwork: exhaust an ally.",allies.Select(a=>(a,e.DisplayName(s,a),new List<Effect>{new(EffectKind.Chosen,id,a)})).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>Add(e,s,GameEngine.PendingWindow(s)!,effect.TargetId!);
    private static void Add(GameEngine e,GameState s,InterruptWindow w,string ally)
    {
        Exhaust(s,ally);var power=e.Value(s,ally,w.Detail=="attack"?Stat.Attack:Stat.Thwart);w.Amount+=power;
        Emit(s,"Teamwork",$"Teamwork added {e.DisplayName(s,ally)}'s {power}.",ally,amount:power);
    }
}
[Card("06017","25016")]
internal sealed class HallOfHeroes : CardScript
{
    // Response: after you defeat a minion, place 1 glory counter here. Local convenience: this
    // optional response has no possible downside, so it resolves without asking.
    // Alter-Ego Action: exhaust and remove 3 glory counters → draw 3 cards.
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyDefeated&&ev.TargetId is {} minion&&e.Definition(s,minion).Type=="minion"&&ev.SourceId is {} source&&(source==s.Player.IdentityId||s.Cards.TryGetValue(source,out var card)&&card.OwnerId==s.Player.Id&&card.FacedownSourceId is null))
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(s.Zones[Zone.Supports].Contains(effect.SourceId)){s.Cards[effect.SourceId].Counters["glory"]=s.Cards[effect.SourceId].Counters.GetValueOrDefault("glory")+1;Emit(s,"Counter","Hall of Heroes gained a glory counter.",effect.SourceId);}}
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo&&s.Cards[id].Ready&&s.Cards[id].Counters.GetValueOrDefault("glory")>=3;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target){s.Cards[id].Counters["glory"]-=3;e.DrawCards(s,3);}
}
[Card("06018","35015")]
internal sealed class BattleFury : CardScript
{
    // Response: after your hero attacks and defeats a minion, deal 1 damage to your hero and discard Battle Fury → ready your hero.
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.HeroAttackResolved&&w.Defeated&&e.Definition(s,w.TargetId).Type=="minion"&&s.Zones[Zone.Upgrades].Contains(id)&&!s.Cards[s.Player.IdentityId].Ready&&CanReady(s,s.Player.IdentityId);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {e.Discard(s,id);e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,1),new Effect(EffectKind.ReadyHero,id));return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Take 1 damage and discard Battle Fury to ready your hero.");
}
[Card("06019")]
internal sealed class Jarnbjorn : CardScript
{
    // Restricted. Response: after your hero attacks an enemy, spend a [physical] resource → deal 2 damage to an enemy.
    public override int WindowAbilityCost=>1;
    public override string WindowAbilityRequiredSymbol=>"Physical";
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.HeroAttackResolved&&e.Definition(s,w.TargetId).Type is "minion" or "villain" or "leader"&&e.EnemyTargets(s).Count>0&&e.CanPaySymbol(s, "Physical", id);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){e.Prepend(s,new Effect(EffectKind.Target,id,Amount:2,Detail:"damage"));return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Spend a physical resource to deal 2 damage to an enemy.");
}
[Card("06020")]
internal sealed class Heimdall : CardScript
{
    // Response: after Heimdall enters play, look at the top 3 encounter cards. Discard 1 and put the others back in any order.
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {if(ev.Kind==EventKind.CardEnteredPlay&&ev.SourceId==id)yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,Detail:"offer")]);}
    private static List<string> Top(GameState s)=>GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Take(3).ToList();
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        switch(effect.Detail)
        {
            case "offer":
                if(!s.Zones[Zone.Allies].Contains(id)||Top(s).Count==0)return;
                e.Pause(s,id,"Heimdall: look at the top 3 encounter cards?",[("look","Look at the top 3 encounter cards",[new(EffectKind.Chosen,id,Detail:"look")])],true);return;
            case "look":
                var top=Top(s);
                e.Pause(s,id,"Heimdall: discard one of these cards.",top.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"discard",Cards:top.Where(x=>x!=c).ToList())})).ToList());return;
            case "discard":
                Move(s,effect.TargetId!,Zone.EncounterDiscard);Emit(s,"Discard","Heimdall discarded "+e.Definition(s,effect.TargetId!).Name+".",effect.TargetId);
                var rest=effect.Cards??[];
                if(rest.Count==2&&e.Definition(s,rest[0]).Name!=e.Definition(s,rest[1]).Name)
                    e.Pause(s,id,"Heimdall: choose the card to put on top.",rest.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"top",Cards:rest)})).ToList());
                return;
            case "top":
                var deck=s.Zones[Zone.EncounterDeck];var first=deck.IndexOf(effect.Cards![0]);var second=deck.IndexOf(effect.Cards[1]);
                var chosen=effect.TargetId!;var other=effect.Cards.Single(c=>c!=chosen);
                deck[Math.Min(first,second)]=chosen;deck[Math.Max(first,second)]=other;return;
        }
    }
}
[Card("06021")]
internal sealed class Invulnerability : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols){e.GainTough(s,s.Player.IdentityId);Emit(s,"Status","Your hero gained a tough status card.",id);}
}
[Card("06031","50053")]
internal sealed class UnderSurveillance : CardScript
{
    // Attach to the main scheme (max 1 per scheme): its target threat increases by 4.
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>s.Zones[Zone.Upgrades].Any(c=>c!=id&&s.Cards[c].AttachedTo==s.MainScheme.CardId&&e.Definition(s,c).Name==e.Definition(s,id).Name)?[]:[s.MainScheme.CardId];
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override int TargetThreatModifier(GameEngine e,GameState s,string id)=>4;
}
[Card("06033")]
internal sealed class SecondWind : CardScript
{
    // Action: heal 4 damage from an identity (5 if paid with a [mental] resource).
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>s.Player.Health<s.Player.MaxHealth;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {if(s.Player.Health<s.Player.MaxHealth)e.Heal(s,s.Player.IdentityId,symbols.Any(v=>v is "Mental" or "Wild")?5:4);}
}
[Card("06034","19033")]
internal sealed class EnhancedPhysique : CardScript
{
    public override CardPresentation Presentation=>new(ResourceAbility:new("Physical","Exhaust and spend 1 physical counter.","Requires hero form, a ready card and a physical counter."));
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&s.Cards[id].Ready&&s.Cards[id].Counters.GetValueOrDefault("physical")>0?["Physical"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id){Exhaust(s,id);e.SpendCounter(s,id,"physical");}
}
// Printed resource values and deck limits are handled by the engine.
[Card("06022","06023","06024")] internal sealed class BasicResources : CardScript;
