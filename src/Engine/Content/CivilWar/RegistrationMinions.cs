using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56073", "56074", "56075", "56078", "56079", "56083", "56087", "56088", "56109", "56112", "56113")]
internal sealed class RegistrationMinion : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && s.Cards[source].DefinitionId == "56087" && keyword == Keyword.Piercing ? 1 : 0;
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => Resolve(e, s, id, false);
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Resolve(e, s, id, true);
    internal static string? Shield(GameEngine e, GameState s) =>
        GameEngine.EncounterPile(s, Zone.EncounterDiscard, s.Villain.Pile).LastOrDefault(c =>
            e.Definition(s, c).Type == "minion" && e.Definition(s, c).Traits.Contains("S.H.I.E.L.D"));
    static void Resolve(GameEngine e, GameState s, string id, bool boost)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "56073": e.GiveTough(s, s.Villain.CardId); break;
            case "56074": e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 1)); break;
            case "56075": e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)); break;
            case "56078":
                if (!boost && s.Player.Status.Confused > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
                else s.Player.Status.Confused = 1;
                break;
            case "56079":
                if (!boost && s.Player.Status.Stunned > 0) e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: 2));
                else s.Player.Status.Stunned = 1;
                break;
            case "56083":
                var decoy = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard])
                    .FirstOrDefault(c => s.Cards[c].DefinitionId == "56084");
                if (decoy != null && !s.Zones[Zone.Attachments].Any(c => s.Cards[c].DefinitionId == "56084" && s.Cards[c].AttachedTo == id))
                    e.AttachEncounterCard(s, decoy, id);
                e.ShufflePile(s, s.Villain.Pile);
                break;
            case "56087": e.Prepend(s, new Effect(EffectKind.Activate, id, Detail: "normal")); break;
            case "56088" or "56113": RegistrationEvents.DiscardChoice(e, s, id, Zone.Upgrades); break;
            case "56112": RegistrationEvents.DiscardChoice(e, s, id, Zone.Allies); break;
            case "56109":
                if (boost) e.PutMinionIntoPlay(s, id);
                else if (Shield(e, s) is {} soldier) e.PutMinionIntoPlay(s, soldier);
                break;
        }
    }
}

[Card("56080")]
internal sealed class Drafted : CardScript
{
    public override bool RevealsOwnHost => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (e.DiscardUntil(s, d => d.Type == "minion") is not {} minion) return;
        Move(s, minion, Zone.Resolving);
        e.Prepend(s, new Effect(EffectKind.RevealCard, minion), new(EffectKind.Chosen, id, minion));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.Minions].Contains(effect.TargetId!)) e.AttachEncounterCard(s, effect.SourceId, effect.TargetId!);
    }
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        s.Cards[source].AttachedTo == target ? ["Avenger"] : [];
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        s.Cards[source].AttachedTo == target && stat == Stat.HitPoints ? 2 : 0;
}

[Card("56076", "56081", "57058")]
internal sealed class MightyAvengers : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var reveals = s.Zones[Zone.Minions].Where(m => e.Definition(s, m).Text.Contains("When Revealed", StringComparison.OrdinalIgnoreCase))
            .Select(m => new Effect(EffectKind.RepeatReveal, m)).ToArray();
        if (reveals.Length == 0) e.Surge(s, id);
        else e.Prepend(s, reveals);
    }
}

[Card("56077")]
internal sealed class EarthsMightiestHeroes : CardScript
{
    public override string? GrantedTeamwork(GameEngine e, GameState s, string source, string target) =>
        e.HasTrait(s, target, "Avenger") ? s.Zones[Zone.Minions].Where(m => m != target && e.HasTrait(s, m, "Avenger"))
            .Select(m => e.Definition(s, m).Rules.Get(Keyword.Teamwork)?.Detail).FirstOrDefault(t => t != null) : null;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword)
    {
        if (!s.Zones[Zone.Minions].Contains(target) || !e.HasTrait(s, target, "Avenger")) return 0;
        return s.Zones[Zone.Minions].Where(m => m != target && e.HasTrait(s, m, "Avenger"))
            .SelectMany(m => e.Definition(s, m).Rules.Keywords).Where(k => k.Kind == keyword).Sum(k => Math.Max(1, k.Value));
    }
}

[Card("56105")]
internal sealed class CapeKiller : CardScript
{
    public override void Activating(GameEngine e, GameState s, string id, Activation a)
    {
        if (a.Attack && e.HasTrait(s, a.TargetId, "Unregistered")) a.Amount += 2;
    }
}

[Card("56106", "56114")]
internal sealed class UnregisteredSuper : Kang.KangObligation
{
    protected override bool Pays(GameEngine e, GameState s, string card) =>
        e.Definition(s, card).SetCode == e.Catalog.Definitions[e.Identity(s).HeroFace].SetCode;
    protected override string CostText => "an identity-specific card";
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        s.Players.Any(p => p.IdentityId == target && s.ZonesOf(s.Players.IndexOf(p))[Zone.Supports].Contains(source))
            ? ["Unregistered"] : [];
}

[Card("56097b", "56120")]
internal sealed class UnregisteredIdentities : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        s.Players.Any(p => p.IdentityId == target && (p.Form == Form.Hero || s.Cards[source].DefinitionId == "56120"))
            ? ["Unregistered"] : [];
    public override void OnEncounterRevealed(GameEngine e, GameState s, string id, string revealed)
    {
        if (s.Cards[id].DefinitionId != "56097b") return;
        var all = s.Cards[revealed].DefinitionId == "56120";
        if (!all && s.Cards[revealed].DefinitionId is not ("56106" or "56114")) return;
        var recipient = s.Player;
        e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => s.Player.Form == Form.Hero && (all || s.Player == recipient)
            ? [new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2)] : [])]);
    }
}
