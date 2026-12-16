using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

internal static class Siege
{
    internal static string? Routed(GameState s) =>
        s.Zones[Zone.Environments].FirstOrDefault(c => s.Cards[c].DefinitionId is "40081a" or "40081b");
    internal static int Count(GameState s) => Routed(s) is {} env ? s.Zones[Zone.Captured].Count(c => s.Cards[c].AttachedTo == env) : 0;
    internal static List<string> Morlocks(GameState s) =>
        GameEngine.FriendlyCharacters(s).Where(c => s.Cards[c].DefinitionId == "40079").ToList();

    internal static List<string> Deck(GameEngine e, GameState s) =>
        s.Zones[Zone.SetAside].Where(c => e.Definition(s, c).SetCode == "marauders").ToList();

    internal static void Enter(GameEngine e, GameState s, string next)
    {
        Move(s, next, Zone.Villain);
        s.Villain.CardId = next;
        s.Villain.Status = new();
        s.Villain.Health = s.Villain.MaxHealth = e.VillainHitPoints(s, next);
        foreach (var m in s.Zones[Zone.Minions].Where(m => e.Definition(s, m).Name == e.Definition(s, next).Name).ToArray())
            e.Discard(s, m);
        Emit(s, "VillainStage", e.Definition(s, next).Name + " enters play.", next);
    }

    internal static void Setup(GameEngine e, GameState s)
    {
        Move(s, s.Villain.CardId, Zone.SetAside);
        var deck = Deck(e, s);
        if (s.Setup.Campaign is {Chapter:2, Steps:{} steps})
        {
            foreach (var c in deck.Where(c=>steps.Contains("exclude:"+e.Definition(s,c).Name)).ToList())
            { Move(s,c,Zone.Removed); deck.Remove(c); }
        }
        var face = s.Setup.Difficulty == "expert" ? "b" : "a";
        foreach (var c in deck) s.Cards[c] = s.Cards[c] with { DefinitionId = s.Cards[c].DefinitionId[..^1] + face };
        for (int i = deck.Count - 1; i > 0; i--)
        {
            int pick = e.Rng.Next(s.Random, i + 1);
            (deck[i], deck[pick]) = (deck[pick], deck[i]);
        }
        foreach (var c in deck) Move(s, c, Zone.SetAside);
        Enter(e, s, deck[0]);
    }

    internal static bool Route(GameEngine e, GameState s, string villain)
    {
        if (Routed(s) is not {} env) return false;
        foreach (var c in s.Cards.Values.Where(c => c.AttachedTo == villain).ToArray())
        {
            if (c.Zone == Zone.Boost) { c.AttachedTo = null; Move(s, c.Id, Zone.EncounterDiscard); }
            else e.Discard(s, c.Id);
        }
        s.Cards[villain].Counters.Clear();
        s.LastingEffects.RemoveAll(l => l.TargetId == villain);
        s.Villain.Status = new();
        Move(s, villain, Zone.Captured);
        s.Cards[villain].AttachedTo = env;
        if (Count(s) == 3)
        {
            s.Villain.Defeated = true;
            e.EndGame(s, "Victory", "Three Marauders have been routed.");
            return true;
        }
        var next = Deck(e, s).First();
        Enter(e, s, next);
        for (var i = 0; i < s.Queue.Count; i++)
            if (s.Queue[i] is {Kind:EffectKind.Activate} activation && activation.SourceId == villain)
                s.Queue[i] = activation with {SourceId = next};
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, env, () => [new Effect(EffectKind.Activate, next, Detail: "normal")])]);
        return true;
    }
}

[Card("40077a")]
internal sealed class KnockSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        var routed = s.Zones[Zone.SetAside].Single(c => s.Cards[c].DefinitionId == "40081a");
        if (s.Setup.Difficulty == "expert") s.Cards[routed] = s.Cards[routed] with {DefinitionId = "40081b"};
        e.PutEnvironmentIntoPlay(s, routed);
        Move(s, s.Zones[Zone.EncounterDeck].Single(c => s.Cards[c].DefinitionId == "40080"), Zone.SetAside);
        Siege.Setup(e, s);
    }
}

[Card("40077b")]
internal sealed class KnockKnock : CardScript
{
    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id)
    {
        var count = s.Cards[id].Counters.GetValueOrDefault("knock") + 1;
        s.Cards[id].Counters["knock"] = count;
        if (count < 3) return;
        s.Counters["morlock-rescue"] = 1;
        e.AdvanceMainSchemeStage(s);
    }
}

[Card("40078a")]
internal sealed class MassacreReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        var tough = s.Counters.Remove("morlock-rescue");
        foreach (var player in GameEngine.AreaPlayers(s))
        foreach (var ally in s.Zones[Zone.SetAside].Where(c => s.Cards[c].DefinitionId == "40079").Take(GameEngine.PlayerCount(s) == 1 ? 2 : 1).ToArray())
        {
            s.Cards[ally] = s.Cards[ally] with {ControllerId = player.Id};
            Move(s, ally, Zone.Allies);
            s.Cards[ally].Ready = true;
            if (tough) s.Cards[ally].Status.Tough = 1;
        }
        Move(s, s.Zones[Zone.SetAside].Single(c => s.Cards[c].DefinitionId == "40080"), Zone.EncounterDeck);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}

