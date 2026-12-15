using MarvelChampions.Local.Engine.Content.GreenGoblin;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.GalaxysMostWanted;

// Scenario #5 of The Galaxy's Most Wanted, Ronan the Accuser (docs/rules/galaxys-most-wanted-rules.md). The Power Stone starts
// on the first player; Ronan wants it back.
// Toughness. Forced Interrupt: when Ronan the Accuser activates against you, give him 1 additional boost card if you control
// the Power Stone.
internal class RonanVillain : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId != id || ev.Kind is not (EventKind.AttackInitiated or EventKind.SchemeInitiated) || !PowerStone.HeldBy(s, s.Player.IdentityId)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => { if (s.Activation is { } a && a.EnemyId == id) { e.GiveBoostCard(s, a); Emit(s, "Boost", "Ronan: 1 additional boost card (you control the Power Stone).", id); } });
    }
}
[Card("16103")] internal sealed class RonanI : RonanVillain;
// When Revealed (II): search the encounter deck and discard pile for Cut the Power and reveal it. (III): Superior Tactics.
[Card("16104")]
internal sealed class RonanII : RonanVillain
{
    public override void OnStageEntered(GameEngine e, GameState s, string id) => e.SearchAndReveal(s, d => d.Id == CutThePower.Code, discardPile: true);
}
[Card("16105")]
internal sealed class RonanIII : RonanVillain
{
    public override void OnStageEntered(GameEngine e, GameState s, string id) => e.SearchAndReveal(s, d => d.Id == SuperiorTactics.Code, discardPile: true);
}
// Interception Imminent 1A. Setup: put the Kree Command Ship and the Milano into play; attach the Universal Weapon to Ronan
// and the Power Stone to the first player.
[Card("16106a")]
internal sealed class InterceptionImminentSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == KreeCommandShip.Code) is { } ship) e.PutEnvironmentIntoPlay(s, ship);
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == Milano.Code) is { } milano) e.PutEncounterSupportIntoPlay(s, milano);
        if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == UniversalWeapon.Code) is { } weapon) e.AttachEncounterCard(s, weapon, s.Villain.CardId);
        PowerStone.AttachTo(e, s, s.Players[s.FirstPlayer].IdentityId);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Interception Imminent 1B and Pincer Maneuver (hinder 2 per player, 2 acceleration): First Player Action: exhaust the Milano
