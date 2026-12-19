using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50001a","50011")]
internal sealed class Reassignment : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        source == s.Player.IdentityId && s.Zones[Zone.Allies].Contains(target) ? ["S.H.I.E.L.D"] : [];

    internal static List<string> Supports(GameEngine e, GameState s) =>
        GameEngine.AreaPlayers(s).SelectMany(p=>s.ZonesOf(s.Players.IndexOf(p))[Zone.Supports])
            .Where(c=>e.HasTrait(s,c,"S.H.I.E.L.D")).ToList();

    private static bool HasCounter(GameEngine e, GameState s, string c) =>
        s.Cards[c].Counters.GetValueOrDefault(e.CounterType(s,c)) > 0;

    public override bool CanUseAbility(GameEngine e, GameState s, string id)
    {
        var cards = Supports(e,s);
        return id == s.Player.IdentityId
            ? !s.RoundUses.ContainsKey(id) && cards.Count > 1 && cards.Any(c=>HasCounter(e,s,c))
            : Controls(s,id) && s.Cards[id].Ready && cards.Count > 0;
    }

    public override void ActivateAbility(GameEngine e, GameState s, string id, int index, string? target)
    {
        if (id == s.Player.IdentityId)
        {
            s.RoundUses[id] = 1;
            e.Pause(s,id,"Move a counter from which support?",Supports(e,s).Where(c=>HasCounter(e,s,c))
                .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"from")})).ToList());
        }
        else { Exhaust(s,id); Destination(e,s,id,null); }
    }

    private static void Destination(GameEngine e, GameState s, string id, string? from) =>
        e.Pause(s,id,"Place a counter on which support?",Supports(e,s).Where(c=>c!=from)
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,Cards:from==null?null:[from])})).ToList());

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "from") Destination(e,s,effect.SourceId,effect.TargetId);
        else e.PlaceCounters(s,effect.SourceId,effect.TargetId!,1,effect.Cards?.Single());
    }
}

internal abstract class ResetVillain : CardScript
{
    public override bool ReplacesZeroHealth => true;
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id)
    {
        var villain = GameEngine.VillainOf(s,id)!;
        villain.Health = e.Definition(s,id).Health;
        Emit(s,"ForcedInterrupt",$"{e.TargetName(s,id)} reset to {villain.Health} hit points.",id);
        Benefit(e,s,id);
        return true;
    }
    protected abstract void Benefit(GameEngine e, GameState s, string id);
}

[Card("50086a","50086b")]
internal sealed class Batroc : ResetVillain
{
    public override int ModifyDamageTaken(GameEngine e, GameState s, string id, string source, int amount, bool piercing)
    {
        foreach (var a in s.Zones[Zone.Attachments].Where(c=>s.Cards[c].AttachedTo == id && s.Cards[c].DefinitionId == "50092").ToList())
        {
            if (amount <= 0) break;
            if (--s.Cards[a].Counters["leap"] == 0) e.Discard(s,a);
            amount = Math.Max(0,amount-2);
        }
        return amount;
    }
    public override void AfterAttacking(GameEngine e, GameState s, string id, Activation a) => Alert.Add(e,s,1);
    protected override void Benefit(GameEngine e, GameState s, string id) => e.RemoveMainSchemeThreat(s,id,6);
}

[Card("50103a","50103b")]
internal sealed class Modok : ResetVillain
{
    public override void RecordVictory(GameEngine e,GameState s,string id)
    {
        foreach (var c in s.Zones[Zone.Environments].Where(c=>e.HasTrait(s,c,"Adaptoid"))) s.Counters["upgrade:"+s.Cards[c].DefinitionId]=1;
    }
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id)
    {
        var cell = s.Zones[Zone.Environments].FirstOrDefault(c=>s.Cards[c].DefinitionId is "50105a" or "50106a" or "50107a" or "50108a");
        if (cell == null) { e.EndGame(s,"Victory","No Holding Cell remains."); return true; }
        Cell.Unlock(e,s,2);
        foreach (var a in s.Zones[Zone.Attachments].Where(c=>s.Cards[c].AttachedTo == id && s.Cards[c].DefinitionId is "50114" or "50115" or "50116" or "50118" or "50119").ToList()) e.Discard(s,a);
        return base.ReplacesVillainDefeat(e,s,id);
    }
    protected override void Benefit(GameEngine e, GameState s, string id) { }
}

[Card("50165a","50166a")]
internal sealed class Zemo : ResetVillain
{
    protected override void Benefit(GameEngine e, GameState s, string id) => Remove(e,s,id,3);

    internal static void Remove(GameEngine e, GameState s, string id, int remaining)
    {
        if (remaining == 0) return;
        var members = s.Zones[Zone.Environments].Where(c=>e.HasTrait(s,c,"Board Member") && s.Cards[c].Counters.GetValueOrDefault("secret")>0).ToList();
        if (members.Count == 0) return;
        if (members.Count == 1)
        {
            var counters = s.Cards[members[0]].Counters;
            counters["secret"] = Math.Max(0,counters["secret"]-remaining);
            return;
        }
        e.Pause(s,id,"Remove a secret counter from which board member?",members
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,remaining,Detail:"remove-secret")})).ToList());
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => ContinueRemove(e,s,effect);
    internal static void ContinueRemove(GameEngine e, GameState s, Effect effect)
    {
        s.Cards[effect.TargetId!].Counters["secret"]--;
        Remove(e,s,effect.SourceId,effect.Amount-1);
    }
}
