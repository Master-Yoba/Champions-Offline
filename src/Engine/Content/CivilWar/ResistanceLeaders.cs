using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56137", "56138", "56139", "56140", "56168", "56169", "56170", "56171")]
internal sealed class ResistanceLeader : CivilWarLeader
{
    internal static string? Shield(GameState s) => s.Zones[Zone.Attachments].FirstOrDefault(c => s.Cards[c].DefinitionId == "56143");
    internal static void ReturnShield(GameEngine e, GameState s)
    {
        if (Shield(s) is not {} shield || s.Cards[shield].AttachedTo == s.Villain.CardId) return;
        s.Cards[shield].AttachedTo = s.Villain.CardId;
        e.GiveTough(s, s.Villain.CardId);
    }
    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (FinalStage(e, s, id)) return;
        var cap = s.Cards[id].DefinitionId is "56137" or "56139";
        var permanent = s.Zones[Zone.EncounterDeck].Single(c => s.Cards[c].DefinitionId == (cap ? "56143" : "56174"));
        e.AttachEncounterCard(s, permanent, id);
        if (cap) e.GiveTough(s, id);
    }
    public override void Activating(GameEngine e, GameState s, string id, Activation a)
    {
        if (!a.Attack || Finesse.Card(s) is not {} finesse || !finesse.Counters.Remove("skill", out var amount)) return;
        a.Amount += amount;
        if (a.EncounterCardId is not {} cause || s.Cards[cause].DefinitionId != "56177") return;
        a.Ranged |= amount >= 1;
        a.Piercing |= amount >= 2;
        a.Overkill |= amount >= 3;
    }
    public override int ActivationAttackBonus(GameEngine e, GameState s, string id) =>
        s.Cards[s.MainScheme.CardId].DefinitionId == "56142b" ? s.Activation?.DefenderId == null ? 2 : 1 : 0;
}

[Card("56143")]
internal sealed class CapsShield : CardScript
{
    public override bool PreventsPiercing(GameState s, string source, string target) => s.Cards[source].AttachedTo == target;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].AttachedTo == target && keyword == Keyword.Retaliate ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Amount <= 0 || ev.TargetId != s.Cards[id].AttachedTo) yield break;
        if (ev.Kind == EventKind.EnemyDamaged && ev.Attack && ev.SourceId == s.Player.IdentityId)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, ev.SourceId)]);
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == s.Villain.CardId)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => ResistanceLeader.ReturnShield(e, s));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => s.Cards[effect.SourceId].AttachedTo = effect.TargetId;
}

[Card("56174")]
internal sealed class Finesse : CardScript
{
    internal static CardInstance? Card(GameState s) =>
        s.Zones[Zone.Attachments].Select(c => s.Cards[c]).FirstOrDefault(c => c.DefinitionId == "56174");
    internal static void Add(GameState s)
    {
        if (Card(s) is {} f) f.Counters["skill"] = Math.Min(3, f.Counters.GetValueOrDefault("skill") + 1);
    }
    public override void OnEncounterRevealed(GameEngine e, GameState s, string id, string revealed)
    {
        if (e.Definition(s, revealed).Type == "treachery") Add(s);
    }
}

[Card("56175")]
internal sealed class ContaminantImmunity : CardScript
{
    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (BoostRevealsCard) e.Prepend(s, new Effect(EffectKind.RevealCard, id));
    }
    public override void InitializeInPlay(GameEngine e, GameState s, string id)
    {
        var status = s.Villain.Status;
        s.Cards[id].Counters["internal:stuns"] = status.StunnedTimes;
        s.Cards[id].Counters["internal:confusions"] = status.ConfusedTimes;
    }
    public override void SweepStatuses(GameEngine e, GameState s, string id)
    {
        var status = s.Villain.Status;
        var counters = s.Cards[id].Counters;
        if (status.StunnedTimes > counters.GetValueOrDefault("internal:stuns") && status.StunCards > 0) status.Stunned = 0;
        else if (status.ConfusedTimes > counters.GetValueOrDefault("internal:confusions") && status.ConfuseCards > 0) status.Confused = 0;
        else return;
        e.Discard(s, id);
        e.GiveTough(s, s.Villain.CardId);
    }
}

[Card("56145")]
internal sealed class SuperSoldierSerum : CardScript
{
    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (BoostRevealsCard) e.Prepend(s, new Effect(EffectKind.RevealCard, id));
    }
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Overkill && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyAttacked && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Discard, id, id)]);
    }
}

[Card("56146", "56147", "56148", "56149", "56176", "56177", "56178", "56179")]
internal sealed class ResistanceEvents : CardScript
{
    public override int AttackDamageInterruptReduction(GameEngine e, GameState s, string id, string target) =>
        s.Cards[id].DefinitionId == "56179" && target == s.Villain.CardId ? Finesse.Card(s)?.Counters.GetValueOrDefault("skill") ?? 0 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id && s.Cards[id].DefinitionId == "56149")
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => ResistanceLeader.ReturnShield(e, s),
                Effects: [new(EffectKind.Activate, s.Villain.CardId, id, Detail: "normal")]);
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var leader = s.Villain.CardId;
        var hero = s.Player.Form == Form.Hero;
        switch (s.Cards[id].DefinitionId)
        {
            case "56146":
                ResistanceLeader.ReturnShield(e, s);
                e.GiveTough(s, leader);
                e.GiveFacedownBoost(s);
                break;
            case "56147" when hero:
                if (ResistanceLeader.Shield(s) is {} shield && s.Cards[shield].AttachedTo == leader)
                    e.Prepend(s, [.. s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(c => new Effect(EffectKind.DamageFriendly, id, c, 2))]);
                else ResistanceLeader.ReturnShield(e, s);
                break;
            case "56148" when !hero: RegistrationEvents.DiscardChoice(e, s, id, Zone.Allies, Zone.Upgrades); break;
            case "56177" when !hero: e.Surge(s, id); break;
            case "56147" or "56148" or "56177":
                e.Prepend(s, new Effect(EffectKind.Activate, leader, id, Detail: "normal"));
                break;
            case "56176":
                s.Player.Status.Stunned = s.Player.Status.Confused = 1;
                Finesse.Add(s);
                break;
            case "56178":
                var cards = s.Zones[Zone.Allies].Concat(s.Zones[Zone.Upgrades]).Concat(s.Zones[Zone.Supports])
                    .Where(c => !e.Definition(s, c).Permanent).ToList();
                var max = cards.Select(c => e.Definition(s, c).Cost).DefaultIfEmpty().Max();
                var choices = cards.Where(c => e.Definition(s, c).Cost == max)
                    .Select(c => (c, "Discard " + e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList();
                choices.Add(("scheme", "Spider-Woman schemes", [new(EffectKind.Activate, leader, id, Detail: "scheme")]));
                e.Pause(s, id, "Choose one.", choices);
                break;
        }
    }
    public override void OnActivationStarted(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId == "56148") a.StunDamaged = true;
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var status = s.Player.Status;
        if (s.Cards[id].DefinitionId == "56178") a.Amount += status.Tough + status.ConfuseCards + status.StunCards;
        else if (status.Stunned == 0) status.Stunned = 1;
        else status.Confused = 1;
    }
}
