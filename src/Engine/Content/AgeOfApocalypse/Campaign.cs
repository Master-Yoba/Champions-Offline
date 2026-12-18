using static MarvelChampions.Local.Engine.Operations;
using static MarvelChampions.Local.Engine.Content.MadTitansShadow.MadTitanCampaign;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[CampaignRules("age-of-apocalypse")]
internal sealed class EraCampaign : CampaignRules
{
    internal static readonly string[] Allies=["45172","45173","45174","45175"];
    static readonly string[] Missions=["45166a","45167a","45168a","45169a"];
    static readonly string[] Overseers=["45179a","45180a","45181a","45182a","45183a"];
    public override CampaignSetup ChapterSetup(Catalog catalog,CampaignRun run,CampaignSeat seat,Random random)
    {
        var chapter=run.ChapterIndex+1;
        string? Read(string key)=>run.Log.FirstOrDefault(l=>l.Key==key)?.Value;
        string Pick(string key,string[] options)
        {
            if (Read(key+chapter) is {} selected) return selected;
            var pool=options.Where(c=>Read("strike"+c)==null).ToArray();
            var pick=pool[random.Next(pool.Length)];
            CampaignPlay.Log(run,null,key+chapter,pick,catalog.Definitions[pick].Name);
            return pick;
        }
        var mission=chapter==5?"45170a":Pick("mission",Missions);
        var overseer=Pick("overseer",Overseers);
        List<string> steps=[mission,overseer];
        if (run.Expert) steps.Add("expert");
        int? hp=null;
        if (run.Expert && seat.RemainingHitPoints is {} remaining)
        {
            if (remaining==0) steps.Add("rejoin");
            else
            {
                hp=Math.Min(remaining,CampaignPlay.PrintedHitPoints(catalog,seat));
                if (hp<CampaignPlay.PrintedHitPoints(catalog,seat)) steps.Add("heal");
            }
        }
        List<string> encounter=["45164","45164","45165","45165"];
        if (mission=="45168a" || Read("strike45168a")=="failed") encounter.Add("45177");
        var added=new Dictionary<string,int>();
        if (mission=="45167a" || Read("strike45167a")=="failed") added["45178"]=1;
        return new("age-of-apocalypse",chapter,added,seat.Number==1?encounter:null,HitPoints:hp,Steps:steps);
    }
    public override void Victory(Catalog catalog,CampaignRun run,GameState game,CampaignResult result)
    {
        var m=game.Mission!;
        var code=game.Setup.Campaign!.Steps![0];
        var overseer=game.Setup.Campaign.Steps[1];
        CampaignPlay.Log(run,result,"strike"+code,m.Defeated?"defeated":"failed",catalog.Definitions[code].Name);
        if (game.Cards[m.Overseer].Zone==Zone.VictoryDisplay)
            CampaignPlay.Log(run,result,"strike"+overseer,"defeated",catalog.Definitions[overseer].Name);
        if (code=="45170a" && !m.Defeated) run.Status="Lost";
        foreach(var seat in run.Seats)
        {
            var player=game.Players[seat.Number-1];
            if (run.Expert)
            {
                seat.RemainingHitPoints=player.Eliminated?0:Math.Min(player.Health,CampaignPlay.PrintedHitPoints(catalog,seat));
                CampaignPlay.Log(run,result,"hp",seat.RemainingHitPoints.ToString()!,seat:seat.Number);
            }
            if (!m.Defeated || player.Eliminated || code=="45170a") continue;
            if (code=="45166a")
            {
                CampaignPlay.AddCard(run,result,seat.Number,"45176");
                continue;
            }
            var kind=code switch {"45167a"=>"upgrade","45168a"=>"support",_=>"campaign ally"};
            IEnumerable<string> pool=code switch {
                "45169a"=>Allies,
                _=>catalog.Definitions.Values.Where(d=>d.Type==kind && DeckRules.Aspects.Contains(d.Aspect) && catalog.Supported.Contains(d.Id)).Select(d=>d.Id)
            };
            run.Choices.Add(new(){Key="reward"+code,Seat=seat.Number,Label="Choose a "+kind,
                DistinctAcrossSeats=code=="45169a",Options=pool.OrderBy(c=>catalog.Definitions[c].Name)
                    .Select(c=>new CampaignChoiceOption(c,catalog.Definitions[c].Name,[c])).ToList()});
        }
    }
    public override void Decide(Catalog catalog,CampaignRun run,CampaignChoice choice,CampaignResult? result,Random random)
    {
        if (!choice.Options.Any(o=>o.Value==choice.Decision)) throw new RuleViolation("Unknown mission reward.");
        CampaignPlay.AddCard(run,result,choice.Seat,choice.Decision!);
    }
}

