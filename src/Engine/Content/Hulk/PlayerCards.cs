using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Hulk;

[Card("10011")]
internal sealed class Brawn : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.AllyAttackResolved&&w.SourceId==id&&e.SchemeTargets(s).Count>0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {e.Pause(s,id,"Brawn: remove 1 threat from a scheme.",e.SchemeTargets(s).Select(t=>(t,e.DisplayName(s,t),new List<Effect>{new(EffectKind.Chosen,id,t)})).ToList());return false;}
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>e.RemoveSchemeThreat(s,effect.TargetId!,1,effect.SourceId,ignoreThwart:true);
    public override CardPresentation Presentation=>new(OfferDescription:"Brawn: remove 1 threat from a scheme.");
}
[Card("10012")]
internal sealed class Sentry : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {if(ev.Kind==EventKind.CardEnteredPlay&&ev.SourceId==id)yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.DealEncounter(s));}
}
[Card("10013")]
internal sealed class SheHulk : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>source==target&&stat==Stat.Attack?s.Cards[source].Damage:0;
}
[Card("10014")]
internal sealed class DropKick : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        List<Effect> Effects(string t)=>[new(EffectKind.Damage,id,t,4,Detail:"attack"),new(EffectKind.Chosen,id,t,Gamma.Physical(symbols)?1:0)];
        if(target is not null)s.Queue.AddRange(Effects(target));
        else e.Pause(s,id,"Drop Kick: choose an enemy.",PlayTargets(e,s,id).Select(t=>(t,e.DisplayName(s,t),Effects(t))).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(effect.Amount==0)return;if(e.EnemyTargets(s).Contains(effect.TargetId!))e.EnemyStatus(s,effect.TargetId!).Stunned=1;e.DrawCards(s,1);}
}
[Card("10015", "32046")]
internal sealed class ToeToToe : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        // RR Labeled Ability (v1.8): a stun replaces the entire attack ability. An enemy's stun
        // replaces only its attack; the subsequent 5 damage still resolves (FFG ruling).
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;return;}
        List<Effect> Effects(string t)=>[new(EffectKind.Activate,t,Detail:"attack"),new(EffectKind.Chosen,id,t)];
        if(target is not null)s.Queue.AddRange(Effects(target));
        else e.Pause(s,id,"Toe to Toe: choose an enemy.",PlayTargets(e,s,id).Select(t=>(t,e.DisplayName(s,t),Effects(t))).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(e.EnemyTargets(s).Contains(effect.TargetId!))e.Prepend(s,new Effect(EffectKind.Damage,effect.SourceId,effect.TargetId,5,Detail:"attack"));}
}
[Card("10016")]
internal sealed class YoullPayForThat : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>s.Player.Form==Form.Hero&&w.Kind==WindowKind.EnemyAttackResolved&&GameEngine.IsVillain(s,w.SourceId)&&w.TargetId==s.Player.IdentityId&&w.Amount>0&&(s.Player.Status.Confused>0||e.SchemeTargets(s,id).Count>0);
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {if(s.Player.Status.Confused>0)s.Player.Status.Confused--;else e.Prepend(s,new Effect(EffectKind.Target,id,Amount:Math.Min(5,w.Amount),Detail:"scheme"));return false;}
}
[Card("10018")]
internal sealed class MartialProwess : CardScript
{
    public override bool ResourceFor(GameEngine e,GameState s,string id,string? payingFor)=>payingFor is not null&&e.Definition(s,payingFor).Type=="event"&&e.HasTrait(s,payingFor,"Attack");
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Cards[id].Ready?["Physical"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>Exhaust(s,id);
    public override CardPresentation Presentation=>new(ResourceAbility:new("Physical","Exhaust to generate a physical resource for an Attack event.","Requires an Attack event payment and a ready Martial Prowess."));
}
[Card("10019")]
internal sealed class ToTheRescue : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.SchemeTargets(s,id);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {if(s.Player.Status.Confused>0)s.Player.Status.Confused--;else e.QueueTarget(s,id,EffectKind.RemoveThreat,2,"scheme",target);}
}
[Card("10020","10021","10022")]internal sealed class BasicResources : CardScript;
[Card("10029")]
internal sealed class BeatCop : CardScript
{
    public override int AbilityCount=>2;
    public override bool CanUseAbility(GameEngine e,GameState s,string id,int index)=>s.Cards[id].Ready&&(index==0?e.SchemeTargets(s,id).Count>0:index==1&&s.Cards[id].Counters.GetValueOrDefault("threat")>0&&s.Zones[Zone.Minions].Count>0);
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index)=>index==0?"Move 1 threat from a scheme to Beat Cop":"Discard Beat Cop to damage a minion";
    public override void ActivateAbility(GameEngine e,GameState s,string id,int index,string? target)
    {
        if(target is not null)throw new RuleViolation("Choose Beat Cop's target after activating");Exhaust(s,id);
        if(index==0)e.Pause(s,id,"Beat Cop: move 1 threat from a scheme.",e.SchemeTargets(s,id).Select(t=>(t,e.DisplayName(s,t),new List<Effect>{new(EffectKind.Chosen,id,t)})).ToList());
        else
        {
            var amount=s.Cards[id].Counters["threat"];e.Discard(s,id);
            e.Pause(s,id,"Beat Cop: deal "+amount+" damage to a minion.",s.Zones[Zone.Minions].Select(t=>(t,e.DisplayName(s,t),new List<Effect>{new(EffectKind.Damage,id,t,amount,Detail:"damage")})).ToList());
        }
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var scheme=effect.TargetId!;
        var moved=e.RemoveSchemeThreat(s,scheme,1,effect.SourceId);
        // Show of Empathy redirects the same token to a minion.
        if(CardRegistry.For(s.Cards[scheme].DefinitionId) is Shuri.Empathy)return;
        var counters=s.Cards[effect.SourceId].Counters;
        counters["threat"]=counters.GetValueOrDefault("threat")+moved;
    }
}
[Card("10030")]
internal sealed class InspiringPresence : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"Avenger");
    // "An ally": any player's, healed and readied as its player (Q2 LC-80).
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>GameEngine.FriendlyCharacters(s).Where(a=>s.Cards[a].Zone==Zone.Allies&&(s.Cards[a].Damage>0||!s.Cards[a].Ready&&CanReady(s,a))).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(target is not null){e.Prepend(s,[..GameEngine.AsCharacterPlayer(s,target,new Effect(EffectKind.Chosen,id,target))]);return;}
        e.Pause(s,id,"Inspiring Presence: heal and ready an ally.",PlayTargets(e,s,id).Select(t=>(t,e.DisplayName(s,t),GameEngine.AsCharacterPlayer(s,t,new Effect(EffectKind.Chosen,id,t)))).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    // Heal only when the ally's healing is not blocked (Protect the Senator: Robert Kelly cannot be healed by player
    // cards); Heal re-checks HealTargets and would reject it. The ready still applies either way.
    {var target=effect.TargetId!;if(s.Cards[target].Damage>0&&e.HealTargets(s).Contains(target))e.Heal(s,target,1);if(CanReady(s,target))Ready(s,target);}
}
[Card("10031")]
internal sealed class ElectrostaticArmor : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.HeroDefended&&e.EnemyTargets(s).Contains(w.SourceId);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){e.Prepend(s,new Effect(EffectKind.Damage,id,w.SourceId,1,Detail:"damage"));return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Electrostatic Armor: deal 1 damage to the attacking enemy.");
}
[Card("10032","20020")]
internal sealed class Resourceful : CardScript
{
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>["Wild"];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>e.Discard(s,id);
    public override CardPresentation Presentation=>new(ResourceAbility:new("Wild","Discard Resourceful to generate a wild resource.","Resourceful is no longer in play."));
}
