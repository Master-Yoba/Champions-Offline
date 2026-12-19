using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50087a","50087b","50088b","50089b")]
internal sealed class Embassy : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        var alert = s.Zones[Zone.EncounterDeck].Single(c => s.Cards[c].DefinitionId == "50090a");
        e.PutEnvironmentIntoPlay(s,alert);
        if (s.Setup.Difficulty == "expert") Alert.Add(e,s,2*GameEngine.PlayerCount(s));
        if (s.Setup.Campaign?.Steps is ["widow-survivors",var survivors,..] && int.TryParse(survivors,out var n))
            Alert.Add(e,s,n);
    }
    public override bool AdvancesWhenCleared => true;
    public override bool TakesOverCompletion(GameEngine e, GameState s, string id) => true;
    public override void MainSchemeCompleted(GameEngine e, GameState s, string id) =>
        e.EndGame(s,"Defeat","The embassy mission failed.");
    internal static IEnumerable<string> Captives(GameState s) =>
        GameEngine.AreaPlayers(s).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Allies])
            .Where(c => s.Cards[c].DefinitionId == "50091");
    static string? Next(GameState s) => s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == "50091");
    public override void MainSchemeCleared(GameEngine e, GameState s, string id)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "50087b": e.AdvanceMainSchemeStage(s); break;
            case "50088b":
                if (Next(s) == null) { e.AdvanceMainSchemeStage(s); return; }
                e.ChoosePlayer(s,id,"Who will control the rescued captive?",() => [new(EffectKind.Chosen,id,Detail:"rescue")]);
                break;
            case "50089b":
                var saved = Captives(s).Count();
                s.Counters["rescued-captives"] = saved;
                if (saved > 0) e.EndGame(s,"Victory","The captives escaped.");
                else e.EndGame(s,"Defeat","No rescued captive survived.");
                break;
        }
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "rescue")
        {
            var ally = Next(s)!;
            MadTitansShadow.MadTitanCampaign.PutAllyIntoPlay(e,s,ally,s.CurrentPlayer);
            Exhaust(s,ally);
            if (Next(s) == null) { e.AdvanceMainSchemeStage(s); return; }
            e.Pause(s,id,"Continue the rescue?",
                [("repeat","Search for another captive",[new(EffectKind.Chosen,id,Detail:"repeat")]),
                 ("advance","Extract the captives",[new(EffectKind.Chosen,id,Detail:"advance")])]);
        }
        else if (effect.Detail == "repeat") e.Prepend(s,new Effect(EffectKind.AddThreat,id,id,3*GameEngine.PlayerCount(s)));
        else e.AdvanceMainSchemeStage(s);
    }
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId!="50089b") return;
        if (!Captives(s).Any()) { e.EndGame(s,"Defeat","No rescued captive survived."); return; }
        if (Alert.High(s)) GameEngine.EachPlayer(s,id,()=>e.DealEncounter(s));
        else if (Alert.Find(s) is { } alert)
        {
            s.Cards[alert].Counters.Remove("threat");
            e.FlipEncounter(s,alert,"50090b");
        }
        if (s.Setup.Difficulty=="expert") Alert.Add(e,s,2*GameEngine.PlayerCount(s));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Cards[id].DefinitionId == "50089b" && ev.Kind == EventKind.AllyLeftPlay && !Captives(s).Any())
            yield return new(id,AbilityType.ForcedResponse,Resolve:() => e.EndGame(s,"Defeat","No rescued captive survived."));
    }
    public override List<string> ForcedAttackTargets(GameEngine e, GameState s, string source, string enemy) =>
        s.Cards[source].DefinitionId == "50089b" ? Captives(s).ToList() : [];
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Quickstrike && s.Setup.Difficulty=="expert" && s.Cards[source].DefinitionId == "50089b" && s.Cards[target].Zone == Zone.Minions ? 1 : 0;
}

