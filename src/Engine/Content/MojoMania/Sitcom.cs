using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MojoMania;

[Card("39060")]
internal sealed class MojoInTheMiddle : Show
{
    public override int AccelerationIcons(GameEngine e, GameState s, string id) =>
        GameEngine.AreaPlayers(s).Sum(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Supports].Count(c => e.Definition(s, c).Type == "obligation"));
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.ObligationDiscarded)
            yield return new(id, AbilityType.Response, Offer: ("Mojo in the Middle: draw a card?", "draw", "Draw"),
                Effects: [new(EffectKind.Draw, id, Amount: 1)]);
    }
}

[Card("39062","39063")]
internal class SitcomObligation : CardScript
{
    public override bool AbilityExhausts => false;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports);
        e.EntersPlay(s, id);
    }
    public override int PlayCostModifier(GameEngine e, GameState s, string source, string card) =>
        s.Cards[source].DefinitionId == "39062" && e.Definition(s, card).Type == "upgrade" ? 2 : 0;
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        s.Cards[source].DefinitionId == "39063" && stat == Stat.AllyLimit ? -2 : 0;
    static IEnumerable<string> ReadyCharacters(GameState s) =>
        s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c => s.Cards[c].Ready);
    static IEnumerable<string> Supports(GameEngine e, GameState s) =>
        s.Zones[Zone.Supports].Where(c => e.Definition(s, c).Type == "support");
    static IEnumerable<string> Upgrades(GameEngine e, GameState s) =>
        s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Hand]).Where(c => e.Definition(s, c).Type == "upgrade" && e.Discardable(s, c));
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Cards[id].DefinitionId switch
        {
            "39061" => s.Cards[s.Player.IdentityId].Ready && Supports(e, s).All(c => s.Cards[c].Ready),
            "39062" => Upgrades(e, s).Any(),
            "39063" => ReadyCharacters(s).Count() >= 2,
            "39064" => s.Zones[Zone.Hand].Count(c => e.Discardable(s, c)) >= 3,
            _ => s.Cards[s.Player.IdentityId].Ready && s.Player.Status.Confused > 0
        };

    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "39061":
                foreach (var c in Supports(e, s).Prepend(s.Player.IdentityId)) Exhaust(s, c);
                break;
            case "39062":
                e.Pause(s, id, "Discard an upgrade.", Upgrades(e, s).Select(c => (c, e.Definition(s, c).Name,
                    new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "upgrade") })).ToList());
                return;
            case "39063":
                e.PauseMulti(s, id, "Exhaust two characters.", ReadyCharacters(s).Select(c => (c, e.Definition(s, c).Name,
                    new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "exhaust") })).ToList(), 2, 2);
                return;
            case "39064":
                e.PauseMulti(s, id, "Discard three cards.", s.Zones[Zone.Hand].Where(c => e.Discardable(s, c))
                    .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList(), 3, 3);
                return;
            default:
                Exhaust(s, s.Player.IdentityId);
                s.Player.Status.Confused--;
                break;
        }
        e.Discard(s, id);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        var id = x.SourceId;
        switch (x.Detail)
        {
            case "exhaust": Exhaust(s, x.TargetId!); return;
            case "upgrade":
                if (s.Cards[x.TargetId!].Zone == Zone.Hand) Move(s, x.TargetId!, Zone.PlayerDiscard);
                else e.Discard(s, x.TargetId!);
                if (s.Zones[Zone.PlayerDiscard].Count(c => e.Definition(s, c).Type == "upgrade") <= s.Zones[Zone.Upgrades].Count) return;
                break;
            case "shuffle":
                Move(s, x.TargetId!, Zone.PlayerDeck);
                Shuffle(s, Zone.PlayerDeck, e.Rng);
                break;
            case "draw":
                e.Prepend(s, [.. GameEngine.AsCharacterPlayer(s, x.TargetId!, new Effect(EffectKind.Draw, id, Amount: 1))]);
                break;
            default:
                if (s.Cards[id].DefinitionId == "39064")
                {
                    e.Pause(s, id, "Choose a player to draw a card.", GameEngine.AreaPlayers(s).Select(p => (p.IdentityId,
                        e.Definition(s, p.IdentityId).Name, new List<Effect> { new(EffectKind.Chosen, id, p.IdentityId, Detail: "draw") })).ToList());
                    return;
                }
                var allies = s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s, c).Type == "ally").Select(c =>
                    (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "shuffle") })).ToList();
                if (allies.Count > 0) { e.Pause(s, id, "Shuffle an ally into your deck.", allies); return; }
                break;
        }
        e.Discard(s, id);
    }
}

[Card("39064")]
internal sealed class TheBreakup : SitcomObligation
{
    public override bool SharedSupportModifiers => true;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Peril && s.Cards[target].OwnerId == "encounter" ? 1 : 0;
}

[Card("39061")]
internal sealed class FamilyMatters : SitcomObligation
{
    public override bool BlanksPrintedText(CardDefinition card) => card.Type == "support";
}

[Card("39065")]
internal sealed class WatchMePlay : SitcomObligation
{
    public override int AbilityCount => 2;
    public override bool CanUseAbility(GameEngine e, GameState s, string id, int index) =>
        index == 0 ? base.CanUseAbility(e, s, id) : s.Player.Status.Confused == 0;
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) =>
        index == 0 ? "Discard Watch Me Play" : "I looked up a rule";
    public override void ActivateAbility(GameEngine e, GameState s, string id, int index, string? target)
    {
        if (index == 1) s.Player.Status.Confused = 1;
        else UseAbility(e, s, id, target);
    }
}
