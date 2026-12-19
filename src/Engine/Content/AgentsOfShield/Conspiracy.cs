using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50165b","50166b")]
internal sealed class Unmasked : CardScript
{
    public override void Activating(GameEngine e,GameState s,string id,Activation a)
    {
        var n=s.Setup.Difficulty=="expert"?2:1;
        var choices=Board.All(s).Select(c=>(c,"Place "+n+" on "+e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,n)})).ToList();
        choices.Add(("boost","Give an additional boost card",[new(EffectKind.Chosen,id)]));
        e.Pause(s,id,"Unmasked",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if (effect.Detail=="remove-secret") Zemo.ContinueRemove(e,s,effect);
        else if (effect.TargetId is { } member) Board.Add(e,s,member,effect.Amount);
        else if (s.Activation is { } a) e.GiveBoostCard(s,a);
    }
}

[Card("50171")]
internal sealed class ReluctantFoe : CardScript
{
    public override bool RevealsOwnHost=>true;
    public override CardDefinition MinionDefinition(CardDefinition printed)=>printed with
    {
        Type="minion",Traits=[..printed.Traits,"Elite"],Scheme=printed.Thwart,Thwart=0,Defense=0,
        HealthPerHero=false,Text="Villainous.",Printed=null,Resources=[],Cost=0
    };
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        keyword==Keyword.Villainous && s.Cards[source].AttachedTo==target ? 1:0;
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var names=GameEngine.FriendlyCharacters(s).Concat(e.EnemyTargets(s)).Select(c=>e.Definition(s,c).Name)
            .Concat(s.Players.Select(p=>e.Catalog.Definitions[e.Catalog.Identities[p.Identity??s.Setup.Identity].HeroFace].Name)).ToHashSet();
        var choices=e.Catalog.Identities.Values.Select(i=>e.Catalog.Definitions[i.HeroFace])
            .Where(d=>e.Catalog.Supported.Contains(d.Id) && !names.Contains(d.Name) && d.Health>0)
            .DistinctBy(d=>d.Name).OrderBy(d=>d.Name,StringComparer.Ordinal)
            .Select(d=>(d.Id,d.Name,new List<Effect>{new(EffectKind.Chosen,id,Detail:d.Id)})).ToList();
        e.Pause(s,id,"Choose an unused hero.",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var c=NextId(s);
        s.Cards[c]=new(c,effect.Detail!,"encounter",Zone.Minions){AssignedTo=s.Player.Id,MinionSourceId=effect.SourceId};
        s.Zones[Zone.Minions].Add(c);
        e.AttachEncounterCard(s,effect.SourceId,c);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.EnemyDefeated && ev.TargetId is { } target && target==s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{Move(s,id,Zone.Removed);Move(s,target,Zone.Removed);});
    }
}

