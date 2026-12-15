using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MadTitansShadow;

// The Mad Titan's Shadow campaign set (cards 180–193, mts_campaign; rulebook p. 4, Campaign-Only Cards). The campaign side
// schemes flip when defeated: Secure the Landing Pad into Cosmo, Save the Shawarma Place into Black Swan, Hack Sanctuary's
// Computer into Defensive Protocols, Find the Norn Stones into Retrieve Odin's Armor, Open the Dungeons into Jormungand. The
// chapter setups that put them into play: MadTitanCampaignGame.
internal static class MadTitanCampaign
{
    public const string Id = "mad-titans-shadow";
    public const string LandingPad = "21180a", Cosmo = "21180b", SecurityBreach = "21181", ShawarmaPlace = "21182a", BlackSwan = "21182b", Shawarma = "21183",
        HackComputer = "21184a", DefensiveProtocols = "21184b", SystemShock = "21185", NornStones = "21186a", OdinsArmor = "21186b", NornStone = "21187a",
        NornStoneUsed = "21187b", SummonedBack = "21188", OpenTheDungeons = "21189a", Jormungand = "21189b", OdinKing = "21139b";
    public static readonly string[] Captives = ["21190", "21191", "21192", "21193"];
    // A card the scenario did not shuffle in (a flipped side, a campaign pool card): created out of play, then placed.
    public static string Create(GameState s, string code, string owner = "encounter")
    {
        var id = NextId(s); s.Cards[id] = new(id, code, owner, Zone.Removed); s.Zones[Zone.Removed].Add(id); return id;
    }
    // A campaign ally put into play under a player's control (Cosmo, Odin, the Asgardian captives). One matching a unique
    // card in play is removed from the game instead (FFG ruling 140: the basic Cosmo ally in play).
    public static void PutAllyIntoPlay(GameEngine e, GameState s, string id, int player)
    {
        var controller = s.Players[player];
        s.Cards[id].AttachedTo = null;
        if (AsPlayer(s, player, () => e.MatchesUniqueInPlay(s, id)))
        { Move(s, id, Zone.Removed); Emit(s, "Unique", e.Definition(s, id).Name + " cannot enter play and is removed from the game.", id); return; }
        AsPlayer(s, player, () => Move(s, id, Zone.Allies));
        ZoneList(s, s.Cards[id]).Remove(id); s.Cards[id] = s.Cards[id] with { ControllerId = controller.Id == s.Cards[id].OwnerId ? null : controller.Id, AssignedTo = null }; ZoneList(s, s.Cards[id]).Add(id);
        s.Cards[id].Ready = true; s.Cards[id].Damage = 0;
        AsPlayer(s, player, () => e.EntersPlay(s, id));
        Emit(s, "Ally", e.Definition(s, id).Name + " enters play under " + e.DisplayName(s, controller.IdentityId) + "'s control.", id);
    }
    // A player card put into play in the acting player's area (Norn Stone), or added to their hand or deck (System Shock, Shawarma).
    public static string Give(GameEngine e, GameState s, string code, Zone zone)
    {
        var id = Create(s, code, s.Player.Id);
        Move(s, id, zone);
        if (zone == Zone.Upgrades) { s.Cards[id].Ready = true; e.EntersPlay(s, id); }
        return id;
    }
    // Black Swan engages the first player.
    public static void PutBlackSwanIntoPlay(GameEngine e, GameState s, string source, bool setup, string? swan = null)
    {
        swan ??= Create(s, BlackSwan);
        s.Cards[swan].AssignedTo = s.Players[s.FirstPlayer].Id;
        // At setup the hands are not drawn yet: her "discard 1 card" response has nothing to discard.
        if (setup) { Move(s, swan, Zone.Minions); e.EntersPlay(s, swan); Emit(s, "Minion", "Black Swan enters play engaged with the first player.", swan); }
        else GameEngine.AsFirstPlayer(s, source, () => e.PutMinionIntoPlay(s, swan));
    }
}

