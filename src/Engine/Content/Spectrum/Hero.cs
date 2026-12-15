using MarvelChampions.Local.Engine.Content.GreenGoblin;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Spectrum;

// Spectrum / Monica Rambeau (The Mad Titan's Shadow, C10.6). Additional forms (rulebook p. 2): her three energy form upgrades
// begin the game in play facedown (Monica's Setup, before the opening hand: the Permanent cards are never in the deck); the
// faceup one is her energy form. Changing energy form turns the current one facedown and another faceup: it does not use the
// once-per-turn change of form, but it is a change of form for "after you change form" (Moxie, Ready to Rumble), through the
// FormChanged window with an EnergyForm detail. A facedown energy form has no constant ability or response.
internal static class EnergyForms
{
    public const string Gamma = "21002", Photon = "21003", Pulsar = "21004", LossOfControl = "21026";
    public static readonly string[] Codes = [Gamma, Photon, Pulsar];
    public static List<string> Cards(GameState s) => s.Zones[Zone.Upgrades].Where(c => Codes.Contains(s.Cards[c].DefinitionId) && Controls(s, c)).ToList();
    public static bool FaceUp(GameState s, string id) => !s.Cards[id].Counters.ContainsKey(GameEngine.FacedownCounter);
    public static string? Current(GameState s) => Cards(s).FirstOrDefault(c => FaceUp(s, c));
    public static bool In(GameState s, string code) => Current(s) is { } c && s.Cards[c].DefinitionId == code;
    public static string? Card(GameState s, string code) => Cards(s).FirstOrDefault(c => s.Cards[c].DefinitionId == code);
    // Loss of Control: you cannot change energy forms (none flips faceup either: FFG ruling 177).
    public static bool Blocked(GameState s) => s.Zones[Zone.Supports].Any(c => s.Cards[c].DefinitionId == LossOfControl);
    // Change to this energy form. Returns the after window to queue once the whole ability has resolved, or null when nothing
    // changed (already in it, or blocked).
    public static Effect? ChangeTo(GameEngine e, GameState s, string form, string source)
    {
        if (Blocked(s)) { Emit(s, "EnergyForm", "Loss of Control: Spectrum cannot change energy forms.", source); return null; }
        var current = Current(s);
        if (current == form) return null;
        if (current is not null) s.Cards[current].Counters[GameEngine.FacedownCounter] = 1;
        s.Cards[form].Counters.Remove(GameEngine.FacedownCounter);
        Emit(s, "EnergyForm", "Spectrum changes to " + e.Definition(s, form).Name + " energy form.", form);
        return new Effect(EffectKind.AfterWindow, s.Player.IdentityId, s.Player.IdentityId, Detail: nameof(WindowKind.FormChanged) + "|" + GameEngine.EnergyFormDetail + form);
    }
    // "Change energy forms": choose another energy form (a facedown one) to change to.
    public static void Choose(GameEngine e, GameState s, string source, string prompt)
    {
        if (Blocked(s)) { Emit(s, "EnergyForm", "Loss of Control: Spectrum cannot change energy forms.", source); return; }
        var choices = Cards(s).Where(c => !FaceUp(s, c)).ToList();
        if (choices.Count > 0) e.Pause(s, source, prompt, choices.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, c, Detail: "become") })).ToList());
    }
}
// Spectrum. Energy Transformation — Forced Response: after you change to this form, choose a facedown energy form upgrade →
// flip it faceup to change to that energy form.
[Card("21001a")]
internal sealed class SpectrumHero : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.FormChanged || ev.Amount != 0 || ev.SourceId != id || s.Player.Form != Form.Hero) yield break;
        yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Chosen, id, Detail: "transform")]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) =>
        EnergyForms.Choose(e, s, effect.SourceId, "Energy Transformation: choose the energy form to change to.");
}
// Monica Rambeau. Setup: put all 3 energy form upgrades into play, facedown. Power Down — Forced Response: after you change to
// this form, turn all your energy form upgrades facedown.
[Card("21001b")]
internal sealed class MonicaRambeau : CardScript
{
    public override void SetupBeforeDraw(GameEngine e, GameState s, string id)
    {
        foreach (var form in s.Zones[Zone.PlayerDeck].Where(c => EnergyForms.Codes.Contains(s.Cards[c].DefinitionId)).ToList())
        {
            Move(s, form, Zone.Upgrades); s.Cards[form].Ready = true; s.Cards[form].Counters[GameEngine.FacedownCounter] = 1; e.EntersPlay(s, form);
            Emit(s, "Setup", e.Definition(s, form).Name + " begins the game in play, facedown.", form);
        }
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.FormChanged || ev.Amount != 0 || ev.SourceId != id || s.Player.Form != Form.AlterEgo) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            foreach (var form in EnergyForms.Cards(s)) s.Cards[form].Counters[GameEngine.FacedownCounter] = 1;
            Emit(s, "EnergyForm", "Power Down: Spectrum's energy forms turn facedown.", id);
        });
    }
}
// Gamma, Photon, Pulsar. Energy form. Permanent. Spectrum gets +2 ATK / THW / DEF. Hero Response: after you change to this
// form, deal 1 damage to an enemy / remove 1 threat from a scheme / heal 1 damage from Spectrum.
internal abstract class EnergyForm : CardScript
{
    protected abstract Stat Boosted { get; }
    protected abstract bool CanRespond(GameEngine e, GameState s, string id);
    protected abstract void Respond(GameEngine e, GameState s, string id);
    protected abstract string Offer { get; }
    static bool Active(GameState s, string id) => s.Zones[Zone.Upgrades].Contains(id) && EnergyForms.FaceUp(s, id);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Boosted && Active(s, source) && s.Players.FirstOrDefault(p => p.Id == (s.Cards[source].ControllerId ?? s.Cards[source].OwnerId))?.IdentityId == target ? 2 : 0;
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.FormChanged && w.Detail == GameEngine.EnergyFormDetail + id && s.Player.Form == Form.Hero && Active(s, id) && Controls(s, id) && CanRespond(e, s, id);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w) { Respond(e, s, id); return false; }
    public override CardPresentation Presentation => new(OfferDescription: Offer);
    // "become": a chosen change to this energy form ("change energy forms").
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "become" && EnergyForms.ChangeTo(e, s, effect.SourceId, effect.SourceId) is { } after) e.Prepend(s, after);
    }
}
[Card(EnergyForms.Gamma)]
internal sealed class Gamma : EnergyForm
{
    protected override Stat Boosted => Stat.Attack;
    protected override string Offer => "Gamma: deal 1 damage to an enemy.";
    protected override bool CanRespond(GameEngine e, GameState s, string id) => e.EnemyTargets(s).Count > 0;
    protected override void Respond(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 1, Detail: "damage"));
}
[Card(EnergyForms.Photon)]
internal sealed class Photon : EnergyForm
{
    protected override Stat Boosted => Stat.Thwart;
    protected override string Offer => "Photon: remove 1 threat from a scheme.";
    protected override bool CanRespond(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Count > 0;
    protected override void Respond(GameEngine e, GameState s, string id) => e.Prepend(s, new Effect(EffectKind.Target, id, Amount: 1, Detail: "scheme"));
}
[Card(EnergyForms.Pulsar)]
internal sealed class Pulsar : EnergyForm
{
    protected override Stat Boosted => Stat.Defense;
    protected override string Offer => "Pulsar: heal 1 damage from Spectrum.";
    protected override bool CanRespond(GameEngine e, GameState s, string id) => s.Player.Health < s.Player.MaxHealth;
    protected override void Respond(GameEngine e, GameState s, string id) => e.Heal(s, s.Player.IdentityId, 1);
}
// Blue Marvel. Hero Response: after Blue Marvel enters play, change energy forms.
[Card("21005")]
internal sealed class BlueMarvel : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.SourceId != id || s.Player.Form != Form.Hero || EnergyForms.Blocked(s) || !EnergyForms.Cards(s).Any(c => !EnergyForms.FaceUp(s, c))) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Blue Marvel: change energy forms?", "change", "Change energy forms"), Effects: [new(EffectKind.Chosen, id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => EnergyForms.Choose(e, s, effect.SourceId, "Blue Marvel: choose the energy form to change to.");
}
// Energy Duplication. Hero Resource: exhaust Energy Duplication → generate the printed resource on your faceup energy form.
[Card("21006")]
internal sealed class EnergyDuplication : CardScript
{
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) && EnergyForms.Current(s) is { } form ? e.Definition(s, form).Resources.Select(r => r.Symbol) : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
}
// Gamma Blast. Hero Action (attack): change to Gamma energy form and deal 7 damage to an enemy; already in Gamma, this attack
// gains overkill. Gamma's response follows the whole first sentence (FFG ruling, December 2023).
[Card("21007")]
internal sealed class GammaBlast : CoreSet.AttackEvent
{
    public GammaBlast() : base(7) { }
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var already = EnergyForms.In(s, EnergyForms.Gamma);
        var after = EnergyForms.Card(s, EnergyForms.Gamma) is { } gamma ? EnergyForms.ChangeTo(e, s, gamma, id) : null;
        if (s.Player.Status.Stunned > 0) { s.Player.Status.Stunned--; Emit(s, "Status", "Stunned replaced the attack.", id); }
        else e.QueueTarget(s, id, EffectKind.Damage, 7, already ? "attack-overkill" : "attack", target);
        if (after is not null) s.Queue.Add(after);
    }
}
// Photon Speed. Hero Action (thwart): change to Photon energy form and remove 4 threat from a scheme; already in Photon, this
// thwart ignores crisis icons.
[Card("21008")]
internal sealed class PhotonSpeed : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id).Count > 0 || s.Player.Status.Confused > 0;
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var already = EnergyForms.In(s, EnergyForms.Photon);
        var after = EnergyForms.Card(s, EnergyForms.Photon) is { } photon ? EnergyForms.ChangeTo(e, s, photon, id) : null;
        if (s.Player.Status.Confused > 0) { s.Player.Status.Confused--; Emit(s, "Status", "Confused replaced the thwart.", id); }
        else
        {
            if (already) s.Cards[id].Counters[GameEngine.IgnoreCrisis] = 1;
            s.Queue.Add(new(EffectKind.Target, id, Amount: 4, Detail: "scheme"));
            s.Queue.Add(new(EffectKind.Chosen, id, Detail: "done"));
        }
        if (after is not null) s.Queue.Add(after);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => s.Cards[effect.SourceId].Counters.Remove(GameEngine.IgnoreCrisis);
}
// Pulsar Shield. Hero Interrupt (defense): when Spectrum defends, change to Pulsar energy form and ready Spectrum; already in
// Pulsar, she gains retaliate 1 until the end of the phase. (Her DEF is used once: FFG ruling 96.)
[Card("21009")]
internal sealed class PulsarShield : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) => w.Kind == WindowKind.HeroDefending && s.Player.Form == Form.Hero;
    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var already = EnergyForms.In(s, EnergyForms.Pulsar);
        var after = EnergyForms.Card(s, EnergyForms.Pulsar) is { } pulsar ? EnergyForms.ChangeTo(e, s, pulsar, id) : null;
        Ready(s, s.Player.IdentityId);
        if (already) { s.LastingEffects.Add(new(LastingKind.Ability, id, 1, Expiry.EndOfPhase, s.Player.IdentityId)); Emit(s, "Keyword", "Pulsar Shield: Spectrum gains retaliate 1 until the end of the phase.", id); }
        Emit(s, "Interrupt", "Pulsar Shield readies Spectrum.", id);
        if (after is not null) w.After.Add(after);
        return false;
    }
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && s.LastingEffects.Any(l => l.SourceId == source && l.Kind == LastingKind.Ability && l.TargetId == target) ? 1 : 0;
}
// Speed of Light. Hero Action: change energy forms and draw 1 card.
[Card("21010")]
internal sealed class SpeedOfLight : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        EnergyForms.Choose(e, s, id, "Speed of Light: choose the energy form to change to.");
        s.Queue.Add(new(EffectKind.Draw, id, Amount: 1));
    }
}
// Loss of Control (obligation). Give to the Monica Rambeau player. It stays in their play area: you cannot change energy
// forms. Alter-Ego Action: exhaust Monica Rambeau → remove Loss of Control from the game.
[Card(EnergyForms.LossOfControl)]
internal sealed class LossOfControl : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        Move(s, id, Zone.Supports); s.Cards[id].Ready = true; e.EntersPlay(s, id);
        Emit(s, "Obligation", "Loss of Control stays in your play area: Spectrum cannot change energy forms.", id);
    }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) => s.Player.Form == Form.AlterEgo && s.Zones[Zone.Supports].Contains(id) && s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Exhaust(s, s.Player.IdentityId); Move(s, id, Zone.Removed);
        Emit(s, "Obligation", "Monica Rambeau exhausts: Loss of Control is removed from the game.", id);
    }
    public override string AbilityDescription(GameEngine e, GameState s, string id, int index) => "Exhaust Monica Rambeau → remove Loss of Control from the game";
}
// Radioactive Man. [star] Forced Response: after he activates against you, deal 1 damage to each character you control.
// [star] Boost: the same.
[Card("21027")]
internal sealed class RadioactiveMan : CardScript
{
    static void Irradiate(GameEngine e, GameState s, string id) =>
        e.Prepend(s, [.. s.Zones[Zone.Identity].Concat(s.Zones[Zone.Allies]).Where(c => Controls(s, c) || c == s.Player.IdentityId).Select(c => new Effect(EffectKind.DamageFriendly, id, c, 1))]);
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed && ev.SourceId == id && s.Zones[Zone.Minions].Contains(id))
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => Irradiate(e, s, id));
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) => Irradiate(e, s, id);
}
// Reactor Meltdown. When Defeated: deal 1 damage to each friendly character in play.
[Card("21028")]
internal sealed class ReactorMeltdown : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => e.Prepend(s, [.. GameEngine.FriendlyCharacters(s).SelectMany(c => GameEngine.AsCharacterPlayer(s, c, new Effect(EffectKind.DamageFriendly, id, c, 1)))]));
    }
}
// Sap Power. Attach to your identity. Forced Response: after your turn ends, take 1 damage. Alter-Ego Action: spend
// [energy][energy] → discard this card.
[Card("21029")]
internal sealed class SapPower : RemoveAttachment
{
    protected override string Symbols => "Energy,Energy";
    protected override bool FormAllowed(GameState s) => s.Player.Form == Form.AlterEgo;
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Player.IdentityId;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerTurnEnded && s.Zones[Zone.Attachments].Contains(id) && s.Cards[id].AttachedTo == s.Player.IdentityId)
            yield return new(id, AbilityType.ForcedResponse, Resolve: () => { Emit(s, "Damage", "Sap Power: you take 1 damage.", id); e.Prepend(s, new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 1)); });
    }
}
// Radioactive Blast. When Revealed (Alter-Ego): place 2 threat on the main scheme. (Hero): take 2 damage.
[Card("21030")]
internal sealed class RadioactiveBlast : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id) =>
        e.Prepend(s, s.Player.Form == Form.Hero ? new Effect(EffectKind.DamageFriendly, id, s.Player.IdentityId, 2) : new Effect(EffectKind.AddThreat, id, s.MainScheme.CardId, 2));
}
