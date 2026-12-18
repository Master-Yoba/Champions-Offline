using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45085a","45085b")]
internal sealed class Horsemen : CardScript
{
    internal static void Next(GameState s) => GameEngine.SetActiveVillain(s,
        s.Villains.Single(v=>v.Order==s.Villain.Order%s.Villains.Count+1));

    public override void SchemeSetup(GameEngine e,GameState s,string id)
    {
        var pool=s.Villains.ToList();
        for (int i=1;pool.Count>0;i++)
        {
            var v=pool[e.Rng.Next(s.Random,pool.Count)];
            pool.Remove(v);
            v.Order=i;
        }
        GameEngine.SetActiveVillain(s,s.Villains.Single(v=>v.Order==1));
        var sides=s.Zones[Zone.EncounterDeck].Where(c=>e.Definition(s,c) is {SetCode:"four_horsemen",Type:"side_scheme"}).ToList();
        GameEngine.EachPlayer(s,id,()=>{
            var side=sides[e.Rng.Next(s.Random,sides.Count)];
            sides.Remove(side);
            e.RevealEffects(s,side);
        });
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed && GameEngine.IsVillain(s,ev.SourceId))
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>Next(s));
    }
}

[Card("45081a","45081b","45082a","45082b","45083a","45083b","45084a","45084b",
      "45086","45087","45088","45089","45096")]
internal sealed class Rider : CardScript
{
    internal static bool Equipped(GameState s,string id,string? except=null) =>
        s.Zones[Zone.Attachments].Any(c=>c!=except && s.Cards[c].AttachedTo==id && s.Cards[c].DefinitionId is "45090" or "45091");
    public override bool CountsAsHavingHitPoints(GameState s,string id) => Equipped(s,id);
    internal static void CheckVictory(GameEngine e,GameState s,string? except=null)
    {
        if (s.Villains.All(v=>v.Health==0 && !Equipped(s,v.CardId,except)))
            e.EndGame(s,"Victory","All four Horsemen were defeated.");
    }
    public override bool ReplacesVillainDefeat(GameEngine e,GameState s,string id)
    {
        CheckVictory(e,s);
        return true;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedInterrupt,Effects:[new(EffectKind.Chosen,id)]);
        if (ev.Kind==EventKind.EnemyAttacked && ev.SourceId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,Detail:"attack")]);
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id) =>
        e.Prepend(s,new Effect(EffectKind.Chosen,s.Villain.CardId),new(EffectKind.Chosen,id,Detail:"next"));
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        if (x.Detail=="next")
        {
            Horsemen.Next(s);
            e.Prepend(s,new Effect(EffectKind.Chosen,s.Villain.CardId));
            return;
        }
        if (x.Detail=="attack" && GameEngine.VillainOf(s,id)?.Health==0 && !Equipped(s,id)) return;
        switch (s.Cards[id].DefinitionId[..5])
        {
            case "45081": case "45086":
                var choices=s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Where(c=>Controls(s,c)&&e.CanLeavePlay(s,c)).ToList();
                if (choices.Count==1) e.Discard(s,choices[0]);
                if (choices.Count>1) e.Pause(s,id,"Discard an upgrade or support.",choices.Select(c=>
                    (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Discard,id,c)})).ToList());
                break;
            case "45082": case "45087": e.DiscardTopOfDeck(s,10); break;
            case "45083": case "45088": s.Cards[s.Player.IdentityId].Counters["blank-until-villain-phase"]=1; break;
            case "45084": case "45089":
                e.Prepend(s,[..s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(c=>new Effect(EffectKind.DamageFriendly,id,c,1))]);
                break;
        }
    }
}

[Card("45090","45091")]
internal sealed class Mount : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e,GameState s,string id) =>
        s.Cards[id].DefinitionId=="45091" ? [s.Villains.Single(v=>v.Key=="death").CardId] :
        s.Villains.Where(v=>!e.HasTrait(s,v.CardId,"Aerial")).GroupBy(v=>v.Health).OrderBy(g=>g.Key).FirstOrDefault()?.Select(v=>v.CardId).ToList()??[];
    public override void InitializeInPlay(GameEngine e,GameState s,string id)
    {
        if (s.Cards[id].DefinitionId=="45091") GameEngine.SetActiveVillain(s,s.Villains.Single(v=>v.Key=="death"));
    }
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target) =>
        s.Cards[source].DefinitionId=="45090" && s.Cards[source].AttachedTo==target ? ["Aerial"] : [];
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        keyword==Keyword.Retaliate && s.Cards[source].DefinitionId=="45091" && s.Cards[source].AttachedTo==target ? 1 : 0;
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind==WindowKind.HeroAttackResolved && w.TargetId==s.Cards[id].AttachedTo && s.Player.Form==Form.Hero;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Prepend(s,new Effect(EffectKind.Chosen,w.TargetId),new(EffectKind.Discard,id,id));
        return false;
    }
    public override void OnDetached(GameEngine e,GameState s,string id,string host) => Rider.CheckVictory(e,s,id);
}

[Card("45092","45093","45094","45095")]
internal sealed class RiderActivation : CardScript
{
    static EnemyState Target(GameState s,string id) => s.Villains.Single(v=>
        s.Cards[v.CardId].DefinitionId[..5]==(int.Parse(s.Cards[id].DefinitionId)-11).ToString());
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var v=Target(s,id);
        if (v.Health==0) v.Health=Math.Min(2,v.MaxHealth);
        else if (e.HealTargets(s).Contains(v.CardId)) e.Heal(s,v.CardId,2);
        v.Status.Tough=1;
        e.Prepend(s,new Effect(EffectKind.Activate,v.CardId,id,Detail:"normal"));
    }
    public override void AfterActivation(GameEngine e,GameState s,string id,Activation a,bool asBoost)
    {
        if (asBoost) e.Prepend(s,new Effect(EffectKind.Activate,Target(s,id).CardId,id,Detail:"normal",Optional:true));
    }
}
