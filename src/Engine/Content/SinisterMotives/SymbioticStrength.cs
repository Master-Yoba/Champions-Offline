using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.GreenGoblin;
namespace MarvelChampions.Local.Engine.Content.SinisterMotives;

// The Symbiotic Strength modular set (Sinister Motives): required with Venom and Venom Goblin, a modular set elsewhere.

// Improvised Weapons (amplify icon). Attach to the villain. Hero Action: spend [mental][physical][energy] resources → discard
// this card.
[Card("27164")]
internal sealed class ImprovisedWeapons : RemoveAttachment
{
    protected override string Symbols => "Mental,Physical,Energy";
}
// Violent Tendencies. Attach to the villain. Forced Response: after attached villain takes any amount of damage from an
// attack, give it 1 facedown boost card. If that attack dealt 3 or more damage to it, discard this card.
[Card("27165")]
internal sealed class ViolentTendencies : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyDamaged || !ev.Attack || ev.Amount <= 0 || !s.Zones[Zone.Attachments].Contains(id) || ev.TargetId != s.Cards[id].AttachedTo) yield break;
        var dealt = Math.Max(ev.Dealt, ev.Amount);
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            e.GiveFacedownBoost(s); Emit(s, "Boost", "Violent Tendencies gives the villain 1 facedown boost card.", id);
            if (dealt >= 3 && s.Zones[Zone.Attachments].Contains(id)) { e.Discard(s, id); Emit(s, "Discard", "Violent Tendencies is discarded: that attack dealt 3 or more damage.", id); }
        });
    }
}
// Webbed Up. Attach to your identity. Forced Interrupt: when your hero would attack, discard Webbed Up instead; then you are
// stunned (an attack event is cancelled, a basic attack too). A stunned hero's attack only removes the stun and leaves it
// attached (status cards first, as for Counterspell). [star] Boost: you are stunned; if you already are, take 2 damage.
[Card("27166")]
internal sealed class WebbedUpAttachment : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Player.IdentityId;
    public override bool CancelsHeroAttacks => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (s.Player.Status.Stunned > 0) { e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2)); Emit(s, "Boost", "Webbed Up: already stunned, so 2 damage.", id); return; }
        s.Player.Status.Stunned = 1; Emit(s, "Status", "Webbed Up: you are stunned.", id);
    }
}
// Enraged Symbiote (Symbiotic Strength's; not Venom's nemesis minion). Guard. Patrol. [star] Boost: put it into play engaged
// with you.
[Card("27167")]
internal sealed class EnragedSymbioteMinion : CardScript
{
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => e.PutMinionIntoPlay(s, id);
}
// Swinging Assault. When Revealed (Alter-Ego): change to hero form; the villain attacks you. (Hero): the villain attacks you;
// give it 1 additional boost card for that activation.
[Card("27168")]
internal sealed class SwingingAssault : CardScript
{
    const string Extra = "internal:extra-boost";
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        if (s.Player.Form == Form.AlterEgo) e.SetForm(s, Form.Hero); else s.Cards[id].Counters[Extra] = 1;
        e.Prepend(s, new Effect(EffectKind.Activate, s.Villain.CardId, id, Detail: "attack"));
    }
    public override void OnActivationStarted(GameEngine e, GameState s, string id, Activation a) { if (s.Cards[id].Counters.Remove(Extra)) e.GiveBoostCard(s, a); }
}
// Unstable Sentience. Surge. When Revealed: give the villain 1 facedown boost card. [star] Boost: if this activation is an
// attack, this card gets +2 boost icons and the attack gains overkill.
[Card("27169")]
internal sealed class UnstableSentience : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) { e.GiveFacedownBoost(s); Emit(s, "Boost", "Unstable Sentience gives the villain 1 facedown boost card.", id); }
    public override int BoostIconBonus(GameEngine e, GameState s, string id) => s.Activation is { Attack: true } a && a.BoostIds.Contains(id) ? 2 : 0;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) { if (a.Attack) a.Overkill = true; }
}