[Card("50170","50172","50175","50176","50177")]
internal sealed class Conspiracy : CardScript
{
    static void Fewest(GameEngine e,GameState s,string id,int n)
    {
        var tied=Board.Members(s).GroupBy(c=>Board.Secrets(s,c)).OrderBy(g=>g.Key).FirstOrDefault();
        if (tied!=null) e.Pause(s,id,"Place secrets on a Board Member.",tied.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,n,Detail:"place")})).ToList());
    }
    public override void Activating(GameEngine e,GameState s,string id,Activation a)=>Fewest(e,s,id,1);
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.EnemyDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>Fewest(e,s,id,1));
        if (s.Cards[id].DefinitionId=="50170" && ev.Kind==EventKind.EnemyAttacked && ev.SourceId==s.Villain.CardId &&
            ev.TargetId is { } target && !GameEngine.FriendlyCharacters(s).Contains(target))
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>Fewest(e,s,id,1));
    }
    public override bool AbilityExhausts=>false;
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>s.Cards[id].DefinitionId=="50175" || s.Cards[id].DefinitionId=="50170" && s.Player.Form==Form.Hero;
    static IEnumerable<string> Symbols(GameEngine e,GameState s)=>new[]{"Physical","Energy"}.Where(symbol=>e.CanPaySymbols(s,Enumerable.Repeat(symbol,3)));
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>CanResolvePaidAbility(e,s,id) && Symbols(e,s).Any();
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>
        e.Pause(s,id,"Discard the sword.",Symbols(e,s).Select(symbol=>(symbol,"Spend 3 "+symbol,new List<Effect>{new(EffectKind.Chosen,id,Detail:symbol)})).ToList());
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)
    {
        if (s.Cards[id].DefinitionId=="50175" && s.Activation is { } a)
        {
            var n=s.Cards[id].Counters.GetValueOrDefault("internal:spent");
            a.Amount-=n;
            Zemo.Remove(e,s,s.Villain.CardId,n);
            return;
        }
        e.Discard(s,id);
        Zemo.Remove(e,s,s.Villain.CardId,1);
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        switch(s.Cards[id].DefinitionId)
        {
            case "50175": e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"scheme")); break;
            case "50176":
                if(s.Player.Form==Form.AlterEgo) Fewest(e,s,id,2);
                else e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"attack"));
                break;
            case "50177":
                var choices=new List<(string,string,List<Effect>)>();
                var group=s.Zones[Zone.Minions].GroupBy(c=>e.HitPoints(s,c)-s.Cards[c].Damage).OrderBy(g=>g.Key).FirstOrDefault();
                if (group==null) choices.Add(("scheme","Zemo schemes",[new(EffectKind.Activate,s.Villain.CardId,id,Detail:"scheme")]));
                else foreach(var m in group) choices.Add((m,"Defeat "+e.TargetName(s,m)+" and scheme",[new(EffectKind.Chosen,id,m,Detail:"defeat"),new(EffectKind.Activate,s.Villain.CardId,id,Detail:"scheme")]));
                foreach(var c in s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Where(c=>e.CanLeavePlay(s,c)))
                    choices.Add((c,"Discard "+e.TargetName(s,c),[new(EffectKind.Discard,id,c),new(EffectKind.Chosen,id,Amount:Math.Max(0,e.Definition(s,c).Cost),Detail:"remove")]));
                e.Pause(s,id,"The Ends Justify the Means",choices);
                break;
        }
    }
    public override bool BeforeSchemeResolution(GameEngine e,GameState s,string id,Activation a)
    {
        if (s.Cards[id].DefinitionId!="50175" || a.Amount<=0 || s.Cards[id].Counters.Remove("internal:prevented")) return false;
        var choices=new List<(string,string,List<Effect>)>{("pass","Allow all threat",[])};
        for(var n=1;n<=a.Amount && e.CanPaySymbols(s,Enumerable.Repeat("Mental",n));n++)
            choices.Add((n.ToString(),"Prevent "+n+" threat",[new(EffectKind.Chosen,id,Amount:n,Detail:"prevent")]));
        if (choices.Count==1) return false;
        s.Cards[id].Counters["internal:prevented"]=1;
        e.Prepend(s,new Effect(EffectKind.ResolveActivation,a.EnemyId));
        e.Pause(s,id,"Battle of Wits",choices);
        return true;
    }
    public override void AfterActivation(GameEngine e,GameState s,string id,Activation a,bool asBoost)
    {
        if (!asBoost && s.Cards[id].DefinitionId=="50176" && a.Damaged.Count==0) Zemo.Remove(e,s,s.Villain.CardId,3);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        switch(effect.Detail)
        {
            case "prevent": s.Cards[effect.SourceId].Counters["internal:spent"]=effect.Amount; s.Payment=new(NextId(s),s.Player.Id,effect.SourceId,effect.Amount,Ability:true,Required:"Mental"){ByEffect=true}; break;
            case "place": Board.Add(e,s,effect.TargetId!,effect.Amount); break;
            case "remove": Zemo.Remove(e,s,s.Villain.CardId,effect.Amount); break;
            case "defeat": e.DefeatByAbility(s,effect.TargetId!,s.Villain.CardId); break;
            case "Physical": case "Energy": s.Payment=new(NextId(s),s.Player.Id,effect.SourceId,3,Ability:true,Required:effect.Detail); break;
        }
    }
}

