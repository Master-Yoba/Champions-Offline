using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class FurySuitChecks
{
    internal static void Register(GameEngine engine, List<(string Name, Func<Task> Run)> tests, string root)
    {
        void Test(string name, Action<GameEngine,Kit> body) => tests.Add(("C21.3 "+name,() =>
        {
            body(engine,new Kit(engine));
            return Task.CompletedTask;
        }));
        foreach (var file in Directory.GetFiles(Path.Combine(root,"fixtures/decklists/c21"),"marvelcdb-*.json").Order())
            Test("import "+Path.GetFileName(file),(e,k) =>
            {
                var deck = DeckImport.Parse(e.Catalog,File.ReadAllText(file));
                Kit.Check(deck.IsValid,string.Join(", ",deck.AllErrors));
            });

        GameState Start(GameEngine e, Kit k)
        {
            var cards = DeckRules.Signature(e.Catalog,"nick-fury");
            foreach (var n in Enumerable.Range(47,12).Append(24))
                cards[$"50{n:000}"] = n is >=49 and <=53 or 58 ? 3 : 1;
            var setup = GameSetup.Default with {Identity="nick-fury",Deck="nick-fury-justice",DeckList=new("Fury","justice",cards)};
            Kit.Check(cards.OrderBy(c=>c.Key).SequenceEqual(e.Catalog.Decks[setup.Deck].Cards.OrderBy(c=>c.Key)),"Printed starter");
            var s = k.Start(setup with {DeckList=null},11);
            var form = s.Zones[Zone.Upgrades].Single();
            Kit.Check(s.Cards[form].DefinitionId == "50035a","Assault setup");
            s = k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,s.Player.IdentityId));
            s = k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id));
            Kit.Check(s.Cards[form].DefinitionId == "50035b","Stealth plus hero change");
            return s;
        }

        foreach (var mode in new[]{"stun","confuse","redirect","full"})
            Test("Stealth "+mode,(e,k) =>
            {
                var s = Start(e,k);
                var suit = s.Zones[Zone.Upgrades].Single();
                var hp = s.Player.Health;
                var start = mode == "full" ? 6 : 5;
                s.Cards[suit].Counters["threat"] = start;
                if (mode == "stun") s.Villain.Status.Stunned = 1;
                if (mode is "confuse" or "stun") s.Villain.Status.Confused = 1;
                s.Queue.Insert(0,new(EffectKind.Activate,s.Villain.CardId,Detail:"attack",Optional:true));
                s.Acknowledgment = new(NextId(s),"Test","Attack",[]);
                s = k.Settle(k.Ack(e.Restore(e.Checkpoint(s))));
                Kit.Check(s.Player.Health == hp && s.Villain.Status.Stunned == 0,"No attack");
                Kit.Check(s.Villain.Status.Confused == (mode == "stun" ? 1 : 0),"Status ordering");
                Kit.Check(s.Cards[suit].Counters["threat"] == start + (mode == "redirect" ? 1 : 0),"Redirect");
                Kit.Check(s.MainScheme.Threat == (mode == "full" ? 1 : 0),"Scheme threat");
            });
        Test("Eyepatch Camera redirects three and Practiced Plan returns the discarded preparation",(e,k)=>
        {
            var s=Start(e,k);
            var suit=s.Zones[Zone.Upgrades].Single();
            var camera=k.Put(s,"50043",Zone.Upgrades);
            var plan=k.Put(s,"50058",Zone.Upgrades);
            s=e.BeginThreat(s,s.MainScheme.CardId,4);
            s=k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,camera,DecisionId:s.Window!.Id));
            s=k.Choose(e.Restore(e.Checkpoint(s)),"3");
            s=k.Settle(s,game=>game.Decision!.Options.FirstOrDefault(o=>o.Value=="return")?.Value??game.Decision.Options[0].Value);
            Kit.Check(s.Cards[suit].Counters["threat"]==3 && s.MainScheme.Threat==1,"Only unprevented threat placed");
            Kit.Check(s.Cards[plan].Zone==Zone.PlayerDiscard && s.Cards[camera].Zone==Zone.Hand,"Preparation returned to hand");
        });
        Test("Informant replaces a Stealth scheme before threat placement",(e,k)=>
        {
            var s=Start(e,k);
            var suit=s.Zones[Zone.Upgrades].Single();
            var informant=k.Put(s,"50050",Zone.Upgrades);
            var minion=k.Put(s,"50094",Zone.Minions);
            s.Cards[minion].AssignedTo=s.Player.Id;
            s.MainScheme.Threat=3;
            var sch=e.Value(s,minion,Stat.Scheme);
            s.Queue.Insert(0,new(EffectKind.Activate,minion,Detail:"attack",Optional:true));
            s.Acknowledgment=new(NextId(s),"Test","Attack",[]);
            s=k.Ack(s);
            while(s.Acknowledgment!=null) s=k.Ack(s);
            s=k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,informant,DecisionId:s.Window!.Id));
            s=k.Settle(s);
            Kit.Check(sch>0 && s.MainScheme.Threat==3-sch && s.Cards[suit].Counters.GetValueOrDefault("threat")==0,"Scheme removes threat from the main scheme");
        });
        Test("Break Cover and Assault",(e,k) =>
        {
            var s = Start(e,k);
            var suit = s.Zones[Zone.Upgrades].Single();
            var hp = s.Villain.Health;
            s.Cards[suit].Counters["threat"] = 4;
            var atk = e.Value(s,s.Player.IdentityId,Stat.Attack);
            s = k.Apply(s,new(CommandKind.Attack,s.Player.Id,s.Player.IdentityId,s.Villain.CardId));
            s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)),"3"));
            Kit.Check(s.Cards[suit].DefinitionId == "50035a" && s.Cards[suit].Counters["threat"] == 1,"Suit changed");
            Kit.Check(s.Villain.Health == hp-atk-3,"Extra damage");
        });
    }
}
