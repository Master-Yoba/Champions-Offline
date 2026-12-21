using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.TricksterTakeover;

[Card("55027a","55027b","55028a","55028b","55033a","55033b")]
internal sealed class Worlds : CardScript
{
    // The global dials are public counters, never additional attack or thwart targets.
    internal static Dictionary<string,int> Dials(GameState s)=>s.Cards[s.MainScheme.CardId].Counters;
    public override void SchemeSetup(GameEngine e,GameState s,string id)
    {
        Dials(s)["Loki HP"]=20*GameEngine.PlayerCount(s);
        var real=s.Villain.CardId;
        Move(s,real,Zone.SetAside);
        var pool=s.Zones[Zone.SetAside].Where(c=>GameEngine.Script(s,c) is Avatar).ToList();
        var active=pool[e.Rng.Next(s.Random,pool.Count)];
        Move(s,active,Zone.Villain);
        s.Villain.CardId=active;
        foreach(var c in s.Zones[Zone.SetAside].Where(c=>GameEngine.Script(s,c) is Synergy).ToArray())Move(s,c,Zone.Environments);
        if(s.Setup.Difficulty=="expert")Focus.Attach(e,s,false);
        s.Villain.MaxHealth=s.Villain.Health=e.VillainHitPoints(s,active);
    }
    static void Advance(GameState s)=>Dials(s)["Worlds Collide"]=Dials(s).GetValueOrDefault("Worlds Collide")+1;
    public override bool TakesOverCompletion(GameEngine e,GameState s,string id)=>true;
    public override bool? CompletionLoses(GameEngine e,GameState s,string id)=>false;
    public override void MainSchemeCompleted(GameEngine e,GameState s,string id)
    {
        s.MainScheme.Threat=0;
        Advance(s);
    }
    public override bool ReplaceIdentityDefeat(GameEngine e,GameState s,string source,string identity)
    {
        s.Player.Health=1;
        if(s.Player.Form!=Form.AlterEgo)e.SetForm(s,Form.AlterEgo);
        Advance(s);
        return true;
    }
    public override string? WinCondition(GameEngine e,GameState s,string id)=>Dials(s)["Loki HP"]<=0?"Loki, God of Lies was defeated.":null;
    public override string? LossCondition(GameEngine e,GameState s,string id)=>Dials(s).GetValueOrDefault("Worlds Collide")>=2 &&
        s.Phase!=Phase.Player && s.Queue.Count==0?"Worlds Collide was completed.":null;
}

