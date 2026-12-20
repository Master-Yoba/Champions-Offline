using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.TheHood;

// The Hood pack's other modular sets (C11.4): Ransacked Armory, Sinister Syndicate, State of Emergency, Streets of Mayhem
// and the Wrecking Crew modular set. Each joins every scenario's pool, and The Hood's set-aside sets.

// --- Ransacked Armory -------------------------------------------------------------------------------------------------

// Its attachments: "Attach to the minion with the most remaining hit points" (you choose among a tie). With no minion, the
// Flamethrower and the Holoshield Generator find one (search the encounter deck and discard pile for a minion, put it into
// play engaged with you, attach to it, shuffle); the Jetpack and the Tech Gauntlets gain surge (the engine's default).
internal abstract class ArmoryAttachment : CardScript
{
    protected virtual bool FindsMinion => false;
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id)
    {
        var minions = s.Zones[Zone.Minions].Select(m => (Id: m, Left: e.HitPoints(s, m) - s.Cards[m].Damage)).ToList();
        return minions.Count == 0 ? [] : minions.Where(m => m.Left == minions.Max(x => x.Left)).Select(m => m.Id).ToList();
    }
    public override bool RevealsOwnHost => FindsMinion;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var targets = AttachmentTargets(e, s, id);
        if (targets.Count > 1) { e.Pause(s, id, "Choose a minion to attach " + e.Definition(s, id).Name + " to.", targets.Select(t => (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.AttachEncounter, id, t) })).ToList()); return; }
        if (targets.Count == 1) { e.AttachEncounterCard(s, id, targets[0]); return; }
        var minion = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => e.Definition(s, c).Type == "minion");
        if (minion is not null)
        {
            e.PutMinionIntoPlay(s, minion);
            if (s.Zones[Zone.Minions].Contains(minion)) e.AttachEncounterCard(s, id, minion);
        }
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
    protected static bool Attached(GameState s, string source, string target) => s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target;
}
// Flamethrower (+3 ATK, printed). [star] Attached minion's attacks deal indirect damage.
[Card("24037")]
internal sealed class Flamethrower : ArmoryAttachment
{
    protected override bool FindsMinion => true;
    public override bool AttackDealsIndirect(GameEngine e, GameState s, string id) => s.Zones[Zone.Attachments].Contains(id);
}
// Holoshield Generator. Attached minion gets +4 hit points and gains retaliate 2.
[Card("24038")]
internal sealed class HoloshieldGenerator : ArmoryAttachment
{
    protected override bool FindsMinion => true;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => stat == Stat.HitPoints && Attached(s, source, target) ? 4 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Retaliate && Attached(s, source, target) ? 2 : 0;
}
// Jetpack. Forced Interrupt: when attached minion would take any amount of damage from an attack, discard the top card of
// the encounter deck; reduce the damage from that attack by its boost icons (after constant reductions: ruling 2024).
[Card("24039")]
internal sealed class Jetpack : ArmoryAttachment
{
    public override int AttackDamageInterruptReduction(GameEngine e, GameState s, string id, string target)
    {
        if (!Attached(s, id, target) || e.DiscardEncounterCards(s, 1) is not [var card]) return 0;
        var icons = e.Definition(s, card).Boost;
        Emit(s, "Reduce", $"Jetpack discards {e.Definition(s, card).Name}: {icons} less damage.", id, target, icons);
        return icons;
    }
}
// Tech Gauntlets (+1 ATK, printed). Attached minion gets +3 hit points. [star] Its attacks gain overkill.
[Card("24040")]
internal sealed class TechGauntlets : ArmoryAttachment
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => stat == Stat.HitPoints && Attached(s, source, target) ? 3 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Overkill && Attached(s, source, target) ? 1 : 0;
}
// Armored Guard: Guard and Toughness, printed.

// --- Sinister Syndicate -----------------------------------------------------------------------------------------------

