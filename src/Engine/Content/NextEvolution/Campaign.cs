using static MarvelChampions.Local.Engine.Operations;
using static MarvelChampions.Local.Engine.Content.MadTitansShadow.MadTitanCampaign;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[CampaignRules("next-evolution")]
internal sealed class EvolutionCampaign : CampaignRules
{
    internal static readonly Dictionary<string,string> Encounter = new()
    {
        ["40191a"]="40201", ["40193a"]="40200", ["40190a"]="40199",
        ["40192a"]="40203", ["40194a"]="40198", ["40195a"]="40202"
    };
    static string? Read(CampaignRun run,string key) => run.Log.FirstOrDefault(l=>l.Key==key)?.Value;
    static IEnumerable<string> Selected(CampaignRun run) =>
        run.Log.Where(l=>l.Key.StartsWith("scheme",StringComparison.Ordinal)).Select(l=>l.Value.Split(':')[0]);
    public override bool LossEndsCampaign(CampaignRun run) => run.Expert && run.ChapterIndex==4;
    public override void ValidateDeck(IReadOnlyDictionary<string,int> cards)
    {
        if (cards.GetValueOrDefault("40204")>0) throw new RuleViolation("Remove the basic Hope Summers ally for the NeXt Evolution campaign.");
    }
    public override IEnumerable<CampaignChoice> InitialChoices(Catalog catalog, CampaignRun run) => BeforeChapter(catalog,run);
    public override IEnumerable<CampaignChoice> BeforeChapter(Catalog catalog, CampaignRun run)
    {
        yield return new()
        {
            Key="scheme"+(run.ChapterIndex+1), Label="Choose a campaign side scheme",
            Options=Encounter.Keys.Except(Selected(run)).Select(c=>new CampaignChoiceOption(c,
                catalog.Definitions[c].Name+" / "+catalog.Definitions[Encounter[c]].Name,[c,c[..^1]+"b",Encounter[c]])).ToList()
        };
    }
    public override void Decide(Catalog catalog, CampaignRun run, CampaignChoice choice, CampaignResult? result, Random random)
    {
        var card=choice.Decision!;
        if (!Encounter.ContainsKey(card) || Selected(run).Contains(card)) throw new RuleViolation("Choose an unused campaign scheme.");
        CampaignPlay.Log(run,result,choice.Key,card,catalog.Definitions[card].Name+" (chosen)");
    }
    public override CampaignSetup ChapterSetup(Catalog catalog, CampaignRun run, CampaignSeat seat, Random random)
    {
        var chapter=run.ChapterIndex+1;
        List<string> steps=[];
        int? hp=null;
        if (run.Expert && seat.RemainingHitPoints is {} remaining)
        {
            if (remaining==0) steps.Add("rejoin");
            else
            {
                hp=remaining;
                if (remaining<CampaignPlay.PrintedHitPoints(catalog,seat)) steps.Add("heal");
            }
        }
        if (seat.Number==1)
        {
            var current=Read(run,"scheme"+chapter) ?? throw new RuleViolation("Choose a campaign scheme.");
            steps.Add("scheme:"+current);
            foreach (var c in Selected(run)) steps.Add("encounter:"+Encounter[c]);
            foreach (var entry in run.Log.Where(l=>l.Key.StartsWith("scheme",StringComparison.Ordinal) && l.Value.EndsWith(":earned",StringComparison.Ordinal)))
                steps.Add("reward:"+entry.Value[..5]+"b");
            if (chapter==2)
            {
                foreach (var title in (Read(run,"routed")??"").Split(',',StringSplitOptions.RemoveEmptyEntries)) steps.Add("exclude:"+title);
                steps.Add("saved:"+(Read(run,"morlocks")??"0"));
            }
            if (chapter>=4) steps.Add("hope:"+(Read(run,"hope"+(chapter-1))??"0"));
        }
        return new("next-evolution",chapter,HitPoints:hp,Steps:steps);
    }
    public override void Victory(Catalog catalog, CampaignRun run, GameState game, CampaignResult result)
    {
        var chapter=run.ChapterIndex+1;
        var key="scheme"+chapter;
        var scheme=Read(run,key)!;
        bool earned=game.Zones[Zone.Environments].Any(c=>game.Cards[c].DefinitionId==scheme[..^1]+"b");
        CampaignPlay.Log(run,result,key,scheme+(earned?":earned":":missed"),catalog.Definitions[scheme].Name+(earned?" (earned)":" (missed)"));
        if (chapter==1)
        {
            var names=game.Zones[Zone.Captured].Where(c=>game.Cards[c].AttachedTo==Siege.Routed(game))
                .Select(c=>catalog.Definitions[game.Cards[c].DefinitionId].Name).ToList();
            CampaignPlay.Log(run,result,"routed",string.Join(",",names),string.Join(", ",names));
            CampaignPlay.Log(run,result,"morlocks",Siege.Morlocks(game).Count.ToString());
        }
        if (chapter is 3 or 4 && EncounterHope.Find(game) is {} ally)
            CampaignPlay.Log(run,result,"hope"+chapter,game.Cards[ally].Damage.ToString());
        if (!run.Expert) return;
        foreach (var seat in run.Seats)
        {
            var player=game.Players[seat.Number-1];
            var hp=player.Eliminated ? 0 : Math.Min(player.Health,CampaignPlay.PrintedHitPoints(catalog,seat));
            seat.RemainingHitPoints=hp;
            CampaignPlay.Log(run,result,"hp",hp.ToString(),hp==0?"Defeated":hp+" HP",seat.Number);
        }
    }
}

