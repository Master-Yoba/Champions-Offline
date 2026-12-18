using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

static class X23Checks
{
    internal static void Register(GameEngine e, List<(string Name, Func<Task> Run)> tests)
    {
        var k = new Kit(e);
        void Test(string name, Action body) => tests.Add(("C18.3 " + name, () => { body(); return Task.CompletedTask; }));
        GameState Start() => k.Start(e.Catalog.FirstSetup((hero, _) => hero == "x23", "rhino")!,11,true);
        string Claws(GameState s) => s.Zones[Zone.Upgrades].Single(c => s.Cards[c].DefinitionId == "43002");
        Test("Claws and Living Weapon", () =>
        {
            var s = Start();
            var hero = s.Player.IdentityId;
            var atk = e.Value(s,hero,Stat.Attack);
            var hp = s.Player.Health;
            Exhaust(s,hero);
            s = k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,Claws(s)));
            Kit.Check(s.Player.Health == hp-2 && e.Value(s,hero,Stat.Attack) == atk+2 && !s.Cards[Claws(s)].Ready,"cost and bonus");
            var snapshot = e.Checkpoint(s);
            s = k.Choose(s,"ready");
            Kit.Check(s.Cards[hero].Ready && e.Checkpoint(s).SequenceEqual(e.Checkpoint(k.Choose(e.Restore(snapshot),"ready"))),"ready and replay");
            Exhaust(s,hero);
            s.Cards[Claws(s)].Ready = true;
            s = k.Apply(s,new(CommandKind.UseAbility,s.Player.Id,Claws(s)));
            Kit.Check(!s.Cards[hero].Ready && s.Decision == null,"once per phase");
        });
        Test("Tough, enemy damage, phase reset and lethal damage", () =>
        {
            var s = Start();
            var hero = s.Player.IdentityId;
            Exhaust(s,hero);
            s.Player.Status.Tough = 1;
            var hp = s.Player.Health;
            Kit.Check(!e.CanUseAbility(s,Claws(s)),"cannot pay through tough");
            s = k.Settle(e.BeginAttack(s,s.Villain.CardId,1));
            Kit.Check(s.Player.Health==hp && !s.Cards[hero].Ready,"prevented");
            s = k.Settle(e.BeginAttack(s,s.Villain.CardId,1),choose:g => g.Decision!.Options.FirstOrDefault(o => o.Value=="ready")?.Value);
            Kit.Check(s.Cards[hero].Ready,"actual damage");
            Exhaust(s,hero);
            s.Phase = Phase.Villain;
            s = k.Settle(e.BeginAttack(s,s.Villain.CardId,1),choose:g => g.Decision!.Options.FirstOrDefault(o => o.Value=="ready")?.Value);
            Kit.Check(s.Cards[hero].Ready,"second phase");
            Exhaust(s,hero);
            s = k.Settle(e.BeginAttack(s,s.Villain.CardId,s.Player.Health));
            Kit.Check(s.Phase == Phase.GameOver && s.Decision == null,"lethal");
        });
        Test("Grim Resolve pays for Claw Mastery and opens Living Weapon", () =>
        {
            var s = Start();
            k.ClearHand(s);
            var hero = s.Player.IdentityId;
            var atk = e.Value(s,hero,Stat.Attack);
            var hp = s.Player.Health;
            var grim = k.Put(s,"43010",Zone.Upgrades);
            var card = k.Put(s,"43005",Zone.Hand);
            Exhaust(s,hero);
            s = k.Apply(s,new(CommandKind.InitiatePlay,s.Player.Id,card));
            s = k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,card,CardIds:[],ResourceAbilityIds:[grim]));
            Kit.Check(s.Player.Health == hp-1 && !s.Cards[grim].Ready && e.Value(s,hero,Stat.Attack)==atk,"damage precedes resolution");
            s = k.Settle(k.Choose(e.Restore(e.Checkpoint(s)),"ready"));
            Kit.Check(s.Cards[hero].Ready && e.Value(s,hero,Stat.Attack)==atk+2,"resolved");
        });
        Test("Linked cards", () =>
        {
            var s = Start();
            Kit.Check(s.Zones[Zone.SetAside].Count(c => e.Definition(s,c).Rules.Has(Keyword.Linked)) == 4,"specialists");
        });
        Test("Honey Badger consequential damage", () =>
        {
            foreach (var lethal in new[]{false,true})
            {
                var s = Start();
                var ally = k.Put(s,"43003",Zone.Allies);
                if (lethal) s.Cards[ally].Damage = e.HitPoints(s,ally)-1;
                Exhaust(s,s.Player.IdentityId);
                s = k.Apply(s,new(CommandKind.AllyAttack,s.Player.Id,ally,s.Villain.CardId));
                s = k.Settle(s,choose:g => g.Decision!.Options.Any(o => o.Value=="ready") ? "ready" : g.Decision.Options[0].Value);
                Kit.Check(s.Cards[s.Player.IdentityId].Ready != lethal && s.Zones[Zone.Allies].Contains(ally) != lethal,"response after survival");
            }
        });
    }
}
