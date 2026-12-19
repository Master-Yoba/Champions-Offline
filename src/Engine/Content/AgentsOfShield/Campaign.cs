using System.Text.Json;
using static MarvelChampions.Local.Engine.Operations;
using static MarvelChampions.Local.Engine.Content.AgentsOfShield.Accusation;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

internal sealed record ChapterLog(int Scenario,int[] Secrets,bool EvidenceGained);
internal sealed class Investigation
{
    public List<string> Answer {get;set;}=[];
    public List<string> Deck {get;set;}=[];
    public List<string> Gained {get;set;}=[];
    public List<ChapterLog> History {get;set;}=[];
    public List<string> Joined {get;set;}=[];
    public List<string> Upgrades {get;set;}=[];
    public List<string> Sets {get;set;}=[];
    public int Survivors {get;set;}
    public int Rescued {get;set;}
    public List<string>? Guess {get;set;}
    public int[] Secrets=>History.LastOrDefault()?.Secrets ?? [2,2,2];

    public int RetrySeed {get;set;}
    public void Deal(Random rng)
    {
        RetrySeed=rng.Next();
        Answer=Rows.Select(row=>row[rng.Next(row.Length)]).ToList();
        var cards=Rows.SelectMany(x=>x).Except(Answer).ToArray();
        rng.Shuffle(cards);
        Gained=cards.Take(History.Count(h=>h.EvidenceGained)).ToList();
        Deck=cards.Skip(Gained.Count).ToList();
        Guess=null;
    }

    public void Save(Catalog catalog,CampaignRun run)
    {
        run.PrivateState=JsonSerializer.Serialize(this);
        string Name(string code)=>catalog.Definitions[code].Name;
        var combinations=from a in Rows[0] from b in Rows[1] from c in Rows[2] select new List<string>{a,b,c};
        var revealed=Guess!=null;
        var view=new {
            Members=Officers.Select((code,i)=>new {
                Name=Name(code+"a"),Secrets=Secrets[i],JoinedVillain=Joined.Contains(code),
                Combos=combinations.Where(x=>Officer(x)==code).Select(x=>new {
                    Means=Name(x[0]),Motive=Name(x[1]),Opportunity=Name(x[2]),
                    CrossedOut=x.Any(Gained.Contains),Solution=revealed && x.SequenceEqual(Answer)
                })
            }),
            Gained=Gained.Select(c=>new {Name=Name(c),Category=new[]{"Means","Motive","Opportunity"}[Array.FindIndex(Rows,r=>r.Contains(c))],CardId=c}),
            ShieldRemaining=Deck.Count,History,Revealed=revealed,
            Mole=revealed?Name(Officer(Answer)+"a"):null,Solution=revealed?Answer.Select(Name):null,
            Accused=Guess==null?null:Name(Officer(Guess)+"a"),Guess=Guess?.Select(Name)
        };
        CampaignPlay.Log(run,null,"investigationDossier",JsonSerializer.Serialize(view));
    }
}

[CampaignRules("agents-of-shield")]
internal sealed class AgencyRules : CampaignRules
{
    static Investigation Read(CampaignRun run)=>JsonSerializer.Deserialize<Investigation>(run.PrivateState!)!;
    public override IEnumerable<CampaignChoice> InitialChoices(Catalog catalog,CampaignRun run)
    {
        var file=new Investigation();
        file.Deal(Random.Shared);
        file.Save(catalog,run);
        return [];
    }
    public override List<string> Modules(Catalog catalog,CampaignRun run,ScenarioDefinition scenario,Random random)=>
        run.ChapterIndex==3 ? catalog.ModuleChoiceRules[scenario.Id].ModuleChoicePool.Take(run.Seats.Count+1).ToList() : scenario.DefaultModules;

