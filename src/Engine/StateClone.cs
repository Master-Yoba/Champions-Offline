namespace MarvelChampions.Local.Engine;

// Fast in-memory deep copy of GameState for read-only trial lookahead (GameEngine.TryApply).
// Must produce a state structurally identical to Restore(Checkpoint(s)) with zero shared mutable state.
internal static class StateClone
{
    public static GameState DeepClone(this GameState s)
    {
        var copy = new GameState
        {
            Evidence = s.Evidence is { } ev
                ? new EvidenceState([.. ev.Sealed], [.. ev.Remaining], [.. ev.RuledOut]) { MoleName = ev.MoleName }
                : null,
            Mission = s.Mission is { } m ? CloneMission(m) : null,
            SchemaVersion = s.SchemaVersion,
            RulesVersion = s.RulesVersion,
            Setup = s.Setup,
            GameId = s.GameId,
            Seed = s.Seed,
            NextId = s.NextId,
            Revision = s.Revision,
            Turn = s.Turn,
            Round = s.Round,
            Phase = s.Phase,
            Players = s.Players.Select(ClonePlayer).ToList(),
            FirstPlayer = s.FirstPlayer,
            PrioritySeat = s.PrioritySeat,
            CurrentPlayer = s.CurrentPlayer,
            StoredVillains = s.StoredVillains.Select(CloneEnemy).ToList(),
            StoredActiveVillain = s.StoredActiveVillain,
            Perspectives = s.Perspectives is { } persp ? [.. persp] : null,
            StoredMainScheme = CloneScheme(s.StoredMainScheme),
            OtherMainScheme = s.OtherMainScheme is { } oms ? CloneScheme(oms) : null,
            GliderlessMainSchemes = s.GliderlessMainSchemes?.Select(CloneScheme).ToList(),
            Cards = s.Cards.ToDictionary(kv => kv.Key, kv => CloneCard(kv.Value), StringComparer.Ordinal),
            StoredZones = CloneZones(s.StoredZones),
            Areas = s.Areas?.Select(CloneArea).ToList(),
            TurnUses = new Dictionary<string, int>(s.TurnUses, StringComparer.Ordinal),
            RoundUses = new Dictionary<string, int>(s.RoundUses, StringComparer.Ordinal),
            Counters = new Dictionary<string, int>(s.Counters, StringComparer.Ordinal),
            Random = new RandomState
            {
                State = s.Random.State,
                Tape = s.Random.Tape is { } tape ? [.. tape] : null,
                Position = s.Random.Position,
            },
            EncounterReveals = [.. s.EncounterReveals],
            Queue = s.Queue.Select(CloneEffect).ToList(),
            Decision = s.Decision is { } dec ? CloneDecision(dec) : null,
            Payment = s.Payment,
            Window = s.Window is { } win ? CloneWindow(win) : null,
            BoundaryReason = s.BoundaryReason,
            Result = s.Result,
            Activation = s.Activation is { } act ? CloneActivation(act) : null,
            Acknowledgment = s.Acknowledgment is { } ack ? ack with { Cards = [.. ack.Cards] } : null,
            LastingEffects = [.. s.LastingEffects],
            Events = [.. s.Events],
            Stats = s.Stats is { } st ? new Dictionary<string, int>(st, StringComparer.Ordinal) : null,
            Commands = [.. s.Commands],
        };
        return copy;
    }

    private static Dictionary<Zone, List<string>> CloneZones(Dictionary<Zone, List<string>> zones)
    {
        var d = new Dictionary<Zone, List<string>>(zones.Count);
        foreach (var (k, v) in zones) d[k] = [.. v];
        return d;
    }

    private static Statuses CloneStatuses(Statuses st)
    {
        var c = new Statuses();
        c.Stunned = st.Stunned;
        c.Confused = st.Confused;
        c.Tough = st.Tough;
        c.HeldStun = st.HeldStun;
        c.HeldConfuse = st.HeldConfuse;
        c.StunnedTimes = st.StunnedTimes;
        c.ConfusedTimes = st.ConfusedTimes;
        c.ToughTimes = st.ToughTimes;
        return c;
    }

    private static PlayerState ClonePlayer(PlayerState p) => new()
    {
        Id = p.Id,
        IdentityId = p.IdentityId,
        Form = p.Form,
        Health = p.Health,
        MaxHealth = p.MaxHealth,
        StartingHealth = p.StartingHealth,
        Status = CloneStatuses(p.Status),
        Eliminated = p.Eliminated,
        Identity = p.Identity,
        Zones = p.Zones is { } pz ? CloneZones(pz) : null,
        Area = p.Area,
        Version = p.Version,
    };

    private static EnemyState CloneEnemy(EnemyState e) => new()
    {
        Key = e.Key,
        Order = e.Order,
        Pile = e.Pile,
        Defeated = e.Defeated,
        CardId = e.CardId,
        Stage = e.Stage,
        Health = e.Health,
        MaxHealth = e.MaxHealth,
        Status = CloneStatuses(e.Status),
    };

    private static SchemeState CloneScheme(SchemeState sc) => new()
    {
        CardId = sc.CardId,
        Threat = sc.Threat,
        Limit = sc.Limit,
    };

    private static GameArea CloneArea(GameArea a) => new()
    {
        MainScheme = CloneScheme(a.MainScheme),
        Villains = a.Villains.Select(CloneEnemy).ToList(),
        ActiveVillain = a.ActiveVillain,
        Zones = CloneZones(a.Zones),
        Closed = a.Closed,
    };

