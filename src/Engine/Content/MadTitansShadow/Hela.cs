using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MadTitansShadow;

// Scenario #4 of The Mad Titan's Shadow (rulebook pp. 20–21): Hela, one two-sided villain card (A, B in expert). Her Mystic
// side flips to Wounded (infinite hit points) instead of being defeated while Odin is a Captive on the main scheme; a
// defeated side scheme flips her back with her hit points reset, her status cards kept (resolved "just like advancing to the
// next villain stage"). Defeated while Odin is not on the main scheme, she is defeated: the players win.
internal static class HelaScenario
{
    public const string Odin = "21139a", Gnipahellir = "21140", HallOfNastrond = "21141", Gjallerbru = "21142", Garm = "21143", Skurge = "21144", Nidhogg = "21145";
    public static string? OdinCard(GameState s) => s.Cards.Values.FirstOrDefault(c => c.DefinitionId == Odin)?.Id;
    public static bool OdinCaptive(GameState s) => OdinCard(s) is { } odin && s.Cards[odin].Zone == Zone.Attachments && s.Cards[odin].AttachedTo == s.MainScheme.CardId;
    public static int VictorySchemes(GameEngine e, GameState s) => s.Zones[Zone.VictoryDisplay].Count(c => e.Definition(s, c).Type == "side_scheme");
    public static string? SetAside(GameState s, string code) => s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == code);
    // "The first player reveals X and Y, and puts them into play. Deal each other player 1 facedown encounter card."
    public static void RevealPair(GameEngine e, GameState s, string source, string scheme, string minion)
    {
        var cards = new[] { scheme, minion }.Select(code => SetAside(s, code)).OfType<string>().Select(c => new Effect(EffectKind.RevealCard, c)).ToArray();
        foreach (var p in GameEngine.PlayerOrder(s).Where(p => s.Players.IndexOf(p) != s.FirstPlayer).Select(p => s.Players.IndexOf(p)).ToList())
            AsPlayer(s, p, () => e.DealEncounter(s));
        e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, s.FirstPlayer, cards)]);
    }
}
// Hela A1 / B1 (Mystic). [star] Hela gets +1 SCH, +1 ATK and +2 (B: +3) per player hit points for each side scheme in the
// victory display. When Hela is defeated, if Odin is not attached to the main scheme, the players win (the last stage). Odin's
// Torment's Forced Interrupt, resolved here: when Hela would be defeated while Odin is attached to the main scheme, discard
// each attachment from her and flip her to her Wounded side instead.
[Card("21136a", "21137a")]
internal sealed class HelaMystic : CardScript
{
    static int PerScheme(GameState s, string id) => s.Cards[id].DefinitionId == "21136a" ? 2 : 3;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat)
    {
        if (source != target || !s.Zones[Zone.Villain].Contains(source)) return 0;
        var schemes = HelaScenario.VictorySchemes(e, s);
        return stat switch { Stat.Attack or Stat.Scheme => schemes, Stat.HitPoints => schemes * PerScheme(s, source) * GameEngine.PlayerCount(s), _ => 0 };
    }
    // (A side scheme leaving play refreshes her hit points, so they grow as one reaches the victory display.)
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id)
    {
        if (!HelaScenario.OdinCaptive(s)) return false;
        foreach (var attached in s.Zones[Zone.Attachments].Where(a => s.Cards[a].AttachedTo == id).ToList()) e.Discard(s, attached);
        e.FlipEncounter(s, id, s.Cards[id].DefinitionId[..^1] + "b");
        var villain = s.Villains.First(v => v.CardId == id);
        villain.MaxHealth = villain.Health = GameEngine.InfiniteHitPoints;
        Emit(s, "Flip", "Odin is still a captive: Hela flips to her Wounded side instead of being defeated.", id);
        return true;
    }
}
// Hela A2 / B2 (Wounded). Hela cannot be defeated (infinite hit points). Forced Response: after a side scheme is defeated, flip
// Hela to her Mystic side (hit points reset).
[Card("21136b", "21137b")]
internal sealed class HelaWounded : CardScript
{
    public override bool InfiniteHitPoints => true;
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id) => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.SchemeDefeated || !s.Zones[Zone.Villain].Contains(id) || ev.TargetId is not { } scheme || e.Definition(s, scheme).Type != "side_scheme") yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            if (!s.Zones[Zone.Villain].Contains(id)) return;
            e.FlipEncounter(s, id, s.Cards[id].DefinitionId[..^1] + "a");
            var villain = s.Villains.First(v => v.CardId == id);
            villain.MaxHealth = villain.Health = e.VillainHitPoints(s, id);
            Emit(s, "Flip", $"Hela flips to her Mystic side with {villain.Health} hit points.", id);
        });
    }
}
// Odin's Torment 1A. Setup: attach Odin to the main scheme, Captive side faceup. Reveal Gnipahellir and Garm. Gjallerbru,
// Skurge, Hall of Nastrond and Nidhogg start set aside (content/scenarios.json setAside). Shuffle.
[Card("21138a")]
internal sealed class OdinsTormentSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (HelaScenario.SetAside(s, HelaScenario.Odin) is { } odin)
        { Move(s, odin, Zone.Attachments); s.Cards[odin].AttachedTo = id; Emit(s, "Captive", "Odin is a Captive attached to Odin's Torment.", odin); }
        s.Cards[id].Counters[GameEngine.RevealAfterMulligan] = 1;
    }
}
// Odin's Torment 1B. The Forced Interrupt on Hela's defeat: HelaMystic. If Odin leaves play, the players lose. Completing it
// loses (core). Gnipahellir and Garm are revealed after the mulligans (a reveal may need choices).
[Card("21138b")]
internal sealed class OdinsTorment : CardScript
{
    public override string? LossCondition(GameEngine e, GameState s, string id) =>
        HelaScenario.OdinCard(s) is { } odin && s.Cards[odin].Zone is not (Zone.Attachments or Zone.Allies) ? "Odin has left play. Hela wins." : null;
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "shuffle") { Shuffle(s, Zone.EncounterDeck, e.Rng); return; }
        if (effect.Detail != GameEngine.RevealAfterMulligan) return;
        var cards = new[] { HelaScenario.Gnipahellir, HelaScenario.Garm }
            .Select(code => s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == code)).OfType<string>().Select(c => new Effect(EffectKind.RevealCard, c)).ToArray();
        e.Prepend(s, [.. GameEngine.AsCharacterPlayerOf(s, s.FirstPlayer, cards), new Effect(EffectKind.Chosen, effect.SourceId, Detail: "shuffle")]);
    }
}
// Odin (All-Father), Captive side. While not attached to the main scheme: the first player controls him; he cannot have cards
// attached and does not count against the ally limit. (While attached he is not a friendly character and not a target for
// attachments: FFG rulings, March 2026.) His leaving play loses the game (OdinsTorment).
[Card(HelaScenario.Odin)]
internal sealed class OdinCaptive : CardScript
{
    public override bool FollowsFirstPlayer => true;
    public override bool IgnoresAllyLimit => true;
    public override bool RefusesAttachments => true;
}
// Gnipahellir. Hinder 1 per player. Victory 2. Threat cannot be removed from it while Garm is in play. When Defeated: the
// first player reveals Gjallerbru and Skurge and puts them into play; deal each other player 1 facedown encounter card.
[Card(HelaScenario.Gnipahellir)]
internal sealed class Gnipahellir : HelaPath
{
    protected override string Guardian => HelaScenario.Garm;
    protected override void Defeated(GameEngine e, GameState s, string id) => HelaScenario.RevealPair(e, s, id, HelaScenario.Gjallerbru, HelaScenario.Skurge);
}
// Gjallerbru. Hinder 1 per player. Victory 3. Guarded by Skurge. When Defeated: the first player reveals Hall of Nastrond and
// Nidhogg and puts them into play; deal each other player 1 facedown encounter card.
[Card(HelaScenario.Gjallerbru)]
internal sealed class Gjallerbru : HelaPath
{
    protected override string Guardian => HelaScenario.Skurge;
    protected override void Defeated(GameEngine e, GameState s, string id) => HelaScenario.RevealPair(e, s, id, HelaScenario.HallOfNastrond, HelaScenario.Nidhogg);
}
// Hall of Nastrond. Hinder 1 per player. Victory 4. Guarded by Nidhogg. When Defeated: the first player detaches Odin from the
// main scheme and takes control of him. Deal each player 1 facedown encounter card.
[Card(HelaScenario.HallOfNastrond)]
internal sealed class HallOfNastrond : HelaPath
{
    protected override string Guardian => HelaScenario.Nidhogg;
    protected override void Defeated(GameEngine e, GameState s, string id)
    {
        if (HelaScenario.OdinCaptive(s) && HelaScenario.OdinCard(s) is { } odin)
        {
            var first = s.Players[s.FirstPlayer];
            s.Cards[odin].AttachedTo = null;
            AsPlayer(s, s.FirstPlayer, () => Move(s, odin, Zone.Allies));
            ZoneList(s, s.Cards[odin]).Remove(odin); s.Cards[odin] = s.Cards[odin] with { ControllerId = first.Id, AssignedTo = null }; ZoneList(s, s.Cards[odin]).Add(odin);
            s.Cards[odin].Ready = true; s.Cards[odin].Damage = 0;
            Emit(s, "Rescue", "Odin is rescued: " + e.DisplayName(s, first.IdentityId) + " takes control of him.", odin);
        }
        GameEngine.EachPlayer(s, id, () => e.DealEncounter(s));
    }
}
// The three side schemes of Hela's path: threat cannot be removed from one while its guardian minion is in play (printed on
// Garm, Skurge and Nidhogg); its When Defeated.
internal abstract class HelaPath : CardScript
{
    protected abstract string Guardian { get; }
    protected abstract void Defeated(GameEngine e, GameState s, string id);
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) => s.Zones[Zone.Minions].Any(m => s.Cards[m].DefinitionId == Guardian);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id) yield return new(id, AbilityType.ForcedResponse, Resolve: () => Defeated(e, s, id));
    }
}
// Garm, Skurge, Nidhogg. Toughness. Victory. [Name] engages the first player (a constant ability: FFG ruling 47).
internal class HelaGuardian : CardScript
{
    public override bool EngagesFirstPlayer => true;
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => s.Cards[id].AssignedTo = s.Players[s.FirstPlayer].Id;
}
[Card(HelaScenario.Garm)] internal sealed class Garm : HelaGuardian;
// [star] Skurge's attacks gain piercing.
[Card(HelaScenario.Skurge)]
internal sealed class Skurge : HelaGuardian
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Piercing && source == target ? 1 : 0;
}
// [star] Nidhogg's attacks gain overkill.
[Card(HelaScenario.Nidhogg)]
internal sealed class Nidhogg : HelaGuardian
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Overkill && source == target ? 1 : 0;
}
// Hela's attachments. Attach to Hela. [star] Boost: attach this card to Hela.
internal abstract class HelaAttachment : CardScript
{
    protected static bool On(GameState s, string id, string target) => s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == target;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.AttachEncounterCard(s, id, s.Villain.CardId);
}
// Nightsword (+1 ATK). [star] Hela's attacks gain piercing.
[Card("21146")]
internal sealed class Nightsword : HelaAttachment
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Piercing && On(s, source, target) ? 1 : 0;
}
// Hela's Crown (+1 SCH). [star] Forced Response: after Hela schemes, give her a facedown boost card.
[Card("21147")]
internal sealed class HelasCrown : HelaAttachment
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemySchemed && ev.SourceId is { } hela && On(s, id, hela))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { e.GiveFacedownBoost(s); Emit(s, "Boost", "Hela's Crown: Hela is given 1 facedown boost card.", id); });
    }
}
// Hela's Cloak. Hela gains stalwart.
[Card("21148")]
internal sealed class HelasCloak : HelaAttachment
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => keyword == Keyword.Stalwart && On(s, source, target) ? 1 : 0;
}
// Hela's Domain. When Revealed: place 1 threat on the main scheme, and 1 more for each side scheme in the victory display.
// [star] Boost: if damage from this attack defeats an ally, place 2 threat on the main scheme.
[Card("21149")]
internal sealed class HelasDomain : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 1 + HelaScenario.VictorySchemes(e, s)));
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (asBoost && a.Attack && a.Damaged.Any(c => e.Definition(s, c).Type == "ally" && s.Cards[c].Zone != Zone.Allies)) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
    }
}
// The Queen of Hel. When Revealed (Alter-Ego): Hela schemes. (Hero): Hela attacks you. Either way, place 1 threat on each side
// scheme.
[Card("21150")]
internal sealed class TheQueenOfHel : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: s.Player.Form == Form.Hero ? "attack" : "scheme"),
            .. s.Zones[Zone.SideSchemes].Select(c => new Effect(EffectKind.AddThreat, id, c, 1))]);
}
// The Wastes of Niffleheim. When Revealed: take 1 indirect damage, and 1 more for each side scheme in the victory display.
// [star] Boost: this card gains boost icons equal to the number of side schemes in the victory display.
[Card("21151")]
internal sealed class TheWastesOfNiffleheim : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 1 + HelaScenario.VictorySchemes(e, s)));
    public override int BoostIconBonus(GameEngine e, GameState s, string id) => HelaScenario.VictorySchemes(e, s);
}

