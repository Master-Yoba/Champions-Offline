using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Psylocke;

internal static class MentalCount
{
    internal static int Controlled(GameEngine e, GameState s) =>
        s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Allies]).Prepend(s.Player.IdentityId)
            .Sum(c => e.Definition(s, c).Resources.Where(r => r.Symbol == "Mental").Sum(r => r.Amount));
}

// 41025 Body Swapped: Give to Betsy Braddock player.
// You cannot flip your Psi-Katana upgrades.
// When Revealed: Flip each of your Psi-Energy upgrades to its Psi-Katana side and exhaust it.
// Alter-Ego Action: Discard 1 Psionic card from your hand -> discard this obligation.
[Card("41025")]
internal sealed class BodySwapped : CardScript
{
    public override bool AbilityExhausts => false;

    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        e.AttachEncounterCard(s, id, s.Player.IdentityId);
        foreach (var u in PsiEnergy.InPlay(s).ToList())
        {
            if (s.Cards[u].DefinitionId == "41002a")
                PsiEnergy.Flip(e, s, u);
            if (s.Cards[u].Ready) Exhaust(s, u);
        }
    }

    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == s.Player.IdentityId &&
        s.Player.Form == Form.AlterEgo &&
        s.Zones[Zone.Hand].Any(c => e.HasTrait(s, c, "Psionic"));

    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var psionic = s.Zones[Zone.Hand].Where(c => e.HasTrait(s, c, "Psionic")).ToList();
        if (psionic.Count == 0) return;
        e.Pause(s, id, "Body Swapped: discard 1 Psionic card from your hand.", psionic.Select(c =>
            (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c), new(EffectKind.Discard, id, id) })).ToList());
    }
}

// 41026 Chimera: Forced Interrupt: When Chimera activates against you, she gets +X SCH and +X ATK
// for this activation. X is the number of [mental] resources on cards you control.
[Card("41026")]
internal sealed class Chimera : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        source == target && stat is Stat.Attack or Stat.Scheme ? MentalCount.Controlled(e, s) : 0;
}

// 41027 Interdimensional Plunder: When Revealed: Place 1 threat here for each upgrade in play.
[Card("41027")]
internal sealed class InterdimensionalPlunder : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var upgrades = Enumerable.Range(0, s.Players.Count).Sum(i => s.ZonesOf(i)[Zone.Upgrades].Count);
        if (upgrades > 0) e.Prepend(s, new Effect(EffectKind.AddThreat, id, id, upgrades));
    }
}

// 41028 Psionic Illusion: Attach to your identity.
// Forced Interrupt: When you attack an enemy, name a resource type, then discard the top card of your deck.
// If that card does not have a resource of the named type, change the target of this attack to a friendly character
// of your choice and discard this card.
[Card("41028")]
internal sealed class PsionicIllusion : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.AttachEncounterCard(s, id, s.Player.IdentityId);

    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == s.Player.IdentityId &&
        ((w.Kind == WindowKind.BasicPower && w.Detail == "attack") ||
         (w.Kind == WindowKind.AbilityAttack) ||
         (w.Kind == WindowKind.EventPlaying && e.HasTrait(s, w.SourceId, "Attack")));

    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        string[] types = ["Energy", "Mental", "Physical", "Wild"];
        e.Pause(s, id, "Psionic Illusion: name a resource type.", types.Select(r =>
            (r, r, new List<Effect> { new(EffectKind.Chosen, id, Detail: "name:" + r) })).ToList());
        return false;
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail is { } d && d.StartsWith("name:", StringComparison.Ordinal))
        {
            var named = d["name:".Length..];
            var discarded = e.DiscardTopOfDeck(s, 1).FirstOrDefault();
            bool matched = discarded is not null && e.Definition(s, discarded).Resources.Any(r => r.Amount > 0 && r.Symbol == named);
            if (matched) return;

            var friendly = GameEngine.FriendlyCharacters(s).ToList();
            if (friendly.Count == 0) { e.Discard(s, id); return; }
            if (friendly.Count == 1)
            {
                RedirectToFriendly(e, s, id, friendly[0]);
                return;
            }
            e.Pause(s, id, "Psionic Illusion: redirect the attack to a friendly character.", friendly.Select(c =>
                (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "redirect") })).ToList());
        }
        else if (effect.Detail == "redirect" && effect.TargetId is {} target)
        {
            RedirectToFriendly(e, s, id, target);
        }
    }

    static void RedirectToFriendly(GameEngine e, GameState s, string id, string target)
    {
        e.Discard(s, id);
        if (GameEngine.PendingWindow(s) is { } w)
        {
            var amount = w.Amount > 0 ? w.Amount : 2;
            w.Cancelled = true;
            e.Prepend(s, [.. GameEngine.AsCharacterPlayer(s, target, new Effect(EffectKind.DamageFriendly, w.SourceId, target, amount))]);
        }
    }
}

// 41029 Telekinetic Dragon: When Revealed: Take X indirect damage, where X is the number of [mental] resources on cards you control.
// If X is 0, this card gains surge.
// Boost: Choose to either spend a [mental] resource or confuse your identity.
[Card("41029")]
internal sealed class TelekineticDragon : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var x = MentalCount.Controlled(e, s);
        if (x == 0) e.Surge(s, id);
        else e.Prepend(s, new Effect(EffectKind.IndirectDamage, id, Amount: x));
    }

    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        var sources = e.SingleResourceSources(s, id, "Mental");
        var options = sources.Select(src => (src.Id, $"Spend {src.Label}",
            new List<Effect> { new(EffectKind.Chosen, id, src.Id, Detail: "spend") })).ToList();
        options.Add(("confuse", "Confuse your identity", [new(EffectKind.Chosen, id, Detail: "confuse")]));
        if (options.Count == 1) { if (!e.HasKeyword(s, s.Player.IdentityId, Keyword.Stalwart)) s.Player.Status.Confused++; }
        else e.Pause(s, id, "Telekinetic Dragon (Boost): spend a Mental resource or confuse your identity.", options);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "spend" && effect.TargetId is {} src)
            e.SpendOne(s, effect.SourceId, src, "Mental");
        else if (!e.HasKeyword(s, s.Player.IdentityId, Keyword.Stalwart))
            s.Player.Status.Confused++;
    }
}
