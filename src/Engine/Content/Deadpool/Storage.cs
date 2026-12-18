using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Deadpool;

[Card("44009")]
internal sealed class Arsenal : CardScript
{
    static string? Held(GameState s,string id) => s.Zones[Zone.Captured].FirstOrDefault(c => s.Cards[c].AttachedTo == id);
    static IEnumerable<string> Weapons(GameEngine e,GameState s) => s.Zones[Zone.Upgrades]
        .Where(c => e.HasTrait(s,c,"Weapon") && e.CanLeavePlay(s,c) && Controls(s,c));
    public override bool DiscardCapturedOnLeave => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.CardPlayed && ev.SourceId == id)
            yield return new(id,AbilityType.Response,Offer: ("Search your collection for a weapon?","search","Search"),
                Effects:[new(EffectKind.Chosen,id,Detail:"search")]);
    }
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Cards[id].Ready && Held(s,id) is {} held && e.CanPutPermanent(s,held) && Weapons(e,s).Any();
    public override void UseAbility(GameEngine e,GameState s,string id,string? target) =>
        Pink.Choose(e,s,id,Weapons(e,s),"Swap a weapon","swap");
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id = x.SourceId;
        if (x.Detail == "search")
        {
            var heroSets = e.Catalog.Definitions.Values.Where(d => d.Type == "hero").Select(d => d.SetCode).ToHashSet();
            var options = e.Catalog.Supported.Select(code => e.Catalog.Definitions[code])
                .Where(d => d.Type == "upgrade" && d.Traits.Contains("Weapon") && !heroSets.Contains(d.SetCode) &&
                    (DeckRules.Aspects.Contains(d.Aspect) || d.Aspect == "basic") && !d.Rules.Has(Keyword.Linked) &&
                    !s.Cards.Values.Any(c => c.OwnerId == s.Player.Id && e.Catalog.Definitions[c.DefinitionId].Name == d.Name))
                .OrderBy(d => d.Id,StringComparer.Ordinal).DistinctBy(d => d.Name)
                .Select(d => (d.Id,d.Name,new List<Effect>{new(EffectKind.Chosen,id,Detail:d.Id)})).ToList();
            if (options.Count > 0) e.Pause(s,id,"Attach a weapon from your collection",options);
            return;
        }
        if (x.Detail == "swap")
        {
            var held = Held(s,id)!;
            var old = x.TargetId!;
            e.Discard(s,old);
            Move(s,old,Zone.Captured);
            s.Cards[old].AttachedTo = id;
            s.Cards[held].AttachedTo = null;
            e.PutPlayerCard(s,held);
            return;
        }
        var card = NextId(s);
        s.Cards[card] = new(card,x.Detail!,s.Player.Id,Zone.Captured) { AttachedTo = id };
        s.Zones[Zone.Captured].Add(card);
    }
}

[Card("44050")]
internal sealed class Plot : CardScript
{
    public override bool SharedAction => true;
    static List<string> Options(GameEngine e,GameState s,string id)
    {
        var cards = s.Zones[Zone.Captured].Where(c => s.Cards[c].AttachedTo == id).ToList();
        if (cards.Count < 3) cards.AddRange(s.Zones[Zone.Hand].Where(c => DeckRules.Aspects.Contains(e.Definition(s,c).Aspect)));
        return cards;
    }
    public override bool CanUseAbility(GameEngine e,GameState s,string id) => s.Cards[id].Ready && Options(e,s,id).Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        var choices = Options(e,s,id).Select(c => (c,(s.Cards[c].Zone == Zone.Hand ? "Attach " : "Retrieve ")+e.TargetName(s,c),
            new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList();
        e.Pause(s,id,"Choose a card",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var c = x.TargetId!;
        bool attach = s.Cards[c].Zone == Zone.Hand;
        Move(s,c,attach ? Zone.Captured : Zone.Hand);
        s.Cards[c].AttachedTo = attach ? x.SourceId : null;
    }
}
