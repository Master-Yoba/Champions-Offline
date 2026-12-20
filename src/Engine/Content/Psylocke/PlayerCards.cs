using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Psylocke;

// 41012 Captain Britain: Takes -1 consequential damage after he thwarts a side scheme or attacks a minion.
[Card("41012")]
internal sealed class CaptainBritain : CardScript
{
    public override int ExtraAttackConsequence(GameState s, string id, string enemy) =>
        s.Zones[Zone.Minions].Contains(enemy) ? -1 : 0;

    public override void QueueThwartConsequence(GameEngine e, GameState s, string id, CardDefinition d)
    {
        var sideScheme = s.Queue.LastOrDefault(x => x.Kind == EffectKind.RemoveThreat && x.SourceId == id)?.TargetId is {} t &&
            s.Zones[Zone.SideSchemes].Contains(t);
        var amount = Math.Max(0, e.Value(s, id, Stat.ThwartConsequence) - (sideScheme ? 1 : 0));
        if (amount > 0) s.Queue.Add(new(EffectKind.Consequence, id, Amount: amount));
    }
}

// 41013 Cypher: Response: After Cypher attacks and damages a confused enemy, draw 1 card.
[Card("41013")]
internal sealed class Cypher : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDamaged && ev.SourceId == id && ev.Amount > 0 && ev.TargetId is {} target &&
            e.EnemyStatus(s, target).Confused > 0)
            yield return new(id, AbilityType.Response, Offer: ("Cypher: draw 1 card?", "draw", "Draw 1 card"),
                Effects: [new(EffectKind.Draw, id, Amount: 1)]);
    }
}

// 41015 Upside the Head: Hero Response: After your hero makes a basic attack and damages an enemy,
// confuse that enemy. If that enemy is already confused, stun it instead.
[Card("41015")]
internal sealed class UpsideTheHead : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.Detail == "basic" && s.Player.Form == Form.Hero &&
        e.EnemyTargets(s).Contains(w.TargetId);

    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (e.EnemyStatus(s, w.TargetId).Confused > 0) PsiEnergy.StunEnemy(e, s, w.TargetId);
        else PsiEnergy.ConfuseEnemy(e, s, w.TargetId);
        return false;
    }
}

// 41016 Lay the Trap: Player Side Scheme. Victory 0.
// When Defeated: The player who defeated this scheme deals 5[per_hero] damage to the villain.
[Card("41016")]
internal sealed class LayTheTrap : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.SchemeDefeated || ev.TargetId != id) yield break;
        yield return new(id, AbilityType.ForcedResponse,
            Effects: [new(EffectKind.Damage, id, s.Villain.CardId, 5 * s.Players.Count)]);
    }
}

// 41017 Float Like a Butterfly: Play under any player's control. Max 1 per player.
// Interrupt: When a character you control attacks a confused enemy, increase the amount of damage that attack deals to that enemy by 1.
[Card("41017")]
internal sealed class FloatLikeAButterfly : CardScript
{
    public override int AttackDamageBonusAgainst(GameState s, string source, string target, string attacker) =>
        s.Cards.TryGetValue(attacker, out var card) &&
        (s.Cards[source].ControllerId ?? s.Cards[source].OwnerId) == (card.ControllerId ?? card.OwnerId) &&
        (s.Villains.FirstOrDefault(v => v.CardId == target)?.Status.Confused ?? s.Cards[target].Status.Confused) > 0 ? 1 : 0;
}

// 41018 Pete Wisdom: Play only if your identity has the X-Force trait.
// Response: After you resolve the "When Revealed" effects of a treachery card, heal 1 damage from Pete Wisdom.
[Card("41018")]
internal sealed class PeteWisdom : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        e.HasTrait(s, s.Player.IdentityId, "X-Force");

    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.Treachery && s.Zones[Zone.Allies].Contains(id) && s.Cards[id].Damage > 0;

    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Prepend(s, new Effect(EffectKind.Heal, id, id, 1));
        return false;
    }
}

