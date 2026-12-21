using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Iceman;

// Iceman's Aggression/basic cards and the signature supports and upgrades (C20.1).

// 46003 Snow Clone: Cannot have upgrades attached (an encounter attachment can still go on it). Its consequential
// damage (attack_cost 1) is reduced by 1 after it attacks an enemy with Frostbite attached; the amount is fixed when
// the attack is made, so a defeating attack keeps the reduction although the Frostbite is gone by then (FFG ruling
// February 8 2026 / Q38 = A, last known information).
[Card("46003")]
internal sealed class SnowClone : CardScript
{
    public override bool RefusesPlayerAttachments(GameEngine e, GameState s, string id) => true;
    public override int ExtraAttackConsequence(GameState s, string id, string enemy) => Frostbite.On(s, enemy) ? -1 : 0;
}

// 46004 Power Belt: You get +3 hit points. Hero Resource: exhaust -> generate a [wild] resource for an [Ice] card.
[Card("46004")]
internal sealed class PowerBelt : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.HitPoints && target == s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(source) ? 3 : 0;
    public override bool ResourceFor(GameEngine e, GameState s, string id, string? payingFor) =>
        payingFor is {} card && e.HasTrait(s, card, "Ice");
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id) => Exhaust(s, id);
    public override CardPresentation Presentation => new(ResourceAbility: new("Wild", "Exhaust: generate a wild resource for an Ice card.", "Requires hero form and a ready Power Belt."));
}

// 46005 Cryokinetic Perception: Hero Response: after you resolve your "Freeze!" ability, exhaust -> draw 1 card; if
// that card has the Ice trait, ready Iceman. The FrostbiteAttached event names the card that caused the attachment;
// only Iceman's own "Freeze!" has the identity as its source, so this answers "Freeze!" and nothing else.
[Card("46005")]
internal sealed class CryokineticPerception : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.FrostbiteAttached || ev.SourceId != s.Player.IdentityId || !s.Zones[Zone.Upgrades].Contains(id)) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Cryokinetic Perception: exhaust to draw 1 card?", "cryo", "Draw 1 card"), Effects: [new(EffectKind.Chosen, id, Detail: "cryo")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail != "cryo" || !s.Zones[Zone.Upgrades].Contains(id) || !s.Cards[id].Ready) return;
        Exhaust(s, id);
        var before = s.Zones[Zone.Hand].ToHashSet();
        e.DrawCards(s, 1);
        if (s.Zones[Zone.Hand].Except(before).FirstOrDefault() is {} drawn && e.HasTrait(s, drawn, "Ice"))
        {
            Ready(s, s.Player.IdentityId);
            Emit(s, "Ready", $"Cryokinetic Perception readied Iceman: {e.Definition(s, drawn).Name} has the Ice trait.", id);
        }
    }
}

// 46006 Ice Slide: Iceman gets +1 THW, +1 ATK and +1 DEF and gains the Aerial trait (the printed text has no form
// restriction). Forced Response: after you change to alter-ego form, shuffle this card into your deck.
[Card("46006")]
internal sealed class IceSlide : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target == s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(source) && stat is Stat.Thwart or Stat.Attack or Stat.Defense ? 1 : 0;
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target) =>
        target == s.Player.IdentityId && s.Zones[Zone.Upgrades].Contains(source) ? ["Aerial"] : [];

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.FormChanged || ev.SourceId != s.Player.IdentityId || s.Player.Form != Form.AlterEgo || !s.Zones[Zone.Upgrades].Contains(id)) yield break;
        yield return new(id, AbilityType.ForcedResponse, Resolve: () =>
        {
            Move(s, id, Zone.PlayerDeck);
            Shuffle(s, Zone.PlayerDeck, e.Rng);
            Emit(s, "Shuffle", $"Shuffled {e.Definition(s, id).Name} into deck.", id);
        });
    }
}

