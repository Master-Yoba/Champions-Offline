using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

// Game events and triggered abilities (docs/architecture.md, "Events and triggered abilities").
public enum EventKind { ObligationDiscarded, AttackInitiated, DamageWouldBeDealt, EnemyDefeated, CardEnteredPlay, RoundEnded, AttackResolved, EnemyAttacked, EnemySchemed, EnemyDamaged, EnemyWouldBeDefeated, SchemeInitiated, SchemeDefeated, PlayerTurnBegan, ThreatPlaced, AllyDefeated, PlayerTurnEnded, FormChanged, Recovered, BasicPowerUsed, AllyThwarted, VillainPhaseBegan, ExcessDamageDealt, ConsequentialDamage, PlayerDeckReset, AbilityResolved, EnemyDealtDamage, VillainStageDefeated, AllyLeftPlay, CardPlayed, CharacterDefending, ThreatCleared, IdentityDamaged, ResourcesGenerated, ToughDiscarded, GuardIgnored, PatrolIgnored, CrisisIgnored, HeroDefended, PlayerPhaseBegan, Recovering, MainSchemeWouldComplete, DeckDiscard, AllyDamaged, FrostbiteAttached, EnemyWouldActivate, DeckSearchResolved, TreacheryRevealed, EncounterDealt, DiscardedFromPlay, MinionDiscardedFromPlay }

// Rules Reference p. 5, Simultaneous Timing Priority, in order. Constant abilities and
// lasting effects are applied through Value() and never appear here; status cards
// (stunned, confused, tough) are core rules that the engine applies before collecting
// card triggers.
public enum AbilityType { ForcedInterrupt, Interrupt, ForcedResponse, Response }

// AttackResolved: SourceId attacked TargetId; Amount 1 if the target was defeated; ByIdentity for hero attacks.
// AllyDefeated: ally SourceId was defeated and is in its owner's discard pile.
// AllyThwarted: ally SourceId thwarted scheme TargetId (its threat removal and consequence queued first).
// AllyLeftPlay: ally SourceId left play (defeated, discarded or returned to hand), now out of play (Web of Life and Destiny).
// ResourcesGenerated: the player acting generated Amount resources paying a cost (SourceId: their identity).
// IdentityDamaged: identity SourceId took Amount damage and was not defeated (Spider-Ham's Spider-Nonsense).
// CardPlayed: the player acting played card SourceId, after it resolved or entered play (Sky-Destroyer).
// CharacterDefending: ally TargetId was declared the defender against enemy SourceId's attack, before its damage (Spider-UK).
// EnemyAttacked: enemy SourceId finished attacking; TargetId the character it damaged (or attacked); Amount 1 if it dealt damage.
// FrostbiteAttached: a set-aside copy was attached to TargetId; SourceId the card that caused the attachment (Iceman's
// "Freeze!" for his interrupt, the event card or the attachment itself for the others), so the recipient's obligations and
// Iceman's Cryokinetic Perception can answer the attachment (C20.1).
// EnemyWouldActivate: queued before the "would activate" window; a forced interrupt that replaces it (Frozen Solid) stops
// the activation before anything else can answer it (RR: forced interrupts first).
// AtAlly (AttackInitiated, EnemyAttacked): a card directed the attack at an ally (Clash of the Titans),
// so the enemy did not attack "you", even though a defending ally also becomes the target.
// Undefended (EnemyAttacked): no character defended the attack (Hydra Flame-Soldier).
// Attack (DamageWouldBeDealt, EnemyDamaged): the damage is dealt by a player's attack (Photographic Reflexes, the Power Stone).
// Dealt (EnemyDamaged): the damage dealt before the target's reductions, which it then took less of (Power Stone: "deals").
// Against (EnemyDamaged): the damage came from an attack against that enemy, not overkill rolling onto it (Venom's Vengeance:
// "attacks and damages Venom"; RR Overkill).
// EnemyDealtDamage: SourceId dealt TargetId (an enemy) Amount damage, as dealt, whatever it took (Attack: from an attack).
// ExcessDamageDealt: SourceId dealt TargetId Amount damage beyond its remaining hit points, counted before tough and
// reductions (FFG rulings June 2023, January 2026).
internal sealed record GameEvent(EventKind Kind, string? SourceId = null, string? TargetId = null, int Amount = 0, bool ByIdentity = false, bool AtAlly = false, bool Undefended = false, bool Attack = false, int Dealt = 0, bool Against = false, string? Defender = null, List<string>? Discarded = null, bool FromAlterEgo = false);

// A triggered ability collected for one event.
// - Resolve: immediate resolution for forced abilities that need no player input.
// - Effects: serializable continuations queued for resolution (may pause for choices).
// - Offer: an optional ability offered as a yes/pass decision before its Effects run.
// - Notices: acknowledgments queued after every collected ability's effects.
// - Replaces: the triggering event does not happen ("instead").
// - BeforeStatusCards: an observed live ordering that precedes status cards (D032 hook).
// - ReplaceIf: a forced interrupt that resolves, then replaces the event only when it returns
//   true (Loki: "if that card is a treachery, heal all damage from Loki instead").
internal sealed record Trigger(string SourceId, AbilityType Type, Action? Resolve = null, List<Effect>? Effects = null,
    (string Prompt, string Value, string Label)? Offer = null, List<Effect>? Notices = null, bool Replaces = false, bool BeforeStatusCards = false,
    OfferedAbility? Presentation = null, Func<bool>? ReplaceIf = null, string? PlayerId = null);