[CampaignRules("age-of-apocalypse")]
internal sealed class EraGame : CampaignGame
{
    public override bool HandlesOpeningHand=>true;
    public override bool PreventsEntry(GameEngine e,GameState s,string id) =>
        s.Setup.Campaign?.Chapter==5 && e.Definition(s,id) is {Type:"ally",Name:"Professor X"};

    public override void Setup(GameEngine e,GameState s,CampaignSetup campaign)
    {
        var steps=campaign.Steps!;
        s.StoredZones[Zone.Mission]=[];
        var scheme=Create(s,steps[0]);
        var boss=Create(s,steps[1]);
        var team=Create(s,"45171a",s.Players[s.FirstPlayer].Id);
        Move(s,scheme,Zone.Mission);
        Move(s,boss,Zone.Mission);
        Move(s,team,Zone.Supports);
        s.Cards[team].Ready=true;
        var d=e.Definition(s,scheme);
        s.Mission=new(){Scheme=scheme,Team=team,Overseer=boss,Threat=d.BaseThreat*(d.BaseThreatFixed?1:GameEngine.PlayerCount(s))};
        if (steps[0]=="45169a") foreach(var code in EraCampaign.Allies) Move(s,Create(s,code),Zone.SetAside);
        foreach(var player in GameEngine.PlayerOrder(s))
        {
            var p=s.Players.IndexOf(player);
            var config=p==0?campaign:s.Setup.Seats![p-1].Campaign!;
            if (config.Steps!.Contains("rejoin")) s.Mission.Threat+=3;
            if (config.Steps.Contains("heal")) s.Queue.Add(new(EffectKind.CampaignStep,team,Amount:p,Detail:"heal"));
            if (config.AddedCards?.ContainsKey("45176")==true)
                s.Queue.Add(new(EffectKind.CampaignStep,team,Amount:p,Detail:"measures"));
            s.Queue.Add(new(EffectKind.CampaignStep,team,Amount:p,Detail:"ally"));
            s.Queue.Add(new(EffectKind.CampaignStep,team,Amount:p,Detail:"draw"));
        }
        s.Queue.Add(new(EffectKind.CampaignStep,team,Amount:s.FirstPlayer,Detail:"ready"));
    }
    internal static void AddToHand(GameEngine e,GameState s,string card)
    {
        Move(s,card,Zone.Hand);
        if (GameEngine.Script(s,card).RespondsWhenEnteringHand)
            e.Prepend(s,new Effect(EffectKind.Chosen,card,Detail:CardScript.EnteredHandDetail));
    }

    public override void Step(GameEngine e,GameState s,Effect x)
    {
        var m=s.Mission!;
        var id=m.Team;
        if (x.Detail is "measures" or "heal" or "ally" or "draw" or "ready") s.CurrentPlayer=x.Amount;
        switch(x.Detail)
        {
            case "ready": break;
            case "heal":
                e.Pause(s,id,"Heal to full for 3 threat on the mission?",[
                    ("heal","Heal to full",[new(EffectKind.CampaignStep,id,Detail:"recover")]),("keep","Keep current health",[])]);
                break;
            case "recover": s.Player.Health=s.Player.MaxHealth; m.Threat+=3; break;
            case "measures":
                var upgrade=s.Zones[Zone.PlayerDeck].First(c=>s.Cards[c].DefinitionId=="45176");
                e.Pause(s,id,"Include Desperate Measures this game?",[
                    ("include","Shuffle into your deck",[]),
                    ("omit","Leave out this game",[new(EffectKind.CampaignStep,id,upgrade,Detail:"omit")])]);
                break;
            case "omit": Move(s,x.TargetId!,Zone.SetAside); break;
            case "ally":
                var traits=e.Catalog.Definitions[e.Identity(s).HeroFace].Traits;
                var allies=s.Zones[Zone.PlayerDeck].Where(c=>e.Definition(s,c).Type=="ally" &&
                    (!s.Setup.Campaign!.Steps!.Contains("expert") || e.Definition(s,c).Traits.Intersect(traits).Any())).ToList();
                if (allies.Count>0) e.Pause(s,id,"Choose an ally for your opening hand.",allies.Select(c=>
                    (c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.CampaignStep,id,c,Detail:"take")})).ToList());
                break;
            case "take":
                AddToHand(e,s,x.TargetId!);
                break;
            case "draw":
                Shuffle(s,Zone.PlayerDeck,e.Rng);
                e.DrawCards(s,Math.Max(0,e.HandSize(s)-e.HandCount(s)),upToHandSize:true);
                break;
            case "pay-area": case "pay-mission":
                s.Payment=new(NextId(s),s.Player.Id,x.TargetId!,x.Amount){ToMission=x.Detail=="pay-mission"};
                if (x.Detail=="pay-area") s.Cards[x.TargetId!].Counters["internal:play-area"]=1;
                break;
            case "area": case "mission": e.PlacePlayedAlly(s,x.TargetId!,x.Detail=="mission",x.Symbols??[]); break;
        }
    }
}