[Card("50173","50174")]
internal sealed class Loyalties : CardScript
{
    public override bool ChargesAllyPower(GameState s,string id)=>s.Cards[id].DefinitionId=="50173";
    public override string? ReadyCostSymbol(GameState s,string id,string target)=>
        s.Cards[id].DefinitionId=="50174" && s.Cards[target].Zone==Zone.Supports?"Any":null;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>Zemo.Remove(e,s,s.Villain.CardId,GameEngine.PlayerCount(s)));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        var card=effect.TargetId!;
        switch(effect.Detail)
        {
            case GameEngine.ReadyCostAsk: e.AskReadyCost(s,id,card); return;
            case GameEngine.ReadyCostPay: e.PayReadyCost(s,id,card,effect.Cards![0]); return;
        }
        if (effect.Symbols is { } sources)
        {
            e.SpendOne(s,id,sources.Single(),"Any");
            if (effect.Detail!="defend") e.ResumeTaxedPower(s,card,effect.Cards![0],effect.Detail=="attack");
            return;
        }
        e.Pause(s,id,"Spend one resource to "+effect.Detail+".",e.SingleResourceSources(s,id,"Any").Select(x=>
            (x.Id,x.Label,new List<Effect>{effect with{Symbols=[x.Id]}})).ToList());
    }
}

[Card("50178","50179","50180")]
internal sealed class Disavowed : CardScript
{
    const string Trait="S.H.I.E.L.D";
    static IEnumerable<string> Controlled(GameEngine e,GameState s)=>s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Where(c=>e.HasTrait(s,c,Trait));
    public override int PlayCostModifier(GameEngine e,GameState s,string source,string card)=>
        s.Cards[source].DefinitionId=="50180" && e.HasTrait(s,card,Trait)?1:0;
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        var count=e.AllTriggerSources(s).Distinct().Count(c=>e.HasTrait(s,c,Trait));
        if (count>0) e.Prepend(s,new Effect(EffectKind.AddThreat,id,id,count));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind!=EventKind.EnemyDefeated || ev.TargetId!=id) yield break;
        var owner=s.Players.IndexOf(GameEngine.EngagedPlayer(s,id));
        yield return new(id,AbilityType.ForcedResponse,Effects:GameEngine.AsCharacterPlayerOf(s,owner,new Effect(EffectKind.Chosen,id,Detail:"discard")));
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>e.AttachEncounterCard(s,id,s.Player.IdentityId);
    static IEnumerable<string> ReadyCards(GameEngine e,GameState s)=>Controlled(e,s).Concat(s.Zones[Zone.Upgrades].Where(c=>e.HasTrait(s,c,Trait)))
        .Prepend(s.Player.IdentityId).Where(c=>s.Cards[c].Ready);
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Cards[id].DefinitionId=="50179" &&
        s.Player.Form==Form.AlterEgo && s.Cards[id].AttachedTo==s.Player.IdentityId && ReadyCards(e,s).Any();
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>
        e.Pause(s,id,"Exhaust a card.",ReadyCards(e,s).Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Detail=="discard")
        {
            var cards=Controlled(e,s).Where(c=>e.CanLeavePlay(s,c)).ToList();
            if (cards.Count==0) e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,2));
            else e.Pause(s,id,"Discard an ally or support.",cards.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Discard,id,c)})).ToList());
            return;
        }
        Exhaust(s,effect.TargetId!);
        var minions=s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Where(c=>e.Definition(s,c).Type=="minion" && e.HasTrait(s,c,Trait)).ToList();
        if (minions.Count>0) e.Pause(s,id,"Reveal a minion.",minions.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.RevealCard,c)})).ToList());
        Shuffle(s,Zone.EncounterDeck,e.Rng);
        e.Discard(s,id);
    }
}