// 41019 Directed Force: Hero Interrupt: When your hero makes an attack that has a keyword
// (overkill, piercing, or ranged), that attack deals 2 additional damage. (Max 1 per attack.)
[Card("41019")]
internal sealed class DirectedForce : CardScript
{
    static bool HasAttackKeyword(GameEngine e, GameState s, InterruptWindow w)
    {
        if (w.Kind == WindowKind.AbilityAttack)
            return e.HasKeyword(s,w.SourceId,Keyword.Ranged) || e.HasKeyword(s,w.SourceId,Keyword.Piercing) || e.HasKeyword(s,w.SourceId,Keyword.Overkill);
        if (w.Kind == WindowKind.BasicPower && w.Detail == "attack")
            return w.Overkill || w.Piercing ||
                e.HasKeyword(s, s.Player.IdentityId, Keyword.Overkill) ||
                e.HasKeyword(s, s.Player.IdentityId, Keyword.Piercing) ||
                e.HasKeyword(s, s.Player.IdentityId, Keyword.Ranged);
        if (w.Kind == WindowKind.EventPlaying && e.HasTrait(s, w.SourceId, "Attack"))
        {
            var txt = e.Definition(s, w.SourceId).Text;
            return e.HasKeyword(s, w.SourceId, Keyword.Overkill) ||
                e.HasKeyword(s, w.SourceId, Keyword.Piercing) ||
                e.HasKeyword(s, w.SourceId, Keyword.Ranged) ||
                txt.Contains("overkill", StringComparison.OrdinalIgnoreCase) ||
                txt.Contains("piercing", StringComparison.OrdinalIgnoreCase) ||
                txt.Contains("ranged", StringComparison.OrdinalIgnoreCase);
        }
        return false;
    }

    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Player.Form == Form.Hero && HasAttackKeyword(e, s, w) &&
        s.Cards[w.SourceId].Counters.GetValueOrDefault("directed-force:" + w.Id) == 0;

    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        s.Cards[w.SourceId].Counters["directed-force:" + w.Id] = 1;
        if (w.Kind is WindowKind.BasicPower or WindowKind.AbilityAttack) w.Amount += 2;
        else if (w.Kind == WindowKind.EventPlaying) s.Cards[w.SourceId].Counters["event:damage"] = s.Cards[w.SourceId].Counters.GetValueOrDefault("event:damage") + 2;
        return false;
    }
}

// 41020 Soaring Hearts: Team-Up (Angel and Psylocke). Max 1 per deck.
// Hero Action: Search your discard pile for an identity-specific event and add it to your hand. Ready Angel and Psylocke.
[Card("41020", "42021")]
internal sealed class SoaringHearts : CardScript
{
    static string? FindCharacter(GameEngine e, GameState s, string name) =>
        GameEngine.FriendlyCharacters(s).FirstOrDefault(c => e.Definition(s, c).Name == name);

    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero &&
        FindCharacter(e, s, "Angel") is not null &&
        FindCharacter(e, s, "Psylocke") is not null;

    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        var heroSet = e.Catalog.Definitions[e.Identity(s).HeroFace].SetCode;
        var events = s.Zones[Zone.PlayerDiscard]
            .Where(c => e.Definition(s, c).Type == "event" && e.Definition(s, c).SetCode == heroSet)
            .ToList();
        if (events.Count > 0)
            e.Pause(s, id, "Soaring Hearts: add an identity-specific event from discard to hand.", events.Select(c =>
                (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "add") })).ToList());
        s.Queue.Add(new(EffectKind.Chosen, id, Detail: "ready"));
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "add" && effect.TargetId is {} card && s.Zones[Zone.PlayerDiscard].Contains(card))
            Move(s, card, Zone.Hand);
        else if (effect.Detail == "ready")
        {
            foreach (var name in new[] { "Angel", "Psylocke" })
                if (FindCharacter(e, s, name) is {} c && !s.Cards[c].Ready && CanReady(s, c))
                    Ready(s, c);
        }
    }
}

