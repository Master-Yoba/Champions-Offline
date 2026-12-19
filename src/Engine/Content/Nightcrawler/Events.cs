using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Wasp;
using MarvelChampions.Local.Engine.Content.Jubilee;
namespace MarvelChampions.Local.Engine.Content.Nightcrawler;

[Card("48007","48008")]
internal sealed class TeleportAttack : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) =>
        e.EnemyTargets(s,true).Where(t=>s.Cards[id].DefinitionId=="48007" || Bamf.On(s,t)!=null).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(target==null) return;
        var drop=s.Cards[id].DefinitionId=="48008";
        if(drop) e.Discard(s,Bamf.On(s,target)!);
        if(Sting.Stunned(s,id)) return;
        e.QueueTarget(s,id,EffectKind.Damage,drop?8:3,"attack",target);
        s.Queue.Add(new(EffectKind.Chosen,id,drop?target:null));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.TargetId is {} target)
        {
            if(e.EnemyTargets(s).Contains(target)) Psylocke.PsiEnergy.StunEnemy(e,s,target);
        }
        else e.Prepend(s,[..e.EnemyTargets(s,true).Where(t=>Bamf.On(s,t)!=null)
            .Select(t=>new Effect(EffectKind.Damage,effect.SourceId,t,3,Detail:"attack"))]);
    }
}

[Card("48009")]
internal sealed class ScoutAhead : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) => e.SchemeTargets(s,id);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(Sting.Confused(s,id)) return;
        e.QueueTarget(s,id,EffectKind.RemoveThreat,3,"scheme",target);
        s.Queue.Add(new(EffectKind.Chosen,id,target));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(Bamf.Copy(s,Zone.Hand) is not {} copy) return;
        var options=e.SchemeTargets(s,id).Where(t=>t!=effect.TargetId).Select(t=>
            (t,e.TargetName(s,t),new List<Effect>{new(EffectKind.DiscardFromHand,id,copy),new(EffectKind.RemoveThreat,id,t,3)})).ToList();
        if(options.Count>0) e.Pause(s,id,"Discard Bamf! to thwart another scheme?",options,true);
    }
}

[Card("48010")]
internal sealed class PortAway : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => Bamf.Copy(s,Zone.Hand)!=null && GameEngine.CanChangeFormByEffect(s);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(Bamf.Copy(s,Zone.Hand) is not {} copy) return;
        e.Discard(s,copy);
        e.SetForm(s,s.Player.Form==Form.Hero?Form.AlterEgo:Form.Hero);
        if(CanReady(s,s.Player.IdentityId)) Ready(s,s.Player.IdentityId);
    }
}

[Card("48016")]
internal sealed class ComeGetMe : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(e.DiscardUntil(s,d=>d.Type=="minion") is not {} m) return;
        e.PutMinionIntoPlay(s,m);
        e.GainTough(s,s.Player.IdentityId);
        e.Prepend(s,new Effect(EffectKind.Heal,id,s.Player.IdentityId,3,Optional:true));
    }
}

[Card("48018")]
internal sealed class Riposte : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind==WindowKind.HeroDefending && w.TargetId==s.Player.IdentityId && s.Activation!=null;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var a=s.Activation!;
        a.Defense+=2;
        a.DefenseBonus+=2;
        (a.UndamagedResponses ??= []).Add(new(EffectKind.Chosen,id,a.EnemyId));
        return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        // Retaliate or another defense response may already have defeated the attacker.
        if (effect.TargetId is {} attacker && e.EnemyTargets(s).Contains(attacker))
            e.Prepend(s,new Effect(EffectKind.Damage,effect.SourceId,attacker,3));
    }
}

[Card("48031","48032")]
internal sealed class TeamActions : CardScript
{
    static bool Combine(GameState s,string id) => s.Cards[id].DefinitionId=="48031";
    static List<string> Minions(GameEngine e,GameState s) => s.Zones[Zone.Minions].Where(m=>!e.HasTrait(s,m,"Elite")).ToList();
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) =>
        MutantAlliance.Pairs(e,s).Count>0 && (!Combine(s,id) || Minions(e,s).Count>0);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols) => MutantAlliance.Choose(e,s,id);
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(effect.Detail=="defeat") { e.DefeatByAbility(s,effect.TargetId!,id); return; }
        if(effect.Detail!=null)
        {
            var attack=effect.Detail=="attack";
            var targets=attack ? e.EnemyTargets(s,true) : e.SchemeTargets(s,id);
            e.Divide(s,id,effect.Amount,targets.Select(t=>new Effect(attack?EffectKind.Damage:EffectKind.RemoveThreat,
                id,t,1,Detail:attack?"attack":null)).ToList(),attack?"Divide damage.":"Divide threat removal.");
            return;
        }
        var x=effect.Cards!.Sum(c=>GameEngine.OfCharacter(s,c,()=>e.Value(s,c,Stat.Thwart)));
        foreach(var c in effect.Cards!) Exhaust(s,c);
        if(Combine(s,id))
            e.Pause(s,id,"Defeat a non-Elite minion.",Minions(e,s).Select(t=>(t,e.TargetName(s,t),
                new List<Effect>{new(EffectKind.Chosen,id,t,Detail:"defeat")})).ToList());
        else if(!e.CancelLabelled(s,id))
            e.Prepend(s,new Effect(EffectKind.Chosen,id,Amount:x,Detail:"thwart"),new(EffectKind.Chosen,id,Amount:x,Detail:"attack"));
    }
}
