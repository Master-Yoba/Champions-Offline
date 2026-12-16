using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40050", "40051")]
internal sealed class JusticeThwartAlly : CardScript
{
    static readonly string[] Types = ["ally", "event", "resource", "support", "upgrade", "player_side_scheme"];
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AllyThwarted && ev.SourceId == id)
            yield return new(id, AbilityType.Response, Offer: ("Use " + e.Definition(s, id).Name + "?", "discard", "Discard the top card of your deck"),
                Effects: [new(EffectKind.Chosen, id, Detail: "offer")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (s.Cards[id].DefinitionId == "40050")
        {
            var n = Luck.Discard(e, s).Count;
            if (n > 0) s.Queue.Add(new(EffectKind.Damage, id, s.Villain.CardId, n, Detail: "damage"));
        }
        else if (effect.Detail == "offer")
            e.Pause(s, id, "Wolfsbane: name a card type.", Types.Select(t => (t, t.Replace('_', ' '),
                new List<Effect> { new(EffectKind.Chosen, id, Detail: t) })).ToList());
        else if (effect.Detail == "take")
        {
            if (s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!)) Move(s, effect.TargetId!, Zone.Hand);
        }
        else if (e.DiscardTopOfDeck(s, 1).FirstOrDefault() is {} card && e.Definition(s, card).Type == effect.Detail &&
            s.Zones[Zone.PlayerDiscard].Contains(card))
            e.Pause(s, id, "Wolfsbane: add the discarded card to hand?", Luck.Choices(e, s, id, [card], "take"), true);
    }
}

[Card("40052")]
internal sealed class EvenTheOdds : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        s.Player.Status.Confused > 0 || e.SchemeTargets(s, id).Any(c => s.Zones[Zone.SideSchemes].Contains(c));
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Wasp.Sting.Confused(s, id)) return;
        var schemes = e.SchemeTargets(s, id).Where(c => s.Zones[Zone.SideSchemes].Contains(c)).ToList();
        foreach (var scheme in schemes)
            s.Queue.Add(new(EffectKind.Chosen, id, scheme, GameEngine.PlayerCount(s), Detail: "remove"));
        s.Queue.Add(new(EffectKind.Chosen, id, Detail: "damage", Cards: schemes));
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "remove")
        {
            if (e.SchemeTargets(s, id).Contains(effect.TargetId!)) e.RemoveSchemeThreat(s, effect.TargetId!, effect.Amount, id, thwart: true);
            return;
        }
        var n = effect.Cards!.Count(c => !s.Zones[Zone.SideSchemes].Contains(c));
        if (n > 0) e.Prepend(s, new Effect(EffectKind.Damage, id, s.Villain.CardId, n, Detail: "damage"));
    }
}

[Card("40053")]
internal sealed class TeamInvestigation : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        e.SchemeTargets(s, id).Where(c => s.Zones[Zone.SideSchemes].Contains(c)).ToList();
    public override int OwnCostModifier(GameEngine e, GameState s, string id) =>
        (GameEngine.PlayerCount(s) - 1) * e.Definition(s, id).Cost;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 3 * GameEngine.PlayerCount(s), "scheme", target);
}

[Card("40056")]
internal sealed class AtlasBear : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Ready &&
        GameEngine.AreaPlayers(s).Any(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.PlayerDeck].Count > 0);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Atlas Bear: choose a player deck.", GameEngine.AreaPlayers(s)
            .Where(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.PlayerDeck].Count > 0)
            .Select(p => (p.Id, e.DisplayName(s, p.IdentityId), new List<Effect> { new(EffectKind.Chosen, id, p.IdentityId, Detail: "look") })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "look")
        {
            var top = s.ZonesOf(GameEngine.CharacterPlayer(s, effect.TargetId!))[Zone.PlayerDeck].FirstOrDefault();
            if (top is null) return;
            var options = new List<(string, string, List<Effect>)> { ("done", "Leave on top", []) };
            if (e.Definition(s, top).Type == "event")
                options.Add(("take", "Deal 1 damage to Atlas Bear and add to hand", [new(EffectKind.Chosen, id, top, Detail: "take")]));
            e.Pause(s, id, "Atlas Bear: " + e.Definition(s, top).Name, options);
        }
        else
        {
            e.DamageCharacter(s, id, 1);
            Move(s, effect.TargetId!, Zone.Hand);
        }
    }
}

[Card("40058")]
internal sealed class ThePosse : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Allies].Append(s.Player.IdentityId).Count(c => e.HasTrait(s, c, "Posse")) >= 3;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        foreach (var c in GameEngine.FriendlyCharacters(s).Where(c => GameEngine.OfCharacter(s, c, () => e.HasTrait(s, c, "Posse"))))
            s.Queue.AddRange(GameEngine.AsCharacterPlayer(s, c, new Effect(EffectKind.Heal, id, c, 1), new Effect(EffectKind.Chosen, id, c)));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Ready(s, effect.TargetId!);
}

[Card("40064")]
internal sealed class Sharpshooter : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Player.Form == Form.Hero && (w.Kind == WindowKind.BasicPower && w.Detail == "attack" ||
            w.Kind == WindowKind.EventPlaying && e.HasTrait(s, w.SourceId, "Attack") || w.Kind == WindowKind.AbilityAttack)
        && e.HasKeyword(s, w.SourceId, Keyword.Ranged);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var count = Luck.Discard(e, s).Count;
        if (w.Kind == WindowKind.EventPlaying)
            s.Cards[w.SourceId].Counters["event:damage"] = s.Cards[w.SourceId].Counters.GetValueOrDefault("event:damage") + count;
        else w.Amount += count;
        return false;
    }
}
