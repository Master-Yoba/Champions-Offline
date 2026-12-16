using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40169","40170","40171","40172","40173")]
internal sealed class PsionicAttachment : CardScript
{
    static bool Yours(GameState s,string id) => s.Cards[id].AttachedTo==s.Player.IdentityId;
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId=="40169" && Grasp.Find(s)!=null ? EncounterHope.Find(s) : s.Player.IdentityId;
    public override int PlayCostModifier(GameEngine e, GameState s, string source, string card) =>
        Yours(s,source) && s.Cards[source].DefinitionId=="40172" && e.Definition(s,card).Type is "ally" or "support" ? 2 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Cards[id].DefinitionId=="40169" && ev.Kind==EventKind.EnemyDamaged && ev.TargetId==s.Villain.CardId &&
            s.Cards[id].AttachedTo is {} victim)
            yield return new(id,AbilityType.ForcedResponse,Effects:[..GameEngine.AsCharacterPlayer(s,victim,
                new Effect(EffectKind.DamageFriendly,id,victim,ev.Amount)),new(EffectKind.Discard,id,id)]);
        if (!Yours(s,id)) yield break;
        switch (s.Cards[id].DefinitionId)
        {
            case "40170":
                if (ev.Kind==EventKind.CardPlayed && e.Definition(s,ev.SourceId!).Type is "event" or "upgrade")
                    yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,1)]);
                if (ev.Kind==EventKind.Recovered && ev.SourceId==s.Player.IdentityId && e.CanPaySymbol(s,"Mental",id))
                    yield return new(id,AbilityType.Response,Offer:("Discard Mind Alteration?","pay","Spend a mental resource"),
                        Effects:[new(EffectKind.Chosen,id,Detail:"pay")]);
                break;
            case "40171":
                if (ev.Kind==EventKind.CardEnteredPlay && ev.SourceId is {} c && Controls(s,c) && e.Definition(s,c).Type is "ally" or "support" or "upgrade")
                    yield return new(id,AbilityType.ForcedResponse,Resolve:()=>s.Cards[c].Ready=false);
                break;
            case "40172":
                if (ev.Kind==EventKind.CardPlayed && e.Definition(s,ev.SourceId!).Type is "ally" or "support" && s.Cards[s.Player.IdentityId].Ready)
                    yield return new(id,AbilityType.Response,Offer:("Discard Psionic Amnesia?","exhaust","Exhaust your identity"),
                        Effects:[new(EffectKind.Chosen,id,s.Player.IdentityId,1)]);
                break;
            case "40173":
                if (ev.Kind==EventKind.AttackResolved && ev.ByIdentity)
                    yield return new(id,AbilityType.ForcedResponse,Resolve:()=>s.Cards[id].Counters["attacked"]=s.Round);
                if (ev.Kind==EventKind.PlayerPhaseBegan)
                    yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{s.Cards[id].Counters.Remove("attacked");s.Cards[id].Counters.Remove("thwarted");});
                break;
        }
    }
    public override void ThreatThwarted(GameEngine e, GameState s, string id, string source, string scheme, int removed)
    {
        if (s.Cards[id].DefinitionId=="40173" && Yours(s,id) && e.Definition(s,source).Type!="ally")
            s.Cards[id].Counters["thwarted"]=s.Round;
    }
    static IEnumerable<string> ReadyCards(GameState s) =>
        s.Zones[Zone.Allies].Concat(s.Zones[Zone.Upgrades]).Concat(s.Zones[Zone.Supports]).Prepend(s.Player.IdentityId)
            .Where(c=>Controls(s,c) && s.Cards[c].Ready);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => Yours(s,id) && s.Cards[id].DefinitionId switch
    {
        "40171"=>s.Player.Form==Form.AlterEgo && ReadyCards(s).Count()>=3,
        "40173"=>s.Player.Form==Form.Hero && s.Cards[id].Counters.GetValueOrDefault("attacked",-1)==s.Round &&
            s.Cards[id].Counters.GetValueOrDefault("thwarted",-1)==s.Round,
        _=>false
    };
    public override void ActivateAbility(GameEngine e, GameState s, string id, int index, string? target)
    {
        if (s.Cards[id].DefinitionId=="40173") e.Discard(s,id);
        else HandleEffect(e,s,new(EffectKind.Chosen,id,Amount:3));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Detail=="pay")
        {
            if (effect.TargetId is {} p)
            {
                if (s.Zones[Zone.Hand].Contains(p)) e.SpendOne(s,id,p,"Mental"); else e.SpendAbilityResource(s,p);
                e.Discard(s,id);
            }
            else e.Pause(s,id,"Spend a mental resource.",e.SingleResourceSources(s,id,"Mental")
                .Select(p=>(p.Id,p.Label,new List<Effect>{effect with {TargetId=p.Id}})).ToList());
            return;
        }
        var n=effect.Amount;
        if (effect.TargetId is {} c) { Exhaust(s,c); n--; }
        if (n==0) e.Discard(s,id);
        else e.Pause(s,id,"Choose a card to exhaust.",ReadyCards(s).Select(c=>(c,e.TargetName(s,c),
            new List<Effect>{effect with {TargetId=c,Amount=n}})).ToList());
    }
}

