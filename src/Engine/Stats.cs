using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

// Derived values (docs/architecture.md, "Values and modifiers"): printed value, then attachment
// modifiers, then constant abilities of cards in play. The identity card's
// definition follows its current face, so hero and alter-ego values differ.
public sealed partial class GameEngine
{
    // RR Per Player: the number of players who started the game; eliminated players still count.
    // Per-player values count the players in the game area (M1.5).
    public static int PlayerCount(GameState s) => s.Areas is null ? s.Players.Count : s.Players.Count(p => p.Area == s.Player.Area);

    internal int BasePower(GameState s,string id,Stat stat)
    {
        var d=Definition(s,id);
        var printed=stat==Stat.Attack?d.Attack:d.Thwart;
        return printed<0 ? Math.Max(0,Script(s,id).ModifyStat(this,s,id,id,stat)) : printed;
    }

    public int Value(GameState s, string id, Stat stat)
    {
        var d = Definition(s, id);
        if(!Script(s,id).HasStat(s,id,stat))return 0;
        var value = stat switch
        {
            Stat.Attack => d.Attack, Stat.Thwart => d.Thwart, Stat.Defense => d.Defense,
            Stat.Recovery => d.Recovery, Stat.Scheme => d.Scheme, Stat.HandSize => d.HandSize, Stat.HitPoints => d.Health, Stat.AllyLimit => 3, Stat.EscalationThreat => d.EscalationThreat, Stat.AttackConsequence => d.AttackConsequence, Stat.ThwartConsequence => d.ThwartConsequence, _ => 0,
        };
        // MarvelCDB prints "X" values as -1; the card's script supplies X through ModifyStat.
        value = Math.Max(0, value);
        // Encounter attachments modify the attached character's ATK/SCH (RR "Attachment").
        if (stat is Stat.Attack or Stat.Scheme)
            value += s.Zones[Zone.Attachments].Where(a => s.Cards[a].AttachedTo == id).Sum(a => stat == Stat.Attack ? Definition(s, a).Attack : Definition(s, a).Scheme);
        foreach (var source in ModifierSources(s)) value += Script(s, source).ModifyStat(this, s, source, id, stat);
        // The upgrade may still be controlled by the teammate who attached it.
        if (s.Players.Count>1 && s.Cards[id].Zone is Zone.Identity or Zone.Allies or Zone.Minions or Zone.Villain)
            foreach (var p in OtherPlayers(s))
                foreach (var upgrade in s.ZonesOf(p)[Zone.Upgrades])
                    if (s.Cards[upgrade].AttachedTo==id)
                        value += Script(s,upgrade).ModifyStat(this,s,upgrade,id,stat);
        value += s.LastingEffects.Where(l => l.Kind == LastingKind.StatModifier && l.Stat == stat &&
            (l.TargetId == id || l.FriendlyCharacters && FriendlyTo(s, l, id) && (l.Trait is null || HasTrait(s,id,l.Trait)))).Sum(l => l.Amount);
        if(stat==Stat.Defense&&id==s.Player.IdentityId)value+=s.Activation?.DefenseBonus??0;
        return Math.Max(0, value);
    }

    // A character's ATK for an attack against `target` (Dragonfang's bonus against the enemy with Death-Glow attached).
    internal int AttackValue(GameState s, string attacker, string? target)
    {
        var before = s.AttackingTarget; s.AttackingTarget = target;
        try { return Value(s, attacker, Stat.Attack); } finally { s.AttackingTarget = before; }
    }

