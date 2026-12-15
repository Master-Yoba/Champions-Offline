using MarvelChampions.Local.Engine.Content.MadTitansShadow;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

// The Mutant Genesis campaign's cards (C14.8, docs/rules/mutant-genesis-rules.md): Future Past deck helper, the five
// double-sided campaign encounter/player cards (171-175), and role/captive card registries.
// Note: Magneto ally (32172b) is already registered in MasterMold.cs (SentinelFactory.MagnetoAlly).
internal static class MutantGenesisCampaignCards
{
    public const string FuturePastPile = "future_past";
    public static readonly string[] FuturePast = ["32166", "32167", "32168", "32169", "32170"];
    public static readonly string[] Captives = ["32089", "32090", "32091", "32092"];
    public const string Jubilee = "32088b";

    public const string FrightenedPolice = "32171a", MetroPd = "32171b";
    public const string EnemyOfMyEnemy = "32172a";
    public const string FindThePrisoners = "32173a", RescueCaptives = "32173b";
    public const string SurpriseAttack = "32174a", ReactiveDefense = "32174b";
    public const string MagnetosFortress = "32175a", MagnetosPower = "32175b";

    public static readonly string[] Brawler = ["32176", "32177", "32178", "32179", "32180"];
    public static readonly string[] Commander = ["32181", "32182", "32183", "32184", "32185"];
    public static readonly string[] Defender = ["32186", "32187", "32188", "32189", "32190"];
    public static readonly string[] Peacekeeper = ["32191", "32192", "32193", "32194", "32195"];

    public static IReadOnlyList<string> RolePool(string role) => role switch
    {
        "brawler" => Brawler,
        "commander" => Commander,
        "defender" => Defender,
        "peacekeeper" => Peacekeeper,
        _ => []
    };

    public static (string First, string Second) RoleAspects(string role) => role switch
    {
        "brawler" => ("aggression", "protection"),
        "commander" => ("aggression", "leadership"),
        "defender" => ("justice", "protection"),
        "peacekeeper" => ("justice", "leadership"),
        _ => ("", "")
    };

    public static void MarkDefeated(GameState s, string code) => s.Counters["mg_defeated:" + code] = 1;
    public static bool WasDefeated(GameState s, string code) => s.Counters.GetValueOrDefault("mg_defeated:" + code) > 0;

    // Each campaign side scheme's When Defeated shuffles the top card of the Future Past deck into the encounter deck.
    public static void ShuffleTopFuturePast(GameEngine e, GameState s, string sourceId)
    {
        var top = s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].Pile == FuturePastPile);
        if (top is null)
        {
            Emit(s, "Campaign", "Future Past deck is empty; no card added to the encounter deck.", sourceId);
            return;
        }
        s.Cards[top] = s.Cards[top] with { Pile = null };
        Move(s, top, Zone.EncounterDeck);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        Emit(s, "Campaign", $"{e.Definition(s, top).Name} is shuffled from the Future Past deck into the encounter deck.", sourceId, top);
    }

    public static List<string> CapturedUnder(GameState s, string holderId) =>
        [.. s.Zones[Zone.Captured].Where(c => s.Cards[c].AttachedTo == holderId)];
}

// 32171a Frightened Police. When Defeated: Shuffle the top card of the Future Past deck into the encounter deck. Flip this
// card and put Metro P.D. into play.
[Card(MutantGenesisCampaignCards.FrightenedPolice)]
internal sealed class FrightenedPoliceScheme : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                MutantGenesisCampaignCards.MarkDefeated(s, MutantGenesisCampaignCards.FrightenedPolice);
                MutantGenesisCampaignCards.ShuffleTopFuturePast(e, s, id);
                var first = s.Players[s.FirstPlayer];
                s.Cards[id] = s.Cards[id] with { DefinitionId = MutantGenesisCampaignCards.MetroPd, OwnerId = first.Id, ControllerId = first.Id, Ready = true };
                Move(s, id, Zone.Supports);
                e.EntersPlay(s, id);
                Emit(s, "Campaign", $"Metro P.D. enters play under {e.DisplayName(s, first.IdentityId)}'s control.", id);
            });
    }
}

// 32171b Metro P.D. Permanent. The first player controls Metro P.D. Action: Exhaust Metro P.D. -> choose to either deal 1
// damage to an enemy or remove 1 threat from a scheme.
[Card(MutantGenesisCampaignCards.MetroPd)]
internal sealed class MetroPdSupport : CardScript
{
    public override bool FollowsFirstPlayer => true;
    public override bool IgnoresCrisis => true;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Cards[id].Ready
        && (e.EnemyTargets(s).Count > 0 || e.SchemeTargets(s, id, ignoreThwart: true).Count > 0);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        "Exhaust: 1 damage to an enemy or remove 1 threat from a scheme";
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var options = new List<(string, string, List<Effect>)>();
        if (e.EnemyTargets(s).Count > 0)
            options.Add(("dmg", "Deal 1 damage to an enemy", [new(EffectKind.Target, id, Amount: 1, Detail: "damage")]));
        if (e.SchemeTargets(s, id, ignoreThwart: true).Count > 0)
            options.Add(("thw", "Remove 1 threat from a scheme", [new(EffectKind.Chosen, id, Detail: "pd-scheme")]));
        e.Pause(s, id, "Metro P.D.: deal 1 damage or remove 1 threat.", options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "pd-scheme")
        {
            var schemes = e.SchemeTargets(s, id, ignoreThwart: true);
            if (schemes.Count == 0) return;
            e.Pause(s, id, "Metro P.D.: choose a scheme to remove 1 threat from.",
                [.. schemes.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, Detail: "pd-remove") }))]);
        }
        else if (effect.Detail == "pd-remove" && effect.TargetId is { } target && e.SchemeTargets(s, id, ignoreThwart: true).Contains(target))
            e.RemoveSchemeThreat(s, target, 1, id, ignoreThwart: true);
    }
}

