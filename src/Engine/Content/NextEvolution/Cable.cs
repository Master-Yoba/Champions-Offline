using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40001a", "40001b")]
internal sealed class Cable : CardScript
{
    static bool Purged(GameState s) => s.Zones[Zone.VictoryDisplay].Any(c => s.Cards[c].DefinitionId == "40006");

    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        source == target && Purged(s) ? ["Psionic"] : [];

    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && s.Cards[source].DefinitionId == "40001a" &&
        stat is Stat.Thwart or Stat.Attack or Stat.Defense && Purged(s) ? 1 : 0;

    public override bool CanStillRespond(GameState s, string id) =>
        s.Player.Form == Form.Hero && !s.Cards[id].Ready && CanReady(s,id) && s.RoundUses.GetValueOrDefault(Limit(s,id)) == 0;
    static string Limit(GameState s, string id) => id + (s.Phase is Phase.Villain or Phase.VillainBoundary ? ":villain" : ":player");

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.SchemeDefeated || ev.TargetId is not {} scheme ||
            e.Definition(s, scheme).Type is not ("side_scheme" or "player_side_scheme") ||
            !CanStillRespond(s, id) || ev.SourceId is not {} source) yield break;
        if (source != id && (!s.Cards.TryGetValue(source, out var card) ||
            (card.ControllerId ?? card.OwnerId) != s.Player.Id ||
            e.Definition(s, source).Type is not ("event" or "upgrade"))) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Ready Cable?", "ready", "Ready Cable"),
            Effects: [new(EffectKind.Chosen, id, Detail: "ready")]);
    }

    public override void PlayerSetup(GameEngine e, GameState s, string id) => Search(e, s, id);

    internal static void Search(GameEngine e, GameState s, string id)
    {
        var options = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard])
            .Where(c => e.Definition(s, c).Type == "player_side_scheme")
            .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "found") })).ToList();
        options.Add(("done", "Finish search", [new(EffectKind.Chosen, id, Detail: "found")]));
        e.Pause(s, id, "Search your deck and discard pile for a player side scheme.", options);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "found")
        {
            if (effect.TargetId is {} scheme) e.PutSideSchemeIntoPlay(s, scheme);
            Shuffle(s, Zone.PlayerDeck, e.Rng);
        }
        else if (effect.Detail == "ready" && !s.Cards[effect.SourceId].Ready && CanReady(s, effect.SourceId))
        {
            UseLimit(s.RoundUses, Limit(s, effect.SourceId));
            Ready(s, effect.SourceId);
        }
    }
}

[Card("40008")]
internal sealed class Professor : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id);

    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Professor", [
            ("draw", "Draw 1 card", [new(EffectKind.Draw, id, Amount: 1)]),
            ("search", "Search for a player side scheme", [new(EffectKind.Chosen, id, Detail: "search")])]);

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "search") Cable.Search(e, s, effect.SourceId);
        else if (effect.Detail == "found")
        {
            if (effect.TargetId is {} scheme) Move(s, scheme, Zone.Hand);
            Shuffle(s, Zone.PlayerDeck, e.Rng);
        }
    }
}

[Card("40003")]
internal sealed class MindScan : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!Wasp.Sting.Confused(s, id))
            e.QueueTarget(s, id, EffectKind.RemoveThreat, 3 + e.VictorySchemes(s), "scheme", target);
    }
}

[Card("40004")]
internal sealed class Precognition : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.VictorySchemes(s) > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var top = GameEngine.EncounterPile(s, Zone.EncounterDeck, s.Villain.Pile).Take(e.VictorySchemes(s)).ToList();
        if (top.Count == 0) return;
        var choices = top.Select(c => (c, e.Definition(s, c).Name,
            new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "discard", Cards: top) })).ToList();
        choices.Add(("keep", "Keep all cards", [new(EffectKind.Chosen, id, Detail: "keep", Cards: top)]));
        e.Pause(s, id, "Precognition: discard one encounter card?", choices);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        var rest = effect.Cards!.ToList();
        if (effect.TargetId is {} chosen)
        {
            if (effect.Detail == "discard") Move(s, chosen, Zone.EncounterDiscard);
            else
            {
                // Swap only the slots in the selected villain's pile.
                var deck = s.Zones[Zone.EncounterDeck];
                var first = deck.IndexOf(rest[0]);
                var next = deck.IndexOf(chosen);
                (deck[first], deck[next]) = (deck[next], deck[first]);
                rest[rest.IndexOf(chosen)] = rest[0];
                rest[0] = chosen;
            }
            rest.Remove(chosen);
        }
        if (rest.Count > 1)
            e.Pause(s, id, "Precognition: choose the next card from the top.", rest.Select(c =>
                (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "order", Cards: rest) })).ToList());
    }
}

[Card("40005")]
internal sealed class TelekineticBlast() : AttackEvent(6)
{
    protected override int Damage(GameEngine e, GameState s, string id) => 6 + e.VictorySchemes(s);
}

