using MarvelChampions.Local.Engine;

// Extended box sweep. Always include a copy of every eligible MC50 card before filling the deck.
static class ShieldDecks
{
    internal static void Seats(GameEngine engine)
    {
        var fuzzer=new Fuzzer(engine);
        var coverage=new Fuzzer.Coverage();
        SeatSetup[] partners=[new("nick-fury","nick-fury-justice"),new("spider-man","spider-man-justice-core"),new("she-hulk","she-hulk-aggression-core")];
        var failures=new List<string>();
        var games=0;
        foreach (var scenario in new[]{"black-widow-villain","batroc","modok","thunderbolts","baron-zemo"})
        foreach (var seats in new[]{2,3,4})
        foreach (var mode in new[]{"standard","expert"})
        {
            var modules=scenario=="thunderbolts"
                ? engine.Catalog.ModuleChoiceRules[scenario].ModuleChoicePool.TakeLast(seats+1).ToList()
                : engine.Catalog.Scenarios[scenario].DefaultModules;
            var setup=new GameSetup("maria-hill","maria-hill-leadership",scenario,mode,modules,Seats:[..partners.Take(seats-1)]);
            for(uint seed=1;seed<=2;seed++)
            {
                var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c21-seats-"+seats);
                games++;
                if(!result.Passed)
                {
                    var failure=$"{scenario} {mode} {seats} seats seed {seed} {result.Failure}";
                    Console.WriteLine(failure);
                    failures.Add(failure);
                }
            }
            Console.WriteLine($"Checked {scenario} {mode} {seats} seats");
        }
        Kit.Check(failures.Count==0,string.Join("\n",failures));
        Console.WriteLine($"Passed {games} multiplayer games.");
    }

    internal static void Run(GameEngine engine)
    {
        var catalog=engine.Catalog;
        var fuzzer=new Fuzzer(engine);
        var coverage=new Fuzzer.Coverage();
        var games=0;
        foreach (var hero in new[]{"maria-hill","nick-fury","black-widow","spider-man"})
        foreach (var aspect in DeckRules.Aspects)
        {
            var cards=DeckRules.Signature(catalog,hero);
            var extras=catalog.Definitions.Values.Where(d=>d.PackCode=="aos" && (d.Aspect==aspect || d.Aspect=="basic") &&
                (d.Id!="50024" || hero is "maria-hill" or "nick-fury")).ToList();
            foreach (var d in extras) cards[d.Id]=1;
            var count=DeckRules.Validate(catalog,hero,aspect,cards).Count;
            foreach (var d in extras.OrderByDescending(c=>c.Aspect==aspect))
            {
                var more=Math.Min(50-count,Math.Min(d.Quantity,d.DeckLimit)-1);
                cards[d.Id]+=more;
                count+=more;
            }
            foreach (var d in catalog.Definitions.Values.Where(d=>d.Aspect==aspect || d.Aspect=="basic")
                .OrderByDescending(d=>d.Aspect==aspect).ThenBy(d=>d.Id,StringComparer.Ordinal))
            {
                count=DeckRules.Validate(catalog,hero,aspect,cards).Count;
                if(count>=50) break;
                if(cards.Keys.Any(c=>catalog.Definitions[c].Name==d.Name)) continue;
                cards[d.Id]=Math.Min(50-count,d.Unique?1:d.DeckLimit);
                if(DeckRules.Validate(catalog,hero,aspect,cards).Errors.Any(x=>!x.StartsWith("A deck has "))) cards.Remove(d.Id);
            }
            var validation=DeckRules.Validate(catalog,hero,aspect,cards);
            Kit.Check(validation.IsValid && validation.Count==50 && extras.All(d=>cards.ContainsKey(d.Id)),
                $"{hero} {aspect} "+string.Join(", ",validation.Errors));
            var setup=catalog.FirstSetup((h,_)=>h==hero,"klaw")! with
                {Deck="2000000500",DeckList=new("MC50",aspect,cards,"test")};
            for(uint seed=1;seed<=4;seed++)
            {
                var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c21-deck-failures");
                Kit.Check(result.Passed,$"{hero} {aspect} seed {seed} {result.Failure}");
                games++;
            }
            Console.WriteLine($"Passed {hero} {aspect}");
        }
        Console.WriteLine($"MC50 deck checks passed for {games} games.");
    }
}
