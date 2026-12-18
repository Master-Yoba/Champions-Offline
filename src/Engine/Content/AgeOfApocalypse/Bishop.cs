using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45001a", "45001b")]
internal sealed class Bishop : CardScript
{
    internal static List<string> Resources(GameEngine e, GameState s) =>
        s.Zones[Zone.Hand].Where(c => e.Definition(s, c).Type == "resource").ToList();

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId != id || s.Player.IdentityId != id) yield break;
        if (ev.Kind == EventKind.IdentityDamaged && ev.Attack && ev.Amount > 0 && s.Player.Form == Form.Hero)
            yield return new(id, AbilityType.Response, Offer: ("Use Energy Absorption?", "absorb", $"Discard {ev.Amount} cards"),
                Effects: [new(EffectKind.Chosen, id, Amount: ev.Amount, Detail: "absorb")]);
        if (ev.Kind == EventKind.FormChanged && s.Player.Form == Form.AlterEgo &&
            s.Zones[Zone.PlayerDiscard].Any(c => e.HasTrait(s, c, "Temporal")))
            yield return new(id, AbilityType.Response, Offer: ("Use Temporally Displaced?", "recover", "Recover a Temporal card"),
                Effects: [new(EffectKind.Chosen, id, Detail: "recover")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        if (x.Detail == "recover")
        {
            var choices = s.Zones[Zone.PlayerDiscard].Where(c => e.HasTrait(s,c,"Temporal"))
                .Select(c => (c, e.TargetName(s,c), new List<Effect> { new(EffectKind.Chosen,x.SourceId,c,Detail:"return") })).ToList();
            if (choices.Count > 0) e.Pause(s,x.SourceId,"Choose a Temporal card.",choices);
        }
        else if (x.Detail == "return") Move(s,x.TargetId!,Zone.Hand);
        else if (x.Detail == "absorb")
        {
            foreach (var card in e.DiscardTopOfDeck(s,x.Amount))
                if (s.Cards[card].Zone == Zone.PlayerDiscard && e.Definition(s,card).Type == "resource")
                    Move(s,card,Zone.Hand);
            var uniform = s.Zones[Zone.Upgrades].FirstOrDefault(c => s.Cards[c].DefinitionId == "45005" && s.Cards[c].Ready && Controls(s,c));
            var amount = Resources(e,s).Count;
            if (uniform is not null && amount > 0 && s.Player.Health < s.Player.MaxHealth)
                e.Pause(s,uniform,"Exhaust Bishop's Uniform?",[("heal",$"Heal {amount} damage",[new(EffectKind.Chosen,x.SourceId,uniform,amount,Detail:"uniform")])],optional:true);
        }
        else if (x.Detail == "uniform")
        {
            Exhaust(s,x.TargetId!);
            e.Heal(s,x.SourceId,x.Amount);
        }
    }
}

[Card("45002","45003","45006")]
internal sealed class ResourceDiscard : CardScript
{
    static bool Charge(GameState s,string id) => s.Cards[id].DefinitionId == "45006";
    static string Limit(GameState s,string id) => $"resource-ready:{id}:{s.Phase}";
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        (Charge(s,id) || !s.Cards[id].Ready && CanReady(s,id) && !s.RoundUses.ContainsKey(Limit(s,id))) && Bishop.Resources(e,s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s,id,"Discard a resource card.",Bishop.Resources(e,s).Select(c =>
            (c,e.TargetName(s,c),new List<Effect> { new(EffectKind.Chosen,id,c) })).ToList());
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        var id = x.SourceId;
        var resources = e.Definition(s,x.TargetId!).Resources;
        Move(s,x.TargetId!,Zone.PlayerDiscard);
        if (Charge(s,id))
        {
            var counters = s.Cards[id].Counters;
            counters["charge"] = counters.GetValueOrDefault("charge") + resources.Sum(r => r.Amount);
            return;
        }
        s.RoundUses[Limit(s,id)] = 1;
        Ready(s,id);
        var symbol = s.Cards[id].DefinitionId == "45002" ? "Physical" : "Energy";
        if (e.HealTargets(s).Contains(id) && resources.Any(r => r.Symbol == symbol)) e.Heal(s,id,1);
    }
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        Charge(s,id) && Controls(s,id) && w.Kind == WindowKind.BasicPower && w.Detail == "attack" &&
        w.SourceId == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Cards[id].Counters.GetValueOrDefault("charge") > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount += Math.Min(8, 2 * s.Cards[id].Counters["charge"]);
        e.Discard(s,id);
        return false;
    }
}

[Card("45004")]
internal sealed class Rifle : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero &&
        s.Cards[id].Ready && Bishop.Resources(e,s).Count > 0 && e.EnemyTargets(s,true).Count > 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && keyword == Keyword.Ranged ? 1 : 0;
    public override bool RangedAttack(GameState s,string id) => true;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        NextEvolution.UpgradeAttack.Resolve(e,s,id,Bishop.Resources(e,s).Count);
    public override void HandleEffect(GameEngine e, GameState s, Effect x) =>
        NextEvolution.UpgradeAttack.Attack(e,s,x.SourceId,x.TargetId!,x.Amount);
}

[Card("45007","45008")]
internal sealed class BishopEvent : CardScript
{
    static bool Attack(GameState s,string id) => s.Cards[id].DefinitionId == "45007";
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        Attack(s,id) ? e.EnemyTargets(s,true) : e.SchemeTargets(s,id);
    public override void OnPaymentCards(GameEngine e, GameState s, string id, List<string> cards)
    {
        if (cards.Any(c => s.Cards.ContainsKey(c) && e.Definition(s,c).Type == "resource")) s.Cards[id].Counters["internal:resource-paid"] = 1;
    }
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var paid = s.Cards[id].Counters.Remove("internal:resource-paid");
        if (e.CancelLabelled(s,id)) return;
        var attack = Attack(s,id);
        if (attack) e.QueueTarget(s,id,EffectKind.Damage,6,"attack",target);
        else e.QueueTarget(s,id,EffectKind.RemoveThreat,3,"scheme",target);
        if (paid) s.Queue.Add(new(attack ? EffectKind.ReadyHero : EffectKind.Draw,id,Amount:1));
    }
}

[Card("45009")]
internal sealed class EnergyConversion : CardScript
{
    public override bool UsesAttackInitiationWindow => true;
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero &&
        s.Activation is { Attack:true, DefenderSelected:false, AtAlly:false } a && (!a.OnlyTargetDefends || a.TargetId == s.Player.IdentityId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w, List<string> symbols)
    {
        var a = s.Activation!;
        a.DefenderSelected = true;
        a.DefenderId = a.TargetId = s.Player.IdentityId;
        a.IdentityDamageLimit = 3;
        foreach (var c in s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s,c).Type == "resource").ToArray()) Move(s,c,Zone.PlayerDeck);
        Shuffle(s,Zone.PlayerDeck,e.Rng);
        return false;
    }
}
