using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

// Mutant Genesis scenario #4, Mansion Attack (docs/rules/mutant-genesis-rules.md: Multiple villains, Variable main schemes), with
// the Brotherhood set it requires. A villain deck of four one-stage villains (Avalanche, Blob, Pyro and Toad: A sides in
// Standard, B in Expert), shuffled at setup with the top one in play; Save the School wins at 2 (3) villains in the victory
// display and otherwise reveals the next one. Four versions of main scheme 2, shuffled, each going to the victory display when
// completed: three main schemes there lose.
internal static class Mansion
{
    public const string SaveTheSchool = "32130", Strikes = "32125b", Deck = "internal:villain-deck";
    // The villain deck: the set-aside villains, in their shuffled order (a counter holds each one's place).
    public static List<string> VillainDeck(GameState s) =>
        [.. s.Zones[Zone.SetAside].Where(c => s.Cards[c].Counters.ContainsKey(Deck)).OrderBy(c => s.Cards[c].Counters[Deck])];
    public static int Villains(GameEngine e, GameState s) => s.Zones[Zone.VictoryDisplay].Count(c => e.Definition(s, c).Type == "villain");
    public static int MainSchemes(GameEngine e, GameState s) => s.Zones[Zone.VictoryDisplay].Count(c => e.Definition(s, c).Type == "main_scheme");
    // Standard 2, Expert 3 (Skirmish 1 and Heroic 4 are not offered).
    public static int ToWin(GameState s) => s.Setup.Difficulty == "expert" ? 3 : 2;
    // An enemy in play by title: the villain or a minion ("Avalanche activates against you").
    public static string? Named(GameEngine e, GameState s, string name) =>
        GameEngine.VillainsInPlay(s).Select(v => v.CardId).Concat(s.Zones[Zone.Minions]).FirstOrDefault(c => e.Definition(s, c).Name == name);
    public static bool IsCharacter(GameState s, string id) =>
        s.Cards.TryGetValue(id, out var card) && card.Zone is Zone.Identity or Zone.Allies or Zone.Villain or Zone.Minions;