// 41022 IPAC: Play only if your identity has the X-Force trait.
// Hero Action: Exhaust IPAC and deal 1 facedown encounter card to a player -> that player draws 2 cards.
[Card("41022", "43025")]
internal sealed class Ipac : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        e.HasTrait(s, s.Player.IdentityId, "X-Force");

    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id);

    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var players = GameEngine.AreaPlayers(s).ToList();
        if (players.Count == 1)
        {
            e.DealEncounter(s);
            e.DrawCards(s, 2);
            return;
        }
        e.Pause(s, id, "IPAC: choose a player to take 1 encounter card and draw 2 cards.", players.Select(p =>
            (p.Id, e.DisplayName(s, p.IdentityId), new List<Effect> { new(EffectKind.Chosen, id, p.Id) })).ToList());
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.TargetId is not {} pid || PlayerIndex(s, pid) is not {} idx) return;
        AsPlayer(s, idx, () => { e.DealEncounter(s); e.DrawCards(s, 2); });
    }
}

// 41023 X-Bunker: Action: Exhaust X-Bunker and choose a player whose identity has the Mutant trait ->
// that player searches the top X cards of their deck for any card, where X is the number of side schemes in the victory display,
// and adds that card to their hand. (Shuffle.)
[Card("41023", "43026")]
internal sealed class XBunker : CardScript
{
    static List<PlayerState> MutantPlayers(GameEngine e, GameState s) =>
        GameEngine.AreaPlayers(s).Where(p => e.HasTrait(s, p.IdentityId, "Mutant")).ToList();

    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready && s.Zones[Zone.Supports].Contains(id) &&
        e.VictorySchemes(s) > 0 && MutantPlayers(e, s).Count > 0;

    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var players = MutantPlayers(e, s);
        if (players.Count == 1)
        {
            OfferSearch(e, s, id, s.Players.IndexOf(players[0]));
            return;
        }
        e.Pause(s, id, "X-Bunker: choose a Mutant player.", players.Select(p =>
            (p.Id, e.DisplayName(s, p.IdentityId), new List<Effect> { new(EffectKind.Chosen, id, p.Id, Detail: "player") })).ToList());
    }

    static void OfferSearch(GameEngine e, GameState s, string id, int seat)
    {
        var x = e.VictorySchemes(s);
        AsPlayer(s, seat, () =>
        {
            var top = s.Zones[Zone.PlayerDeck].Take(x).ToList();
            if (top.Count == 0) return;
            var options = top.Select(c => (c, e.Definition(s, c).Name,
                new List<Effect> { new(EffectKind.Chosen, id, c, seat, Detail: "pick") })).ToList();
            e.Pause(s, id, $"X-Bunker: choose a card from the top {top.Count}.", options);
        });
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail == "player" && effect.TargetId is {} pid && PlayerIndex(s, pid) is {} seat)
            OfferSearch(e, s, effect.SourceId, seat);
        else if (effect.Detail == "pick" && effect.TargetId is {} card)
        {
            AsPlayer(s, effect.Amount, () =>
            {
                if (s.Zones[Zone.PlayerDeck].Contains(card)) Move(s, card, Zone.Hand);
                Shuffle(s, Zone.PlayerDeck, e.Rng);
            });
        }
    }
}

// 41024 Telepathy: Play only if your identity has the Psionic trait. Max 1 per player.
// Hero Action (thwart): Exhaust Telepathy and spend [mental][mental] resources -> remove 2 threat from a scheme.
[Card("41024")]
internal sealed class Telepathy : CardScript
{
    public override string? TargetDetail(string? detail) => detail == "scheme" ? GameEngine.Thwarting : detail;
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        e.HasTrait(s, s.Player.IdentityId, "Psionic");

    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) &&
        (s.Player.Status.Confused > 0 || e.SchemeTargets(s, id).Count > 0) &&
        e.CanPaySymbols(s, ["Mental", "Mental"]);

    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => CanUseAbility(e, s, id);

    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override string AbilityRequiredSymbol => "Mental,Mental";

    public override void ResolvePaidAbility(GameEngine e, GameState s, string id, List<string> symbols)
    {
        Exhaust(s, id);
        if (Wasp.Sting.Confused(s, id)) return;
        e.QueueTarget(s, id, EffectKind.RemoveThreat, 2, "scheme");
    }
}

