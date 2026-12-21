using MarvelChampions.Local.Engine;

static class CycleNineDecks
{
    internal static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests,string root,
        string code,string pack,string identity,string earlier,string starter)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("C22."+code[1]+" "+name,()=>{run();return Task.CompletedTask;}));
        Test(identity+" starter and campaign",()=>{
            var deck=e.Catalog.Decks[identity+"-"+starter];
            Kit.Check(deck.Cards.Values.Sum()>=40,"Starter");
            var campaign=CampaignPlay.Load(root).Single(x=>x.Id=="mutant-genesis");
            var run=CampaignPlay.Start(e.Catalog,campaign,1,"MC"+code,false,1,0,DateTime.UnixEpoch);
            var setup=CampaignPlay.Launch(e.Catalog,campaign,run,[new(identity,identity+"-"+starter,starter,null)],new Random(51));
            var s=e.Create("campaign",51,setup:setup);
            Kit.Check(s.Cards[s.Player.IdentityId].DefinitionId==code+"001b","Campaign identity");
        });
        foreach (var file in Directory.GetFiles(Path.Combine(root,"fixtures/decklists/c22"),"marvelcdb-*.json"))
            if(System.Text.Json.JsonDocument.Parse(File.ReadAllText(file)).RootElement.GetProperty("hero_code").GetString()==code+"001a")
            Test("import "+Path.GetFileName(file),()=>{
                var result=DeckImport.Parse(e.Catalog,File.ReadAllText(file));
                Kit.Check(result.IsValid,string.Join(", ",result.AllErrors));
            });
        foreach (var hero in new[]{identity,earlier})
        foreach (var aspect in DeckRules.Aspects)
        Test(hero+" "+aspect+" pack stress deck",()=>{
            var catalog=e.Catalog;
            var cards=DeckRules.Signature(catalog,hero);
            var extras=catalog.Definitions.Values.Where(d=>d.PackCode==pack && (d.Aspect==aspect || d.Aspect=="basic") &&
                !d.Rules.Has(Keyword.Linked)).ToList();
            foreach (var d in extras)
            {
                cards[d.Id]=Math.Min(d.DeckLimit,d.Quantity);
                if (DeckRules.Validate(catalog,hero,aspect,cards).Errors.Any(x=>!x.StartsWith("A deck has "))) cards.Remove(d.Id);
            }
            foreach (var d in catalog.Definitions.Values.Where(d=>d.Aspect==aspect || d.Aspect=="basic")
                .OrderByDescending(d=>d.Aspect==aspect).ThenBy(d=>d.Id,StringComparer.Ordinal))
            {
                var count=cards.Values.Sum();
                if (count>=40) break;
                if (cards.Keys.Any(c=>catalog.Definitions[c].Name==d.Name)) continue;
                cards[d.Id]=Math.Min(40-count,d.Unique?1:d.DeckLimit);
                if (DeckRules.Validate(catalog,hero,aspect,cards).Errors.Any(x=>!x.StartsWith("A deck has "))) cards.Remove(d.Id);
            }
            var check=DeckRules.Validate(catalog,hero,aspect,cards);
            Kit.Check(check.IsValid && check.Aspect==aspect,string.Join(", ",check.Errors));
            var setup=k.Setup(hero,"klaw") with {DeckList=new("MC"+code,aspect,cards,"test")};
            var fuzz=new Fuzzer(e);
            for (uint seed=1;seed<=4;seed++)
            {
                var result=fuzz.Play(setup,seed,new Fuzzer.Coverage(),failureDirectory:".local/evidence/c22-decks");
                Kit.Check(result.Passed,$"Seed {seed} {result.Failure}");
            }
        });
    }
}
