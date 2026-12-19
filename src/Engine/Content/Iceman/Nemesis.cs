using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Iceman;

// Iceman's obligation and his nemesis set (C20.1).

// 46024 Hot-Headed (obligation). Give to the Bobby Drake player (the identity match resolves it from his perspective).
// Forced Response: after you attach a Frostbite upgrade to an enemy, take 1 damage. Alter-Ego Response: after you make
// a basic recovery, discard this card (optional).
[Card("46024")]
internal sealed class HotHeaded : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports);
        s.Cards[id].Ready = true;
        e.EntersPlay(s, id);
    }

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        // "After you attach": the card that caused the attachment is controlled by the Bobby Drake player; a copy
        // another player's ability attached is not his.
        if (ev.Kind == EventKind.FrostbiteAttached && ev.SourceId is {} source && s.Zones[Zone.Supports].Contains(id))
        {
            var owner = s.Cards[id].OwnerId;
            if ((s.Cards[source].ControllerId ?? s.Cards[source].OwnerId) == owner)
                yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
                {
                    var player = s.Players.FirstOrDefault(p => p.Id == owner);
                    if (player is not null) e.DamageCharacter(s, player.IdentityId, 1);
                });
        }
        // "After you make a basic recovery": the obligation stays in the play area; its owner in alter-ego form answers.
        if (ev.Kind == EventKind.Recovered && ev.SourceId == s.Player.IdentityId && s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id))
            yield return new(id, AbilityType.Response, Offer: ("Hot-Headed: discard it?", "discard", "Discard Hot-Headed"), Effects: [new(EffectKind.Chosen, id, Detail: "hot-discard")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "hot-discard") e.Discard(s, effect.SourceId);
    }
}

// 46025 Pyro: Quickstrike (data). His attacks deal indirect damage (the attacked player divides his ATK among the
// characters they control).
[Card("46025")]
internal sealed class Pyro : CardScript
{
    public override bool AttackDealsIndirect(GameEngine e, GameState s, string id) => true;
}

// 46026 Playing with Fire: When Defeated: the player who defeated this scheme discards the top 3 cards of their deck
// and takes 1 indirect damage for each resource icon discarded this way.
[Card("46026")]
internal sealed class PlayingWithFire : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.SchemeDefeated || ev.TargetId != id) yield break;
        var player = DefeatingPlayer(s, ev.SourceId);
        if (player is null) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            AsPlayer(s, s.Players.IndexOf(player), () =>
            {
                var burned = e.DiscardTopOfDeck(s, 3);
                var icons = burned.Sum(c => e.Definition(s, c).Resources.Sum(r => r.Amount));
                Emit(s, "Discard", $"Playing with Fire burned {burned.Count} card(s) ({icons} resource icon(s)).", id);
                if (icons > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: icons));
            }));
    }

    // The scheme's defeater, named by the defeat's source (an identity or a card it controls).
    internal static PlayerState? DefeatingPlayer(GameState s, string? source) => source is null ? null
        : s.Players.FirstOrDefault(p => p.IdentityId == source)
        ?? (s.Cards.TryGetValue(source, out var card) ? s.Players.FirstOrDefault(p => p.Id == (card.ControllerId ?? card.OwnerId)) : null);
}

// 46027 Pyro's Flamethrower: attach to Pyro, or gain surge. [star] Forced Interrupt: when Pyro attacks you, discard
// the top card of your deck; Pyro gets +1 ATK for this attack for each resource icon on that card.
[Card("46027")]
internal sealed class PyrosFlamethrower : CardScript
{
    public override bool RevealsOwnHost => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.Minions].FirstOrDefault(m => s.Cards[m].DefinitionId == "46025") is {} pyro)
        {
            e.AttachEncounterCard(s, id, pyro);
            return;
        }
        e.Surge(s, id);
    }

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        // Collected as the attack is initiated, before the activation exists; the resolve runs once it does.
        if (ev.Kind != EventKind.AttackInitiated || ev.SourceId != s.Cards[id].AttachedTo) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            if (s.Activation is not { Attack: true } a) return;
            var burned = e.DiscardTopOfDeck(s, 1);
            var icons = burned.Sum(c => e.Definition(s, c).Resources.Sum(r => r.Amount));
            Emit(s, "Discard", $"Pyro's Flamethrower discarded {burned.Count} card(s) ({icons} resource icon(s)).", id);
            if (icons > 0) a.Amount += icons;
        });
    }
}

// 46028 Burn!: When Revealed: discard the top 2 cards of your deck (3 if Pyro is in play); take 1 indirect damage for
// each resource icon discarded. [star] Boost: discard the top card of your deck; this card gets +1 boost icon for each
// resource icon on that card (added to this activation's amount, the boost count itself stays printed).
[Card("46028")]
internal sealed class Burn : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var count = s.Zones[Zone.Minions].Any(m => s.Cards[m].DefinitionId == "46025") ? 3 : 2;
        var burned = e.DiscardTopOfDeck(s, count);
        var icons = burned.Sum(c => e.Definition(s, c).Resources.Sum(r => r.Amount));
        Emit(s, "Discard", $"Burn! discarded {burned.Count} card(s) ({icons} resource icon(s)).", id);
        if (icons > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: icons));
    }

    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var burned = e.DiscardTopOfDeck(s, 1);
        var icons = burned.Sum(c => e.Definition(s, c).Resources.Sum(r => r.Amount));
        Emit(s, "Discard", $"Burn!'s boost discarded {burned.Count} card(s) ({icons} resource icon(s)).", id);
        if (icons > 0) a.Amount += icons;
    }
}