// 41030 Psi-Bow Attack: Play only if your hero has the Psionic trait.
// Hero Action (attack): Deal 4 damage to an enemy. This attack gains ranged.
[Card("41030")]
internal sealed class PsiBowAttack : CardScript
{
    public override bool RangedAttack(GameState s, string id) => true;
    public override bool RequiresPlayTarget => true;
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && e.HasTrait(s, s.Player.IdentityId, "Psionic") &&
        (s.Player.Status.Stunned > 0 || e.EnemyTargets(s, true).Count > 0);
    public override List<string> PlayTargets(GameEngine e, GameState s, string id) => e.EnemyTargets(s, true);
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (!Wasp.Sting.Stunned(s, id))
            e.QueueAttack(s, id, 4, new(DamageOrigin.Ability, Ranged:true), target);
    }
}

// 41031 Domino (Leadership Ally): Response: After you use one of Domino's basic powers,
// swap a card in your hand with the top card of your deck.
[Card("41031")]
internal sealed class DominoAlly : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if ((ev.Kind == EventKind.AllyThwarted || ev.Kind == EventKind.AttackResolved) && ev.SourceId == id &&
            s.Zones[Zone.Hand].Count > 0 && s.Zones[Zone.PlayerDeck].Count > 0)
            yield return new(id, AbilityType.Response, Offer: ("Domino: swap a card in hand with top of deck?", "swap", "Swap card"),
                Effects: [new(EffectKind.Chosen, id, Detail: "offer")]);
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.Detail == "offer")
        {
            if (s.Zones[Zone.Hand].Count == 0 || s.Zones[Zone.PlayerDeck].Count == 0) return;
            e.Pause(s, id, "Domino: choose a card in hand to swap with the top of your deck.", s.Zones[Zone.Hand].Select(c =>
                (c, e.Definition(s, c).Name, new List<Effect> { new(EffectKind.Chosen, id, c, Detail: "swap") })).ToList());
        }
        else if (effect.Detail == "swap" && effect.TargetId is {} handCard &&
                 s.Zones[Zone.Hand].Contains(handCard) && s.Zones[Zone.PlayerDeck].Count > 0)
        {
            var top = s.Zones[Zone.PlayerDeck][0];
            Move(s, top, Zone.Hand);
            Move(s, handCard, Zone.PlayerDeck);
            s.Zones[Zone.PlayerDeck].Remove(handCard);
            s.Zones[Zone.PlayerDeck].Insert(0, handCard);
        }
    }
}

// 41032 Psi-Flail Strike: Play only if your hero has the Psionic trait.
// Hero Response (attack): After you defend against an enemy attack, deal 3 damage to that enemy and stun it.
[Card("41032")]
internal sealed class PsiFlailStrike : CardScript
{
    public override bool InterruptEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroDefended && s.Player.Form == Form.Hero &&
        e.HasTrait(s, s.Player.IdentityId, "Psionic") && e.EnemyTargets(s).Contains(w.SourceId);

    public override bool ResolveInterrupt(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        if (Wasp.Sting.Stunned(s, id)) return false;
        e.Prepend(s, new Effect(EffectKind.Damage, id, w.SourceId, 3, Detail: "attack"), new Effect(EffectKind.Stun, id, w.SourceId));
        return false;
    }
}

// 41033 Telekinesis: Play only if your hero has the Psionic trait. Max 1 per player.
// Hero Action (attack): Exhaust Telekinesis and spend [mental][mental] resources -> deal 3 damage to an enemy.
[Card("41033")]
internal sealed class Telekinesis : CardScript
{
    public override bool CanPlayExtra(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && e.HasTrait(s, s.Player.IdentityId, "Psionic");

    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && s.Zones[Zone.Upgrades].Contains(id) &&
        (s.Player.Status.Stunned > 0 || e.EnemyTargets(s, true).Count > 0) &&
        e.CanPaySymbols(s, ["Mental", "Mental"]);

    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) => CanUseAbility(e, s, id);

    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override string AbilityRequiredSymbol => "Mental,Mental";

    public override void ResolvePaidAbility(GameEngine e, GameState s, string id, List<string> symbols)
    {
        Exhaust(s, id);
        NextEvolution.UpgradeAttack.Resolve(e, s, id, 3);
    }
}
