using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class MagikChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C19.3 " + name, () => { body(); return Task.CompletedTask; }));
        GameState Start(bool hero = true)
        {
            var s = k.Start(e.Catalog.FirstSetup((h,_) => h == "magik","rhino")!,11,hero);
            k.ClearHand(s);
            return s;
        }
        GameState Use(GameState s,string? id=null) => k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,id??s.Player.IdentityId));
        GameState Finish(GameState s,params string[] cost) => k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),
            new(CommandKind.PlayCard,s.Player.Id,s.Payment!.CardId,CardIds:[.. cost])),x => x.Decision!.Options[0].Value);
        Test("Reveal next card during payment and restore on cancellation",() =>
        {
            var s = Start();
            var card = k.Top(s,Zone.PlayerDeck,"45034");
            var next = s.Zones[Zone.PlayerDeck][1];
            s = Use(s);
            Kit.Check(s.Payment is {FromDeckTop:true,Cost:0} && s.Zones[Zone.PlayerDeck][0] == next,"step 3");
            s = k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.CancelPayment,s.Player.Id));
            Kit.Check(s.Zones[Zone.PlayerDeck][0] == card && e.CanPlay(s,card,out _),"cancel");
            s = Finish(Use(s));
            var other = k.Top(s,Zone.PlayerDeck,"45037");
            Kit.Check(e.ShowsDeckTop(s) && !e.CanPlay(s,other,out _) && s.Cards[card].Zone == Zone.Upgrades,"once per phase");
        });
        Test("Team-Building Exercise plays Pixie from the top as from hand",() =>
        {
            var s = Start();
            var exercise = k.Put(s,"12024",Zone.Supports);
            var colossus = k.Put(s,"45031",Zone.PlayerDiscard);
            var pixie = k.Top(s,Zone.PlayerDeck,"36017");
            s = Use(s,exercise);
            if (s.Decision != null) s = k.Choose(s,pixie);
            Kit.Check(s.Payment is {Cost:0,FromDeckTop:true},"both discounts");
            s = Finish(s);
            Kit.Check(s.Cards[colossus].Zone == Zone.Hand && s.Cards[pixie].Zone == Zone.Allies,"played from hand");
        });
        Test("Mutant Protectors cannot put the top ally into play",() =>
        {
            var s = Start();
            var eventId = k.Put(s,"32017",Zone.Hand);
            k.Put(s,"45047",Zone.Hand);
            k.Top(s,Zone.PlayerDeck,"45042");
            s = k.Settle(e.ActivateEnemy(s,s.Villain.CardId,true),useInterrupt:true);
            Kit.Check(s.Cards[eventId].Zone == Zone.Hand,"put versus play");
        });
        Test("Inhibitor Collar hides the top and prevents the play",() =>
        {
            var s = Start();
            var card = k.Top(s,Zone.PlayerDeck,"45037");
            var collar = k.Put(s,"40092",Zone.Attachments);
            s.Cards[collar].AttachedTo = s.Player.IdentityId;
            Kit.Check(!e.ShowsDeckTop(s) && !e.CanPlay(s,card,out _),"blanked");
        });
        Test("Limbo swaps the hand card and visible top",() =>
        {
            var s = Start();
            var limbo = k.Put(s,"45032",Zone.Supports);
            var top = k.Top(s,Zone.PlayerDeck,"45034");
            var hand = k.Put(s,"45037",Zone.Hand);
            s = k.Settle(Use(s,limbo));
            Kit.Check(s.Cards[top].Zone == Zone.Hand && s.Zones[Zone.PlayerDeck][0] == hand && !s.Cards[limbo].Ready,"swap");
        });
        Test("Soul Strike reads the next physical icon",() =>
        {
            var s = Start();
            k.Top(s,Zone.PlayerDeck,"45040");
            k.Top(s,Zone.PlayerDeck,"45039");
            var cost = k.Put(s,"45036",Zone.Hand);
            var hp = s.Villain.Health;
            s = Finish(Use(s),cost);
            Kit.Check(s.Villain.Health == hp-4 && s.Villain.Status.Stunned == 1,"physical");
        });
        Test("Magic Barrier can be played from the top during an attack",() =>
        {
            var s = Start();
            var hp = s.Villain.Health;
            k.Top(s,Zone.PlayerDeck,"45038");
            var barrier = k.Top(s,Zone.PlayerDeck,"45040");
            s = k.Settle(e.ActivateEnemy(s,s.Villain.CardId,true),useInterrupt:true);
            Kit.Check(s.Cards[barrier].Zone == Zone.PlayerDiscard && s.Villain.Health == hp-3,"defense");
        });
        Test("Magic Barrier respects target-only attacks",() =>
        {
            var setup=e.Catalog.FirstSetup((h,_)=>h=="magik","rhino")! with
                {Seats=[new("hulk","hulk-aggression")]};
            var s=e.Create("barrier",11,setup:setup);
            while(s.Phase==Phase.Mulligan) s=k.Apply(s,new(CommandKind.Mulligan,s.Player.Id,CardIds:[]));
            s=k.Settle(k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id)));
            var barrier=k.Top(s,Zone.PlayerDeck,"45040");
            var target=s.Players[1].IdentityId;
            s.Activation=new(){Attack=true,EnemyId=s.Villain.CardId,TargetId=target,OnlyTargetDefends=true};
            s.Window=new(){Kind=WindowKind.AttackInitiated,SourceId=s.Villain.CardId,TargetId=target};
            Kit.Check(!e.InterruptOptions(s).Contains(barrier),"cannot defend a teammate's Taunt");
            s.Activation.OnlyTargetDefends=false;
            Kit.Check(e.InterruptOptions(s).Contains(barrier),"can defend an ordinary attack");
            s.Activation.OnlyTargetDefends=true;
            s.Activation.TargetId=s.Window.TargetId=s.Player.IdentityId;
            Kit.Check(e.InterruptOptions(s).Contains(barrier),"can defend own Taunt");
        });
        Test("Ruler of Limbo takes Limbo and Belasco prevents thwarting",() =>
        {
            var s = Start();
            var limbo = k.Put(s,"45032",Zone.Supports);
            var ruler = k.Find(s,"45055");
            s = k.Settle(e.RevealEncounter(s,ruler));
            Kit.Check(s.Cards[limbo].Zone == Zone.Captured && s.Cards[limbo].AttachedTo == ruler,"held");
            k.Put(s,"45054",Zone.Minions);
            Kit.Check(!e.SchemeTargets(s,s.Player.IdentityId).Contains(ruler),"blocked");
        });
        tests.Add(("C19.3 Undo a top card play to the pending payment",async () =>
        {
            var s = Start();
            var top = k.Top(s,Zone.PlayerDeck,"45034");
            s = Use(s);
            var session = new SessionCoordinator(e,s);
            var result = await session.ExecuteAsync(new(CommandKind.PlayCard,s.Player.Id,top,CardIds:[]));
            Kit.Check(result.Accepted && result.State.Cards[top].Zone == Zone.Upgrades,"played");
            var undo = await session.UndoAsync(s.Player.Id);
            Kit.Check(undo.Accepted && undo.State.Payment?.CardId == top && undo.State.Zones[Zone.PlayerDeck].SequenceEqual(s.Zones[Zone.PlayerDeck]),"undo");
        }));
        Test("Sky-Destroyer responds to a top card play",() =>
        {
            var s = Start();
            var support = k.Put(s,"27055",Zone.Supports);
            var hp = s.Villain.Health;
            k.Top(s,Zone.PlayerDeck,"27044");
            s = Finish(Use(s));
            Kit.Check(!s.Cards[support].Ready && s.Villain.Health == hp-2,"S.H.I.E.L.D. play");
        });
        Test("Last card play resets the deck after payment",() =>
        {
            var s = Start();
            var top = k.Top(s,Zone.PlayerDeck,"45034");
            foreach (var card in s.Zones[Zone.PlayerDeck].Skip(1).ToArray()) Move(s,card,Zone.PlayerDiscard);
            s = Finish(Use(s));
            Kit.Check(s.Cards[top].Zone == Zone.Upgrades && s.Zones[Zone.PlayerDeck].Count > 0 &&
                s.Zones[Zone.DealtEncounter].Count == 1,"deck reset");
        });
        Test("Top card permission refreshes in the villain phase",() =>
        {
            var s = Start();
            k.Top(s,Zone.PlayerDeck,"45034");
            s = Finish(Use(s));
            var top = k.Top(s,Zone.PlayerDeck,"45040");
            Kit.Check(e.Cost(s,top) == 1,"player phase spent");
            s.Phase = Phase.Villain;
            Kit.Check(e.Cost(s,top) == 0,"villain phase available");
        });
        Test("Imported Magik decks in all five aspects",() =>
        {
            foreach (var aspect in DeckRules.Aspects) BishopChecks.CheckDeck(e,"magik",aspect);
        });
    }
}
