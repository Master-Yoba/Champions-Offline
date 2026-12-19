using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

internal abstract class LimitedPreparation : CardScript
{
    public override bool CanControl(GameEngine e, GameState s, string id) =>
        !s.Zones[Zone.Upgrades].Any(c => c != id && s.Cards[c].DefinitionId == s.Cards[id].DefinitionId);
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => CanControl(e,s,id);
}

[Card("50050")]
internal sealed class Informant : LimitedPreparation
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.VillainScheme && s.Zones[Zone.Minions].Contains(w.SourceId) && w.Amount > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s,id);
        var amount = w.Amount;
        w.Amount = 0;
        if (e.SchemeTargets(s,id).Contains(w.TargetId)) e.RemoveSchemeThreat(s,w.TargetId,amount,id);
        e.Prepend(s,BlackWidow.Preparation.Resolved(id));
        return false;
    }
}

[Card("50051")]
internal sealed class Intelligence : LimitedPreparation
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EncounterDealt && s.Zones[Zone.Upgrades].Contains(id))
            yield return new(id,AbilityType.Response,Effects:[GameEngine.AsPerspective(s.CurrentPlayer,id),
                new(EffectKind.Chosen,id,Detail:"offer"),GameEngine.EndPerspective(id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "offer")
        {
            if (s.Zones[Zone.Upgrades].Contains(id))
                e.Pause(s,id,"Discard Intelligence to inspect encounter cards?",[("look","Look",[effect with{Detail="look"}])],optional:true);
            return;
        }
        if (effect.Detail == "look") e.Discard(s,id);
        var cards = s.Zones[Zone.DealtEncounter].Concat(s.Zones[Zone.EncounterDeck].Take(1)).ToList();
        if (effect.Cards is [var first] && effect.TargetId is { } second)
        {
            var a = s.Cards[first];
            var b = s.Cards[second];
            var left = s.Zones[a.Zone];
            var right = s.Zones[b.Zone];
            var i = left.IndexOf(first);
            var j = right.IndexOf(second);
            left[i] = second;
            right[j] = first;
            s.Cards[first] = a with {Zone=b.Zone,AssignedTo=b.AssignedTo,Pile=b.Pile};
            s.Cards[second] = b with {Zone=a.Zone,AssignedTo=a.AssignedTo,Pile=a.Pile};
            cards = s.Zones[Zone.DealtEncounter].Concat(s.Zones[Zone.EncounterDeck].Take(1)).ToList();
        }
        var from = effect.Detail == "from" ? effect.TargetId : null;
        var options = new List<(string,string,List<Effect>)>();
        foreach (var c in cards.Where(c => c != from))
        {
            var card = s.Cards[c];
            var location = card.Zone == Zone.EncounterDeck ? "Top" : "Player "+(1+s.Players.FindIndex(p => p.Id == card.AssignedTo));
            options.Add((c,location+" — "+e.DisplayName(s,c),[new(EffectKind.Chosen,id,c,
                Detail:from == null ? "from" : "swap",Cards:from == null ? null : [from])]));
        }
        options.Add(("done","Done",[BlackWidow.Preparation.Resolved(id)]));
        e.Pause(s,id,from == null ? "Choose an encounter card." : "Swap with which card?",options);
    }
}

[Card("50052")]
internal sealed class PrismDust : LimitedPreparation
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.MinionEntered && s.Player.Form == Form.Hero && e.EnemyTargets(s,true).Contains(w.TargetId);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s,id);
        e.Prepend(s,BlackWidow.Preparation.Resolved(id));
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; return false; }
        if (e.HeroAttackWebbed(s)) return false;
        if (!e.HasKeyword(s,w.TargetId,Keyword.Stalwart)) e.EnemyStatus(s,w.TargetId).Confused = 1;
        var attack=new InterruptWindow{Kind=WindowKind.AbilityAttack,SourceId=id,TargetId=w.TargetId,Amount=2};
        if (!GameEngine.Script(s,s.Player.IdentityId).BeforeHeroAttack(e,s,s.Player.IdentityId,attack))
            e.Prepend(s,new Effect(EffectKind.ResumeWindow,id,Resume:attack));
        return false;
    }
}

[Card("50054")]
internal sealed class FurySenior : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
        if (ev.Kind == EventKind.RoundEnded && s.Zones[Zone.Allies].Contains(id))
            yield return new(id,AbilityType.ForcedResponse,Resolve:() => e.Discard(s,id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is { } target) { e.GainTough(s,target); return; }
        var id = effect.SourceId;
        var options = new List<(string,string,List<Effect>)> {("draw","Draw two cards",[new(EffectKind.Draw,id,Amount:2)])};
        foreach (var scheme in e.SchemeTargets(s,id))
            options.Add((scheme,"Remove 3 threat from "+e.TargetName(s,scheme),[new(EffectKind.RemoveThreat,id,scheme,3)]));
        foreach (var c in GameEngine.FriendlyCharacters(s).Where(c => e.HasTrait(s,c,"S.H.I.E.L.D") && e.CanGainTough(s,c)))
            options.Add((c,"Give tough to "+e.TargetName(s,c),[new(EffectKind.Chosen,id,c)]));
        e.Pause(s,id,"Choose an effect.",options);
    }
}

[Card("50055","50056")]
internal sealed class Scientists : CardScript
{
    public override int OwnCostModifier(GameEngine e, GameState s, string id) =>
        e.HasTrait(s,s.Player.IdentityId,"S.H.I.E.L.D") ? -2 : 0;
    public override bool ResourceFor(GameEngine e, GameState s, string id, string? payingFor) =>
        payingFor != null && s.Cards.ContainsKey(payingFor) && e.HasTrait(s,payingFor,"Tech");
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId == "50055" && s.Cards[id].Ready ? ["Mental"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s,id);
    public override CardPresentation Presentation => new(ResourceAbility:new("Mental","Exhaust to pay for a Tech card.","Requires a Tech card."));
    static IEnumerable<string> Tech(GameEngine e, GameState s) =>
        s.Zones[Zone.PlayerDeck].Where(c => e.HasTrait(s,c,"Tech")).DistinctBy(c => s.Cards[c].DefinitionId);
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId == "50056" && s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && Tech(e,s).Any();
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s,id,"Find a Tech card.",Tech(e,s).Select(c => (c,e.DisplayName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Move(s,effect.TargetId!,Zone.Hand);
        Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}

[Card("50058")]
internal sealed class PracticedPlan : LimitedPreparation
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.DiscardedFromPlay && ev.TargetId == s.Player.Id && ev.SourceId is { } card &&
            s.Zones[Zone.Upgrades].Contains(id) && s.Zones[Zone.PlayerDiscard].Contains(card) && e.HasTrait(s,card,"Preparation"))
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,card,Detail:"offer")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (!s.Zones[Zone.Upgrades].Contains(effect.SourceId) || !s.Zones[Zone.PlayerDiscard].Contains(effect.TargetId!)) return;
        // A discard can be a cost for a Preparation that opens its own decision.
        if (effect.Detail=="offer")
        {
            e.Pause(s,effect.SourceId,"Discard Practiced Plan to return "+e.DisplayName(s,effect.TargetId!)+"?",
                [("return","Return to hand",[effect with{Detail="return"}])],optional:true);
            return;
        }
        e.Discard(s,effect.SourceId);
        Move(s,effect.TargetId!,Zone.Hand);
    }
}