    public override CampaignSetup ChapterSetup(Catalog catalog,CampaignRun run,CampaignSeat seat,Random random)
    {
        var file=Read(run);
        int chapter=run.ChapterIndex+1;
        List<string> extra=[];
        if (chapter<5) extra.AddRange(["50181a","50182a","50183a","50184a","50184b","50184c"]);
        else
        {
            extra.AddRange(file.Upgrades);
            extra.AddRange(Enumerable.Repeat("50113",catalog.Definitions["50113"].Quantity));
            foreach(var set in file.Sets)
                foreach(var (code,n) in catalog.EncounterSetCards(set))
                    extra.AddRange(Enumerable.Repeat(code,n));
        }
        List<string> steps=chapter switch {
            2=>["widow-survivors",file.Survivors.ToString()],
            3=>["rescued-captives",file.Rescued.ToString()],
            _=>[]
        };
        if (run.Expert && seat.RemainingHitPoints is int hp && hp<CampaignPlay.PrintedHitPoints(catalog,seat))
            steps.Add(hp==0?"rejoin":"heal");
        if (seat.Number==1) steps.Add(run.PrivateState!);
        return new(run.CampaignId,chapter,EncounterCards:seat.Number==1?extra:null,HitPoints:seat.RemainingHitPoints,Steps:steps);
    }
    static void Final(Investigation file,GameState game)
    {
        var guess=Rows.SelectMany(x=>x).Where(c=>game.Counters.ContainsKey("guess:"+c)).ToList();
        if (guess.Count==3) file.Guess=guess;
    }
    public override void Victory(Catalog catalog,CampaignRun run,GameState game,CampaignResult result)
    {
        var file=Read(run);
        var board=Board.All(game).ToDictionary(c=>game.Cards[c].DefinitionId[..^1]);
        var secrets=Officers.Select(o=>Board.Secrets(game,board[o])).ToArray();
        file.Joined=Officers.Where(o=>game.Cards[board[o]].Zone==Zone.Attachments).ToList();
        bool gain=run.ChapterIndex<4 && Board.Members(game).Any(c=>Board.Secrets(game,c)==0) && file.Deck.Count>0;
        if(gain){file.Gained.Add(file.Deck[0]);file.Deck.RemoveAt(0);}
        file.History.Add(new(run.ChapterIndex+1,secrets,gain));
        switch(run.ChapterIndex)
        {
            case 0:file.Survivors=game.Zones[Zone.Minions].Count+game.Zones[Zone.SideSchemes].Count;break;
            case 1:file.Rescued=game.Counters.GetValueOrDefault("rescued-captives");break;
            case 2:file.Upgrades=game.Zones[Zone.Environments].Select(c=>game.Cards[c].DefinitionId)
                .Where(c=>c is "50109" or "50110" or "50111" or "50112").ToList();break;
            case 3:file.Sets=game.Zones[Zone.Minions].Select(c=>catalog.Definitions[game.Cards[c].DefinitionId].SetCode)
                .Where(c=>catalog.ModuleChoiceRules["thunderbolts"].ModuleChoicePool.Contains(c)).Distinct().ToList();break;
            case 4:Final(file,game);break;
        }
        if(run.Expert) foreach(var seat in run.Seats)
        {
            var p=game.Players[seat.Number-1];
            seat.RemainingHitPoints=p.Eliminated?0:Math.Min(p.Health,CampaignPlay.PrintedHitPoints(catalog,seat));
        }
        file.Save(catalog,run);
    }
    public override void Defeat(Catalog catalog,CampaignRun run,GameState game)
    {
        if(run.ChapterIndex!=4)return;
        var file=Read(run);
        if(run.Expert)Final(file,game);
        else file.Deal(new Random(file.RetrySeed));
        file.Save(catalog,run);
    }
    public override bool LossEndsCampaign(CampaignRun run)=>run.Expert && run.ChapterIndex==4;
    public override void Decide(Catalog catalog,CampaignRun run,CampaignChoice choice,CampaignResult? result,Random random)=>throw new RuleViolation("No interlude choices.");
}