// → remove 3 threat from this scheme.
[Card("16106b", "16112")] internal sealed class RonanMilanoScheme : MilanoThwart;
// "Take What Is Mine" 2A. When Revealed: attach the Power Stone to Ronan; if it is already, give him 1 facedown boost card.
[Card("16107a")]
internal sealed class TakeWhatIsMineReveal : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        if (PowerStone.HeldBy(s, s.Villain.CardId)) e.GiveFacedownBoost(s); else PowerStone.AttachTo(e, s, s.Villain.CardId);
    }
}
// "Take What Is Mine" 2B. While the Power Stone is attached to Ronan, threat cannot be removed from this scheme.
[Card("16107b")]
internal sealed class TakeWhatIsMine : CardScript
{
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) => PowerStone.HeldBy(s, s.Villain.CardId);
}
// Hazard. First Player Interrupt: when a treachery card is revealed from the encounter deck, exhaust the Milano and spend 1
// resource of any type → cancel that card's "When Revealed" effects (its surge stays).
[Card(Code)]
internal sealed class KreeCommandShip : CardScript
{
    public const string Code = "16108";
    public override bool FirstPlayerWindowAbility => true;
    public override int WindowAbilityCost => 1;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.Treachery && Milano.FirstPlayerActs(s) && Milano.Ready(s) && s.Zones[Zone.Environments].Contains(id) && e.CanAfford(s, id, 1);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Milano.Exhaust(s, id); w.Cancelled = true;
        Emit(s, "Cancel", "Kree Command Ship cancels " + e.Definition(s, w.SourceId).Name + "'s When Revealed effects.", id);
        return false;
    }
    public override CardPresentation Presentation => new(OfferDescription: "Exhaust the Milano and spend 1 resource: cancel the treachery's When Revealed effects.");
}
// Attach to Ronan the Accuser. Ronan gains stalwart. Hero Action: take 2 damage and deal yourself 1 facedown encounter card →
// shuffle Universal Weapon into the encounter deck. Boost: attach Universal Weapon to Ronan.
[Card(Code)]
internal sealed class UniversalWeapon : CardScript
{
    public const string Code = "16109";
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => [s.Villain.CardId];
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Stalwart && s.Zones[Zone.Attachments].Contains(source) && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
        e.DealEncounter(s);
        s.Cards[id].AttachedTo = null; Move(s, id, Zone.EncounterDeck); Shuffle(s, Zone.EncounterDeck, e.Rng);
        Emit(s, "Shuffle", "Universal Weapon is shuffled into the encounter deck.", id);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.AttachEncounterCard(s, id, s.Villain.CardId);
}
// Surge. Attach to Ronan. Uses (1 fury counter, plus 1 per player). Forced Interrupt: when Ronan attacks you, that attack gains
// overkill and piercing; at the end of that attack, remove 1 fury counter (the last gone, it is discarded: RR Uses).
[Card("16110")]
internal sealed class Fanaticism : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => [s.Villain.CardId];
    public override void InitializeInPlay(GameEngine e, GameState s, string id) => s.Cards[id].Counters["fury"] = 1 + GameEngine.PlayerCount(s);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackInitiated || ev.SourceId != s.Cards[id].AttachedTo || ev.AtAlly || !s.Zones[Zone.Attachments].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            if (s.Activation is not { } a) return;
            a.Overkill = a.Piercing = true; a.Then.Add(new Effect(EffectKind.Chosen, id, Detail: "fury"));
            Emit(s, "Fanaticism", "Fanaticism: the attack gains overkill and piercing.", id);
        });
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId; if (!s.Zones[Zone.Attachments].Contains(id)) return;
        var left = s.Cards[id].Counters["fury"] = s.Cards[id].Counters.GetValueOrDefault("fury") - 1;
        if (left <= 0) e.Discard(s, id);
    }
}
// Crisis. Boost: choose to either exhaust the Milano or place 2 threat on the main scheme.
[Card(Code)]
internal sealed class CutThePower : CardScript
{
    public const string Code = "16111";
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var threat = new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2);
        if (!Milano.Ready(s)) { e.Prepend(s, threat); return; }
        e.Pause(s, id, "Cut the Power: exhaust the Milano or place 2 threat on the main scheme.",
            [("milano", "Exhaust the Milano", [new(EffectKind.Chosen, id, Detail: "milano")]), ("threat", "Place 2 threat on the main scheme", [threat])]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Milano.Exhaust(s, effect.SourceId);
}
// The Power Stone cannot be unattached from Ronan the Accuser. When Revealed: attach the Power Stone to Ronan; if it is
// already attached to him, place 1 per player threat here.
[Card(Code)]
internal sealed class SuperiorTactics : CardScript
{
    public const string Code = "16113";
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        if (PowerStone.HeldBy(s, s.Villain.CardId)) s.Cards[id].Counters["threat"] += GameEngine.PlayerCount(s);
        else PowerStone.AttachTo(e, s, s.Villain.CardId);
    }
}
// When Revealed: Ronan attacks the player who controls the Power Stone (even in alter-ego form); if no attack was made, this
// card gains surge. Boost: attach the Power Stone to Ronan.
[Card("16114")]
internal sealed class SingleMindedFury : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var holder = Enumerable.Range(0, s.Players.Count).Cast<int?>().FirstOrDefault(p => !s.Players[p!.Value].Eliminated && PowerStone.HeldBy(s, s.Players[p.Value].IdentityId));
        if (holder is not { } player) { e.Surge(s, id); return; }
        GameEngine.AsPlayerFor(s, player, id, () => e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack")));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => PowerStone.AttachTo(e, s, s.Villain.CardId);
}
// Surge. When Revealed: give Ronan a tough status card; if he already has one, take 1 damage.
[Card("16115")]
internal sealed class KreePhysiology : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var status = e.EnemyStatus(s, s.Villain.CardId);
        if (status.Tough > 0) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1));
        else { status.Tough = 1; Emit(s, "Status", "Kree Physiology: Ronan is tough.", id); }
    }
}
// When Revealed (Alter-Ego): Ronan schemes with +1 SCH. (Hero): Ronan attacks you with +1 ATK. Boost: give the villain 1
// additional boost card for this activation.
[Card("16116")]
internal sealed class YouStandAccused : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, 1, Detail: s.Player.Form == Form.Hero ? "attack" : "scheme"));
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (GameEngine.IsVillain(s, a.EnemyId)) e.GiveBoostCard(s, a); }
}

// The Kree Militants modular set.
// Attach to the enemy with the highest ATK. Reduce the amount of damage attached character takes from each attack by 1. Hero
// Action: spend 3 resources of the same type → discard this card.
[Card("16131")]
internal sealed class KreeCombatArmor : ArtifactOnEnemy
{
    protected override Stat Compared => Stat.Attack; protected override bool Highest => true;
    protected override string Symbols => "Same";
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && e.CanPaySame(s, 3);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 3;
    public override int AttackDamageReduction(GameEngine e, GameState s, string id, string target) => s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == target ? 1 : 0;
}
// Patrol. Boost: if this is an attack, this attack gains piercing.
[Card("16132")]
internal sealed class KreeCommando : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (a.Attack) a.Piercing = true; }
}
// Guard. Stalwart. Boost: if this activation is an attack, this card gets +3 boost icons for this activation.
[Card("16133")]
internal sealed class KreeLieutenant : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (a.Attack) BoostBonus.Add(s, id, a, 3); }
}
// Quickstrike. Boost: if this activation is an attack, this attack gains overkill.
[Card("16134")]
internal sealed class KreePrivate : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (a.Attack) a.Overkill = true; }
}