// The Legions of Hel modular set.
// Draugr. Guard. When Revealed: choose to either take 1 damage or place 1 threat on the main scheme.
[Card("21152")]
internal sealed class Draugr : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) =>
        e.Pause(s, id, "Draugr: take 1 damage or place 1 threat on the main scheme.",
            [("damage", "Take 1 damage", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)]), ("threat", "Place 1 threat on the main scheme", [new(EffectKind.AddThreat, id, s.MainScheme.CardId, 1)])]);
}
// Fallen Warrior. Treat attached ally as an Undead minion with a blank text box; its SCH is its printed THW and it takes no
// consequential damage. When Revealed: discard cards from the top of your deck until you discard an ally (stopping at a deck
// reset); put that ally into play engaged with you with Fallen Warrior attached. With no ally found it is discarded.
[Card("21153")]
internal sealed class FallenWarrior : CardScript
{
    public override bool RevealsOwnHost => true;
    public override CardDefinition? MinionDefinition(CardDefinition printed) => printed with
    {
        Type = "minion", Traits = ["Undead"], Text = "", Scheme = printed.Thwart, Thwart = 0, Printed = null, Resources = [], Boost = 0, BoostStar = false,
        AttackConsequence = 0, ThwartConsequence = 0, Cost = 0, HealthPerHero = false
    };
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        string? ally = null;
        if (e.EnsurePlayerDeck(s))
            for (var count = s.Zones[Zone.PlayerDeck].Count; count > 0 && ally is null; count--)
            {
                var top = s.Zones[Zone.PlayerDeck][0]; Move(s, top, Zone.PlayerDiscard);
                Emit(s, "Discard", "Fallen Warrior: discarded " + e.Definition(s, top).Name + " from the top of your deck.", top);
                if (e.Definition(s, top).Type == "ally") ally = top;
            }
        if (s.Zones[Zone.PlayerDeck].Count == 0) e.EnsurePlayerDeck(s);
        if (ally is null) { Move(s, id, Zone.EncounterDiscard); Emit(s, "Attach", "Fallen Warrior found no ally.", id); return; }
        Move(s, ally, Zone.Minions);
        s.Cards[ally].Damage = 0; s.Cards[ally].Status = new(); s.Cards[ally].Counters.Clear(); s.Cards[ally].Ready = true; s.Cards[ally].AttachedTo = null;
        Move(s, id, Zone.Attachments); s.Cards[id].AttachedTo = ally; s.Cards[ally].MinionSourceId = id;
        Emit(s, "Minion", e.Definition(s, ally).Name + " rises as an Undead minion engaged with you, with Fallen Warrior attached.", ally);
        e.EntersPlay(s, ally);
    }
}
// No Place for the Living. When Revealed: each player chooses to discard the upgrade or support they control with the highest
// cost, or to take damage equal to the number of upgrades and supports they control.
[Card("21154")]
internal sealed class NoPlaceForTheLiving : CardScript
{
    static List<string> Yours(GameEngine e, GameState s) => s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Where(c => Controls(s, c)).ToList();
    public override void WhenRevealed(GameEngine e, GameState s, string id) => e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "choose")])]);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; var yours = Yours(e, s);
        if (yours.Count == 0) return;
        var discardable = yours.Where(c => !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
        var options = new List<(string, string, List<Effect>)>();
        if (discardable.Count > 0)
        {
            var highest = discardable.Max(c => e.Definition(s, c).Cost);
            options.AddRange(discardable.Where(c => e.Definition(s, c).Cost == highest).Select(c => (c, "Discard " + e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })));
        }
        options.Add(("damage", $"Take {yours.Count} damage", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, yours.Count)]));
        e.Pause(s, id, "No Place for the Living: discard your highest-cost upgrade or support, or take damage.", options);
    }
}
// Legions of Hel. When Revealed: place 2 additional threat here for each Undead minion in play; with none, it gains surge.
[Card("21155")]
internal sealed class LegionsOfHel : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var undead = s.Zones[Zone.Minions].Count(m => e.HasTrait(s, m, "Undead"));
        if (undead > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, id, 2 * undead)); else e.Surge(s, id);
    }
}

