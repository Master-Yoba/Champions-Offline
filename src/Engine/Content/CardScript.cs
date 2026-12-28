using System.Reflection;

namespace MarvelChampions.Local.Engine;

// Marks a CardScript class as the behaviour of one or more card codes.
[AttributeUsage(AttributeTargets.Class)]
internal sealed class CardAttribute(params string[] codes) : Attribute
{
    public string[] Codes { get; } = codes;
}

// Per-card behaviour (D031). The engine calls these hooks at fixed rules points;
// the defaults describe a card with no behaviour beyond its printed values.
// Scripts are stateless: all game state lives in GameState.
internal abstract class CardScript
{
    // --- playing the card from hand -------------------------------------------------
    public virtual bool RequiresPlayTarget => false;
    public virtual bool UsesAttackInitiationWindow => false;
    public virtual bool AttackableAttachment => false;
    public virtual bool AllowsAttachedAttack(GameState s,string source,string target)=>true;
    public virtual void TakeAttachmentDamage(GameEngine e,GameState s,string id,int amount) { }
    public virtual bool TakesVillainAttachment(GameEngine e,GameState s,string source,string attachment)=>false;
    public virtual void EncounterDiscardedFromDeck(GameEngine e,GameState s,string source,string card) { }
    public virtual bool CanReplaceDeal(GameState s,string source)=>false;
    public virtual bool CanPreventConsequence(GameEngine e,GameState s,string source,string ally)=>false;
    public virtual bool RevealsEncounterTop => false;
    public virtual bool RevealsDeckTop => false;
    public virtual bool PlaysDeckTop(GameState s) => false;
    public virtual void DeckTopPlayed(GameState s) { }
    public virtual bool PlayedByInterrupt => false;
    public virtual bool PlayFromDiscard => false;
    // A card in play (`holder`) whose attached cards (`Zone.Captured`) may be played as if in hand (Hawkeye's Quiver).
    public virtual bool AttachedAllyEntersExhausted=>false;
    public virtual bool PlaysAttachedCard(GameEngine e, GameState s, string holder, string card) => false;
    // The payment for a card this card holds was cancelled (The Bifrost returns the ally to the deck).
    public virtual void PaymentCancelled(GameEngine e, GameState s, string holder, string card) { }
    // On an identity: a set-aside card of yours it lets you play as if it were in your hand (Valkyrie's Death Perception).
    public virtual bool PlaysSetAsideCard(GameEngine e, GameState s, string identity, string card) => false;
    // Cards held beneath this card (`Zone.Captured`) are faceup (Hawkeye's Quiver, Marked for Death).
    public virtual bool HoldsFaceUp => false;
    public virtual bool ShowsBoostField => false;
    // This card's thwart ignores crisis icons (Cable Arrow): the main scheme stays a target.
    public virtual bool BypassSchemeProtection(GameState s, string id) => false;
    public virtual bool IgnoresCrisis => false;
    // This card's thwart ignores the patrol keyword (Just Passing Through).
    public virtual bool IgnoresPatrol => false;
    // An ally that ignores the guard keyword for its attacks (Wasp, Nadia Van Dyne).
    public virtual bool IgnoresGuard => false;
    public virtual bool DiscardCapturedOnLeave => false;
    public virtual bool CapturesDepartingAlly(GameEngine e, GameState s, string id, string ally) => false;
    public virtual bool KeepCapturedOnLeave => false;
    public virtual bool ResourceFor(GameEngine e,GameState s,string id,string? payingFor)=>true;
    // Resources this card generates from hand when its text counts them (Band Together); null: printed.
    public virtual IEnumerable<string> PaymentExhaustions(GameEngine e, GameState s, string id) => [];
    public virtual Resource[]? DynamicResources(GameEngine e,GameState s,string id)=>null;
    // On an identity face: the identity has just changed to it, before the change is announced (SP//dr: Suit Up! and Return to
    // Base flip the other card).
    public virtual void FaceEntered(GameEngine e, GameState s, string id) { }
    // On a side scheme: an additional cost to thwart it can be paid now (Giant Monster Attack: a [energy] resource); otherwise
    // it is not a target of a thwart. The cost itself is paid as the thwart removes its threat (ThreatThwarted).
    public virtual bool ThwartCostPayable(GameEngine e, GameState s, string id) => true;
    // On an attacking enemy: its attack's damage is divided as evenly as possible among the characters the attacked player
    // controls (Bombshell).
    public virtual bool DividesAttackAmongCharacters => false;
    // On a card in play: a forced prevention of damage your identity would take, after status cards and the identity's own
    // (Forcefield Generator); the amount prevented, its cost paid.
    public virtual int ForcedIdentityDamagePrevention(GameEngine e, GameState s, string id, int amount) => 0;
    // On a card in play: treachery `card` was resolved and is about to be discarded; true when this card took it instead
    // (Spider-Man Noir attaches it facedown).
    public virtual bool TakesResolvedTreachery(GameEngine e, GameState s, string id, string card) => false;
    // An identity's setup ability that must resolve before the opening hand is drawn (Monica Rambeau: her energy forms).
    public virtual void SetupBeforeDraw(GameEngine e,GameState s,string id){}
    public virtual bool CanSpendFromHand(GameState s)=>true;
    // "Does not count toward your hand size" (Connection to the Worldmind), for drawing up to hand size and the discard step.
    public virtual bool CountsTowardHandSize => true;
    // "Double the number of [wild] resources generated while paying for this card" (Lightspeed Flight, Pot Shot): how many
    // resources each generated resource of `symbol` counts as while this card is paid for.
    public virtual int GeneratedResourceFactor(string symbol) => 1;
    // "Can have any number of tough status cards" (Armadillo): each tough status card given adds one.
    public virtual int FriendlyToughLimit => 1;
    public virtual bool SharedAction => false;
    public virtual bool StacksTough => false;
    // "Can be spent for any player" (Everyday Hero, while its owner's identity is a Civilian): another player's payment may
    // use it from its owner's hand. Asked as its owner.
    public virtual bool SpentForAnyPlayer(GameEngine e, GameState s, string id) => false;
    // "When a player card would be placed into a discard pile from play, exhaust [this card] → shuffle that card into its
    // owner's deck instead" (Pinpoint): pays its cost and returns true to replace the discard of `card`.
    public virtual bool ShuffleAttachedMinionOnDiscard => false;
    public virtual bool ReplacesMinionDeparture(GameEngine e,GameState s,string source,string minion)=>false;
    public virtual bool RespondsFromDiscard => false;
    public virtual int DiscardedResourceCount(GameEngine e, GameState s, Resource resource) => resource.Amount;
    public virtual bool OfferEncounterDiscardReplacement(GameEngine e, GameState s, string id, string card) => false;
    public virtual bool ReplacesDiscardFromPlay(GameEngine e, GameState s, string id, string card) => false;
    // On an attachment on your identity: the type each card in your hand's printed resource is treated as (Haywire: Energy).
    public virtual string? HandResourceSymbol(GameEngine e, GameState s, string id) => null;
    // Every resource spent for this card must match this symbol (wild can substitute).
    public virtual string? SpendOnlySymbol=>null;
    // A non-resource cost can open a search or engagement window before the card enters play.
    // The script must resume the paid play after resolving the cost.
    public virtual bool BeginAdditionalCost(GameEngine e, GameState s, string id, List<string> symbols) => false;
    // A card can print a shorter alter-ego name than the matching ally subtitle.
    public virtual string? UniqueAlterEgo => null;
    public virtual bool CanPlayExtra(GameEngine e,GameState s,string id)=>true;
    public virtual int PlayCostModifier(GameEngine e,GameState s,string source,string card)=>0;
    // Card `source` in play changing the cost of `card` played onto `target` (Iron Man).
    public virtual int TargetCostModifier(GameEngine e,GameState s,string source,string card,string target)=>0;
    // The card's own cost change while in hand (Hercules: 1 less per minion engaged with you).
    public virtual int OwnCostModifier(GameEngine e,GameState s,string id)=>0;
    // "Spend X [symbol] resources": the payment stays open past the printed cost, and resources of
    // this symbol (or wild) beyond the cost count as X (Lightning Strike: "Energy").
    public virtual string? SpendXSymbol=>null;
    public virtual bool CanAttack(GameEngine e,GameState s,string id)=>true;
    public virtual bool CanAttackTarget(GameEngine e,GameState s,string id,string target)=>true;
    public virtual bool CanThwartTarget(GameEngine e, GameState s, string id, string target) => true;
    // A main scheme paired with a villain ("Proxima Midnight's Scheme", Tower Defense): that villain schemes on it, and is
    // the active villain while Focused Defense is attached to it.
    public virtual bool PairedWith(GameEngine e,GameState s,string scheme,string villain)=>false;
    // More restricted upgrades you may control (Venom: 1); weapon-only slots (Side Holster).
    public virtual int RestrictedBonus(GameEngine e,GameState s,string id)=>0;
    public virtual int RestrictedWeaponBonus(GameEngine e,GameState s,string id)=>0;
    // An interrupt to this ally attacking (Iron Fist): true when the script queued the attack itself.
    public virtual bool InterceptsAllyAttack(GameEngine e,GameState s,string id,string target)=>false;
    public virtual bool PayAttackCost(GameEngine e,GameState s,string id,string target)=>false;
    // An interrupt to this ally attacking or thwarting with a cost of its own, offered before it exhausts (Machine Man: spend up
    // to 3 resources); true when the script paused for it and resumes the power itself (GameEngine.ResumeAllyPower).
    public virtual bool OffersPowerCost(GameEngine e,GameState s,string id,string target,bool attack)=>false;
    public virtual bool BlocksIdentityThwart=>false;
    public virtual List<string> PlayTargets(GameEngine e, GameState s, string id) => [];
    public virtual CardDefinition? FacedownMinionDefinition => null;
    public virtual bool PreventsThreatRemoval => false;
    public virtual bool IgnoresPlayerSchemeLimit => false;
    public virtual bool AllowsThreatRemovalFrom(GameEngine e, GameState s, string source) => true;
    public virtual bool ThreatRemovalBlocked(GameEngine e,GameState s,string id)=>PreventsThreatRemoval;
    public virtual bool PreventsReadyAndFormChange => false;
    // An attachment on an identity in hero form stopping it from changing to alter-ego form (Targeted for Elimination, while
    // engaged with a SENTINEL minion). Static: read where the form change is checked.
    public virtual bool SharedSupportModifiers=>false;
    public virtual bool BlocksHeroChange=>false;
    public virtual void OnDetached(GameEngine e,GameState s,string id,string host){}
    public virtual bool BlocksAlterEgoChange(GameState s, string id) => false;
    // "Attached character cannot ready" without the form-change half (Restrained).
    public virtual bool PreventsReady => PreventsReadyAndFormChange;
    // An attachment (`id`) stopping another card from readying, by rules or effects ("You cannot ready allies or Persona
    // supports you control": Delusion of Collusion, on the identity).
    public virtual bool BlocksReadying(GameState s, string id, string target) => false;
    // A side scheme in play stopping card effects from readying a character (Unnatural Storm: heroes and allies).
    public virtual bool BlocksReadyByEffects(GameState s, string target) => false;
    // While this side scheme is in play: the printed text box of the given card counts as blank (GameEngine.TextBlanked).
    public virtual bool BlanksAttackTarget => false;
    public virtual bool BlanksHost => false;
    public virtual bool BlanksAttachedIdentity => false;
    public virtual bool BlanksPrintedText(CardDefinition card) => false;
    public virtual int ExtraWhenRevealed => 0;
    public virtual void MainSchemeCompleted(GameEngine e, GameState s, string id) { }
    // On the main scheme: a losing condition of its own, checked as the queue advances (The Grand Collection); the message.
    public virtual int AdditionalAmplify(GameState s,string id)=>0;
    public virtual int? StartingThreat(GameState s,string id)=>null;
    public virtual bool SuppressAmplify(GameState s,string id)=>false;
    public virtual void OnUpgradeAttached(GameEngine e,GameState s,string id,string target){}
    public virtual CardDefinition SchemeDefinition(GameEngine e, GameState s, CardDefinition card) => card;
    public virtual CardDefinition AllyDefinition(CardDefinition card)=>card;
    public virtual bool BlocksActivation(GameState s,string id,string enemy)=>false;
    public virtual bool ReplacesAttackDamage(GameEngine e,GameState s,string id,string target,int amount)=>false;
    public virtual string? LossCondition(GameEngine e, GameState s, string id) => null;
    // On the main scheme: a winning condition of its own ("If there is no threat here, the players win": The Great Escape).
    public virtual string? WinCondition(GameEngine e, GameState s, string id) => null;
    // On the main scheme: "When the last threat is removed from this scheme, advance" (The Missing Milano).
    public virtual void MainSchemeCleared(GameEngine e, GameState s, string id) => e.AdvanceMainSchemeStage(s);
    public virtual bool AdvancesWhenCleared => false;
    public virtual bool RotatingActiveCounter => false;
    // A villain with infinite hit points (Collector A2 and B2): damage is still dealt, but it cannot be defeated by it.
    public virtual bool InfiniteHitPoints => false;
    // A villain whose own ability replaces its defeat (Collector A1: "flip this card instead"); true when it did.
    public virtual bool CountsAsHavingHitPoints(GameState s,string id) => false;
    public virtual string? CounterType => null;
    public virtual bool ReplacesZeroHealth => false;
    public virtual bool ReplacesVillainDefeat(GameEngine e, GameState s, string id) => false;
    // On a game area's main scheme (M1.5): every player in that game area was defeated.
    public virtual void AreaAbandoned(GameEngine e, GameState s, string id) { }
    // On the main scheme: a villain other than the last left play defeated (several villains).
    public virtual void VillainDefeated(GameEngine e, GameState s, string villainKey, bool wasActive) { }
    public virtual bool UsesVillainPhaseStepOne => false;
    public virtual IEnumerable<Effect> EndPlayerPhase(GameEngine e,GameState s,string id) => [];
    public virtual void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id) { }
    public virtual void BeforeEnvironmentEntered(GameEngine e, GameState s, string id, string environment) { }
    public virtual void AfterPhaseThreat(GameEngine e, GameState s, string id) { }
    public virtual int ActivationAttackBonus(GameEngine e, GameState s, string id) => 0;
    public virtual void PlayerSetup(GameEngine e, GameState s, string id) { }
    public virtual void CharacterLeavingOrFlipping(GameEngine e, GameState s, string character) { }
    public virtual void EncounterDeckReset(GameEngine e, GameState s) { }
    public virtual bool BeforeDealing(GameEngine e, GameState s) => false;
    public virtual bool ChooseDamageReplacement(GameEngine e, GameState s, Effect packet) => false;
    public virtual bool RedirectAttackToScheme(GameEngine e, GameState s, string id) => false;
    public virtual int RedirectSchemeThreat(GameEngine e, GameState s, string id, int amount) => 0;
    public virtual bool BeforeHeroAttack(GameEngine e, GameState s, string id, InterruptWindow window) => false;
    public virtual bool SchemesInsteadOfAttacking(GameState s, string id) => false;
    public virtual bool SetAsideOnDiscard(GameEngine e, GameState s, string source, string card) => false;
    public virtual bool PreventsDamage(GameEngine e, GameState s, string id, string source) => false;
    // A card in play (`id`) preventing damage to another card (The Red House: "Red Skull cannot take damage").
    public virtual bool BlocksDamageTo(GameEngine e, GameState s, string id, string target) => false;
    // A card in play (`id`) preventing damage from some sources only (Sanctuary: "Thanos cannot take damage from player cards").
    public virtual bool BlocksDamageFrom(GameEngine e, GameState s, string id, string source, string target) => false;
    // A card in play (`id`) reducing any damage an enemy would take, attack or not (Thanos's Armor: "reduce that amount by 1").
    public virtual int RedirectEnemyDamage(GameEngine e, GameState s, string id, string target, string source, int amount, bool attack) => amount;
    public virtual int ModifyDamageTaken(GameEngine e, GameState s, string id, string source, int amount, bool piercing) => amount;
    public virtual int EnemyDamageReduction(GameEngine e, GameState s, string id, string target) => 0;
    // A card in play increasing any amount of damage an enemy takes ("Increase all damage Venom takes by 1": the Ringing Bell
    // Tower), never an amount of 0.
    public virtual bool TakesFirstTurn => false;
    public virtual int AttackDamageBonusAgainst(GameState s, string source, string target, string attacker) => 0;
    public virtual int AllySideSchemeBonus(GameEngine e, GameState s, string source, string ally) => 0;
    public virtual bool CanControl(GameEngine e, GameState s, string id) => true;
    public virtual int AllyAttackConsequenceReduction(GameState s, string source, string target) => 0;
    public virtual bool RangedAttack(GameState s,string id) => false;
    public virtual bool GrantsOverkillAgainst(GameState s, string source, string target) => false;
    public virtual int EnemyDamageIncrease(GameEngine e, GameState s, string id, string target) => 0;
    public virtual int DamageIncreaseFromCard(GameEngine e, GameState s, string id, string target, string source) => 0;
    // A card in play offering the attacking player to replace damage an attack would deal to `target` ("you may place that
    // many chime counters here instead": the Quiet Bell Tower): the choice's label, or null. Accepted, ReplaceAttackDamage
    // resolves in place of the damage (the target is still attacked: FFG ruling 34).
    public virtual string? AttackDamageOffer(GameEngine e, GameState s, string id, string target) => null;
    public virtual void ReplaceAttackDamage(GameEngine e, GameState s, string id, string target, int amount) { }
    // A card in play preventing damage an enemy's attack would deal to an identity, paying for it itself (the Ringing Bell
    // Tower removes a chime counter for each): the amount prevented.
    public virtual int PreventEnemyAttackDamage(GameEngine e, GameState s, string id, string enemy, int amount) => 0;
    // "Each [[Attack]] event deals 1 additional damage" (Keep Up the Pressure): a constant read when an event deals its
    // damage, through the lasting abilities of cards that left play (LastingAbilitySources).
    public virtual int EventDamageBonus(GameEngine e, GameState s, string id, string source, string target) => 0;
    // A scheme an ally may thwart with ATK instead of THW (The Red House); the choice continues as this
    // scheme's HandleEffect (Chosen, TargetId the ally, Detail "ally-thw" or "ally-atk").
    public virtual bool AllyThwartMayUseAttack(GameEngine e, GameState s, string id, string ally) => false;
    public virtual void InitializeInPlay(GameEngine e, GameState s, string id) { }
    public virtual void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) { }
    // On the identity: the player plays `card` from hand (or as if from hand), before it resolves (Spider-Woman's
    // Superhuman Agility: "When you play an aspect card").
    public virtual void OnCardPlaying(GameEngine e, GameState s, string id, string card) { }

    // --- action abilities on cards in play ---------------------------------------------
    public virtual bool ForcedAction => false;
    public virtual bool CanUseAbility(GameEngine e, GameState s, string id) => false;
    public virtual bool IsValidAbilityTarget(GameEngine e, GameState s, string id, string target) => false;
    // Abilities with a resource cost open a payment instead of exhausting (Tenacity, Ivory Horn);
    // every paid resource must have the required symbol (or be wild). A comma list requires each
    // named symbol once ("Energy,Mental,Physical").
    public virtual int? AbilityResourceCost(GameEngine e, GameState s, string id) => null;
    public virtual string? AbilityRequiredSymbol => null;
    // The required symbol when it depends on the state (Wrist Gauntlets: [physical] in Giant form, [energy] in Tiny).
    public virtual string? AbilityRequiredSymbolFor(GameEngine e, GameState s, string id) => AbilityRequiredSymbol;
    // False for actions without an exhaust cost (Hellcat: "Action: Return Hellcat to your hand").
    public virtual bool AbilityExhausts => true;
    // Where an event goes once it resolves: its discard pile, removed from the game (the market's Grand Strategy) or back
    // to hand (Gamora's Clobber: "if this is the first card you have played this round").
    public virtual Zone EventDestination(GameEngine e, GameState s, string id) => Zone.PlayerDiscard;
    // An interrupt on your identity "when you play a card from your hand" that pays part of its cost (Star-Lord's "What
    // could go wrong?"): the discount it can give `card` now (0: none), offered before the payment. Used, the identity's
    // HandleEffect gets an EffectKind.Chosen with Detail "play-discount" (TargetId: the card) to pay the ability's cost.
    public virtual int PlayDiscountOffer(GameEngine e, GameState s, string id, string card) => 0;
    // A lasting ability (LastingKind.Ability) this card created that lasts until the end of the phase: its effects as the
    // player phase ends (Blaze of Glory: "at the end of the phase, deal 1 damage to each Guardian character").
    public virtual IEnumerable<Effect> PhaseEnds(GameEngine e, GameState s, LastingEffect effect) => [];
    // A constant ability of a card in play as an encounter card is revealed, before its When Revealed (Mister Knife: "the
    // first treachery the engaged player reveals each villain phase gains surge").
    public virtual void OnEncounterRevealed(GameEngine e, GameState s, string id, string revealed) { }
    public virtual string PlayDiscountLabel(GameEngine e, GameState s, string id, int discount) => $"Reduce its cost by {discount}";
    public virtual void UseAbility(GameEngine e, GameState s, string id, string? target) { }
    public virtual bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => false;
    public virtual void ResolvePaidAbility(GameEngine e, GameState s, string id) { }
    // What a paid ability's payment is for, when not simply the card's name (Spell Mastery).
    public virtual string? PaidAbilityName(GameEngine e, GameState s, string id) => null;

    // Multiple actions share the client's AbilityIndex. Existing scripts keep action zero.
    public virtual int AbilityCount => 1;
    public virtual bool CanUseAbility(GameEngine e, GameState s, string id, int index) => index == 0 && CanUseAbility(e, s, id);
    public virtual string AbilityDescription(GameEngine e, GameState s, string id, int index) => e.Definition(s, id).Name;
    public virtual void ActivateAbility(GameEngine e, GameState s, string id, int index, string? target) => e.UseDefaultAbility(s, id, target);
    public virtual bool VariableAbilityCost => false;
    public virtual void ResolvePaidAbility(GameEngine e, GameState s, string id, List<string> symbols) => ResolvePaidAbility(e, s, id);
    // A paid cost whose payment names a target (Mother's Orders: the basic attack's target).
    public virtual void ResolvePaidAbility(GameEngine e, GameState s, string id, List<string> symbols, string target) => ResolvePaidAbility(e, s, id, symbols);
    // Resources each basic attack additionally costs while this card is in play (Mother's Orders).
    public virtual int BasicAttackCost(GameEngine e, GameState s, string id) => 0;
    public virtual IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) => [];
    // A card attached to the main scheme changing its target threat (Under Surveillance).
    public virtual int TargetThreatModifier(GameEngine e, GameState s, string id) => 0;

    // --- resources -----------------------------------------------------------------------
    public virtual IEnumerable<string> ResourcesForPayment(GameEngine e, GameState s, string id, string? payingFor) =>
        ResourceAbilitySymbols(e,s,id);
    public virtual IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) => [];
    // A resource ability that generates a resource "for any player" (the Milano): offered to whichever player pays,
    // from its controller's play area.
    public virtual bool ResourceForAnyPlayer => false;
    // A card the first player controls ("The first player controls the Milano"): it moves to the play area of whoever
    // holds the first player token.
    public virtual bool AddsWildToMission => false;
    public virtual bool FollowsFirstPlayer => false;
    // `id` is the source as listed: the card, or "card#n" when its resources are spent one at a time.
    public virtual void PaidWithAbility(GameEngine e, GameState s, string source, string card) { }
    public virtual void SpendResourceAbility(GameEngine e, GameState s, string id) { }
    // Each resource this card's ability generates is a source of its own, spent alone (Spider-Ham's toon counters).
    public virtual bool SpendsResourcesSeparately => false;
    // Multiplies this resource card's printed resources while paying for a card of an aspect.
    public virtual (string Aspect, int Multiplier)? ResourceBonus => null;
    public virtual int ResourceMultiplier(GameEngine e, GameState s, string id, string payingFor) =>
        ResourceBonus is { } b && e.Definition(s, payingFor).Aspect == b.Aspect ? b.Multiplier : 1;

    // --- allies and identity modifiers ---------------------------------------------------
    // Constant ability of card `source` (in play) modifying `target`'s value.
    public virtual bool HasStat(GameState s,string id,Stat stat)=>true;
    public virtual int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) => 0;
    // Constant ability of card `source` (in play) giving `target` a keyword, with its value (1 for plain keywords).
    public virtual string? GrantedTeamwork(GameEngine e, GameState s, string source, string target) => null;
    public virtual int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => 0;
    // A card in play making another lose a keyword, printed or gained (Physical Strain: "Magneto loses steady").
    public virtual bool RemovesKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) => false;
    // Run on every card in play as status cards are checked (with stalwart and steady): a card refusing new status cards for
    // another (Magneto's Helmet: "Magneto cannot be confused") removes the ones given since it entered play.
    public virtual void SweepStatuses(GameEngine e, GameState s, string id) { }
    // "When [this ally] thwarts" interrupts, queued before its threat is removed (Cosmo; Q3.3 P17).
    public virtual void QueueThwartInterrupt(GameEngine e, GameState s, string id) { }
    public virtual void QueueThwartConsequence(GameEngine e, GameState s, string id, CardDefinition d) =>
        s.Queue.Add(new(EffectKind.Consequence, id, Amount: e.Value(s, id, Stat.ThwartConsequence)));

    // --- interrupts played from hand -----------------------------------------------------
    public virtual bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => false;
    // Returns true when the window has already been finished by the interrupt.
    public virtual bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w) => false;
    public virtual bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w,List<string> symbols)=>ResolveInterrupt(e,s,id,w);

    // --- abilities of the identity or a card in play, offered in a window ---------------------
    public virtual int WindowAbilityCost => 0;
    public virtual int WindowCost(GameEngine e, GameState s, string id, InterruptWindow w) => WindowAbilityCost;
    // A "First Player Interrupt" on an encounter card in play: the first player is asked in another player's window too.
    public virtual bool FirstPlayerWindowAbility => false;
    public virtual string? WindowAbilityRequiredSymbol => null;
    public virtual bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) => false;
    // Returns true when the window has already been finished by the ability.
    public virtual bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) => false;
    public virtual bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w, List<string> symbols) =>
        ResolveWindowAbility(e,s,id,w);

    // --- the Invocation deck ---------------------------------------------------------------
    // "Special" ability of an Invocation card, resolved (not played) by Spell Mastery or Master of
    // the Mystic Arts. The card is in Zone.Resolving; the engine puts it in the Invocation discard.
    public virtual void InvocationSpecial(GameEngine e, GameState s, string id) { }

    // --- targeting -----------------------------------------------------------------------
    public virtual bool AutoSelectSoleTarget => false;
    public virtual string? TargetDetail(string? detail) => detail;
    public virtual bool TargetLapsesWhenSourceLeaves => false;

    // --- triggered abilities of the identity and cards in play (Events.cs) ------------------
    // Return the abilities of card `id` that trigger on `ev`, with their rules type.
    // A prior response may have spent the cost or changed the responding player's form.
    public virtual bool CanStillRespond(GameState s, string id) => true;
    public virtual IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev) => [];

    // A villain whose Forced Interrupt puts every card leaving play for a discard pile into The Collection instead
    // (Collector, Infiltrate the Museum); OnCollected runs after each card it takes (Collector (III): 1 threat).
    public virtual bool CollectsDiscards => false;
    // A card in play naming the discard pile every encounter side scheme without a pile of its own goes to as it leaves
    // play (Red Skull's side-scheme deck).
    public virtual string? SideSchemeDiscardPile(GameEngine e, GameState s, string id) => null;
    // "This effect cannot be canceled" on a revealed card (the Cosmic Entity events): no cancel is offered as it is revealed.
    public virtual bool CannotBeCanceled => false;
    public virtual bool PreventsTreacheryCancellation => false;
    // The main scheme in play naming where acceleration tokens placed on "another scheme" go instead (The Master of
    // Time 2B, held while the stage 3 schemes are in play): a state counter, or null for the main scheme's own tokens.
    public virtual string? AccelerationCounter(GameEngine e, GameState s, string id) => null;
    // A set-aside card in a pile of its own (CardInstance.Pile): how that pile is shown, and whether it is facedown (the
    // Infinity Stone deck and its discard pile).
    public virtual (string Label, bool Facedown)? SetAsidePile(string pile) => null;
    public virtual void OnCollected(GameEngine e, GameState s, string id, string card) { }

    // --- encounter cards -----------------------------------------------------------------
    public virtual void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) { }
    // A minion's "when this minion would enter play" interrupt, resolved before the rules of uniqueness are checked (a
    // nemesis Gamora or Nebula discards the same-name ally first; GameEngine.UniqueClash).
    public virtual void BeforeEnteringPlay(GameEngine e, GameState s, string id) { }
    public virtual int InitialThreatPerPlayer => 0;
    public virtual string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Villain.CardId;
    public virtual List<string> AttachmentTargets(GameEngine e, GameState s, string id) => AttachmentTarget(e,s,id) is {} target ? [target] : [];
    // An attachment with no legal target is discarded; by default it gains surge first.
    public virtual bool DiscardWithoutTarget => false;
    // An attachment whose When Revealed finds its own host (Fallen Warrior): WhenRevealed runs instead of the target choice.
    public virtual bool RevealsOwnHost => false;
    // A character that cannot have encounter cards attached (Odin): never a target of an encounter attachment.
    public virtual bool RefusesAttachments => false;
    // The definition of a faceup card this attachment treats as a minion (CardInstance.MinionSourceId: Fallen Warrior).
    public virtual CardDefinition? MinionDefinition(CardDefinition printed) => null;
    // A minion that always engages the first player, following the first player token (Garm; FFG ruling 47).
    public virtual bool EngagesFirstPlayer => false;
    // An attachment on your identity: you cannot make basic attacks (Seduced).
    public virtual bool BlocksBasicAttack => false;
    // An attachment on your hero that cancels the next event you play, then leaves (Counterspell).
    public virtual void AfterPlayerAbility(GameEngine e, GameState s, string id, string source) { }
    public virtual bool CounterPlayedEvent(GameEngine e, GameState s, string source, string card) => false;
    public virtual bool CancelsAnyPlayedEvent => false;
    public virtual bool DeferredAttack => false;
    public virtual bool InterruptIncomingAttack(GameEngine e, GameState s, string id, Effect damage) => false;
    public virtual bool CancelsPlayedEvents => false;
    // An obligation in your play area that cancels the next card you play (any type), then leaves (Spellcasting).
    public virtual bool CancelsPlayedCards => false;
    // An attachment on your identity: you cannot resolve triggered abilities in your hero's printed text box (Induced Panic;
    // GameEngine.HeroTriggersBlocked).
    public virtual bool BlocksHeroTriggeredAbilities => false;
    // An attachment on your identity discarded instead of your hero's next attack, which stuns you (Webbed Up): a basic
    // attack or an attack event.
    public virtual bool CancelsHeroAttacks => false;
    public virtual bool CancelsHeroThwarts => false;
    public virtual bool PreventsPiercing(GameState s, string source, string target) => false;
    public virtual void OnSideSchemeEntered(GameEngine e, GameState s, string id) { }
    // On a villain: an encounter attachment (`card`) is being revealed (Nebula: the first Technique each round gains surge).
    public virtual void OnAttachmentRevealed(GameEngine e, GameState s, string id, string card) { }
    public virtual void WhenRevealed(GameEngine e, GameState s, string id) =>
        throw new RuleViolation("Encounter definition has no implementation: " + s.Cards[id].DefinitionId);
    // Revealing another encounter card must finish before turning the next boost faceup.
    public virtual bool BoostRevealsCard => false;
    public virtual void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { }
    // The activation this treachery caused has started, before its boost cards are dealt (Biting Retort: +1 boost icon each).
    public virtual bool BeforeSchemeResolution(GameEngine e,GameState s,string id,Activation a)=>false;
    public virtual bool ChargesAllyPower(GameState s,string id)=>false;
    public virtual string? WindowSymbol(GameState s,string id)=>WindowAbilityRequiredSymbol;
    public virtual bool ReplacePhaseActivation(GameEngine e,GameState s,string id) => false;
    public virtual bool CanDefendAgainst(GameEngine e,GameState s,string enemy,string defender) => true;
    public virtual void Activating(GameEngine e,GameState s,string id,Activation a) { }
    public virtual void RecordVictory(GameEngine e,GameState s,string id) { }
    public virtual void OnActivationStarted(GameEngine e, GameState s, string id, Activation a) { }
    // After an attack finished: `id` is the treachery that caused it, or one of its boost cards.
    public virtual void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost) { }
    // On the attacking enemy: its attack finished (`a.Damaged` holds the characters it damaged, indirect damage included),
    // before its retaliate and the responses to the attack (Sandman: "if your identity takes any amount of damage").
    public virtual void AfterAttacking(GameEngine e, GameState s, string id, Activation a) { }
    // On the main scheme: an encounter card a player would draw or discard from their deck is dealt to them facedown instead,
    // and they draw 1 card (Maze of Mirrors, Edge of Reality; GameEngine.DealtFromDeck).
    public virtual bool DealsEncounterCardsFromDeck => false;
    // On the activating enemy: a boost card it was given has just resolved (Mysterio's Seeds of Fear: an Illusion one goes to
    // the player's discard pile instead of the encounter discard pile).
    public virtual void AfterBoostResolved(GameEngine e, GameState s, string id, string boost, Activation a) { }
    // On the main scheme: a villain would activate while no villain is in play (VillainsReturn: The Sinister Six's Ambush!);
    // the villain that entered and activates instead, or null for none.
    public virtual string? VillainWouldActivate(GameEngine e, GameState s, string id) => null;
    // On a side scheme: hazard icons it gives (Hidden in Shadow: one per enemy).
    public virtual int HazardIconsGranted(GameEngine e, GameState s, string id) => 0;
    // On a minion: its engaged player cannot thwart side schemes (Life-Size Decoy).
    public virtual bool BlocksSideSchemeThwarts => false;
    // On a side scheme: threat cannot be removed from `other` (Brute Force Barricade: "from other side schemes").
    public virtual bool BlocksOtherSchemesThreatRemoval(GameEngine e, GameState s, string id, string other) => false;
    // On the main scheme: acceleration tokens were placed on it (Hapless Pedestrians: "after an acceleration token is placed").
    public virtual void AccelerationTokensPlaced(GameEngine e, GameState s, string id, int count) { }
    // A card whose later sentences follow an attack it initiated resolves them after the attack's
    // initiation interrupts (HandleEffect with Detail "attack-initiated"; FFG ruling 147).
    public virtual bool ResolvesAfterAttackInitiation => false;
    // "The engaged player must defend against this enemy's attacks with an ally they control, if able."
    public virtual bool BlocksAllyDefense(GameEngine e, GameState s, string source, string ally, string enemy) => false;
    public virtual bool CannotDefend => false;
    public virtual bool MustDefendWithAlly(Activation a) => false;
    // On an attachment: no character may defend against attached enemy's attacks (Tracking Display).
    public virtual bool PreventsDefense => false;
    // The same, when it depends on the game (Rollin' Rollin': while the attached minion has a tough status card).
    public virtual bool PreventsDefenseOf(GameEngine e, GameState s, string id) => PreventsDefense;
    // A villain whose scheme activations place threat on another scheme (The Wrecking Crew: his side scheme).
    public virtual string? SchemeRedirect(GameEngine e, GameState s, string id) => null;
    // A side scheme being defeated: resolve what its defeat does to cards beneath it, and return true
    // when it is removed from the game instead of discarded (Captured by Hydra).
    public virtual bool DefeatedRemovesFromGame(GameEngine e, GameState s, string id) => false;
    // A side scheme that stays in play at zero threat (The Wrecking Crew's signature side schemes).
    public virtual bool PersistsAtZeroThreat(GameEngine e, GameState s, string id) => false;
    // An attachment on a scheme: threat cannot be removed from that scheme by thwarting (Held Hostage); or the scheme itself
    // ("You cannot thwart this scheme": Volunteer Work).
    public virtual bool BlocksThwarting => false;
    public virtual bool BlocksAllyThwarting => false;
    // A card in play preventing the players from attacking `target` (Distracting Taunts).
    public virtual bool PreventsAttack(GameEngine e, GameState s, string source, string target) => false;
    // Your identity cannot attack the target; allies still can (Fear of Kang, FFG ruling 65).
    public virtual bool PreventsAllyAttack(GameEngine e,GameState s,string source,string target) => false;
    public virtual bool PreventsIdentityAttack(GameEngine e, GameState s, string source, string target) => false;
    // An upgrade of yours stopping your identity from attacking or defending at all (Intangible: "Vision cannot attack or
    // defend"); static, as the basic attack's availability is.
    public virtual bool PreventsIdentityAttacking(GameState s, string id) => false;
    public virtual bool PreventsIdentityDefending(GameState s, string id) => false;
    // An upgrade or encounter attachment on the identity: it cannot thwart (basic thwart and thwart events) or recover (Wrapped in
    // Metal).
    public virtual bool PreventsIdentityThwarting(GameState s, string id) => false;
    public virtual bool PreventsIdentityRecovering(GameState s, string id) => false;
    // The labels of the ability this card would be played for now, when it has one per form (Solar Beam: the attack in Dense
    // mass form, the thwart in Intangible); null: its printed label.
    public virtual string[]? PlayLabels(GameEngine e, GameState s, string id) => null;
    // After this card is spent from your hand as a resource (Pym Particles): it resolves right after the cost is paid,
    // before the paid card or ability (FFG ruling, June 2022).
    public virtual void OnPaymentCards(GameEngine e, GameState s, string id, List<string> cards) { }
    public virtual void OnSpent(GameEngine e, GameState s, string id, string payingFor) { }
    // This ally does not count against your ally limit (Stinger).
    public virtual List<string> ForcedAttackTargets(GameEngine e,GameState s,string source,string enemy)=>[];
    public virtual string? ForcedAttackTarget(GameEngine e, GameState s, string source, string enemy) => null;
    public virtual int AttachedAttackBonus(GameEngine e, GameState s, string source, Activation a) => 0;
    public virtual bool InterceptsDirectAttacks => false;
    public virtual bool CannotBeBlanked => false;
    public virtual bool CannotBeRemovedByAbilities => false;
    public virtual bool IgnoresAllyLimit => false;
    public virtual bool ExemptFromAllyLimit(GameEngine e,GameState s,string id) => IgnoresAllyLimit;
    // "While in hero form, Nebula ignores the guard keyword, the patrol keyword, and the crisis icon" (Evasive Maneuvering):
    // "guard", "patrol" or "crisis", for the identity's own attacks and thwarts (and its events') while this card is a
    // modifier source.
    public virtual bool IdentityIgnores(GameEngine e, GameState s, string id, string what) => false;
    // Continuous status conditions ("While White Queen is engaged with you, you are confused"; Telepathic Restraint).
    public virtual bool ContinuousIdentityConfused(GameEngine e, GameState s, string id) => false;
    public virtual bool ContinuousIdentityStunned(GameEngine e, GameState s, string id) => false;
    // "Reduce the amount of damage [a friendly character] takes from each attack by N" (Wide Stance, Victor Mancha), after
    // a tough status card (FFG ruling 83).
    public virtual int FriendlyAttackDamageReduction(GameEngine e, GameState s, string id, string target) => 0;
    // A part of the cost checked once the resources are spent (War Machine's events: "remove N ammo counters", which a
    // Gauntlet Gun spent for that event can supply: FFG ruling 28).
    public virtual bool HasPaidRequirement => false;
    public virtual bool PaidRequirementMet(GameEngine e, GameState s, string id) => true;
    // "Reduce all consequential damage [this ally] takes by N" (its own script).
    public virtual bool ReplaceIdentityDefeat(GameEngine e, GameState s, string source, string identity) => false;
    public virtual bool TriggersFromHandAtTurnEnd => false;
    public virtual bool BlocksOtherPlayers => false;
    public virtual bool BeforePayment(GameEngine e, GameState s, string id) => false;
    public virtual int PossibleDiscount(GameState s, string id) => 0;
    public virtual bool ReplaceConsequentialDefeat(GameEngine e, GameState s, string id) => false;
    public virtual int ConsequentialDamageReduction(GameEngine e, GameState s, string id) => 0;
    // A card in play preventing consequential damage an ally (`ally`) would take, paying for it itself (Field Agent): the
    // amount prevented.
    public virtual int PreventConsequentialDamage(GameEngine e, GameState s, string id, string ally, int amount) => 0;
    // "When this card leaves play, remove it from the game" (Cosmo, Odin's King side).
    public virtual bool LeavesPlayRemoved => false;
    // Finish the thwart's own "if this removes the last threat" instruction before responses.
    public virtual void ClearedByThwart(GameEngine e, GameState s, string id, string scheme) { }
    // On a card in play: a thwart by `source` removed `removed` threat from `scheme` (Overwatch on that scheme; Lady Spider's own
    // thwart). Called as the threat is removed.
    public virtual void ThreatThwarted(GameEngine e, GameState s, string id, string source, string scheme, int removed) { }
    // On a card in play: you would reveal encounter card `card` (Scarlet Spider: "name a card type, then look at that card").
    // True when the script paused; the reveal resumes once the decision resolves, without asking again.
    public virtual bool BeforeEncounterReveal(GameEngine e, GameState s, string id, string card) => false;
    // On a side scheme: threat was removed from it (Henchmen Heist), by `source` (a player card: a thwart).
    public virtual void AfterRemovingThreat(GameEngine e, GameState s, string source, int removed) { }
    public virtual void OnThreatRemoved(GameEngine e, GameState s, string id, string source, int removed) { }
    // On a side scheme: a character's basic thwart against it may use ATK instead of THW (Rubble Rescue: the higher is used).
    public virtual int BasicThwartBonus(GameEngine e, GameState s, string id, string character) => 0;
    public virtual bool BasicThwartMayUseAttack => false;
    // On a card in play: your hero's basic thwart can only remove threat from the scheme with the most threat (Retinal Display).
    public virtual bool LimitsBasicThwartToMostThreat(GameEngine e, GameState s, string id) => false;
    // On a card in play: a minion or side scheme revealed from the encounter deck has entered play (Wrist Navigator).
    public virtual void OnEncounterEntered(GameEngine e, GameState s, string id, string card) { }
    // On a card about to leave play: its "When [this card] leaves play" interrupt, while it is still in play (Hobie Brown's
    // Spider-Man, FFG ruling 130); what it queues resolves next.
    public virtual void BeforeLeavingPlay(GameEngine e, GameState s, string id) { }
    // Alternate loss condition on leaving play (cannot be blanked: RR v1.8 Win/Loss Conditions, p. 48).
    public virtual string? LossMessageOnLeave => null;
    // On a card in play: an undefended enemy attack against its controller deals its damage to this card instead (Robert
    // Kelly's Forced Interrupt; indirect damage too, up to his remaining hit points, the rest ignored: FFG rulings 41 and 221).
    // On a main scheme: it prints no threat limit ("—"), so threat never completes it (Stalked by Sabretooth).
    public virtual bool NoThreatLimit => false;
    public virtual bool TakesUndefendedAttacks(GameEngine e, GameState s, string id) => false;
    // This card cannot have player cards attached (Robert Kelly): never a target of a player upgrade.
    public virtual bool RefusesPlayerAttachments(GameEngine e, GameState s, string id) => false;
    // A permanent attachment whose host leaves play cannot be discarded (RR Permanent), so a script that returns true
    // here (Frostbite: "set this card aside") is moved to the set-aside zone instead, never stranded unattached.
    public virtual bool SetAsideWhenHostLeaves(GameEngine e, GameState s, string id) => false;
    // A card in play forbidding player card effects to heal `target` (Protect the Senator: Robert Kelly).
    public virtual bool BlocksHealing(GameEngine e, GameState s, string id, string target) => false;
    // An encounter card in a player's hand or deck goes to the encounter discard pile when discarded (Mystique's Shapeshifter
    // treacheries: Mutant Genesis rulebook).
    public virtual bool DiscardsToEncounterPile => false;
    // An encounter card drawn into a player's hand: its "after this card enters your hand" Forced Response (Infiltration). The
    // draw stops and queues it as this card's Chosen effect with EnteredHandDetail (its HandleEffect passes it to EnteredHand),
    // then the rest of the draw.
    public const string EnteredHandDetail = "entered-hand";
    public virtual bool RespondsWhenEnteringHand => false;
    public virtual void EnteredHand(GameEngine e, GameState s, string id) { }
    // A player's obligation held in hand: drawn into hand rather than put into play, and never chosen to be discarded
    // (System Shock). Its "action" from hand is taken by playing it (PlayedAsAction).
    public virtual bool ActionFromHand => false;
    public virtual bool HeldInHand => false;
    public virtual bool PlayedAsAction => false;
    // The identity divides its basic attack or thwart among targets as it chooses (Giant Wasp).
    public virtual bool DividesBasicPower(GameEngine e, GameState s, bool attack) => false;
    // This upgrade readies after you ready your hero (Friction Resistance).
    public virtual bool ReadiesWithHero => false;
    // Paying more than this card's cost has an effect (the Ant-Man and Wasp allies' pym counters).
    public virtual bool CanOverpay => false;
    // Boost icons this card in play adds to an encounter card (The Next Evolution: +1 on each).
    public virtual int BoostIconModifier(GameEngine e, GameState s, string source, string card) => 0;
    // Added to this ally's basic power as it is used (Scarlet Witch: the boost icons of a discarded encounter card).
    public virtual int ExtraAttackConsequence(GameState s,string id,string enemy)=>0;
    public virtual int AllyPowerBonus(GameEngine e, GameState s, string id, bool attack) => 0;
    // This enemy's attacks deal indirect damage (Starshark).
    public virtual void AfterIndirectDamage(GameEngine e, GameState s, string id, string target) { }
    public virtual bool AttackDealsIndirect(GameEngine e, GameState s, string id) => false;
    // Excess damage your hero's attack deals is increased by this much (Follow Through).
    public virtual int ExcessDamageBonus(GameEngine e, GameState s, string id) => 0;
    // This attack event's damage to `target` gains overkill (Have at Thee! against the enemy with Death-Glow), read before
    // the damage is dealt.
    public virtual bool OverkillAgainst(GameEngine e, GameState s, string id, string target) => false;
    // A card in play preventing the players from discarding `attachment` (Powerful Enchantments: attachments on friendly
    // characters).
    public virtual bool BlocksAttachmentDiscard(GameEngine e, GameState s, string source, string attachment) => false;
    // On an identity: damage it would take that it prevents itself, after status cards (Flora Colossus); the amount prevented.
    public virtual int PreventIdentityDamage(GameEngine e, GameState s, string id, int amount) => 0;
    // On an ally: its own "When Defeated" ability, now that it is in its owner's discard pile; `excessConsequential` when it was
    // defeated by taking consequential damage beyond its remaining hit points (SP//dr).
    public virtual void WhenDefeated(GameEngine e, GameState s, string id, bool excessConsequential) { }
    // On an ally: true when it replaces this damage instead of taking it (Starhawk).
    public virtual bool ReplacesAllyDamage(GameEngine e, GameState s, string id, int amount) => false;
    // The most damage the target takes from a single attack (Cutthroat Ambition on Nebula: 5); null for no cap.
    public virtual int? AttackDamageCap(GameEngine e, GameState s, string id, string target) => null;
    // A constant cap on the damage an enemy takes now, from any source (Boarding Party: "Magneto cannot have more than 6 per player
    // sustained damage"; Nimrod: "no more than 3 damage each phase"); null: none. Applied before interrupts on damage taken.
    public virtual int? EnemyDamageTakenCap(GameEngine e, GameState s, string source, string target) => null;
    // On an enemy (`id`) that just took damage (Nimrod counts it for the phase).
    public virtual void TookDamage(GameEngine e, GameState s, string id, int amount) { }
    // Less damage the target takes from each attack (Vibration Resistance on its host).
    public virtual int AttackDamageReduction(GameEngine e, GameState s, string id, string target) => 0;
    public virtual int ReduceAttackFrom(GameEngine e, GameState s, string id, string source) => 0;
    // On the attacking enemy: damage its attack deals the target beyond the attack's value (Controller: the target's ATK),
    // when the attack would deal any (FFG ruling, Nov 2022: not to an attack reduced to 0).
    public virtual int AttackDamageIncrease(GameEngine e, GameState s, string id, string target) => 0;
    // On a card in play: a forced interrupt reducing the damage an enemy would take from an attack, after the constant
    // reductions and only when no tough card prevents it (Jetpack: the boost icons of the encounter card it discards).
    public virtual int AttackDamageInterruptReduction(GameEngine e, GameState s, string id, string target) => 0;
    public virtual int AttackDamageInterruptReduction(GameEngine e, GameState s, string id, string target, int amount) => AttackDamageInterruptReduction(e, s, id, target);
    // On an enemy: when a character attacks it, it attacks that character first (Speed Demon); the attack's damage
    // follows, unless the attacking ally has left play.
    public virtual bool AttacksAttackerFirst => false;
    // On an environment: its When Revealed, after it enters play (Streets of Mayhem's Settings).
    public virtual bool SurgesFromEncounterDeck => false;
    public virtual void OnEnvironmentRevealed(GameEngine e, GameState s, string id) { }
    // On an environment or a side scheme: acceleration icons it adds in step one of the villain phase (Secret Lair, Coordinated
    // Effort: one per enemy).
    public virtual int AccelerationIcons(GameEngine e, GameState s, string id) => 0;
    // On a card in play: damage a friendly character takes beyond any amount it would take (Beast Mode: +1 while it is
    // stunned or confused). Read as the character's player.
    public virtual int FriendlyDamageIncrease(GameEngine e, GameState s, string id, string target) => 0;
    // On an enemy: the resource symbol its engaged player must spend as an additional cost to ready a hero or ally they
    // control (Mister Fear: [mental]); null when it does not apply. The player may leave the card exhausted instead.
    public virtual string? ReadyCostSymbol(GameState s, string id, string target) => null;
    // An attachment on an attacking enemy: damage beyond what defeated or reduced the target to 0 (Radioactive Buildup).
    public virtual void ExcessDamage(GameEngine e, GameState s, string id, Activation a, int excess) { }
    public virtual string NextStageFace(string current,string next)=>next;
    // The same with the game state, for a choice made during play (Kang: the Kang (II) of the stage 3A revealed).
    public virtual string NextStageFace(GameEngine e, GameState s, string current, string next) => NextStageFace(current, next);
    // A card in play that forbids playing `card` (Depowered: hero-specific cards).
    public virtual bool PreventsPlaying(GameEngine e, GameState s, string id, string card) => false;
    // An attachment discarded instead of its character readying (Frozen in Time).
    public virtual bool DiscardedInsteadOfReady => false;
    // A villain stage whose defeat does not bring the next stage at once (Kang (I): "advance the main scheme at
    // the end of the phase"); the script arranges the change and returns true while it waits.
    public virtual bool DefersVillainAdvance(GameEngine e, GameState s, string id) => false;
    // False: the next villain stage starts afresh, without this stage's attachments, statuses or counters
    // (Kang insert FAQ: there is no next villain in the villain deck to transfer them to).
    public virtual bool KeepsStateOnStageChange => true;
    // A main scheme stage whose completion its own script resolves (MainSchemeCompleted) instead of advancing
    // to the next stage: Kang's Arrival loses although stages follow; Kang's stage 3B waits for the end of the phase.
    public virtual bool TakesOverCompletion(GameEngine e, GameState s, string id) => false;
    // On a main scheme taking over its completion: whether completing it now loses the game (Venom Goblin's Manhattans: only
    // with a Symbiote environment already in play); null: it does when no stage follows.
    public virtual bool? CompletionLoses(GameEngine e, GameState s, string id) => null;
    // Boost icons a card gains while it is a boost card (Time-Travel Tactics: one per obligation in your play area).
    public virtual int BoostIconBonus(GameEngine e, GameState s, string id) => 0;
    public virtual void OnStageEntered(GameEngine e, GameState s, string id) { }

    // --- main scheme stages --------------------------------------------------------------
    // Scripts for a main scheme's A side (code ending "a") and B side (the card in play, `id`).
    // "Setup" on side 1A resolves during game setup (Rules Reference Appendix II, step 12a).
    public virtual void SchemeSetup(GameEngine e, GameState s, string id) { }
    // "When Revealed" on either side of a main scheme stage as that stage is revealed.
    public virtual void MainSchemeRevealed(GameEngine e, GameState s, string id) { }

    // --- presentation for the client projection ------------------------------------------
    // Content-owned so the projection stays generic. Hints marked OBSERVED copy live-client
    // wording or quirks (D028/VAL-006) rather than rules.
    public virtual CardPresentation Presentation => CardPresentation.Default;

    // --- card-specific continuations (FuryResponse, BlackCat, Interrogation, Obligation*) --
    public virtual void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        throw new RuleViolation("Unknown effect continuation");
}

internal sealed class NoScript : CardScript { }

internal static class CardRegistry
{
    private static readonly CardScript Default = new NoScript();
    private static readonly Dictionary<string, CardScript> Scripts = Discover();

    private static Dictionary<string, CardScript> Discover()
    {
        var map = new Dictionary<string, CardScript>(StringComparer.Ordinal);
        foreach (var type in typeof(CardScript).Assembly.GetTypes().Where(t => !t.IsAbstract && typeof(CardScript).IsAssignableFrom(t)))
        {
            var attribute = type.GetCustomAttribute<CardAttribute>();
            if (attribute is null) continue;
            var script = (CardScript)Activator.CreateInstance(type, nonPublic: true)!;
            foreach (var code in attribute.Codes)
                if (!map.TryAdd(code, script)) throw new InvalidOperationException("Duplicate card script for " + code);
        }
        return map;
    }

    public static CardScript For(string definitionId) => Scripts.GetValueOrDefault(definitionId, Default);
    public static IEnumerable<string> Codes => Scripts.Keys;
}