[Card("50090a","50090b")]
internal sealed class Alert : CardScript
{
    internal static string? Find(GameState s) => s.Zones[Zone.Environments].FirstOrDefault(c => s.Cards[c].DefinitionId is "50090a" or "50090b");
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        High(s) && (s.Cards[target].DefinitionId,keyword) is ("50093",Keyword.Surge) or ("50094",Keyword.Incite) ? 1 : 0;
    internal static bool High(GameState s) => Find(s) is { } alert && s.Cards[alert].DefinitionId == "50090b";
    internal static void Add(GameEngine e, GameState s, int amount)
    {
        if (Find(s) is not { } id) return;
        var counters = s.Cards[id].Counters;
        counters["threat"] = Math.Max(0,counters.GetValueOrDefault("threat")+amount);
        if (counters["threat"] < 4*GameEngine.PlayerCount(s)) return;
        if (High(s)) { e.EndGame(s,"Defeat","The alert level reached its limit."); return; }
        counters.Remove("threat");
        e.FlipEncounter(s,id,"50090b");
    }
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat is Stat.Attack or Stat.Scheme && target == s.Villain.CardId && High(s) ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated || ev.Kind == EventKind.AllyDefeated && ev.Amount == 0)
            yield return new(id,AbilityType.ForcedResponse,Resolve:() => Add(e,s,1));
    }
    public override bool AbilityExhausts => false;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 1;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => CanResolvePaidAbility(e,s,id) && e.CanAfford(s,id,1);
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Counters.GetValueOrDefault("threat") > 0;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) => Add(e,s,-1);
}

[Card("50091")]
internal sealed class RescuedCaptive : CardScript
{
    public override bool CannotBeRemovedByAbilities => true;
    public override bool ExemptFromAllyLimit(GameEngine e, GameState s, string id) => true;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && e.SchemeTargets(s,id).Contains(s.MainScheme.CardId);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.RemoveSchemeThreat(s,s.MainScheme.CardId,GameEngine.PlayerCount(s),id);
}

[Card("50092")]
internal sealed class HeightenedReflexes : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Villain.CardId;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.AttachEncounterCard(s,id,s.Villain.CardId);
    public override void InitializeInPlay(GameEngine e, GameState s, string id) => s.Cards[id].Counters["leap"] = 4;
}

[Card("50093","50094","50095")]
internal sealed class Security : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        if (Alert.High(s)) s.Cards[id].Counters["acceleration"] = 1;
    }
    public override int AccelerationIcons(GameEngine e, GameState s, string id) => s.Cards[id].Counters.GetValueOrDefault("acceleration");
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.TargetId == id && ev.Kind is EventKind.EnemyDefeated or EventKind.SchemeDefeated)
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:() => Alert.Add(e,s,ev.Kind == EventKind.EnemyDefeated ? 1 : -GameEngine.PlayerCount(s)));
    }
}

[Card("50096","50097")]
internal sealed class SecurityCameras : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId == "50096")
        {
            if (s.Player.Form == Form.AlterEgo) { e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"scheme")); return; }
            var allies = GameEngine.FriendlyCharacters(s).Where(c=>s.Cards[c].Zone == Zone.Allies)
                .GroupBy(c=>e.HitPoints(s,c)-s.Cards[c].Damage).OrderByDescending(g=>g.Key).FirstOrDefault();
            if (allies == null) e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"attack"));
            else e.Pause(s,id,"Choose an ally with the most hit points.",allies.Select(c=>
                (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Activate,s.Villain.CardId,id,Detail:"attack-overkill",Cards:[c])})).ToList());
            return;
        }
        if (s.Player.Form == Form.AlterEgo) { Alert.Add(e,s,-1); e.Surge(s,id); return; }
        e.Prepend(s,s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(c=>new Effect(EffectKind.Chosen,id,c)).ToArray());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var c = effect.TargetId!;
        if (effect.Detail == "exhaust") { Exhaust(s,c); return; }
        if (effect.Detail == "alert" || !s.Cards[c].Ready) { Alert.Add(e,s,Alert.High(s)?2:1); return; }
        e.Pause(s,effect.SourceId,e.TargetName(s,c),[("exhaust","Exhaust",[effect with{Detail="exhaust"}]),
            ("alert","Raise Alert Level",[effect with{Detail="alert"}])]);
    }
}
