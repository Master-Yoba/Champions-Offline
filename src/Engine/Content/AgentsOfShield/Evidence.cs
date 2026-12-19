using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50167a","50167b","50168a","50168b","50169a","50169b")]
internal sealed class Accusation : CardScript
{
    // MC50 campaign log, indexed by means, motive, opportunity in printed order.
    internal static readonly string[] Officers=["50181","50182","50183"];
    internal static readonly string[][] Rows=[["50185","50186","50187"],["50188","50189","50190"],["50191","50192","50193"]];
    internal static string Officer(List<string> clues)
    {
        var index=0;
        for(var i=0;i<3;i++) index=index*3+Array.IndexOf(Rows[i],clues[i]);
        return Officers["002010202001011112022211212"[index]-'0'];
    }
    public override void SchemeSetup(GameEngine e,GameState s,string id)
    {
        var answer=Rows.Select(row=>row[e.Rng.Next(s.Random,3)]).ToList();
        var pool=Rows.SelectMany(row=>row).Except(answer).ToList();
        var deck=new List<string>();
        while(pool.Count>0)
        {
            var n=e.Rng.Next(s.Random,pool.Count);
            deck.Add(pool[n]);
            pool.RemoveAt(n);
        }
        s.Evidence=new(answer,deck,[]);
        foreach (var card in s.Zones[Zone.SetAside].Where(c=>e.Definition(s,c).Type.StartsWith("evidence_",StringComparison.Ordinal))) s.Cards[card].Pile="evidence";
        foreach (var member in Board.Members(s)) s.Cards[member].Counters["secret"]=2;
    }
    public override bool TakesOverCompletion(GameEngine e,GameState s,string id)=>true;
    public override void MainSchemeCompleted(GameEngine e,GameState s,string id)=>e.EndGame(s,"Defeat","Zemo's scheme was completed.");
    public override IEnumerable<Effect> EndPlayerPhase(GameEngine e,GameState s,string id) =>
        s.Cards[id].DefinitionId=="50167b" ? [new(EffectKind.Chosen,id,Detail:"options")] : [];
    static void Options(GameEngine e,GameState s,string id,bool gathered)
    {
        var choices=new List<(string,string,List<Effect>)>{("pass","Continue to the villain phase",[])};
        if (!gathered && s.Evidence!.Remaining.Count>0)
            foreach (var c in Board.Members(s).Where(c=>Board.Secrets(s,c)==0))
                choices.Add((c,"Gather evidence with "+e.TargetName(s,c),[new(EffectKind.Chosen,id,c,Detail:"gather")]));
        choices.Add(("accuse","Make an accusation",[new(EffectKind.Chosen,id,Detail:"advance")]));
        e.Pause(s,id,"Zemo's Manipulations",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var evidence=s.Evidence!;
        var id=effect.SourceId;
        switch (effect.Detail)
        {
            case "options": Options(e,s,id,false); break;
            case "gather":
                Board.Add(e,s,effect.TargetId!,2);
                foreach(var c in evidence.Remaining.Take(s.Setup.Campaign==null?2:1).ToArray())
                {
                    evidence.Remaining.Remove(c);
                    evidence.RuledOut.Add(c);
                    Emit(s,"Evidence","Ruled out "+e.Catalog.Definitions[c].Name+".",id);
                }
                Options(e,s,id,true);
                break;
            case "advance": e.AdvanceMainSchemeStage(s); break;
            case "guess":
                var guess=effect.Cards!;
                var accused=Officer(guess);
                if (s.Setup.Campaign!=null) foreach(var code in guess) s.Counters["guess:"+code]=1;
                var actual=Officer(evidence.Sealed);
                evidence.MoleName=e.Catalog.Definitions[actual+"a"].Name;
                evidence.RuledOut.AddRange(evidence.Remaining);
                evidence.Remaining.Clear();
                Emit(s,"Evidence","The mole is "+evidence.MoleName+".",id);
                var errors=guess.Except(evidence.Sealed).Count()+(accused!=actual?1:0);
                foreach (var member in Board.All(s).ToList())
                {
                    var wrong=accused!=actual && s.Cards[member].DefinitionId.StartsWith(accused,StringComparison.Ordinal);
                    Board.Add(e,s,member,errors);
                    if (s.Phase==Phase.GameOver) return;
                    if (wrong) Board.Add(e,s,member,3);
                    if (s.Phase==Phase.GameOver) return;
                }
                e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"advance"));
                break;
        }
    }
    public override void MainSchemeRevealed(GameEngine e,GameState s,string id)
    {
        var data=s.Evidence!;
        if (s.Cards[id].DefinitionId=="50168b" && s.Decision==null)
        {
            var choices=new List<(string,string,List<Effect>)>();
            foreach (var a in Rows[0]) foreach (var b in Rows[1]) foreach (var c in Rows[2])
            {
                List<string> guess=[a,b,c];
                if (guess.Any(data.RuledOut.Contains)) continue;
                var label=string.Join(" / ",guess.Append(Officer(guess)+"a").Select(code=>e.Catalog.Definitions[code].Name));
                choices.Add((string.Join("-",guess),label,[new(EffectKind.Chosen,id,Detail:"guess",Cards:guess)]));
            }
            e.Pause(s,id,"Make an accusation.",choices);
        }
        if (s.Cards[id].DefinitionId!="50169b" || e.HasTrait(s,s.Villain.CardId,"Unmasked")) return;
        var villain=s.Villain.CardId;
        e.FlipEncounter(s,villain,s.Cards[villain].DefinitionId[..^1]+"b");
        s.Villain.Health=s.Villain.MaxHealth=e.Definition(s,villain).Health;
        var sword=s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId=="50170");
        if (sword!=null) { e.AttachEncounterCard(s,sword,villain); Shuffle(s,Zone.EncounterDeck,e.Rng); }
        var mole=Board.Members(s).FirstOrDefault(c=>s.Cards[c].DefinitionId==Officer(data.Sealed)+"a");
        if (mole!=null) Board.Flip(e,s,mole);
        if (s.Phase!=Phase.GameOver)
            e.Prepend(s,new Effect(EffectKind.AddThreat,id,id,GameEngine.PlayerCount(s)*Board.Attachments(s).Sum(c=>Board.Secrets(s,c))));
    }
}

[Card("50185","50186","50187","50188","50189","50190","50191","50192","50193")]
internal sealed class EvidenceCard : CardScript
{
    // Standalone evidence only rules out combinations. Its Setup text is campaign-only.
    public override (string Label,bool Facedown)? SetAsidePile(string pile)=>("Evidence",true);
}
