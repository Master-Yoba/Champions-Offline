using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content;

// Generalized two-sided Permanent mass form upgrade (Vision C11.6, Shadowcat C14.7). Changing mass form flips the upgrade,
// does not consume the once-per-turn change of form, and raises FormChanged with a MassForm detail.
internal sealed record MassFormDef(string? DeckCard, string FaceA, string FaceB, string StartingFace, string HeroLabel,
    Func<GameState, int, bool>? Blanked = null, Func<GameState, int, bool>? FlipBlocked = null, string Label = "mass form")
{
    public bool Matches(string defId) => defId == DeckCard || defId == FaceA || defId == FaceB;
    public string Other(string defId) => defId == FaceB ? FaceA : FaceB;
}

internal static class MassForms
{
    private static readonly MassFormDef[] Defs =
    [
        new(null, "50035a", "50035b", "50035a", "Nick Fury", Label: "suit form"),
        new("26002", "26002a", "26002b", "26002a", "Vision",
            Blanked: (s, p) => s.ZonesOf(p)[Zone.Supports].Any(c => s.Cards[c].DefinitionId == "26028")),
        new(null, "32031a", "32031b", "32031a", "Shadowcat",
            FlipBlocked: (s, p) => s.ZonesOf(p)[Zone.Supports].Any(c => s.Cards[c].DefinitionId == "32055")),
    ];

    public static MassFormDef? DefForCard(string defId) => Array.Find(Defs, d => d.Matches(defId));
    public static bool Is(GameState s, string id) => DefForCard(s.Cards[id].DefinitionId) is not null;
    public static int? PlayerOf(GameState s, string id) => PlayerIndex(s, s.Cards[id].ControllerId ?? s.Cards[id].OwnerId);
    public static string? Of(GameState s, int player) => s.ZonesOf(player)[Zone.Upgrades].FirstOrDefault(c => Is(s, c));
    public static bool In(GameState s, string id, string face) => PlayerOf(s, id) is { } p && Of(s, p) is { } form && s.Cards[form].DefinitionId == face;
    public static PlayerState? Player(GameState s, string id) => PlayerOf(s, id) is { } p ? s.Players[p] : null;
    public static bool Blank(GameState s, string form) => PlayerOf(s, form) is { } p && DefForCard(s.Cards[form].DefinitionId)?.Blanked?.Invoke(s, p) == true;
    public static bool CanFlip(GameState s, int player) => Of(s, player) is { } form && DefForCard(s.Cards[form].DefinitionId)?.FlipBlocked?.Invoke(s, player) != true;

    // RR Permanent and Appendix II: keep the form out of the deck but do not
    // apply its modifiers to the opening hand or mulligan.
    public static void SetAside(GameState s)
    {
        if (s.Zones[Zone.PlayerDeck].FirstOrDefault(c => Is(s,c)) is { } form)
            Move(s,form,Zone.SetAside);
    }

    public static void Setup(GameEngine e, GameState s)
    {
        if (s.Zones[Zone.SetAside].FirstOrDefault(c => Controls(s,c) && Is(s,c)) is not { } form) return;
        var def = DefForCard(s.Cards[form].DefinitionId)!;
        Move(s, form, Zone.Upgrades);
        s.Cards[form] = s.Cards[form] with { DefinitionId = def.StartingFace, Ready = true };
        e.EntersPlay(s, form);
        Emit(s, "Setup", $"{def.HeroLabel}'s {def.Label} begins the game in play, {e.Definition(s, form).Name} side faceup.", form);
    }

    public static Effect? Change(GameEngine e, GameState s, string source, string? toFace = null)
    {
        if (Of(s, s.CurrentPlayer) is not { } form) return null;
        var def = DefForCard(s.Cards[form].DefinitionId)!;
        if (def.FlipBlocked?.Invoke(s, s.CurrentPlayer) == true) return null;
        if (toFace is not null && s.Cards[form].DefinitionId == toFace) return null;
        var face = toFace ?? def.Other(s.Cards[form].DefinitionId);
        s.Cards[form] = s.Cards[form] with { DefinitionId = face };
        Emit(s, "MassForm", $"{def.HeroLabel} changes to {e.Definition(s, form).Name} {def.Label}.", form);
        return new Effect(EffectKind.AfterWindow, s.Player.IdentityId, s.Player.IdentityId, Detail: nameof(WindowKind.FormChanged) + "|" + GameEngine.MassFormDetail + form);
    }
}
