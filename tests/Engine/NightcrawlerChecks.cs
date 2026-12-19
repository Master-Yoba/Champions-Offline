using MarvelChampions.Local.Engine;

static class NightcrawlerChecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action body)=>tests.Add(("C20.3 "+name,()=>{body();return Task.CompletedTask;}));
        GameState Start(bool hero=true)=>k.Start(e.Catalog.FirstSetup((h,_)=>h=="nightcrawler","rhino")!,hero:hero);

        Test("Northstar cancels icons on villain and Villainous minion attacks",()=>{
            foreach(var minion in new[]{false,true})
            {
                var s=Start();
                k.ClearHand(s);
                var attacker=minion?k.Put(s,"49038",Zone.Minions):s.Villain.CardId;
                var ally=k.Put(s,"48013",Zone.Allies);
                var boost=k.Top(s,Zone.EncounterDeck,"01101");
                var hp=s.Player.Health;
                var attack=e.Value(s,attacker,Stat.Attack);
                Kit.Check(e.BoostIcons(s,boost)>0,"test boost");
                s=k.Settle(e.ActivateEnemy(s,attacker,true),useInterrupt:true);
                Kit.Check(s.Cards[ally].Damage==1 && s.Player.Health==hp-attack,"boost cancellation for "+attacker);
            }
        });
        Test("Blocked activations still require a matching minion reveal",()=>{
            foreach(var code in new[]{"48038","49032"})
            {
                var s=Start();
                k.ClearHand(s);
                var blocked=k.Put(s,"49031",Zone.Minions);
                s.Cards[k.Put(s,"49007",Zone.Upgrades)].AttachedTo=blocked;
                var next=k.Top(s,Zone.EncounterDeck,"49030");
                var treachery=k.Put(s,code,Zone.EncounterDiscard);
                s=k.Settle(e.RevealEncounter(s,treachery));
                Kit.Check(s.Cards[next].Zone==Zone.Minions,"no fallback for "+code);
                var spare=k.Top(s,Zone.EncounterDeck,"49028");
                s=k.Settle(e.RevealEncounter(s,treachery));
                Kit.Check(s.Cards[spare].Zone==Zone.EncounterDeck,"extra reveal for "+code);
            }
        });
        Test("Daytripper offers deck and discard when both contain Bamf",()=>{
            foreach(var origin in new[]{"deck","discard pile"})
            {
                var s=Start();
                k.ClearHand(s);
                var discard=k.Put(s,"48006",Zone.PlayerDiscard);
                var ally=k.Put(s,"48002",Zone.Hand);
                var pay=k.Put(s,"48023",Zone.Hand);
                s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,ally));
                s=k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,ally,CardIds:[pay]));
                s=k.Settle(e.Restore(e.Checkpoint(s)),g=>g.Decision!.Options.FirstOrDefault(o=>o.Label.Contains("from "+origin))?.Value
                    ?? g.Decision.Options.First(o=>o.Value!="pass").Value);
                var attached=s.Zones[Zone.Upgrades].Single(c=>s.Cards[c].AttachedTo==s.Villain.CardId);
                Kit.Check((attached==discard)==(origin=="discard pile"),"wrong origin "+origin);
            }
        });

        Test("Under Control tolerates the attacker leaving during defense",()=>{
            var setup=new GameSetup("nightcrawler","nightcrawler-protection","mutagen-formula","standard",["goblin_gimmicks"]);
            var result=new Fuzzer(e).Play(setup,78,new Fuzzer.Coverage());
            Kit.Check(result.Passed,result.Failure ?? "defense");
        });
        Test("Enemy upgrades attach to their paid target after restoring payment",()=>{
            foreach(var (hero,code,cost) in new[]{("iceman","46007",3),("iceman","46014",0),
                ("nightcrawler","48006",0),("nightcrawler","48015",0),("magneto","49007",2)})
            {
                var s=k.Start(e.Catalog.FirstSetup((h,_)=>h==hero,"rhino")!,hero:true);
                k.ClearHand(s);
                var target=k.Put(s,"01101",Zone.Minions);
                var upgrade=k.Put(s,code,Zone.Hand);
                var cards=new List<string>();
                if(cost>=2) cards.Add(k.Put(s,"48023",Zone.Hand));
                if(cost==3) cards.Add(k.Put(s,"49004",Zone.Hand));
                s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,upgrade,target));
                s=k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.PlayCard,s.Player.Id,upgrade,target,CardIds:cards)));
                Kit.Check(s.Cards[upgrade].Zone==Zone.Upgrades && s.Cards[upgrade].AttachedTo==target,code);
            }
        });
        Test("Guard restricts both teleport attacks while Bamf respects attachment limits",()=>{
            var s=Start();
            k.ClearHand(s);
            var guard=k.Put(s,"01101",Zone.Minions);
            var azazel=k.Put(s,"48027",Zone.Minions);
            var attached=k.Put(s,"48006",Zone.Upgrades);
            s.Cards[attached].AttachedTo=s.Villain.CardId;
            var punch=k.Put(s,"48007",Zone.Hand);
            var drop=k.Put(s,"48008",Zone.Hand);
            var copy=s.Zones[Zone.PlayerDeck].First(c=>s.Cards[c].DefinitionId=="48006");
            Operations.Move(s,copy,Zone.Hand);
            Kit.Check(e.PlayTargets(s,copy).SequenceEqual([guard]),"max one and Azazel immunity");
            Kit.Check(!e.PlayTargets(s,punch).Contains(s.Villain.CardId) && e.PlayTargets(s,drop).Count==0,"Guard");
            Operations.Move(s,copy,Zone.Upgrades);
            s.Cards[copy].AttachedTo=guard;
            Kit.Check(e.PlayTargets(s,drop).SequenceEqual([guard]),"attached Guard");
        });
        Test("Port Away changes form and readies without resetting Kurt's round limit",()=>{
            var s=Start(false);
            k.ClearHand(s);
            var me=s.Player.IdentityId;
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,me));
            var copy=s.Zones[Zone.Hand].Single();
            s=k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id));
            s.Cards[me].Ready=false;
            var port=k.Put(s,"48010",Zone.Hand);
            s=k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,port));
            s=k.Settle(k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.PlayCard,s.Player.Id,port,CardIds:[])));
            Kit.Check(s.Player.Form==Form.AlterEgo && s.Cards[me].Ready &&
                s.Cards[copy].Zone==Zone.PlayerDiscard && !e.CanUseAbility(s,me),"form, cost and limit");
        });
        Test("Kurt searches once and Rapid Teleportation restores a discarded copy after payment",()=>{
            var s=Start(false);
            k.ClearHand(s);
            var me=s.Player.IdentityId;
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,me));
            var copy=s.Zones[Zone.Hand].Single();
            Kit.Check(s.Cards[copy].DefinitionId=="48006" && !e.CanUseAbility(s,me),"Kurt's search");
            Operations.Move(s,copy,Zone.PlayerDiscard);
            s=k.Apply(s,new(CommandKind.ChangeForm,s.Player.Id));
            var pay=k.Put(s,"01087",Zone.Hand);
            s=k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,me));
            s=k.Apply(e.Restore(e.Checkpoint(s)),new(CommandKind.PlayCard,s.Player.Id,me,CardIds:[pay]));
            Kit.Check(s.Zones[Zone.Hand].Contains(copy) && !e.CanUseAbility(s,me),"hero retrieval");
        });
        Test("Bamf defends while exhausted and bypasses the defender prompt",()=>{
            var s=Start();
            k.ClearHand(s);
            var me=s.Player.IdentityId;
            var m=k.Put(s,"01101",Zone.Minions);
            var card=k.Put(s,"48006",Zone.Upgrades);
            s.Cards[card].AttachedTo=m;
            s.Cards[me].Ready=false;
            var hp=s.Player.Health;
            s=e.ActivateEnemy(s,m,true);
            Kit.Check(e.InterruptOptions(s).Contains(card),"missing defense");
            s=k.Settle(e.Restore(e.Checkpoint(s)),useInterrupt:true);
            Kit.Check(!s.Cards[me].Ready && s.Player.Health==hp && s.Zones[Zone.PlayerDiscard].Contains(card),"defense failed");
        });
        Test("The Crazy Gang deals non-Elite schemers facedown and releases their upgrades",()=>{
            var s=Start(false);
            k.Put(s,"48033",Zone.SideSchemes);
            var m=k.Put(s,"48035",Zone.Minions);
            var card=k.Put(s,"48006",Zone.Upgrades);
            s.Cards[card].AttachedTo=m;
            s=k.Settle(e.ActivateEnemy(s,m,false));
            Kit.Check(s.Cards[m].Zone==Zone.DealtEncounter && s.Cards[m].AssignedTo==s.Player.Id &&
                s.Cards[card].Zone==Zone.PlayerDiscard,"schemer or upgrade stranded");
        });
        Test("Gambit uses printed boosts for both powers and releases his card when defeated",()=>{
            var s=Start();
            var ally=k.Put(s,"48021",Zone.Allies);
            var card=k.Put(s,"01101",Zone.Captured);
            s.Cards[card].AttachedTo=ally;
            var icons=e.Definition(s,card).Boost;
            Kit.Check(icons>0 && e.Value(s,ally,Stat.Thwart)==icons && e.Value(s,ally,Stat.Attack)==icons,"Gambit powers");
            s.Cards[ally].Damage=e.HitPoints(s,ally)-1;
            s=k.Settle(k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,ally,s.Villain.CardId)));
            Kit.Check(s.Cards[card].Zone==Zone.EncounterDiscard && s.Cards[card].AttachedTo==null,"tuck cleanup");
        });
    }
}