[CampaignRules("agents-of-shield")]
internal sealed class AgencyGame : CampaignGame
{
    static Investigation File(CampaignSetup c)=>JsonSerializer.Deserialize<Investigation>(c.Steps![^1])!;
    public override bool HandlesOpeningHand=>true;
    public override void Setup(GameEngine e,GameState s,CampaignSetup campaign)
    {
        var file=File(campaign);
        foreach(var c in s.Zones[Zone.EncounterDeck].Where(c=>file.Upgrades.Contains(s.Cards[c].DefinitionId)
            || Officers.Contains(s.Cards[c].DefinitionId[..^1])).ToList())
            e.PutEnvironmentIntoPlay(s,c);
        foreach(var member in Board.Members(s).ToList())
        {
            var code=s.Cards[member].DefinitionId[..^1];
            s.Cards[member].Counters["secret"]=file.Secrets[Array.IndexOf(Officers,code)];
            if(file.Joined.Contains(code)) Board.Flip(e,s,member);
        }
        if(campaign.Chapter==5) s.Evidence=new(file.Answer,file.Deck,file.Gained);
        var id=s.MainScheme.CardId;
        for(int p=0;p<s.Players.Count;p++)
        {
            var steps=(p==0?campaign:s.Setup.Seats![p-1].Campaign)!.Steps!;
            if(steps.Contains("heal") || steps.Contains("rejoin"))
                s.Queue.Add(new(EffectKind.CampaignStep,id,Amount:p,Detail:steps.Contains("rejoin")?"rejoin":"heal"));
        }
        for(int p=s.Players.Count-1;p>=0;p--)
            s.Queue.Add(new(EffectKind.CampaignStep,id,Amount:p,Detail:"draw"));
        s.Queue.Add(new(EffectKind.CampaignStep,id,Amount:s.FirstPlayer,Detail:"ready"));
    }
    public override IEnumerable<Effect> AfterMulligan(GameEngine e,GameState s,CampaignSetup campaign)
    {
        var id=s.MainScheme.CardId;
        foreach(var code in File(campaign).Gained)
            foreach(var kind in new[]{"collect","search"})
                foreach(var effect in GameEngine.EachPlayerEffects(s,id,()=>[new(EffectKind.CampaignStep,id,Detail:kind,Symbols:[code])]))
                    yield return effect;
    }
    public override void Step(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        if(x.Detail is "draw" or "ready" or "heal" or "rejoin") s.CurrentPlayer=x.Amount;
        if(x.Detail=="ready")return;
        if(x.Detail=="draw")
        {
            e.DrawCards(s,Math.Max(0,e.HandSize(s)-e.HandCount(s)),upToHandSize:true);
            return;
        }
        List<(string,string,List<Effect>)> choices=[];
        if(x.Detail is "heal" or "rejoin" or "member")
        {
            foreach(var m in Board.Members(s))
                choices.Add((m,e.TargetName(s,m),[x with{TargetId=m,Detail=x.Detail=="member"?"add":"recover"}]));
            e.Pause(s,id,x.Detail=="member"?"Add a secret to recruit the card.":"Place a secret to recover.",choices,optional:x.Detail!="rejoin");
            return;
        }
        if(x.Detail=="recover")
        {
            var hp=s.Player.Health;
            var config=s.CurrentPlayer==0?s.Setup.Campaign:s.Setup.Seats![s.CurrentPlayer-1].Campaign;
            if(config!.HitPoints==0)hp=0;
            s.Player.Health=Math.Min(s.Player.MaxHealth,hp+e.IdentityRecovery(s));
            Board.Add(e,s,x.TargetId!,1);
            return;
        }
        var clue=x.Symbols![0];
        var row=Array.FindIndex(Rows,r=>r.Contains(clue));
        var aspect=new[]{"protection","justice","aggression"}[Array.IndexOf(Rows[row],clue)];
        var type=new[]{"ally","upgrade","support"}[row];
        bool Matches(string code)=>e.Catalog.Definitions[code].Aspect==aspect && e.Catalog.Definitions[code].Type==type;
        switch(x.Detail)
        {
            case "collect":
                if(!Board.Members(s).Any())return;
                foreach(var d in e.Catalog.Supported.Where(Matches).Select(c=>e.Catalog.Definitions[c])
                    .DistinctBy(d=>d.Name).Where(d=>!s.Counters.ContainsKey("evidence:"+d.Name)).OrderBy(d=>d.Name,StringComparer.Ordinal))
                    choices.Add((d.Id,d.Name,[x with{Detail="member",Symbols=[clue,d.Id]}]));
                break;
            case "add":
                var code=x.Symbols[1];
                var card=NextId(s);
                s.Cards[card]=new(card,code,s.Player.Id,Zone.PlayerDeck);
                s.Zones[Zone.PlayerDeck].Add(card);
                s.Counters["evidence:"+e.Catalog.Definitions[code].Name]=1;
                Shuffle(s,Zone.PlayerDeck,e.Rng);
                Board.Add(e,s,x.TargetId!,1);
                return;
            case "search":
                foreach(var c in s.Zones[Zone.PlayerDeck].Where(c=>Matches(s.Cards[c].DefinitionId)))
                    choices.Add((c,e.TargetName(s,c),[x with{Detail="take",TargetId=c}]));
                break;
            case "take":
                AgeOfApocalypse.EraGame.AddToHand(e,s,x.TargetId!);
                Shuffle(s,Zone.PlayerDeck,e.Rng);
                e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,1));
                return;
        }
        if(choices.Count>0)e.Pause(s,id,e.Catalog.Definitions[clue].Name+(x.Detail=="collect"?" — add a secret to recruit.":" — add 1 threat to take a card."),choices,optional:true);
    }
}
