using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.SpiderHam;

// The Inheritors, the modular set of the Spider-Ham hero pack (C13.3). Each Inheritor gives every [[Inheritor]] minion (itself
// included) one keyword or stat while it is in play, so they stack; their When Revealed effects need a [[Web-Warrior]]
// character in play (a player's identity or ally, in any play area, or an enemy).
internal static class Totems
{
    public static bool Inheritor(GameEngine e, GameState s, string id) => s.Zones[Zone.Minions].Contains(id) && e.HasTrait(s, id, "Inheritor");
    public static bool WebWarriorInPlay(GameEngine e, GameState s) =>
        GameEngine.FriendlyCharacters(s).Any(c => GameEngine.OfCharacter(s, c, () => e.HasTrait(s, c, "Web-Warrior"))) || s.Zones[Zone.Minions].Any(m => e.HasTrait(s, m, "Web-Warrior"));
    // A player who controls a [[Web-Warrior]] character, the first in player order; else the first player.
    public static int Hunted(GameEngine e, GameState s) =>
        GameEngine.PlayerOrder(s).Select(p => s.Players.IndexOf(p)).Where(p => !s.Players[p].Eliminated)
            .FirstOrDefault(p => AsPlayer(s, p, () => s.Zones[Zone.Identity].Concat(s.Zones[Zone.Allies]).Any(c => e.HasTrait(s, c, "Web-Warrior"))), s.FirstPlayer);
}
// The constant half: "Each [[Inheritor]] minion gains …" while this minion is in play.
internal abstract class InheritorMinion : CardScript
{
    protected virtual Keyword? Grants => null;
    protected virtual int GrantValue => 1;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        Grants == keyword && s.Zones[Zone.Minions].Contains(source) && Totems.Inheritor(e, s, target) ? GrantValue : 0;
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike) { if (Totems.WebWarriorInPlay(e, s)) Revealed(e, s, id); }
    protected abstract void Revealed(GameEngine e, GameState s, string id);
}
// Hunting the Spider-Totems. Forced Interrupt: when the villain phase begins, discard the top 3 cards of the encounter deck. Put
// each [[Inheritor]] minion discarded this way into play engaged with a player who controls a [[Web-Warrior]] character, if able.
// Otherwise, put each one into play engaged with the first player.
[Card("30030")]
internal sealed class HuntingTheSpiderTotems : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.VillainPhaseBegan || !s.Zones[Zone.SideSchemes].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Resolve: () =>
        {
            var discarded = e.DiscardEncounterCards(s, 3);
            Emit(s, "Discard", $"Hunting the Spider-Totems discards {discarded.Count} encounter card(s).", id);
            foreach (var card in discarded.Where(c => s.Zones[Zone.EncounterDiscard].Contains(c) && e.Definition(s, c).Type == "minion" && e.Definition(s, c).Traits.Contains("Inheritor")))
            {
                var player = Totems.Hunted(e, s);
                AsPlayer(s, player, () => e.PutMinionIntoPlay(s, card));
                Emit(s, "Minion", $"Hunting the Spider-Totems: {e.Definition(s, card).Name} enters play.", id, card);
            }
        });
    }
}
// Bora. Each [[Inheritor]] minion gains 1 acceleration icon. When Revealed: if a [[Web-Warrior]] character is in play, place 1
// threat on each scheme.
[Card("30031")]
internal sealed class Bora : InheritorMinion
{
    public override int AccelerationIcons(GameEngine e, GameState s, string id) => s.Zones[Zone.Minions].Contains(id) ? s.Zones[Zone.Minions].Count(m => Totems.Inheritor(e, s, m)) : 0;
    protected override void Revealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. s.Zones[Zone.MainScheme].Concat(s.Zones[Zone.SideSchemes]).Select(scheme => new Effect(EffectKind.AddThreat, id, scheme, 1))]);
}
// Brix. Each [[Inheritor]] minion gains patrol. When Revealed: if a [[Web-Warrior]] character is in play, place 2 threat on the
// main scheme.
[Card("30032")]
internal sealed class Brix : InheritorMinion
{
    protected override Keyword? Grants => Keyword.Patrol;
    protected override void Revealed(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
}
// Daemos. Each [[Inheritor]] minion gains stalwart. When Revealed: if a [[Web-Warrior]] character is in play, stun a character
// you control.
[Card("30033")]
internal sealed class Daemos : InheritorMinion
{
    protected override Keyword? Grants => Keyword.Stalwart;
    protected override void Revealed(GameEngine e, GameState s, string id)
    {
        var characters = s.Zones[Zone.Allies].Where(a => Controls(s, a)).Prepend(s.Player.IdentityId).ToList();
        if (characters.Count == 1) Stun(e, s, id, characters[0]);
        else e.Pause(s, id, "Daemos: stun a character you control.", characters.Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "stun") })).ToList());
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) { if (effect.Detail == "stun") Stun(e, s, effect.SourceId, effect.TargetId!); }
    static void Stun(GameEngine e, GameState s, string id, string character)
    {
        if (character == s.Player.IdentityId) s.Player.Status.Stunned = 1;
        else if (s.Zones[Zone.Allies].Contains(character)) s.Cards[character].Status.Stunned = 1;
        else return;
        Emit(s, "Status", $"Daemos stuns {e.TargetName(s, character)}.", id, character);
    }
}
// Jennix. Each [[Inheritor]] minion gains guard. When Revealed: if a [[Web-Warrior]] character is in play, give Jennix a tough
// status card.
[Card("30034")]
internal sealed class Jennix : InheritorMinion
{
    protected override Keyword? Grants => Keyword.Guard;
    protected override void Revealed(GameEngine e, GameState s, string id) { if (e.GiveTough(s, id)) Emit(s, "Status", "Jennix gets a tough status card.", id); }
}
// Karn. Each [[Inheritor]] minion's attacks gain overkill and piercing. When Revealed: if a [[Web-Warrior]] character is in
// play, discard an upgrade or support you control.
[Card("30035")]
internal sealed class Karn : InheritorMinion
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword is Keyword.Overkill or Keyword.Piercing && s.Zones[Zone.Minions].Contains(source) && Totems.Inheritor(e, s, target) ? 1 : 0;
    protected override void Revealed(GameEngine e, GameState s, string id)
    {
        var cards = s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Where(c => Controls(s, c) && !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
        if (cards.Count > 0) e.Pause(s, id, "Karn: discard an upgrade or support you control.", cards.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
    }
}
// Morlun. Each [[Inheritor]] minion gets +1 ATK. When Revealed: if a [[Web-Warrior]] character is in play, take 2 damage.
[Card("30036")]
internal sealed class Morlun : InheritorMinion
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && s.Zones[Zone.Minions].Contains(source) && Totems.Inheritor(e, s, target) ? 1 : 0;
    protected override void Revealed(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
}
// Solus. Each [[Inheritor]] minion gains villainous. When Revealed: if a [[Web-Warrior]] character is in play, give Solus 1
// facedown boost card (turned faceup with his next activation's).
[Card("30037")]
internal sealed class Solus : InheritorMinion
{
    protected override Keyword? Grants => Keyword.Villainous;
    protected override void Revealed(GameEngine e, GameState s, string id)
    {
        if (e.TakeEncounter(s, Zone.Boost) is not { } boost) return;
        s.Cards[boost].AttachedTo = id;
        Emit(s, "Boost", "Solus is given a facedown boost card.", id);
    }
}
// Verna. Each [[Inheritor]] minion gains retaliate 1. When Revealed: if a [[Web-Warrior]] character is in play, deal 1 damage to
// each character you control.
[Card("30038")]
internal sealed class Verna : InheritorMinion
{
    protected override Keyword? Grants => Keyword.Retaliate;
    protected override void Revealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. s.Zones[Zone.Allies].Where(a => Controls(s, a)).Prepend(s.Player.IdentityId).Select(c => new Effect(EffectKind.DamageFriendly, id, c, 1))]);
}
