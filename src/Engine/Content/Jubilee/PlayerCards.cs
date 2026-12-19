using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Wasp;
namespace MarvelChampions.Local.Engine.Content.Jubilee;

[Card("47011")]
internal sealed class Chamber : CardScript
{
    public override int ExtraAttackConsequence(GameState s, string id, string enemy) =>
        (GameEngine.VillainOf(s, enemy)?.Status ?? s.Cards[enemy].Status).Confused > 0 ? -1 : 0;
}

[Card("47013")]
internal sealed class Disguise : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Cards[s.Player.IdentityId].Ready && e.SchemeTargets(s, id).Count > 0;

    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        "Exhaust Disguise and your identity to remove 2 threat from a scheme.";

    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, s.Player.IdentityId);
        if (!Sting.Confused(s, id)) e.QueueTarget(s, id, EffectKind.RemoveThreat, 2, "scheme");
    }
}

[Card("47022")]
internal sealed class UnlikelyDuo : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);

    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s, id) || target is null) return;
        Psylocke.PsiEnergy.ConfuseEnemy(e, s, target);
        var enemies = e.EnemyTargets(s, true).Where(t => e.EnemyStatus(s, t).Confused > 0).ToList();
        if (enemies.Count == 1) e.QueueTarget(s, id, EffectKind.Damage, 4, "attack", enemies[0]);
        else if (enemies.Count > 1)
            e.Pause(s, id, "Deal 4 damage to a confused enemy.", enemies.Select(t =>
                (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Damage, id, t, 4, Detail: "attack") })).ToList());
    }
}

[Card("47018")]
internal sealed class Synch : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        e.HasTrait(s, s.Player.IdentityId, "X-Men");

    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Ready &&
        (w.Kind == WindowKind.BasicPower && w.SourceId == s.Player.IdentityId ||
         w.Kind == WindowKind.HeroDefending && s.Activation?.DefenderId == s.Player.IdentityId);

    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id);
        if (w.Kind == WindowKind.BasicPower) w.Amount++;
        else if (s.Activation is {} attack)
        {
            if (attack.Defense > 0) attack.Defense++;
            attack.DefenseBonus++;
        }
        return false;
    }
}

[Card("47014")]
internal sealed class Waylay : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Player.Form == Form.Hero && e.EnemyTargets(s,true).Count > 0 &&
        (w.Kind == WindowKind.HeroThwartResolved ||
         w.Kind == WindowKind.EventPlayed && w.TargetId == s.Player.IdentityId &&
         !s.Cards[w.SourceId].Counters.ContainsKey(GameEngine.StatusReplaced) &&
         GameEngine.Labels(e.Definition(s,w.SourceId)).Contains("thwart"));
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s,true);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var cleared = w.Kind == WindowKind.EventPlayed ? w.Detail == "cleared" :
            (GameEngine.MainSchemeOf(s,w.TargetId)?.Threat ?? s.Cards[w.TargetId].Counters.GetValueOrDefault("threat")) == 0;
        if (!Sting.Stunned(s,id)) e.Prepend(s,new Effect(EffectKind.Target,id,Amount:cleared ? 7 : 4,Detail:"attack"));
        return false;
    }
}

[Card("47021")]
internal sealed class Multitalented : CardScript
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Sting.Stunned(s,id) | Sting.Confused(s,id)) return;
        Resolve(e,s,id,symbols.Distinct().ToList(),symbols.Count(t=>t=="Wild"));
    }
    private static void Resolve(GameEngine e, GameState s, string id, List<string> paid, int wild)
    {
        var missing = new[]{"Physical","Mental","Energy"}.Except(paid).ToList();
        if (wild > 0 && missing.Count > wild)
        {
            e.Pause(s,id,"Choose a resource type for wild.",missing.Select(t=>
                (t,t,new List<Effect>{new(EffectKind.Chosen,id,Amount:wild-1,Cards:[..paid,t])})).ToList());
            return;
        }
        if (wild > 0) paid.AddRange(missing);
        if (paid.Contains("Physical")) e.QueueTarget(s,id,EffectKind.Damage,2,"attack");
        if (paid.Contains("Mental")) e.QueueTarget(s,id,EffectKind.RemoveThreat,2,"scheme");
        if (paid.Contains("Energy")) s.Queue.Add(new(EffectKind.Heal,id,s.Player.IdentityId,2,Optional:true));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Resolve(e,s,effect.SourceId,effect.Cards!,effect.Amount);
}

