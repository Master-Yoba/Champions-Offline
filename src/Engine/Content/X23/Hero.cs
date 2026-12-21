using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.X23;

[Card("43001b")]
internal sealed class Laura : CardScript
{
    public override void SetupBeforeDraw(GameEngine e, GameState s, string id)
    {
        foreach (var c in s.Zones[Zone.PlayerDeck].Where(c => s.Cards[c].DefinitionId == "43002").ToList())
            Move(s, c, Zone.SetAside);
    }
    public override void PlayerSetup(GameEngine e, GameState s, string id)
    {
        foreach (var c in s.Zones[Zone.SetAside].Where(c => s.Cards[c].DefinitionId == "43002" && s.Cards[c].OwnerId == s.Player.Id).ToList())
        {
            Move(s, c, Zone.Upgrades);
            e.EntersPlay(s, c);
        }
    }
    static IEnumerable<string> Sisters(GameState s) => s.Zones[Zone.PlayerDiscard].Where(c => s.Cards[c].DefinitionId is "43003" or "43007");
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => !s.RoundUses.ContainsKey(id) && Sisters(s).Any();
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Shuffle into your deck", Venom.Symbiote.Choices(e,s,Sisters(s),id));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        s.RoundUses[effect.SourceId] = 1;
        Move(s, effect.TargetId!, Zone.PlayerDeck);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
        e.Prepend(s, new Effect(EffectKind.Draw, effect.SourceId, Amount: 1));
    }
}

[Card("43001a","43003")]
internal sealed class Sisters : CardScript
{
    static string Limit(GameState s, string id) => $"living:{id}:{s.Phase}";
    internal static string? Ally(GameState s) => s.Zones[Zone.Allies].FirstOrDefault(c => s.Cards[c].DefinitionId == "43003");
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        var hero = s.Player.IdentityId;
        if (ev.Kind == EventKind.AttackResolved && (id == hero ? ev.ByIdentity && ev.SourceId is {} source && Controls(s,source) : ev.SourceId == id))
            s.TurnUses[$"wound:{hero}:{ev.TargetId}"] = 1;
        if (ev.SourceId != id || s.Player.Form != Form.Hero || s.Cards[hero].Ready || !CanReady(s,hero)) yield break;
        if (id == hero ? ev.Kind != EventKind.IdentityDamaged || s.RoundUses.ContainsKey(Limit(s,id)) : ev.Kind != EventKind.AllyDamaged) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Ready X-23?", "ready", "Ready"), Effects: [new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.SourceId == s.Player.IdentityId) s.RoundUses[Limit(s,effect.SourceId)] = 1;
        e.Prepend(s,new Effect(EffectKind.ReadyHero,effect.SourceId));
    }
}

[Card("43002","43010")]
internal sealed class DamageCost : CardScript
{
    static bool Payable(GameEngine e, GameState s) => s.Player.Status.Tough == 0 &&
        !e.DamageBlocked(s,s.Player.IdentityId);
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId == "43002" && s.Cards[id].Ready && s.Player.Form == Form.Hero && Payable(e,s);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var before = s.Player.Health;
        e.DamageCharacter(s,s.Player.IdentityId,2,resolved:true);
        if (s.Player.Health > 0 && before - s.Player.Health >= 2) Mastery.Bonus(s,id);
    }
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId == "43010" && s.Cards[id].Ready && Payable(e,s) ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id)
    {
        Exhaust(s,id);
        e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"resource-after"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        e.DamageCharacter(s,s.Player.IdentityId,1,resolved:true);
}

[Card("43004","43007")]
internal sealed class Power : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Player.Form == Form.Hero && (s.Cards[id].DefinitionId == "43004"
            ? w.Kind == WindowKind.BasicPower && w.Detail == "thwart" && !e.HasKeyword(s,w.TargetId,Keyword.Assault)
            : w.Kind is WindowKind.AllyAttacking or WindowKind.AllyThwarting && w.SourceId == Sisters.Ally(s));
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount += e.Value(s,s.Player.IdentityId,w.Kind == WindowKind.AllyThwarting ? Stat.Thwart : Stat.Attack);
        return false;
    }
}

