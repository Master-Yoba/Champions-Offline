using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Psylocke;

// 41002a Psi-Knife / 41002b Psi-Katana: Permanent double-sided Psi-Energy upgrades (2 copies).
// Psi-Knife: +1 THW. Hero Resource: Exhaust -> generate [mental]. You may flip this card.
// Psi-Katana: Restricted. +1 ATK, basic attacks gain piercing. Hero Resource: Exhaust -> generate [physical]. You may flip this card.
[Card("41002a", "41002b")]
internal sealed class PsiEnergy : CardScript
{
    internal static IEnumerable<string> InPlay(GameState s) =>
        s.Zones[Zone.Upgrades].Where(c => s.Cards[c].DefinitionId is "41002a" or "41002b");

    internal static int Knives(GameState s) => InPlay(s).Count(c => s.Cards[c].DefinitionId == "41002a");
    internal static int Katanas(GameState s) => InPlay(s).Count(c => s.Cards[c].DefinitionId == "41002b");

    internal static bool KatanaFlipBlocked(GameState s) =>
        s.Zones[Zone.Attachments].Any(o => s.Cards[o].DefinitionId == "41025" && s.Cards[o].AttachedTo == s.Player.IdentityId && !GameEngine.TextBlanked(s, o));

    internal static void ConfuseEnemy(GameEngine e, GameState s, string target)
    {
        if (e.HasKeyword(s, target, Keyword.Stalwart)) return;
        var st = e.EnemyStatus(s, target);
        if (st.Confused == 0) st.Confused = 1;
        else if (e.HasKeyword(s, target, Keyword.Steady) && st.Confused < 2) st.Confused++;
    }

    internal static void StunEnemy(GameEngine e, GameState s, string target)
    {
        if (e.HasKeyword(s, target, Keyword.Stalwart)) return;
        var st = e.EnemyStatus(s, target);
        if (st.Stunned == 0) st.Stunned = 1;
        else if (e.HasKeyword(s, target, Keyword.Steady) && st.Stunned < 2) st.Stunned++;
    }

    internal static bool CanFlip(GameState s, string id) =>
        s.Cards[id].DefinitionId == "41002a" || (s.Cards[id].DefinitionId == "41002b" && !KatanaFlipBlocked(s));

    internal static string Flip(GameEngine e, GameState s, string id)
    {
        var card = s.Cards[id];
        var next = card.DefinitionId == "41002a" ? "41002b" : "41002a";
        s.Cards[id] = card with { DefinitionId = next };
        Emit(s, "Flip", $"Flipped {e.Catalog.Definitions[card.DefinitionId].Name} to {e.Catalog.Definitions[next].Name}.", id);
        if (next == "41002b") e.Prepend(s, new Effect(EffectKind.RestrictedLimit, id));
        return next;
    }

    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat)
    {
        if (target != s.Player.IdentityId || s.Player.Form != Form.Hero) return 0;
        return s.Cards[source].DefinitionId switch
        {
            "41002a" when stat == Stat.Thwart => 1,
            "41002b" when stat == Stat.Attack => 1,
            _ => 0
        };
    }

    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        target == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Cards[source].DefinitionId == "41002b" && keyword == Keyword.Piercing ? 1 : 0;

    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id)
            ? [s.Cards[id].DefinitionId == "41002a" ? "Mental" : "Physical"]
            : [];

    public override void SpendResourceAbility(GameEngine e, GameState s, string id)
    {
        Exhaust(s, id);
        if (CanFlip(s, id))
            e.Prepend(s, new Effect(EffectKind.Chosen, id, Detail: "resource-after"));
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (!s.Zones[Zone.Upgrades].Contains(id) || !CanFlip(s, id)) return;
        if (effect.Detail == "resource-after")
        {
            var other = s.Cards[id].DefinitionId == "41002a" ? "Psi-Katana" : "Psi-Knife";
            e.Pause(s, id, $"Flip {e.Definition(s, id).Name} to {other}?", [
                ("flip", $"Flip to {other}", [new(EffectKind.Chosen, id, Detail: "flip")])
            ], optional: true);
        }
        else if (effect.Detail == "flip")
            Flip(e, s, id);
    }

    public override CardPresentation Presentation => new(ResourceAbility: new("Mental", "Psi-Energy", "Exhaust to generate a resource. You may flip this card."));
}

