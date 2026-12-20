using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Falcon;

[Card("53015")]
internal sealed class Aero : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero && s.Cards[id].Ready;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>
        e.ChoosePlayer(s,id,"Choose whose Aerial characters gain +1 ATK.",()=>[new(EffectKind.Chosen,id,s.Player.Id)]);
    public override void HandleEffect(GameEngine e,GameState s,Effect x)=>
        GameEngine.AddLastingEffect(s,new(LastingKind.StatModifier,x.SourceId,1,Expiry.EndOfPhase,Stat:Stat.Attack,
            FriendlyCharacters:true,Trait:"Aerial"){Player=x.TargetId});
}

[Card("53017")]
internal sealed class Ravens : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id)
            yield return new(id,AbilityType.Response,Offer:("Search for a minion?","search","Search"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="ready")
        {
            if(x.TargetId is {} target)Ready(s,target);
            var choices=s.Zones[Zone.Allies].Append(s.Player.IdentityId).Where(c=>!s.Cards[c].Ready && CanReady(s,c))
                .Select(c=>(c,e.TargetName(s,c),new List<Effect>{x with {TargetId=c,Amount=x.Amount-1}})).ToList();
            if(x.Amount>0 && choices.Count>0)e.Pause(s,x.SourceId,"Ready a character.",choices);
            return;
        }
        if(x.Detail=="find")
        {
            if(x.TargetId is {} minion)
            {
                e.Prepend(s,x with {TargetId=null,Amount=EagleEyed.Icons(e,s,minion),Detail="ready"});
                e.PutMinionIntoPlay(s,minion);
            }
            Shuffle(s,Zone.EncounterDeck,e.Rng);return;
        }
        var options=s.Zones[Zone.EncounterDeck].Take(10).Where(c=>e.Definition(s,c).Type=="minion")
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{x with {TargetId=c,Detail="find"}})).ToList();
        options.Add(("skip","Finish search",[x with {Detail="find"}]));
        e.Pause(s,x.SourceId,"Put a minion into play.",options);
    }
}

[Card("53018")]
internal sealed class Spectrum : CardScript
{
    static bool Eligible(GameEngine e,GameState s,string c)=>s.Cards.TryGetValue(c,out var card)&&
        card.Zone is Zone.PlayerDiscard or Zone.Upgrades or Zone.Supports or Zone.Allies&&e.CanLeavePlay(s,c);
    public override bool DiscardCapturedOnLeave=>true;
    public override void OnPaymentCards(GameEngine e,GameState s,string id,List<string> cards)
    {
        var choices=cards.Where(c=>Eligible(e,s,c)).ToList();
        if(choices.Count>0)s.Queue.Add(new(EffectKind.Chosen,id,Cards:choices));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId is {} target)
        {
            e.TuckPaymentCard(s,target,x.SourceId);return;
        }
        if(s.Cards[x.SourceId].Zone!=Zone.Allies)return;
        var options=x.Cards!.Where(c=>Eligible(e,s,c))
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{x with {TargetId=c}})).ToList();
        if(options.Count>0)e.Pause(s,x.SourceId,"Tuck a card used to pay for Spectrum?",options,true);
    }
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)
    {
        if(source!=target || s.Zones[Zone.Captured].FirstOrDefault(c=>s.Cards[c].AttachedTo==source) is not {} held)return 0;
        var type=stat switch {Stat.Attack=>"Physical",Stat.Thwart=>"Mental",Stat.HitPoints=>"Energy",_=>null};
        return type!=null && e.Definition(s,held).Resources.Any(r=>r.Symbol==type || r.Symbol=="Wild")?2:0;
    }
}

[Card("53019")]
internal sealed class Diversity : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var n=GameEngine.FriendlyCharacters(s).SelectMany(c=>e.Traits(s,c)).Distinct(StringComparer.OrdinalIgnoreCase).Count();
        e.Prepend(s,new Effect(EffectKind.Chosen,id,Amount:n));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Amount<=0)return;
        var options=EagleEyed.Targets(e,s,x.SourceId,1);
        if(options.Count==0)return;
        foreach(var (_,_,effects) in options) effects.Add(x with {Amount=x.Amount-1});
        e.Pause(s,x.SourceId,"Deal one damage or remove one threat ("+x.Amount+" remaining).",options);
    }
}