    // The Brotherhood Strikes! 1A's Setup: shuffle the villains into the villain deck; its top card is in play.
    public static void ShuffleVillains(GameEngine e, GameState s)
    {
        var villain = s.Villain; var cards = s.Zones[Zone.SetAside].Where(c => e.Definition(s, c).Type == "villain").Prepend(villain.CardId).ToList();
        var definitions = cards.Select(c => s.Cards[c].DefinitionId).ToList();
        for (var i = definitions.Count - 1; i > 0; i--) { var j = e.Rng.Next(s.Random, i + 1); (definitions[i], definitions[j]) = (definitions[j], definitions[i]); }
        for (var i = 0; i < cards.Count; i++) s.Cards[cards[i]] = s.Cards[cards[i]] with { DefinitionId = definitions[i] };
        for (var i = 1; i < cards.Count; i++) s.Cards[cards[i]].Counters[Deck] = i;
        villain.MaxHealth = villain.Health = e.VillainHitPoints(s, villain.CardId);
        Emit(s, "Villain", $"The villain deck is shuffled: {e.Definition(s, villain.CardId).Name} is in play.", villain.CardId);
    }
    // The villain is defeated: it goes to the victory display (Victory 2). Save the School's Forced Response: with X villains
    // there the players win; otherwise each player is dealt an encounter card and the next villain is revealed, and a minion with
    // its title engaged with a player is discarded and the villain activates against that player.
    public static bool Defeated(GameEngine e, GameState s, string id)
    {
        if (GameEngine.VillainOf(s, id) is not { } villain) return false;
        var name = e.Definition(s, id).Name;
        foreach (var attached in s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Attachments]).Where(c => s.Cards[c].AttachedTo == id).ToArray()) e.Discard(s, attached);
        foreach (var boost in s.Zones[Zone.Boost].Where(c => s.Cards[c].AttachedTo == id).ToArray()) { s.Cards[boost].AttachedTo = null; Move(s, boost, Zone.EncounterDiscard); }
        s.LastingEffects.RemoveAll(l => l.TargetId == id);
        villain.Status = new(); s.Cards[id].Counters.Clear(); villain.Health = 0; villain.Defeated = true;
        Move(s, id, Zone.VictoryDisplay);
        var count = Villains(e, s);
        Emit(s, "VillainDefeated", $"{name} was defeated and goes to the victory display ({count} of {ToWin(s)}).", id);
        if (count >= ToWin(s)) { e.EndGame(s, "Victory", $"{count} villains are in the victory display. You win!"); return true; }
        var deck = VillainDeck(s);
        if (deck.Count == 0) { e.EndGame(s, "Victory", $"{name} was defeated. You win!"); return true; }
        // Save the School: deal each player an encounter card, then reveal the next villain.
        var acting = s.CurrentPlayer;
        foreach (var player in s.Players.Where(p => !p.Eliminated)) { s.CurrentPlayer = s.Players.IndexOf(player); e.DealEncounter(s); }
        s.CurrentPlayer = acting;
        var next = deck[0];
        Move(s, next, Zone.Villain); s.Cards[next].Counters.Remove(Deck); villain.CardId = next; villain.Defeated = false; villain.Status = new();
        villain.MaxHealth = villain.Health = e.VillainHitPoints(s, next);
        e.EntersPlay(s, next);
        var revealed = e.Definition(s, next).Name;
        Emit(s, "VillainStage", $"Save the School: {revealed} is revealed with {villain.Health} health.", next);
        var effects = new List<Effect>();
        foreach (var player in s.Players.Where(p => !p.Eliminated))
        {
            var p = s.Players.IndexOf(player);
            if (s.Zones[Zone.Minions].FirstOrDefault(m => e.Definition(s, m).Name == revealed && s.Cards[m].AssignedTo == player.Id) is not { } same) continue;
            e.Discard(s, same);
            Emit(s, "Discard", $"Save the School: the {revealed} minion engaged with {e.DisplayName(s, player.IdentityId)} is discarded; {revealed} activates against them.", same);
            effects.AddRange(GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.Activate, next, Detail: "normal")));
        }
        if (effects.Count > 0) e.Prepend(s, [.. effects]);
        return true;
    }
}
// Avalanche, Blob, Pyro and Toad (villains, A and B). Toughness. Victory 2. Defeated, Save the School takes over.
internal abstract class MansionVillain : CardScript
{
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id) => Mansion.Defeated(e, s, id);
}
// Avalanche. [star] Forced Response: after Avalanche attacks you, exhaust an ally you control.
[Card("32121a", "32121b")]
internal sealed class AvalancheVillain : MansionVillain
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (Brotherhood.AttackedYou(ev, id) && GameEngine.IsVillain(s, id))
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "ally")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "ally")
        {
            var ready = s.Zones[Zone.Allies].Where(c => Controls(s, c) && s.Cards[c].Ready).ToList();
            if (ready.Count == 0) { Emit(s, "Exhaust", "Avalanche: you control no ready ally.", id); return; }
            if (ready.Count == 1) { Exhaust(s, ready[0]); Emit(s, "Exhaust", $"Avalanche exhausts {e.TargetName(s, ready[0])}.", id, ready[0]); return; }
            e.Pause(s, id, "Avalanche: exhaust an ally you control.", ready.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "exhaust") })).ToList());
            return;
        }
        if (!Brotherhood.HandleExhaust(e, s, effect, "Avalanche")) base.HandleEffect(e, s, effect);
    }
}
// Blob. [star] Forced Response: after Blob attacks and damages a character, stun that character.
[Card("32122a", "32122b")]
internal sealed class BlobVillain : MansionVillain
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (Brotherhood.Damaged(s, ev, id) is { } hit && GameEngine.IsVillain(s, id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (GameEngine.CharacterPlayer(s, hit) < 0) return;
                GameEngine.CharacterStatus(s, hit).Stunned = 1; Emit(s, "Status", $"Blob stuns {e.TargetName(s, hit)}.", id, hit);
            });
    }
}
// Pyro. ATK 0 with a star (A; B: 1). [star] Forced Response: after Pyro attacks you, discard the top 2 cards of your deck; take 1
// indirect damage for each printed resource icon discarded this way.
[Card("32123a", "32123b")]
internal sealed class PyroVillain : MansionVillain
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (Brotherhood.AttackedYou(ev, id) && GameEngine.IsVillain(s, id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Pyro.Burn(e, s, id));
    }
}
// Toad. [star] Forced Response: after Toad attacks and damages a character you control, discard 1 random card from your hand.
[Card("32124a", "32124b")]
internal sealed class ToadVillain : MansionVillain
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (Brotherhood.Damaged(s, ev, id) is { } hit && GameEngine.CharacterPlayer(s, hit) == s.CurrentPlayer && GameEngine.IsVillain(s, id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.RandomDiscard(s));
    }
}
// The Brotherhood Strikes! 1A. Setup: put Save the School into play; shuffle the four main schemes 2 and stack them under this
// scheme; shuffle the villains into the villain deck, its top card in play.
[Card("32125a")]
internal sealed class BrotherhoodStrikesSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.SetAside]).FirstOrDefault(c => s.Cards[c].DefinitionId == Mansion.SaveTheSchool) is { } school)
        { Move(s, school, Zone.Environments); e.EntersPlay(s, school); Emit(s, "Environment", "Save the School enters play.", school); }
        Shuffle(s, Zone.MainSchemeDeck, e.Rng);
        Mansion.ShuffleVillains(e, s);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// The Brotherhood Strikes! 1B. When Revealed: deal each player a facedown encounter card. Advance to the next card in the main
