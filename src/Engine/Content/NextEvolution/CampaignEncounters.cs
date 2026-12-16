using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40198","40200","40201","40202","40203")]
internal sealed class CampaignEncounter : CardScript
{
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "40198":
                var cost=s.Zones[Zone.Hand].Select(c=>e.Definition(s,c)).Where(d=>d.Type=="event").Select(d=>d.Cost).DefaultIfEmpty().Max();
                if (cost>0) e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,cost));
                break;
            case "40200":
                var options=s.Zones[Zone.Upgrades].Where(c=>Controls(s,c) && e.CanLeavePlay(s,c)).Select(c=>
                    (c,e.Definition(s,c).Name,new List<Effect>{ new(EffectKind.Discard,id,c) })).ToList();
                if (options.Count>0) e.Pause(s,id,"Choose an upgrade to discard.",options);
                break;
            case "40201": PsionicEncounter.Return(e,s,id,Zone.Supports); break;
        }
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id) => HandleEffect(e,s,new(EffectKind.Chosen,id));
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId=="40202")
        {
            if (e.TakeEncounter(s,Zone.Boost) is {} boost) a.BoostIds.Add(boost);
        }
        else if (s.Cards[id].DefinitionId!="40200") e.Prepend(s,new Effect(EffectKind.Chosen,id));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Detail=="hand") { e.ReturnToHand(s,effect.TargetId!); return; }
        if (s.Cards[id].DefinitionId=="40201") { PsionicEncounter.Return(e,s,id,Zone.Supports); return; }
        var over=s.Cards[id].DefinitionId=="40203";
        var options=s.Zones[Zone.Hand].Where(c=>e.Discardable(s,c) && e.Definition(s,c).Type==(over?"resource":"event"))
            .Select(c=>(c,"Discard "+e.Definition(s,c).Name,new List<Effect>{new(EffectKind.DiscardFromHand,id,c)})).ToList();
        if (over) options.Add(("damage","Take 2 damage",[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,2)]));
        if (options.Count>0) e.Pause(s,id,e.Definition(s,id).Name,options);
    }
}

[Card("40199")]
internal sealed class Malice : CardScript
{
    public override CardDefinition? MinionDefinition(CardDefinition printed) => printed with
    {
        Type="minion", Text="", Scheme=printed.Thwart, Thwart=0, Printed=null, Resources=[],
        AttackConsequence=0, ThwartConsequence=0, Traits=[..printed.Traits,"Possessed"]
    };
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind==EventKind.EnemyDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id=effect.SourceId;
        if (effect.TargetId is {} ally)
        {
            var controller=s.Cards[ally].ControllerId??s.Cards[ally].OwnerId;
            foreach (var c in s.Cards.Values.Where(c=>c.AttachedTo==ally && c.Zone is Zone.Attachments or Zone.Upgrades).Select(c=>c.Id).ToList()) e.Discard(s,c);
            Move(s,ally,Zone.Minions);
            s.Cards[ally]=s.Cards[ally] with { AssignedTo=controller };
            s.Cards[ally].MinionSourceId=id;
            s.Cards[ally].Counters.Clear();
            s.Cards[ally].Ready=true;
            Move(s,id,Zone.Attachments);
            s.Cards[id].AttachedTo=ally;
            return;
        }
        var options=GameEngine.FriendlyCharacters(s).Where(c=>s.Cards[c].Zone==Zone.Allies && !e.HasTrait(s,c,"Psionic"))
            .GroupBy(c=>e.Definition(s,c).Cost).OrderByDescending(g=>g.Key).FirstOrDefault()?
            .Select(c=>(c,e.TargetName(s,c),GameEngine.AsCharacterPlayer(s,c,effect with {TargetId=c}))).ToList();
        if (options is {Count:>0}) e.Pause(s,id,"Choose an ally for Malice to possess.",options);
    }
}
