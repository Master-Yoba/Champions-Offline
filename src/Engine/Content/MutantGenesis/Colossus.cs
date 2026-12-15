using MarvelChampions.Local.Engine.Content.CoreSet;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

[Card("32001a")]
internal sealed class Colossus : CardScript
{
    public override int FriendlyToughLimit => 2;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.FormChanged && w.SourceId == id && e.CanGainTough(s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.GainTough(s, id);
        return false;
    }
}

[Card("32001b")]
internal sealed class Piotr : CardScript
{
    public override void PlayerSetup(GameEngine e, GameState s, string id)
    {
        if (s.Zones[Zone.PlayerDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == "32006") is {} steel)
            Move(s, steel, Zone.Hand);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }

    static IEnumerable<string> Cards(GameEngine e, GameState s) =>
        s.Zones[Zone.PlayerDiscard].Where(c => e.Definition(s, c).SetCode == "colossus");
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.FormChanged && w.SourceId == id && Cards(e, s).Any();
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Pause(s, id, "Aspiring Artist — shuffle a card into your deck", Cards(e, s).Select(c =>
            (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Move(s, effect.TargetId!, Zone.PlayerDeck);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
    }
}

[Card("32002")]
internal sealed class ShadowcatAlly : CardScript
{
    public override bool IgnoresGuard => true;
    public override bool IgnoresPatrol => true;
    public override bool IgnoresCrisis => true;
}

[Card("32003")]
internal sealed class Studio : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && Controls(s, id);
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        int n = s.Zones[Zone.PlayerDeck].FindIndex(c => e.Definition(s, c).SetCode == "colossus");
        var cards = e.DiscardTopOfDeck(s, n < 0 ? s.Zones[Zone.PlayerDeck].Count : n + 1);
        if (n >= 0 && cards.Count > 0) Move(s, cards[^1], Zone.Hand);
    }
}

[Card("32004")]
internal sealed class IronWill : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Thwart && target == s.Player.IdentityId && Controls(s, source) ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.ToughDiscarded && ev.SourceId == s.Player.IdentityId && s.Player.Form == Form.Hero)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Draw, id, Amount: 1)],
                Offer: ("Iron Will — draw a card?", "draw", "Draw 1 card"));
    }
}

[Card("32005")]
internal sealed class TitaniumMuscles : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && target == s.Player.IdentityId && Controls(s, source) ? 1 : 0;
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && Controls(s, id)
            ? Enumerable.Repeat("Physical", s.Player.Status.Tough) : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
}

[Card("32006")]
internal sealed class OrganicSteel : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.ToughDiscarded && ev.SourceId == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Cards[id].Ready)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id)],
                Offer: ("Organic Steel — spend a steel counter?", "steel", "Gain tough"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (!s.Zones[Zone.Upgrades].Contains(id) || !s.Cards[id].Ready || !e.CanGainTough(s, s.Player.IdentityId)) return;
        Exhaust(s, id);
        e.SpendCounter(s, id, "steel");
        e.GainTough(s, s.Player.IdentityId);
    }
}

[Card("32007")]
internal sealed class MadeOfRage : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPower && w.Detail == "attack" && s.Player.Status.Tough > 0;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.DiscardTough(s, s.Player.IdentityId);
        w.Amount += 6;
        w.Overkill = true;
        return false;
    }
}

[Card("32008")]
internal sealed class SteelFist : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (e.CancelLabelled(s, id)) return;
        // The target may be chosen after payment. Carry it through both parts of the ability.
        List<Effect> Hit(string enemy) => [new(EffectKind.Damage, id, enemy, 5, Detail: "attack"), new(EffectKind.Chosen, id, enemy)];
        if (target != null) s.Queue.AddRange(Hit(target));
        else e.Pause(s, id, "Steel Fist — choose an enemy", PlayTargets(e, s, id)
            .Select(c => (c, e.TargetName(s, c), Hit(c))).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var target = effect.TargetId!;
        if (!e.EnemyTargets(s).Contains(target) || s.Player.Status.Tough == 0) return;
        if (effect.Detail == null)
            e.Pause(s, effect.SourceId, "Discard tough to stun and confuse?", [("yes", "Discard tough", [effect with { Detail = "pay" }]), ("pass", "Pass", [])]);
        else
        {
            e.DiscardTough(s, s.Player.IdentityId);
            var status = e.EnemyStatus(s, target);
            status.Stunned = 1;
            status.Confused = 1;
        }
    }
}

[Card("32009")]
internal sealed class BulletproofProtector : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => s.Player.Status.Tough > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        // The cost can open its own response (Iron Will). Preserve it before asking for the effect.
        e.DiscardTough(s, s.Player.IdentityId);
        s.Queue.Add(new(EffectKind.Chosen, id, Detail: "choose"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "choose")
        {
            var id = effect.SourceId;
            var options = new List<(string, string, List<Effect>)>();
            if (e.CanGainTough(s, s.Player.IdentityId)) options.Add(("tough", "Gain 2 tough", [new(EffectKind.Chosen, id)]));
            if (!s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId))
                options.Add(("ready", "Ready your hero", [new(EffectKind.ReadyHero, id)]));
            if (options.Count > 0) e.Pause(s, id, "Bulletproof Protector", options);
            return;
        }
        e.GainTough(s, s.Player.IdentityId);
        e.GainTough(s, s.Player.IdentityId);
    }
}

[Card("32010")]
internal sealed class ArmorUp : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => false;
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EnemyActivating && GameEngine.IsVillain(s, w.SourceId) && s.Player.Form == Form.AlterEgo
        && GameEngine.CanChangeFormByEffect(s);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.SetForm(s, Form.Hero, false);
        e.Prepend(s, new Effect(EffectKind.AfterWindow, s.Player.IdentityId, s.Player.IdentityId, Detail: "FormChanged|Hero"));
        return false;
    }
}

[Card("32025")]
internal sealed class Homesick : ObligationCard
{
    protected override string ConsequenceLabel => "Discard all tough cards or gain surge if you have none";
    protected override void Consequence(GameEngine e, GameState s, string id)
    {
        if (e.DiscardTough(s, s.Player.IdentityId, s.Player.Status.Tough) == 0) e.Surge(s, id);
    }
}