    private static CardInstance CloneCard(CardInstance c) => c with
    {
        PaymentExhaustions = c.PaymentExhaustions is { } pe ? [.. pe] : null,
        DeferredDefeats = c.DeferredDefeats is { } dd ? new Dictionary<string, int>(dd, StringComparer.Ordinal) : null,
        Status = CloneStatuses(c.Status),
        Counters = new Dictionary<string, int>(c.Counters, StringComparer.Ordinal),
    };

    private static MissionState CloneMission(MissionState m) => new()
    {
        Scheme = m.Scheme,
        Team = m.Team,
        Overseer = m.Overseer,
        Threat = m.Threat,
        Attempts = m.Attempts,
        Finished = m.Finished,
        Defeated = m.Defeated,
        Discount = m.Discount,
        LastAttempt = m.LastAttempt,
        Discards = [.. m.Discards],
        Assigned = [.. m.Assigned],
        Participants = [.. m.Participants],
        UsedIcons = [.. m.UsedIcons],
        Damage = m.Damage,
    };

    private static PendingDecision CloneDecision(PendingDecision d) => d with
    {
        Options = [.. d.Options],
    };

    private static TriggerOffer CloneOffer(TriggerOffer o) => o with
    {
        Effects = o.Effects.Select(CloneEffect).ToList(),
    };

    private static InterruptWindow CloneWindow(InterruptWindow w) => new()
    {
        PaidTypes = w.PaidTypes is { } pt ? [.. pt] : null,
        Id = w.Id,
        Kind = w.Kind,
        SourceId = w.SourceId,
        TargetId = w.TargetId,
        Amount = w.Amount,
        AllowZeroThreat = w.AllowZeroThreat,
        OfferZeroContinuation = w.OfferZeroContinuation,
        Cancelled = w.Cancelled,
        Overkill = w.Overkill,
        Ranged = w.Ranged,
        Piercing = w.Piercing,
        Detail = w.Detail,
        Defeated = w.Defeated,
        UsedCards = [.. w.UsedCards],
        After = w.After.Select(CloneEffect).ToList(),
        Offers = w.Offers.Select(CloneOffer).ToList(),
        Home = w.Home,
        Passed = w.Passed is { } pa ? [.. pa] : null,
    };

    private static Activation CloneActivation(Activation a) => new()
    {
        RedirectDamageTo = a.RedirectDamageTo,
        ThwartIfUndamaged = a.ThwartIfUndamaged,
        Id = a.Id,
        EnemyId = a.EnemyId,
        EncounterCardId = a.EncounterCardId,
        Attack = a.Attack,
        TargetId = a.TargetId,
        DefenderId = a.DefenderId,
        DefenseSource = a.DefenseSource,
        UndamagedResponses = a.UndamagedResponses?.Select(CloneEffect).ToList(),
        DefenderSelected = a.DefenderSelected,
        AwaitingDefender = a.AwaitingDefender,
        Home = a.Home,
        BoostDealt = a.BoostDealt,
        SkipBaseBoost = a.SkipBaseBoost,
        Amount = a.Amount,
        Defense = a.Defense,
        DefenseBonus = a.DefenseBonus,
        DamageDealt = a.DamageDealt,
        IdentityDamageDealt = a.IdentityDamageDealt,
        IdentityDamageLimit = a.IdentityDamageLimit,
        AttackedAllyId = a.AttackedAllyId,
        SchemeReplacement = a.SchemeReplacement,
        AtAlly = a.AtAlly,
        ExtraBoostIcons = a.ExtraBoostIcons,
        Indirect = a.Indirect,
        Piercing = a.Piercing,
        Ranged = a.Ranged,
        NoBoostCards = a.NoBoostCards,
        IgnoreBoostEffects = a.IgnoreBoostEffects,
        RetaliateBonus = a.RetaliateBonus,
        OnlyTargetDefends = a.OnlyTargetDefends,
        PreventAll = a.PreventAll,
        Cancelled = a.Cancelled,
        Delayed = a.Delayed?.Select(CloneEffect).ToList(),
        ThreatPlaced = a.ThreatPlaced,
        DynamicAttackBonus = a.DynamicAttackBonus,
        Overkill = a.Overkill,
        StunDamaged = a.StunDamaged,
        StunDealt = a.StunDealt,
        AmountDealt = a.AmountDealt,
        DealtTo = a.DealtTo is { } dt ? [.. dt] : null,
        ReadyIfUndamaged = a.ReadyIfUndamaged,
        StunIfUndamaged = a.StunIfUndamaged,
        ChargeIds = [.. a.ChargeIds],
        BoostIds = [.. a.BoostIds],
        Then = a.Then.Select(CloneEffect).ToList(),
        Damaged = [.. a.Damaged],
    };

    private static Effect CloneEffect(Effect e) => e with
    {
        Cards = e.Cards is { } cs ? [.. cs] : null,
        Resume = e.Resume is { } rw ? CloneWindow(rw) : null,
        Suspended = e.Suspended is { } sa ? CloneActivation(sa) : null,
        Offers = e.Offers?.Select(CloneOffer).ToList(),
        Symbols = e.Symbols is { } sym ? [.. sym] : null,
        Rotation = e.Rotation is { } rot ? new ResponseRotation(rot.NextPlayerId, [.. rot.Passed]) : null,
    };
}