internal static class Syndicate
{
    public const string Criminal = "Criminal";
    // "The lowest/highest-cost card": you choose among a tie.
    public static void DiscardBy(GameEngine e, GameState s, string id, string prompt, List<string> cards, bool lowest)
    {
        if (cards.Count == 0) return;
        var cost = lowest ? cards.Min(c => Math.Max(0, e.Definition(s, c).Cost)) : cards.Max(c => Math.Max(0, e.Definition(s, c).Cost));
        e.Pause(s, id, prompt, cards.Where(c => Math.Max(0, e.Definition(s, c).Cost) == cost).Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
    }
    public static List<string> Controlled(GameEngine e, GameState s, params Zone[] zones) =>
        zones.SelectMany(z => s.Zones[z]).Where(c => Controls(s, c) && !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
}
// Crime Pays. When Revealed: search the encounter deck for a [[Criminal]] minion and put it into play engaged with you
// (shuffle); if none was put into play, surge.
[Card("24042")]
internal sealed class CrimePays : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var minion = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).FirstOrDefault(c => e.Definition(s, c).Type == "minion" && e.Definition(s, c).Traits.Contains(Syndicate.Criminal));
        if (minion is not null) e.PutMinionIntoPlay(s, minion);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        if (minion is null || !s.Zones[Zone.Minions].Contains(minion)) e.Surge(s, id);
    }
}
// Beetle. [star] Forced Response: after Beetle attacks and damages you, discard the lowest-cost upgrade you control.
// [star] Boost: choose and discard an upgrade you control.
[Card("24043")]
internal sealed class Beetle : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id && ev.Amount > 0 && ev.TargetId == s.Player.IdentityId)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Syndicate.DiscardBy(e, s, id, "Beetle: discard your lowest-cost upgrade.", Syndicate.Controlled(e, s, Zone.Upgrades), lowest: true));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var upgrades = Syndicate.Controlled(e, s, Zone.Upgrades);
        if (upgrades.Count > 0) e.Pause(s, id, "Beetle: discard an upgrade you control.", upgrades.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
    }
}
// Boomerang. [star] Forced Response: after Boomerang attacks you, deal 1 damage to each ally you control. [star] Boost:
// deal 2 damage to an ally you control.
[Card("24044")]
internal sealed class Boomerang : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id && !ev.AtAlly)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.Prepend(s, [.. s.Zones[Zone.Allies].Where(c => Controls(s, c)).Select(c => new Effect(EffectKind.DamageFriendly, id, c, 1))]));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var allies = s.Zones[Zone.Allies].Where(c => Controls(s, c)).ToList();
        if (allies.Count > 0) e.Pause(s, id, "Boomerang: deal 2 damage to an ally you control.", allies.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.DamageFriendly, id, c, 2) })).ToList());
    }
}
// Shocker. Forced Response: after Shocker is attacked, stun the attacking character. [star] Boost: stun the character you
// control with the highest ATK (you choose among a tie).
[Card("24045")]
internal sealed class Shocker : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackResolved || ev.TargetId != id || !s.Zones[Zone.Minions].Contains(id)) yield break;
        var attacker = ev.ByIdentity ? s.Player.IdentityId : ev.SourceId;
        if (attacker is null || !Friendly.InPlay(s, attacker)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () => { GameEngine.CharacterStatus(s, attacker).Stunned = 1; Emit(s, "Status", "Shocker stuns " + e.TargetName(s, attacker) + ".", id, attacker); });
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var mine = Friendly.Yours(s);
        var atk = mine.Max(c => e.Value(s, c, Stat.Attack));
        e.Pause(s, id, "Shocker: stun the character you control with the highest ATK.", mine.Where(c => e.Value(s, c, Stat.Attack) == atk).Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "stun") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "stun") GameEngine.CharacterStatus(s, effect.TargetId!).Stunned = 1; else base.HandleEffect(e, s, effect);
    }
}
// Speed Demon. Forced Interrupt: when a character attacks Speed Demon, Speed Demon attacks that character (resolve his
// attack first: GameEngine.ResumeAttack). [star] Boost: discard the lowest-cost support you control.
[Card("24046")]
internal sealed class SpeedDemon : CardScript
{
    public override bool AttacksAttackerFirst => true;
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail?.StartsWith(GameEngine.ResumeAttackDetail, StringComparison.Ordinal) == true)
        {
            var detail = effect.Detail[GameEngine.ResumeAttackDetail.Length..];
            e.ResumeAttack(s, effect.SourceId, effect.TargetId!, effect.Amount, effect.Cards![0], detail.Length == 0 ? null : detail, effect.Damage);
        }
        else base.HandleEffect(e, s, effect);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        Syndicate.DiscardBy(e, s, id, "Speed Demon: discard your lowest-cost support.", Syndicate.Controlled(e, s, Zone.Supports), lowest: true);
}
// White Rabbit. [star] Forced Interrupt: when White Rabbit attacks you, discard 1 card at random from your hand. [star]
// Boost: choose and discard 1 identity-specific card from your hand.
[Card("24047")]
internal sealed class WhiteRabbit : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && ev.SourceId == id && !ev.AtAlly && s.Zones[Zone.Minions].Contains(id))
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => e.RandomDiscard(s));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var heroSet = e.Catalog.Definitions[e.Identity(s).HeroFace].SetCode;
        var cards = s.Zones[Zone.Hand].Where(c => e.Definition(s, c).SetCode == heroSet).ToList();
        if (cards.Count > 0) e.Pause(s, id, "White Rabbit: discard an identity-specific card from your hand.", cards.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
    }
}
// Sinister Onslaught. When Revealed (Alter-Ego): each [[Criminal]] enemy in play schemes; (Hero): each attacks you. If none
// did, surge.
[Card("24048")]
internal sealed class SinisterOnslaught : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var criminals = e.EnemyTargets(s).Where(c => e.HasTrait(s, c, Syndicate.Criminal)).ToList();
        if (criminals.Count == 0) { e.Surge(s, id); return; }
        var detail = s.Player.Form == Form.Hero ? "attack" : "scheme";
        e.Prepend(s, [.. criminals.Select(c => new Effect(EffectKind.Activate, c, id, Detail: detail))]);
    }
}

