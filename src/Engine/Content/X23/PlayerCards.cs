using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.X23;

[Card("43013")]
internal sealed class Boom : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var counters = s.Cards[id].Counters;
        var count = counters["boom"] = counters.GetValueOrDefault("boom")+1;
        var damage = e.EnemyTargets(s).Select(c => new Effect(EffectKind.Damage,id,c,count)).ToList();
        damage.Insert(0,new(EffectKind.Discard,id,id));
        e.Pause(s,id,"Discard Boom Boom?",[("boom",$"Deal {count} damage to each enemy",damage),("keep","Keep her",[])]);
    }
}

[Card("43014")]
internal sealed class Rictor : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackResolved && ev.SourceId == id)
            yield return new(id,AbilityType.Response,Offer: ("Discard the top card of your deck?", "discard","Discard"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (e.DiscardTopOfDeck(s,1).FirstOrDefault() is not {} card) return;
        var n = e.Definition(s,card).Resources.Sum(r => r.Amount);
        if (n>0) s.Queue.InsertRange(0,s.Zones[Zone.Minions].Where(c => GameEngine.EngagedWithYou(s,c)).Select(c => new Effect(EffectKind.Damage,effect.SourceId,c,n)));
    }
}

[Card("43015")]
internal sealed class Shatterstar : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyAttacking && w.SourceId == id && s.Zones[Zone.Minions].Contains(w.TargetId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (GameEngine.EngagedWithYou(s,w.TargetId)) w.Amount++;
        else s.Cards[w.TargetId].AssignedTo = s.Player.Id;
        return false;
    }
}

[Card("43016","43038","43040")]
internal sealed class Victory : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => false;
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.VictoryDisplay].Any(c => e.Definition(s,c).Type is "side_scheme" or "player_side_scheme") &&
        s.Cards[id].DefinitionId switch
        {
            "43016" => w.Kind == WindowKind.HeroAttackResolved && e.EnemyTargets(s).Contains(w.TargetId),
            "43038" => w.Kind == WindowKind.Treachery,
            _ => w.Kind == WindowKind.AttackInitiated && s.Player.Status.Tough == 0
        };
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (w.Kind == WindowKind.Treachery) { w.Cancelled = true; e.FinishWindow(s); return true; }
        if (w.Kind == WindowKind.HeroAttackResolved) Psylocke.PsiEnergy.StunEnemy(e,s,w.TargetId);
        else s.Player.Status.Tough++;
        return false;
    }
}

[Card("43019")]
internal sealed class Mad : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        s.Player.Form == Form.Hero && target == s.Player.IdentityId && 2*s.Player.Health < GameEngine.StartingHitPoints(s)
            ? stat switch { Stat.Attack => 1, Stat.Thwart => -1, _ => 0 } : 0;
}

[Card("43020")]
internal sealed class Direct : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.SideSchemes].Where(c => !e.HasKeyword(s,c,Keyword.Permanent) &&
            !s.Players.SelectMany((_,p) => s.ZonesOf(p)[Zone.Upgrades]).Any(u => s.Cards[u].AttachedTo == c && s.Cards[u].DefinitionId == "43020")).ToList();
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Assault && s.Cards[source].AttachedTo == target ? 1 : 0;
}

[Card("43018","43021","43039")]
internal sealed class Training : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.SchemeDefeated || ev.TargetId != id) yield break;
        if (s.Cards[id].DefinitionId == "43018")
        {
            if (!e.SchemeTargets(s,id).Contains(s.MainScheme.CardId)) yield break;
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.RemoveThreat,id,s.MainScheme.CardId,5*s.Players.Count)]);
        }
        else yield return new(id,AbilityType.ForcedResponse,Effects:GameEngine.AreaPlayers(s).SelectMany(p =>
            GameEngine.AsCharacterPlayerOf(s,s.Players.IndexOf(p),new Effect(EffectKind.Chosen,id,Detail:"reward"))).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Cards[effect.SourceId].DefinitionId == "43039")
        {
            foreach (var ally in s.Zones[Zone.Allies].Where(e.HealTargets(s).Contains).ToList()) e.Heal(s,ally,2);
            return;
        }
        if (effect.TargetId is {} card)
        {
            s.Cards[card] = s.Cards[card] with { OwnerId = s.Player.Id };
            Move(s,card,Zone.Upgrades);
            e.EntersPlay(s,card);
            return;
        }
        bool Specialist(string c) => e.HasTrait(s,c,"Specialization");
        if (s.Zones[Zone.Upgrades].Any(Specialist)) return;
        var choices = s.Zones[Zone.SetAside].Where(Specialist).DistinctBy(c => s.Cards[c].DefinitionId);
        if (choices.Any()) e.Pause(s,effect.SourceId,"Choose a specialization",Venom.Symbiote.Choices(e,s,choices,effect.SourceId));
    }
}

[Card("43034","43035","43036","43037")]
internal sealed class Specialist : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target != s.Player.IdentityId ? 0 : (s.Cards[source].DefinitionId,stat) switch
        {
            ("43036",Stat.HitPoints) => 4,
            ("43034",Stat.Attack) or ("43035",Stat.Defense) or ("43037",Stat.Thwart) when s.Player.Form == Form.Hero => 1,
            _ => 0
        };
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPowerUsed && w.SourceId == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Cards[id].Ready &&
        (s.Cards[id].DefinitionId,w.Detail) is ("43034","attack") or ("43035","defense") or ("43037","thwart");
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s,id);
        e.Prepend(s,new Effect(EffectKind.Draw,id,Amount:1));
        return false;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.IdentityDamaged && ev.Attack && ev.TargetId == s.Player.IdentityId && s.Cards[id].DefinitionId == "43036" && s.Cards[id].Ready)
            yield return new(id,AbilityType.Response,Offer: ("Exhaust Front Line Specialist to draw?", "draw","Draw"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Exhaust(s,effect.SourceId);
        e.Prepend(s,new Effect(EffectKind.Draw,effect.SourceId,Amount:1));
    }
}
