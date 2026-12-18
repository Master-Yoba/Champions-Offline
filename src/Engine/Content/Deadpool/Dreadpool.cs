using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Deadpool;

[Card("44037")]
internal sealed class Crisis : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var reveals = new List<Effect>();
        foreach (var code in new[]{"44038","44039"})
            if (s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == code) is {} card)
            {
                Move(s,card,Zone.Resolving);
                reveals.Add(new(EffectKind.RevealCard,card));
            }
        reveals.Add(new(EffectKind.Chosen,id));
        s.Queue.InsertRange(0,reveals);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var rest = s.Zones[Zone.SetAside].Where(c => e.Definition(s,c).SetCode == "dreadpool").ToList();
        foreach (var c in rest) Move(s,c,Zone.EncounterDeck);
        if (rest.Count > 0) Shuffle(s,Zone.EncounterDeck,e.Rng);
        Move(s,effect.SourceId,Zone.Removed);
    }
}

[Card("44038")]
internal sealed class Dreadpool : CardScript
{
    internal static string? Active(GameState s) => s.Zones[Zone.Minions].FirstOrDefault(c => s.Cards[c].DefinitionId == "44038");
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) =>
        s.Cards[id].AssignedTo = s.Players[s.FirstPlayer].Id;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Move(s,effect.SourceId,Zone.DealtEncounter);
        s.Cards[effect.SourceId].AssignedTo = s.Player.Id;
    }
}

[Card("44039")]
internal sealed class Deeds : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        int count = GameEngine.AreaPlayers(s).Count(p => AsPlayer(s,s.Players.IndexOf(p),() =>
            s.Zones[Zone.Allies].Concat(s.Zones[Zone.Upgrades]).Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.SideSchemes])
                .Any(c => Controls(s,c) && e.Definition(s,c).Aspect == "pool")));
        if (count > 0) e.Prepend(s,new Effect(EffectKind.AddThreat,id,id,2*count));
    }
}

[Card("44040")]
internal sealed class Ray : CardScript
{
    public override bool BlanksAttackTarget => true;
    public override string AttachmentTarget(GameEngine e, GameState s, string id) => Dreadpool.Active(s) ?? s.Villain.CardId;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 3;
    public override string AbilityRequiredSymbol => "Energy,Mental,Physical";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo != s.Player.IdentityId;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        CanResolvePaidAbility(e,s,id) && e.CanPaySymbols(s,["Energy","Mental","Physical"]);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id, List<string> symbols) => s.Cards[id].AttachedTo = s.Player.IdentityId;
}

[Card("44041")]
internal sealed class Converted : Storm.Possessed
{
    public override CardDefinition? MinionDefinition(CardDefinition printed) => base.MinionDefinition(printed)! with { Traits = ["'Pool"] };
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var allies = GameEngine.AreaPlayers(s).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Allies])
            .Where(a => !GameEngine.Script(s,a).RefusesAttachments && s.Cards[a].AllySourceId == null &&
                !s.Zones[Zone.Attachments].Any(c => s.Cards[c].DefinitionId == "44041" && s.Cards[c].AttachedTo == a))
            .GroupBy(a => e.Definition(s,a).Cost).OrderByDescending(g => g.Key).FirstOrDefault();
        if (allies == null) { e.Surge(s,id); Move(s,id,Zone.EncounterDiscard); return; }
        Cyclops.Team.Choose(e,s,id,allies,"possess","choose an ally with the highest cost.");
    }
}

[Card("44042")]
internal sealed class Tendencies : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        int n = Dreadpool.Active(s) == null ? 2 : 3;
        IEnumerable<Effect> Hit(string target, bool enemy)
        {
            yield return new(enemy ? EffectKind.Damage : EffectKind.DamageFriendly,id,target,n);
            yield return new(EffectKind.Chosen,id,target,Damage(s,target),Detail:"check");
        }
        var effects = GameEngine.EachPlayerEffects(s,id,() => s.Zones[Zone.Allies].Prepend(s.Player.IdentityId)
            .Where(c => e.HasTrait(s,c,"Deadpool Corps")).SelectMany(c => Hit(c,false)));
        effects.AddRange(s.Zones[Zone.Minions].Where(c => e.HasTrait(s,c,"Deadpool Corps")).SelectMany(c => Hit(c,true)));
        effects.Add(new(EffectKind.Chosen,id));
        s.Queue.InsertRange(0,effects);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} target)
        {
            if (s.Cards[target].Zone is not (Zone.Identity or Zone.Allies or Zone.Minions) || Damage(s,target) > effect.Amount)
                s.Cards[effect.SourceId].Counters["dealt"] = 1;
            return;
        }
        if (!s.Cards[effect.SourceId].Counters.Remove("dealt")) e.PlaceAccelerationToken(s);
    }
    static int Damage(GameState s, string target) => s.Player.IdentityId == target ? s.Player.MaxHealth - s.Player.Health : s.Cards[target].Damage;
}
