using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50098","50099","50100")]
internal sealed class Mercenary : CardScript
{
    public override bool DiscardCapturedOnLeave => true;
    static string? Held(GameState s,string id) => s.Zones[Zone.Captured].FirstOrDefault(c=>s.Cards[c].AttachedTo == id);
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && (s.Cards[source].DefinitionId,keyword) is ("50098",Keyword.Piercing) or ("50099",Keyword.Ranged) ? 1 : 0;
    public override bool AttackDealsIndirect(GameEngine e, GameState s, string id) => s.Cards[id].DefinitionId == "50099";
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat == Stat.Attack && Held(s,source) is { } card ? Math.Max(0,e.Definition(s,card).Cost) : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Cards[id].DefinitionId == "50098" && ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id)
            yield return new(id,AbilityType.ForcedResponse,Resolve:() => {
                Move(s,id,Zone.EncounterDeck);
                Shuffle(s,Zone.EncounterDeck,e.Rng);
            });
    }
    static void Volley(GameEngine e, GameState s, string id) =>
        e.Prepend(s,s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(c=>new Effect(EffectKind.DamageFriendly,id,c,1)).ToArray());
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Cards[id].DefinitionId == "50099") Volley(e,s,id);
    }
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (s.Cards[id].DefinitionId == "50099") Volley(e,s,id);
        if (s.Cards[id].DefinitionId != "50100") return;
        var weapons = s.Zones[Zone.Upgrades].Where(c=>e.HasTrait(s,c,"Weapon")).ToList();
        if (weapons.Count == 0) weapons.AddRange(s.Zones[Zone.PlayerDeck].Take(1));
        if (weapons.Count > 0) e.Pause(s,id,"Tuck a card under Zaran.",weapons.Select(c=>
            (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        Move(s,effect.TargetId!,Zone.Captured);
        s.Cards[effect.TargetId!].AttachedTo = effect.SourceId;
    }
    public override void BeforeLeavingPlay(GameEngine e, GameState s, string id)
    {
        if (Held(s,id) is not { } c) return;
        s.Cards[c].AttachedTo = null;
        e.Discard(s,c);
    }
}

[Card("50101")]
internal sealed class Brigade : CardScript
{
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        keyword == Keyword.Toughness && s.Cards[target].Zone == Zone.Minions ? 1 : 0;
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        foreach (var c in e.EnemyTargets(s)) e.GiveTough(s,c);
    }
    public override int WindowAbilityCost => 3;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EncounterReveal && w.TargetId == s.Player.IdentityId && s.Player.Form == Form.Hero &&
        e.Definition(s,w.SourceId).Type == "minion" && !e.HasTrait(s,w.SourceId,"Elite") && e.CanAfford(s,id,3);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        s.Queue.RemoveAll(x=>x.Kind == EffectKind.FinishReveal && x.SourceId == w.SourceId);
        e.Discard(s,w.SourceId);
        w.Cancelled = true;
        e.FinishWindow(s);
        return true;
    }
}

[Card("50102")]
internal sealed class SoldiersOfFortune : CardScript
{
    public override void PaymentCancelled(GameEngine e,GameState s,string holder,string card)=>Offer(e,s,card,s.Cards[card].Zone==Zone.Boost?1:3);
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id) => true;
    public override void WhenRevealed(GameEngine e,GameState s,string id) => Offer(e,s,id,3);
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a) => Offer(e,s,id,1);
    static void Offer(GameEngine e, GameState s, string id,int cost)
    {
        var options = new List<(string,string,List<Effect>)>();
        if (e.CanAfford(s,id,cost)) options.Add(("pay","Spend "+cost,[new(EffectKind.Chosen,id,Amount:cost)]));
        options.Add(("decline",cost==1?"Add three boost icons":"Find a Mercenary",[new(EffectKind.Chosen,id,Detail:cost==1?"boost":"find")]));
        e.Pause(s,id,"Soldiers of Fortune",options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Amount > 0) { s.Payment = new(NextId(s),s.Player.Id,id,effect.Amount,Ability:true){ByEffect=true}; return; }
        if (effect.Detail == "boost") { if (s.Activation is { } a) a.Amount += 3; return; }
        var cards = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard])
            .Where(c=>e.Definition(s,c).Type=="minion" && e.HasTrait(s,c,"Mercenary")).ToList();
        if (cards.Count == 0) { e.Surge(s,id); return; }
        e.Pause(s,id,"Reveal a Mercenary.",cards.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.RevealCard,c)})).ToList());
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}
