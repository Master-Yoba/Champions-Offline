namespace MarvelChampions.Local.Engine.Content.CoreSet;

// Klaw scenario (Core Set, set klaw).

// Every Klaw stage, Forced Interrupt: when Klaw attacks, give him 1 additional boost card for this activation.
internal class KlawVillain : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => { if (s.Activation is { } a && a.EnemyId == id) e.GiveBoostCard(s, a); });
    }
}
[Card("01113", "01115")] internal sealed class Klaw : KlawVillain;

[Card("01114")]
internal sealed class KlawII : KlawVillain
{
    // When Revealed: search the encounter deck and discard pile for The "Immortal" Klaw and reveal it. Shuffle.
    public override void OnStageEntered(GameEngine e, GameState s, string id) =>
        e.SearchAndReveal(s, d => d.Id == ImmortalKlaw.Code, discardPile: true);
}

[Card("01116a")]
internal sealed class UndergroundDistributionSetup : CardScript
{
    // Setup: search the encounter deck for the Defense Network side scheme and reveal it. Shuffle. Advance to stage 1B.
    public override void SchemeSetup(GameEngine e, GameState s, string id) =>
        e.SearchAndReveal(s, d => d.Id == DefenseNetwork.Code, discardPile: false);
}

// Underground Distribution 1B and Secret Rendezvous 2A, When Revealed: discard cards from the
// encounter deck until a minion is discarded. Put that minion into play engaged with the first player.
[Card("01116b", "01117a")]
internal sealed class MinionDistribution : CardScript
{
    public override void MainSchemeRevealed(GameEngine e, GameState s, string id)
    {
        // Engaged with the first player (M1.4).
        GameEngine.AsFirstPlayer(s, id, () => { if (e.DiscardUntil(s, d => d.Type == "minion") is { } minion) e.PutMinionIntoPlay(s, minion); });
    }
}

[Card(Code)]
internal sealed class DefenseNetwork : CardScript
{
    public const string Code = "01125";
    public override int InitialThreatPerPlayer => 1;
}

[Card("01126")]
internal sealed class IllegalArmsFactory : CardScript
{
    public override int InitialThreatPerPlayer => 1;
}

[Card(Code)]
internal sealed class ImmortalKlaw : CardScript
{
    public const string Code = "01127";
    // Klaw gets +10 hit points; he loses them when this scheme leaves play.
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && target == s.Villain.CardId ? 10 : 0;
}

[Card("01121")]
internal sealed class WeaponsRunner : CardScript
{
    // Boost: put Weapons Runner into play engaged with you (instead of discarding it).
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.PutMinionIntoPlay(s, id);
}

[Card("01122")]
internal sealed class KlawsVengeance : CardScript
{
    // When Revealed (Alter-Ego): discard 1 card at random from your hand.
    // When Revealed (Hero): Klaw attacks you. If this attack deals damage, place 1 threat on the main scheme.
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.AlterEgo) e.RandomDiscard(s);
        else e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack"));
    }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        // "If this attack deals damage": damage dealt, even if a tough card or a prevention took it (FFG ruling, August 26, 2026).
        if (!asBoost && a.AmountDealt > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 1));
    }
}

[Card("01124")]
internal sealed class SoundManipulation : CardScript
{
    // When Revealed (Alter-Ego): Klaw heals 4 damage; if no damage was healed this way, this card gains surge.
    // When Revealed (Hero): take 2 damage. Klaw heals 2 damage.
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var heal = s.Player.Form == Form.AlterEgo ? 4 : 2;
        var healed = Math.Min(heal, s.Villain.MaxHealth - s.Villain.Health); s.Villain.Health += healed;
        if (healed > 0) Operations.Emit(s, "Heal", $"{e.TargetName(s, s.Villain.CardId)} healed {healed} damage.", id, s.Villain.CardId, healed);
        if (s.Player.Form == Form.AlterEgo) { if (healed == 0) e.Surge(s, id); }
        else e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
    }
}

// Sonic Converter and Solid-Sound Body, Hero Action: spend [energy] [mental] [physical] resources → discard this card.
internal abstract class KlawAttachment : CardScript
{
    public const string Cost = "Energy,Mental,Physical";
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && e.CanPaySymbols(s, Cost.Split(','));
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 3;
    public override string? AbilityRequiredSymbol => Cost;
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.Hero && s.Zones[Zone.Attachments].Contains(id);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) => e.Discard(s, id);
}

[Card("01118")]
internal sealed class SonicConverter : KlawAttachment
{
    // +1 ATK (printed on the attachment). Forced Response: after Klaw attacks and damages a character, stun that character.
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.SourceId != s.Cards[id].AttachedTo || ev.Amount == 0 || ev.TargetId is not { } target) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            if (target == s.Player.IdentityId) s.Player.Status.Stunned = 1;
            else if (s.Zones[Zone.Allies].Contains(target)) s.Cards[target].Status.Stunned = 1;
            Operations.Emit(s, "Status", "Sonic Converter stunned " + e.TargetName(s, target) + ".", id, target);
        });
    }
}