// A campaign side scheme: When Defeated, its own steps, then it flips over (Effects queued in that order).
internal abstract class FlippingScheme : CardScript
{
    protected abstract string Back { get; }
    protected virtual List<Effect> WhenDefeated(GameEngine e, GameState s, string id) => [];
    protected abstract void Flipped(GameEngine e, GameState s, string id);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [.. WhenDefeated(e, s, id), new(EffectKind.Chosen, id, Detail: "flip")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "flip") { Step(e, s, effect); return; }
        var id = effect.SourceId;
        e.FlipEncounter(s, id, Back);
        Flipped(e, s, id);
    }
    protected virtual void Step(GameEngine e, GameState s, Effect effect) { }
}

// Secure the Landing Pad. Hinder 1 per hero. When Defeated: flip this card over (Cosmo, under the first player's control).
[Card(MadTitanCampaign.LandingPad)]
internal sealed class SecureTheLandingPad : FlippingScheme
{
    protected override string Back => MadTitanCampaign.Cosmo;
    protected override void Flipped(GameEngine e, GameState s, string id) => MadTitanCampaign.PutAllyIntoPlay(e, s, id, s.FirstPlayer);
}
// Cosmo and Odin (King side): the first player controls him; he does not count against the ally limit; when he leaves play
// he is removed from the game. Odin also cannot have encounter cards attached.
[Card(MadTitanCampaign.Cosmo)]
internal class Cosmo : CardScript
{
    public override bool FollowsFirstPlayer => true;
    public override bool IgnoresAllyLimit => true;
    public override bool LeavesPlayRemoved => true;
}
[Card(MadTitanCampaign.OdinKing)]
internal sealed class OdinKing : Cosmo
{
    public override bool RefusesAttachments => true;
}

// Security Breach. Hinder 2 per hero. Victory 2. When Revealed: each player places a random card from their hand facedown
// here. When Defeated: return each facedown card here to its owner's hand (a held card returns as the scheme leaves play).
[Card(MadTitanCampaign.SecurityBreach)]
internal sealed class SecurityBreach : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) =>
        GameEngine.EachPlayer(s, id, () =>
        {
            if (s.Zones[Zone.Hand].Count == 0) return;
            var card = s.Zones[Zone.Hand][e.Rng.Next(s.Random, s.Zones[Zone.Hand].Count)];
            Move(s, card, Zone.Captured); s.Cards[card].AttachedTo = id;
            Emit(s, "Captured", e.DisplayName(s, s.Player.IdentityId) + " places a random card from hand facedown on Security Breach.", id);
        });
}

// Save the Shawarma Place. Hinder 1 per hero. When Defeated: each player shuffles 1 copy of Shawarma into their deck. Flip
// this card over (Black Swan, engaged with the first player).
[Card(MadTitanCampaign.ShawarmaPlace)]
internal sealed class SaveTheShawarmaPlace : FlippingScheme
{
    protected override string Back => MadTitanCampaign.BlackSwan;
    protected override List<Effect> WhenDefeated(GameEngine e, GameState s, string id) => [new(EffectKind.Chosen, id, Detail: "shawarma")];
    protected override void Step(GameEngine e, GameState s, Effect effect) =>
        GameEngine.EachPlayer(s, effect.SourceId, () =>
        {
            MadTitanCampaign.Give(e, s, MadTitanCampaign.Shawarma, Zone.PlayerDeck); Shuffle(s, Zone.PlayerDeck, e.Rng);
            Emit(s, "Shuffle", e.DisplayName(s, s.Player.IdentityId) + " shuffles Shawarma into their deck.", effect.SourceId);
        });
    protected override void Flipped(GameEngine e, GameState s, string id) => MadTitanCampaign.PutBlackSwanIntoPlay(e, s, id, setup: false, swan: id);
}
// Black Swan. Toughness. Victory 2. Black Swan engages the first player. Forced Response: after Black Swan engages you,
// discard 1 card from your hand.
[Card(MadTitanCampaign.BlackSwan)]
internal sealed class BlackSwan : CardScript
{
    public override bool EngagesFirstPlayer => true;
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => s.Cards[id].AssignedTo = s.Players[s.FirstPlayer].Id;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && GameEngine.EngagedWithYou(s, id) && s.Zones[Zone.Hand].Any(c => e.Discardable(s, c)))
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "discard")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var hand = s.Zones[Zone.Hand].Where(c => e.Discardable(s, c)).ToList();
        if (hand.Count > 0)
            e.Pause(s, effect.SourceId, "Black Swan engages you: discard 1 card from your hand.", hand.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, effect.SourceId, c) })).ToList());
    }
}

