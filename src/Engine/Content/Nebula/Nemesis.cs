using MarvelChampions.Local.Engine.Content.CoreSet;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Nebula;

// Nebula's obligation and nemesis set (MC22). "Gamora" in the second sentence of Old Rivals, and on Self-Preservation and
// Lethal Weapon, is whichever Gamora is in play: the nemesis minion, the Gamora hero or a Gamora ally (FFG rulings 60,
// January 2025, and 196, November 2022).
internal static class Rivals
{
    public const string Minion = "22028", GamoraHero = "18001a";
    public static string? MinionInPlay(GameState s) => s.Zones[Zone.Minions].FirstOrDefault(m => s.Cards[m].DefinitionId == Minion);
    // The Gamora hero (her identity) or a Gamora ally in play, as (card, player index).
    public static (string Card, int Player)? Friendly(GameEngine e, GameState s)
    {
        for (var p = 0; p < s.Players.Count; p++)
        {
            if (s.Players[p].Eliminated) continue;
            var zones = s.ZonesOf(p);
            var hero = zones[Zone.Identity].FirstOrDefault(c => s.Cards[c].DefinitionId == GamoraHero && s.Players[p].Form == Form.Hero);
            if (hero is not null) return (hero, p);
            var ally = zones[Zone.Allies].FirstOrDefault(c => e.Definition(s, c).Name == "Gamora");
            if (ally is not null) return (ally, p);
        }
        return null;
    }
    public static bool IsGamora(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId == Minion || s.Cards[id].DefinitionId == GamoraHero || s.Cards[id].Zone == Zone.Allies && e.Definition(s, id).Name == "Gamora";
}

// Inferiority Complex (obligation). You may flip to alter-ego form. Choose: exhaust your alter-ego → remove Inferiority
// Complex from the game; or choose and discard 2 Technique upgrades you control. If no upgrade was discarded this way, this
// card gains surge. Discard this obligation.
[Card("22027")]
internal sealed class InferiorityComplex : ObligationCard
{
    protected override string ConsequenceLabel => "Discard 2 Technique upgrades you control";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        var techniques = Techniques.Controlled(e, s);
        if (techniques.Count == 0) { e.Surge(s, id); return; }
        if (techniques.Count <= 2) { foreach (var t in techniques) e.Discard(s, t); Emit(s, "Discard", $"Inferiority Complex: {techniques.Count} Technique(s) discarded.", id); return; }
        e.PauseMulti(s, id, "Inferiority Complex: discard 2 Technique upgrades.", techniques.Select(t => (t, e.Definition(s, t).Name, new List<Effect> { new(EffectKind.Discard, id, t) })).ToList(), 2, 2);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Kind != EffectKind.Chosen) base.HandleEffect(e, s, effect); }
}
// Gamora (Nebula's nemesis minion). Forced Interrupt: when this minion would enter play, discard the Gamora ally from play.
// [star] Forced Response: after Gamora attacks and damages you, choose and discard an upgrade you control.
[Card(Rivals.Minion)]
internal sealed class GamoraMinion : CardScript
{
    public override void BeforeEnteringPlay(GameEngine e, GameState s, string id) => DiscardAlly(e, s, id);
    public override void InitializeInPlay(GameEngine e, GameState s, string id) { if (s.Zones[Zone.Minions].Contains(id)) DiscardAlly(e, s, id); }
    static void DiscardAlly(GameEngine e, GameState s, string id)
    {
        for (var p = 0; p < s.Players.Count; p++)
            AsPlayer(s, p, () =>
            {
                foreach (var ally in s.Zones[Zone.Allies].Where(a => e.Definition(s, a).Name == "Gamora").ToList())
                { e.Discard(s, ally); Emit(s, "Discard", "Gamora (the minion) discards the Gamora ally.", id, ally); }
            });
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.SourceId != id || ev.Amount <= 0 || ev.TargetId != s.Player.IdentityId || !s.Zones[Zone.Upgrades].Any(u => Controls(s, u) && e.CanLeavePlay(s, u))) yield break;
        yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "upgrade")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "upgrade") return;
        var upgrades = s.Zones[Zone.Upgrades].Where(u => Controls(s, u) && e.CanLeavePlay(s, u)).ToList();
        if (upgrades.Count > 0) e.Pause(s, effect.SourceId, "Gamora damaged you: discard an upgrade you control.", upgrades.Select(u => (u, e.Definition(s, u).Name, new List<Effect> { new(EffectKind.Discard, effect.SourceId, u) })).ToList());
    }
}
// Self-Preservation (nemesis side scheme). Nebula gets -1 THW, -1 ATK, and -1 DEF. Gamora gets +1 ATK and her attacks gain
// piercing.
[Card("22029")]
internal sealed class SelfPreservation : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat)
    {
        if (!s.Zones[Zone.SideSchemes].Contains(source) || !s.Cards.TryGetValue(target, out var card)) return 0;
        if (card.DefinitionId is "22001a" or "22001b" && stat is Stat.Thwart or Stat.Attack or Stat.Defense) return -1;
        return stat == Stat.Attack && Rivals.IsGamora(e, s, target) ? 1 : 0;
    }
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Piercing && s.Zones[Zone.SideSchemes].Contains(source) && s.Cards.ContainsKey(target) && Rivals.IsGamora(e, s, target) ? 1 : 0;
}
// Lethal Weapon (+1 ATK). Attach to Gamora. If you cannot, attach to the villain. Hero Action: discard an upgrade you
// control → discard this attachment.
[Card("22030")]
internal sealed class LethalWeapon : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => Rivals.MinionInPlay(s) ?? s.Villain.CardId;
    static List<string> Upgrades(GameEngine e, GameState s) => s.Zones[Zone.Upgrades].Where(u => Controls(s, u) && e.CanLeavePlay(s, u)).ToList();
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id) && Upgrades(e, s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "Lethal Weapon: discard an upgrade you control.", Upgrades(e, s).Select(u => (u, e.Definition(s, u).Name, new List<Effect> { new(EffectKind.Chosen, id, u) })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Zones[Zone.Upgrades].Contains(effect.TargetId!) || !s.Zones[Zone.Attachments].Contains(effect.SourceId)) return;
        e.Discard(s, effect.TargetId!); e.Discard(s, effect.SourceId);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Discard an upgrade you control → discard Lethal Weapon";
}
// Old Rivals. When Revealed: Gamora (the minion) attacks you. If the Gamora hero or ally is in play, she attacks you
// (resolve her ATK against you without exhausting her; an ally takes consequential damage: FFG ruling 164). If no attack
// was made this way, this card gains surge.
[Card("22031")]
internal sealed class OldRivals : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        // The minion attacks you in either form, and a stun replaces that attack (no attack is made); then a friendly Gamora
        // attacks you, and is considered to have attacked (RR v1.8 errata and FAQ; Q3.3 P12).
        var attacked = false; var effects = new List<Effect>();
        if (Rivals.MinionInPlay(s) is { } minion)
        { attacked = e.EnemyStatus(s, minion).Stunned == 0; effects.Add(new Effect(EffectKind.Activate, minion, id, Detail: "attack")); }
        if (Rivals.Friendly(e, s) is { } gamora)
        {
            var amount = AsPlayer(s, gamora.Player, () => e.Value(s, gamora.Card, Stat.Attack));
            var ally = s.Cards[gamora.Card].Zone == Zone.Allies;
            effects.Add(new Effect(EffectKind.DamageFriendly, gamora.Card, s.Player.IdentityId, amount));
            var after = new List<Effect>();
            if (ally) after.Add(new Effect(EffectKind.DamageFriendly, gamora.Card, gamora.Card, AsPlayer(s, gamora.Player, () => e.Value(s, gamora.Card, Stat.AttackConsequence))));
            after.Add(new Effect(EffectKind.AfterWindow, gamora.Card, s.Player.IdentityId, Detail: (ally ? nameof(WindowKind.AllyAttackResolved) : nameof(WindowKind.HeroAttackResolved)) + "|old-rivals"));
            effects.AddRange(GameEngine.AsCharacterPlayerOf(s, gamora.Player, [.. after]));
            Emit(s, "Attack", e.TargetName(s, gamora.Card) + " attacks " + e.DisplayName(s, s.Player.IdentityId) + ".", gamora.Card);
            attacked = true;
        }
        e.Prepend(s, [.. effects]);
        if (!attacked) e.Surge(s, id);
    }
}