[Card("40078b")]
internal sealed class MutantMassacre : CardScript
{
    public override string? LossCondition(GameEngine e, GameState s, string id) =>
        Siege.Morlocks(s).Count == 0 ? "No Morlocks remain in play." : null;
    static string? Hide(GameState s) => s.Zones[Zone.EncounterDiscard].FirstOrDefault(c => s.Cards[c].DefinitionId == "40080");
    static IEnumerable<string> ReadyAllies(GameState s) => s.Zones[Zone.Allies].Where(c => s.Cards[c].DefinitionId == "40079" && s.Cards[c].Ready);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => Hide(s) != null && ReadyAllies(s).Any();
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Exhaust a Morlock to shuffle Hide! into the encounter deck.", Luck.Choices(e, s, id, ReadyAllies(s), "hide"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Exhaust(s, effect.TargetId!);
        Move(s, Hide(s)!, Zone.EncounterDeck);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}

[Card("40079")]
internal sealed class Morlock : CardScript
{
    public override bool IgnoresAllyLimit => true;
    public override bool CannotBeRemovedByAbilities => true;
    public override bool InterceptsDirectAttacks => true;
}

[Card("40081a", "40081b")]
internal sealed class Routed : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].DefinitionId == "40081b" && target == s.Villain.CardId ? Siege.Count(s) : 0;
}

[Card("40080")]
internal sealed class Hide : CardScript
{
    static void Tough(GameEngine e, GameState s, string id)
    {
        var allies = Siege.Morlocks(s).Where(c => e.CanGainTough(s, c)).ToList();
        if (allies.Count == 1) e.GainTough(s, allies[0]);
        else if (allies.Count > 1)
            e.Pause(s, id, "Hide! Give a Morlock tough.", allies.Select(c => (c, e.TargetName(s, c),
                new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Tough(e, s, id);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (a.EnemyId == s.Villain.CardId && e.TakeEncounter(s, Zone.Boost) is {} next) a.BoostIds.Add(next);
        e.Prepend(s, new Effect(EffectKind.Chosen, id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} target) e.GainTough(s, target);
        else Tough(e, s, effect.SourceId);
    }
}

[Card("40082")]
internal sealed class BolsteredByWrath : CardScript
{
    public override int BoostIconBonus(GameEngine e, GameState s, string id) => Siege.Count(s);
    public override bool AbilityExhausts => false;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => Siege.Count(s) == 0 ? null : Siege.Count(s);
    static IEnumerable<string> ReadyCharacters(GameState s) =>
        s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready);
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && ReadyCharacters(s).Any() && s.Zones[Zone.Attachments].Contains(id);
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        CanResolvePaidAbility(e, s, id) && e.CanAfford(s, id, Siege.Count(s));
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) => ResolvePaidAbility(e, s, id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) =>
        e.Pause(s, id, "Exhaust a character to discard Bolstered by Wrath.", Luck.Choices(e, s, id, ReadyCharacters(s), "exhaust"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Exhaust(s, effect.TargetId!);
        e.Discard(s, effect.SourceId);
    }
}

[Card("40083")]
internal sealed class PushedToTheLimit : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].AttachedTo == target && (keyword == Keyword.Steady && Siege.Count(s) == 1 ||
            keyword == Keyword.Stalwart && Siege.Count(s) == 2) ? 1 : 0;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].AttachedTo == s.Villain.CardId;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, Detail: "attack"), new Effect(EffectKind.Discard, id, id));
}

[Card("40084","40085","40086","40087")]
internal sealed class SiegeScheme : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) =>
        s.Cards[id].Counters["threat"] += Siege.Count(s) * GameEngine.PlayerCount(s);
}

[Card("40088")]
internal sealed class BackInAction : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        s.Villain.Status.Tough = 1;
        if (Siege.Count(s) > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, Siege.Count(s)));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.Prepend(s, new Effect(EffectKind.Chosen, id));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} payment)
        {
            if (s.Zones[Zone.Hand].Contains(payment)) Move(s, payment, Zone.PlayerDiscard);
            else e.SpendAbilityResource(s, payment);
            return;
        }
        var id = effect.SourceId;
        var options = s.Zones[Zone.Allies].Where(c => s.Cards[c].DefinitionId == "40079").Select(c =>
            (c, "Damage " + e.TargetName(s, c), new List<Effect> { new(EffectKind.DamageFriendly, id, c, 1) })).ToList();
        if (options.Count == 0) return;
        foreach (var c in s.Zones[Zone.Hand].Where(c => e.CanSpendFromHand(s, c) && e.HandResources(s, c).Any()))
            options.Add((c, "Spend " + e.Definition(s, c).Name, [new(EffectKind.Chosen, id, c)]));
        foreach (var r in e.ResourceAbilities(s).DistinctBy(x => x.Id))
            options.Add((r.Id, "Generate " + r.Symbol, [new(EffectKind.Chosen, id, r.Id)]));
        e.Pause(s, id, "Back in Action: damage a Morlock or spend a resource.", options);
    }
}

[Card("40089")]
internal sealed class SeekTheWeak : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.AlterEgo) s.Cards[id].Counters["surge"] = 1;
        else e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: Siege.Count(s) > 0 ? "attack-overkill" : "attack"));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (a.Attack) a.Overkill = true;
    }
}