// Hack Sanctuary's Computer. Hinder 1 per hero. When Defeated: each player searches their deck and discard pile for 1 card,
// adds it to their hand, and shuffles their deck. Flip this card over (Defensive Protocols).
[Card(MadTitanCampaign.HackComputer)]
internal sealed class HackSanctuarysComputer : FlippingScheme
{
    protected override string Back => MadTitanCampaign.DefensiveProtocols;
    protected override List<Effect> WhenDefeated(GameEngine e, GameState s, string id) => GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "search")]);
    protected override void Step(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "search")
        {
            var cards = s.Zones[Zone.PlayerDeck].Select(c => (Card: c, From: "deck")).Concat(s.Zones[Zone.PlayerDiscard].Select(c => (Card: c, From: "discard pile")))
                .DistinctBy(x => (s.Cards[x.Card].DefinitionId, x.From)).OrderBy(x => e.Definition(s, x.Card).Name, StringComparer.Ordinal).ToList();
            if (cards.Count == 0) return;
            e.Pause(s, id, "Hack Sanctuary's Computer: add 1 card from your deck or discard pile to your hand.",
                cards.Select(x => (x.Card, e.Definition(s, x.Card).Name + " (" + x.From + ")", new List<Effect> { new(EffectKind.Chosen, id, x.Card, Detail: "take") })).ToList());
            return;
        }
        if (effect.Detail == "take" && s.Cards[effect.TargetId!].Zone is Zone.PlayerDeck or Zone.PlayerDiscard)
        {
            Move(s, effect.TargetId!, Zone.Hand); Shuffle(s, Zone.PlayerDeck, e.Rng);
            Emit(s, "Search", e.DisplayName(s, s.Player.IdentityId) + " adds " + e.Definition(s, effect.TargetId!).Name + " to their hand and shuffles their deck.", id);
        }
    }
    protected override void Flipped(GameEngine e, GameState s, string id) => e.PutSideSchemeIntoPlay(s, id);
}
// Defensive Protocols. Hinder 2 per hero. Victory 2. Forced Interrupt: when the player phase ends, place 1 crash counter
// here. If there are 2 crash counters here, each player adds 1 copy of the System Shock obligation card to their hand.
// Remove this card from the game.
[Card(MadTitanCampaign.DefensiveProtocols)]
internal sealed class DefensiveProtocols : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.PlayerTurnEnded || ev.Amount != 1 || !s.Zones[Zone.SideSchemes].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            var crash = s.Cards[id].Counters["crash"] = s.Cards[id].Counters.GetValueOrDefault("crash") + 1;
            Emit(s, "Counter", $"Defensive Protocols: {crash} crash counter(s).", id);
            if (crash < 2) return;
            GameEngine.EachPlayer(s, id, () => { MadTitanCampaign.Give(e, s, MadTitanCampaign.SystemShock, Zone.Hand); Emit(s, "Obligation", e.DisplayName(s, s.Player.IdentityId) + " adds System Shock to their hand.", id); });
            e.Discard(s, id); Move(s, id, Zone.Removed); Emit(s, "Remove", "Defensive Protocols is removed from the game.", id);
        });
    }
}
// System Shock (obligation). You cannot choose to discard this card from your hand. While this card is in your hand, it
// gains: "Alter-Ego Action: Spend a [mental] resource → remove this card from the game." The action is taken by playing it:
// 1 resource, mental (or wild).
[Card(MadTitanCampaign.SystemShock)]
internal sealed class SystemShock : CardScript
{
    public override bool HeldInHand => true;
    public override bool PlayedAsAction => true;
    public override bool CanSpendFromHand(GameState s) => false;
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo;
    public override int OwnCostModifier(GameEngine e, GameState s, string id) => 1;
    public override string? SpendOnlySymbol => "Mental";
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        Move(s, id, Zone.Removed); Emit(s, "Remove", "System Shock is removed from the game.", id);
    }
}

