using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45156","45157","45158")]
internal sealed class Celestial : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.SourceId==s.Cards[id].AttachedTo &&
            (s.Cards[id].DefinitionId=="45156" ? ev.Kind==EventKind.SchemeInitiated : ev.Kind==EventKind.AttackInitiated))
            yield return new(id,AbilityType.ForcedInterrupt,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var gear=s.Zones[Zone.Attachments].Where(c=>e.HasTrait(s,c,"Celestial") && s.Cards[c].AttachedTo==s.Villain.CardId).ToList();
        if (gear.Count==0) e.SearchAndReveal(s,d=>d.Type=="attachment" && d.Traits.Contains("Celestial"),true);
        else e.Prepend(s,[..gear.Select(c=>new Effect(EffectKind.Chosen,c))]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        if (x.Detail=="stun") { s.Player.Status.Stunned=1; e.Discard(s,id); return; }
        if (x.Detail=="hand")
        {
            if (s.Zones[Zone.Hand].Count>0)
                e.Pause(s,id,"Discard a card.",s.Zones[Zone.Hand].Select(c=>
                    (c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.DiscardFromHand,id,c)})).ToList());
            return;
        }
        if (s.Cards[id].AttachedTo is not {} v || e.DiscardTopOfDeck(s,1).FirstOrDefault() is not {} top) return;
        bool Has(string symbol)=>e.Definition(s,top).Resources.Any(r=>r.Symbol==symbol || r.Symbol=="Wild");
        if (s.Cards[id].DefinitionId=="45156")
        {
            if (Has("Energy") && e.HealTargets(s).Contains(v)) e.Heal(s,v,2);
            if (Has("Mental")) { s.Player.Status.Confused=1; e.Discard(s,id); }
            if (Has("Physical")) e.EnemyStatus(s,v).Tough=1;
        }
        else
        {
            var effects=new List<Effect>();
            if (Has("Energy")) effects.Add(new(EffectKind.DamageFriendly,id,s.Player.IdentityId,2));
            if (Has("Mental")) effects.Add(new(EffectKind.Chosen,id,Detail:"hand"));
            if (Has("Physical")) effects.Add(new(EffectKind.Chosen,id,Detail:"stun"));
            e.Prepend(s,[..effects]);
        }
    }
}

[Card("45163")]
internal sealed class Ritual : CardScript
{
    internal static string? Scheme(GameState s) => s.Zones[Zone.SideSchemes].FirstOrDefault(c=>s.Cards[c].DefinitionId=="45163");
    public override bool PersistsAtZeroThreat(GameEngine e,GameState s,string id) => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.ThreatPlaced && ev.TargetId==id && s.Cards[id].Counters["threat"]>=10)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.RemoveThreat,id,id,5),new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x) => GameEngine.EachPlayer(s,x.SourceId,()=>e.DealEncounter(s));
}

[Card("45159","45160","45161","45162")]
internal sealed class Akkaba : CardScript
{
    public override string? SchemeRedirect(GameEngine e,GameState s,string id) =>
        s.Cards[id].DefinitionId=="45159" ? Ritual.Scheme(s) : null;
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if (Ritual.Scheme(s) is {} side) e.Prepend(s,new Effect(EffectKind.AddThreat,id,side,5));
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (Ritual.Scheme(s) is not {} side) return;
        if (s.Cards[id].DefinitionId=="45161") e.Prepend(s,new Effect(EffectKind.AddThreat,id,side,1));
        else if (s.Cards[id].DefinitionId is "45159" or "45162")
            e.Pause(s,id,"Choose a boost effect.",[
                ("threat","Place 3 threat on Ancient Ritual",[new(EffectKind.AddThreat,id,side,3)]),
                ("boost","Add 3 boost icons",[new(EffectKind.Chosen,id)])]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x) => s.Activation!.Amount+=3;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (Ritual.Scheme(s) is not {} side) yield break;
        if (s.Cards[id].DefinitionId=="45161" && ev.Kind==EventKind.EnemyDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.AddThreat,id,side,2)]);
        if (s.Cards[id].DefinitionId!="45160") yield break;
        if (ev.Kind==EventKind.AllyDefeated && s.Activation is {Attack:true} a && a.EnemyId==id && a.TargetId==ev.SourceId)
            s.Cards[id].Counters["internal:ally-defeat"]=1;
        if (ev.Kind==EventKind.EnemyAttacked && ev.SourceId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.AddThreat,id,side,s.Cards[id].Counters.Remove("internal:ally-defeat")?3:1)]);
    }
}