[Card("01119")]
internal sealed class SolidSoundBody : KlawAttachment
{
    // Klaw gains retaliate 1.
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].AttachedTo == target ? 1 : 0;
}

[Card("01123")]
internal sealed class SonicBoom : CardScript
{
    // When Revealed: either spend [energy] [mental] [physical] resources or exhaust each character you control.
    // Select sources for the remaining symbols, then spend the complete payment atomically.
    // A multi-resource source can satisfy several symbols without being selected twice.
    private static readonly string[] Symbols = KlawAttachment.Cost.Split(',');
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (!e.CanPaySymbols(s, Symbols)) { Exhaust(s); return; }
        // Choose an option you can fully resolve (FFG ruling): with every character already
        // exhausted, the resources must be spent.
        if (s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).All(c => !s.Cards[c].Ready)) { e.Prepend(s, new Effect(EffectKind.Chosen, id, Amount: 0, Detail: "spend")); return; }
        e.Pause(s, id, "Sonic Boom: spend resources or exhaust each character you control.",
            [("spend", "Spend [energy] [mental] [physical] resources", [new(EffectKind.Chosen, id, Amount: 0, Detail: "spend")]),
             ("exhaust", "Exhaust each character you control", [new(EffectKind.Chosen, id, Detail: "exhaust")])]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "exhaust") { Exhaust(s); return; }
        // Keep selections in the continuation and spend atomically. Pepper Potts must see the
        // original top discard throughout one payment (RR Pepper Potts FAQ).
        var selected = effect.Cards?.ToList() ?? [];
        if (effect.Detail == "pick") selected.Add(effect.TargetId!);
        var all = Sources(e, s);
        var generated = all.Where(x => selected.Contains(x.Id)).SelectMany(x => x.Symbols).ToList();
        var rest = Remaining(generated);
        if (rest.Count == 0)
        {
            foreach (var source in selected.OrderBy(x => s.Zones[Zone.Hand].Contains(x) ? 1 : 0)) Spend(e, s, source);
            return;
        }
        var symbol = rest[0];
        var unselected = all.Where(x => !selected.Contains(x.Id)).ToList();
        var sources = unselected.Where(x => x.Symbols.Contains(symbol) || x.Symbols.Contains("Wild")).ToList();
        var prompt = $"Sonic Boom: choose a resource to spend for [{symbol.ToLowerInvariant()}].";
        if (sources.Count == 0)
        {
            // A printed resource can free a selected Wild to cover the missing symbol.
            // Recompute the entire payment rather than fixing earlier wild assignments.
            sources = unselected.Where(x => Remaining(generated.Concat(x.Symbols).ToList()).Count < rest.Count).ToList();
            prompt = "Sonic Boom: choose a resource to complete payment (wild resources can be reassigned).";
        }
        if (sources.Count == 0) { Exhaust(s); return; }
        e.Pause(s, id, prompt,
            sources.Select(x => (x.Id, e.TargetName(s, x.Id), new List<Effect> { new(EffectKind.Chosen, id, x.Id, Detail: "pick", Cards: selected) })).ToList());
    }
    private static List<string> Remaining(IEnumerable<string> generated)
    {
        var resources = generated.ToList();
        var rest = Symbols.ToList();
        foreach (var symbol in Symbols) if (resources.Remove(symbol)) rest.Remove(symbol);
        foreach (var wild in resources.Where(r => r == "Wild")) if (rest.Count > 0) rest.RemoveAt(0);
        return rest;
    }
    // Resource cards in hand and resource abilities, with the symbols each provides.
    private static List<(string Id, List<string> Symbols)> Sources(GameEngine e, GameState s) =>
        s.Zones[Zone.Hand].Where(c => e.CanSpendFromHand(s,c)&&e.Definition(s, c).Resources.Length > 0)
            .Select(c => (c, e.Definition(s, c).Resources.SelectMany(r => Enumerable.Repeat(r.Symbol, r.Amount)).ToList()))
            .Concat(e.ResourceAbilities(s).GroupBy(a => a.Id).Select(g => (g.Key, g.Select(a => a.Symbol).ToList()))).ToList();
    private static void Spend(GameEngine e, GameState s, string source)
    {
        if (s.Zones[Zone.Hand].Contains(source)) { Operations.Move(s, source, Zone.PlayerDiscard); Operations.Emit(s, "Discard", $"Spent {e.Definition(s, source).Name} for Sonic Boom.", source); }
        else e.SpendAbilityResource(s, source);
    }
    private static void Exhaust(GameState s)
    {
        foreach (var c in s.Zones[Zone.Allies].Prepend(s.Player.IdentityId)) s.Cards[c].Ready = false;
        Operations.Emit(s, "Exhaust", "Sonic Boom exhausted each character you control.");
    }
    // Boost: if this activation deals damage to you, exhaust your hero.
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        // Damage dealt to you, even if prevented (FFG ruling, March 6, 2026: Arm Block).
        if (asBoost && a.DealtTo?.Contains(s.Player.IdentityId) == true) s.Cards[s.Player.IdentityId].Ready = false;
    }
}
