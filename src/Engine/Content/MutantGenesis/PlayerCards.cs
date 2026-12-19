using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Spdr;
namespace MarvelChampions.Local.Engine.Content.MutantGenesis;

internal static class Mutants
{
    internal static bool X(GameEngine e, GameState s, string id) => e.HasTrait(s, id, "X-Men");
    internal static bool Either(GameEngine e, GameState s, string id) => X(e, s, id) || e.HasTrait(s, id, "Mutant");
    internal static IEnumerable<string> Team(GameEngine e, GameState s) =>
        GameEngine.FriendlyCharacters(s).Where(c => X(e, s, c));
}

[Card("32011")]
internal sealed class Nightcrawler : CardScript
{
    public override int WindowAbilityCost => 1;
    public override string WindowAbilityRequiredSymbol => "Energy";
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.Amount > 0 && Mutants.X(e, s, w.TargetId)
        && Energy.Available(e, s, id, "Energy") > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.ReturnToHand(s, id);
        w.Amount = 0;
        return false;
    }
}

[Card("32012")]
internal sealed class Polaris : CardScript
{
    static IEnumerable<string> Targets(GameEngine e, GameState s) => Mutants.Team(e, s).Where(c => e.CanGainTough(s, c));
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && Targets(e, s).Any())
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id)],
                Offer: ("Polaris — give an X-Men character tough?", "give", "Give tough"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} target) e.GainTough(s, target);
        else e.Pause(s, effect.SourceId, "Choose an X-Men character", Targets(e, s).Select(c =>
            (c, e.TargetName(s, c), new List<Effect> { effect with { TargetId = c } })).ToList());
    }
}

internal abstract class Training(int hp, int attack) : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        Mutants.Team(e, s).Where(c => e.Definition(s, c).Type == "ally" &&
            !e.AllTriggerSources(s).Any(u => s.Cards[u].AttachedTo == c && e.HasTrait(s, u, "Training"))).ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        s.Cards[source].AttachedTo != target ? 0 : stat switch { Stat.HitPoints => hp, Stat.Attack => attack, _ => 0 };
}
[Card("32013")] internal sealed class ProtectiveTraining() : Training(3, 0);
[Card("32043")] internal sealed class AttackTraining() : Training(2, 1);

[Card("32014", "48017", "32021", "32050")]
internal sealed class DefensiveAttack : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => false;
    public override bool UsesAttackInitiationWindow => true;
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero && s.Activation is { Attack: true } && e.EnemyTargets(s).Contains(w.SourceId);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (e.CancelLabelled(s, id)) return false;
        var attack = s.Activation!;
        if (attack.DefenderId is null)
        {
            attack.TargetId = attack.DefenderId = s.Player.IdentityId;
            attack.DefenderSelected = true;
        }
        if (s.Cards[id].DefinitionId is not ("32014" or "48017")) attack.PreventAll = true;
        e.Prepend(s, new Effect(EffectKind.Damage, id, w.SourceId, 4, Detail: "attack"));
        return false;
    }
}

[Card("32017")]
internal sealed class MutantProtectors : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => false;
    public override bool UsesAttackInitiationWindow => true;
    static IEnumerable<string> Allies(GameEngine e, GameState s) =>
        s.Zones[Zone.Hand].Where(c => e.CanPutAlly(s, c) && Mutants.X(e, s, c));
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackInitiated && s.Player.Form == Form.Hero && Mutants.X(e, s, s.Player.IdentityId)
        && s.Activation is { Attack: true, AtAlly: false }
        && Allies(e, s).Any(ally => e.CanAfford(s, id, exclude: ally));
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var choices = Allies(e, s).Select(c => (c, e.TargetName(s, c),
            new List<Effect> { new(EffectKind.Chosen, id, c) })).ToList();
        if (choices.Count > 0) e.Pause(s, id, "Choose an X-Men ally to defend", choices);
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var ally = effect.TargetId!;
        if (s.Activation is not {} a || !Allies(e, s).Contains(ally)) return;
        e.PutAlly(s, ally);
        if (s.Cards[ally].Ready) Exhaust(s, ally);
        if (a.DefenderSelected) return;
        a.DefenderSelected = true;
        a.TargetId = a.DefenderId = ally;
        a.Defense = 0;
        Emit(s, "Defend", e.TargetName(s, ally) + " defends with Mutant Protectors.", effect.SourceId, ally);
        e.QueueTriggers(s, e.CollectTriggers(s, new(EventKind.CharacterDefending, a.EnemyId, ally)), prepend: true);
    }
}

[Card("32018", "32047", "35020", "38017")]
internal sealed class AspectEnergy : CardScript
{
    public override void OnSpent(GameEngine e, GameState s, string id, string payingFor)
    {
        if (s.Player.Form != Form.Hero || !s.Cards.ContainsKey(payingFor) || e.Definition(s, payingFor).Type != "event") return;
        bool attack = s.Cards[id].DefinitionId is "32047" or "35020";
        if (!e.HasTrait(s, payingFor, attack ? "Attack" : "Defense")) return;
        var label = attack ? "Deal 1 additional damage" : "Draw 1 card";
        var offer = new TriggerOffer(id, e.Definition(s, id).Name + " — " + label + "?", "use", label,
            [attack ? new(EffectKind.Chosen, id, payingFor) : new(EffectKind.Draw, id, Amount: 1)]);
        e.Prepend(s, new Effect(EffectKind.OfferTriggers, id, payingFor, Detail: "single", Offers: [offer]));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var card = s.Cards[effect.TargetId!];
        if (card.Zone == Zone.Resolving) card.Counters["event:damage"] = card.Counters.GetValueOrDefault("event:damage") + 1;
    }
}

