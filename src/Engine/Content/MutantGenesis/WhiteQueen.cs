using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

// Shadowcat's nemesis set (Mutant Genesis, MC32, set shadowcat_nemesis): White Queen, The Hellfire Club, Hellfire Pawn,
// Telepathic Restraint.

// White Queen. Villainous. While White Queen is engaged with you, you are confused. [star] Boost: you are confused.
[Card("32056")]
internal sealed class WhiteQueen : CardScript
{
    public override bool ContinuousIdentityConfused(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].Contains(id) && GameEngine.EngagedPlayer(s, id) == s.Player;

    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        s.Player.Status.Confused = 1;
        Emit(s, "Status", "White Queen's boost: you are confused.", id, s.Player.IdentityId);
    }
}

// The Hellfire Club. When Defeated: the player who defeated this scheme searches the encounter deck, discard pile, and
// set-aside area for a copy of the Hellfire Pawn minion and puts it into play engaged with them. (Shuffle.)
[Card("32057")]
internal sealed class TheHellfireClub : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.SchemeDefeated || ev.TargetId != id) yield break;
        var player = s.CurrentPlayer;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            if (s.Players[player].Eliminated) return;
            var found = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null)
                .Concat(s.Zones[Zone.EncounterDiscard].Where(c => s.Cards[c].Pile == null))
                .Concat(s.Zones[Zone.SetAside])
                .FirstOrDefault(c => s.Cards[c].DefinitionId == HellfirePawn.Code);
            var searched = found is null || s.Zones[Zone.EncounterDeck].Contains(found);
            if (found is not null)
            {
                AsPlayer(s, player, () => e.PutMinionIntoPlay(s, found));
                Emit(s, "Search", "The Hellfire Club: Hellfire Pawn enters play.", id, found);
            }
            else
                Emit(s, "Search", "The Hellfire Club: no Hellfire Pawn is found.", id);
            if (searched) Shuffle(s, Zone.EncounterDeck, e.Rng);
        });
    }
}

// Hellfire Pawn. Guard. Patrol. Surge. [star] Boost: put Hellfire Pawn into play engaged with you.
[Card(Code)]
internal sealed class HellfirePawn : CardScript
{
    public const string Code = "32058";

    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].Zone == Zone.Boost) e.PutMinionIntoPlay(s, id);
    }
}

// Telepathic Restraint. Attach to your identity. While Telepathic Restraint is attached to your identity, you are stunned.
// Action: spend [mental][mental] resources -> discard this card.
[Card("32059")]
internal sealed class TelepathicRestraint : CardScript
{
    static bool On(GameState s, string id) =>
        s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == s.Player.IdentityId;

    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Player.IdentityId;
    public override bool ContinuousIdentityStunned(GameEngine e, GameState s, string id) => On(s, id);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => On(s, id) && e.CanPaySymbols(s, ["Mental", "Mental"]);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override string? AbilityRequiredSymbol => "Mental";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => On(s, id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        e.Discard(s, id);
        Emit(s, "Action", "Telepathic Restraint is discarded.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        "Spend [mental][mental]: discard Telepathic Restraint";
}