// 32172a Enemy of My Enemy. When Defeated: Shuffle the top card of the Future Past deck into the encounter deck. Flip this
// card and put Magneto into play under the first player's control.
[Card(MutantGenesisCampaignCards.EnemyOfMyEnemy)]
internal sealed class EnemyOfMyEnemyScheme : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                MutantGenesisCampaignCards.MarkDefeated(s, MutantGenesisCampaignCards.EnemyOfMyEnemy);
                MutantGenesisCampaignCards.ShuffleTopFuturePast(e, s, id);
                var first = s.Players[s.FirstPlayer];
                s.Cards[id] = s.Cards[id] with { DefinitionId = SentinelFactory.MagnetoAlly, OwnerId = first.Id, ControllerId = first.Id, Ready = true };
                Move(s, id, Zone.Allies);
                e.EntersPlay(s, id);
                Emit(s, "Ally", $"Magneto enters play under {e.DisplayName(s, first.IdentityId)}'s control.", id);
            });
    }
}

// 32173a Find the Prisoners. When Revealed: Each player searches their deck for an ally and places it facedown under here.
// When Defeated: Shuffle the top card of the Future Past deck into the encounter deck. Flip this card and reveal Rescue Captives.
[Card(MutantGenesisCampaignCards.FindThePrisoners)]
internal sealed class FindThePrisonersScheme : CardScript
{
    public override bool KeepCapturedOnLeave => true;
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "capture")])]);

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "capture")
        {
            if (!s.Zones[Zone.SideSchemes].Contains(id)) return;
            var allies = s.Zones[Zone.PlayerDeck].Where(c => e.Definition(s, c).Type == "ally").ToList();
            if (allies.Count == 0)
            {
                Shuffle(s, Zone.PlayerDeck, e.Rng);
                Emit(s, "Captive", $"Find the Prisoners: {e.DisplayName(s, s.Player.IdentityId)} found no ally in deck.", id);
                return;
            }
            var options = allies.Select(a => (a, e.Definition(s, a).Name, new List<Effect> { new(EffectKind.Chosen, id, a, Detail: "capture-pick") })).ToList();
            e.Pause(s, id, $"Find the Prisoners: {e.DisplayName(s, s.Player.IdentityId)}, choose an ally from your deck to place facedown under this scheme.", options);
        }
        else if (effect.Detail == "capture-pick" && effect.TargetId is { } ally && s.Zones[Zone.PlayerDeck].Contains(ally))
        {
            Move(s, ally, Zone.Captured);
            s.Cards[ally].AttachedTo = id;
            Shuffle(s, Zone.PlayerDeck, e.Rng);
            Emit(s, "Captive", $"{e.Definition(s, ally).Name} is placed facedown under Find the Prisoners.", id, ally);
        }
    }

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                MutantGenesisCampaignCards.MarkDefeated(s, MutantGenesisCampaignCards.FindThePrisoners);
                MutantGenesisCampaignCards.ShuffleTopFuturePast(e, s, id);
                s.Cards[id] = s.Cards[id] with { DefinitionId = MutantGenesisCampaignCards.RescueCaptives };
                Move(s, id, Zone.Environments);
                e.EntersPlay(s, id);
                Emit(s, "Campaign", "Find the Prisoners flips to Rescue Captives.", id);
            });
    }
}