[Card("40007")]
internal sealed class Graymalkin : CardScript
{
    public override bool CanStillRespond(GameState s, string id) => !s.Cards[id].Ready && CanReady(s,id);
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready ? ["Energy"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId is {} scheme &&
            e.Definition(s, scheme).Type is "side_scheme" or "player_side_scheme" && CanStillRespond(s,id))
            yield return new(id, AbilityType.Response, Offer: ("Ready Graymalkin?", "ready", "Ready Graymalkin"),
                Effects: [new(EffectKind.Chosen, id, Detail: "ready")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (CanReady(s, effect.SourceId)) Ready(s, effect.SourceId);
    }
}

[Card("40002")]
internal sealed class Bodyslide : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => GameEngine.CanChangeFormByEffect(s);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var form = s.Player.Form == Form.Hero ? Form.AlterEgo : Form.Hero;
        var others = GameEngine.AreaPlayers(s).Where(p => p != s.Player).SelectMany(p =>
            GameEngine.AsCharacterPlayerOf(s, s.Players.IndexOf(p), new Effect(EffectKind.Chosen, id, Amount: (int)form, Detail: "offer")));
        e.Prepend(s, [.. others]);
        e.SetForm(s, form);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var form = (Form)effect.Amount;
        if (s.Player.Form == form || !GameEngine.CanChangeFormByEffect(s)) return;
        if (effect.Detail == "offer")
        {
            var faces = e.FormTargets(s).Where(c => (e.Catalog.Definitions[c].Type == "hero") == (form == Form.Hero));
            e.Pause(s, effect.SourceId, "Bodyslide: change form?", faces.Select(c => (c, e.Catalog.Definitions[c].Name,
                new List<Effect> { new(EffectKind.Chosen, effect.SourceId, c, effect.Amount, Detail: "flip") })).ToList(), true);
        }
        else e.ChangeFace(s, effect.TargetId!);
    }
}

[Card("40009")]
internal sealed class Askanison : CardScript
{
    public override int WindowAbilityCost => 1;
    public override string WindowAbilityRequiredSymbol => "Energy";
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefended && w.TargetId == s.Player.IdentityId && s.Player.Form == Form.Hero &&
        s.Cards[id].Ready && (s.Player.Status.Confused > 0 || e.SchemeTargets(s, id).Count > 0);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s, id);
        if (!Wasp.Sting.Confused(s, id)) e.QueueTarget(s, id, EffectKind.RemoveThreat, e.Value(s, s.Player.IdentityId, Stat.Thwart), "scheme");
        return false;
    }
}

[Card("40010")]
internal sealed class ForcedAmnesia : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Player.Form == Form.Hero && ev.Kind == EventKind.SchemeDefeated && ev.TargetId is {} scheme &&
            e.Definition(s, scheme).Type is "side_scheme" or "player_side_scheme" && e.CanLeavePlay(s, scheme))
            yield return new(id, AbilityType.Response, Offer: ("Use Forced Amnesia?", "victory", "Add both cards to the victory display"),
                Effects: [new(EffectKind.Chosen, id, scheme)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Move(s, effect.SourceId, Zone.VictoryDisplay);
        if (s.Cards[effect.TargetId!].Zone != Zone.VictoryDisplay) Move(s, effect.TargetId!, Zone.VictoryDisplay);
    }
}

[Card("40011")]
internal sealed class PlasmaRifle : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && keyword == Keyword.Ranged ? 1 : 0;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => CanResolvePaidAbility(e, s, id) && e.CanPaySymbol(s, "Energy", id);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string AbilityRequiredSymbol => "Energy";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) &&
        (s.Player.Status.Stunned > 0 || e.VictorySchemes(s) > 0 && e.EnemyTargets(s, true).Count > 0);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        Exhaust(s, id);
        UpgradeAttack.Resolve(e, s, id, Math.Min(4, e.VictorySchemes(s)));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "ability-attack") UpgradeAttack.Attack(e, s, effect.SourceId, effect.TargetId!, effect.Amount);
    }
}

[Card("40012")]
internal sealed class TelekineticForceField : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.Amount > 0 &&
        s.Player.Form == Form.Hero && GameEngine.FriendlyCharacters(s).Contains(w.TargetId!);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id);
        w.Amount = 0;
        return false;
    }
}

[Card("40013")]
internal sealed class TemporalLeap : CardScript
{
    static IEnumerable<string> Schemes(GameEngine e, GameState s) =>
        s.Zones[Zone.VictoryDisplay].Where(c => e.Definition(s, c).Type is "side_scheme" or "player_side_scheme");

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.MainSchemeWouldComplete && s.Player.Form == Form.Hero && Schemes(e, s).Any())
            yield return new(id, AbilityType.Interrupt, Offer: ("Use Temporal Leap?", "leap", "Return a side scheme to play"),
                Effects: [new(EffectKind.Chosen, id, ev.TargetId, Detail: "select")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (GameEngine.MainSchemeOf(s, effect.TargetId) is not {} main || main.Threat < e.MainSchemeLimit(s, main)) return;
        var id = effect.SourceId;
        if (effect.Detail == "select")
        {
            var options = Schemes(e, s).Select(c => (c, e.Definition(s, c).Name,
                new List<Effect> { new(EffectKind.Chosen, id, main.CardId, Detail: c) })).ToList();
            if (options.Count > 0) e.Pause(s, id, "Temporal Leap: put a side scheme into play.", options);
            return;
        }
        var scheme = effect.Detail!;
        Move(s, id, Zone.Removed);
        e.PutSideSchemeIntoPlay(s, scheme);
        var amount = Math.Min(4, main.Threat);
        main.Threat -= amount;
        s.Cards[scheme].Counters["threat"] += amount;
        Emit(s, "Threat", $"Temporal Leap moved {amount} threat.", id, scheme, amount);
    }
}
