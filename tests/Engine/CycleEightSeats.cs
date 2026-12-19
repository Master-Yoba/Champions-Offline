using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class CycleEightSeats
{
    internal static void Run(GameEngine e, string root)
    {
        var k = new Kit(e);
        CheckNightcrawler(e,k);
        CheckMagneto(e,k);
        CheckExtraCards(e,k);
        var seats = new SeatSetup[] { new("magneto","magneto-leadership"), new("jubilee","jubilee-justice"),
            new("iceman","iceman-aggression"), new("nightcrawler","nightcrawler-protection") };
        var campaigns = CampaignPlay.Load(root);
        foreach (var seat in seats)
        {
            var deck = e.Catalog.Decks[seat.Deck];
            foreach (var campaign in campaigns)
            {
                var run = CampaignPlay.Start(e.Catalog, campaign, 1, "Cycle 8", false, 1, 0, DateTime.UnixEpoch);
                foreach (var choice in CampaignPlay.Required(run).ToArray())
                    CampaignPlay.Decide(run,choice.Key,choice.Seat,choice.Options.First().Value,DateTime.UnixEpoch);
                var first = CampaignPlay.Launch(e.Catalog, campaign, run, seat.Identity, seat.Deck, deck.Aspect, null, new Random(7));
                Kit.Check(first.Campaign?.Chapter == 1 && first.Identity == seat.Identity, campaign.Id + " " + seat.Identity);
            }
            Console.WriteLine($"Passed campaign launches for {seat.Identity}");
        }
        foreach (var count in new[] {4,2})
        {
            var setup = new GameSetup(seats[0].Identity,seats[0].Deck,"rhino","standard",["crazy_gang"],
                Seats:[..seats.Skip(1).Take(count-1)]);
            var s = e.Create("team",7,setup:setup);
            while (s.Phase == Phase.Mulligan) s = k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s = k.Settle(s);
            var me = s.Player.IdentityId;
            var scheme = AsPlayer(s,1,()=>k.Put(s,"47003",Zone.SideSchemes));
            s.Cards[scheme].Counters["threat"] = 1;
            var item = k.Put(s,"20021",Zone.PlayerDiscard);
            s = k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,scheme));
            s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)),item));
            Kit.Check(!s.Cards[me].Ready && s.ZonesOf(0)[Zone.Upgrades].Contains(item),"active player receives the Item");
            s = k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            s.Cards[me].Ready = true;
            k.Put(s,"49037",Zone.Supports);
            var partner = AsPlayer(s,1,()=>k.Put(s,"47002",Zone.Allies));
            Kit.Check(e.HasTrait(s,me,"X-Force") && !AsPlayer(s,1,()=>e.HasTrait(s,partner,"X-Force")),"trait scope");
            var minion = k.Put(s,"48035",Zone.Minions);
            var combine = k.Put(s,"48031",Zone.Hand);
            var payment = k.Put(s,"49004",Zone.Hand);
            s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,combine));
            s = k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,combine,CardIds:[payment]));
            s = k.Choose(e.Restore(e.Checkpoint(s)),me+"+"+partner);
            s = k.Settle(k.Choose(s,minion));
            Kit.Check(!s.Cards[me].Ready && !s.Cards[partner].Ready && s.Cards[minion].Zone==Zone.EncounterDiscard,"Alliance");
            Console.WriteLine($"Passed {count} seats with Shopping Spree, Children of the Atom and Combine Forces");
            var fuzzer = new Fuzzer(e);
            var coverage = new Fuzzer.Coverage();
            // Run the four-seat Riposte and Beak regressions first.
            foreach (var seed in Enumerable.Range(1,100).Select(n => (uint)n).OrderBy(n => n is not (22 or 58)))
            {
                var result = fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c20-seats-"+count);
                Kit.Check(result.Passed,$"{count} seats, seed {seed}: {result.Failure}");
            }
            Console.WriteLine($"Passed 100 games with {count} seats");
        }
    }

    static void CheckNightcrawler(GameEngine e, Kit k)
    {
        var setup = e.Catalog.FirstSetup((h,_)=>h=="nightcrawler","rhino")!;
        GameState Start()
        {
            var game = k.Start(setup,hero:true);
            k.ClearHand(game);
            return game;
        }
        foreach (var from in new[]{Zone.PlayerDeck,Zone.PlayerDiscard})
        {
            var game = Start();
            var hp = game.Villain.Health;
            var daytripper = k.Put(game,"48002",Zone.Hand);
            var pay = k.Put(game,"48023",Zone.Hand);
            var copy = game.Zones[Zone.PlayerDeck].First(c=>game.Cards[c].DefinitionId=="48006");
            if (from==Zone.PlayerDiscard) Move(game,copy,from);
            game = k.Apply(game,new(CommandKind.InitiatePlay,game.Player.Id,daytripper));
            game = k.Apply(game,new(CommandKind.PlayCard,game.Player.Id,daytripper,CardIds:[pay]));
            game = k.Settle(e.Restore(e.Checkpoint(game)),g=>g.Decision!.Options.First(o=>o.Value!="pass").Value);
            var attached = game.Zones[Zone.Upgrades].Single(c=>game.Cards[c].AttachedTo==game.Villain.CardId);
            Kit.Check(game.Cards[attached].DefinitionId=="48006" && game.Villain.Health==hp-1 &&
                (from!=Zone.PlayerDiscard || attached==copy),"Daytripper from "+from);
        }
        var s = Start();
        var me = s.Player.IdentityId;
        var atk = e.Value(s,me,Stat.Attack);
        var def = e.Value(s,me,Stat.Defense);
        k.Put(s,"48004",Zone.Upgrades);
        k.Put(s,"48005",Zone.Upgrades);
        Kit.Check(e.Value(s,me,Stat.Attack)==atk+1 && e.Value(s,me,Stat.Defense)==def+1 &&
            e.HasKeyword(s,me,Keyword.Retaliate),"Cutlasses");
        var rogue = k.Put(s,"48012",Zone.Allies);
        var before = e.Value(s,rogue,Stat.Attack);
        var health = s.Player.Health;
        s = k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,rogue));
        s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)),me));
        Kit.Check(s.Player.Health==health-1 && e.Value(s,rogue,Stat.Attack)==before+atk &&
            !e.CanUseAbility(s,rogue),"Rogue copies base power, excluding the Cutlasses modifier");

        s = Start();
        var side = k.Put(s,"48033",Zone.EncounterDiscard);
        var queen = k.Put(s,"48034",Zone.EncounterDiscard);
        s = k.Settle(e.RevealEncounter(s,queen));
        Kit.Check(s.Cards[side].Zone==Zone.SideSchemes,"Queen of Hearts retrieves the side scheme");
        var upgrade = k.Put(s,"48005",Zone.Upgrades);
        var tweedle = k.Put(s,"48037",Zone.EncounterDiscard);
        s = k.Settle(e.RevealEncounter(s,tweedle));
        Kit.Check(s.Player.Status.Stunned==1 && s.Cards[upgrade].Zone==Zone.Upgrades,"first stun");
        Move(s,tweedle,Zone.EncounterDiscard);
        s = k.Settle(e.RevealEncounter(s,tweedle));
        Kit.Check(s.Cards[upgrade].Zone==Zone.PlayerDiscard,"duplicate stun costs an upgrade");

        s = Start();
        var strike = k.Put(s,"48030",Zone.EncounterDiscard);
        var azazel = k.Put(s,"48027",Zone.EncounterDiscard);
        s = k.Settle(e.RevealEncounter(s,strike));
        Kit.Check(s.Cards[azazel].Zone==Zone.Minions,"Brimstone Strike finds Azazel");
        var dimension = k.Put(s,"48028",Zone.SideSchemes);
        s.Cards[dimension].Counters["threat"]=1;
        s = k.Settle(k.Apply(s,new(CommandKind.Thwart,s.Player.Id,TargetId:dimension)));
        Kit.Check(s.Cards[azazel].Zone==Zone.DealtEncounter,"Brimstone Dimension deals Azazel");
        Console.WriteLine("Passed Daytripper, Rogue, Cutlasses, Crazy Gang and Brimstone");
    }

    static void CheckMagneto(GameEngine e, Kit k)
    {
        var setup = e.Catalog.FirstSetup((h,_)=>h=="magneto","rhino")!;
        var s = k.Start(setup,hero:false);
        var asteroid = k.Put(s,"49002",Zone.Supports);
        var old = k.Put(s,"49003",Zone.PlayerDiscard);
        var newest = k.Put(s,"49004",Zone.PlayerDiscard);
        var top = k.Put(s,"49025",Zone.PlayerDiscard);
        s.Player.Health--;
        s = k.Settle(k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,asteroid)));
        Kit.Check(s.Player.Health==s.Player.MaxHealth && !s.Cards[asteroid].Ready &&
            s.Cards[newest].Zone==Zone.PlayerDeck && s.Cards[old].Zone==Zone.PlayerDiscard &&
            s.Cards[top].Zone==Zone.PlayerDiscard,"Asteroid M recycles only the topmost Magnetic card");

        s = k.Start(setup,hero:true);
        var me = s.Player.IdentityId;
        k.Put(s,"49003",Zone.Upgrades);
        k.Put(s,"49005",Zone.Upgrades);
        var bubble = k.Put(s,"49006",Zone.Upgrades);
        Kit.Check(e.HasKeyword(s,me,Keyword.Steady) && e.HasTrait(s,me,"Aerial") &&
            e.HasKeyword(s,me,Keyword.Retaliate),"Helmet, Cape and Bubble");
        var minion = k.Put(s,"01101",Zone.Minions);
        var hp = s.Player.Health;
        s.Cards[bubble].Damage=5;
        s = k.Settle(e.ActivateEnemy(s,minion,true));
        Kit.Check(s.Player.Health==hp && s.Cards[bubble].Zone==Zone.PlayerDiscard &&
            !e.HasKeyword(s,me,Keyword.Retaliate),"Bubble absorbs the entire packet and leaves play");

        s = k.Start(setup,hero:true);
        var selene = k.Put(s,"49039",Zone.Minions);
        var ally = k.Put(s,"49012",Zone.Allies);
        Kit.Check(!e.AllyAttackTargets(s,ally).Contains(selene) && e.EnemyTargets(s,true).Contains(selene),"Selene");
        k.Put(s,"49040",Zone.Minions);
        var circle = k.Put(s,"49041",Zone.EncounterDiscard);
        s = k.Settle(e.RevealEncounter(s,circle));
        Kit.Check(s.Cards[circle].Counters["threat"]==8,"Inner Circle counts both Hellfire minions");
        var power = k.Put(s,"49042",Zone.EncounterDiscard);
        s = k.Settle(e.RevealEncounter(s,power));
        Kit.Check(s.Villain.Status.Tough==1 && s.Cards[power].Zone==Zone.Boost &&
            s.Cards[power].AttachedTo==s.Villain.CardId,"Power and Decadence");
        Console.WriteLine("Passed Magneto upgrades, Asteroid M and Hellfire");
    }

    // Cards absent from the source / target logs of the focused starter games.
    static void CheckExtraCards(GameEngine e, Kit k)
    {
        var setup = e.Catalog.FirstSetup((h,_)=>h=="magneto","rhino")!;
        foreach (var code in new[] {"47028","47029","48032"})
        {
            var s = k.Start(setup,hero:true);
            k.ClearHand(s);
            var force = k.Put(s,"42012",Zone.Allies);
            var men = k.Put(s,"47002",Zone.Allies);
            var card = k.Put(s,code,Zone.Hand);
            var pay = k.Put(s,"48023",Zone.Hand);
            var pair = force + "+" + men;
            if (code == "47029")
            {
                var before = s.MainScheme.Threat;
                s = k.EndTurn(s);
                while (s.Acknowledgment != null) s = k.Ack(s);
                Kit.Check(s.Window?.Kind==WindowKind.ThreatPlacement && e.InterruptOptions(s).Contains(card),"Serve and Protect timing");
                s = k.Apply(s,new(CommandKind.Interrupt,s.Player.Id,card,DecisionId:s.Window!.Id,CardIds:[pay]));
                s = k.Choose(e.Restore(e.Checkpoint(s)),pair);
                Kit.Check(s.MainScheme.Threat==before && new[]{force,men}.All(c=>!s.Cards[c].Ready && s.Cards[c].Status.Tough==1),
                    "prevent threat and protect both allies");
                continue;
            }

            var hp = s.Villain.Health;
            s.MainScheme.Threat = 5;
            var combined = e.Value(s,force,Stat.Thwart)+e.Value(s,men,Stat.Thwart);
            var resources = new List<string>{pay};
            if (code=="47028")
            {
                resources.Add(k.Put(s,"49004",Zone.Hand));
                foreach (var c in new[]{force,men}) { s.Cards[c].Damage=1; s.Cards[c].Ready=false; }
            }
            s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));
            s = k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,CardIds:resources));
            s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)),pair));
            if (code=="47028")
                Kit.Check(new[]{force,men}.All(c=>s.Cards[c].Zone==Zone.Allies && s.Cards[c].Ready && s.Cards[c].Damage==0),
                    "Mutant Mayhem replays both allies");
            else
                Kit.Check(s.Villain.Health==hp-combined && s.MainScheme.Threat==5-combined && !s.Cards[force].Ready && !s.Cards[men].Ready,
                    "Gunboat Diplomacy uses combined THW for both effects");
        }
        var state = k.Start(setup,hero:true);
        var acolyte = k.Top(state,Zone.EncounterDeck,"49030");
        var skipped = k.Top(state,Zone.EncounterDeck,"01101");
        var angry = k.Put(state,"49032",Zone.EncounterDiscard);
        state = k.Settle(e.RevealEncounter(state,angry));
        Kit.Check(state.Cards[skipped].Zone==Zone.EncounterDiscard && state.Cards[acolyte].Zone==Zone.Minions,"find an Acolyte");
        var health = state.Player.Health;
        state = k.Settle(e.RevealEncounter(state,angry));
        Kit.Check(state.Player.Health==health-e.Value(state,acolyte,Stat.Attack),"activate the engaged Acolyte");
        Console.WriteLine("Passed Alliance effects and both Angry Acolyte branches");
    }
}