// 41001b Betsy Braddock: Setup: Put your 2 Psi-Energy upgrades into play, Psi-Knife side faceup.
// Action: Exhaust 1 Psi-Energy upgrade -> shuffle 1 Psionic card from your discard pile into your deck.
[Card("41001b")]
internal sealed class BetsyBraddock : CardScript
{
    public override bool AbilityExhausts => false;
    public override void SetupBeforeDraw(GameEngine e, GameState s, string id)
    {
        foreach (var c in s.Zones[Zone.PlayerDeck].Where(c => s.Cards[c].DefinitionId == "41002a").ToList())
            Move(s, c, Zone.SetAside);
    }

    public override void PlayerSetup(GameEngine e, GameState s, string id)
    {
        foreach (var c in s.Zones[Zone.SetAside].Where(c => s.Cards[c].DefinitionId == "41002a" && s.Cards[c].OwnerId == s.Player.Id).ToList())
        {
            Move(s, c, Zone.Upgrades);
            e.EntersPlay(s, c);
        }
    }

    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo &&
        PsiEnergy.InPlay(s).Any(u => s.Cards[u].Ready) &&
        s.Zones[Zone.PlayerDiscard].Any(c => e.HasTrait(s, c, "Psionic"));

    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var ready = PsiEnergy.InPlay(s).Where(u => s.Cards[u].Ready).ToList();
        if (ready.Count == 1)
        {
            Exhaust(s, ready[0]);
            OfferShuffle(e, s, id);
            return;
        }
        e.Pause(s, id, "Betsy Braddock: exhaust a Psi-Energy upgrade.", ready.Select(u =>
            (u, e.Definition(s, u).Name, new List<Effect> { new(EffectKind.Chosen, id, u, Detail: "exhaust") })).ToList());
    }

    static void OfferShuffle(GameEngine e, GameState s, string id)
    {
        var psionic = s.Zones[Zone.PlayerDiscard].Where(c => e.HasTrait(s, c, "Psionic")).ToList();
        if (psionic.Count == 0) return;
        e.Pause(s, id, "Betsy Braddock: shuffle a Psionic card from discard into your deck.", psionic.Select(c =>
            (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "shuffle") })).ToList());
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "exhaust" && effect.TargetId is {} u)
        {
            Exhaust(s, u);
            OfferShuffle(e, s, effect.SourceId);
        }
        else if (effect.Detail == "shuffle" && effect.TargetId is {} card && s.Zones[Zone.PlayerDiscard].Contains(card))
        {
            Move(s, card, Zone.PlayerDeck);
            Shuffle(s, Zone.PlayerDeck, e.Rng);
            Emit(s, "Shuffle", $"Shuffled {e.Definition(s, card).Name} into deck.", card);
        }
    }
}

// 41001a Psylocke: Interrupt: When you use one of Psylocke's basic powers (THW, ATK, or DEF), flip 1 Psi-Energy upgrade.
[Card("41001a")]
internal sealed class PsylockeHero : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        id == s.Player.IdentityId && s.Player.Form == Form.Hero &&
        PsiEnergy.InPlay(s).Any(u => PsiEnergy.CanFlip(s, u)) &&
        ((w.Kind == WindowKind.BasicPower && w.Detail is "attack" or "thwart") ||
         (w.Kind == WindowKind.HeroDefending && s.Activation?.DefenderId == id));

    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var flippable = PsiEnergy.InPlay(s).Where(u => PsiEnergy.CanFlip(s, u)).ToList();
        if (flippable.Count == 0) return false;
        if (flippable.Count == 1)
        {
            ApplyFlip(e, s, flippable[0], w);
            return false;
        }
        e.Pause(s, id, "Psi-Energy Control: choose a Psi-Energy upgrade to flip.", flippable.Select(u =>
        {
            var next = s.Cards[u].DefinitionId == "41002a" ? "Psi-Katana" : "Psi-Knife";
            return (u, $"Flip {e.Definition(s, u).Name} to {next}",
                new List<Effect> { new(EffectKind.Chosen, id, u, Detail: w.Kind == WindowKind.BasicPower ? w.Detail : "defense") });
        }).ToList());
        return false;
    }

    static void ApplyFlip(GameEngine e, GameState s, string upgrade, InterruptWindow? w, string? detail = null)
    {
        var next = PsiEnergy.Flip(e, s, upgrade);
        var mode = detail ?? w?.Detail;
        if (w is not null && w.Kind == WindowKind.BasicPower)
        {
            bool usesAtk = mode == "attack" || (mode == "thwart" && e.HasKeyword(s, w.TargetId, Keyword.Assault));
            if (usesAtk) w.Amount = Math.Max(0, w.Amount + (next == "41002b" ? 1 : -1));
            else if (mode == "thwart") w.Amount = Math.Max(0, w.Amount + (next == "41002a" ? 1 : -1));
        }
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} u && s.Zones[Zone.Upgrades].Contains(u) && PsiEnergy.CanFlip(s, u))
            ApplyFlip(e, s, u, GameEngine.PendingWindow(s), effect.Detail);
    }

    public override CardPresentation Presentation => new(OfferDescription: "Flip 1 Psi-Energy upgrade.");
}