[CampaignRules("next-evolution")]
internal sealed class EvolutionGame : CampaignGame
{
    static IEnumerable<string> Values(CampaignSetup config,string key) =>
        (config.Steps??[]).Where(x=>x.StartsWith(key+":",StringComparison.Ordinal)).Select(x=>x[(key.Length+1)..]);
    static int Number(CampaignSetup config,string key) => int.Parse(Values(config,key).FirstOrDefault()??"0");
    public override void Setup(GameEngine e, GameState s, CampaignSetup campaign)
    {
        var rewards=Values(campaign,"reward").ToArray();
        foreach (var c in rewards) e.PutEnvironmentIntoPlay(s,Create(s,c));
        if (campaign.Chapter==3)
        {
            foreach (var c in rewards) Juggernaut.Gain(s);
            var pool=s.Zones[Zone.EncounterDeck].Where(c=>s.Cards[c].DefinitionId=="40133").Take(GameEngine.PlayerCount(s))
                .Append(s.Zones[Zone.EncounterDeck].Single(c=>s.Cards[c].DefinitionId=="40132")).ToList();
            GameEngine.EachPlayer(s,s.MainScheme.CardId,()=>
            {
                int pick=e.Rng.Next(s.Random,pool.Count);
                Move(s,pool[pick],Zone.DealtEncounter);
                pool.RemoveAt(pick);
            });
            Shuffle(s,Zone.EncounterDeck,e.Rng);
        }
        if (campaign.Chapter>=4)
        {
            var scheme=campaign.Chapter==4 ? s.Zones[Zone.EncounterDeck].Single(c=>s.Cards[c].DefinitionId=="40146") : Grasp.Find(s)!;
            if (campaign.Chapter==4) e.PutSideSchemeIntoPlay(s,scheme);
            s.Cards[scheme].Counters["threat"]+=rewards.Length*GameEngine.PlayerCount(s);
        }
        if (campaign.Chapter is 1 or 3) AddScheme(e,s,campaign);
    }
    static void AddScheme(GameEngine e,GameState s,CampaignSetup campaign)
    {
        e.PutSideSchemeIntoPlay(s,Create(s,Values(campaign,"scheme").Single()));
        foreach (var code in Values(campaign,"encounter")) Move(s,Create(s,code),Zone.EncounterDeck);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
    public override IEnumerable<Effect> AfterMulligan(GameEngine e, GameState s, CampaignSetup campaign)
    {
        var id=s.MainScheme.CardId;
        if (campaign.Chapter==2)
        {
            if (s.Cards[id].Counters.Remove(GameEngine.RevealAfterMulligan))
                yield return new(EffectKind.Chosen,id,Detail:GameEngine.RevealAfterMulligan);
            for (int i=0;i<Number(campaign,"saved");i++) yield return new(EffectKind.CampaignStep,id,Detail:"choose-player");
            if (Values(campaign,"reward").Any()) yield return new(EffectKind.CampaignStep,id,Detail:"tough");
        }
        if (Number(campaign,"hope")>0) yield return new(EffectKind.CampaignStep,id,Amount:Number(campaign,"hope"),Detail:"hope");
        if (campaign.Chapter==5)
        {
            if (s.Cards[s.Villain.CardId].Counters.Remove(GameEngine.RevealAfterMulligan))
                yield return new(EffectKind.StageSetup,s.Villain.CardId);
            foreach (var effect in GameEngine.EachPlayerEffects(s,id,()=>[new Effect(EffectKind.CampaignStep,id,Detail:"reveal")])) yield return effect;
            yield return new(EffectKind.CampaignStep,id,Detail:"shuffle");
        }
        if (campaign.Chapter is 2 or 4 or 5) yield return new(EffectKind.CampaignStep,id,Detail:"scheme");
        foreach (var player in GameEngine.PlayerOrder(s))
        {
            int p=s.Players.IndexOf(player);
            var config=p==0 ? campaign : s.Setup.Seats![p-1].Campaign;
            if (config?.Steps?.FirstOrDefault(x=>x is "heal" or "rejoin") is {} step)
                foreach (var effect in GameEngine.AsCharacterPlayerOf(s,p,new Effect(EffectKind.CampaignStep,id,Detail:step))) yield return effect;
        }
    }
    public override void Step(GameEngine e, GameState s, Effect effect)
    {
        var id=effect.SourceId;
        var campaign=s.Setup.Campaign!;
        switch (effect.Detail)
        {
            case "choose-player":
                e.Pause(s,id,"Choose who searches for a saved Morlock.",GameEngine.PlayerOrder(s).Select(p=>
                    (p.IdentityId,e.TargetName(s,p.IdentityId),GameEngine.AsCharacterPlayer(s,p.IdentityId,effect with {Detail="search"}))).ToList());
                break;
            case "search":
                if (s.Zones[Zone.PlayerDeck].Count>0)
                    e.Pause(s,id,"Choose one card to add to your hand.",s.Zones[Zone.PlayerDeck].Select(c=>
                        (c,e.Definition(s,c).Name,new List<Effect>{effect with {Detail="take",TargetId=c}})).ToList());
                break;
            case "take": Move(s,effect.TargetId!,Zone.Hand); Shuffle(s,Zone.PlayerDeck,e.Rng); break;
            case "tough": foreach (var c in e.EnemyTargets(s)) e.EnemyStatus(s,c).Tough=1; break;
            case "scheme": AddScheme(e,s,campaign); break;
            case "hope":
                var scheme=s.Zones[Zone.SideSchemes].Single(c=>s.Cards[c].DefinitionId is "40146" or "40168a");
                e.Pause(s,id,"Carry over Hope's damage or add threat?",[
                    ("damage","Damage Hope",[effect with {Detail="damage"}]),
                    ("threat","Place threat",[new(EffectKind.AddThreat,id,scheme,effect.Amount)])]);
                break;
            case "damage": s.Cards[EncounterHope.Find(s)!].Damage=effect.Amount; break;
            case "reveal":
                if (e.DiscardUntil(s,d=>d.Type=="minion" || d.Type=="attachment" && d.Traits.Contains("Psionic")) is {} card)
                    e.Prepend(s,new Effect(EffectKind.RevealCard,card));
                break;
            case "shuffle":
                foreach (var discard in s.Zones[Zone.EncounterDiscard].ToArray()) Move(s,discard,Zone.EncounterDeck);
                Shuffle(s,Zone.EncounterDeck,e.Rng);
                break;
            case "heal":
                var price=campaign.Chapter is 2 or 4 ? "one acceleration token" : "one facedown encounter card";
                e.Pause(s,id,"Heal fully for "+price+"?",[("keep","Keep current health",[]),("heal","Heal fully",[effect with {Detail="rejoin"}])]);
                break;
            case "rejoin":
                if (campaign.Chapter is 2 or 4) e.PlaceAccelerationToken(s); else e.DealEncounter(s);
                s.Player.Health=s.Player.MaxHealth;
                break;
        }
    }
}
