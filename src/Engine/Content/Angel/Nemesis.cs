using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Angel;

[Card("42024")]
internal sealed class Influence : CardScript
{
    public override bool AbilityExhausts => false;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        e.AttachEncounterCard(s, id, s.Player.IdentityId);
        if (AngelHero.Death(s)) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
        else if (GameEngine.CanChangeFormByEffect(s)) e.ChangeFace(s, "42001c");
    }
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Cards[id].AttachedTo == s.Player.IdentityId;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        AsPlayer(s, s.FirstPlayer, () => e.DealEncounter(s));
        e.Discard(s, id);
    }
}

[Card("42025", "42028")]
internal sealed class Harpoon : CardScript
{
    public override int ActivationAttackBonus(GameEngine e, GameState s, string id) =>
        s.Activation is { } a && e.HasTrait(s, a.TargetId, "Aerial") ? 1 : 0;
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => WhenRevealed(e, s, id);
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var deck = s.Zones[Zone.PlayerDeck];
        var index = deck.FindIndex(c => e.Definition(s, c).Type == "event");
        var discarded = e.DiscardTopOfDeck(s, index < 0 ? deck.Count : index + 1);
        if (discarded.LastOrDefault() is not {} card || e.Definition(s, card).Type != "event") return;
        e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: e.Definition(s, card).Cost));
        if (s.Cards[id].DefinitionId == "42028" && e.HasTrait(s, card, "Aerial")) e.Surge(s, id);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId == "42028") e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 2));
    }
}

[Card("42026")]
internal sealed class HookLineAndSinker : CardScript
{
    public override bool AttackDealsIndirect(GameEngine e, GameState s, string id) =>
        s.Activation is {} a && e.HasTrait(s, a.EnemyId, "Brute");
    public override void AfterIndirectDamage(GameEngine e, GameState s, string id, string target)
    {
        if (s.Cards[target].Ready) Exhaust(s, target);
    }
}

[Card("42027")]
internal sealed class HarpoonsHarpoon : CardScript
{
    public override bool RevealsOwnHost => true;
    static string? Host(GameState s) => s.Zones[Zone.Minions].FirstOrDefault(c => s.Cards[c].DefinitionId == "42025");
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Host(s) is {} host) { e.AttachEncounterCard(s, id, host); return; }
        var card = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard])
            .FirstOrDefault(c => s.Cards[c].DefinitionId == "42025");
        if (card is null) { e.Surge(s, id); return; }
        Move(s, card, Zone.Resolving);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
        e.Prepend(s, new Effect(EffectKind.RevealCard, card), new Effect(EffectKind.Chosen, id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (Host(s) is {} host) e.AttachEncounterCard(s, effect.SourceId, host);
        else e.Surge(s, effect.SourceId);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.IndirectDamage, id, Amount: 2)]);
    }
}
