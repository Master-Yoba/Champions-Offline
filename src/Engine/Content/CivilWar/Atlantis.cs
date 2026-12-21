using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.CivilWar;

[Card("56160", "56163")]
internal sealed class Namor : CardScript
{
    internal static string Target(GameState s) =>
        s.Zones[Zone.Minions].FirstOrDefault(c => s.Cards[c].DefinitionId == "56160") ?? s.Villain.CardId;
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => WhenRevealed(e, s, id);
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, new Effect(EffectKind.Activate, Target(s), id, Detail: "normal"));
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.GiveBoostCard(s, a);
}

[Card("56161")]
internal sealed class NeptunesTrident : GreenGoblin.RemoveAttachment
{
    protected override string Symbols => "Energy,Physical";
    public override string AttachmentTarget(GameEngine e, GameState s, string id) => Namor.Target(s);
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].AttachedTo == target && keyword == Keyword.Piercing ? 1 : 0;
}

[Card("56162")]
internal sealed class HornOfProteus : GreenGoblin.RemoveAttachment
{
    protected override string Symbols => "Mental,Physical";
    public override string AttachmentTarget(GameEngine e, GameState s, string id) => Namor.Target(s);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeInitiated && ev.SourceId == s.Cards[id].AttachedTo)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => e.GiveTough(s, ev.SourceId!));
    }
}

[Card("56164")]
internal sealed class RulerOfAtlantis : CardScript
{
    public override bool BlocksDamageTo(GameEngine e, GameState s, string id, string target) =>
        s.Zones[Zone.Minions].Contains(target) && e.HasTrait(s, target, "Atlantis");
}

[Card("56165", "56166", "56167")]
internal sealed class Atlanteans : CardScript
{
    static int Discard(GameEngine e, GameState s, int count) =>
        e.DiscardTopOfDeck(s, count).Select(c => e.Definition(s, c).Type).Distinct().Count();
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) => Discard(e, s, 3);
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var amount = Discard(e, s, 3);
        if (amount > 0) e.Prepend(s, s.Player.Form == Form.Hero ? new Effect(EffectKind.IndirectDamage, id, Amount: amount) :
            new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, amount));
    }
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id) =>
        s.Cards[id].Counters["acceleration"] = Discard(e, s, GameEngine.PlayerCount(s));
    public override int AccelerationIcons(GameEngine e, GameState s, string id) => s.Cards[id].Counters.GetValueOrDefault("acceleration");
}
