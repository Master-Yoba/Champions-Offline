using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Falcon;

[Card("53029")]
internal sealed class Harlem : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        Move(s,id,Zone.Supports);e.EntersPlay(s,id);
        s.Cards[id].Counters["emergency"]=3;
    }
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>CanResolvePaidAbility(e,s,id) && e.CanAfford(s,id,1);
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>1;
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo && s.Cards[id].Counters.GetValueOrDefault("emergency")>0;
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)
    {
        if(--s.Cards[id].Counters["emergency"]==0)Move(s,id,Zone.VictoryDisplay);
    }
}

[Card("53030","53031","53032","53033")]
internal sealed class Serpents : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(s.Cards[id].DefinitionId=="53030" && ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed && ev.SourceId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)=>e.DiscardEncounterCards(s,5);
    static bool Serpent(GameEngine e,GameState s,string c)=>e.Definition(s,c).Type=="minion" && e.HasTrait(s,c,"Serpent Society");
    public override void EncounterDiscardedFromDeck(GameEngine e,GameState s,string source,string card)
    {
        if(Serpent(e,s,card))e.DealEncounter(s,card,s.Players[s.FirstPlayer]);
    }
    public override bool BoostRevealsCard=>true;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if(s.Cards[id].DefinitionId=="53032")e.GiveBoostCard(s,a);
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        foreach(var c in s.Zones[Zone.EncounterDiscard].Where(c=>Serpent(e,s,c)).ToList())Move(s,c,Zone.EncounterDeck);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}

[Card("53038")]
internal sealed class Fixer : CardScript
{
    public override bool TakesVillainAttachment(GameEngine e,GameState s,string source,string attachment)=>
        e.HasTrait(s,attachment,"Tech") && !e.Catalog.Scenarios[s.Setup.Scenario].EncounterSets.Contains(e.Definition(s,attachment).SetCode);
}

[Card("53039","53040")]
internal sealed class Tech : CardScript
{
    public override string? AttachmentTarget(GameEngine e,GameState s,string id)=>
        s.Zones[Zone.Minions].FirstOrDefault(c=>s.Cards[c].DefinitionId=="53038")??s.Villain.CardId;
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>
        s.Cards[source].DefinitionId=="53039" && s.Cards[source].AttachedTo==target?["Aerial"]:[];
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(s.Cards[id].DefinitionId=="53039" && ev.Kind==EventKind.DamageWouldBeDealt && ev.TargetId==s.Cards[id].AttachedTo && ev.Amount>=3)
            yield return new(id,AbilityType.ForcedInterrupt,ReplaceIf:()=>{e.Discard(s,id);return true;});
    }
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        stat==Stat.Attack && s.Cards[source].DefinitionId=="53040" && s.Cards[source].AttachedTo==target?
            s.Zones[Zone.Attachments].Count(c=>c!=source && s.Cards[c].AttachedTo==target && e.HasTrait(s,c,"Tech")):0;
    public override bool AbilityExhausts=>false;
    static List<string> Characters(GameEngine e,GameState s)=>s.Zones[Zone.Allies].Append(s.Player.IdentityId)
        .Where(c=>s.Cards[c].Ready && e.Value(s,c,Stat.Thwart)>0).ToList();
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero && s.Cards[id].DefinitionId=="53040" &&
        s.Cards[id].AttachedTo is {} t && Characters(e,s).Sum(c=>e.Value(s,c,Stat.Thwart))>e.Value(s,t,Stat.Scheme);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>
        e.Prepend(s,new Effect(EffectKind.Chosen,id,Amount:e.Value(s,s.Cards[id].AttachedTo!,Stat.Scheme)+1));
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId is {} target)Exhaust(s,target);
        if(x.Amount<=0){e.Discard(s,x.SourceId);return;}
        e.Pause(s,x.SourceId,"Exhaust characters for "+x.Amount+" more THW.",Characters(e,s).Select(c=>
            (c,e.TargetName(s,c),new List<Effect>{x with {TargetId=c,Amount=x.Amount-e.Value(s,c,Stat.Thwart)}})).ToList());
    }
}

[Card("53041")]
internal sealed class Innovation : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        var choices=s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Where(c=>
            e.Definition(s,c).Type=="attachment" && e.HasTrait(s,c,"Tech")).Select(c=>
                (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList();
        if(choices.Count==0)e.Prepend(s,new Effect(EffectKind.Chosen,id));else e.Pause(s,id,"Reveal a Tech attachment.",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="count")
        {
            var n=e.AllTriggerSources(s).Distinct().Count(c=>e.HasTrait(s,c,"Tech"));
            if(n>0)e.Prepend(s,new Effect(EffectKind.AddThreat,x.SourceId,x.SourceId,n));
            return;
        }
        e.Prepend(s,x with {Detail="count"});
        if(x.TargetId is {} card){Move(s,card,Zone.Resolving);e.Prepend(s,new Effect(EffectKind.RevealCard,card));}
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}

[Card("53042")]
internal sealed class Techno : Shuri.ExtremeRisk
{
    protected override string MinionCode=>"53038";
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if(a.Attack)a.Piercing=true;
    }
}
