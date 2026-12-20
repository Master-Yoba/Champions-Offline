using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Silk;

[Card("52001a","52001b")]
internal sealed class SilkSense : CardScript
{
    public override bool HoldsFaceUp => true;
    public override bool AbilityExhausts => false;
    internal static List<string> Held(GameState s,string? host=null) => s.Zones[Zone.Captured]
        .Where(c=>s.Cards[c].AttachedTo==(host??s.Player.IdentityId) && s.Cards[c].OwnerId=="encounter").ToList();
    internal static List<string> Matching(GameEngine e,GameState s,string target) =>
        Held(s).Where(c=>e.Definition(s,c).SetCode==e.Definition(s,target).SetCode).ToList();

    internal static void Spend(GameEngine e,GameState s,string card)
    {
        s.Cards[card].AttachedTo=null;
        e.Discard(s,card);
        if(s.Cards[card].DefinitionId=="52031") e.DamageCharacter(s,s.Player.IdentityId,2);
    }
    internal static void Tuck(GameEngine e,GameState s,string card,bool playerEffect=true)
    {
        var host=playerEffect?s.Zones[Zone.Supports].FirstOrDefault(c=>s.Cards[c].DefinitionId=="52028"):null;
        host??=s.Player.IdentityId;
        Move(s,card,Zone.Captured);
        s.Cards[card].AttachedTo=host;
        var held=Held(s,host);
        if(host!=s.Player.IdentityId)
        {
            if(held.Count>=2) e.Pause(s,host,"Discard Silk Sense Overload?",[
                ("discard","Discard",[new(EffectKind.Chosen,host)]),("pass","Keep",[])]);
        }
        else if(held.Count>4)
            e.Pause(s,host,"Keep four cards. Choose one to discard.",held.Select(c=>
                (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,host,c,Detail:"limit")})).ToList());
    }

    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Player.Form==Form.AlterEgo && s.RoundUses.GetValueOrDefault(id)==0 && Held(s).Count>0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        UseLimit(s.RoundUses,id);
        e.Pause(s,id,"Discard a tucked card to draw two.",Held(s).Select(c=>
            (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"draw")})).ToList());
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(!ConcernsYou(s) || id!=s.Player.IdentityId || s.Player.Form!=Form.Hero) yield break;
        var card=ev.Kind switch
        {
            EventKind.EnemyDefeated or EventKind.SchemeDefeated => ev.TargetId,
            EventKind.TreacheryRevealed when ev.TargetId==id => ev.SourceId,
            _=>null
        };
        if(card!=null && e.Definition(s,card).Type is "minion" or "side_scheme" or "treachery" &&
            s.Cards[card].OwnerId=="encounter" && s.Cards[card].Zone is Zone.Minions or Zone.SideSchemes or Zone.EncounterDiscard)
            yield return new(id,AbilityType.Response,Offer:("Silk Sense: tuck "+e.TargetName(s,card)+"?","tuck","Tuck"),
                Effects:[new(EffectKind.Chosen,id,card,Detail:"tuck")]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var c=effect.TargetId!;
        if(effect.Detail=="tuck")
        {
            if(s.Zones[Zone.EncounterDiscard].Contains(c)) Tuck(e,s,c);
            return;
        }
        Spend(e,s,c);
        if(effect.Detail=="draw" && s.Phase!=Phase.GameOver) e.Prepend(s,new Effect(EffectKind.Draw,effect.SourceId,Amount:2));
    }
}

[Card("52008")]
internal sealed class EideticMemory : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind==WindowKind.EncounterReveal && w.TargetId==s.Player.IdentityId && s.Cards[id].Ready && s.Cards[w.SourceId].Zone==Zone.Resolving &&
        SilkSense.Matching(e,s,w.SourceId).Count>0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var card=w.SourceId;
        Exhaust(s,id);
        w.Cancelled=true;
        e.FinishWindow(s);
        s.Cards[card].Counters.Remove("internal:reveal-cancelled");
        s.Queue.RemoveAll(x=>x.Kind==EffectKind.FinishReveal && x.SourceId==card);
        e.Pause(s,id,"Reveal a matching tucked card instead.",SilkSense.Matching(e,s,card).Select(c=>
            (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,Cards:[card])})).ToList());
        return true;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var incoming=effect.Cards![0];var replacement=effect.TargetId!;
        s.Cards[replacement].AttachedTo=null;
        Move(s,replacement,Zone.Resolving);
        foreach(var key in new[]{"dealt-reveal","internal:deck-reveal"})
            if(s.Cards[incoming].Counters.Remove(key)) s.Cards[replacement].Counters[key]=1;
        s.EncounterReveals.Remove(incoming);
        e.Prepend(s,new Effect(EffectKind.RevealCard,replacement));
        SilkSense.Tuck(e,s,incoming);
    }
}

[Card("52010","52011","52012")]
internal sealed class BasicUpgrades : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        s.Cards[id].Ready && s.Player.Form==Form.Hero && (s.Cards[id].DefinitionId switch
        {
            "52010"=>w.Kind==WindowKind.BasicPower && w.Detail=="thwart" && SilkSense.Matching(e,s,w.TargetId).Count>0,
            "52011"=>w.Kind==WindowKind.BasicPower && w.Detail=="attack",
            _=>w.Kind==WindowKind.HeroDefending && s.Activation?.DefenderId==s.Player.IdentityId
        });
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        Exhaust(s,id);
        if(w.Kind==WindowKind.BasicPower)
        {
            w.Amount+=SilkSense.Matching(e,s,w.TargetId).Count;
            if(w.Detail=="attack")w.Piercing=true;
        }
        else
        {
            var a=s.Activation!;
            var n=SilkSense.Matching(e,s,a.EnemyId).Count;
            a.Defense+=n;a.DefenseBonus+=n;
            a.Then.Add(new(EffectKind.Chosen,id));
        }
        return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(s.Zones[Zone.EncounterDiscard].LastOrDefault() is {} top) SilkSense.Tuck(e,s,top);
    }
}
