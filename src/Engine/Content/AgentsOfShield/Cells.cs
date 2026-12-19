using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50104a","50104b")]
internal sealed class Upgrading : CardScript
{
    static List<string> Upgrades(GameState s) => s.Zones[Zone.SetAside].Where(c=>s.Cards[c].DefinitionId is "50109" or "50110" or "50111" or "50112").ToList();
    static void Upgrade(GameEngine e, GameState s)
    {
        var pool = Upgrades(s);
        if (pool.Count > 0) e.PutEnvironmentIntoPlay(s,pool[e.Rng.Next(s.Random,pool.Count)]);
    }
    public override void SchemeSetup(GameEngine e,GameState s,string id)
    {
        var cells = s.Zones[Zone.SetAside].Where(c=>Cell.Front(s,c)).ToList();
        while (cells.Count > 0)
        {
            var c = cells[e.Rng.Next(s.Random,cells.Count)];
            cells.Remove(c);
            Move(s,c,Zone.SetAside);
        }
        Cell.Expose(e,s);
        if (s.Setup.Campaign?.Steps is ["rescued-captives",var saved,..] && int.TryParse(saved,out var n) && Cell.Top(s) is { } top)
            s.Cards[top].Counters["lock"]+=(3-Math.Clamp(n,0,4))*GameEngine.PlayerCount(s);
        Upgrade(e,s);
        if (s.Setup.Difficulty == "expert") Upgrade(e,s);
        s.Cards[s.MainScheme.CardId].Counters[GameEngine.RevealAfterMulligan] = 1;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect) => Adaptoid.Search(e,s,effect.SourceId);
    public override bool TakesOverCompletion(GameEngine e,GameState s,string id) => true;
    public override void MainSchemeCompleted(GameEngine e,GameState s,string id)
    {
        Upgrade(e,s);
        if (Upgrades(s).Count == 0) { e.EndGame(s,"Defeat","All Adaptoid upgrades are in play."); return; }
        s.MainScheme.Threat = 0;
        foreach (var c in s.Zones[Zone.EncounterDiscard].Where(c=>s.Cards[c].DefinitionId=="50113").ToList()) Move(s,c,Zone.EncounterDeck);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.AllyLeftPlay && ev.SourceId != null && s.Cards[ev.SourceId].DefinitionId is "50105b" or "50106b" or "50107b" or "50108b")
            yield return new(id,AbilityType.ForcedResponse,Resolve:() => {
                var c=ev.SourceId;
                Move(s,c,Zone.SetAside);
                e.FlipEncounter(s,c,s.Cards[c].DefinitionId[..^1]+"a");
                Cell.Expose(e,s);
            });
    }
}

[Card("50105a","50106a","50107a","50108a","50105b","50106b","50107b","50108b")]
internal sealed class Cell : CardScript
{
    internal static bool Front(GameState s,string id) => s.Cards[id].DefinitionId is "50105a" or "50106a" or "50107a" or "50108a";
    internal static string? Top(GameState s) => s.Zones[Zone.Environments].FirstOrDefault(c=>Front(s,c));
    internal static void Expose(GameEngine e,GameState s)
    {
        if (Top(s) == null && s.Zones[Zone.SetAside].FirstOrDefault(c=>Front(s,c)) is { } next)
            e.PutEnvironmentIntoPlay(s,next);
        s.Counters["holding-cell-deck"] = s.Zones[Zone.SetAside].Count(c=>Front(s,c))+(Top(s)==null?0:1);
    }
    public override void InitializeInPlay(GameEngine e,GameState s,string id)
    {
        if (Front(s,id)) s.Cards[id].Counters["lock"] = 2*GameEngine.PlayerCount(s);
    }
    internal static void Unlock(GameEngine e,GameState s,int n)
    {
        if (Top(s) is not { } id) return;
        var tokens=s.Cards[id].Counters;
        tokens["lock"]=Math.Max(0,tokens.GetValueOrDefault("lock")-n);
        if (tokens["lock"]>0) return;
        tokens.Remove("lock");
        e.ChoosePlayer(s,id,"Who will control the Inhuman?",()=>[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Amount>0) { s.Payment=new(NextId(s),s.Player.Id,id,effect.Amount,Ability:true,Required:effect.Detail); return; }
        if (!Front(s,id)) return;
        e.FlipEncounter(s,id,s.Cards[id].DefinitionId[..^1]+"b");
        MadTitansShadow.MadTitanCampaign.PutAllyIntoPlay(e,s,id,s.CurrentPlayer);
        Expose(e,s);
    }
    public override bool AbilityExhausts => false;
    static (string,int) Price(GameState s,string id) => s.Cards[id].DefinitionId switch
    {
        "50105a"=>("Energy",2),"50106a"=>("Mental",2),"50107a"=>("Wild",1),_=>("Physical",2)
    };
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id) => Top(s)==id && s.Player.Form==Form.Hero;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)
    {
        var (symbol,n)=Price(s,id);
        return CanResolvePaidAbility(e,s,id) && (e.CanAfford(s,id,3) || e.CanPaySymbols(s,Enumerable.Repeat(symbol,n)));
    }
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        var (symbol,n)=Price(s,id);
        var choices=new List<(string,string,List<Effect>)>();
        if (e.CanAfford(s,id,3)) choices.Add(("any","Spend three resources",[new(EffectKind.Chosen,id,Amount:3)]));
        if (e.CanPaySymbols(s,Enumerable.Repeat(symbol,n))) choices.Add(("match","Spend "+n+" "+symbol,[new(EffectKind.Chosen,id,Amount:n,Detail:symbol)]));
        e.Pause(s,id,"Remove one lock counter.",choices);
    }
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id) => Unlock(e,s,1);
    public override bool ExemptFromAllyLimit(GameEngine e,GameState s,string id) => true;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        source==target && s.Cards[source].DefinitionId=="50107b" && keyword is Keyword.Ranged or Keyword.Overkill ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind!=EventKind.AllyThwarted || ev.SourceId!=id) yield break;
        if (s.Cards[id].DefinitionId=="50106b" && Top(s)!=null)
            yield return new(id,AbilityType.Response,Resolve:()=>Unlock(e,s,1));
        if (s.Cards[id].DefinitionId=="50105b" && e.SchemeTargets(s,id).Any(c=>c!=ev.TargetId))
            yield return new(id,AbilityType.Response,Resolve:()=>e.Pause(s,id,"Remove 1 threat.",e.SchemeTargets(s,id).Where(c=>c!=ev.TargetId)
                .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.RemoveThreat,id,c,1)})).ToList()));
    }
}
