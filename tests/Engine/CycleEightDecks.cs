using MarvelChampions.Local.Engine;

// Extended cross-pack sweep. Exercise each extra player card on its own hero and an older one.
static class CycleEightDecks
{
    internal static void Run(GameEngine engine)
    {
        var catalog=engine.Catalog;
        var fuzzer=new Fuzzer(engine);
        var coverage=new Fuzzer.Coverage();
        var packs=new[]{("iceman","iceman","cyclops"),("jubilee","jubilee","wolverine"),
            ("nightcrawler","ncrawler","storm"),("magneto","magneto","bishop")};
        var games=0;
        foreach(var (hero,pack,earlier) in packs)
        foreach(var identity in new[]{hero,earlier})
        foreach(var aspect in DeckRules.Aspects)
        {
            Console.WriteLine($"Testing {identity} {aspect} with {pack}");
            var cards=DeckRules.Signature(catalog,identity);
            var pool=catalog.Definitions.Values.Where(d=>d.PackCode==pack &&
                (d.Aspect==aspect || d.Aspect=="basic") && !d.Rules.Has(Keyword.Linked)).ToList();
            foreach(var d in pool) cards[d.Id]=Math.Min(d.Quantity,d.DeckLimit);
            foreach(var d in catalog.Definitions.Values.Where(d=>d.Aspect==aspect || d.Aspect=="basic")
                .OrderByDescending(d=>d.Aspect==aspect).ThenBy(d=>d.Id,StringComparer.Ordinal))
            {
                var count=DeckRules.Validate(catalog,identity,aspect,cards).Count;
                if(count>=50) break;
                if(cards.Keys.Any(c=>catalog.Definitions[c].Name==d.Name)) continue;
                cards[d.Id]=Math.Min(50-count,d.Unique?1:d.DeckLimit);
                if(DeckRules.Validate(catalog,identity,aspect,cards).Errors.Any(x=>!x.StartsWith("A deck has ")))
                    cards.Remove(d.Id);
            }
            var validation=DeckRules.Validate(catalog,identity,aspect,cards);
            Kit.Check(validation.IsValid && validation.Count==50 && pool.All(d=>cards.ContainsKey(d.Id)),
                $"{identity} {aspect} {pack}: "+string.Join(", ",validation.Errors));
            var setup=catalog.FirstSetup((h,_)=>h==identity,"klaw")! with
                {Deck="2000000490",DeckList=new("Cycle 8",aspect,cards,"test")};
            for(uint seed=1;seed<=4;seed++)
            {
                var result=fuzzer.Play(setup,seed,coverage,failureDirectory:".local/evidence/c20-deck-failures");
                Kit.Check(result.Passed,$"{identity} {aspect} {pack} seed {seed}: {result.Failure}");
                games++;
            }
        }
        foreach(var code in new[]{"49033","49034","49035","49036"})
        {
            var cards=new Dictionary<string,int>(catalog.Decks["magneto-leadership"].Cards) { [code]=1 };
            Kit.Check(DeckRules.Validate(catalog,"magneto","leadership",cards).Errors.Any(x=>x.Contains("linked")),code);
        }
        Console.WriteLine($"Cycle 8 deck checks passed for {games} games and four linked exclusions.");
    }
}