[Card("55029a","55030a","55031a","55032a","55029b","55030b","55031b","55032b")]
internal sealed class Avatar : CardScript
{
    public override CardPresentation Presentation=>new(ConcealSetAside:true);
    public override bool ReplacesZeroHealth=>true;
    internal static void Shatter(GameState s,int amount)
    {
        var counters=s.Cards[s.Villain.CardId].Counters;
        counters["shatter"]=Math.Max(0,counters.GetValueOrDefault("shatter")+amount);
    }
    internal static string Swap(GameEngine e,GameState s)
    {
        var pool=s.Zones[Zone.SetAside].Where(c=>GameEngine.Script(s,c) is Avatar).ToList();
        var next=pool[e.Rng.Next(s.Random,pool.Count)];
        // The active instance owns the dial, counters, statuses, attachments and pending targets.
        // Swap only the printed faces. Even a figment returns to the pool front up.
        var id=s.Villain.CardId;
        var old=s.Cards[id].DefinitionId[..^1]+"a";
        var face=s.Cards[next].DefinitionId;
        s.Cards[next]=s.Cards[next] with {DefinitionId=old};
        s.Cards[id]=s.Cards[id] with {DefinitionId=face};
        Emit(s,"Swap","Swapped to "+e.Definition(s,id).Name+".",id);
        return face;
    }
    public override bool ReplacesVillainDefeat(GameEngine e,GameState s,string id)
    {
        var players=GameEngine.PlayerCount(s);
        var face=s.Cards[id].DefinitionId;
        Shatter(s,5*players);
        s.Cards[id]=s.Cards[id] with {DefinitionId=face[..^1]+"b"};
        s.Cards[id].Counters.Remove("shatter",out var damage);
        var dials=Worlds.Dials(s);
        dials["Loki HP"]=Math.Max(0,dials["Loki HP"]-damage);
        Emit(s,"Flip","Fading Figment dealt "+damage+" damage to Loki, God of Lies.",id);
        if(dials["Loki HP"]==0)return true;
        Swap(e,s);
        // Step 2 sets the dial to printed HP. Focus stays attached and still modifies the maximum.
        s.Villain.Health=GameEngine.HitPoints(s,e.Definition(s,id));
        var crossedHalf=dials["Loki HP"]<=10*players && dials["Loki HP"]+damage>10*players;
        var followUp=GameEngine.PlayerOrder(s).Select(p=>new Effect(EffectKind.DealEncounters,id,p.Id)).ToList();
        followUp.Add(new(EffectKind.Chosen,id,Detail:"shatter:"+face+(crossedHalf?":half":"")));
        e.Prepend(s,[..followUp]);
        return true;
    }
    public override void Activating(GameEngine e,GameState s,string id,Activation a)
    {
        if(s.Cards[id].DefinitionId=="55032a")a.Amount+=Treacheries(e,s,1);
    }
    internal static int Treacheries(GameEngine e,GameState s,int count)=>e.DiscardEncounterCards(s,count).Count(c=>e.Definition(s,c).Type=="treachery");
    public override void AfterBoostResolved(GameEngine e,GameState s,string id,string boost,Activation a)
    {
        if(s.Cards[id].DefinitionId=="55029a" && e.Definition(s,boost).Type=="treachery")
            e.Prepend(s,new Effect(EffectKind.Chosen,id,boost,Detail:"boost"));
    }
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>true;
    public override void PaymentCancelled(GameEngine e,GameState s,string holder,string card)=>Deal(s,PendingBoost(s));
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)=>PendingBoost(s);
    static string PendingBoost(GameState s)=>s.Activation!.BoostIds.Single(c=>s.Cards[c].Counters.Remove("internal:rascal"));
    static void Deal(GameState s,string c)
    {
        s.Cards[c].AttachedTo=null;
        Move(s,c,Zone.DealtEncounter);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.TreacheryRevealed && s.Cards[id].DefinitionId is "55030a" or "55031a")
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,Detail:s.Cards[id].DefinitionId)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        switch(effect.Detail)
        {
            case "55030a":e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,1));
                Enchantment.Pick(e,s,id,"Place 1 threat.",s.Zones[Zone.SideSchemes],EffectKind.AddThreat,1);break;
            case "55031a":e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,1));
                Enchantment.Pick(e,s,id,"Damage an ally.",s.Zones[Zone.Allies],EffectKind.DamageFriendly,1);break;
            case string d when d.StartsWith("shatter:"):
                var parts=d.Split(':');
                var players=GameEngine.PlayerCount(s);
                Synergy.Add(s,parts[1] switch {"55029a"=>"55055","55030a"=>"55054","55031a"=>"55052",_=>"55053"},players);
                if(parts.Length>2)
                {
                    var real=s.Zones[Zone.SetAside].Single(c=>s.Cards[c].DefinitionId=="55027a");
                    s.Cards[real]=s.Cards[real] with {DefinitionId="55027b"};
                    GameEngine.AsFirstPlayer(s,id,()=>Focus.Attach(e,s,true));
                }
                break;
            case "boost":
                if(!e.CanAfford(s,id,1)){Deal(s,effect.TargetId!);break;}
                s.Cards[effect.TargetId!].Counters["internal:rascal"]=1;
                s.Payment=new(NextId(s),s.Player.Id,id,1,Ability:true){ByEffect=true};
                break;
        }
    }
}