// The Frost Giants modular set.
// Laufey. Toughness. [star] Forced Response: after Laufey attacks and damages a character, stun that character.
[Card("21156")]
internal sealed class Laufey : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.SourceId != id || ev.Amount == 0 || ev.TargetId is not { } target) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () => FrostGiants.Stun(e, s, target, id));
    }
}
internal static class FrostGiants
{
    public static void Stun(GameEngine e, GameState s, string target, string source)
    {
        if (target == s.Player.IdentityId) s.Player.Status.Stunned = 1;
        else if (s.Zones[Zone.Allies].Contains(target)) s.Cards[target].Status.Stunned = 1;
        else return;
        Emit(s, "Status", e.Definition(s, source).Name + " stuns " + e.TargetName(s, target) + ".", source, target);
    }
}
// Frost Giant. Toughness. [star] Boost: if the villain is attacking and this attack deals damage to a character, stun it.
[Card("21157")]
internal sealed class FrostGiant : CardScript
{
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (asBoost && a.Attack && GameEngine.IsVillain(s, a.EnemyId) && a.DealtTo?.FirstOrDefault() is { } target) FrostGiants.Stun(e, s, target, id);
    }
}
// Frozen. Attach to your identity. Attached identity cannot ready. Alter-Ego Action: spend [energy][physical] → discard it.
[Card("21158")]
internal sealed class Frozen : GreenGoblin.RemoveAttachment
{
    protected override string Symbols => "Energy,Physical";
    protected override bool FormAllowed(GameState s) => s.Player.Form == Form.AlterEgo;
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Player.IdentityId;
    public override bool PreventsReady => true;
}
// Unnatural Storm. Heroes and allies cannot be readied by player card effects. When Revealed: exhaust each ally in play.
[Card("21159")]
internal sealed class UnnaturalStorm : CardScript
{
    public override bool BlocksReadyByEffects(GameState s, string target) =>
        s.Cards.TryGetValue(target, out var card) && (card.Zone == Zone.Allies || card.Zone == Zone.Identity && s.Players.Any(p => p.IdentityId == target && p.Form == Form.Hero));
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        foreach (var p in GameEngine.PlayerOrder(s).Select(p => s.Players.IndexOf(p)).ToList())
            foreach (var ally in s.ZonesOf(p)[Zone.Allies].Where(a => s.Cards[a].Ready).ToList()) s.Cards[ally].Ready = false;
        Emit(s, "Exhaust", "Unnatural Storm exhausts each ally in play.", id);
    }
}