// 46007 Frozen Solid: Hero form only. Attach to an enemy. Max 1 per enemy. Forced Interrupt: when attached enemy would
// activate, discard Frozen Solid instead; then attach a set-aside copy of Frostbite to that enemy. The cancelled
// activation never happens, so nothing answers "after it activates".
[Card("46007")]
internal sealed class FrozenSolid : EnemyUpgrade
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        e.EnemyTargets(s).Where(t => !s.Cards.Values.Any(u => u.Id != id && u.AttachedTo == t && u.DefinitionId == "46007")).ToList();

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyWouldActivate || ev.SourceId != s.Cards[id].AttachedTo) yield break;
        yield return new(id, AbilityType.ForcedInterrupt, Replaces: true, Resolve: () =>
        {
            var enemy = ev.SourceId!;
            Emit(s, "Prevent", $"Frozen Solid is discarded instead of {e.TargetName(s, enemy)}'s activation.", id);
            e.Discard(s, id);
            Frostbite.Attach(e, s, enemy, id);
        });
    }
}

// 46008 Ice Wall: Forced Interrupt: when an identity would take any amount of damage from an enemy attack, place that
// damage here instead; then, at 8 or more damage, discard Ice Wall and attach a set-aside copy of Frostbite to the
// enemy that just attacked. Resolve the attachment as the support's controller.
[Card("46008")]
internal sealed class IceWall : CardScript
{
    public override bool SharedSupportModifiers => true;
    public override int PreventEnemyAttackDamage(GameEngine e, GameState s, string id, string enemy, int amount)
    {
        if (amount <= 0 || s.Cards[id].Zone != Zone.Supports) return 0;
        var controller = PlayerIndex(s, s.Cards[id].ControllerId ?? s.Cards[id].OwnerId);
        if (controller is {} player && player != s.CurrentPlayer)
            return AsPlayer(s, player, () => PreventEnemyAttackDamage(e, s, id, enemy, amount));
        s.Cards[id].Damage += amount;
        Emit(s, "Prevent", $"Ice Wall takes {amount} damage instead ({s.Cards[id].Damage} damage here).", id, enemy, amount);
        if (s.Cards[id].Damage >= 8)
        {
            Emit(s, "Prevent", "Ice Wall is discarded with 8 or more damage.", id);
            e.Discard(s, id);
            Frostbite.Attach(e, s, enemy, id);
        }
        return amount;
    }
}

// 46009 Arctic Attack: Hero Action (attack): choose a bullet — 4 damage and a Frostbite, or 6 damage to an enemy with
// Frostbite attached. The first bullet attaches before its damage checks defeat (FFG ruling 204).
[Card("46009")]
internal sealed class ArcticAttack : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var options = new List<(string, string, List<Effect>)>();
        foreach (var enemy in e.EnemyTargets(s, true))
        {
            options.Add(("a4:" + enemy, $"Deal 4 damage to {e.TargetName(s, enemy)} and attach Frostbite",
                [new(EffectKind.Chosen, id, enemy, Detail: "arctic-attach"), new(EffectKind.Damage, id, enemy, 4, Detail: "attack")]));
            if (Frostbite.On(s, enemy))
                options.Add(("a6:" + enemy, $"Deal 6 damage to {e.TargetName(s, enemy)} (Frostbite attached)",
                    [new(EffectKind.Damage, id, enemy, 6, Detail: "attack")]));
        }
        if (options.Count == 0) return;
        if (options.Count == 1) { e.Prepend(s, options[0].Item3.ToArray()); return; }
        e.Pause(s, id, e.Definition(s, id).Name + ": choose.", options.Select(o => (o.Item1, o.Item2, o.Item3)).ToList());
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "arctic-attach" && effect.TargetId is {} enemy) Frostbite.Attach(e, s, enemy, effect.SourceId);
    }
}