[Card("40174","40175","40176","40177","40178","40179")]
internal sealed class PsionicEncounter : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.TargetId!=id) yield break;
        if (ev.Kind==EventKind.SchemeDefeated && s.Cards[id].DefinitionId=="40175")
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,Detail:"return")]);
        if (ev.Kind==EventKind.EnemyDefeated && s.Cards[id].DefinitionId=="40174" && Stryfe.Common(e,s)<3)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,Detail:"shuffle")]);
    }
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId=="40175") Return(e,s,id);
        else GameEngine.EachPlayer(s,id,()=>s.Cards[id].Counters["threat"]+=Stryfe.Common(e,s));
    }
    internal static void Return(GameEngine e, GameState s, string id, Zone? highest=null)
    {
        var cards=s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Where(c=>Controls(s,c) && e.CanLeavePlay(s,c)).ToList();
        if (highest!=null) cards=cards.Where(c=>s.Cards[c].Zone==highest).GroupBy(c=>e.Definition(s,c).Cost)
            .OrderByDescending(g=>g.Key).FirstOrDefault()?.ToList() ?? [];
        if (cards.Count>0) e.Pause(s,id,"Choose a card to return to hand.",cards.Select(c=>(c,e.TargetName(s,c),
            new List<Effect>{ new(EffectKind.Chosen,id,c,Detail:"hand") })).ToList());
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "40177":
                foreach (var c in e.DiscardEncounterCards(s,Stryfe.Common(e,s)).Where(c=>e.HasTrait(s,c,"Psionic")).ToList())
                    Move(s,c,Zone.DealtEncounter);
                break;
            case "40178":
                e.Pause(s,id,"Choose a card type to keep.",Stryfe.Types.Select(t=>(t,t.Replace('_',' '),
                    new List<Effect>{new(EffectKind.Chosen,id,Detail:t)})).ToList());
                break;
            case "40179":
                e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"return"),new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"normal"));
                break;
        }
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId=="40179" && Stryfe.Common(e,s)>=3)
            e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,3));
        if (s.Cards[id].DefinitionId=="40178") e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"boost"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id=effect.SourceId;
        switch (effect.Detail)
        {
            case "return": Return(e,s,id); break;
            case "hand": e.ReturnToHand(s,effect.TargetId!); break;
            case "shuffle": Move(s,id,Zone.EncounterDeck); Shuffle(s,Zone.EncounterDeck,e.Rng); break;
            case "boost":
                var choices=s.Zones[Zone.Hand].Where(c=>e.Discardable(s,c)).Select(c=>(c,e.Definition(s,c).Name,
                    new List<Effect>{new(EffectKind.DiscardFromHand,id,c),new(EffectKind.Draw,id,Amount:1)})).ToList();
                if (choices.Count>0) e.Pause(s,id,"Discard a card, then draw one.",choices);
                break;
            case "count":
                int amount=s.Zones[Zone.Hand].Count(c=>e.Definition(s,c).Type==effect.TargetId);
                if (amount>0) e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,amount));
                break;
            default:
                foreach (var c in s.Zones[Zone.Hand].Where(c=>e.Definition(s,c).Type!=effect.Detail && e.Discardable(s,c)).ToArray())
                    Move(s,c,Zone.PlayerDiscard);
                e.Prepend(s,new Effect(EffectKind.Draw,id,Amount:Math.Max(0,e.HandSize(s)-e.HandCount(s))),
                    new Effect(EffectKind.Chosen,id,effect.Detail,Detail:"count"));
                break;
        }
    }
}
