using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MojoMania;

[Card("39047")]
internal sealed class MojoFiles : Show
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Quickstrike && s.Cards[target].Zone == Zone.Minions ? 1 : 0;
    public override int AllyAttackConsequenceReduction(GameState s, string source, string target) =>
        s.Cards[target].Zone == Zone.Minions ? 1 : 0;
}

[Card("39048")]
internal sealed class Stakes : CardScript
{
    public override bool RevealsOwnHost => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var sources = s.Zones[Zone.Hand].Where(c => e.CanSpendFromHand(s, c) && e.ResourceValue(s, c, id) > 0)
            .Select(c => (c, e.Definition(s, c).Name))
            .Concat(e.ResourceAbilities(s, id).Select(a => a.Id).Distinct().Select(c => (c, e.TargetName(s, c))));
        var options = sources.Select(x => (x.Item1, x.Item2, new List<Effect> { new(EffectKind.Chosen, id, x.Item1) })).ToList();
        if (options.Count > 0) e.Pause(s, id, "Spend 1 resource to attach Bandolier of Stakes.", options, optional: true);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        var id = x.SourceId;
        if (s.Zones[Zone.Hand].Contains(x.TargetId!)) Move(s, x.TargetId!, Zone.PlayerDiscard);
        else e.SpendAbilityResource(s, x.TargetId!);
        Move(s, id, Zone.Attachments);
        s.Cards[id].AttachedTo = s.Player.IdentityId;
        s.Cards[id].Counters["stake"] = 3;
    }
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPower && w.Detail == "attack" && s.Player.Form == Form.Hero &&
        s.Cards[id].AttachedTo == s.Player.IdentityId && s.Cards[id].Counters.GetValueOrDefault("stake") > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount++;
        w.Piercing = true;
        if (--s.Cards[id].Counters["stake"] == 0) e.Discard(s, id);
        return false;
    }
}

[Card("39049","39050","39051")]
internal sealed class HorrorMinion : CardScript
{
    public override int ModifyDamageTaken(GameEngine e, GameState s, string id, string source, int amount, bool piercing) =>
        piercing && s.Cards[id].DefinitionId == "39051" ? 2 * amount : amount;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id && s.Cards[id].DefinitionId == "39050")
            yield return new(id, AbilityType.ForcedResponse, Effects: GameEngine.EachPlayerEffects(s, id,
                () => [new(EffectKind.Chosen, id, Detail: "heal")]));
        if (ev.SourceId != id || ev.Kind is not (EventKind.EnemyAttacked or EventKind.EnemySchemed)) yield break;
        if (s.Cards[id].DefinitionId == "39051" && (ev.Kind != EventKind.EnemyAttacked || ev.Amount == 0)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        var id = x.SourceId;
        if (x.Detail == "hit")
        {
            // A previous hit can defeat a player and remove their engaged minions.
            if (e.EnemyTargets(s).Contains(x.TargetId!)) e.Prepend(s, new Effect(EffectKind.Damage, id, x.TargetId, 1));
            return;
        }
        if (x.Detail == "heal")
        {
            foreach (var target in s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).ToList())
                if (e.HealTargets(s).Contains(target)) e.Heal(s, target, 1);
            return;
        }
        switch (s.Cards[id].DefinitionId)
        {
            case "39049":
                var kraken = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard])
                    .FirstOrDefault(c => s.Cards[c].DefinitionId == "39050");
                if (kraken != null) e.PutMinionIntoPlay(s, kraken);
                Shuffle(s, Zone.EncounterDeck, e.Rng);
                e.Discard(s, id);
                break;
            case "39050":
                var hits = GameEngine.EachPlayerEffects(s, id, () => s.Zones[Zone.Allies].Prepend(s.Player.IdentityId)
                    .Select(c => new Effect(EffectKind.DamageFriendly, id, c, 1)));
                hits.AddRange(s.Zones[Zone.Minions].Concat(s.Zones[Zone.Villain]).Where(c => c != id)
                    .Select(c => new Effect(EffectKind.Chosen, id, c, Detail: "hit")));
                e.Prepend(s, [.. hits]);
                break;
            case "39051":
                if (s.Cards[id].Damage == 0) s.Cards[id].Status.Tough = 1;
                else s.Cards[id].Damage = 0;
                break;
        }
    }
}

[Card("39052")]
internal sealed class WerewolfPack : CardScript
{
    public override bool DiscardCapturedOnLeave => true;
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) =>
        e.Prepend(s, new Effect(EffectKind.Chosen, id));
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        if (x.TargetId is {} ally)
        {
            e.Discard(s, ally, defeated: true);
            Move(s, ally, Zone.Captured);
            s.Cards[ally].AttachedTo = x.SourceId;
            return;
        }
        var options = s.Zones[Zone.Allies].Select(c => (c, e.Definition(s, c).Name,
            new List<Effect> { x with { TargetId = c } })).ToList();
        if (options.Count > 0) e.Pause(s, x.SourceId, "Defeat an ally and place it under Werewolf Pack.", options);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyWouldBeDefeated && ev.TargetId == id &&
            s.Zones[Zone.Captured].FirstOrDefault(c => s.Cards[c].AttachedTo == id) is {} ally)
            yield return new(id, AbilityType.ForcedInterrupt, ReplaceIf: () =>
            {
                Move(s, ally, Zone.PlayerDiscard);
                s.Cards[ally].AttachedTo = null;
                s.Cards[id].Damage = 0;
                return true;
            });
    }
}
