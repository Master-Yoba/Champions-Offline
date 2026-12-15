using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.DoctorStrange;

internal static class Mystic
{
    // The printed cost of the top Invocation card, or null when the deck is empty.
    public static int? TopCost(GameEngine e,GameState s)=>e.InvocationTop(s) is {} top?e.Definition(s,top).Cost:null;
    // "A Doctor Strange card": a card of the hero's own set (Mystical Studies).
    public static bool Signature(GameEngine e,GameState s,string id)=>e.Definition(s,id).SetCode==e.Catalog.Definitions[e.Identity(s).HeroFace].SetCode;
    public static string PhaseKey(GameState s,string name)=>name+":"+(s.Phase is Phase.Villain or Phase.VillainBoundary?"villain":"player");
    // Characters in play, for status cards (Seven Rings, Vapors of Valtorr).
    public static IEnumerable<string> Characters(GameEngine e,GameState s)=>
        s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Concat(e.EnemyTargets(s));
    public static Statuses StatusOf(GameEngine e,GameState s,string id)=>id==s.Player.IdentityId?s.Player.Status:e.EnemyStatus(s,id);
}
[Card("09001a")]
internal sealed class DoctorStrange : CardScript
{
    // Spell Mastery — Action: exhaust Doctor Strange and pay the cost of the top Invocation card →
    // resolve its Special. A free Invocation card needs no payment.
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>CanResolvePaidAbility(e,s,id)&&e.CanAfford(s,id,Mystic.TopCost(e,s)??0);
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>Mystic.TopCost(e,s) is >0 and var cost?cost:null;
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&s.Cards[id].Ready&&e.InvocationTop(s) is not null;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>e.ResolveInvocation(s,id);
    public override string? PaidAbilityName(GameEngine e,GameState s,string id)=>e.InvocationTop(s) is {} top?"Spell Mastery: "+e.Definition(s,top).Name:null;
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id){Exhaust(s,id);e.ResolveInvocation(s,id);}
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index)=>"Spell Mastery: resolve "+e.Definition(s,e.InvocationTop(s)!).Name;
}
[Card("09001b")]
internal sealed class StephenStrange : CardScript
{
    // Natural Talent — Action: discard the top card of the Invocation deck (limit once per phase).
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>e.InvocationTop(s) is not null&&s.RoundUses.GetValueOrDefault(Mystic.PhaseKey(s,"natural-talent"))==0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target){UseLimit(s.RoundUses,Mystic.PhaseKey(s,"natural-talent"));e.DiscardInvocationTop(s,id);}
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index)=>"Natural Talent: discard "+e.Definition(s,e.InvocationTop(s)!).Name;
}
[Card("09002")]
internal sealed class Wong : CardScript
{
    // Action: exhaust Wong → heal 1 damage from your identity or discard the top Invocation card.
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Cards[id].Ready&&(s.Player.Health<s.Player.MaxHealth||e.InvocationTop(s) is not null);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        var choices=new List<(string,string,List<Effect>)>();
        if(s.Player.Health<s.Player.MaxHealth)choices.Add(("heal","Heal 1 damage from "+e.DisplayName(s,s.Player.IdentityId),[new(EffectKind.Heal,id,s.Player.IdentityId,1)]));
        if(e.InvocationTop(s) is {} top)choices.Add(("invocation","Discard "+e.Definition(s,top).Name+" from the Invocation deck",[new(EffectKind.Chosen,id)]));
        if(choices.Count==1)e.Prepend(s,choices[0].Item3.ToArray());else e.Pause(s,id,"Wong: choose one.",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>e.DiscardInvocationTop(s,effect.SourceId);
}
[Card("09003")]
internal sealed class AstralProjection : CardScript
{
    // Hero Action (thwart): remove 3 threat from a scheme and look at the top encounter card; 1 more
    // threat for each boost icon on it.
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.SchemeTargets(s,id);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Player.Status.Confused>0){s.Player.Status.Confused--;Emit(s,"Status","Confused replaced the thwart.",id);return;}
        if(GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).FirstOrDefault() is {} top)e.CountBoostIconsThen(s,id,[top],"astral",target);
        else e.QueueTarget(s,id,EffectKind.RemoveThreat,3,"scheme",target);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail!="astral"||effect.Cards is not [var top])return;
        var icons=e.CountedIcons(s,effect.Cards);
        e.Notify(s,"ForcedInterrupt",$"Astral Projection: the top encounter card is {e.Definition(s,top).Name} ({icons} boost icon(s)).",top);
        e.QueueTarget(s,effect.SourceId,EffectKind.RemoveThreat,3+icons,"scheme",effect.TargetId);
    }
}
[Card("09004")]
internal sealed class MagicBlast : CardScript
{
    // Hero Action (attack): deal 5 damage to an enemy and discard the top card of your deck; its printed
    // resource decides the rest (stun, 2 more damage as a separate instance, confuse; wild: all). Only
    // the presence of a resource type counts (FFG rulings).
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;Emit(s,"Status","Stunned replaced the attack.",id);return;}
        List<Effect> Blast(string enemy)=>[new(EffectKind.Damage,id,enemy,5,Detail:"attack"),new(EffectKind.Chosen,id,enemy)];
        if(target is not null){s.Queue.AddRange(Blast(target));return;}
        e.Pause(s,id,"Magic Blast: choose an enemy.",PlayTargets(e,s,id).Select(t=>(t,e.DisplayName(s,t),Blast(t))).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(e.DiscardTopOfDeck(s,1).FirstOrDefault() is not {} card)return;
        var printed=e.Definition(s,card).Resources.Select(r=>r.Symbol).ToHashSet();bool Has(string symbol)=>printed.Contains(symbol)||printed.Contains("Wild");
        var enemy=effect.TargetId!;
        if(!e.EnemyTargets(s).Contains(enemy))return;
        var status=e.EnemyStatus(s,enemy);
        if(Has("Physical")){status.Stunned=1;Emit(s,"Status","Magic Blast stunned "+e.DisplayName(s,enemy)+".",effect.SourceId,enemy);}
        if(Has("Mental")){status.Confused=1;Emit(s,"Status","Magic Blast confused "+e.DisplayName(s,enemy)+".",effect.SourceId,enemy);}
        if(Has("Energy"))e.Prepend(s,new Effect(EffectKind.Damage,effect.SourceId,enemy,2,Detail:"damage"));
    }
}
[Card("09005")]
internal sealed class MasterOfTheMysticArts : CardScript
{
    // Hero Action: pay the printed cost of the top Invocation card → resolve its Special, then place
    // it back on top of the Invocation deck. The added cost is part of this card's cost.
    public override int OwnCostModifier(GameEngine e,GameState s,string id)=>Mystic.TopCost(e,s)??0;
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.InvocationTop(s) is not null;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols){if(e.InvocationTop(s) is not null)e.ResolveInvocation(s,id,backOnTop:true);}
}
[Card("09006")]
internal sealed class MysticalStudies : CardScript
{
    // Alter-Ego Action: search your deck and discard pile for a Doctor Strange card, add it to your hand; shuffle.
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var found=s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c=>c!=id&&Mystic.Signature(e,s,c)).GroupBy(c=>s.Cards[c].DefinitionId).Select(g=>g.First()).ToList();
        if(found.Count==0){Shuffle(s,Zone.PlayerDeck,e.Rng);Emit(s,"Search","Mystical Studies found no Doctor Strange card.",id);return;}
        e.Pause(s,id,"Mystical Studies: choose a Doctor Strange card.",found.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect){Move(s,effect.TargetId!,Zone.Hand);Shuffle(s,Zone.PlayerDeck,e.Rng);}
}
[Card("09007")]
internal sealed class ProtectiveWard : CardScript
{
    // Hero Interrupt: when a treachery is revealed from the encounter deck, cancel all of its effects
    // (surge included, as for Grappling Hook) and discard it.
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.Treachery&&s.Player.Form==Form.Hero;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w){w.Cancelled=true;s.Cards[w.SourceId].Counters["internal:effects-cancelled"]=1;return false;}
}
[Card("09008")]
internal sealed class SanctumSanctorum : CardScript
{
    // Alter-Ego Action: exhaust → shuffle a Spell card from your discard pile into your deck and draw 1 card.
    private static List<string> Spells(GameEngine e,GameState s)=>s.Zones[Zone.PlayerDiscard].Where(c=>e.HasTrait(s,c,"Spell")).GroupBy(c=>s.Cards[c].DefinitionId).Select(g=>g.First()).ToList();
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo&&s.Cards[id].Ready&&Spells(e,s).Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        var spells=Spells(e,s);
        if(spells.Count==1){HandleEffect(e,s,new(EffectKind.Chosen,id,spells[0]));return;}
        e.Pause(s,id,"Sanctum Sanctorum: choose a Spell card to shuffle into your deck.",spells.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        Move(s,effect.TargetId!,Zone.PlayerDeck);Shuffle(s,Zone.PlayerDeck,e.Rng);
        Emit(s,"Shuffle","Shuffled "+e.Definition(s,effect.TargetId!).Name+" into the deck.",effect.TargetId);e.DrawCards(s,1);
    }
}
[Card("09009")]
internal sealed class CloakOfLevitation : CardScript
{
    // You gain the Aerial trait. Hero Action: exhaust Cloak of Levitation → ready Doctor Strange.
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>target==s.Player.IdentityId?["Aerial"]:[];
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&s.Cards[id].Ready&&!s.Cards[s.Player.IdentityId].Ready&&CanReady(s,s.Player.IdentityId);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target){Ready(s,s.Player.IdentityId);Emit(s,"Ready","Cloak of Levitation readied "+e.DisplayName(s,s.Player.IdentityId)+".",id);}
}
[Card("09010")]
internal sealed class MagicalEnhancements : CardScript
{
    // Your hero gets +1 THW, +1 ATK and +1 DEF. Forced Interrupt: when the round ends, discard this.
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        target==s.Player.IdentityId&&s.Player.Form==Form.Hero&&stat is Stat.Thwart or Stat.Attack or Stat.Defense?1:0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {if(ev.Kind==EventKind.RoundEnded)yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>e.Discard(s,id));}
}
[Card("09011")]
internal sealed class EyeOfAgamotto : CardScript
{
    public override CardPresentation Presentation=>new(ResourceAbility:new("Wild","Exhaust to generate a wild resource.","Requires hero form and a ready Eye of Agamotto."));
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&s.Cards[id].Ready?["Wild"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>Exhaust(s,id);
}