// scheme deck. Add this card to the victory display.
[Card(Mansion.Strikes)]
internal sealed class BrotherhoodStrikes : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        GameEngine.EachPlayer(s, id, () => e.DealEncounter(s));
        e.AdvanceMainSchemeStage(s);
        Move(s, id, Zone.VictoryDisplay);
        Emit(s, "Victory", "The Brotherhood Strikes! goes to the victory display.", id);
    }
}
// Main scheme 2B (The Atrium, The Cafeteria, The Basketball Court, The Courtyard): a constant for every character. When
// Completed: add this scheme to the victory display and advance. If there are 3 main schemes in the victory display, the players
// lose.
internal abstract class AttackOnXaviers : CardScript
{
    public override bool TakesOverCompletion(GameEngine e, GameState s, string id) => true;
    public override void MainSchemeCompleted(GameEngine e, GameState s, string id)
    {
        Emit(s, "MainSchemeStage", $"{e.Definition(s, id).Name} is completed and goes to the victory display.", id);
        e.AdvanceMainSchemeStage(s);
        Move(s, id, Zone.VictoryDisplay);
    }
    public override string? LossCondition(GameEngine e, GameState s, string id) =>
        Mansion.MainSchemes(e, s) >= 3 ? $"3 main schemes are in the victory display. {e.Definition(s, s.Villain.CardId).Name} wins." : null;
}
// Attack on Xavier's (2A, the same on all four). When Revealed: flip this card (the engine reveals the B side).
[Card("32126a", "32127a", "32128a", "32129a")] internal sealed class AttackOnXaviersFront : CardScript;
// The Atrium. Each character gains steady.
[Card("32126b")]
internal sealed class TheAtrium : AttackOnXaviers
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Steady && source == s.MainScheme.CardId && Mansion.IsCharacter(s, target) ? 1 : 0;
}
// The Cafeteria. Each character gains retaliate 1.
[Card("32127b")]
internal sealed class TheCafeteria : AttackOnXaviers
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && source == s.MainScheme.CardId && Mansion.IsCharacter(s, target) ? 1 : 0;
}
// The Basketball Court. Each ally and minion gains toughness: a tough status card as it enters play (RR Toughness), not for
// those already in play.
[Card("32128b")]
internal sealed class TheBasketballCourt : AttackOnXaviers
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Toughness && source == s.MainScheme.CardId && s.Cards.TryGetValue(target, out var c) && c.Zone is Zone.Allies or Zone.Minions ? 1 : 0;
}
// The Courtyard. Each character gets +1 ATK.
[Card("32129b")]
internal sealed class TheCourtyard : AttackOnXaviers
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && source == s.MainScheme.CardId && Mansion.IsCharacter(s, target) ? 1 : 0;
}
// Save the School (environment). Its Forced Response is resolved by the villain's defeat (Mansion.Defeated).
[Card(Mansion.SaveTheSchool)] internal sealed class SaveTheSchool : CardScript;
// Brotherhood Beatdown. When Revealed: for each of these enemies in play (villain or minion, by title): Avalanche, exhaust your
// identity; Blob, you are stunned; Pyro, take 2 indirect damage; Toad, discard 1 random card from your hand (FFG ruling, October
// 10, 2025).
[Card("32131")]
internal sealed class BrotherhoodBeatdown : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var any = false;
        if (Mansion.Named(e, s, "Avalanche") is not null) { any = true; if (s.Cards[s.Player.IdentityId].Ready) Exhaust(s, s.Player.IdentityId); Emit(s, "WhenRevealed", "Brotherhood Beatdown (Avalanche): your identity is exhausted.", id); }
        if (Mansion.Named(e, s, "Blob") is not null) { any = true; s.Player.Status.Stunned = 1; Emit(s, "WhenRevealed", "Brotherhood Beatdown (Blob): you are stunned.", id); }
        if (Mansion.Named(e, s, "Toad") is not null) { any = true; e.RandomDiscard(s); Emit(s, "WhenRevealed", "Brotherhood Beatdown (Toad): a random card is discarded.", id); }
        if (Mansion.Named(e, s, "Pyro") is not null) { any = true; e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 2)); Emit(s, "WhenRevealed", "Brotherhood Beatdown (Pyro): 2 indirect damage.", id); }
        if (!any) Emit(s, "WhenRevealed", "Brotherhood Beatdown: none of them is in play.", id);
    }
}
// Ground Swell, Immovable, Pyromaniac, Hopping Mad. When Revealed: [name] activates against you; if he is not in play, search the
// encounter deck and discard pile for the [name] minion and reveal him. [star] Boost: if the villain is [name], give him an
// additional boost card for this activation.
internal abstract class BrotherhoodCall : CardScript
{
    protected abstract string Name { get; }
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Mansion.Named(e, s, Name) is { } enemy) { e.Prepend(s, new Effect(EffectKind.Activate, enemy, id, Detail: "normal")); return; }
        var found = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile == null).Concat(s.Zones[Zone.EncounterDiscard])
            .FirstOrDefault(c => e.Definition(s, c).Type == "minion" && e.Definition(s, c).Name == Name);
        Emit(s, "Search", found is null ? $"{e.Definition(s, id).Name}: no {Name} minion is found." : $"{e.Definition(s, id).Name}: the {Name} minion is found and revealed.", id);
        RedSkull.ZolaLab.Reveal(e, s, found);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (!GameEngine.IsVillain(s, a.EnemyId) || e.Definition(s, a.EnemyId).Name != Name) return;
        e.GiveBoostCard(s, a); Emit(s, "Boost", $"{e.Definition(s, id).Name}: {Name} gets an additional boost card.", id);
    }
}
[Card("32132")] internal sealed class GroundSwell : BrotherhoodCall { protected override string Name => "Avalanche"; }
[Card("32133")] internal sealed class Immovable : BrotherhoodCall { protected override string Name => "Blob"; }
[Card("32134")] internal sealed class Pyromaniac : BrotherhoodCall { protected override string Name => "Pyro"; }
[Card("32135")] internal sealed class HoppingMad : BrotherhoodCall { protected override string Name => "Toad"; }
// Protect the Students. Hinder 2 per player. When Defeated: the player who defeated this scheme searches their deck and discard
// pile for an ally and adds it to their hand (shuffle).
[Card("32136")]
internal sealed class ProtectTheStudents : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "search")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "search")
        {
            var allies = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c => e.Definition(s, c).Type == "ally").DistinctBy(c => s.Cards[c].DefinitionId).ToList();
            if (allies.Count == 0) { Shuffle(s, Zone.PlayerDeck, e.Rng); Emit(s, "Search", "Protect the Students: no ally is found.", id); return; }
            if (allies.Count == 1) { Take(e, s, id, allies[0]); return; }
            e.Pause(s, id, "Protect the Students: choose an ally to add to your hand.", allies.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "take") })).ToList());
            return;
        }
        if (effect.Detail == "take" && effect.TargetId is { } ally) { Take(e, s, id, ally); return; }
        base.HandleEffect(e, s, effect);
    }
    static void Take(GameEngine e, GameState s, string id, string ally)
    {
        if (s.Cards[ally].Zone is Zone.PlayerDeck or Zone.PlayerDiscard) { Move(s, ally, Zone.Hand); Emit(s, "Search", "Protect the Students adds " + e.Definition(s, ally).Name + " to your hand.", id, ally); }
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}
// Under Siege. When Revealed: place 3 threat on this scheme for each BROTHERHOOD OF MUTANTS character in play (enemies and allies).
[Card("32137")]
internal sealed class UnderSiege : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var count = GameEngine.VillainsInPlay(s).Select(v => v.CardId).Concat(s.Zones[Zone.Minions])
            .Concat(s.Players.SelectMany((_, p) => s.ZonesOf(p)[Zone.Allies])).Count(c => e.HasTrait(s, c, Brotherhood.Trait));
        s.Cards[id].Counters["threat"] = s.Cards[id].Counters.GetValueOrDefault("threat") + 3 * count;
        Emit(s, "WhenRevealed", $"Under Siege: {3 * count} threat ({count} Brotherhood of Mutants character(s)).", id, amount: 3 * count);
    }
}
