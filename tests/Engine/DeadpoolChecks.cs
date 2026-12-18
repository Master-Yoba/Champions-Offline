using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class DeadpoolChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C18.5 " + name, () => { body(); return Task.CompletedTask; }));
        GameState Start(bool hero = true) => k.Start(e.Catalog.FirstSetup((id, _) => id == "deadpool","rhino")!,11,hero);
        GameState Use(GameState s,string id) => k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,id));
        GameState Hit(GameState s) => k.Settle(e.BeginAttack(s,s.Villain.CardId,s.Player.Health+2));
        Test("hero defeat, prevention, blanking and alter-ego defeat", () =>
        {
            var s = Start();
            s.Player.Status.Tough = 1;
            var hp = s.Player.Health;
            s = Hit(s);
            Kit.Check(s.Player.Health==hp && e.Acceleration(s)==0 && s.Player.Form==Form.Hero,"tough");
            s = Hit(s);
            Kit.Check(s.Player.Health==1 && e.Acceleration(s)==1 && s.Player.Form==Form.AlterEgo,"recover");
            Kit.Check(Hit(s).Phase==Phase.GameOver,"alter ego");
            s = Start();
            s = k.Settle(e.RevealEncounter(s,k.Put(s,"44035",Zone.EncounterDeck)));
            Kit.Check(Hit(s).Phase==Phase.GameOver,"blank");
        });
        Test("Git Gud replayable prior game answer and removal", () =>
        {
            var s = k.Start();
            k.ClearHand(s);
            var card = k.Put(s,"44028",Zone.Hand);
            k.Put(s,"01088",Zone.Hand);
            s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));
            var before = e.Checkpoint(s);
            foreach (var answer in new[]{"won","lost","unknown"})
                Kit.Check(k.Choose(e.Restore(before),answer).Payment?.Cost == (answer=="won" ? 2 : 0),"cost "+answer);
            s = k.Choose(s,"unknown");
            s = k.Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,CardIds:[])));
            s = Hit(s);
            Kit.Check(s.Player.Health==1 && s.Cards[card].Zone == Zone.Removed && e.Acceleration(s)==0,"replacement");
        });
        Test("Yoo-Hoo damage can remove its target before threat resolution", () =>
        {
            var s = Start();
            k.ClearHand(s);
            var scheme = k.Put(s,"44034",Zone.SideSchemes);
            s.Cards[scheme].Counters["threat"] = 9;
            var id = k.Put(s,"44006",Zone.Hand);
            var pay = k.Put(s,"01088",Zone.Hand);
            var hp = s.Player.Health;
            s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id,scheme));
            s = k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,scheme,CardIds:s.Payment!.Cost>0?[pay]:[]));
            s = k.Settle(k.Choose(s,"1"));
            Kit.Check(s.Player.Health==hp-1 && s.Cards[scheme].Zone==Zone.Removed,"target left play");
        });
        Test("I Got This counts each icon type once and ignores acceleration tokens", () =>
        {
            foreach (var active in new[]{false,true})
            {
                var s = Start();
                k.ClearHand(s);
                s.Counters["acceleration"] = 2;
                s.MainScheme.Threat = 4;
                var hp = s.Villain.Health;
                var id = k.Put(s,"44021",Zone.Hand);
                var payment = k.Put(s,"01088",Zone.Hand);
                if (!active)
                {
                    Kit.Check(!e.CanPlay(s,id,out _),"tokens are not icons");
                    continue;
                }
                var ally = k.Put(s,"44013",Zone.Allies);
                Exhaust(s,ally);
                k.Put(s,"44014",Zone.Allies);
                k.Put(s,"44044",Zone.Allies);
                k.Put(s,"44051",Zone.Upgrades);
                var scheme = k.Put(s,"44024",Zone.SideSchemes);
                s.Cards[scheme].Counters["threat"] = 1;
                s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id));
                s = k.Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,CardIds:[payment])),
                    choose:g => g.Decision!.Options.FirstOrDefault(o => o.Value==g.MainScheme.CardId)?.Value);
                Kit.Check(s.Villain.Health==hp-3 && s.MainScheme.Threat==4 && !s.Zones[Zone.SideSchemes].Contains(scheme) && s.Cards[ally].Ready && s.Zones[Zone.Hand].Count==1,"one of each");
            }
        });
        Test("Pool Inspection bypasses crisis only for the first five threat", () =>
        {
            var s = Start();
            k.ClearHand(s);
            s.MainScheme.Threat = 9;
            var scheme = k.Put(s,"44024",Zone.SideSchemes);
            s.Cards[scheme].Counters["threat"] = 10;
            var id = k.Put(s,"44023",Zone.Hand);
            var payment = new[]{"01088","01089","01090"}.Select(code => k.Put(s,code,Zone.Hand)).ToList();
            s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id));
            s = k.Settle(k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,CardIds:payment)));
            Kit.Check(s.MainScheme.Threat==4 && s.Cards[scheme].Counters["threat"]<10,"crisis restored before second removal");
        });
        Test("Crisis discarded as a boost does not reveal the set", () =>
        {
            var s = Start();
            var card = k.Top(s,Zone.EncounterDeck,"44037");
            s = k.Settle(e.ActivateEnemy(s,s.Villain.CardId,true));
            Kit.Check(s.Cards[card].Zone == Zone.EncounterDiscard && s.Cards[k.Find(s,"44038")].Zone == Zone.SetAside,"boost only");
        });
        Test("Rock Paper Scissors arrows, ties and wild", () =>
        {
            foreach (var (a,b,win) in new[]{("01088","01089",true),("01089","01090",true),("01090","01088",true),
                ("01089","01088",false),("01088","43022",false),("44007","01011",false),("44007","01089",true)})
            {
                var s = Start();
                var id = k.Put(s,"44056",Zone.Upgrades);
                k.ClearHand(s);
                var card = k.Top(s,Zone.PlayerDeck,b);
                k.Put(s,a,Zone.Hand);
                s = k.Settle(Use(s,id));
                Kit.Check(s.Zones[Zone.Hand].Contains(card) == win,$"{a} versus {b}");
            }
        });
        Test("Tic-Tac-Toe all eight lines, near miss and mid-choice restore", () =>
        {
            foreach (var line in new[]{"012","345","678","036","147","258","048","246","015"})
            {
                var s = Start();
                var id = k.Put(s,"44057",Zone.Upgrades);
                s.Player.Health -= 4;
                var hp = s.Villain.Health;
                foreach (var pos in line)
                {
                    var payment = k.Put(s,new[]{"01088","01089","01090"}[(pos-'0')/3],Zone.Hand);
                    s = Use(s,id);
                    s = k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,CardIds:[payment]));
                    var before = e.Checkpoint(s);
                    var chosen = k.Choose(e.Restore(before),pos.ToString());
                    Kit.Check(e.Checkpoint(chosen).SequenceEqual(e.Checkpoint(k.Choose(s,pos.ToString()))),"restore");
                    s = k.Settle(k.Choose(chosen,s.Player.IdentityId));
                }
                bool won = line != "015";
                Kit.Check(s.Villain.Health==hp-(won?3:0) && s.Zones[Zone.Upgrades].Contains(id)!=won,"line "+line);
            }
        });
        Test("Armed to the Teeth offers non-signature weapons and swaps", () =>
        {
            var s = Start();
            k.ClearHand(s);
            var id = k.Put(s,"44009",Zone.Hand);
            var cost = k.Put(s,"01088",Zone.Hand);
            s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,id));
            s = k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,CardIds:s.Payment!.Cost>0?[cost]:[]));
            s = k.Choose(s,"search");
            var options = s.Decision!.Options;
            Kit.Check(options.Count>0 && options.All(o => e.Catalog.Definitions[o.Value].Aspect is not ("hero" or "campaign")),"collection");
            s = k.Choose(s,options[0].Value);
            var old = k.Put(s,"44010",Zone.Upgrades);
            s = k.Settle(Use(s,id));
            Kit.Check(s.Cards[old].AttachedTo==id && s.Zones[Zone.Upgrades].Any(c => s.Cards[c].DefinitionId == options[0].Value),"swap");
        });
    }
}
