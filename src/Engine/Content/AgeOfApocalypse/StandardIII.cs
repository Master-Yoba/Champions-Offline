using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45075a", "45075b")]
internal sealed class PursuedByThePast : CardScript
{
    public override bool CannotBeBlanked => true;

    internal static bool Place(GameEngine e, GameState s, int amount = 1)
    {
        var id = s.Zones[Zone.Environments].FirstOrDefault(x => s.Cards[x].DefinitionId == "45075a");
        if (id is null || amount <= 0) return false;
        var counters = s.Cards[id].Counters;
        var total = counters["pursuit"] = counters.GetValueOrDefault("pursuit") + amount;
        Emit(s, "Pursuit", $"Pursued by the Past has {total} pursuit counters.", id);
        if (total < 3 + s.Players.Count) return true;

        counters.Remove("pursuit");
        var set = e.Identity(s).NemesisSet;
        bool Nemesis(CardDefinition card) => card.SetCode == set && card.Type == "minion";
        if (s.Zones[Zone.Minions].FirstOrDefault(m => Nemesis(e.Definition(s, m))) is {} active)
        {
            e.Prepend(s, new Effect(EffectKind.Activate, active, id, Detail: "normal"));
            return false;
        }

        // The reverse resolves immediately and returns to the permanent setup face.
        Emit(s, "Flip", "Pursued by the Past flips to reveal your nemesis.", id);
        if (e.FindCard(s, Nemesis) is {} minion)
        {
            if (e.MatchesUniqueInPlay(s, minion)) e.UniqueClash(s, minion);
            else e.RevealEffects(s, minion);
        }
        if (s.Zones[Zone.SetAside].FirstOrDefault(x => e.Definition(s, x).SetCode == set &&
            e.Definition(s, x).Type == "side_scheme") is {} side) e.RevealEffects(s, side);
        e.ShuffleNemesis(s);
        Emit(s, "Flip", "Pursued by the Past returns to its setup side.", id);
        return false;
    }
}

internal abstract class PursuitBoost : CardScript
{
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (asBoost) PursuedByThePast.Place(e, s);
    }
}

[Card("45076")]
internal sealed class DarkDesigns : PursuitBoost
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (PursuedByThePast.Place(e, s))
            e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "scheme"));
    }
}

[Card("45077")]
internal sealed class SinisterStrike : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (!PursuedByThePast.Place(e, s)) return;
        if (s.Player.Form == Form.AlterEgo) e.Surge(s, id);
        else e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack"));
    }
}

[Card("45078")]
internal sealed class EvilAlliance : PursuitBoost
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var sets = e.Catalog.Identities.Values.Select(i => i.NemesisSet).ToHashSet();
        var enemies = s.Zones[Zone.Minions].Where(m => sets.Contains(e.Definition(s, m).SetCode)).ToList();
        if (enemies.Count == 0) PursuedByThePast.Place(e, s, 3);
        else e.Prepend(s, [.. enemies.Select(m => new Effect(EffectKind.Activate, m, id, Detail: "normal"))]);
    }
}

[Card("45079")]
internal sealed class NowhereIsSafe : PursuitBoost
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (!PursuedByThePast.Place(e, s)) return;
        var choices = s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports])
            .Where(c => Controls(s, c) && e.CanLeavePlay(s, c) && e.Definition(s, c).Type is "upgrade" or "support")
            .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList();
        if (choices.Count > 0) e.Pause(s, id, "Discard an upgrade or support you control.", choices);
    }
}

[Card("45080")]
internal sealed class DrawingNear : Kang.KangObligation
{
    protected override bool Pays(GameEngine e, GameState s, string card) =>
        e.Definition(s, card).SetCode == e.Catalog.Definitions[e.Identity(s).HeroFace].SetCode;
    protected override string CostText => "an identity-specific card";
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.PlayerTurnBegan || !s.Zones[Zone.Supports].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            if (e.DiscardTopOfDeck(s, 1).FirstOrDefault() is {} card)
                PursuedByThePast.Place(e, s, e.Definition(s, card).Resources.Sum(r => r.Amount));
        });
    }
}