// 46010 Ice Blast: Hero Action: choose a player. Attach a set-aside copy of Frostbite to the villain and each minion
// engaged with that player; then deal 3 damage to each enemy with a copy of Frostbite attached (FFG ruling 213: even
// enemies not engaged with the chosen player). Not an "(attack)" event: the damage is plain damage.
[Card("46010")]
internal sealed class IceBlast : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var players = GameEngine.AreaPlayers(s).ToList();
        if (players.Count > 1)
        {
            e.Pause(s, id, e.Definition(s, id).Name + ": choose a player.",
                players.Select(p => (p.Id, e.Definition(s, p.IdentityId).Name, new List<Effect> { new(EffectKind.Chosen, id, p.Id, Detail: "ice-blast") })).ToList());
            return;
        }
        Blast(e, s, id, s.Player.Id);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "ice-blast") Blast(e, s, effect.SourceId, effect.TargetId!);
    }

    private static void Blast(GameEngine e, GameState s, string id, string player)
    {
        var engaged = s.Zones[Zone.Minions].Where(m => GameEngine.EngagedPlayer(s, m).Id == player).ToList();
        if (s.Zones[Zone.Villain].Contains(s.Villain.CardId)) engaged.Insert(0, s.Villain.CardId);
        foreach (var enemy in engaged) Frostbite.Attach(e, s, enemy, id);
        e.Prepend(s, e.EnemyTargets(s).Where(x => Frostbite.On(s, x)).Select(enemy => (Effect)new Effect(EffectKind.Damage, id, enemy, 3)).ToArray());
    }
}

// 46011 Chill Out!: Hero Action (thwart): remove 3 threat from a scheme; attach a set-aside copy of Frostbite to an
// enemy (any player's copy: FFG ruling 216).
[Card("46011")]
internal sealed class ChillOut : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Wasp.Sting.Confused(s, id)) return;
        e.QueueTarget(s, id, EffectKind.Target, 3, "scheme");
        s.Queue.Add(new(EffectKind.Chosen, id, Detail: "chill-attach"));
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "chill-attach-done" && effect.TargetId is {} selected) { Frostbite.Attach(e, s, selected, effect.SourceId); return; }
        if (effect.Detail != "chill-attach" || Frostbite.Pool(s).Count == 0) return;
        var enemies = e.EnemyTargets(s).Where(t => Frostbite.Accepts(e, s, t)).ToList();
        if (enemies.Count == 0) return;
        if (enemies.Count == 1) { Frostbite.Attach(e, s, enemies[0], effect.SourceId); return; }
        e.Pause(s, effect.SourceId, "Chill Out!: attach a Frostbite.",
            enemies.Select(x => (x, e.TargetName(s, x), new List<Effect> { new(EffectKind.Chosen, effect.SourceId, x, Detail: "chill-attach-done") })).ToList());
    }
}

// 46012 Shark-Girl: while Shark-Girl is attacking an enemy, she gets +1 ATK for each upgrade attached to that enemy.
[Card("46012")]
internal sealed class SharkGirl : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && source == target && s.Zones[Zone.Allies].Contains(source) && s.AttackingTarget is {} enemy
            ? s.Cards.Values.Count(c => c.AttachedTo == enemy && c.Zone == Zone.Upgrades) : 0;
}

// 46013 Glob: Play only if your identity has the X-Men trait. Response: after Glob enters play, deal 2 damage to an
// enemy with an upgrade attached. The target is part of the response, so with no such enemy he answers nothing.
[Card("46013")]
internal sealed class Glob : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "X-Men");

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardEnteredPlay || ev.SourceId != id) yield break;
        if (!e.EnemyTargets(s).Any(t => s.Cards.Values.Any(a => a.AttachedTo == t && a.Zone == Zone.Upgrades))) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Glob: deal 2 damage to an enemy with an upgrade attached?", "glob", "Deal 2 damage"), Effects: [new(EffectKind.Chosen, id, Detail: "glob")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "glob") return;
        var enemies = e.EnemyTargets(s).Where(t => s.Cards.Values.Any(a => a.AttachedTo == t && a.Zone == Zone.Upgrades)).ToList();
        if (enemies.Count == 0) return;
        if (enemies.Count == 1) { e.Prepend(s, new Effect(EffectKind.Damage, effect.SourceId, enemies[0], 2)); return; }
        e.Pause(s, effect.SourceId, "Glob: deal 2 damage to which enemy?",
            enemies.Select(x => (x, e.TargetName(s, x), new List<Effect> { new(EffectKind.Damage, effect.SourceId, x, 2) })).ToList());
    }
}

