using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class PoolChecks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C18.4 " + name, () => { body(); return Task.CompletedTask; }));
        GameSetup Pool(string hero)
        {
            var cards = DeckRules.Signature(e.Catalog,hero);
            foreach (var (c,n) in e.Catalog.Decks["deadpool-pool"].Cards.Where(x => e.Catalog.Definitions[x.Key].Aspect == "pool")) cards.Add(c,n);
            cards.Add("01088",1);
            return GameSetup.Default with { Identity = hero, Deck = "", DeckList = new("Pink","pool",cards) };
        }
        Test("one setup set per game and deterministic reveal", () =>
        {
            var plain = k.Start();
            Kit.Check(!plain.Cards.Values.Any(c => c.DefinitionId=="44037"),"default");
            var one = Pool("spider-man");
            var other = Pool("x23");
            foreach (var setup in new[]{one, one with { Seats = [new(other.Identity,other.Deck,other.DeckList)] }})
            {
                var s = e.Create("pool",11,setup:setup);
                while (s.Phase == Phase.Mulligan) s = k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
                s = k.Settle(s);
                var card = s.Cards.Values.Single(c => c.DefinitionId=="44037");
                Kit.Check(card.Zone == Zone.EncounterDeck && s.Zones[Zone.SetAside].Any(c => s.Cards[c].DefinitionId == "44038"),"set aside");
                var before = e.Checkpoint(s);
                var count = s.Cards.Count;
                GameState Reveal(GameState g) => k.Settle(e.RevealEncounter(g,card.Id));
                s = Reveal(s);
                Kit.Check(s.Cards.Count == count && s.Cards[card.Id].Zone == Zone.Removed && s.Zones[Zone.Minions].Any(c => s.Cards[c].DefinitionId=="44038") &&
                    s.Zones[Zone.SideSchemes].Any(c => s.Cards[c].DefinitionId=="44039"),"reveal");
                Kit.Check(e.Checkpoint(s).SequenceEqual(e.Checkpoint(Reveal(e.Restore(before)))),"replay");
            }
        });
        Test("splash, alternate aspect, second seat and four seats", () =>
        {
            var original = e.Catalog.Decks["gamora-aggression"];
            var splash = new Dictionary<string,int>(original.Cards);
            var attack = splash.Keys.First(c => e.Catalog.Definitions[c].Aspect=="justice" && e.Catalog.Definitions[c].Type=="event");
            if (--splash[attack]==0) splash.Remove(attack);
            splash.Add("44018",1);
            var setup = GameSetup.Default with { Identity="gamora", Deck="", DeckList=new("Splash","aggression",splash) };
            Kit.Check(!k.Start(setup).Cards.Values.Any(c => c.DefinitionId=="44037"),"splash");
            var cards = DeckRules.Signature(e.Catalog,"deadpool");
            foreach (var (c,n) in e.Catalog.Decks["x23-aggression"].Cards.Where(x => e.Catalog.Definitions[x.Key].Aspect is "aggression" or "basic"))
                cards.Add(c,n);
            var other = GameSetup.Default with {Identity="deadpool",Deck="",DeckList=new("Red","aggression",cards)};
            Kit.Check(!k.Start(other).Cards.Values.Any(c => c.DefinitionId=="44037"),"hero alone");
            var four = GameSetup.Default with { Seats=[new("deadpool","deadpool-pool"),new("angel","angel-protection"),new("x23","x23-aggression")] };
            var s = e.Create("four",13,setup:four);
            while (s.Phase == Phase.Mulligan) s = k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s = k.Settle(e.Restore(e.Checkpoint(s)));
            Kit.Check(s.Players.Count == 4 && s.Cards.Values.Count(c => c.DefinitionId=="44037")==1,"four seats");
            var card = k.Put(s,"44046",Zone.Hand);
            Kit.Check(e.Cost(s,card)==12,"per player");
        });
        Test("NeXt Evolution save and retry recreate setup once", () =>
        {
            var campaign = CampaignPlay.Load(".").Single(c => c.Id == "next-evolution");
            var run = CampaignPlay.Start(e.Catalog,campaign,1,null,false,1,0,DateTime.UnixEpoch);
            CampaignPlay.Decide(run,"scheme1",1,run.Choices.Single().Options.First().Value,DateTime.UnixEpoch);
            GameState Launch() => k.Start(CampaignPlay.Launch(e.Catalog,campaign,run,"deadpool","deadpool-pool","pool",null,new Random(1)));
            var first = Launch();
            var saved = e.Checkpoint(first);
            var restored = e.Restore(saved);
            var crisis = k.Find(restored,"44037");
            restored = k.Settle(e.RevealEncounter(restored,crisis));
            Kit.Check(restored.Cards[crisis].Zone == Zone.Removed,"revealed");
            var retry = Launch();
            Kit.Check(retry.Cards.Values.Single(c => c.DefinitionId=="44037").Zone == Zone.EncounterDeck &&
                retry.Cards.Values.Single(c => c.DefinitionId=="44038").Zone==Zone.SetAside,"reset");
        });
        Test("Warlock substitutes one aspect and rejects five", () =>
        {
            var cards = new Dictionary<string,int>(e.Catalog.Decks["adam-warlock-all"].Cards);
            var old = cards.Keys.Where(c => e.Catalog.Definitions[c].Aspect=="justice").ToList();
            var pink = e.Catalog.Decks["deadpool-pool"].Cards.Keys.Where(c => e.Catalog.Definitions[c].Aspect=="pool").Take(old.Count).ToList();
            foreach (var c in old) cards.Remove(c);
            foreach (var c in pink) cards.Add(c,1);
            var check = DeckRules.Validate(e.Catalog,"adam-warlock",null,cards);
            Kit.Check(check.Errors.Count == 0,string.Join(", ",check.Errors));
            cards.Add(old[0],1);
            Kit.Check(DeckRules.Validate(e.Catalog,"adam-warlock",null,cards).Errors.Any(x => x.Contains("four aspects")),"five");
        });
        Test("icons respect blanking and removal", () =>
        {
            var s = k.Start();
            var a = k.Put(s,"44013",Zone.Allies);
            var b = k.Put(s,"44014",Zone.Allies);
            var u = k.Put(s,"44051",Zone.Upgrades);
            Kit.Check(e.Acceleration(s)==1 && e.AmplifyIcons(s)==1 && e.CrisisSources(s).Contains(u),"icons");
            s.RoundUses["blanked:"+a]=1;
            Move(s,b,Zone.PlayerDiscard);
            Move(s,u,Zone.PlayerDiscard);
            Kit.Check(e.Acceleration(s)==0 && e.AmplifyIcons(s)==0 && !e.CrisisSources(s).Any(),"clear");
        });
    }
}
