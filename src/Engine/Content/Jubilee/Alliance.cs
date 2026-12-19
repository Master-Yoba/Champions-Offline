using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Jubilee;

internal static class MutantAlliance
{
    internal static List<(string Force, string Men)> Pairs(GameEngine e, GameState s, bool allies = false)
    {
        var pool = GameEngine.FriendlyCharacters(s).Where(c => allies
            ? s.Cards[c].Zone == Zone.Allies && e.CanLeavePlay(s,c)
            : s.Cards[c].Ready).ToList();
        bool Has(string c, string trait) => GameEngine.OfCharacter(s,c,()=>e.HasTrait(s,c,trait));
        return (from f in pool where Has(f,"X-Force") from x in pool
                where x != f && Has(x,"X-Men") select (f,x)).ToList();
    }

    internal static void Choose(GameEngine e, GameState s, string id, bool allies = false)
    {
        var pairs = Pairs(e,s,allies);
        if (pairs.Count == 0) return;
        e.Pause(s,id,"Choose an X-Force character and an X-Men character.",pairs.Select(p =>
            (p.Force+"+"+p.Men,e.TargetName(s,p.Force)+" and "+e.TargetName(s,p.Men),
                new List<Effect>{ new(EffectKind.Chosen,id,Cards:[p.Force,p.Men]) })).ToList());
    }
}

[Card("47028")]
internal sealed class MutantMayhem : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => MutantAlliance.Pairs(e,s,true).Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        MutantAlliance.Choose(e,s,id,true);

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} ally)
        {
            if (e.CanPlayByEffect(s,ally,true)) e.PlayWithoutResourceCost(s,ally);
            return;
        }
        var replay = new List<Effect>();
        foreach (var c in effect.Cards!)
        {
            var owner = s.Players.FindIndex(p => p.Id == s.Cards[c].OwnerId);
            GameEngine.OfCharacter(s,c,()=>{ e.ReturnToHand(s,c); return 0; });
            replay.AddRange(GameEngine.AsCharacterPlayerOf(s,owner,new Effect(EffectKind.Chosen,effect.SourceId,c)));
        }
        e.Prepend(s,[..replay]);
    }
}

[Card("47029")]
internal sealed class ServeAndProtect : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Player.Form == Form.Hero && w.Kind == WindowKind.ThreatPlacement && w.Amount > 0 &&
        GameEngine.MainSchemeOf(s,w.TargetId) != null && MutantAlliance.Pairs(e,s).Count > 0;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount = 0;
        MutantAlliance.Choose(e,s,id);
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        foreach (var c in effect.Cards!) { Exhaust(s,c); e.GainTough(s,c); }
    }
}