// 41003 Angel (Hero Ally): Response: After you play Angel from your hand, ready your identity.
[Card("41003")]
internal sealed class AngelAlly : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardPlayed && ev.SourceId == id && !s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId))
            yield return new(id, AbilityType.Response, Offer: ("Ready your identity?", "ready", "Ready your identity"),
                Effects: [new(EffectKind.Chosen, id)]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (CanReady(s, s.Player.IdentityId)) Ready(s, s.Player.IdentityId);
    }
}

// 41004 Flurry of Blades: Hero Action (attack): Deal 2 damage to an enemy.
// For each Psi-Knife you control, choose an enemy and confuse it.
// For each Psi-Katana you control, choose an enemy and deal 2 damage to it.
[Card("41004")]
internal sealed class FlurryOfBlades : CardScript
{
    public override bool DeferredAttack => true;
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && (s.Player.Status.Stunned > 0 || e.EnemyTargets(s, true).Count > 0);

    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);

    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Wasp.Sting.Stunned(s, id)) return;
        // Defer resolution to queue so any Psi-Energy flip from payment resolves first.
        s.Queue.Add(new(EffectKind.Chosen, id, target, Detail: "start"));
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "start")
        {
            var knives = PsiEnergy.Knives(s);
            var katanas = PsiEnergy.Katanas(s);
            var rest = new List<Effect>();
            for (var i = 0; i < knives; i++) rest.Add(new(EffectKind.Chosen, id, Detail: "confuse"));
            for (var i = 0; i < katanas; i++) rest.Add(new(EffectKind.Chosen, id, Detail: "damage"));
            rest.Add(new(EffectKind.Chosen, id, Detail: "retaliate"));
            e.Prepend(s, [.. rest]);
            QueueDamagePick(e, s, id, effect.TargetId);
            return;
        }
        if (effect.Detail == "damage")
        {
            QueueDamagePick(e, s, id, null);
            return;
        }
        if (effect.Detail == "confuse")
        {
            var targets = e.EnemyTargets(s, true);
            if (targets.Count == 0) return;
            if (targets.Count == 1) { ApplyConfuse(e, s, id, targets[0]); return; }
            e.Pause(s, id, "Flurry of Blades: choose an enemy to confuse.", targets.Select(t =>
                (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, Detail: "do-confuse") })).ToList());
            return;
        }
        if (effect.Detail == "do-damage" && effect.TargetId is {} dt)
        {
            RecordAttacked(s, id, dt);
            e.Prepend(s, new Effect(EffectKind.Damage, id, dt, 2, Detail: "attack") { Damage = new(DamageOrigin.Ability, Deferred: true) });
            return;
        }
        if (effect.Detail == "do-confuse" && effect.TargetId is {} ct)
        {
            ApplyConfuse(e, s, id, ct);
            return;
        }
        if (effect.Detail == "retaliate")
        {
            var attacked = s.Cards[id].Counters.Keys.Where(k => k.StartsWith("flurry:", StringComparison.Ordinal))
                .Select(k => k["flurry:".Length..]).ToList();
            foreach (var k in attacked) s.Cards[id].Counters.Remove("flurry:" + k);
            if (attacked.Count > 0) e.FinishDividedAttack(s, id, attacked);
        }
    }

    static void RecordAttacked(GameState s, string id, string target) => s.Cards[id].Counters["flurry:" + target] = 1;

    static void QueueDamagePick(GameEngine e, GameState s, string id, string? preselected)
    {
        var targets = e.EnemyTargets(s, true);
        if (targets.Count == 0) return;
        if (preselected is not null && targets.Contains(preselected))
        {
            RecordAttacked(s, id, preselected);
            e.Prepend(s, new Effect(EffectKind.Damage, id, preselected, 2, Detail: "attack") { Damage = new(DamageOrigin.Ability, Deferred: true) });
            return;
        }
        if (targets.Count == 1)
        {
            RecordAttacked(s, id, targets[0]);
            e.Prepend(s, new Effect(EffectKind.Damage, id, targets[0], 2, Detail: "attack") { Damage = new(DamageOrigin.Ability, Deferred: true) });
            return;
        }
        e.Pause(s, id, "Flurry of Blades: choose an enemy to deal 2 damage.", targets.Select(t =>
            (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t, Detail: "do-damage") })).ToList());
    }

    static void ApplyConfuse(GameEngine e, GameState s, string id, string target)
    {
        RecordAttacked(s, id, target);
        PsiEnergy.ConfuseEnemy(e, s, target);
    }
}