    // A character (an identity or an ally) of the player the effect names: by default the source's controller (Lead from
    // the Front's chosen player), or every player's (AnyPlayer: Avengers Assemble!'s "each Avenger character in play").
    internal const string AnyPlayer = "*";
    private static bool FriendlyTo(GameState s, LastingEffect l, string id) =>
        s.Cards.TryGetValue(l.SourceId, out var from) && s.Cards.TryGetValue(id, out var card) && (l.Player == AnyPlayer || (card.ControllerId ?? card.OwnerId) == (l.Player ?? from.OwnerId)) && card.Zone is Zone.Identity or Zone.Allies;
    private IEnumerable<string> ModifierSources(GameState s) =>
        s.Zones[Zone.Identity].Concat(s.Zones[Zone.Allies]).Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades])
            .Concat(s.Players.Count==1 ? [] : OtherPlayers(s).SelectMany(p=>s.ZonesOf(p)[Zone.Supports]).Where(c=>Script(s,c).SharedSupportModifiers))
            .Concat(s.Zones[Zone.Environments]).Concat(s.Zones[Zone.MainScheme]).Concat(s.Zones[Zone.Attachments]).Concat(s.Zones[Zone.Villain]).Concat(s.Zones[Zone.Minions]).Concat(s.Zones[Zone.SideSchemes]);

    // Keywords that apply as a card enters play: Toughness (tough status) and Uses (counters).
    internal void EntersPlay(GameState s, string id)
    {
        var rules = Definition(s, id).Rules;
        Script(s, id).InitializeInPlay(this, s, id);
        // Printed or gained as it enters play (The Basketball Court: "Each ally and minion gains toughness").
        if (rules.Has(Keyword.Toughness) || HasKeyword(s, id, Keyword.Toughness)) EnemyStatus(s,id).Tough = 1;
        if (rules.Get(Keyword.Uses) is { } uses) s.Cards[id].Counters[uses.Detail!] = uses.Value;
    }

    public int ThwartValue(GameState s) => Value(s, s.Player.IdentityId, Stat.Thwart);
    public int AllyThwart(GameState s, string id) => Value(s, id, Stat.Thwart);
    public int VillainAttack(GameState s) => Value(s, s.Villain.CardId, Stat.Attack);
    public int HandSize(GameState s) => Value(s, s.Player.IdentityId, Stat.HandSize);
    public static int HitPoints(GameState s, CardDefinition d) => d.Health * (d.HealthPerHero ? PlayerCount(s) : 1);
    // An ally's or minion's current maximum hit points (printed, attachments such as Genetically Enhanced).
    public int HitPoints(GameState s, string id) => Value(s, id, Stat.HitPoints);

    public IEnumerable<string> Traits(GameState s, string id) => Definition(s, id).Traits
        .Concat(ModifierSources(s).SelectMany(source => Script(s, source).GrantedTraits(this, s, source, id)))
        .Concat(s.Players.Count > 1
            ? OtherPlayers(s).SelectMany(p => s.ZonesOf(p)[Zone.Upgrades]).Where(u => s.Cards[u].AttachedTo == id).SelectMany(u => Script(s, u).GrantedTraits(this, s, u, id))
            : [])
        .Concat(s.LastingEffects.Where(l => l.Kind == LastingKind.Trait && l.TargetId == id && l.Trait is not null).Select(l => l.Trait!)).Distinct();
    public bool HasTrait(GameState s, string id, string trait) => Traits(s, id).Contains(trait);
    public int AllyLimit(GameState s) => Value(s, s.Player.IdentityId, Stat.AllyLimit);
    // The identity's hit points from cards in play (Mark V Armor, Rocket Boots). Only the change
    // is applied, and damage stays: losing a modifier can defeat the hero (Rules Reference,
    // Rocket Boots FAQ). The bonus currently applied is kept in the game counters.
    internal void RefreshPlayerHitPoints(GameState s)
    {
        if (s.Phase == Phase.GameOver) return;
        var bonus = ModifierSources(s).Sum(source => Script(s, source).ModifyStat(this, s, source, s.Player.IdentityId, Stat.HitPoints))
            + (s.Players.Count > 1
                ? OtherPlayers(s).SelectMany(p => s.ZonesOf(p)[Zone.Upgrades]).Where(u => s.Cards[u].AttachedTo == s.Player.IdentityId)
                    .Sum(u => Script(s, u).ModifyStat(this, s, u, s.Player.IdentityId, Stat.HitPoints))
                : 0);
        var key = HitPointBonusKey(s);
        var delta = bonus - s.Counters.GetValueOrDefault(key);
        if (delta == 0) return;
        if (bonus == 0) s.Counters.Remove(key); else s.Counters[key] = bonus;
        s.Player.MaxHealth += delta; s.Player.Health = Math.Max(0, s.Player.Health + delta);
        Emit(s, "HitPoints", $"{TargetName(s, s.Player.IdentityId)} now has {s.Player.MaxHealth} hit points. {s.Player.Health} health remaining.", s.Player.IdentityId);
        if (s.Player.Health == 0) DefeatCharacter(s,s.Player.IdentityId);
    }
    private const string HeroHitPointBonus = "hero-hit-point-bonus";
    // RR: an identity's starting hit points (campaign games may start below the maximum).
    public static int StartingHitPoints(GameState s) => s.Player.StartingHealth > 0 ? s.Player.StartingHealth : s.Player.MaxHealth;
    // Each player's own bonus (found by C8.2 multi-handed fuzz: one shared counter moved a bonus between players); the
    // first seat keeps the original key, so saved games read the same.
    private static string HitPointBonusKey(GameState s) => s.CurrentPlayer == 0 ? HeroHitPointBonus : HeroHitPointBonus + ":" + s.Player.Id;
    // Every pending discount, whichever cards it applies to; Cost() decides what applies to a card.
    public int PendingCostReductions(GameState s) => s.LastingEffects.Where(l => l.Kind == LastingKind.CostReduction).Sum(l => l.Amount);
    private bool DiscountMatches(GameState s,LastingEffect l,string id)=>(l.Player is null||l.Player==s.Player.Id)&&(l.Trait is null||HasTrait(s,id,l.Trait))&&(l.CardType is null||l.CardType.Split('|').Contains(Definition(s,id).Type));
    public int Cost(GameState s, string id) => Math.Max(0, Definition(s, id).Cost * (Definition(s,id).CostPerHero ? s.Players.Count : 1) - s.LastingEffects.Where(l=>l.Kind==LastingKind.CostReduction&&DiscountMatches(s,l,id)).Sum(l=>l.Amount)+ModifierSources(s).Sum(source=>Script(s,source).PlayCostModifier(this,s,source,id))+Script(s,id).OwnCostModifier(this,s,id));
    // The cost to play a card onto a chosen target (Iron Man: upgrades on him cost 1 less).
    public int Cost(GameState s, string id, string? target) => target is null ? Cost(s, id) : Math.Max(0, Cost(s, id) + OfCharacter(s,target,()=>ModifierSources(s).Sum(source => Script(s, source).TargetCostModifier(this, s, source, id, target))));
    // The cheapest way to play a card: over its play targets when it needs one.
    internal int MinimumCost(GameState s, string id) => Script(s, id).RequiresPlayTarget && PlayTargets(s, id) is {Count: > 0} targets ? targets.Min(t => Cost(s, id, t)) : Cost(s, id);
    internal static void AddLastingEffect(GameState s, LastingEffect effect) => s.LastingEffects.Add(effect);
    private void CardPaid(GameState s,string id) => s.LastingEffects.RemoveAll(l => l.Until == Expiry.NextPaidCard || l.ConsumeOnPlay&&DiscountMatches(s,l,id));
    private static void EndTurnEffects(GameState s) => s.LastingEffects.RemoveAll(l => l.Until is Expiry.EndOfTurn or Expiry.NextPaidCard);
    private static void EndPhaseEffects(GameState s) => s.LastingEffects.RemoveAll(l => l.Until == Expiry.EndOfPhase);
}