[Card("32019","37017")]
internal sealed class ProfessorX : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id)]);
        if (ev.Kind == EventKind.RoundEnded)
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Discard, id, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} target)
        {
            if (GameEngine.IsVillain(s, target)) e.EnemyStatus(s, target).Confused = 1;
            else if (s.Zones[Zone.Minions].Contains(target)) e.EnemyStatus(s, target).Stunned = 1;
            else Ready(s, target);
            return;
        }
        var choices = new List<(string, string, List<Effect>)>();
        void Add(string c, string verb) => choices.Add((c, verb + " " + e.TargetName(s, c), [effect with { TargetId = c }]));
        foreach (var v in GameEngine.VillainsInPlay(s)) Add(v.CardId, "Confuse");
        foreach (var m in s.Zones[Zone.Minions]) Add(m, "Stun");
        foreach (var c in Mutants.Team(e, s).Where(c => !s.Cards[c].Ready && CanReady(s, c))) Add(c, "Ready");
        if (choices.Count > 0) e.Pause(s, effect.SourceId, "Professor X — choose one", choices);
    }
}

[Card("32020","36023")]
internal sealed class XJet : CardScript
{
    public override bool ResourceForAnyPlayer => true;
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && Mutants.X(e, s, s.Player.IdentityId) ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
}

[Card("32041")]
internal sealed class Wolverine : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        source == target && keyword == Keyword.Piercing ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerTurnBegan && s.Cards[id].Damage > 0)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Heal, id, id, 1)],
                Offer: ("Wolverine — heal 1 damage?", "heal", "Heal"));
    }
}

[Card("32042")]
internal sealed class Magik : CardScript
{
    static IEnumerable<string> Minions(GameEngine e, GameState s) => s.Zones[Zone.Minions].Where(m =>
        !e.HasTrait(s, m, "Elite") && GameEngine.EngagedPlayer(s, m) is { Form: Form.Hero } p && Mutants.X(e, s, p.IdentityId));
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && ev.Amount == 1 && Minions(e, s).Any() && Energy.Available(e, s, id, "Mental") > 0)
            yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id)],
                Offer: ("Magik — spend a mental resource to shuffle a minion away?", "pay", "Spend mental"));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "shuffle")
        {
            var m = effect.TargetId!;
            e.Discard(s, m);
            e.ShuffleEncounterCard(s, m);
        }
        else if (Energy.Spent(e, s, effect, "Magik"))
            e.Pause(s, id, "Choose a non-Elite minion", Minions(e, s).Select(m =>
                (m, e.TargetName(s, m), new List<Effect> { new(EffectKind.Chosen, id, m, Detail: "shuffle") })).ToList());
        else Energy.Spend(e, s, id, "Mental", 1, "Magik");
    }
}

[Card("32044")]
internal sealed class Gatekeeper : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => s.Zones[Zone.Minions].ToList();
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        e.QueueTarget(s, id, EffectKind.Target, 0, "attach", target);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        s.Cards[source].AttachedTo == target && stat == Stat.HitPoints ? 2 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].AttachedTo == target && keyword == Keyword.Patrol ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == s.Cards[id].AttachedTo && e.SchemeTargets(s, id).Contains(s.MainScheme.CardId))
            yield return new(id, AbilityType.Interrupt, Effects: [new(EffectKind.RemoveThreat, id, s.MainScheme.CardId, 4)],
                Offer: ("Gatekeeper — remove 4 threat?", "remove", "Remove threat"));
    }
}

[Card("32045")]
internal sealed class TeamStrike : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        Mutants.X(e, s, s.Player.IdentityId) && s.Cards[s.Player.IdentityId].Ready && e.EnemyTargets(s, true).Count > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols) =>
        HandleEffect(e, s, new(EffectKind.Chosen, id, s.Player.IdentityId));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        var amount = effect.Amount;
        if (effect.TargetId is {} c)
        {
            Exhaust(s, c);
            amount += e.Value(s, c, Stat.Attack);
            var choices = s.Zones[Zone.Allies].Where(a => s.Cards[a].Ready && Mutants.X(e, s, a))
                .Select(a => (a, "Exhaust " + e.TargetName(s, a), new List<Effect> { new(EffectKind.Chosen, id, a, amount) })).ToList();
            if (choices.Count > 0)
            {
                choices.Add(("done", "Attack", [new(EffectKind.Chosen, id, Amount: amount)]));
                e.Pause(s, id, "Team Strike — choose allies", choices);
                return;
            }
        }
        if (!e.CancelLabelled(s, id) && amount > 0)
            e.Divide(s, id, amount, Wasp.Sting.Each(e.EnemyTargets(s, true), EffectKind.Damage, id, "attack"), "Divide Team Strike damage");
    }
}

[Card("32048","35021")]
internal sealed class ColossusAlly : CardScript
{
    public override int OwnCostModifier(GameEngine e, GameState s, string id) => Mutants.Either(e, s, s.Player.IdentityId) ? -1 : 0;
}

[Card("32049","36025","37018")]
internal sealed class XMansion : CardScript
{
    public override bool SharedAction => true;
    static IEnumerable<string> Targets(GameEngine e, GameState s) => GameEngine.FriendlyCharacters(s).Where(c =>
        Mutants.Either(e, s, c) && GameEngine.OfCharacter(s, c, () => c == s.Player.IdentityId ? s.Player.Health < s.Player.MaxHealth : s.Cards[c].Damage > 0));
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && (Controls(s, id) || e.HasTrait(s, s.Player.IdentityId, "Mutant")) && Targets(e, s).Any();
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Pause(s, id, "X-Mansion — heal 1 damage", Targets(e, s).Select(c =>
            (c, e.TargetName(s, c), GameEngine.AsCharacterPlayer(s, c, new Effect(EffectKind.Heal, id, c, 1)))).ToList());
}