// 41005 Mental Detection: Hero Action (thwart): Remove 1 threat from a scheme.
// For each Psi-Knife you control, remove 2 additional threat from that scheme.
// For each Psi-Katana you control, draw 1 card.
[Card("41005")]
internal sealed class MentalDetection : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && (s.Player.Status.Confused > 0 || e.SchemeTargets(s, id).Count > 0);

    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.SchemeTargets(s, id);

    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (Wasp.Sting.Confused(s, id)) return;
        s.Queue.Add(new(EffectKind.Chosen, id, target, Detail: "resolve"));
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        var amount = 1 + 2 * PsiEnergy.Knives(s);
        var draw = PsiEnergy.Katanas(s);
        if (draw > 0) e.Prepend(s, new Effect(EffectKind.Draw, id, Amount: draw));
        e.QueueTarget(s, id, EffectKind.RemoveThreat, amount, GameEngine.Thwarting, effect.TargetId);
    }
}

// 41006 Psionic Redirect: Hero Interrupt (defense): When you would take any amount of damage from an enemy attack,
// prevent 2 of that damage. For each Psi-Katana you control, prevent 2 additional damage.
// For each Psi-Knife you control, confuse that enemy.
[Card("41006")]
internal sealed class PsionicRedirect : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AttackDamage && w.TargetId == s.Player.IdentityId && w.Amount > 0 && s.Player.Form == Form.Hero;

    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var prevent = 2 + 2 * PsiEnergy.Katanas(s);
        w.Amount = Math.Max(0, w.Amount - prevent);
        var knives = PsiEnergy.Knives(s);
        for (var i = 0; i < knives; i++) PsiEnergy.ConfuseEnemy(e, s, w.SourceId);
        return false;
    }
}

// 41007 Telepathic Suggestion: Hero Interrupt: When you reveal a card from the encounter deck, cancel its "When Revealed" effects.
// For each Psi-Katana you control, choose an enemy and deal 2 damage to it.
// For each Psi-Knife you control, choose a scheme and remove 1 threat from it.
[Card("41007")]
internal sealed class TelepathicSuggestion : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EncounterReveal && s.Player.Form == Form.Hero;

    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Cancelled = true;
        s.Queue.Add(new(EffectKind.Chosen, id, Detail: "start"));
        return false;
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "start")
        {
            var effects = new List<Effect>();
            for (var i = 0; i < PsiEnergy.Katanas(s); i++) effects.Add(new(EffectKind.Chosen, id, Detail: "katana"));
            for (var i = 0; i < PsiEnergy.Knives(s); i++) effects.Add(new(EffectKind.Chosen, id, Detail: "knife"));
            if (effects.Count > 0) e.Prepend(s, [.. effects]);
        }
        else if (effect.Detail == "katana")
        {
            var enemies = e.EnemyTargets(s);
            if (enemies.Count == 1) e.Prepend(s, new Effect(EffectKind.Damage, id, enemies[0], 2));
            else if (enemies.Count > 1)
                e.Pause(s, id, "Telepathic Suggestion: choose an enemy to deal 2 damage.", enemies.Select(t =>
                    (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Damage, id, t, 2) })).ToList());
        }
        else if (effect.Detail == "knife")
        {
            var schemes = e.SchemeTargets(s, id);
            if (schemes.Count == 1) e.Prepend(s, new Effect(EffectKind.RemoveThreat, id, schemes[0], 1));
            else if (schemes.Count > 1)
                e.Pause(s, id, "Telepathic Suggestion: choose a scheme to remove 1 threat.", schemes.Select(t =>
                    (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.RemoveThreat, id, t, 1) })).ToList());
        }
    }
}

