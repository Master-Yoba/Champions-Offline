using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50129a","50129b")]
internal sealed class Citizen : CardScript
{
    internal static bool Bolt(GameEngine e,GameState s,string c) => e.Definition(s,c).Type=="minion" && e.HasTrait(s,c,"Thunderbolt");
    internal static IEnumerable<string> Team(GameEngine e,GameState s) => s.Zones[Zone.Minions].Where(c=>Bolt(e,s,c));
    public override bool ReplacePhaseActivation(GameEngine e,GameState s,string id)
    {
        if (!Team(e,s).Any(c=>GameEngine.EngagedWithYou(s,c))) return false;
        s.Villain.Health=Math.Min(s.Villain.MaxHealth,s.Villain.Health+(s.Setup.Difficulty=="expert"?6:4));
        Emit(s,"ForcedInterrupt","Citizen V heals instead of activating.",id);
        return true;
    }
    public override bool ReplacesVillainDefeat(GameEngine e,GameState s,string id)
    {
        if (s.Zones[Zone.VictoryDisplay].Count(c=>Bolt(e,s,c))>=GameEngine.PlayerCount(s)) return false;
        s.Villain.Health=1;
        return true;
    }
    public override void RecordVictory(GameEngine e,GameState s,string id)
    {
        foreach (var c in Team(e,s)) s.Counters["thunderbolt:"+e.Definition(s,c).Name]=1;
    }
}

[Card("50130a","50130b","50131a","50131b")]
internal sealed class Backup : CardScript
{
    public override void SchemeSetup(GameEngine e,GameState s,string id)
    {
        var deck=s.Zones[Zone.EncounterDeck];
        var env=deck.Single(c=>s.Cards[c].DefinitionId=="50131a");
        e.PutEnvironmentIntoPlay(s,env);
        foreach (var c in deck.Where(c=>Citizen.Bolt(e,s,c) && e.HasTrait(s,c,"Elite")).ToList()) Move(s,c,Zone.SetAside);
        s.Cards[s.MainScheme.CardId].Counters[GameEngine.RevealAfterMulligan]=1;
    }
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        keyword==Keyword.Guard && s.Cards[source].Zone==Zone.MainScheme && Citizen.Bolt(e,s,target) ? 1 : 0;
    internal static void Engage(GameEngine e,GameState s,string c)
    {
        if (GameEngine.EngagedWithYou(s,c)) return;
        s.Cards[c].AttachedTo=null;
        s.Cards[c].AssignedTo=s.Player.Id;
        Emit(s,"Engage",e.TargetName(s,c)+" engages you.",c,s.Player.IdentityId);
        foreach(var scheme in s.Zones[Zone.SideSchemes].Where(m=>s.Cards[m].DefinitionId=="50162" && !GameEngine.TextBlanked(s,m)))
            BoltSchemes.Engaged(e,s,scheme,c);
        if (s.Cards[c].DefinitionId=="50161") e.Prepend(s,GameEngine.AsPerspective(s.CurrentPlayer,c),new Effect(EffectKind.Chosen,c),GameEngine.EndPerspective(c));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Detail==GameEngine.RevealAfterMulligan)
        {
            var env=s.Zones[Zone.Environments].Single(c=>s.Cards[c].DefinitionId=="50131a");
            var pool=s.Zones[Zone.SetAside].Where(c=>Citizen.Bolt(e,s,c)&&e.HasTrait(s,c,"Elite")).ToList();
            List<Effect> Reveal(bool attach)
            {
                var c=pool[e.Rng.Next(s.Random,pool.Count)];
                pool.Remove(c);
                return [new(EffectKind.RevealCard,c),new(EffectKind.Chosen,env,c,Detail:attach?"attach":"engaged")];
            }
            e.Prepend(s,[..GameEngine.EachPlayerEffects(s,id,()=>Reveal(false)),..Reveal(true)]);
            return;
        }
        if (effect.Detail=="backup")
        {
            var tied=Citizen.Team(e,s).GroupBy(c=>s.Cards[c].Damage).OrderByDescending(g=>g.Key).FirstOrDefault();
            if (tied!=null) e.Pause(s,id,"Choose the most damaged Thunderbolt.",
                tied.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"swap")})).ToList());
            return;
        }
        var target=effect.TargetId!;
        if (effect.Detail=="swap")
        {
            var old=Citizen.Team(e,s).FirstOrDefault(c=>s.Cards[c].AttachedTo==id);
            if (old!=null && old!=target)
                AsPlayer(s,s.Players.IndexOf(GameEngine.EngagedPlayer(s,target)),()=>Engage(e,s,old));
            s.Cards[target].Damage=Math.Max(0,s.Cards[target].Damage-GameEngine.PlayerCount(s)*(s.Setup.Difficulty=="expert"?2:1));
        }
        if (effect.Detail=="attach") e.FlipEncounter(s,id,"50131b");
        if (s.Cards[target].Zone!=Zone.Minions) return;
        if (effect.Detail!="engaged")
        {
            s.Cards[target].AttachedTo=id;
            s.Cards[target].AssignedTo=null;
        }
        if (s.Setup.Difficulty=="expert") e.GiveTough(s,target);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (s.Cards[id].Zone==Zone.MainScheme && ev.Kind==EventKind.AttackResolved && ev.TargetId is { } target && Citizen.Team(e,s).Contains(target))
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>Engage(e,s,target));
        if (s.Cards[id].DefinitionId!="50131b" || ev.Kind!=EventKind.RoundEnded) yield break;
        yield return new(id,AbilityType.ForcedInterrupt,Effects:[GameEngine.AsPerspective(s.FirstPlayer,id),
            new(EffectKind.Chosen,id,Detail:"backup"),GameEngine.EndPerspective(id)]);
    }
}

[Card("50139","50143","50148","50152","50156","50161")]
internal sealed class Elite : CardScript
{
    public override void HandleEffect(GameEngine e,GameState s,Effect effect) => Discard(e,s,effect.SourceId);
    internal static void Discard(GameEngine e,GameState s,string id)
    {
        if (s.Zones[Zone.Hand].Count>0) e.Pause(s,id,"Discard a card.",s.Zones[Zone.Hand].Select(c=>
            (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.DiscardFromHand,id,c)})).ToList());
    }
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        if (s.Cards[id].DefinitionId=="50161") Discard(e,s,id);
    }
    public override bool CanDefendAgainst(GameEngine e,GameState s,string enemy,string defender) =>
        s.Cards[enemy].DefinitionId!="50156" || e.HasTrait(s,defender,"Aerial");
    public override void Activating(GameEngine e,GameState s,string id,Activation a)
    {
        if (s.Cards[id].DefinitionId=="50143") e.GiveBoostCard(s,a);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.SourceId!=id || ev.Kind is not (EventKind.EnemySchemed or EventKind.EnemyAttacked)) yield break;
        switch (s.Cards[id].DefinitionId)
        {
            case "50139": yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.GiveTough(s,id)); break;
            case "50152": yield return new(id,AbilityType.ForcedResponse,Effects:s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(c=>new Effect(EffectKind.DamageFriendly,id,c,1)).ToList()); break;
            case "50148" when ev.Kind==EventKind.EnemySchemed:
                yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{
                    var card=s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId=="50149");
                    if (card!=null) e.AttachEncounterCard(s,card,id); else s.Player.Status.Confused=1;
                    Shuffle(s,Zone.EncounterDeck,e.Rng);
                });
                break;
        }
    }
}
