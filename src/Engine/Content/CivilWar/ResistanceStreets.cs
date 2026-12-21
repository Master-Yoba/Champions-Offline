using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56180")]
internal sealed class SpiderMan : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        var attacks = GameEngine.EachPlayerEffects(s, id, () => s.Zones[Zone.Attachments].Any(c =>
            s.Cards[c].DefinitionId == "56181" && s.Cards[c].AttachedTo == s.Player.IdentityId)
            ? [new Effect(EffectKind.Activate, id, id, Detail: "attack")] : []);
        e.Prepend(s, [.. attacks, new Effect(EffectKind.Chosen, id, Detail: "find-web")]);
    }
    public override void Activating(GameEngine e, GameState s, string id, Activation a)
    {
        // Stun and other replacements stop the activation before this point.
        if (a.Attack && a.EncounterCardId == id)
            s.Queue.RemoveAll(q => q.SourceId == id && q.Kind == EffectKind.Chosen && q.Detail == "find-web");
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var web = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c => s.Cards[c].DefinitionId == "56181");
        if (web != null) e.DealEncounter(s, web);
        e.ShufflePile(s, s.Villain.Pile);
    }
}

[Card("56181")]
internal sealed class TangledUp : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero ? s.Player.IdentityId : null;
    public override bool CancelsHeroAttacks => true;
    public override bool CancelsHeroThwarts => true;
    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Zones[Zone.Minions].Any(c => s.Cards[c].DefinitionId == "56180")) e.Prepend(s, new Effect(EffectKind.RevealCard, id));
    }
}

[Card("56182", "56183", "56186", "56193", "56197")]
internal sealed class Neighborhood : CardScript
{
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId == "56193" && s.Zones[Zone.Minions].Any(c => e.HasTrait(s, c, "Defender"));
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId == "56183") e.Prepend(s, new Effect(EffectKind.AddThreat, id, id, 2 * GameEngine.PlayerCount(s)));
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "56182": e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2)); break;
            case "56186":
                if (!e.GiveTough(s, s.Villain.CardId)) e.Surge(s, id);
                foreach (var minion in s.Zones[Zone.Minions]) e.GiveTough(s, minion);
                break;
            case "56197":
                if (s.Villain.Health < s.Villain.MaxHealth) e.Heal(s, s.Villain.CardId, 3);
                e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 3));
                break;
        }
    }
}

[Card("56184", "56185", "56189", "56190", "56194", "56195")]
internal sealed class StreetMinion : CardScript
{
    public override bool BoostRevealsCard => true;
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => Resolve(e, s, id, false);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Resolve(e, s, id, true);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Exhaust(s, effect.TargetId!);
    static void Resolve(GameEngine e, GameState s, string id, bool boost)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "56184": s.Player.Status.Stunned = 1; return;
            case "56185": s.Player.Status.Confused = 1; return;
            case "56189": ResistanceAvenger.ExhaustCharacter(e, s, id); return;
            case "56190":
                if (!boost) e.Prepend(s, new Effect(EffectKind.Activate, id, Detail: "normal"));
                return;
        }
        var cloak = s.Cards[id].DefinitionId == "56194";
        if (boost && s.Zones[Zone.Minions].Any(c => s.Cards[c].DefinitionId == (cloak ? "56195" : "56194")))
        {
            if (s.Cards[id].Zone == Zone.Boost) e.Prepend(s, new Effect(EffectKind.RevealCard, id));
            return;
        }
        if (!boost && !cloak && s.Villain.Health < s.Villain.MaxHealth) e.Heal(s, s.Villain.CardId, 2);
        var targets = cloak ? s.Zones[Zone.MainScheme].Concat(s.Zones[Zone.SideSchemes]) : s.Zones[Zone.Allies].Prepend(s.Player.IdentityId);
        var options = targets.Select(c => (c, e.TargetName(s, c), new List<Effect> {
            new(cloak ? EffectKind.AddThreat : EffectKind.DamageFriendly, id, c, boost ? 1 : 2) })).ToList();
        e.Pause(s, id, cloak ? "Choose a scheme." : "Choose a character to take damage.", options);
    }
}

[Card("56191")]
internal sealed class ResistanceFighter : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e, GameState s, string id) => [.. s.Zones[Zone.Minions]];
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && s.Cards[source].AttachedTo == target ? 4 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Stalwart && s.Cards[source].AttachedTo == target ? 1 : 0;
    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var choices = s.Zones[Zone.Minions].Where(c => GameEngine.EngagedWithYou(s, c))
            .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.AttachEncounter, id, c) })).ToList();
        if (choices.Count > 0) e.Pause(s, id, "Choose an engaged minion.", choices);
    }
}

[Card("56196")]
internal sealed class Darkforce : CardScript
{
    public override void InitializeInPlay(GameEngine e, GameState s, string id) => e.GiveTough(s, s.Villain.CardId);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemySchemed && ev.SourceId == s.Cards[id].AttachedTo && ev.Amount > 0)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Discard, id, id)]);
    }
}