// 46014 Suppressing Fire: attach to a minion. Max 1 per minion. Hero Interrupt: when you attack and defeat attached
// minion, heal 2 damage from your hero. The EnemyDefeated event is collected while the minion is still attached, and
// "you" is the hero, so an ally's attack does not answer.
[Card("46014", "56014")]
internal sealed class SuppressingFire : EnemyUpgrade
{
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].Where(m => !s.Cards.Values.Any(u => u.Id != id && u.AttachedTo == m && u.DefinitionId is "46014" or "56014")).ToList();

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.EnemyDefeated || !ev.ByIdentity || !ev.Attack || ev.TargetId != s.Cards[id].AttachedTo) yield break;
        yield return new(id, AbilityType.ForcedResponse, Effects: [new(EffectKind.Heal,id,s.Player.IdentityId,2,Optional:true)]);
    }
}

// 46015 Surprise Move: Hero Interrupt: when you make a basic attack against an enemy with an upgrade attached, +2 ATK
// for this attack; if this attack defeats that enemy, ready your hero. The interrupt shares the basic-attack window
// with "Freeze!" (FFG ruling 209), so an upgrade attached by "Freeze!" first counts. The enemy is marked here; the
// attack's resolution consumes the marker and readies the hero on a defeat (GameEngine.SurpriseMarked).
[Card("46015")]
internal sealed class SurpriseMove : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPower && w.Detail == "attack" && s.Player.Form == Form.Hero &&
        s.Cards.Values.Any(a => a.AttachedTo == w.TargetId && a.Zone == Zone.Upgrades);

    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Amount += 2;
        if (w.TargetId is {} enemy && s.Cards.ContainsKey(enemy)) s.Cards[enemy].Counters[GameEngine.SurpriseMarked] = 1;
        return false;
    }
}

// 46016 Take That!: Hero Action (attack): deal 7 damage to an enemy with an upgrade attached. Guard limits the choice
// (FFG ruling Q49) and the damage is attack damage.
[Card("46016")]
internal sealed class TakeThat : CardScript
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var enemies = e.EnemyTargets(s, true).Where(t => s.Cards.Values.Any(a => a.AttachedTo == t && a.Zone == Zone.Upgrades)).ToList();
        if (enemies.Count == 0) return;
        if (enemies.Count == 1) { e.Prepend(s, new Effect(EffectKind.Damage, id, enemies[0], 7, Detail: "attack")); return; }
        e.Pause(s, id, "Take That!: deal 7 damage to which enemy?",
            enemies.Select(x => (x, e.TargetName(s, x), new List<Effect> { new(EffectKind.Damage, id, x, 7, Detail: "attack") })).ToList());
    }
}

// 46017 Looking for Trouble is the Galaxy's Most Wanted reprint (16043); see GalaxysMostWanted/PlayerCards.cs.

// 46018 Keep Up the Pressure: player side scheme. Victory 0. When Defeated: each player may search their deck and
// discard pile for an [Attack] event and add it to their hand (shuffle); until the end of the phase, each [Attack]
// event deals 1 additional damage — a lasting ability of the defeated scheme, read through LastingAbilitySources once
// it is in the victory display (FFG ruling June 25 2026: every player's events).
[Card("46018","47016")]
internal sealed class EventSearchScheme : CardScript
{
    public override int BasicThwartBonus(GameEngine e, GameState s, string id, string character) =>
        s.Cards[id].DefinitionId == "47016" && e.HasTrait(s,character,"X-Men") ? 1 : 0;

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.SchemeDefeated || ev.TargetId != id) yield break;
        var effects = new List<Effect>();
        if (s.Cards[id].DefinitionId == "46018") effects.Add(new(EffectKind.Chosen, id, Detail: "kup-last"));
        effects.AddRange(GameEngine.AreaPlayers(s).SelectMany(p =>
            GameEngine.AsCharacterPlayerOf(s, s.Players.IndexOf(p), new Effect(EffectKind.Chosen, id, Detail: "kup-reward"))));
        yield return new(id, AbilityType.ForcedResponse, Effects: effects);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "kup-last")
        {
            GameEngine.AddLastingEffect(s, new(LastingKind.Ability, id, 1, Expiry.EndOfPhase));
            Emit(s, "Scheme", $"{e.Definition(s, id).Name}: until the end of the phase, each Attack event deals 1 additional damage.", id);
            return;
        }
        if (effect.Detail == "kup-reward")
        {
            e.Pause(s, id, e.Definition(s, id).Name + ": search your deck and discard pile?",
                [("search", "Search", [new(EffectKind.Chosen, id, Detail: "kup-search")])], true);
            return;
        }
        if (effect.Detail == "kup-search")
        {
            var generation = s.Cards[id].DefinitionId == "47016";
            var options = s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard])
                .Where(c => e.Definition(s, c).Type == "event" && (generation ? e.Definition(s,c).Aspect == "hero" : e.HasTrait(s, c, "Attack")))
                .Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "kup-take") })).ToList();
            options.Add(("done", "Finish search", [new(EffectKind.Chosen, id, Detail: "kup-take")]));
            e.Pause(s, id, e.Definition(s, id).Name + (generation ? ": choose an identity-specific event." : ": choose an Attack event."), options);
            return;
        }
        if (effect.Detail == "kup-take")
        {
            if (effect.TargetId is {} card)
            {
                Move(s, card, Zone.Hand);
                Emit(s, "ReturnCard", $"Added {e.Definition(s, card).Name} to hand.", card);
            }
            Shuffle(s, Zone.PlayerDeck, e.Rng);
        }
    }

    // "Until the end of the phase, each [[Attack]] event deals 1 additional damage."
    public override int EventDamageBonus(GameEngine e, GameState s, string id, string source, string target) =>
        e.HasTrait(s, source, "Attack") ? 1 : 0;
}

