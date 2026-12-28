using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("57013", "57017", "57018", "57019", "57022", "57027", "57028")]
internal sealed class SynthezoidRegistrationMinion : CardScript
{
    public override bool BoostRevealsCard => true;
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => Resolve(e, s, id, false);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Resolve(e, s, id, true);
    static void Resolve(GameEngine e, GameState s, string id, bool boost)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "57013" when !boost:
                e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
                break;
            case "57017":
                s.Player.Status.Stunned = 1;
                break;
            case "57018":
                s.Player.Status.Confused = 1;
                break;
            case "57019":
                var damage = boost ? 1 : 2;
                var targets = s.Zones[Zone.Allies].Prepend(s.Player.IdentityId)
                    .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.DamageFriendly, id, c, damage) })).ToList();
                if (targets.Count == 1) e.Prepend(s, [.. targets[0].Item3]);
                else if (targets.Count > 1) e.Pause(s, id, "Choose a character to take damage.", targets);
                break;
            case "57022" when !boost:
                e.Prepend(s, new Effect(EffectKind.Activate, id, id, Detail: "normal"));
                break;
            case "57027" when !boost:
                var types = e.DiscardTopOfDeck(s, 3).Select(c => e.Definition(s, c).Type).Distinct().Count();
                if (types > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: types));
                break;
            case "57028" when !boost:
                var threat = e.DiscardTopOfDeck(s, 3).Select(c => e.Definition(s, c).Type).Distinct().Count();
                if (threat > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, threat));
                break;
        }
    }
}

[Card("57014", "57015", "57020", "57025", "57030")]
internal sealed class SynthezoidRegistrationTreachery : CardScript
{
    public override bool BoostRevealsCard => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "57014":
                e.GiveTough(s, s.Villain.CardId);
                foreach (var minion in s.Zones[Zone.Minions]) e.GiveTough(s, minion);
                break;
            case "57015":
                if (e.DiscardUntil(s, d => d.Type == "minion") is not {} minionCard) return;
                var d = e.Definition(s, minionCard);
                if (s.Player.Form == Form.Hero && d.Attack > 0)
                    e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, d.Attack));
                if (s.Player.Form == Form.AlterEgo && d.Scheme > 0)
                    e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, d.Scheme));
                break;
            case "57020":
                if (s.Zones[Zone.Minions].Count == 0)
                    e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "normal", Optional: true));
                else
                    e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => s.Zones[Zone.Minions]
                        .Where(c => GameEngine.EngagedWithYou(s, c)).Select(c => new Effect(EffectKind.Activate, c, id, Detail: "normal")))]);
                break;
            case "57025":
                // Cooperative mode: "attacks your leader" cannot be resolved, so the alternate effect resolves.
                e.GiveTough(s, s.Villain.CardId);
                e.GiveFacedownBoost(s);
                break;
            case "57030":
                var cards = s.Zones[Zone.Allies].Concat(s.Zones[Zone.Upgrades]).Concat(s.Zones[Zone.Supports])
                    .Where(c => !e.Definition(s, c).Permanent).ToList();
                if (cards.Count == 0) { e.Surge(s, id); return; }
                var max = cards.Max(c => e.Definition(s, c).Cost);
                var choices = cards.Where(c => e.Definition(s, c).Cost == max)
                    .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList();
                if (choices.Count == 1) e.Prepend(s, [.. choices[0].Item3]);
                else e.Pause(s, id, "Choose the highest-cost card to discard.", choices);
                break;
        }
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "57014": e.GiveTough(s, a.EnemyId); break;
            case "57025": e.GiveBoostCard(s, a); break;
            case "57030": RegistrationEvents.DiscardChoice(e, s, id, Zone.Upgrades); break;
        }
    }
}

[Card("57023", "57024")]
internal sealed class TaskmasterGear : CardScript
{
    public override string AttachmentTarget(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].FirstOrDefault(c => s.Cards[c].DefinitionId == "57022") ?? s.Villain.CardId;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].DefinitionId == "57023" && s.Cards[source].AttachedTo == target && keyword == Keyword.Piercing ? 1 : 0;
    public override int EnemyDamageReduction(GameEngine e, GameState s, string id, string target) =>
        s.Cards[id].DefinitionId == "57024" && s.Cards[id].AttachedTo == target ? 1 : 0;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id) && e.CanPaySymbols(s, ["Mental", "Physical"]);
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override string? AbilityRequiredSymbol => "Mental,Physical";
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) => e.Discard(s, id);
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        "Spend Mental and Physical resources: discard this card";
}

[Card("57029")]
internal sealed class MadJacksPlatform : CardScript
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

[Card("57016", "57021", "57026", "57031", "57059")]
internal sealed class SynthezoidSideScheme : CardScript
{
    public override void OnEncounterRevealed(GameEngine e, GameState s, string id, string revealed)
    {
        if (s.Cards[id].DefinitionId is not ("57016" or "57059")) return;
        if (e.Definition(s, revealed).Type != "minion") return;
        if (s.LastingEffects.Any(x => x.SourceId == id && x.TargetId == id && x.Until == Expiry.EndOfRound)) return;
        GameEngine.AddLastingEffect(s, new(LastingKind.Ability, id, 1, Expiry.EndOfRound, id));
        e.Surge(s, revealed);
    }
    public override bool ThreatRemovalBlocked(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId == "57021" && s.Zones[Zone.Minions].Any(c => e.HasTrait(s, c, "Thunderbolt"));
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id && s.Cards[id].DefinitionId is "57026" or "57031")
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        switch (s.Cards[effect.SourceId].DefinitionId)
        {
            case "57026":
                e.GiveTough(s, s.Villain.CardId);
                e.GiveFacedownBoost(s);
                break;
            case "57031":
                GameEngine.EachPlayer(s, effect.SourceId, () => e.DiscardTopOfDeck(s, 8));
                break;
        }
    }
}
