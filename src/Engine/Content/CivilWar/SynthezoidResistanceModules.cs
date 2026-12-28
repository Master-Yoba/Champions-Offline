using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("57055", "57056", "57057", "57060", "57061", "57065", "57069", "57070")]
internal sealed class SynthezoidResistanceMinion : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && s.Cards[source].DefinitionId == "57056" && keyword is Keyword.Piercing or Keyword.Ranged ? 1 : 0;

    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => WhenRevealed(e, s, id);

    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "57055":
                e.GiveTough(s, s.Villain.CardId);
                break;
            case "57056":
                RegistrationEvents.DiscardChoice(e, s, id, Zone.Upgrades);
                break;
            case "57057":
                RegistrationEvents.DiscardChoice(e, s, id, Zone.Supports);
                break;
            case "57060":
                if (s.Player.Status.Stunned == 0) s.Player.Status.Stunned = 1;
                else e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
                break;
            case "57061":
                if (s.Player.Status.Confused == 0) s.Player.Status.Confused = 1;
                else e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
                break;
            case "57065":
                // RRG v1.8 errata (p. 70): Moon Knight (#65) is "(Limit once per phase.)"
                if (s.LastingEffects.Any(x => x.SourceId == id && x.TargetId == id && x.Until == Expiry.EndOfPhase)) return;
                GameEngine.AddLastingEffect(s, new(LastingKind.Ability, id, 1, Expiry.EndOfPhase, id));
                var treachery = GameEngine.EncounterPile(s, Zone.EncounterDiscard, s.Villain.Pile)
                    .LastOrDefault(c => e.Definition(s, c).Type == "treachery");
                if (treachery != null) e.Prepend(s, new Effect(EffectKind.RepeatReveal, treachery));
                break;
            case "57069" or "57070":
                if (e.HasTrait(s, s.Player.IdentityId, "Hunted"))
                    e.Prepend(s, new Effect(EffectKind.Activate, id, id, Detail: "normal"));
                else
                    e.DiscardTopOfDeck(s, 2);
                break;
        }
    }
}

[Card("57066")]
internal sealed class CrescentDart : CardScript
{
    public override string AttachmentTarget(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].FirstOrDefault(c => s.Cards[c].DefinitionId == "57065") ?? s.Villain.CardId;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].AttachedTo == target && keyword is Keyword.Piercing or Keyword.Ranged ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Discard, id, id)]);
    }
}

[Card("57062", "57067", "57071")]
internal sealed class SynthezoidResistanceTreachery : CardScript
{
    public override bool BoostRevealsCard => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "57062":
                if (e.RandomDiscard(s) is {} discarded && e.Definition(s, discarded).Cost is var cost and > 0)
                    e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: cost));
                break;
            case "57067":
                s.Cards[s.Player.IdentityId].Ready = false;
                e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
                break;
            case "57071":
                var types = e.DiscardTopOfDeck(s, 3).Select(c => e.Definition(s, c).Type).Distinct().Count();
                if (types == 0) return;
                if (s.Player.Form == Form.AlterEgo)
                    e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, types));
                else
                    e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: types));
                break;
        }
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "57062":
                if (s.Zones[Zone.Hand].Count > 0)
                    e.Pause(s, id, "Choose a card to discard.", s.Zones[Zone.Hand]
                        .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
                break;
            case "57067":
                s.Cards[s.Player.IdentityId].Ready = false;
                break;
        }
    }
}

[Card("57063")]
internal sealed class Spellcasting : CardScript
{
    public override bool CancelsPlayedCards => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports);
        s.Cards[id].Ready = true;
        e.EntersPlay(s, id);
        Emit(s, "Obligation", "Spellcasting stays in your play area.", id);
    }
}

[Card("57072")]
internal sealed class BloodDebt : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports);
        s.Cards[id].Ready = true;
        e.EntersPlay(s, id);
        Emit(s, "Obligation", "Blood Debt stays in your play area.", id);
    }
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        s.Players.Any(p => p.IdentityId == target && s.ZonesOf(s.Players.IndexOf(p))[Zone.Supports].Contains(source))
            ? ["Hunted"] : [];
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        e.DiscardTopOfDeck(s, 8);
        e.Discard(s, id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        "Discard the top 8 cards of your deck: discard Blood Debt";
}

[Card("57064", "57068", "57073")]
internal sealed class SynthezoidResistanceSideScheme : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (s.Cards[id].DefinitionId)
        {
            case "57064":
                if (s.Zones[Zone.Hand].Count > 0)
                    e.Pause(s, id, "Choose a card to discard.", s.Zones[Zone.Hand]
                        .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
                break;
            case "57068":
                if (e.DiscardUntil(s, d => d.Type == "treachery") is {} treachery)
                    e.Prepend(s, new Effect(EffectKind.RepeatReveal, treachery));
                break;
            case "57073":
                var debt = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard])
                    .FirstOrDefault(c => s.Cards[c].DefinitionId == "57072");
                if (debt != null) e.DealEncounter(s, debt);
                e.ShufflePile(s, s.Villain.Pile);
                break;
        }
    }
}
