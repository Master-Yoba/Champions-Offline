using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Deadpool;

[Card("44013","44014","44015","44016","44043","44044","44045")]
internal sealed class Corps : CardScript
{
    internal static IEnumerable<string> Ordinary(GameEngine e,GameState s) => s.Zones[Zone.Minions].Where(c => !e.HasTrait(s,c,"Elite"));
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        source == target && keyword == Keyword.Piercing && s.Cards[source].DefinitionId == "44015" ? 1 : 0;
    public override void WhenDefeated(GameEngine e,GameState s,string id,bool excessConsequential)
    {
        if (s.Cards[id].DefinitionId == "44013") e.Prepend(s,new Effect(EffectKind.Target,id,Amount:1,Detail:"damage"));
        if (s.Cards[id].DefinitionId == "44016") Pink.Choose(e,s,id,Ordinary(e,s),"Defeat a non-Elite minion","defeat");
    }
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        s.Cards[id].DefinitionId == "44044" && w.Kind == WindowKind.Treachery && s.Cards[id].Status.Tough == 0 && !e.DamageBlocked(s,id);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        w.Cancelled = true;
        e.FinishWindow(s);
        e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,id,2));
        return true;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.SourceId != id) yield break;
        if (s.Cards[id].DefinitionId == "44043" && ev.Kind == EventKind.CardEnteredPlay)
            yield return new(id,AbilityType.Response,Offer: ("Use Bob's response?","bob","Resolve"),Effects:[new(EffectKind.Chosen,id,Detail:"bob")]);
        if (s.Cards[id].DefinitionId == "44014" && ev.Kind == EventKind.EnemyDamaged && ev.TargetId is {} minion &&
            s.Zones[Zone.Minions].Contains(minion) && s.Cards[minion].Damage < e.HitPoints(s,minion))
            yield return new(id,AbilityType.Response,Offer: ("Make the minion attack another enemy?","attack","Attack"),Effects:[new(EffectKind.Chosen,id,minion,Detail:"attack")]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (x.Detail == "defeat") { e.DefeatByAbility(s,x.TargetId!,x.SourceId); return; }
        var choices = new List<(string,string,List<Effect>)>();
        if (x.Detail == "bob")
        {
            if (e.EnemyTargets(s).Count > 0) choices.Add(("damage","Deal 2 damage",[new(EffectKind.Target,x.SourceId,Amount:2,Detail:"damage")]));
            if (e.SchemeTargets(s,x.SourceId).Count > 0) choices.Add(("scheme","Remove 1 threat",[new(EffectKind.Target,x.SourceId,Amount:1,Detail:"scheme")]));
        }
        else if (s.Zones[Zone.Minions].Contains(x.TargetId!))
            foreach (var enemy in e.EnemyTargets(s).Where(c => c != x.TargetId))
                choices.Add((enemy,e.TargetName(s,enemy),[new(EffectKind.Damage,x.TargetId!,enemy,e.Value(s,x.TargetId!,Stat.Attack))]));
        if (choices.Count > 0) e.Pause(s,x.SourceId,"Choose a target",choices);
    }
}

[Card("44017","44022","44047")]
internal sealed class Intercept : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => false;
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w) => s.Cards[id].DefinitionId switch
    {
        "44017" => s.Player.Form == Form.Hero && w.Kind == WindowKind.AttackDamage && w.TargetId == s.Player.IdentityId && w.Amount>0 && Icons.Count(e,s)>0,
        "44022" => w.Kind == WindowKind.ThreatPlacement && w.Amount>0,
        _ => s.Player.Form == Form.Hero && w.Kind == WindowKind.Treachery
    };
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        if (w.Kind == WindowKind.AttackDamage) { w.Amount = Math.Max(0,w.Amount-Icons.Count(e,s)); return false; }
        w.Cancelled = true;
        e.FinishWindow(s);
        if (w.Kind == WindowKind.ThreatPlacement)
            e.Pause(s,id,"Take the threat as damage",s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(c =>
                (c,e.TargetName(s,c),new List<Effect>{ new(EffectKind.DamageFriendly,id,c,w.Amount) })).ToList());
        else e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"attack"));
        return true;
    }
    public override void AfterActivation(GameEngine e,GameState s,string id,Activation a,bool asBoost)
    {
        if (!asBoost && a.DefenderId is {} defender && defender != s.Player.IdentityId)
            e.Prepend(s,new Effect(EffectKind.Draw,id,Amount:1));
    }
}

[Card("44018")]
internal sealed class Cutupper : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => s.Cards[id].DefinitionId == "44018" && s.Player.Form == Form.Hero;
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) => e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if (e.CancelLabelled(s,id)) return;
        if (target == null) Pink.Choose(e,s,id,PlayTargets(e,s,id),"Choose an enemy");
        else Attack(e,s,id,target);
    }
    static void Attack(GameEngine e,GameState s,string id,string target) =>
        e.Prepend(s,new Effect(EffectKind.Damage,id,target,5,Detail:"attack"),new Effect(EffectKind.Chosen,id,target,Detail:"stun"));
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (x.Detail != "stun") Attack(e,s,x.SourceId,x.TargetId!);
        else if (e.EnemyTargets(s).Contains(x.TargetId!)) Psylocke.PsiEnergy.StunEnemy(e,s,x.TargetId!);
    }
}

