using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45101a","45101b","45102a","45102b")]
internal sealed class Apocalypse : CardScript
{
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        source==target && s.Cards[source].DefinitionId=="45102b" && keyword==Keyword.Overkill ? 1 : 0;
    public override bool ReplacesVillainDefeat(GameEngine e,GameState s,string id)
    {
        if (s.Zones[Zone.Attachments].Any(c=>s.Cards[c].AttachedTo==id && s.Cards[c].DefinitionId=="45105b"))
        {
            e.EndGame(s,"Victory","Apocalypse was defeated with No Longer Worthy attached.");
            return true;
        }
        foreach(var c in s.Zones[Zone.Attachments].Where(c=>s.Cards[c].AttachedTo==id).ToArray()) e.Discard(s,c);
        s.Villain.Health=s.Villain.MaxHealth=e.VillainHitPoints(s,id);
        var removed=RemoveThreat(s.MainScheme,e.Definition(s,id).Health);
        Emit(s,"Heal","Apocalypse healed all damage and removed "+removed+" threat.",id);
        return true;
    }
}

[Card("45103a","45103b")]
internal sealed class Age : CardScript
{
    public override void SchemeSetup(GameEngine e,GameState s,string id)
    {
        s.MainScheme.Limit=e.Definition(s,s.Villain.CardId).Health*GameEngine.PlayerCount(s);
        e.RevealEffects(s,s.Zones[Zone.SetAside].Single(c=>s.Cards[c].DefinitionId=="45104a"));
        RevealPrelate(e,s,id);
    }
    internal static void RevealPrelate(GameEngine e,GameState s,string id)
    {
        var pool=s.Zones[Zone.SetAside].Where(c=>e.Definition(s,c).SetCode=="prelates").ToList();
        if (pool.Count>0) GameEngine.AsFirstPlayer(s,id,()=>e.RevealEffects(s,pool[e.Rng.Next(s.Random,pool.Count)]));
    }
    public override bool TakesOverCompletion(GameEngine e,GameState s,string id) => true;
    public override bool? CompletionLoses(GameEngine e,GameState s,string id) => s.Cards[s.Villain.CardId].DefinitionId=="45102b";
    public override void MainSchemeCompleted(GameEngine e,GameState s,string id)
    {
        if (CompletionLoses(e,s,id)==true) e.EndGame(s,"Defeat","Apocalypse IV completed the main scheme.");
        else
        {
            s.MainScheme.Threat=0;
            e.AdvanceVillain(s,s.Villain,fromScheme:true);
            s.MainScheme.Limit=e.Definition(s,s.Villain.CardId).Health*GameEngine.PlayerCount(s);
        }
    }
}

[Card("45104a","45104b","45105a","45105b")]
internal sealed class Empire : CardScript
{
    internal static string? Prelate(GameEngine e,GameState s) =>
        s.Zones[Zone.Minions].FirstOrDefault(c=>e.HasTrait(s,c,"Prelate"));
    public override bool ThreatRemovalBlocked(GameEngine e,GameState s,string id) => Prelate(e,s)!=null;
    public override bool DefeatedRemovesFromGame(GameEngine e,GameState s,string id) => true;
    public override bool BlocksDamageTo(GameEngine e,GameState s,string id,string target) =>
        s.Cards[id].DefinitionId=="45105b" && s.Cards[id].AttachedTo==target && Prelate(e,s)!=null;
    public override void InitializeInPlay(GameEngine e,GameState s,string id)
    {
        if (s.Cards[id].DefinitionId=="45105b" && e.HealTargets(s).Contains(s.Villain.CardId))
            e.Heal(s,s.Villain.CardId,5*GameEngine.PlayerCount(s));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{
                Age.RevealPrelate(e,s,id);
                for(int p=0;p<s.Players.Count;p++)
                    if (p!=s.FirstPlayer && !s.Players[p].Eliminated) AsPlayer(s,p,()=>e.DealEncounter(s));
                var next=s.Cards[id].DefinitionId switch {"45104a"=>"45104b","45104b"=>"45105a",_=>"45105b"};
                e.RevealEffects(s,s.Zones[Zone.SetAside].Single(c=>s.Cards[c].DefinitionId==next));
            });
    }
}

[Card("45106","45107","45108","45109")]
internal sealed class Powers : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e,GameState s,string id) =>
        s.Cards[id].DefinitionId=="45109" ? s.Zones[Zone.Minions].GroupBy(c=>e.Definition(s,c).Health)
            .OrderByDescending(g=>g.Key).FirstOrDefault()?.ToList()??[] : [s.Villain.CardId];
    public override void InitializeInPlay(GameEngine e,GameState s,string id)
    {
        if (s.Cards[id].DefinitionId=="45109" && s.Cards[id].AttachedTo is {} m) s.Cards[m].Status.Tough=1;
    }
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        stat==Stat.HitPoints && s.Cards[source].AttachedTo==target && s.Cards[source].DefinitionId=="45109" ? 5 : 0;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        s.Cards[source].AttachedTo==target && (s.Cards[source].DefinitionId,keyword) switch {
            ("45107",Keyword.Overkill) or ("45108",Keyword.Stalwart or Keyword.Retaliate)=>true,_=>false } ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (s.Cards[id].DefinitionId=="45106" && ev.Kind==EventKind.EnemySchemed && ev.SourceId==s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedResponse,Effects:[..s.Zones[Zone.SideSchemes].Select(c=>new Effect(EffectKind.AddThreat,id,c,1))]);
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (s.Cards[id].DefinitionId!="45109") e.AttachEncounterCard(s,id,s.Villain.CardId);
    }
}

[Card("45110","45111")]
internal sealed class Wolf : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id) =>
        e.Prepend(s,new Effect(EffectKind.Activate,Empire.Prelate(e,s)??s.Villain.CardId,id,Detail:"normal"));
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a) =>
        e.EnemyStatus(s,Empire.Prelate(e,s)??s.Villain.CardId).Tough=1;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.DiscardEncounterCards(s,e.Definition(s,s.Villain.CardId).Health));
    }
}