// 46019 Shadowcat: Play only if your identity has the X-Men trait. Response: after you play Shadowcat from your hand,
// choose a side scheme in play; that scheme loses each acceleration, amplify, crisis and hazard icon until the end of
// the round.
[Card("46019")]
internal sealed class ShadowcatAlly : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) => e.HasTrait(s, s.Player.IdentityId, "X-Men");

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardPlayed || ev.SourceId != id) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Shadowcat: choose a side scheme to lose its icons?", "shadowcat", "Choose a side scheme"), Effects: [new(EffectKind.Chosen, id, Detail: "shadowcat")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "shadowcat-suppress" && effect.TargetId is {} selected) { Suppress(e, s, selected); return; }
        if (effect.Detail != "shadowcat") return;
        var schemes = s.Zones[Zone.SideSchemes].ToList();
        if (schemes.Count == 0) return;
        if (schemes.Count == 1) { Suppress(e, s, schemes[0]); return; }
        e.Pause(s, effect.SourceId, "Shadowcat: which side scheme loses its icons?",
            schemes.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, effect.SourceId, c, Detail: "shadowcat-suppress") })).ToList());
    }

    internal static void Suppress(GameEngine e, GameState s, string scheme)
    {
        s.Cards[scheme].Counters[GameEngine.IconsSuppressed] = s.Round;
        Emit(s, "Scheme", $"{e.Definition(s, scheme).Name} loses its acceleration, amplify, crisis and hazard icons until the end of the round.", scheme);
    }
}

// 46020 Beak: Response: after you play Beak from your hand, remove 1 threat from a scheme for each [X-Men] ally you
// control (Beak counts himself).
[Card("46020")]
internal sealed class Beak : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.CardPlayed || ev.SourceId != id) yield break;
        var xMen = s.Zones[Zone.Allies].Count(a => e.HasTrait(s, a, "X-Men"));
        if (xMen == 0) yield break;
        yield return new(id, AbilityType.Response, Offer: ("Beak: remove threat from a scheme?", "beak", $"Remove {xMen} threat"), Effects: [new(EffectKind.Chosen, id, Amount: xMen, Detail: "beak")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail != "beak") return;
        var schemes = e.SchemeTargets(s, effect.SourceId);
        if (schemes.Count == 0) return;
        if (schemes.Count == 1) { e.Prepend(s, new Effect(EffectKind.RemoveThreat, effect.SourceId, schemes[0], effect.Amount)); return; }
        e.Pause(s, effect.SourceId, "Beak: remove threat from which scheme?",
            schemes.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.RemoveThreat, effect.SourceId, c, effect.Amount) })).ToList());
    }
}

// 46021 Team-Building Exercise is the Ant-Man reprint (12024); see AntMan/Hero.cs.
// 46022 Recuperation is the Scarlet Witch reprint (15031); see ScarletWitch/Hero.cs.
// 46023 The Power in All of Us is the Wasp reprint (13024); see Wasp/Hero.cs.