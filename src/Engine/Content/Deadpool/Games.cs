using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Deadpool;

[Card("44053","44057")]
internal sealed class Grid : CardScript
{
    static readonly string[] Rows = ["Energy","Mental","Physical"];
    static readonly int[][] Lines = [[0,1,2],[3,4,5],[6,7,8],[0,3,6],[1,4,7],[2,5,8],[0,4,8],[2,4,6]];
    static bool Tic(GameState s,string id) => s.Cards[id].DefinitionId == "44057";
    static string Key(int i) => $"space-{i+1}";
    static bool Filled(GameState s,string id,int i) => s.Cards[id].Counters.ContainsKey(Key(i));
    static IEnumerable<int> Empty(GameState s,string id) => Enumerable.Range(0,Tic(s,id) ? 9 : 6).Where(i => !Filled(s,id,i));
    static string Symbol(GameState s,string id,int i) => Rows[Tic(s,id) ? i/3 : i%3];
    static IEnumerable<string> Sources(GameEngine e,GameState s,string id)
    {
        if (!Tic(s,id)) return e.SchemeTargets(s,id,ignoreThwart:true);
        return GameEngine.AreaPlayers(s).SelectMany(p => AsPlayer(s,s.Players.IndexOf(p),() => e.HealTargets(s))).Distinct();
    }
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id) => 1;
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id) =>
        s.Player.Form == Form.Hero && Sources(e,s,id).Any() && Empty(s,id).Any();
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        CanResolvePaidAbility(e,s,id) && Empty(s,id).Any(i => e.CanPaySymbol(s,Symbol(s,id,i)));
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id,List<string> symbols)
    {
        var spaces = Empty(s,id).Where(i => symbols.Contains("Wild") || symbols.Contains(Symbol(s,id,i)))
            .Select(i => (i.ToString(),$"{Symbol(s,id,i)} · space {i+1}",new List<Effect>{ new(EffectKind.Chosen,id,Amount:i,Detail:"space") })).ToList();
        if (spaces.Count > 0) e.Pause(s,id,"Choose an empty space",spaces);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id = x.SourceId;
        if (x.Detail == "space")
        {
            e.Pause(s,id,Tic(s,id) ? "Move damage from a character" : "Move threat from a scheme",
                Sources(e,s,id).Select(c => (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,x.Amount,Detail:"move")})).ToList());
            return;
        }
        var c = x.TargetId!;
        s.Cards[id].Counters[Key(x.Amount)] = 1;
        if (Tic(s,id))
        {
            GameEngine.OfCharacter(s,c,() => { e.Heal(s,c,1); return true; });
            if (Lines.Any(line => line.All(i => Filled(s,id,i))))
            {
                var n = 9-Empty(s,id).Count();
                e.Discard(s,id);
                e.Prepend(s,new Effect(EffectKind.Target,id,Amount:n,Detail:"damage"));
            }
        }
        else
        {
            e.RemoveSchemeThreat(s,c,1,id,ignoreThwart:true);
            if (!Empty(s,id).Any()) { e.Discard(s,id); Psylocke.PsiEnergy.ConfuseEnemy(e,s,s.Villain.CardId); }
        }
    }
}

[Card("44056")]
internal sealed class Rps : CardScript
{
    static bool Beats(string a,string b) => a != b && (a == "Wild" ||
        (a,b) is ("Energy","Mental") or ("Mental","Physical") or ("Physical","Energy"));
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Hand].Count > 0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target) =>
        Pink.Choose(e,s,id,s.Zones[Zone.Hand],"Choose a card for Rock, Paper, Scissors");
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (e.DiscardTopOfDeck(s,1).FirstOrDefault() is {} card && e.Definition(s,x.TargetId!).Resources
            .Any(a => e.Definition(s,card).Resources.Any(b => Beats(a.Symbol,b.Symbol)))) Move(s,card,Zone.Hand);
    }
}

[Card("44058")]
internal sealed class War : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && e.EnemyTargets(s).Count > 0;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        if (e.DiscardEncounterCards(s,1).FirstOrDefault() is {} card)
            e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,Pink.Boost(e,s,card)),new Effect(EffectKind.Chosen,id));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (e.DiscardTopOfDeck(s,1).FirstOrDefault() is {} card && e.Definition(s,card).Cost is > 0 and var n)
            e.Prepend(s,new Effect(EffectKind.Target,x.SourceId,Amount:n,Detail:"damage"));
    }
}