[Card("44019","44020","44021","44023")]
internal sealed class IconEvents : CardScript
{
    // Only the first instruction of ’Pool Inspection ignores crisis.
    static bool CanRemoveFive(GameEngine e, GameState s, string id) =>
        e.SchemeTargets(s,id,ignoreCrisis:true).Contains(s.MainScheme.CardId);
    static IEnumerable<string> Allies(GameState s,bool own) =>
        (own ? s.Zones[Zone.Allies].AsEnumerable() : GameEngine.AreaPlayers(s).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Allies]))
            .Where(c => !s.Cards[c].Ready && GameEngine.OfCharacter(s,c,() => CanReady(s,c)));
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => (s.Player.Form == Form.Hero || s.Cards[id].DefinitionId == "44020") && s.Cards[id].DefinitionId switch
    {
        "44020" => Allies(s,false).Any(),
        "44021" => Icons.Count(e,s)>0,
        "44023" => CanRemoveFive(e,s,id) || Icons.Count(e,s)>0 && e.SchemeTargets(s,id).Count>0,
        _ => true
    };
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if (e.CancelLabelled(s,id)) return;
        switch (s.Cards[id].DefinitionId)
        {
            case "44019":
                e.Prepend(s,new Effect(EffectKind.Damage,id,s.Villain.CardId,10),new Effect(EffectKind.Chosen,id,Detail:"blast"));
                break;
            case "44020": Pink.Choose(e,s,id,Allies(s,false),"Ready an ally","rage"); break;
            case "44021":
                var effects = new List<Effect>();
                if (e.CrisisSources(s).Any()) effects.Add(new(EffectKind.Target,id,Amount:3,Detail:"damage"));
                if (e.AccelerationSources(s).Any()) effects.Add(new(EffectKind.Target,id,Amount:2,Detail:"scheme"));
                if (e.AmplifyIcons(s)>0) effects.Add(new(EffectKind.Chosen,id,Detail:"ally"));
                if (e.HazardIcons(s)>0) effects.Add(new(EffectKind.Draw,id,Amount:1));
                s.Queue.InsertRange(0,effects);
                break;
            default:
                e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"inspect"));
                if (CanRemoveFive(e,s,id))
                {
                    s.Cards[id].Counters[GameEngine.IgnoreCrisis] = 1;
                    e.Prepend(s,new Effect(EffectKind.RemoveThreat,id,s.MainScheme.CardId,5));
                }
                break;
        }
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id = x.SourceId;
        switch (x.Detail)
        {
            case "ally": Pink.Choose(e,s,id,Allies(s,true),"Ready your ally"); break;
            case "blast":
                int n = Icons.Count(e,s);
                if (n == 0) return;
                var hits = e.EnemyTargets(s).Select(c => new Effect(EffectKind.Damage,id,c,n)).ToList();
                hits.AddRange(GameEngine.EachPlayerEffects(s,id,() => s.Player.Form == Form.Hero ? [new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,n)] : []));
                s.Queue.InsertRange(0,hits);
                break;
            case "inspect":
                s.Cards[id].Counters.Remove(GameEngine.IgnoreCrisis);
                var amount = Icons.Count(e,s);
                if (amount > 0) s.Queue.InsertRange(0,e.SchemeTargets(s,id).Select(c => new Effect(EffectKind.RemoveThreat,id,c,amount)));
                break;
            default:
                var ally = x.TargetId!;
                AsPlayer(s,GameEngine.CharacterPlayer(s,ally),() =>
                {
                    Ready(s,ally);
                    if (x.Detail == "rage") GameEngine.AddLastingEffect(s,new(LastingKind.StatModifier,id,1,Expiry.EndOfPhase,ally,Stat.Attack));
                });
                break;
        }
    }
}

[Card("44024","44055")]
internal sealed class Modifiers : CardScript
{
    public override int RestrictedBonus(GameEngine e,GameState s,string id) => s.Cards[id].DefinitionId == "44055" ? -1 : 0;
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        target != s.Player.IdentityId ? 0 : s.Cards[source].DefinitionId == "44024" ? stat == Stat.HandSize ? 2 : 0 :
        stat == Stat.Attack && s.Player.Form == Form.Hero ? Math.Min(4,Icons.Count(e,s)) : 0;
}

[Card("44025","44026","44027")]
internal sealed class Self : CardScript
{
    public override Resource[] DynamicResources(GameEngine e,GameState s,string id) => e.Definition(s,id).Resources
        .Select(r => r with { Amount = r.Amount * ((s.Player.MaxHealth-s.Player.Health) switch { 0 => 3, <5 => 2, _ => 1 }) }).ToArray();
}

[Card("44029")]
internal sealed class Factor : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerPhaseBegan && s.Cards[id].Ready && e.HealTargets(s).Contains(s.Player.IdentityId))
            yield return new(id,AbilityType.Response,Offer: ("Exhaust Healing Factor to heal 2?","heal","Heal"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (!s.Cards[x.SourceId].Ready || !e.HealTargets(s).Contains(s.Player.IdentityId)) return;
        Exhaust(s,x.SourceId);
        e.Heal(s,s.Player.IdentityId,2);
    }
}

[Card("44030")]
internal sealed class Stick : CardScript
{
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id) => 1;
    public override string AbilityRequiredSymbol => "Physical";
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id) =>
        s.Player.Form == Form.Hero && !s.Cards[s.Player.IdentityId].Ready && CanReady(s,s.Player.IdentityId) && s.Cards[id].Ready;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) => CanResolvePaidAbility(e,s,id) && e.CanPayPhysical(s);
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id,List<string> symbols)
    {
        Exhaust(s,id);
        Ready(s,s.Player.IdentityId);
    }
}
