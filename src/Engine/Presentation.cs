namespace MarvelChampions.Local.Engine;

// Per-card presentation hints for the client projection (docs/architecture.md, "Client projection").
public sealed record ResourceAbilityInfo(string Symbol, string Description, string UnavailableReason);
public sealed record CardPresentation(string? DisplayName = null, string TargetChoiceEffectType = "Select", ResourceAbilityInfo? ResourceAbility = null,
    string? BoostAbilityText = null, string? OfferDescription = null, IReadOnlyDictionary<string, string>? ChoiceDescriptions = null,
    string? ResourceBonusAspect = null, int ResourceBonusMultiplier = 0, bool VariableCost = false, bool CanOverpay = false, IReadOnlyDictionary<string, int>? ChoiceOrder = null, string? HiddenFront = null, bool ConcealSetAside = false)
{
    public static readonly CardPresentation Default = new();
}

public sealed partial class GameEngine
{
    // The client labels position 2 "Activates next". A printed order alone does not imply
    // a rotation (e.g. Wrecking Crew). Skip absent villains and wrap past the last one.
    public static int? ActivationOrder(GameState s, EnemyState villain)
    {
        if (villain.Defeated || !Script(s, villain.CardId).RotatingActiveCounter) return null;
        return 1 + VillainsInPlay(s).OrderBy(v => v.Order < s.Villain.Order)
            .ThenBy(v => v.Order).TakeWhile(v => v != villain).Count();
    }

    public CardPresentation Presentation(string definitionId)
    {
        var script = CardRegistry.For(definitionId);
        var p = script.Presentation;
        if (script.ResourceBonus is { } bonus) p = p with { ResourceBonusAspect = bonus.Aspect, ResourceBonusMultiplier = bonus.Multiplier };
        // An X cost (Speed Cyclone) or "spend X" lets the client pay any amount; an overpaid cost counts (the Ant-Man ally).
        var variable = script.SpendXSymbol is not null || Catalog.Definitions.TryGetValue(definitionId, out var d) && d.Cost < 0;
        return variable || script.CanOverpay ? p with { VariableCost = variable, CanOverpay = script.CanOverpay || variable } : p;
    }
    // A set-aside pile's label and facing, from its cards' script (null: not a pile of its own).
    public (string Label, bool Facedown)? SetAsidePile(GameState s, string id) => s.Cards[id].Pile is { } pile ? Script(s, id).SetAsidePile(pile) : null;
    public string DisplayName(GameState s, string id) => (s.Cards[id].FacedownSourceId is null ? Presentation(s.Cards[id].DefinitionId).DisplayName : null) ?? Definition(s, id).Name;
    // REC is printed on the alter-ego face; the client shows it in both forms.
    public int IdentityRecovery(GameState s) => s.Player.Form==Form.AlterEgo?Value(s,s.Player.IdentityId,Stat.Recovery):Catalog.Definitions[Identity(s).AlterEgoFace].Recovery;
    public int MainSchemeStageNumber(GameState s) => Scenario(s).SelectedStages(s.Setup).IndexOf(s.Cards[s.MainScheme.CardId].DefinitionId) + 1;
}