// Find the Norn Stones. Threat cannot be removed from this scheme unless Hela has the Wounded trait. When Defeated: each
// player puts a copy of the Norn Stone upgrade into play under their control on its setup side. Flip this card over
// (Retrieve Odin's Armor).
[Card(MadTitanCampaign.NornStones)]
internal sealed class FindTheNornStones : FlippingScheme
{
    protected override string Back => MadTitanCampaign.OdinsArmor;
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) => !e.Definition(s, s.Villain.CardId).Traits.Contains("Wounded");
    protected override List<Effect> WhenDefeated(GameEngine e, GameState s, string id) => [new(EffectKind.Chosen, id, Detail: "norn")];
    protected override void Step(GameEngine e, GameState s, Effect effect) =>
        GameEngine.EachPlayer(s, effect.SourceId, () => { var stone = MadTitanCampaign.Give(e, s, MadTitanCampaign.NornStone, Zone.Upgrades); Emit(s, "Upgrade", e.DisplayName(s, s.Player.IdentityId) + " puts a Norn Stone into play.", stone); });
    protected override void Flipped(GameEngine e, GameState s, string id) => e.PutSideSchemeIntoPlay(s, id);
}
// Retrieve Odin's Armor. Hinder 2 per hero. Victory 1. Threat cannot be removed from this scheme unless the first player
// controls Odin. When Defeated: heal all damage from Odin and flip him to his King side.
[Card(MadTitanCampaign.OdinsArmor)]
internal sealed class RetrieveOdinsArmor : CardScript
{
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) =>
        HelaScenario.OdinCard(s) is not { } odin || s.Cards[odin].Zone != Zone.Allies || (s.Cards[odin].ControllerId ?? s.Cards[odin].OwnerId) != s.Players[s.FirstPlayer].Id;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.SchemeDefeated || ev.TargetId != id) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            if (HelaScenario.OdinCard(s) is not { } odin || s.Cards[odin].Zone != Zone.Allies) return;
            s.Cards[odin].Damage = 0;
            e.FlipEncounter(s, odin, MadTitanCampaign.OdinKing);
            Emit(s, "Flip", "Odin is healed and flips to his King side.", odin);
        });
    }
}
// Norn Stone. Permanent. Setup. Your hero gets +1 THW, +1 ATK and +1 DEF. Hero Action: ready your hero. Flip this card over.
// Its other side: the same bonus; Alter-Ego Action: exhaust Norn Stone to heal 1 damage from your identity.
internal abstract class NornStoneBase : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat is Stat.Thwart or Stat.Attack or Stat.Defense && s.Zones[Zone.Upgrades].Contains(source) && s.Players.FirstOrDefault(p => p.Id == (s.Cards[source].ControllerId ?? s.Cards[source].OwnerId)) is { Form: Form.Hero } owner && owner.IdentityId == target ? 1 : 0;
}
[Card(MadTitanCampaign.NornStone)]
internal sealed class NornStone : NornStoneBase
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && !s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Ready(s, s.Player.IdentityId); Emit(s, "Ready", "Norn Stone readies " + e.DisplayName(s, s.Player.IdentityId) + ".", id);
        e.FlipEncounter(s, id, MadTitanCampaign.NornStoneUsed);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Ready your hero, then flip Norn Stone";
}
[Card(MadTitanCampaign.NornStoneUsed)]
internal sealed class NornStoneUsed : NornStoneBase
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Upgrades].Contains(id) && Controls(s, id) && s.Cards[id].Ready && s.Player.Health < s.Player.MaxHealth;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.Heal(s, s.Player.IdentityId, 1); Emit(s, "Ability", "Norn Stone heals 1 damage.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Heal 1 damage from your identity";
}

