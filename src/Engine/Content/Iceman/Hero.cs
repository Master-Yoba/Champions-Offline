using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Iceman;

// Iceman's kit: the identity, his six set-aside Frostbite copies and the shared attach/melt helpers (C20.1).
internal static class Frostbite
{
    internal const string Code = "46002";
    // A copy attached during an activation survives it (FFG ruling 199): the marker is set at attach time and the
    // first EnemyAttacked/EnemySchemed consumes it instead of melting the copy.
    internal const string Grace = "internal:frostbite-grace";
    // The pool: the copies in the shared set-aside zone (MCDG #1297 returns melted copies there).
    internal static List<string> Pool(GameState s) => s.Zones[Zone.SetAside].Where(id => s.Cards[id].DefinitionId == Code).ToList();
    internal static bool On(GameState s, string enemy) =>
        s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Attachments]).Any(a => s.Cards[a].AttachedTo == enemy && s.Cards[a].DefinitionId == Code);
    // "Attach a set-aside copy of Frostbite to [an enemy]": one copy from the pool, or nothing when the pool is empty
    // (then no attachment, no FrostbiteAttached event, and Cryokinetic Perception does not answer).
    internal static bool Accepts(GameEngine e, GameState s, string enemy) =>
        !GameEngine.Script(s, enemy).RefusesPlayerAttachments(e, s, enemy);
    internal static bool Attach(GameEngine e, GameState s, string enemy, string source)
    {
        if (!e.EnemyTargets(s).Contains(enemy) || !Accepts(e, s, enemy) || Pool(s).FirstOrDefault() is not {} copy) return false;
        Move(s, copy, Zone.Upgrades);
        s.Cards[copy].AttachedTo = enemy;
        s.Cards[copy].Ready = true;
        if (s.Activation is { } a && a.EnemyId == enemy) s.Cards[copy].Counters[Grace] = 1;
        Emit(s, "Attach", $"Attached {e.Definition(s, copy).Name} to {e.TargetName(s, enemy)}.", copy, enemy);
        e.QueueTriggers(s, e.CollectTriggers(s, new(EventKind.FrostbiteAttached, source, enemy)), prepend: true);
        return true;
    }
    // "After attached enemy activates ... set this card aside": the grace marker first (ruling 199), then the move.
    internal static void Melt(GameEngine e, GameState s, string id, bool consumeGrace)
    {
        if (consumeGrace && s.Cards[id].Counters.Remove(Grace)) { Emit(s, "Frostbite", $"{e.Definition(s, id).Name} survives the activation it was attached during.", id); return; }
        Move(s, id, Zone.SetAside);
        s.Cards[id].AttachedTo = null;
        s.Cards[id].Counters.Clear();
        s.Cards[id].Damage = 0;
        s.Cards[id].Status = new();
        Emit(s, "SetAside", $"{e.Definition(s, id).Name} is set aside.", id);
    }
}

// 46001a Iceman: "Freeze!" — Interrupt: when Iceman makes a basic attack or defense against an enemy, attach a
// set-aside copy of Frostbite to that enemy. The window continues afterwards, so Surprise Move may still check the
// attached upgrade (FFG ruling 209).
[Card("46001a")]
internal sealed class IcemanHero : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        id == s.Player.IdentityId && s.Player.Form == Form.Hero && Frostbite.Pool(s).Count > 0 &&
        (w.Kind == WindowKind.BasicPower && w.Detail == "attack" && Frostbite.Accepts(e, s, w.TargetId) ||
         w.Kind == WindowKind.HeroDefending && s.Activation?.DefenderId == id && Frostbite.Accepts(e, s, w.SourceId));

    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var enemy = w.Kind == WindowKind.BasicPower ? w.TargetId : w.SourceId;
        Frostbite.Attach(e, s, enemy, id);
        return false;
    }
}

// 46001b Bobby Drake: begins the game with six Frostbite upgrades set aside. Cool Off — Response: after you change to
// this form, shuffle 1 [Ice] card from your discard pile into your deck for each copy of Frostbite in play.
[Card("46001b")]
internal sealed class BobbyDrake : CardScript
{
    public override void SetupBeforeDraw(GameEngine e, GameState s, string id)
    {
        foreach (var c in s.Zones[Zone.PlayerDeck].Where(c => s.Cards[c].DefinitionId == Frostbite.Code).ToList())
            Move(s, c, Zone.SetAside);
    }

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        // "After you change to this form": the response belongs to the Bobby Drake player in alter-ego form.
        if (ev.Kind != EventKind.FormChanged || s.Player.Form != Form.AlterEgo || id != s.Player.IdentityId) yield break;
        var copies = s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Attachments]).Count(a => s.Cards[a].DefinitionId == Frostbite.Code);
        if (copies == 0 || !s.Zones[Zone.PlayerDiscard].Any(c => e.HasTrait(s, c, "Ice"))) yield break;
        yield return new(id, AbilityType.Response, Effects: [new(EffectKind.Chosen, id, Amount: copies, Detail: "cool-off")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "cool-off")
        {
            s.Cards[id].Counters["internal:cool-off"] = effect.Amount;
            OfferShuffle(e, s, id);
            return;
        }
        if (effect.Detail != "cool-off-shuffle" || effect.TargetId is not {} card) return;
        Move(s, card, Zone.PlayerDeck);
        Shuffle(s, Zone.PlayerDeck, e.Rng);
        Emit(s, "Shuffle", $"Shuffled {e.Definition(s, card).Name} into deck.", card);
        s.Cards[id].Counters["internal:cool-off"]--;
        OfferShuffle(e, s, id);
    }

    // One shuffle per remaining copy, stopping when the copies or the Ice cards run out.
    private void OfferShuffle(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].Counters.GetValueOrDefault("internal:cool-off") <= 0) { s.Cards[id].Counters.Remove("internal:cool-off"); return; }
        var ice = s.Zones[Zone.PlayerDiscard].Where(c => e.HasTrait(s, c, "Ice")).ToList();
        if (ice.Count == 0) { s.Cards[id].Counters.Remove("internal:cool-off"); return; }
        if (ice.Count == 1) { HandleEffect(e, s, new(EffectKind.Chosen, id, ice[0], Detail: "cool-off-shuffle")); return; }
        e.Pause(s, id, "Cool Off: shuffle an Ice card into your deck.",
            ice.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "cool-off-shuffle") })).ToList());
    }
}

// 46002 Frostbite: Permanent. Attached enemy gets -1 SCH and -1 ATK. Forced Response: after attached enemy activates
// or leaves play, set this card aside. The leaving-play half is the engine's LeavePlayWithHost helper.
[Card(Frostbite.Code)]
internal sealed class FrostbiteCard : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat is Stat.Attack or Stat.Scheme && s.Cards[source].AttachedTo == target && s.Cards[source].Zone == Zone.Upgrades ? -1 : 0;

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is not (EventKind.EnemyAttacked or EventKind.EnemySchemed) || ev.SourceId != s.Cards[id].AttachedTo) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () => Frostbite.Melt(e, s, id, true));
    }

    public override bool SetAsideWhenHostLeaves(GameEngine e, GameState s, string id) => s.Cards[id].AttachedTo is not null;
}