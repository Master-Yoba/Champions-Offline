using MarvelChampions.Local.Engine.Content.CoreSet;
using MarvelChampions.Local.Engine.Content.Wasp;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Drax;

// Drax (MC19, Protection starter). Vengeance counters on his identity card raise his ATK; they stay on the card as it
// flips (an identity never leaves play), and his alter-ego removes them. His nemesis cards name him, so they find his
// player whoever reveals them.
internal static class Destroyer
{
    public const string Identity = "drax", Vengeance = "vengeance", Yotat = "19027";
    public static int Counters(GameState s, string identity) => s.Cards[identity].Counters.GetValueOrDefault(Vengeance);
    // The Drax player (index), or -1 when no one plays him or he has been eliminated.
    public static int Player(GameState s) => s.Players.FindIndex(p => !p.Eliminated && (p.Identity ?? s.Setup.Identity) == Identity);
    public static bool IsDrax(GameState s) => Player(s) == s.CurrentPlayer;
    public static List<(string, string, List<Effect>)> Choices(GameEngine e, GameState s, IEnumerable<string> ids, string source, string? detail = null) =>
        ids.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, source, c, Detail: detail) })).ToList();
    // An enemy's remaining hit points, to tell afterwards whether an attack damaged or defeated it.
    public static int Health(GameEngine e, GameState s, string enemy) =>
        GameEngine.VillainOf(s, enemy) is { } villain ? villain.Health : s.Zones[Zone.Minions].Contains(enemy) ? e.HitPoints(s, enemy) - s.Cards[enemy].Damage : 0;
    // The enemy left play, or the villain moved to another stage, since `face` was recorded.
    public static bool Defeated(GameState s, string enemy, string face) =>
        s.Phase == Phase.GameOver || !s.Cards.TryGetValue(enemy, out var card) || card.Zone is not (Zone.Minions or Zone.Villain) || card.DefinitionId != face || GameEngine.VillainOf(s, enemy) is null && card.Zone == Zone.Villain;
}
// Drax gets +1 ATK for each vengeance counter on him. Response: after the villain attacks Drax, place 1 vengeance counter
// here (to a maximum of 3). If you cannot, draw 1 card. ("Drax", not "you": an attack on his ally does not count.)
[Card("19001a")]
internal sealed class DraxHero : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && source == target && s.Zones[Zone.Identity].Contains(source) ? Destroyer.Counters(s, source) : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyAttacked || ev.TargetId != id || ev.AtAlly || !GameEngine.IsVillain(s, ev.SourceId)) yield break;
        var full = Destroyer.Counters(s, id) >= 3;
        yield return new(id, AbilityType.Response, Offer: (full ? "Drax: draw 1 card (3 vengeance counters already)?" : "Drax: place a vengeance counter?", "vengeance", full ? "Draw 1 card" : "Place a vengeance counter"),
            Effects: [new(EffectKind.Chosen, id, Detail: "vengeance")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (Destroyer.Counters(s, id) < 3) { s.Cards[id].Counters[Destroyer.Vengeance] = Destroyer.Counters(s, id) + 1; Emit(s, "Counter", $"Drax has {Destroyer.Counters(s, id)} vengeance counter(s).", id); }
        else e.DrawCards(s, 1);
    }
    public override CardPresentation Presentation => new(OfferDescription: "Place a vengeance counter on Drax (+1 ATK each, at most 3); with 3, draw 1 card.");
}
// Forced Response: after you change to this form, remove all vengeance counters from Drax. Heal 2 damage from him for each
// vengeance counter removed this way.
[Card("19001b")]
internal sealed class DraxAlterEgo : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.FormChanged || ev.SourceId != id || s.Player.Form != Form.AlterEgo || Destroyer.Counters(s, id) == 0) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            var removed = Destroyer.Counters(s, id); s.Cards[id].Counters.Remove(Destroyer.Vengeance);
            Emit(s, "Counter", $"Drax removes {removed} vengeance counter(s).", id);
            if (s.Player.Health < s.Player.MaxHealth) e.Heal(s, id, 2 * removed);
        });
    }
}
// Action: exhaust Mantis and deal 1 damage to her → heal 3 damage from an identity.
[Card("19002")]
internal sealed class Mantis : CardScript
{
    static List<int> Hurt(GameState s) => s.Players.Where(p => !p.Eliminated && p.Health < p.MaxHealth).Select(p => s.Players.IndexOf(p)).ToList();
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Cards[id].Ready && s.Zones[Zone.Allies].Contains(id) && Hurt(s).Count > 0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, id, 1), new Effect(EffectKind.Chosen, id, Detail: "heal"));
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (Hurt(s) is { Count: > 0 } hurt)
            e.Pause(s, effect.SourceId, "Mantis: heal 3 damage from an identity.", hurt.Select(p => (s.Players[p].IdentityId, e.DisplayName(s, s.Players[p].IdentityId), GameEngine.AsCharacterPlayerOf(s, p, new Effect(EffectKind.Heal, effect.SourceId, s.Players[p].IdentityId, 3)))).ToList());
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Mantis: take 1 damage, heal 3 from an identity";
}
// Hero Action: ready your hero and draw 1 card. The villain attacks you.
[Card("19003")]
internal sealed class FightMeCoward : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId)) Ready(s, s.Player.IdentityId);
        e.DrawCards(s, 1);
        if (GameEngine.IsVillain(s, s.Villain.CardId)) s.Queue.Add(new(EffectKind.Activate, s.Villain.CardId, Detail: "attack"));
    }
}
// Hero Action (thwart): remove X threat from a scheme, where X is your ATK.
[Card("19004")]
internal sealed class Intimidation : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!Sting.Confused(s, id)) e.QueueTarget(s, id, EffectKind.RemoveThreat, e.Value(s, s.Player.IdentityId, Stat.Attack), "scheme");
    }
}
// Costs 1 less for each vengeance counter on Drax. Hero Interrupt: when you make a basic attack, you get +5 ATK for that
// attack. That attack gains overkill and piercing.
[Card("19005")]
internal sealed class KnifeLeap : CardScript
{
    public override int OwnCostModifier(GameEngine e, GameState s, string id) => -Destroyer.Counters(s, s.Player.IdentityId);
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.BasicPower && w.Detail == "attack" && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w) { w.Amount += 5; w.Overkill = true; w.Piercing = true; return false; }
}
// Hero Interrupt (defense): when you would take any amount of damage, prevent X of that damage, where X is double your ATK.
[Card("19006")]
internal sealed class Parry : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage && w.TargetId == s.Player.IdentityId && w.Amount > 0 && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var prevented = Math.Min(w.Amount, 2 * e.Value(s, s.Player.IdentityId, Stat.Attack)); w.Amount -= prevented;
        Emit(s, "Interrupt", $"Parry prevents {prevented} damage.", id);
        return false;
    }
}
// Hero Response (attack): after the villain attacks you, deal X damage to the villain, where X is your ATK. ("You": also
// an attack on your ally; FFG ruling December 2025.)
[Card("19007")]
internal sealed class Payback : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EnemyAttackResolved && s.Player.Form == Form.Hero && GameEngine.IsVillain(s, w.SourceId) && (e.EnemyTargets(s, true).Contains(w.SourceId) || s.Player.Status.Stunned > 0);
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (!Sting.Stunned(s, id) && e.EnemyTargets(s, true).Contains(w.SourceId)) e.Prepend(s, new Effect(EffectKind.Damage, id, w.SourceId, e.Value(s, s.Player.IdentityId, Stat.Attack), Detail: "attack"));
        return false;
    }
}
// Restricted. While in hero form, Drax gets +1 ATK.
[Card("19008")]
internal sealed class DraxsKnife : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && target == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(source) ? 1 : 0;
}
// Restricted. While in hero form, Drax gains retaliate 1.
[Card("19009")]
internal sealed class DraxsOtherKnife : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && target == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(source) ? 1 : 0;
}
// Hero Response: after Drax makes a basic attack, draw 1 card.
[Card("19010")]
internal sealed class DwiTheetMastery : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.Detail == "basic" && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { e.DrawCards(s, 1); return false; }
    public override CardPresentation Presentation => new(OfferDescription: "Draw 1 card.");
}
// Hero Interrupt: when Drax would be defeated, instead set his hit point dial to 4, change him to alter-ego form, and remove
// this card from the game. (Only when the damage is his: FFG ruling 113.)
[Card("19011")]
internal sealed class TooStubbornToDie : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.CharacterDefeat && w.TargetId == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        s.Player.Health = Math.Min(4, s.Player.MaxHealth); w.Cancelled = true;
        Move(s, id, Zone.Removed);
        Emit(s, "Interrupt", "Too Stubborn to Die: Drax stays in play with 4 hit points.", id);
        // The change of form follows the window, so its responses (his alter-ego's) open their own.
        e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "alter-ego"));
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (s.Player.Form == Form.Hero) e.SetForm(s, Form.AlterEgo); }
    public override CardPresentation Presentation => new(OfferDescription: "Remove Too Stubborn to Die: Drax stays with 4 hit points and changes to alter-ego.");
}