[Card("53020")]
internal sealed class Squadron : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"Aerial") &&
        !s.Zones[Zone.Supports].Any(c=>e.HasTrait(s,c,"Team"));
    static bool Active(GameEngine e,GameState s)=>s.Zones[Zone.Allies].All(c=>e.HasTrait(s,c,"Aerial"));
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        stat==Stat.AllyLimit && target==s.Player.IdentityId && Active(e,s)?1:0;
    // EventPlayed opens after the event's entire effect queue, including target choices.
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.EventPlayed && e.HasTrait(s,w.SourceId,"Aerial") &&
        w.TargetId==s.Player.IdentityId && s.Cards[id].Ready && Active(e,s) && s.Zones[Zone.Allies].Any(c=>!s.Cards[c].Ready);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Prepend(s,new Effect(EffectKind.Chosen,id));
        return false;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ConcernsYou(s) && ev.Kind==EventKind.CardPlayed && ev.SourceId is {} card && e.Definition(s,card).Type!="event" && s.Cards[id].Ready &&
            e.HasTrait(s,card,"Aerial") && Active(e,s) && s.Zones[Zone.Allies].Any(c=>!s.Cards[c].Ready))
            yield return new(id,AbilityType.Response,Offer:("Exhaust Flight Squadron?","ready","Ready an ally"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId is {} c){Exhaust(s,x.SourceId);Ready(s,c);return;}
        var options=s.Zones[Zone.Allies].Where(a=>!s.Cards[a].Ready && CanReady(s,a))
            .Select(a=>(a,e.TargetName(s,a),new List<Effect>{x with {TargetId=a}})).ToList();
        if(options.Count>0)e.Pause(s,x.SourceId,"Ready an ally.",options);
    }
}

[Card("53021")]
internal sealed class Reserve : CardScript
{
    static string? Held(GameState s,string id)=>s.Zones[Zone.Captured].FirstOrDefault(c=>s.Cards[c].AttachedTo==id);
    public override bool DiscardCapturedOnLeave=>true;
    public override bool ResourceForAnyPlayer=>true;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Cards[id].Ready && Held(s,id)==null &&
        s.Zones[Zone.Hand].Any(c=>e.Definition(s,c).Type=="resource");
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>
        e.Pause(s,id,"Choose a resource to reserve.",s.Zones[Zone.Hand].Where(c=>e.Definition(s,c).Type=="resource")
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        Move(s,x.TargetId!,Zone.Captured);
        s.Cards[x.TargetId!].AttachedTo=x.SourceId;
    }
    public override IEnumerable<string> ResourcesForPayment(GameEngine e,GameState s,string id,string? payingFor)
    {
        if(Held(s,id) is not {} c)yield break;
        var factor=payingFor==null?1:GameEngine.Script(s,c).ResourceMultiplier(e,s,c,payingFor);
        foreach(var r in e.HandResources(s,c))
            for(var i=0;i<r.Amount*factor;i++)yield return r.Symbol;
    }
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)
    {
        var c=Held(s,id)!;s.Cards[c].AttachedTo=null;Move(s,c,Zone.PlayerDiscard);
    }
}

[Card("53023")]
internal sealed class Captain : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.Identity(s).AlterEgoFace is "53001b" or "54001b";
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>CanResolvePaidAbility(e,s,id) && e.CanPaySymbol(s,"Physical",id);
    public override bool AbilityExhausts=>false;
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>1;
    public override string AbilityRequiredSymbol=>"Physical";
    static string? Shield(GameState s)=>s.Cards.Values.FirstOrDefault(c=>c.DefinitionId=="53034" && c.OwnerId==s.Player.Id &&
        c.Zone is Zone.Hand or Zone.PlayerDeck or Zone.PlayerDiscard or Zone.SetAside or Zone.Upgrades)?.Id;
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero &&
        s.Cards[id].Ready && Shield(s) is {} c && s.Cards[c].Zone!=Zone.Hand;
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)
    {
        Exhaust(s,id);
        var c=Shield(s)!;
        var zone=s.Cards[c].Zone;
        if(zone==Zone.Upgrades)
        {
            e.ReturnToHand(s,c);
            e.QueueTarget(s,id,EffectKind.Damage,4,"damage");
        }
        else Move(s,c,Zone.Hand);
        if(zone==Zone.PlayerDeck)Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}

[Card("53024")]
internal sealed class Wingman : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>GameEngine.FriendlyCharacters(s)
        .Where(c=>s.Cards[c].Zone==Zone.Allies && e.HasTrait(s,c,"Aerial") &&
            !s.Cards.Values.Any(u=>u.AttachedTo==c && u.DefinitionId=="53024")).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>
        e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override bool CanPreventConsequence(GameEngine e,GameState s,string source,string ally)=>
        s.Cards[source].AttachedTo is {} c && c!=ally && s.Cards[c].Ready && e.HasTrait(s,ally,"Aerial");
    public override void HandleEffect(GameEngine e,GameState s,Effect x)=>Exhaust(s,s.Cards[x.SourceId].AttachedTo!);
}

[Card("53035")]
internal sealed class Bucky : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AttackResolved && ev.SourceId==id && ev.Amount>0 && e.SchemeTargets(s,id).Count>0)
            yield return new(id,AbilityType.Response,Offer:("Remove two threat?","remove","Remove"),
                Effects:[new(EffectKind.Target,id,Amount:2,Detail:"scheme")]);
    }
}

[Card("53036")]
internal sealed class MistyKnight : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.AllyThwarting && w.SourceId==id && s.Zones[Zone.EncounterDeck].Count>0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Pause(s,id,"Discard one of the top two encounter cards.",s.Zones[Zone.EncounterDeck].Take(2).Select(c=>
            (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var card=x.TargetId!;
        if(GameEngine.PendingWindow(s) is {} w)w.Amount+=EagleEyed.Icons(e,s,card);
        Move(s,card,Zone.EncounterDiscard);
    }
}