// 41008 Training Regimen: Action: Exhaust -> search your deck for a Skill card and add it to your hand. (Shuffle.)
// If you are in hero form, discard 1 card from your hand.
[Card("41008")]
internal sealed class TrainingRegimen : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id);

    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var skills = s.Zones[Zone.PlayerDeck].Where(c => e.HasTrait(s, c, "Skill")).ToList();
        var options = skills.Select(c => (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "pick") })).ToList();
        options.Add(("none", "Finish search", [new(EffectKind.Chosen, id, Detail: "pick")]));
        e.Pause(s, id, "Training Regimen: search your deck for a Skill card.", options);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "pick")
        {
            if (effect.TargetId is {} card && s.Zones[Zone.PlayerDeck].Contains(card))
                Move(s, card, Zone.Hand);
            Shuffle(s, Zone.PlayerDeck, e.Rng);
            if (s.Player.Form == Form.Hero && s.Zones[Zone.Hand].Count > 0)
                e.Pause(s, id, "Training Regimen: discard 1 card from your hand.", s.Zones[Zone.Hand].Select(c =>
                    (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.DiscardFromHand, id, c) })).ToList());
        }
    }
}

// 41009 Martial Arts Training: Psylocke gets +1 DEF.
// Hero Response: After Psylocke defends against an attack, discard Martial Arts Training -> ready Psylocke.
[Card("41009")]
internal sealed class MartialArtsTraining : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        target == s.Player.IdentityId && s.Player.Form == Form.Hero && stat == Stat.Defense ? 1 : 0;

    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefended && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) &&
        !s.Cards[s.Player.IdentityId].Ready && CanReady(s, s.Player.IdentityId);

    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id);
        if (CanReady(s, s.Player.IdentityId)) Ready(s, s.Player.IdentityId);
        return false;
    }

    public override CardPresentation Presentation => new(OfferDescription: "Discard Martial Arts Training to ready Psylocke.");
}

// 41010 Psionic Training: Psylocke ignores the guard and patrol keywords.
// Hero Response: After Psylocke thwarts, discard Psionic Training -> confuse an enemy.
[Card("41010")]
internal sealed class PsionicTraining : CardScript
{
    public override bool IgnoresGuard => true;
    public override bool IgnoresPatrol => true;

    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroThwartResolved && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) &&
        e.EnemyTargets(s).Count > 0;

    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id);
        var enemies = e.EnemyTargets(s);
        if (enemies.Count == 1) PsiEnergy.ConfuseEnemy(e, s, enemies[0]);
        else if (enemies.Count > 1)
            e.Pause(s, id, "Psionic Training: choose an enemy to confuse.", enemies.Select(t =>
                (t, e.TargetName(s, t), new List<Effect> { new(EffectKind.Chosen, id, t) })).ToList());
        return false;
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is {} t) PsiEnergy.ConfuseEnemy(e, s, t);
    }

    public override CardPresentation Presentation => new(OfferDescription: "Discard Psionic Training to confuse an enemy.");
}

// 41011 Weapons Training: Psylocke gains retaliate 1.
// Hero Response: After Psylocke attacks, discard Weapons Training -> ready each Weapon upgrade you control.
[Card("41011")]
internal sealed class WeaponsTraining : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        target == s.Player.IdentityId && s.Player.Form == Form.Hero && keyword == Keyword.Retaliate ? 1 : 0;

    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && s.Player.Form == Form.Hero && s.Zones[Zone.Upgrades].Contains(id) &&
        s.Zones[Zone.Upgrades].Any(u => e.HasTrait(s, u, "Weapon") && !s.Cards[u].Ready);

    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s, id);
        foreach (var u in s.Zones[Zone.Upgrades].Where(u => e.HasTrait(s, u, "Weapon") && !s.Cards[u].Ready && CanReady(s, u)).ToList())
            Ready(s, u);
        return false;
    }

    public override CardPresentation Presentation => new(OfferDescription: "Discard Weapons Training to ready each Weapon upgrade you control.");
}
