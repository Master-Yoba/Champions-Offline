using MarvelChampions.Local.Engine.Content.GreenGoblin;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.MadTitansShadow;

// The Mad Titan's Shadow, scenario #2: Tower Defense (rulebook pp. 10–13). Two main schemes and two villains at once: Under
// Siege 1B is Proxima Midnight's scheme, The Armies of Thanos 2B Corvus Glaive's. Focused Defense marks the scheme players'
// constant effects call "the main scheme" (s.MainScheme) and, through its villain, the active villain; it moves to the other
// scheme after each player phase. Avengers Tower takes damage, flips from Stronghold to Damaged, and its Damaged side
// destroyed loses the game.
internal static class Tower
{
    public const string Stronghold = "21100a", Damaged = "21100b", FocusedDefense = "21101", Besieger = "21102", Armies = "21099b";
    public const string Proxima = "Proxima Midnight", Corvus = "Corvus Glaive";
    public static string? Card(GameState s) => s.Zones[Zone.Environments].FirstOrDefault(c => s.Cards[c].DefinitionId is Stronghold or Damaged);
    public static EnemyState? Villain(GameEngine e, GameState s, string name) => GameEngine.VillainsInPlay(s).FirstOrDefault(v => e.Definition(s, v.CardId).Name == name);
    public static EnemyState? Other(GameEngine e, GameState s, string villain) => GameEngine.VillainsInPlay(s).FirstOrDefault(v => v.CardId != villain);
    // Damage to Avengers Tower: always to the environment, never to an Avengers Tower support (rulebook p. 11). At 9 per
    // player, the Stronghold side loses its damage and flips to Damaged (discarding each other Avengers Tower); the Damaged
    // side loses the game.
    public static void Deal(GameEngine e, GameState s, int amount, string source)
    {
        if (amount <= 0 || Card(s) is not { } tower) return;
        s.Cards[tower].Damage += amount;
        Emit(s, "Damage", $"Avengers Tower takes {amount} damage ({s.Cards[tower].Damage} on it).", source, tower, amount);
        if (s.Cards[tower].Damage < 9 * GameEngine.PlayerCount(s)) return;
        if (s.Cards[tower].DefinitionId == Stronghold)
        {
            s.Cards[tower].Damage = 0;
            e.FlipEncounter(s, tower, Damaged);
            for (var p = 0; p < s.Players.Count; p++)
                AsPlayer(s, p, () => { foreach (var support in s.Zones[Zone.Supports].Where(c => e.Definition(s, c).Name == "Avengers Tower").ToList()) e.Discard(s, support); });
            e.Notify(s, "ForcedResponse", "Avengers Tower is damaged: it flips to its Damaged side.", tower);
        }
        // The loss resolves as its own step: damage can come from inside an attack that is still finishing.
        else if (!s.Queue.Any(q => q.SourceId == tower && q.Detail == "destroyed")) e.Prepend(s, new Effect(EffectKind.Chosen, tower, Detail: "destroyed"));
    }
    // Both villains: "[this villain] cannot be defeated while [the other] has any hit points remaining". One at 0 stays in
    // play (still activating); once both are at 0, both are defeated.
    const string Together = "internal:defeat-together";
    public static bool HoldDefeat(GameEngine e, GameState s, string id)
    {
        // The second of two villains at 0, after the first was defeated (and advanced to full hit points): defeated too.
        if (s.Cards[id].Counters.Remove(Together)) return false;
        if (Other(e, s, id) is not { } other) return false;
        if (other.Health > 0) { Emit(s, "Villain", e.TargetName(s, id) + " cannot be defeated while " + e.TargetName(s, other.CardId) + " has hit points remaining.", id); return true; }
        e.Prepend(s, new Effect(EffectKind.Chosen, other.CardId, Detail: "defeat-together"));
        return false;
    }
    public static void DefeatTogether(GameEngine e, GameState s, Effect effect)
    {
        if (GameEngine.VillainOf(s, effect.SourceId) is { Health: 0 } villain) { s.Cards[villain.CardId].Counters[Together] = 1; e.AdvanceVillain(s, villain); }
    }
}
// Proxima Midnight (I–III). [star] Forced Interrupt: when Proxima Midnight attacks you, choose to either deal 1 damage to
// Avengers Tower, or Proxima Midnight gets +2 ATK for this attack. She cannot be defeated while Corvus Glaive has any hit
// points remaining.
[Card("21092", "21093", "21094")]
internal sealed class ProximaMidnight : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.AttackInitiated && ev.SourceId == id)
            yield return new(id, AbilityType.ForcedInterrupt, Effects: [new(EffectKind.Chosen, id, Detail: "choose")]);
    }
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id) => Tower.HoldDefeat(e, s, id);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        switch (effect.Detail)
        {
            case "defeat-together": Tower.DefeatTogether(e, s, effect); break;
            case "choose":
                var options = new List<(string, string, List<Effect>)> { ("atk", "Proxima Midnight gets +2 ATK for this attack", [new(EffectKind.Chosen, id, Detail: "atk")]) };
                if (Tower.Card(s) is not null) options.Insert(0, ("tower", "Deal 1 damage to Avengers Tower", [new(EffectKind.Chosen, id, Detail: "tower")]));
                e.Pause(s, id, "Proxima Midnight attacks: choose.", options);
                break;
            case "tower": Tower.Deal(e, s, 1, id); break;
            case "atk": if (s.Activation is { } a && a.EnemyId == id) { a.Amount += 2; Emit(s, "Attack", "Proxima Midnight gets +2 ATK for this attack.", id); } break;
        }
    }
}
// Corvus Glaive (I–III). [star] Forced Interrupt: after Corvus Glaive makes an undefended attack, discard the top card of the
// encounter deck → deal 1 damage to Avengers Tower for each boost icon on that card. (A defender defeated by a boost leaves
// the attack undefended: FFG ruling, August 2022.) He cannot be defeated while Proxima Midnight has any hit points remaining.
[Card("21095", "21096", "21097")]
internal sealed class CorvusGlaive : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.SourceId != id || !ev.Undefended) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => { if (e.TakeEncounter(s, Zone.EncounterDiscard) is { } top) e.CountBoostIconsThen(s, id, [top], "glaive"); });
    }
    public override bool ReplacesVillainDefeat(GameEngine e, GameState s, string id) => Tower.HoldDefeat(e, s, id);
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "defeat-together") Tower.DefeatTogether(e, s, effect);
        if (effect.Detail == "glaive" && effect.Cards is [var top])
        {
            var icons = e.CountedIcons(s, effect.Cards);
            Emit(s, "Discard", $"Corvus Glaive discards {e.Definition(s, top).Name} ({icons} boost icon(s)).", effect.SourceId, top);
            Tower.Deal(e, s, icons, effect.SourceId);
        }
    }
}
// Under Siege 1A. Setup: reveal stage 2A and put it into play next to this stage, so there are two main schemes and two
// villains in play. (2A: put Avengers Tower into play, Stronghold side faceup; attach Focused Defense to 2B; each player
// searches the encounter deck for a Black Order Besieger and puts it into play engaged with them; shuffle.) The Besiegers
// ask their players something, which setup cannot pause for: they come after the mulligans (as Expert Collector (II)'s
// reveal, FFG ruling March 2026). Avengers Tower starts with the rulebook's recommended damage: 1 in Standard, 2 in Expert.
[Card("21098a")]
internal sealed class UnderSiegeSetup : CardScript
{
    public override void SchemeSetup(GameEngine e, GameState s, string id)
    {
        var armies = e.PutSecondMainSchemeIntoPlay(s);
        if (s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == Tower.Stronghold) is { } tower)
        {
            e.PutEnvironmentIntoPlay(s, tower);
            s.Cards[tower].Damage = s.Setup.Difficulty == "expert" ? 2 : 1;
        }
        if (s.Zones[Zone.SetAside].FirstOrDefault(c => s.Cards[c].DefinitionId == Tower.FocusedDefense) is { } focused)
        {
            Move(s, focused, Zone.Attachments); s.Cards[focused].AttachedTo = armies.CardId;
            Emit(s, "Attach", "Focused Defense is attached to The Armies of Thanos.", focused);
            e.SwapMainSchemes(s);
        }
        s.Cards[armies.CardId].Counters[GameEngine.RevealAfterMulligan] = 1;
    }
}
// Under Siege 1B. Proxima Midnight's scheme. Forced Interrupt: when this stage would be completed, remove all the threat from
// this stage instead. Then, deal 6 per player damage to Avengers Tower.
[Card("21098b")]
internal sealed class UnderSiege : CardScript
{
    public override bool PairedWith(GameEngine e, GameState s, string scheme, string villain) => e.Definition(s, villain).Name == Tower.Proxima;
    public override bool TakesOverCompletion(GameEngine e, GameState s, string id) => true;
    public override void MainSchemeCompleted(GameEngine e, GameState s, string id)
    {
        if (GameEngine.MainSchemeOf(s, id) is { } scheme) scheme.Threat = 0;
        Emit(s, "Threat", "Under Siege: all its threat is removed instead.", id);
        Tower.Deal(e, s, 6 * GameEngine.PlayerCount(s), id);
    }
}
// The Armies of Thanos 2B. Corvus Glaive's scheme. Forced Interrupt: when this stage would be completed, remove all the
// threat from this stage instead. Then, deal each player 1 facedown encounter card. (After the mulligans: 2A's Besiegers.)
[Card(Tower.Armies)]
internal sealed class TheArmiesOfThanos : CardScript
{
    public override bool PairedWith(GameEngine e, GameState s, string scheme, string villain) => e.Definition(s, villain).Name == Tower.Corvus;
    public override bool TakesOverCompletion(GameEngine e, GameState s, string id) => true;
    public override void MainSchemeCompleted(GameEngine e, GameState s, string id)
    {
        if (GameEngine.MainSchemeOf(s, id) is { } scheme) scheme.Threat = 0;
        Emit(s, "Threat", "The Armies of Thanos: all its threat is removed instead.", id);
        for (var p = 0; p < s.Players.Count; p++) if (!s.Players[p].Eliminated) AsPlayer(s, p, () => e.DealEncounter(s));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == GameEngine.RevealAfterMulligan)
            e.Prepend(s, [.. GameEngine.EachPlayerEffects(s, id, () => [new Effect(EffectKind.Chosen, id, Detail: "besieger")]), new Effect(EffectKind.Chosen, id, Detail: "shuffle")]);
        else if (effect.Detail == "besieger")
        {
            if (s.Zones[Zone.EncounterDeck].FirstOrDefault(c => s.Cards[c].DefinitionId == Tower.Besieger) is { } besieger) e.PutMinionIntoPlay(s, besieger);
        }
        else if (effect.Detail == "shuffle") Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Avengers Tower, Stronghold side: the unique rule does not apply to it (players may have the Avengers Tower support).
// Damaged side: no other Avengers Tower may be played while it is in play. (Damage and flipping: Tower.Deal.)
[Card(Tower.Damaged)]
internal sealed class AvengersTowerDamaged : CardScript
{
    public override bool PreventsPlaying(GameEngine e, GameState s, string id, string card) => s.Zones[Zone.Environments].Contains(id) && e.Definition(s, card).Name == "Avengers Tower";
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "destroyed") e.EndGame(s, "Defeat", "Avengers Tower is destroyed. The Black Order wins.");
    }
}
// Focused Defense. Permanent. The villain who matches the attached scheme is the active villain. Forced Response: after the
// player phase ends, attach this card to the other main scheme.
[Card(Tower.FocusedDefense)]
internal sealed class FocusedDefense : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.PlayerTurnEnded || ev.Amount != 1 || s.OtherMainScheme is null || !s.Zones[Zone.Attachments].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            e.SwapMainSchemes(s);
            s.Cards[id].AttachedTo = s.MainScheme.CardId;
            Emit(s, "Attach", $"Focused Defense moves to {e.Definition(s, s.MainScheme.CardId).Name}.", id);
        });
    }
}
// Black Order Besieger. Forced Response: after it engages you, choose to either deal 1 damage to Avengers Tower or deal 2
// damage to your identity.
[Card(Tower.Besieger)]
internal sealed class BlackOrderBesieger : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && s.Zones[Zone.Minions].Contains(id) && GameEngine.EngagedWithYou(s, id))
            yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "choose")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "tower") { Tower.Deal(e, s, 1, id); return; }
        var options = new List<(string, string, List<Effect>)> { ("identity", "Deal 2 damage to your identity", [new(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2)]) };
        if (Tower.Card(s) is not null) options.Insert(0, ("tower", "Deal 1 damage to Avengers Tower", [new(EffectKind.Chosen, id, Detail: "tower")]));
        e.Pause(s, id, "Black Order Besieger engages you: choose.", options);
    }
}
// A weapon on one villain that the players may discard: Hero Action: take 1 damage and spend the symbols → discard this card.
internal abstract class VillainWeapon : RemoveAttachment
{
    protected abstract string Wielder { get; }
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => Tower.Villain(e, s, Wielder)?.CardId;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1));
        e.Discard(s, id);
    }
}
// Proxima's Spear. Attach to Proxima Midnight (+1 ATK). [star] Her attacks gain overkill and piercing. Hero Action: take 1
// damage and spend [energy][mental] → discard this card.
[Card("21103")]
internal sealed class ProximasSpear : VillainWeapon
{
    protected override string Wielder => Tower.Proxima;
    protected override string Symbols => "Energy,Mental";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword is Keyword.Overkill or Keyword.Piercing && s.Cards[source].AttachedTo == target ? 1 : 0;
}
// Corvus's Glaive. Attach to Corvus Glaive (+1 ATK, printed). He gains retaliate 1. Hero Action: take 1 damage and spend
// [energy][physical] → discard this card.
[Card("21104")]
internal sealed class CorvussGlaive : VillainWeapon
{
    protected override string Wielder => Tower.Corvus;
    protected override string Symbols => "Energy,Physical";
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.Cards[source].AttachedTo == target ? 1 : 0;
}
// Direct Assault. Attach to the villain who is not the active villain (+2 ATK, printed). [star] Forced Interrupt: when
// attached villain attacks, the attack gains ranged. If that attack defeats an ally, deal 3 damage to Avengers Tower. At the
// end of that attack, discard Direct Assault.
[Card("21105")]
internal sealed class DirectAssault : CardScript
{
    const string Marked = "internal:direct-assault";
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => GameEngine.VillainsInPlay(s).FirstOrDefault(v => v.CardId != s.Villain.CardId)?.CardId;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (!s.Zones[Zone.Attachments].Contains(id) || ev.SourceId != s.Cards[id].AttachedTo) yield break;
        if (ev.Kind == EventKind.AttackInitiated)
            yield return new(id, AbilityType.ForcedInterrupt, Resolve: () => { if (s.Activation is { } a) a.Ranged = true; s.Cards[id].Counters[Marked] = 1; });
        else if (ev.Kind == EventKind.EnemyAttacked && s.Cards[id].Counters.ContainsKey(Marked))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
            {
                if (ev.TargetId is { } target && e.Definition(s, target).Type == "ally" && s.Cards[target].Zone != Zone.Allies) Tower.Deal(e, s, 3, id);
                e.Discard(s, id);
            });
    }
}
// Proxima's Power / Corvus's Cunning. When Revealed: that villain activates against you. [star] Boost: add the other
// villain's SCH and ATK to this villain's for this activation (only the stat the activation uses: FFG ruling 151).
internal abstract class VillainActivates : CardScript
{
    protected abstract string Villain { get; }
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (Tower.Villain(e, s, Villain) is { } villain) e.Prepend(s, new Effect(EffectKind.Activate, villain.CardId, id, Detail: "normal"));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (Tower.Other(e, s, a.EnemyId) is not { } other || !GameEngine.IsVillain(s, a.EnemyId)) return;
        var added = e.Value(s, other.CardId, a.Attack ? Stat.Attack : Stat.Scheme); a.Amount += added;
        Emit(s, "Boost", $"{e.Definition(s, id).Name}: +{added} from {e.TargetName(s, other.CardId)}.", id);
    }
}
[Card("21106")] internal sealed class ProximasPower : VillainActivates { protected override string Villain => Tower.Proxima; }
[Card("21107")] internal sealed class CorvussCunning : VillainActivates { protected override string Villain => Tower.Corvus; }
// Bound by Blood. When Revealed: heal 2 damage from each villain; give each villain a tough status card. [star] Boost: heal 2
// damage from the active villain and give it a tough status card.
[Card("21108")]
internal sealed class BoundByBlood : CardScript
{
    static void Mend(GameEngine e, GameState s, EnemyState villain)
    {
        // A villain held at 0 hit points (not defeated while the other has hit points) heals too.
        if (e.HealTargets(s).Contains(villain.CardId)) e.Heal(s, villain.CardId, 2);
        else if (villain.Health == 0) { villain.Health = Math.Min(villain.MaxHealth, 2); Emit(s, "Heal", $"Healed {e.TargetName(s, villain.CardId)}.", villain.CardId, villain.CardId, 2); }
        villain.Status.Tough = 1;
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id) { foreach (var villain in GameEngine.VillainsInPlay(s).ToList()) Mend(e, s, villain); }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Mend(e, s, s.Villain);
}
// Rain Fire. When Revealed: deal 3 damage to Avengers Tower. [star] Boost: if damage from this attack defeats an ally, deal 3
// damage to Avengers Tower.
[Card("21109")]
internal sealed class RainFire : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => Tower.Deal(e, s, 3, id);
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (asBoost && a.Attack && a.Damaged.Any(c => s.Cards.TryGetValue(c, out var card) && e.Definition(s, c).Type == "ally" && card.Zone != Zone.Allies)) Tower.Deal(e, s, 3, id);
    }
}
// City Under Attack. Hinder 1 per player. When Defeated: the player who defeated this scheme draws 1 card.
[Card("21110")]
internal sealed class CityUnderAttack : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id) yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.DrawCards(s, 1));
    }
}