// Summoned Back. Peril. Surge. When Revealed: search the encounter deck, discard pile, and set-aside area for your nemesis
// minion and put it into play engaged with you. Shuffle the encounter deck.
[Card(MadTitanCampaign.SummonedBack)]
internal sealed class SummonedBack : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var nemesis = e.Identity(s).NemesisSet;
        var minion = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile is null).Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.SetAside])
            .FirstOrDefault(c => e.Definition(s, c).SetCode == nemesis && e.Definition(s, c).Type == "minion" && !e.MatchesUniqueInPlay(s, c));
        if (minion is not null) e.PutMinionIntoPlay(s, minion);
        else Emit(s, "Search", "Summoned Back finds no nemesis minion.", id);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}

// Open the Dungeons. When Defeated: each player chooses 1 Captive ally from the campaign set and puts it into play under
// their control. Flip this card over (Jormungand, attached to Loki).
[Card(MadTitanCampaign.OpenTheDungeons)]
internal sealed class OpenTheDungeons : FlippingScheme
{
    protected override string Back => MadTitanCampaign.Jormungand;
    protected override List<Effect> WhenDefeated(GameEngine e, GameState s, string id) => GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "captive")]);
    protected override void Step(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "captive")
        {
            var captives = s.Zones[Zone.SetAside].Where(c => MadTitanCampaign.Captives.Contains(s.Cards[c].DefinitionId)).ToList();
            if (captives.Count > 0)
                e.Pause(s, id, "Open the Dungeons: choose a Captive ally to put into play under your control.",
                    captives.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "free") })).ToList());
            return;
        }
        // A campaign card a player gains is treated as part of their deck for the scenario (FFG ruling 9).
        if (effect.Detail == "free" && s.Zones[Zone.SetAside].Contains(effect.TargetId!))
        {
            s.Cards[effect.TargetId!] = s.Cards[effect.TargetId!] with { OwnerId = s.Player.Id };
            MadTitanCampaign.PutAllyIntoPlay(e, s, effect.TargetId!, s.CurrentPlayer);
        }
    }
    protected override void Flipped(GameEngine e, GameState s, string id) => e.AttachEncounterCard(s, id, s.Villain.CardId);
}
// Jormungand. Attach to Loki. Loki gets +4 hit points per hero. Forced Interrupt: when Loki is defeated, remove this card
// from the game (LokiVillain).
[Card(MadTitanCampaign.Jormungand)]
internal sealed class Jormungand : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? 4 * s.Players.Count(p => !p.Eliminated) : 0;
}

// The Asgardian captives (Captive allies of the campaign set). Lady Sif: Action: spend a [physical] resource → ready Lady Sif.
[Card("21190")]
internal sealed class LadySif : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Allies].Contains(id) && Controls(s, id) && !s.Cards[id].Ready && e.CanPayPhysical(s);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override string? AbilityRequiredSymbol => "Physical";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Zones[Zone.Allies].Contains(id) && !s.Cards[id].Ready;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) { Ready(s, id); Emit(s, "Ready", "Lady Sif readies.", id); }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Spend a [physical] resource → ready Lady Sif";
}
// Fandral: when he uses his basic THW, ignore any crisis icons in play.
[Card("21191")]
internal sealed class Fandral : CardScript
{
    public override bool IgnoresCrisis => true;
}
// Hogun: his attacks gain piercing.
[Card("21192")]
internal sealed class Hogun : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => source == target && keyword == Keyword.Piercing ? 1 : 0;
}
