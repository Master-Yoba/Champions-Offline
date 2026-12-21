using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Thor;
namespace MarvelChampions.Local.Engine.Content.DoctorStrange;

[Card("09012", "56042")]
internal sealed class BrotherVoodoo : CardScript
{
    // Response: after Brother Voodoo enters play, search the top 5 cards of your deck for an event and
    // add it to your hand. Shuffle your deck.
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay&&ev.SourceId==id)
            yield return new(id,AbilityType.Response,Offer:("Brother Voodoo: search the top 5 cards of your deck for an event?","search","Search for an event"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(effect.TargetId is {} card){Move(s,card,Zone.Hand);Shuffle(s,Zone.PlayerDeck,e.Rng);Emit(s,"Search","Brother Voodoo added "+e.Definition(s,card).Name+" to your hand.",card);return;}
        var events=s.Zones[Zone.PlayerDeck].Take(5).Where(c=>e.Definition(s,c).Type=="event").GroupBy(c=>s.Cards[c].DefinitionId).Select(g=>g.First()).ToList();
        if(events.Count==0){Shuffle(s,Zone.PlayerDeck,e.Rng);Emit(s,"Search","Brother Voodoo found no event.",id);return;}
        e.Pause(s,id,"Brother Voodoo: choose an event.",events.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    }
}
[Card("09013")]
internal sealed class Clea : CardScript
{
    // Interrupt: when Clea is defeated, shuffle her into her owner's deck (instead of the discard pile).
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.CharacterDefeat&&w.TargetId==id&&s.Zones[Zone.Allies].Contains(id);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Discard(s,id);Move(s,id,Zone.PlayerDeck);Shuffle(s,Zone.PlayerDeck,e.Rng);
        Emit(s,"Shuffle","Shuffled Clea into the deck.",id);return false;
    }
    public override CardPresentation Presentation=>new(OfferDescription:"Clea: shuffle her into your deck.");
}
[Card("09014")]
internal sealed class IronFist : CardScript
{
    // Iron Fist enters play with 2 mystic counters. Interrupt (errata): when Iron Fist attacks an enemy,
    // remove 1 mystic counter → stun that enemy and deal 1 damage to it. If that defeats the enemy, the
    // attack has no target: no attack, no consequential damage (FFG ruling, Jan 2024).
    public override void InitializeInPlay(GameEngine e,GameState s,string id)=>s.Cards[id].Counters["mystic"]=2;
    public override bool InterceptsAllyAttack(GameEngine e,GameState s,string id,string target)
    {
        if(s.Cards[id].Counters.GetValueOrDefault("mystic")==0)return false;
        e.Pause(s,id,"Iron Fist attacks: remove a mystic counter to stun "+e.DisplayName(s,target)+" and deal 1 damage to it?",
            [("use","Remove a mystic counter",[new(EffectKind.Chosen,id,target,Detail:"mystic"),new(EffectKind.Chosen,id,target,Detail:"attack")]),
             ("pass","Attack without it",[new(EffectKind.Chosen,id,target,Detail:"attack")])]);
        return true;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;var target=effect.TargetId!;
        if(effect.Detail=="mystic")
        {
            s.Cards[id].Counters["mystic"]--;
            if(!e.EnemyTargets(s).Contains(target))return;
            e.EnemyStatus(s,target).Stunned=1;Emit(s,"Status","Iron Fist stunned "+e.DisplayName(s,target)+".",id,target);
            e.Prepend(s,new Effect(EffectKind.Damage,id,target,1,Detail:"damage"));return;
        }
        if(!s.Zones[Zone.Allies].Contains(id)||!e.EnemyTargets(s,true).Contains(target)){Emit(s,"Fizzle","Iron Fist's attack has no target.",id);return;}
        e.Prepend(s,new Effect(EffectKind.Damage,id,target,e.Value(s,id,Stat.Attack),Detail:"ally-attack"),new Effect(EffectKind.Consequence,id,Amount:e.Value(s,id,Stat.AttackConsequence)));
    }
}
[Card("09015","16013")]
internal sealed class DesperateDefense : CardScript
{
    // Hero Interrupt (defense): when your hero defends against an attack, it gets +2 DEF for that
    // attack. If you take no damage from that attack, ready your hero.
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.HeroDefending&&s.Player.Form==Form.Hero;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {if(s.Activation is {} a){if(a.Defense>0)a.Defense+=2;a.DefenseBonus+=2;a.ReadyIfUndamaged=true;}return false;}
}
[Card("09016")]
internal sealed class MomentumShift : CardScript
{
    // Hero Action (attack): heal 2 damage from your hero → deal 2 damage to an enemy. The cost must heal
    // the full 2 damage (FFG ruling); a stun replaces the attack after the cost is paid.
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>s.Player.MaxHealth-s.Player.Health>=2;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        e.Heal(s,s.Player.IdentityId,2);
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;Emit(s,"Status","Stunned replaced the attack.",id);return;}
        e.QueueTarget(s,id,EffectKind.Damage,2,"attack",target);
    }
}
[Card("09019", "56044")]
internal sealed class NightNurse : CardScript
{
    // Uses (3 medical counters). Action: exhaust and remove a medical counter → heal 1 damage from a hero and discard 1
    // status card from it (tough too: FFG ruling). Either part may change the game. Any player's hero (Q3.3 P14); her
    // controller chooses the hero and the status card, and each part resolves as that hero's player.
    private static List<string> Statuses(GameState s)=>new[]{("stunned",s.Player.Status.Stunned),("confused",s.Player.Status.Confused),("tough",s.Player.Status.Tough)}.Where(x=>x.Item2>0).Select(x=>x.Item1).ToList();
    private static List<int> Heroes(GameState s)=>Enumerable.Range(0,s.Players.Count).Where(p=>!s.Players[p].Eliminated&&AsPlayer(s,p,()=>s.Player.Form==Form.Hero&&(s.Player.Health<s.Player.MaxHealth||Statuses(s).Count>0))).ToList();
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Cards[id].Ready&&s.Cards[id].Counters.GetValueOrDefault("medical")>0&&Heroes(s).Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        e.SpendCounter(s,id,"medical");
        var heroes=Heroes(s);
        if(heroes.Count==1){Treat(e,s,id,heroes[0]);return;}
        e.Pause(s,id,"The Night Nurse: choose a hero.",heroes.Select(p=>(s.Players[p].IdentityId,e.TargetName(s,s.Players[p].IdentityId),new List<Effect>{new(EffectKind.Chosen,id,s.Players[p].IdentityId,Detail:"hero")})).ToList());
    }
    private static void Treat(GameEngine e,GameState s,string id,int p)
    {
        var hero=s.Players[p].IdentityId;
        var statuses=AsPlayer(s,p,()=>{if(s.Player.Health<s.Player.MaxHealth)e.Heal(s,hero,1);return Statuses(s);});
        if(statuses.Count==1)Remove(e,s,id,p,statuses[0]);
        else if(statuses.Count>1)e.Pause(s,id,"The Night Nurse: discard a status card.",statuses.Select(k=>(k,"Discard "+k,new List<Effect>{new(EffectKind.Chosen,id,hero,Detail:k)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var p=s.Players.FindIndex(x=>x.IdentityId==effect.TargetId);if(p<0)return;
        if(effect.Detail=="hero")Treat(e,s,effect.SourceId,p);else Remove(e,s,effect.SourceId,p,effect.Detail!);
    }
    private static void Remove(GameEngine e,GameState s,string id,int p,string kind)
    {
        var st=s.Players[p].Status;
        if(kind=="stunned")st.Stunned=0;else if(kind=="confused")st.Confused=0;else e.DiscardTough(s,s.Players[p].IdentityId);
        Emit(s,"Status","The Night Nurse discarded a "+kind+" status card.",id);
    }
}
[Card("09020","38013")]
internal sealed class Unflappable : CardScript
{
    // Response: after you defend against an attack and take no damage, exhaust → draw 1 card. Only your
    // identity defending counts; a tough status card leaves it undamaged (FFG rulings).
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.HeroDefended&&w.Detail=="undamaged"&&s.Cards[id].Ready;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){Exhaust(s,id);e.DrawCards(s,1);return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Exhaust Unflappable to draw 1 card.");
}
[Card("09021")]
internal sealed class Warning : CardScript
{
    // Interrupt (errata, no Defense trait): when a hero would take any amount of damage, reduce it by 1. Any player's hero
    // (Q3.3 P14).
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage&&w.Amount>0&&s.Players.Any(p=>!p.Eliminated&&p.IdentityId==w.TargetId&&p.Form==Form.Hero);
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w){w.Amount--;return false;}
}
[Card("09022","09023","09024", "32022", "32023", "32024", "32052", "32053", "32054")] internal sealed class BasicResources : CardScript;
[Card("09026")]
internal sealed class TheSorcererSupreme : CardScript
{
    // Play only if you have the Mystic trait. You get +1 hand size while in hero form.
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"Mystic");
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId&&s.Player.Form==Form.Hero&&stat==Stat.HandSize?1:0;
}
[Card("09037")]
internal sealed class SkilledStrike : BasicPowerInterrupt
{
    // Interrupt: when your hero makes a basic attack, it gets +2 ATK for that attack (played after the
    // hero exhausts; FFG ruling).
    protected override bool Eligible(GameEngine e,GameState s,InterruptWindow w)=>w.Detail=="attack";
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w){w.Amount+=2;return false;}
}
[Card("09038")]
internal sealed class Foiled : CardScript
{
    // Interrupt: when a boost card is turned faceup during a scheme activation, cancel its boost icons
    // (those it gained too; FFG ruling). A card with no icons is no target.
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.BoostRevealed&&w.Detail=="scheme"&&w.Amount>0;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w){w.Amount=0;s.Cards[w.SourceId].Counters["boost:cancelled"]=1;return false;}
}
[Card("09039")]
internal sealed class IronManAlly : CardScript
{
    // Reduce the cost to play each upgrade on Iron Man by 1.
    public override int TargetCostModifier(GameEngine e,GameState s,string source,string card,string target)=>
        source==target&&e.Definition(s,card).Type=="upgrade"?-1:0;
}
