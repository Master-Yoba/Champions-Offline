using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.TheHood;

// Standard II and Expert II (The Hood insert, "Alternative sets"): used instead of the Standard and Expert sets in any
// scenario requiring them (content/supported.json alternativeSets; GameSetup.AlternativeSets). Shadow of the Past (24053)
// reprints the Core Set's script.

// Formidable Foe. Standard Mode Only. Permanent. Setup. The villain gains steady. (Its other side, Expert Mode Only: each
// enemy gains steady.) One two-sided card: the setup's card quantities put the side of the game's mode in.
[Card("24049a")]
internal sealed class FormidableFoe : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Steady && s.Zones[Zone.Environments].Contains(source) && s.Villains.Any(v => v.CardId == target) ? 1 : 0;
}
[Card("24049b")]
internal sealed class FormidableFoeExpert : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Steady && s.Zones[Zone.Environments].Contains(source) && e.EnemyTargets(s).Contains(target) ? 1 : 0;
}
// Dark Dealings. When Revealed: the villain schemes with +1 SCH. [star] Boost: give the villain 1 additional boost card for
// this activation.
[Card("24050")]
internal sealed class DarkDealings : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, 1, Detail: "scheme"));
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.GiveBoostCard(s, a);
}
// Mob Mentality. When Revealed (Alter-Ego): discard the top 7 cards of the encounter deck; put the first minion discarded
// this way into play engaged with you. (Hero): the villain and each minion engaged with you attack you; surge.
[Card("24051")]
internal sealed class MobMentality : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.AlterEgo)
        {
            var discarded = e.DiscardEncounterCards(s, 7);
            foreach (var c in discarded) Emit(s, "Discard", "Mob Mentality discards " + e.Definition(s, c).Name + ".", c);
            if (discarded.FirstOrDefault(c => s.Cards[c].Zone == Zone.EncounterDiscard && e.Definition(s, c).Type == "minion") is { } minion) e.PutMinionIntoPlay(s, minion);
            return;
        }
        e.Surge(s, id);
        e.Prepend(s, [.. new[] { s.Villain.CardId }.Concat(s.Zones[Zone.Minions].Where(m => GameEngine.EngagedWithYou(s, m))).Select(enemy => new Effect(EffectKind.Activate, enemy, id, Detail: "attack"))]);
    }
}
// Overwhelming Force. When Revealed: discard the highest-cost upgrade or support you control (you choose among a tie); if
// none was discarded, this card gains surge. [star] Boost: give the villain 1 additional boost card for this activation.
[Card("24052")]
internal sealed class OverwhelmingForce : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var cards = s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Where(c => Controls(s, c) && !e.Definition(s, c).Rules.Has(Keyword.Permanent)).ToList();
        if (cards.Count == 0) { e.Surge(s, id); return; }
        var highest = cards.Max(c => Math.Max(0, e.Definition(s, c).Cost));
        e.Pause(s, id, "Overwhelming Force: discard your highest-cost upgrade or support.",
            cards.Where(c => Math.Max(0, e.Definition(s, c).Cost) == highest).Select(c => (c, e.TargetName(s, c), new List<Effect> { new(EffectKind.Discard, id, c) })).ToList());
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.GiveBoostCard(s, a);
}
// Total Annihilation. Surge. When Revealed (Hero): the villain attacks you; that attack gains overkill. [star] Boost: if
// the villain is attacking, this attack gains overkill.
[Card("24054")]
internal sealed class TotalAnnihilation : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.Hero) e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack-overkill"));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (a.Attack && s.Villains.Any(v => v.CardId == a.EnemyId)) a.Overkill = true;
    }
}
// Cruel Intentions. Peril. Surge. When Revealed: deal each player 1 facedown encounter card; give the villain 1 facedown
// boost card. [star] Boost: deal yourself 1 facedown encounter card.
[Card("24029")]
internal sealed class CruelIntentions : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        // Each deal can pause for an interrupt. Draw the boost only after all deals resolve.
        e.Prepend(s,[.. GameEngine.PlayerOrder(s).Select(p=>new Effect(EffectKind.DealEncounters,id,p.Id)),
            new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;
        e.GiveFacedownBoost(s);
        Emit(s, "Deal", "Cruel Intentions deals each player a facedown encounter card and gives the villain a facedown boost card.", id);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.DealEncounter(s);
}
// Ruination. Incite 1. Peril. When Revealed: discard from the encounter deck until a side scheme is discarded; reveal it;
// then place 2 threat on each scheme in play (the one revealed included).
[Card("24030")]
internal sealed class Ruination : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var then = new Effect(EffectKind.Chosen, id, Detail: "threat");
        if (e.DiscardUntil(s, d => d.Type == "side_scheme") is { } scheme) e.Prepend(s, new Effect(EffectKind.RevealCard, scheme), then); else e.Prepend(s, then);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "threat") { base.HandleEffect(e, s, effect); return; }
        e.Prepend(s, [.. GameEngine.MainSchemes(s).Select(m => m.CardId).Concat(s.Zones[Zone.SideSchemes]).Select(t => new Effect(EffectKind.AddThreat, effect.SourceId, t, 2))]);
    }
}
// Seek and Destroy. Incite 1. Peril. When Revealed: search the encounter deck, discard pile and set-aside area for your
// nemesis minion and put it into play engaged with you; shuffle the encounter deck.
[Card("24031")]
internal sealed class SeekAndDestroy : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var nemesis = e.Identity(s).NemesisSet;
        var minion = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Concat(s.Zones[Zone.SetAside])
            .FirstOrDefault(c => e.Definition(s, c).SetCode == nemesis && e.Definition(s, c).Type == "minion");
        if (minion is not null) e.PutMinionIntoPlay(s, minion);
        Shuffle(s, Zone.EncounterDeck, e.Rng);
    }
}
// Slug It Out. Peril. Surge. When Revealed: exhaust your identity; take 2 damage. [star] Boost: deal 1 damage to each
// character you control; give the villain 1 additional boost card for this activation.
[Card("24032")]
internal sealed class SlugItOut : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Cards[s.Player.IdentityId].Ready) Exhaust(s, s.Player.IdentityId);
        e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        e.Prepend(s, [.. s.Zones[Zone.Allies].Where(c => Controls(s, c)).Prepend(s.Player.IdentityId).Select(c => new Effect(EffectKind.DamageFriendly, id, c, 1))]);
        e.GiveBoostCard(s, a);
    }
}