// --- State of Emergency -----------------------------------------------------------------------------------------------

// Feisty Heist. When Revealed: discard the highest-cost card from your hand.
[Card("24055")]
internal sealed class FeistyHeist : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var hand = s.Zones[Zone.Hand].ToList();
        if (hand.Count == 0) return;
        var cost = hand.Max(c => Math.Max(0, e.Definition(s, c).Cost));
        e.Pause(s, id, "Feisty Heist: discard the highest-cost card from your hand.", hand.Where(c => Math.Max(0, e.Definition(s, c).Cost) == cost).Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
    }
}
// Disaster at the Docks. When Revealed: take 3 indirect damage.
[Card("24056")]
internal sealed class DisasterAtTheDocks : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 3));
}
// Offshore Inferno. When Revealed: discard the lowest-cost card you control.
[Card("24057")]
internal sealed class OffshoreInferno : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) =>
        Syndicate.DiscardBy(e, s, id, "Offshore Inferno: discard the lowest-cost card you control.", Syndicate.Controlled(e, s, Zone.Allies, Zone.Supports, Zone.Upgrades), lowest: true);
}
// Hot Pursuit. When Revealed: discard from the encounter deck until a minion is discarded; put it into play engaged with you.
[Card("24058")]
internal sealed class HotPursuit : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        if (e.DiscardUntil(s, d => d.Type == "minion") is { } minion) e.PutMinionIntoPlay(s, minion);
    }
}
// Citywide Crisis. When Revealed: resolve each When Revealed ability on each side scheme in play; if none was resolved
// this way, place 2 threat on each scheme. A surge gained this way does nothing (FFG ruling 106, August 2022). [star]
// Boost: resolve its When Revealed.
[Card("24059")]
internal sealed class CitywideCrisis : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Resolve(e, s, id);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Resolve(e, s, id);
    static void Resolve(GameEngine e, GameState s, string id)
    {
        var schemes = s.Zones[Zone.SideSchemes].Where(c => e.Definition(s, c).Text.Contains("When Revealed", StringComparison.Ordinal)).ToList();
        if (schemes.Count == 0)
        {
            e.Prepend(s, [.. GameEngine.MainSchemes(s).Select(m => m.CardId).Concat(s.Zones[Zone.SideSchemes]).Select(t => new Effect(EffectKind.AddThreat, id, t, 2))]);
            return;
        }
        e.Prepend(s, [.. schemes.Select(c => new Effect(EffectKind.Chosen, id, c, Detail: "resolve"))]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "resolve") { base.HandleEffect(e, s, effect); return; }
        var scheme = effect.TargetId!;
        if (!s.Zones[Zone.SideSchemes].Contains(scheme)) return;
        Emit(s, "WhenRevealed", "Citywide Crisis resolves " + e.Definition(s, scheme).Name + "'s When Revealed.", effect.SourceId, scheme);
        GameEngine.Script(s, scheme).OnSideSchemeEntered(e, s, scheme);
        s.Cards[scheme].Counters.Remove("surge");
    }
}

// --- Streets of Mayhem ------------------------------------------------------------------------------------------------