[Card("47012")]
internal sealed class Husk : CardScript
{
    static IEnumerable<(string Id,string Label,string Symbol)> Options(GameEngine e,GameState s,string id,List<string> spent) =>
        from type in new[]{"Energy","Mental","Physical"}.Except(spent)
        from source in e.SingleResourceSources(s,id,type)
        select (source.Id,source.Label,type);
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind is WindowKind.AllyAttacking or WindowKind.AllyThwarting && w.SourceId==id && Options(e,s,id,[]).Any();
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        Choose(e,s,id,[]);
        return false;
    }
    static void Choose(GameEngine e,GameState s,string id,List<string> spent)
    {
        var choices = Options(e,s,id,spent).Select(o=>(o.Id+o.Symbol,o.Label+" ("+o.Symbol+")",
            new List<Effect>{ new(EffectKind.Chosen,id,o.Id,Detail:o.Symbol,Cards:[..spent,o.Symbol]) })).ToList();
        if (choices.Count>0) e.Pause(s,id,"Spend resources to improve Husk's basic power.",choices,true);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Detail=="ready") { if(s.Zones[Zone.Allies].Contains(id) && CanReady(s,id)) Ready(s,id); return; }
        var w=GameEngine.PendingWindow(s)!;
        e.SpendOne(s,id,effect.TargetId!,effect.Detail!);
        switch(effect.Detail)
        {
            case "Energy": w.Amount++; break;
            case "Mental": e.Prepend(s,new Effect(EffectKind.Heal,id,id,1,Optional:true)); break;
            case "Physical": w.After.Add(new(EffectKind.Chosen,id,Detail:"ready")); break;
        }
        Choose(e,s,id,effect.Cards!);
    }
}

[Card("47019")]
internal sealed class CellPhone : CardScript
{
    public override void InitializeInPlay(GameEngine e,GameState s,string id) => s.Cards[id].Counters["charge"]=3;
    private static List<(string,string,List<Effect>)> Choices(GameEngine e,GameState s,string id)
    {
        var choices=new List<(string,string,List<Effect>)>();
        foreach(var c in GameEngine.FriendlyCharacters(s))
            GameEngine.OfCharacter(s,c,()=>{
                var hero=c==s.Player.IdentityId;
                foreach(var attack in new[]{true,false})
                {
                    if(hero ? !(attack ? GameEngine.CanAttack(s) : e.CanThwart(s)) :
                        !(attack ? e.CanAllyAttack(s,c) : s.Cards[c].Ready && GameEngine.Script(s,c).HasStat(s,c,Stat.Thwart))) continue;
                    var targets=attack ? hero ? e.EnemyTargets(s,true) : e.AllyAttackTargets(s,c)
                        : hero ? e.BasicThwartTargets(s) : e.SchemeTargets(s,c);
                    foreach(var t in targets)
                    {
                        var kind=attack?"attack":"thwart";
                        choices.Add((c+kind+t,e.TargetName(s,c)+" "+kind+" "+e.TargetName(s,t),
                            [new(EffectKind.Chosen,id,c,Detail:kind,Cards:[t])]));
                    }
                }
                return 0;
            });
        return choices;
    }
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault("charge")>0 && Choices(e,s,id).Count>0;
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index) => "Choose a character to attack or thwart with +1.";
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        var options=Choices(e,s,id);
        e.SpendCounter(s,id,"charge");
        e.Pause(s,id,"Choose a character and basic power.",options);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var c=effect.TargetId!;
        if(effect.Amount==0) {e.Prepend(s,[..GameEngine.AsCharacterPlayer(s,c,effect with{Amount=1})]); return;}
        e.GrantedBasicPower(s,effect.SourceId,c,effect.Cards![0],effect.Detail=="attack");
    }
}
