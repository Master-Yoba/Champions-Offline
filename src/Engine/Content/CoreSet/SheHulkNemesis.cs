using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CoreSet;

// She-Hulk's nemesis set: Titania (Core Set, set she_hulk_nemesis).

[Card("01161")]
internal sealed class PersonalChallenge : CardScript
{
    // When Revealed: place an additional 1 [per_hero] threat here.
    public override int InitialThreatPerPlayer => 1;
}

[Card(Code)]
internal sealed class Titania : CardScript
{
    public const string Code = "01162";
    // X is equal to Titania's remaining hit points (her printed ATK is X).
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat == Stat.Attack ? e.HitPoints(s, source) - s.Cards[source].Damage : 0;
}

[Card("01163")]
internal sealed class GeneticallyEnhanced : CardScript
{
    // Attach to the minion with the highest printed hit points (first in play order on a tie);
    // with no minions in play this card gains surge.
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].OrderByDescending(m => e.Definition(s, m).Health).FirstOrDefault();
    // Attached minion gets +3 hit points.
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Cards[source].AttachedTo == target ? 3 : 0;
}

[Card("01164")]
internal sealed class TitaniasFury : CardScript
{
    // When Revealed: Titania attacks your hero. If Titania did not attack, heal all damage from
    // Titania and this card gains surge. Titania cannot attack your hero while you are in
    // alter-ego form or when she is not in play; a stunned Titania's attack is replaced by
    // removing the stun, so she did not attack either.
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var titania = s.Zones[Zone.Minions].FirstOrDefault(x => s.Cards[x].DefinitionId == Titania.Code);
        var attacks = titania is not null && s.Player.Form == Form.Hero && s.Cards[titania].Status.Stunned == 0;
        if (titania is not null && s.Player.Form == Form.Hero) e.Prepend(s, new Effect(EffectKind.Activate, titania, id, Detail: "attack"));
        if (attacks) return;
        if (titania is not null && s.Cards[titania].Damage > 0) { s.Cards[titania].Damage = 0; Emit(s, "Heal", "Titania healed all damage.", titania); }
        e.Surge(s, id);
    }
    // [star] Boost: give the villain 1 additional boost card for this activation.
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (a.EnemyId == s.Villain.CardId && e.TakeEncounter(s, Zone.Boost) is { } extra) a.BoostIds.Add(extra);
    }
}