// The Settings. Surge. When Revealed: discard each other [[Setting]] environment in play; then their constant ability.
internal abstract class Setting : CardScript
{
    public override void OnEnvironmentRevealed(GameEngine e, GameState s, string id)
    {
        foreach (var other in s.Zones[Zone.Environments].Where(c => c != id && e.HasTrait(s, c, "Setting")).ToList())
        { e.Discard(s, other); Emit(s, "Discard", e.Definition(s, id).Name + " discards " + e.Definition(s, other).Name + ".", id, other); }
    }
    protected static bool Active(GameState s, string id) => s.Zones[Zone.Environments].Contains(id);
    // Characters in play: every identity and ally, the villains and the minions.
    protected static bool Character(GameState s, string target) =>
        s.Cards.TryGetValue(target, out var c) && c.Zone is Zone.Identity or Zone.Allies or Zone.Villain or Zone.Minions;
    protected static bool HeroOrAlly(GameState s, string target) =>
        s.Cards.TryGetValue(target, out var c) && (c.Zone == Zone.Allies || c.Zone == Zone.Identity && s.Players.Any(p => p.IdentityId == target && p.Form == Form.Hero));
}
// Back-Alley Enclave. Each character in play gets +1 ATK.
[Card("24060")]
internal sealed class BackAlleyEnclave : Setting
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => stat == Stat.Attack && Active(s, source) && Character(s, target) ? 1 : 0;
}
// Secret Lair. Each enemy in play gains 1 acceleration icon. Each hero and ally in play gets +1 THW.
[Card("24061")]
internal sealed class SecretLair : Setting
{
    public override int AccelerationIcons(GameEngine e, GameState s, string id) => Active(s, id) ? e.EnemyTargets(s).Count : 0;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => stat == Stat.Thwart && Active(s, source) && HeroOrAlly(s, target) ? 1 : 0;
}
// Sewer Tunnels. Each character in play gains retaliate 1.
[Card("24062")]
internal sealed class SewerTunnels : Setting
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Retaliate && Active(s, source) && Character(s, target) ? 1 : 0;
}
// Warehouse District. Each character in play gains steady.
[Card("24063")]
internal sealed class WarehouseDistrict : Setting
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Steady && Active(s, source) && Character(s, target) ? 1 : 0;
}

// --- Wrecking Crew (modular) ------------------------------------------------------------------------------------------

// Top Talent. Hinder 2 per hero. The villain and each [[Elite]] minion gain retaliate 1.
[Card("24064")]
internal sealed class TopTalent : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Zones[Zone.SideSchemes].Contains(source) && (s.Villains.Any(v => v.CardId == target) || s.Zones[Zone.Minions].Contains(target) && e.HasTrait(s, target, "Elite")) ? 1 : 0;
}
// Wrecker. Villainous. [star] While Wrecker is attacking, he gets +2 ATK if the attack is undefended.
[Card("24065")]
internal sealed class WreckerMinion : CardScript
{
    public override int ActivationAttackBonus(GameEngine e, GameState s, string id) =>
        s.Activation is { Attack: true, DefenderSelected: true, DefenderId: null } a && a.EnemyId == id ? 2 : 0;
}
// Bulldozer. Villainous. [star] Bulldozer's attacks gain overkill.
[Card("24066")]
internal sealed class BulldozerMinion : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Overkill && source == target ? 1 : 0;
}
// Piledriver: retaliate 1 and villainous, printed.
// Thunderball. Villainous. [star] Forced Response: after Thunderball attacks you, deal 1 damage to each character you control.
[Card("24068")]
internal sealed class ThunderballMinion : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == id && !ev.AtAlly && s.Zones[Zone.Minions].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Effects: [.. Friendly.Yours(s).Select(c => new Effect(EffectKind.DamageFriendly, id, c, 1))]);
    }
}
// Combined Effort. When Revealed: each [[Elite]] minion in play activates against the player it is engaged with; if none
// did, surge. [star] Boost: +1 boost icon for each Elite minion in play.
[Card("24069")]
internal sealed class CombinedEffort : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var elites = s.Zones[Zone.Minions].Where(m => e.HasTrait(s, m, "Elite")).ToList();
        if (elites.Count == 0) { e.Surge(s, id); return; }
        e.Prepend(s, [.. elites.SelectMany(m => GameEngine.AsCharacterPlayerOf(s, s.Players.IndexOf(GameEngine.EngagedPlayer(s, m)), new Effect(EffectKind.Activate, m, id, Detail: "normal")))]);
    }
    public override int BoostIconBonus(GameEngine e, GameState s, string id) => s.Zones[Zone.Minions].Count(m => e.HasTrait(s, m, "Elite"));
}
// Magic Muscle. When Revealed: give each [[Brute]] enemy in play a tough status card. If none was given, discard from the
// encounter deck until a Brute minion is discarded and reveal it.
[Card("24070")]
internal sealed class MagicMuscle : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var given = 0;
        foreach (var c in e.EnemyTargets(s).Where(c => e.HasTrait(s, c, "Brute")).ToList())
            if (e.GiveTough(s, c)) given++;
        if (given > 0) { Emit(s, "Status", $"Magic Muscle: {given} Brute enem{(given == 1 ? "y is" : "ies are")} tough.", id); return; }
        if (e.DiscardUntil(s, d => d.Type == "minion" && d.Traits.Contains("Brute")) is { } brute) e.Prepend(s, new Effect(EffectKind.RevealCard, brute));
    }
}