[Card("43005")]
internal sealed class Mastery : CardScript
{
    internal static void Bonus(GameState s, string id) => GameEngine.AddLastingEffect(s,new(LastingKind.StatModifier,id,2,Expiry.EndOfRound,s.Player.IdentityId,Stat.Attack));
    static string Key(GameState s) => $"mastery:{s.Player.Id}";
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && !s.RoundUses.ContainsKey(Key(s));
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        s.RoundUses[Key(s)] = 1;
        Bonus(s,id);
        GameEngine.AddLastingEffect(s,new(LastingKind.Ability,id,0,Expiry.EndOfRound,s.Player.IdentityId));
    }
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Overkill && target == s.Player.IdentityId && Sisters.Ally(s) != null ? 1 : 0;
}

[Card("43006")]
internal sealed class Longevity : CardScript
{
    static int Missing(GameEngine e, GameState s, string id) => !e.HealTargets(s).Contains(id) ? 0 :
        id == s.Player.IdentityId ? e.HitPoints(s,id) - s.Player.Health : s.Cards[id].Damage;
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        Missing(e,s,s.Player.IdentityId)>0 || Sisters.Ally(s) is {} ally && Missing(e,s,ally)>0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var ally = Sisters.Ally(s);
        int a = ally == null ? 0 : Missing(e,s,ally), h = Missing(e,s,s.Player.IdentityId), total = Math.Min(4,a+h);
        var choices = new List<(string,string,List<Effect>)>();
        for (int n = Math.Max(0,total-a); n <= Math.Min(h,total); n++)
        {
            var effects = new List<Effect>();
            if (n>0) effects.Add(new(EffectKind.Heal,id,s.Player.IdentityId,n));
            if (total>n) effects.Add(new(EffectKind.Heal,id,ally,total-n));
            choices.Add((n.ToString(), $"Identity {n}, Honey Badger {total-n}", effects));
        }
        if (choices.Count == 1) s.Queue.InsertRange(0,choices[0].Item3);
        else e.Pause(s,id,"Divide healing",choices);
    }
}

[Card("43008")]
internal sealed class Sisterhood : CardScript
{
    static IEnumerable<string> Costs(GameEngine e, GameState s) => s.Zones[Zone.Hand].Where(c => e.Definition(s,c).SetCode == "x23");
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && Costs(e,s).Any();
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s,id,"Discard an X-23 card",Venom.Symbiote.Choices(e,s,Costs(e,s),id));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Move(s,effect.TargetId!,Zone.PlayerDiscard);
        if (s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == "43003") is {} ally)
            Move(s,ally,Zone.Hand);
        Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}

[Card("43009")]
internal sealed class Lacing : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target == s.Player.IdentityId && stat == Stat.HitPoints ? 2 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        target == s.Player.IdentityId && s.Player.Form == Form.Hero && keyword is Keyword.Piercing or Keyword.Retaliate ? 1 : 0;
}

[Card("43011")]
internal sealed class Tolerance : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardPlayed && Controls(s,ev.SourceId!) && e.Definition(s,ev.SourceId!).SetCode == "x23" && e.HealTargets(s).Contains(s.Player.IdentityId))
            yield return new(id,AbilityType.Response,Offer: ("Heal 1 damage?", "heal","Heal"), Effects:[new(EffectKind.Heal,id,s.Player.IdentityId,1)]);
    }
}

[Card("43012")]
internal sealed class Puncture : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) => e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        e.EnemyTargets(s).Where(c => s.TurnUses.ContainsKey($"wound:{s.Player.IdentityId}:{c}")).ToList();
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        s.Cards[source].AttachedTo == target && stat == Stat.Attack ? -1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerPhaseBegan && s.Cards[id].AttachedTo is {} enemy)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,enemy)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        // Another copy can defeat the attached enemy before this response resolves.
        var id = effect.SourceId;
        if (s.Cards[id].Zone == Zone.Upgrades && s.Cards[id].AttachedTo == effect.TargetId &&
            e.EnemyTargets(s).Contains(effect.TargetId!))
            e.Prepend(s, new Effect(EffectKind.Discard,id,id), new Effect(EffectKind.Damage,id,effect.TargetId,3));
    }
}
