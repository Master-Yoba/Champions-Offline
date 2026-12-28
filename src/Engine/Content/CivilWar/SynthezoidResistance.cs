using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("57040", "57041", "57042", "57043")]
internal sealed class VisionLeader : CivilWarLeader
{
    internal const string Dense = "57046a";
    internal const string Intangible = "57046b";

    internal static string? MassForm(GameState s) =>
        s.Zones[Zone.Attachments].FirstOrDefault(c => s.Cards[c].DefinitionId is Dense or Intangible);
    internal static bool IsDense(GameState s) =>
        MassForm(s) is {} id && s.Cards[id].DefinitionId == Dense;
    internal static bool IsIntangible(GameState s) =>
        MassForm(s) is {} id && s.Cards[id].DefinitionId == Intangible;

    internal static bool FlipMassForm(GameEngine e, GameState s, string? targetFace = null)
    {
        if (MassForm(s) is not {} id) return false;
        var current = s.Cards[id].DefinitionId;
        var next = targetFace ?? (current == Dense ? Intangible : Dense);
        if (current == next) return false;
        e.FlipEncounter(s, id, next);
        return true;
    }

    public override void OnStageEntered(GameEngine e, GameState s, string id)
    {
        if (FinalStage(e, s, id)) return;
        var form = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard])
            .FirstOrDefault(c => s.Cards[c].DefinitionId is Dense or Intangible);
        if (form != null)
        {
            s.Cards[form] = s.Cards[form] with { DefinitionId = Dense };
            e.AttachEncounterCard(s, form, id);
        }
        e.ShufflePile(s, s.Villain.Pile);
    }

    public override bool UsesVillainPhaseStepOne => true;
    public override void AfterVillainPhaseStepOne(GameEngine e, GameState s, string id) =>
        FlipMassForm(e, s);
}

[Card("57046a", "57046b")]
internal sealed class VisionMassForm : CardScript
{
    public override int EnemyDamageReduction(GameEngine e, GameState s, string id, string target) =>
        s.Cards[id].DefinitionId == VisionLeader.Intangible && s.Cards[id].AttachedTo == target ? 1 : 0;
}

internal abstract class VisionGear : MadTitansShadow.BasicAttackDiscard
{
    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.Prepend(s, new Effect(EffectKind.RevealCard, id));
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id);
        VisionLeader.FlipMassForm(e, s);
        return false;
    }
}

[Card("57047")]
internal sealed class SolarGem : VisionGear
{
    protected override string Symbols => "Energy,Physical";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        On(s, source, target) && keyword == Keyword.Stalwart ? 1 : 0;
}

[Card("57048")]
internal sealed class VisionsCape : VisionGear
{
    protected override string Symbols => "Energy,Mental";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        On(s, source, target) && keyword == Keyword.Retaliate ? 1 : 0;
}

[Card("57049")]
internal sealed class MassIncrease : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.DamageWouldBeDealt || !ev.Attack || ev.Amount <= 0 ||
            s.Cards[id].AttachedTo != ev.TargetId || !VisionLeader.IsDense(s)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, Resolve: () =>
        {
            if (ev.SourceId is {} attacker)
            {
                if (attacker == s.Player.IdentityId) s.Player.Status.Stunned = 1;
                else if (s.Cards.TryGetValue(attacker, out var ally) && s.Zones[Zone.Allies].Contains(attacker))
                    ally.Status.Stunned = 1;
            }
            e.Discard(s, id);
        });
    }
}

[Card("57050")]
internal sealed class DensityControl : CardScript
{
    public override void OnActivationStarted(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].AttachedTo != a.EnemyId) return;
        var target = a.Attack ? VisionLeader.Dense : VisionLeader.Intangible;
        if (VisionLeader.FlipMassForm(e, s, target)) e.Discard(s, id);
    }
}

[Card("57051", "57052", "57053", "57054")]
internal sealed class VisionLeaderEvent : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "57051":
                e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "normal"));
                break;
            case "57052":
                var chars = s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready)
                    .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "strike") })).ToList();
                if (chars.Count == 0)
                {
                    if (VisionLeader.IsIntangible(s)) VisionLeader.FlipMassForm(e, s, VisionLeader.Dense);
                }
                else if (chars.Count == 1) e.Prepend(s, [.. chars[0].Item3]);
                else e.Pause(s, id, "Choose a character to exhaust.", chars);
                break;
            case "57053":
                if (VisionLeader.IsIntangible(s))
                {
                    RegistrationEvents.DiscardChoice(e, s, id, Zone.Upgrades);
                }
                else
                {
                    var upgrades = s.Zones[Zone.Upgrades].Where(c => s.Cards[c].Ready)
                        .Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "phase") })).ToList();
                    if (upgrades.Count == 0)
                    {
                        if (VisionLeader.IsDense(s)) VisionLeader.FlipMassForm(e, s, VisionLeader.Intangible);
                    }
                    else if (upgrades.Count == 1) e.Prepend(s, [.. upgrades[0].Item3]);
                    else e.Pause(s, id, "Choose an upgrade to exhaust.", upgrades);
                }
                break;
        }
    }
    public override void OnActivationStarted(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId != "57051") return;
        if (a.Attack && VisionLeader.IsDense(s) || !a.Attack && VisionLeader.IsIntangible(s)) a.Amount++;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "strike":
                if (effect.TargetId is {} target)
                {
                    s.Cards[target].Ready = false;
                    if (VisionLeader.IsDense(s)) e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, target, 2));
                }
                if (VisionLeader.IsIntangible(s)) VisionLeader.FlipMassForm(e, s, VisionLeader.Dense);
                break;
            case "phase":
                if (effect.TargetId is {} upgrade) s.Cards[upgrade].Ready = false;
                if (VisionLeader.IsDense(s)) VisionLeader.FlipMassForm(e, s, VisionLeader.Intangible);
                break;
            case "defeated":
                if (s.Player.Status.Confused == 0) s.Player.Status.Confused = 1;
                else s.Player.Status.Stunned = 1;
                break;
        }
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id && s.Cards[id].DefinitionId == "57054")
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "defeated")]);
    }
}