[Card("55034a","55034b")]
internal sealed class Focus : CardScript
{
    internal static void Attach(GameEngine e,GameState s,bool revealed)
    {
        var card=s.Cards.Values.Single(c=>c.DefinitionId=="55034a");
        if(card.Zone==Zone.SetAside)
        {
            Move(s,card.Id,Zone.Attachments);
            s.Cards[card.Id].AttachedTo=s.Villain.CardId;
        }
        else s.Cards[card.Id]=card with {DefinitionId="55034b"};
        e.RefreshVillainHitPoints(s);
        if(!revealed)return;
        e.DiscardEncounterCards(s,2*GameEngine.PlayerCount(s));
        GameEngine.EachPlayer(s,card.Id,()=>e.DiscardTopOfDeck(s,5));
        if(s.Setup.Difficulty!="expert")return;
        var scepter=s.Cards.Values.Single(c=>c.DefinitionId=="55036");
        if(scepter.Zone is Zone.EncounterDeck or Zone.EncounterDiscard or Zone.SetAside)
            e.Prepend(s,new Effect(EffectKind.RevealCard,scepter.Id),new Effect(EffectKind.Chosen,card.Id,scepter.Id));
        else e.GiveTough(s,s.Villain.CardId);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(s.Cards[effect.TargetId!].Zone!=Zone.Attachments)e.GiveTough(s,s.Villain.CardId);
    }
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        stat==Stat.HitPoints && target==s.Villain.CardId?(s.Cards[source].DefinitionId=="55034a"?2:3)*GameEngine.PlayerCount(s):0;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        keyword==Keyword.Steady && target==s.Villain.CardId?1:0;
}

[Card("55055")]
internal sealed class UnifiedFront : Synergy
{
    public override CardPresentation Presentation=>new(ResourceAbility:new("Wild","Remove one synergy counter for two wild resources.","Requires a synergy counter."));
}

[Card("55052","55053","55054")]
internal class Synergy : CardScript
{
    internal static void Add(GameState s,string code,int amount)
    {
        var card=s.Cards[s.Zones[Zone.Environments].Single(c=>s.Cards[c].DefinitionId==code)];
        card.Counters["synergy"]=Math.Min(GameEngine.PlayerCount(s),card.Counters.GetValueOrDefault("synergy")+amount);
    }
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        s.Cards[id].Counters.GetValueOrDefault("synergy")>0 && s.Cards[id].DefinitionId switch
        {
            "55052"=>w.Kind is WindowKind.AllyAttacking or WindowKind.AbilityAttack || w.Kind==WindowKind.BasicPower&&w.Detail=="attack"
                || w.Kind==WindowKind.EventPlaying&&e.IsEventAction(s,w.SourceId,"attack"),
            "55053"=>w.Kind is WindowKind.CharacterDamage or WindowKind.AttackDamage && w.TargetId==s.Player.IdentityId && w.Amount>0,
            "55054"=>w.Kind==WindowKind.AllyThwarting || w.Kind==WindowKind.BasicPower&&w.Detail=="thwart"
                || w.Kind==WindowKind.EventPlaying&&e.IsEventAction(s,w.SourceId,"thwart"),
            _=>false
        };
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        s.Cards[id].Counters["synergy"]--;
        if(w.Kind==WindowKind.EventPlaying)
        {
            var key=s.Cards[id].DefinitionId=="55052"?"event:damage":"event:threat";
            var counters=s.Cards[w.SourceId].Counters;
            counters[key]=counters.GetValueOrDefault(key)+4;
        }
        else w.Amount=s.Cards[id].DefinitionId=="55053"?Math.Max(0,w.Amount-4):w.Amount+4;
        return false;
    }
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>
        s.Cards[id].DefinitionId=="55055" && s.Cards[id].Counters.GetValueOrDefault("synergy")>0?["Wild","Wild"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>s.Cards[id].Counters["synergy"]--;
}