// 32173b Rescue Captives. Response: After you defeat a SENTINEL minion, spend 1 resource of any type -> choose a facedown ally
// under this card and put it into play under your control. (Any player may trigger this ability.)
[Card(MutantGenesisCampaignCards.RescueCaptives)]
internal sealed class RescueCaptivesEnv : CardScript
{
    static List<(string Id, string Label)> PaymentSources(GameEngine e, GameState s, string id) =>
        [.. s.Zones[Zone.Hand].Where(c => e.CanSpendFromHand(s, c) && e.ResourceValue(s, c, id) > 0).Select(c => (c, e.Definition(s, c).Name))
            .Concat(e.ResourceAbilities(s, id).Select(a => a.Id).Distinct().Select(c => (c, e.TargetName(s, c) + "'s resource")))];

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyDefeated || ev.TargetId is not { } enemy
            || e.Definition(s, enemy).Type != "minion" || !e.HasTrait(s, enemy, Sentinels.Trait)
            || !s.Zones[Zone.Environments].Contains(id) || MutantGenesisCampaignCards.CapturedUnder(s, id).Count == 0
            || PaymentSources(e, s, id).Count == 0)
            yield break;
        yield return new(id, AbilityType.Response,
            Offer: ("Rescue Captives: spend 1 resource to put a captive ally into play?", "rescue", "Spend 1 resource"),
            Effects: [new(EffectKind.Chosen, id, Detail: "rescue-pay")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "rescue-pay")
        {
            var sources = PaymentSources(e, s, id);
            if (sources.Count == 0 || MutantGenesisCampaignCards.CapturedUnder(s, id).Count == 0) return;
            e.Pause(s, id, "Rescue Captives: spend 1 resource.",
                sources.Select(x => (x.Id, x.Label, new List<Effect> { new(EffectKind.Chosen, id, x.Id, Detail: "rescue-spend") })).ToList());
        }
        else if (effect.Detail == "rescue-spend")
        {
            if (s.Zones[Zone.Hand].Contains(effect.TargetId!)) Move(s, effect.TargetId!, Zone.PlayerDiscard);
            else e.SpendAbilityResource(s, effect.TargetId!);
            var captured = MutantGenesisCampaignCards.CapturedUnder(s, id);
            if (captured.Count == 0) return;
            e.Pause(s, id, "Rescue Captives: choose a captive ally to put into play under your control.",
                captured.Select(a => (a, e.Definition(s, a).Name, new List<Effect> { new(EffectKind.Chosen, id, a, Detail: "rescue-put") })).ToList());
        }
        else if (effect.Detail == "rescue-put" && effect.TargetId is { } ally && s.Zones[Zone.Captured].Contains(ally))
        {
            MadTitanCampaign.PutAllyIntoPlay(e, s, ally, s.CurrentPlayer);
        }
    }
}

// 32174a Surprise Attack. When Defeated: Shuffle the top card of the Future Past deck into the encounter deck. The player who
// defeated this scheme flips this card and puts Reactive Defense into their play area.
[Card(MutantGenesisCampaignCards.SurpriseAttack)]
internal sealed class SurpriseAttackScheme : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                MutantGenesisCampaignCards.MarkDefeated(s, MutantGenesisCampaignCards.SurpriseAttack);
                MutantGenesisCampaignCards.ShuffleTopFuturePast(e, s, id);
                s.Cards[id] = s.Cards[id] with { DefinitionId = MutantGenesisCampaignCards.ReactiveDefense, OwnerId = s.Player.Id, ControllerId = s.Player.Id, Ready = true };
                Move(s, id, Zone.Supports);
                e.EntersPlay(s, id);
                Emit(s, "Campaign", $"{e.Definition(s, id).Name} enters {e.DisplayName(s, s.Player.IdentityId)}'s play area.", id);
            });
    }
}

// 32174b Reactive Defense (Reactivate Defenses). Alter-Ego Action: Spend [energy] [mental] [physical] resources -> deal 5
// damage to each enemy in play. Remove this card from the game.
[Card(MutantGenesisCampaignCards.ReactiveDefense)]
internal sealed class ReactiveDefenseSupport : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Player.Form == Form.AlterEgo
        && e.CanPaySymbols(s, ["Energy", "Mental", "Physical"]);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 3;
    public override string? AbilityRequiredSymbol => "Energy,Mental,Physical";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Supports].Contains(id) && Controls(s, id) && s.Player.Form == Form.AlterEgo;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        "Spend [energy][mental][physical]: 5 damage to each enemy, remove from game";
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        var enemies = e.EnemyTargets(s, true);
        e.Prepend(s, [.. enemies.Select(t => new Effect(EffectKind.Damage, id, t, 5))]);
        Move(s, id, Zone.Removed);
        Emit(s, "Removed", $"{e.Definition(s, id).Name} deals 5 damage to each enemy and is removed from the game.", id);
    }
}

// 32175a Magneto's Fortress. When Defeated: Shuffle the top card of the Future Past deck into the encounter deck. Flip this card.
[Card(MutantGenesisCampaignCards.MagnetosFortress)]
internal sealed class MagnetosFortressScheme : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                MutantGenesisCampaignCards.MarkDefeated(s, MutantGenesisCampaignCards.MagnetosFortress);
                MutantGenesisCampaignCards.ShuffleTopFuturePast(e, s, id);
                var magneto = Magnetism.Magneto(e, s) ?? s.Villain.CardId;
                s.Cards[id] = s.Cards[id] with { DefinitionId = MutantGenesisCampaignCards.MagnetosPower, AttachedTo = magneto };
                Move(s, id, Zone.Attachments);
                e.EntersPlay(s, id);
                Emit(s, "Attach", $"Magneto's Power attaches to {e.TargetName(s, magneto)} (+1 ATK).", id, magneto);
            });
    }
}

// 32175b Magneto's Power. Attach to Magneto. Permanent. (+1 ATK printed, applied by Stats.cs attachment ATK sum.)
[Card(MutantGenesisCampaignCards.MagnetosPower)]
internal sealed class MagnetosPowerAttachment : CardScript
{
}