public sealed partial class GameEngine
{
    // Cards whose abilities can trigger: the identity and every card in play.
    private IEnumerable<string> TriggerSources(GameState s) => OwnSources(s).Concat(SharedSources(s));
    // The player acting now's identity and play area, and the shared play area.
    private static IEnumerable<string> OwnSources(GameState s) => s.Zones[Zone.Identity].Where(id => !HeroTriggersBlocked(s, id)).Concat(s.Zones[Zone.Allies]).Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]);
    // "You cannot resolve triggered abilities in your hero's printed text box" (Induced Panic, on the identity): its hero face
    // offers no interrupt, response or action; its constant abilities stay.
    internal static bool HeroTriggersBlocked(GameState s, string id) =>
        s.Players.Any(p => p.IdentityId == id && p.Form == Form.Hero) && s.Zones[Zone.Attachments].Any(a => s.Cards[a].AttachedTo == id && CardRegistry.For(s.Cards[a].DefinitionId).BlocksHeroTriggeredAbilities);
    private static IEnumerable<string> SharedSources(GameState s) =>
        s.Zones[Zone.Environments].Concat(s.Zones[Zone.MainScheme]).Concat(s.Zones[Zone.Attachments]).Concat(s.Zones[Zone.Minions]).Concat(s.Zones[Zone.SideSchemes]).Concat(s.Zones[Zone.Villain]);
    // Every player's identity and play area, then the shared play area.
    internal IEnumerable<string> AllTriggerSources(GameState s) =>
        OwnSources(s).Concat(OtherPlayers(s).SelectMany(p => AsPlayer(s, p, () => OwnSources(s).ToList()))).Concat(SharedSources(s));

    // Collect in rules priority order; ties keep play-area order (LINQ OrderBy is stable). In local multiplayer (M1.3)
    // the other players' cards trigger too, each read and resolved as its own player; "your turn" events are the
    // player acting now's only.
    internal List<Trigger> CollectTriggers(GameState s, GameEvent ev)
    {
        var triggers = TriggerSources(s).ToArray().SelectMany(id => Script(s, id).Triggers(this, s, id, ev)).ToList();
        if (ev.Kind == EventKind.PlayerTurnEnded)
            foreach (var card in s.Zones[Zone.Hand].Where(c => Script(s,c).TriggersFromHandAtTurnEnd))
                triggers.AddRange(Script(s,card).Triggers(this,s,card,ev));
        if(ev.Kind==EventKind.PlayerTurnEnded && ev.Amount==1)
            foreach(var l in s.LastingEffects.Where(l=>l.CardType=="return-ally" && l.TargetId!=null && s.Cards[l.TargetId].Zone==Zone.Allies))
                triggers.Add(new(l.SourceId,AbilityType.ForcedResponse,Effects:AsCharacterPlayer(s,l.TargetId!,new Effect(EffectKind.Chosen,l.SourceId,l.TargetId,Detail:"return"))));
        if(ev.Kind==EventKind.AttackResolved && ev.SourceId is {} attack && s.Zones[Zone.Resolving].Contains(attack))
            triggers.AddRange(Script(s,attack).Triggers(this,s,attack,ev));
        if (ev.Kind is not (EventKind.PlayerTurnBegan or EventKind.PlayerTurnEnded))
            foreach (var p in OtherPlayers(s).ToList())
                triggers.AddRange(AsOtherPlayer(s, p, () => OwnSources(s).ToArray().SelectMany(id => Script(s, id).Triggers(this, s, id, ev)).ToList())
                    // RR Peril: other players' optional abilities cannot be triggered; their forced abilities still resolve.
                    .Where(t => !PerilActive(s) || t.Type is AbilityType.ForcedInterrupt or AbilityType.ForcedResponse).Select(t => ForPlayer(s, p, t)));
        // The end of the round or of the player phase reaches every game area (M1.5): each other area's encounter cards,
        // and at the end of the round each player's own cards there.
        if (s.Areas is not null && (ev.Kind == EventKind.RoundEnded || ev.Kind == EventKind.PlayerTurnEnded && ev.Amount == 1))
            foreach (var group in PlayerOrder(s).Where(p => p.Area != s.Player.Area).GroupBy(p => p.Area).ToList())
            {
                var first = s.Players.IndexOf(group.First());
                triggers.AddRange(AsOtherPlayer(s, first, () => SharedSources(s).ToArray().SelectMany(id => Script(s, id).Triggers(this, s, id, ev)).ToList()).Select(t => ForPlayer(s, first, t)));
                if (ev.Kind == EventKind.RoundEnded)
                    foreach (var p in group.Select(x => s.Players.IndexOf(x)).ToList())
                        triggers.AddRange(AsOtherPlayer(s, p, () => OwnSources(s).ToArray().SelectMany(id => Script(s, id).Triggers(this, s, id, ev)).ToList()).Select(t => ForPlayer(s, p, t)));
            }
        return triggers.OrderBy(t => t.Type).ToList();
    }
    // Another player's ability: it resolves as that player, then play returns to the player acting now.
    private static Trigger ForPlayer(GameState s, int player, Trigger t)
    {

        List<Effect>? effects = t.Effects is { Count: > 0 } list ? [AsPerspective(player, t.SourceId), .. list, EndPerspective(t.SourceId)] : t.Effects;
        return t with
        {
            Resolve = t.Resolve is { } resolve ? () => AsPlayer(s, player, resolve) : null,
            ReplaceIf = t.ReplaceIf is { } replaceIf ? () => AsPlayer(s, player, replaceIf) : null,
            Effects = effects,
            PlayerId = s.Players[player].Id,
        };
    }
    internal static Effect AsPerspective(int player, string source) => new(EffectKind.SetPlayer, source, Amount: player, Detail: "perspective");
    internal static Effect EndPerspective(string source) => new(EffectKind.SetPlayer, source, Detail: "perspective-end");
    // A switch with nothing to return to (the attacked player after another player defended).
    internal static Effect SetPerspective(int player, string source) => new(EffectKind.SetPlayer, source, Amount: player, Detail: "perspective-set");

    // Resolve the first replacing forced interrupt, if any. Returns true when the event was replaced.
    private static bool ResolveReplacement(IEnumerable<Trigger> triggers)
    {
        foreach (var conditional in triggers.Where(t => t.Type == AbilityType.ForcedInterrupt && t.ReplaceIf is not null))
            if (conditional.ReplaceIf!()) return true;
        var replacement = triggers.FirstOrDefault(t => t.Type == AbilityType.ForcedInterrupt && t.Replaces);
        if (replacement is null) return false;
        replacement.Resolve?.Invoke();
        return true;
    }

    // Queue collected abilities: forced ones resolve or queue their effects in priority order,
    // then notices. Optional offers become one decision (with Pass).
    internal void QueueTriggers(GameState s, IReadOnlyList<Trigger> triggers, bool prepend)
    {
        var effects = new List<Effect>();
        foreach (var t in triggers.Where(t => t.Offer is null))
        {
            t.Resolve?.Invoke();
            // A forced interrupt can end the game. Do not restore pending effects cleared by EndGame.
            if (s.Phase == Phase.GameOver) return;
            effects.AddRange(t.Effects ?? []);
        }
        var optional = triggers.Where(t => t.Offer is not null).ToList();
        // A forced effect can suspend play even when there is just one response.
        bool queueOffers = optional.Count > 1 || optional.Count == 1 && effects.Count > 0;
        if (queueOffers)
        {
            // Do not open the question ahead of this occurrence's forced effects.
            foreach (var group in optional.GroupBy(t => t.Type))
            {
                var offers = group.Select(t => new TriggerOffer(t.SourceId, t.Offer!.Value.Prompt,
                    t.Offer.Value.Value, t.Offer.Value.Label, t.Effects ?? [])
                    {
                        PlayerId = t.PlayerId ?? s.Player.Id,
                        Presentation = t.Presentation,
                        PersonalZone = s.Cards[t.SourceId].Zone is Zone.Identity or Zone.Upgrades or Zone.Supports or Zone.Allies
                            ? s.Cards[t.SourceId].Zone : null
                    }).ToList();
                effects.Add(new(EffectKind.OfferTriggers, offers[0].SourceId, Offers: offers));
            }
        }
        effects.AddRange(triggers.SelectMany(t => t.Notices ?? []));
        if (prepend) s.Queue.InsertRange(0, effects); else s.Queue.AddRange(effects);
        if (!queueOffers && optional.Count == 1) OfferOptional(s, optional);
    }

    private void OfferOptional(GameState s, List<Trigger> offers)
    {
        var t = offers[0]; var (prompt, value, label) = t.Offer!.Value;
        // Another player's optional ability (Skilled Investigator on a team-mate's turn): that player is asked (Q2 LC-86).
        if (t.Effects is [{ Kind: EffectKind.SetPlayer, Detail: "perspective" } asked, ..])
        {
            Prepend(s, asked, new Effect(EffectKind.OfferTriggers, t.SourceId, Detail: "single", Offers: [new TriggerOffer(t.SourceId, prompt, value, label, t.Effects) { Presentation=t.Presentation }]), EndPerspective(t.SourceId));
            return;
        }
        // A forced ability of the same event already waits for the player (Rage of Ultron's acknowledgment before Drax's
        // response): the offer follows it.
        if (s.Acknowledgment is not null || s.Decision is not null)
        {
            Prepend(s, new Effect(EffectKind.OfferTriggers, t.SourceId, Detail: "single", Offers: [new TriggerOffer(t.SourceId, prompt, value, label, t.Effects ?? []) { Presentation=t.Presentation }]));
            return;
        }
        Pause(s, t.SourceId, prompt, [(value, label, t.Effects ?? [])], true, offered: t.Presentation);
    }
}
