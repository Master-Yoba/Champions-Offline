using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Iceman;

// The Sauron modular encounter set (C20.1): tested standalone against Rhino.

// 46029 Sauron (minion). When Revealed (the engine's minion-entry hook): search the encounter deck and discard pile
// for the Life Drain attachment and reveal it (shuffle). [star] Boost: heal 3 damage from the activating enemy and
// give it a tough status card.
[Card("46029")]
internal sealed class Sauron : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        var found = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile is null).Concat(s.Zones[Zone.EncounterDiscard])
            .FirstOrDefault(c => s.Cards[c].DefinitionId == "46031");
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        if (found is null) { Emit(s, "Search", "Sauron's search found no Life Drain.", id); return; }
        Emit(s, "Search", "Life Drain is found and revealed.", id);
        e.Prepend(s, new Effect(EffectKind.RevealCard, found));
    }

    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (e.HealTargets(s).Contains(a.EnemyId)) e.Heal(s, a.EnemyId, 3);
        e.GiveTough(s, a.EnemyId);
    }
}

// 46030 Sauron Lives! (side scheme). When Defeated: the player who defeated this scheme searches the encounter deck
// and discard pile for Sauron and deals him to themself as a facedown encounter card.
[Card("46030")]
internal sealed class SauronLives : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.SchemeDefeated || ev.TargetId != id) yield break;
        var player = PlayingWithFire.DefeatingPlayer(s, ev.SourceId);
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            var found = s.Zones[Zone.EncounterDeck].Where(c => s.Cards[c].Pile is null).Concat(s.Zones[Zone.EncounterDiscard])
                .FirstOrDefault(c => s.Cards[c].DefinitionId == "46029");
            Shuffle(s, Zone.EncounterDeck, e.Rng);
            if (found is null) { Emit(s, "Search", "Sauron Lives! found no Sauron: he is not here.", id); return; }
            Move(s, found, Zone.DealtEncounter);
            if (player is not null) s.Cards[found] = s.Cards[found] with { AssignedTo = player.Id };
            Emit(s, "Deal", $"{e.Definition(s, found).Name} is dealt facedown.", found);
        });
    }
}

// 46031 Life Drain (attachment). Attach to the minion with the highest printed hit points; it activates against you.
// If no minion activated this way, this card gains surge (with no minion in play it is discarded unattached). [star]
// Forced Interrupt: when the attached enemy attacks you, take 2 damage and give the attacking enemy a tough status card.
[Card("46031")]
internal sealed class LifeDrain : CardScript
{
    public override bool RevealsOwnHost => true;

    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].Where(m => !GameEngine.Script(s, m).RefusesAttachments)
            .GroupBy(m => e.Definition(s, m).Health).OrderByDescending(g => g.Key).FirstOrDefault()?.ToList() ?? [];

    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var hosts = AttachmentTargets(e, s, id);
        if (hosts.Count == 0) { e.Surge(s, id); return; }
        if (hosts.Count == 1) { Attach(e, s, id, hosts[0]); return; }
        e.Pause(s, id, "Life Drain: choose a minion with the highest printed hit points.",
            hosts.Select(m => (m, e.TargetName(s, m), new List<Effect> { new(EffectKind.Chosen, id, m) })).ToList());
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        Attach(e, s, effect.SourceId, effect.TargetId!);

    private static void Attach(GameEngine e, GameState s, string id, string host)
    {
        e.AttachEncounterCard(s, id, host);
        e.Prepend(s, new Effect(EffectKind.Activate, host, Detail: "normal"));
    }

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        // Collected as the host's attack is initiated, before the activation exists; the resolve runs once it does.
        if (ev.Kind != EventKind.AttackInitiated || ev.SourceId != s.Cards[id].AttachedTo) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            if (s.Activation is not { Attack: true } a) return;
            e.DamageCharacter(s, s.Player.IdentityId, 2);
            if (s.Cards[id].AttachedTo is {} host) e.GiveTough(s, host);
        });
    }
}

// 46032 The Eye of Sauron (treachery). When Revealed: discard the top 2 cards of your deck (top 3 if Sauron is in
// play). For each resource icon discarded, in the printed order: [energy] 1 threat on the main scheme, [mental]
// discard 1 card from your hand (your choice), [physical] 1 damage to your identity (one instance per icon), [wild]
// exhaust a character you control (the player chooses among ready characters, Bitter Rival precedent).
[Card("46032")]
internal sealed class TheEyeOfSauron : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var count = s.Zones[Zone.Minions].Any(m => s.Cards[m].DefinitionId == "46029") ? 3 : 2;
        var burned = e.DiscardTopOfDeck(s, count);
        var icons = burned.SelectMany(c => e.Definition(s, c).Resources).GroupBy(r => r.Symbol).ToDictionary(g => g.Key, g => g.Sum(r => r.Amount));
        Emit(s, "Discard", $"The Eye of Sauron discarded {burned.Count} card(s).", id);
        int Get(string symbol) => icons.GetValueOrDefault(symbol);
        // The printed order is the resolution order: energy, mental, physical, wild.
        var effects = new List<Effect>();
        if (Get("Energy") > 0) effects.Add(new(EffectKind.AddThreat, id, s.MainScheme.CardId, Get("Energy")));
        for (var i = 0; i < Get("Mental"); i++) effects.Add(new(EffectKind.Chosen, id, Detail: "eye-mental"));
        for (var i = 0; i < Get("Physical"); i++) effects.Add(new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1));
        for (var i = 0; i < Get("Wild"); i++) effects.Add(new(EffectKind.Chosen, id, Detail: "eye-wild"));
        e.Prepend(s, effects.ToArray());
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "eye-mental")
        {
            var hand = s.Zones[Zone.Hand];
            if (hand.Count == 0) return;
            if (hand.Count == 1) { e.Prepend(s, new Effect(EffectKind.DiscardFromHand, id, hand[0])); return; }
            e.Pause(s, id, "The Eye of Sauron: discard a card from your hand.",
                hand.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
            return;
        }
        if (effect.Detail != "eye-wild") return;
        if (effect.TargetId is {} chosen)
        {
            if (s.Cards[chosen].Ready) { Exhaust(s, chosen); Emit(s, "Exhaust", $"The Eye of Sauron exhausted {e.TargetName(s, chosen)}.", id); }
            return;
        }
        var ready = s.Zones[Zone.Identity].Concat(s.Zones[Zone.Allies]).Where(c => s.Cards[c].Ready).ToList();
        if (ready.Count == 0) return;
        if (ready.Count == 1) { Exhaust(s, ready[0]); Emit(s, "Exhaust", $"The Eye of Sauron exhausted {e.TargetName(s, ready[0])}.", id); return; }
        e.Pause(s, id, "The Eye of Sauron: exhaust a character you control.",
            ready.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "eye-wild") })).ToList());
    }
}