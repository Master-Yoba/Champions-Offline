using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50034b")]
internal sealed class Infiltrate : CardScript
{
    public override void SetupBeforeDraw(GameEngine e, GameState s, string id) => MassForms.SetAside(s);
    public override void PlayerSetup(GameEngine e, GameState s, string id) => MassForms.Setup(e,s);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        id == s.Player.IdentityId && MassForms.In(s,id,"50035a");
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        if (MassForms.Change(e,s,id,"50035b") is { } change) e.Prepend(s,change);
    }
}

[Card("50035a","50035b")]
internal sealed class SuitForm : CardScript
{
    public override string CounterType => "threat";
    public override bool RedirectAttackToScheme(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].DefinitionId == "50035b" && !GameEngine.TextBlanked(s,id);
    public override int RedirectSchemeThreat(GameEngine e, GameState s, string id, int amount)
    {
        if (s.Cards[id].Counters.GetValueOrDefault("threat") > 5) return 0;
        e.PlaceCounters(s,id,id,1);
        return 1;
    }
}

[Card("50034a")]
internal sealed class GatherIntel : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.BasicPowerUsed && w.Detail == "thwart" && w.SourceId == id &&
        MassForms.Of(s,s.CurrentPlayer) != null;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.PlaceCounters(s,id,MassForms.Of(s,s.CurrentPlayer)!,1);
        return false;
    }
    public override bool BeforeHeroAttack(GameEngine e, GameState s, string id, InterruptWindow window)
    {
        if (MassForms.Of(s,s.CurrentPlayer) is not { } form || GameEngine.TextBlanked(s,id)) return false;
        var change = MassForms.Change(e,s,id,"50035a");
        if (change == null && s.Cards[form].Counters.GetValueOrDefault("threat") == 0) return false;
        window.Id = NextId(s);
        e.Prepend(s,new Effect(EffectKind.Chosen,id,form,Resume:window));
        if (change != null) e.Prepend(s,change);
        return true;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var form = effect.TargetId!;
        var window = effect.Resume!;
        var limit = Math.Min(3,s.Cards[form].Counters.GetValueOrDefault("threat"));
        if (effect.Detail == null && limit > 0 && !GameEngine.TextBlanked(s,form))
        {
            e.Pause(s,effect.SourceId,"Remove threat from Assault for extra damage.",
                Enumerable.Range(0,limit+1).Select(n => (n.ToString(),$"Remove {n} for +{n} damage",
                    new List<Effect>{effect with {Detail="spend",Amount=n}})).ToList());
            return;
        }
        if (effect.Amount > 0)
        {
            s.Cards[form].Counters["threat"] -= effect.Amount;
            if (window.Kind == WindowKind.EventPlaying)
            {
                var counters = s.Cards[window.SourceId].Counters;
                counters["event:damage"] = counters.GetValueOrDefault("event:damage") + effect.Amount;
            }
            else window.Amount += effect.Amount;
        }
        e.Prepend(s,new Effect(EffectKind.ResumeWindow,effect.SourceId,Resume:window));
    }
}

internal static class Intel
{
    internal static string? Suit(GameState s) => s.Zones[Zone.Upgrades].FirstOrDefault(c =>
        s.Cards[c].DefinitionId is "50035a" or "50035b");
    internal static int Count(GameState s) => Suit(s) is { } suit ? s.Cards[suit].Counters.GetValueOrDefault("threat") : 0;
    internal static void Spend(GameEngine e, GameState s) => e.SpendCounter(s,Suit(s)!,"threat",false);
    internal static void Add(GameEngine e, GameState s, string source, int amount)
    {
        if (amount > 0 && Suit(s) is { } suit) e.PlaceCounters(s,source,suit,amount);
    }
    internal static void Stealth(GameEngine e, GameState s, string id)
    {
        if (MassForms.Change(e,s,id,"50035b") is { } change) e.Prepend(s,change);
    }
}

[Card("50040")]
internal sealed class FlyingCar : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.Hero && s.Cards[id].Ready && Intel.Count(s) > 0 &&
        (!s.Cards[s.Player.IdentityId].Ready && CanReady(s,s.Player.IdentityId) || !e.HasTrait(s,s.Player.IdentityId,"Aerial"));
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        Intel.Spend(e,s);
        if (CanReady(s,s.Player.IdentityId)) Ready(s,s.Player.IdentityId);
        GameEngine.AddLastingEffect(s,new(LastingKind.Trait,id,1,Expiry.EndOfRound,s.Player.IdentityId,Trait:"Aerial"));
    }
}

[Card("50041")]
internal sealed class SafeHouse : CardScript
{
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form == Form.AlterEgo && s.Cards[id].Ready && (Intel.Suit(s) != null || e.HealTargets(s).Contains(s.Player.IdentityId));
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        var options = new List<(string,string,List<Effect>)>();
        if (Intel.Suit(s) != null) options.Add(("threat","Place a threat on your suit",[new(EffectKind.Chosen,id)]));
        if (e.HealTargets(s).Contains(s.Player.IdentityId)) options.Add(("heal","Heal 2 damage",[new(EffectKind.Heal,id,s.Player.IdentityId,2)]));
        e.Pause(s,id,"Choose an effect.",options);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Intel.Add(e,s,effect.SourceId,1);
}

[Card("50044")]
internal sealed class Watch : CardScript
{
    public override bool SpendsResourcesSeparately => true;
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e, GameState s, string id) =>
        s.Cards[id].Ready ? Enumerable.Repeat("Mental",Math.Min(2,Intel.Count(s))) : [];
    public override void SpendResourceAbility(GameEngine e, GameState s, string id)
    {
        var watch = GameEngine.ResourceCard(id);
        if (s.Cards[watch].Ready) Exhaust(s,watch);
        Intel.Spend(e,s);
    }
    public override CardPresentation Presentation => new(ResourceAbility:new("Mental",
        "Exhaust and remove up to two threat from your suit for one mental resource each.",
        "Requires a ready watch and threat on the suit."));
}

[Card("50042","50043","50045")]
internal sealed class FuryPreparation : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        s.Zones[Zone.Upgrades].Contains(id) && s.Cards[id].DefinitionId switch
        {
            "50042" => w.Kind == WindowKind.AttackDamage && w.Amount > 0 && w.TargetId == s.Player.IdentityId,
            "50043" => w.Kind == WindowKind.ThreatPlacement && w.TargetId == s.MainScheme.CardId &&
                w.Amount > 0 && s.Player.Form == Form.Hero && Intel.Suit(s) != null,
            _ => w.Kind == WindowKind.Treachery && w.TargetId == s.Player.IdentityId && Intel.Count(s) > 0
        };
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Discard(s,id);
        if (w.Kind == WindowKind.ThreatPlacement)
        {
            s.Window = null;
            e.Pause(s,id,"Move threat to the suit instead.",Enumerable.Range(0,Math.Min(3,w.Amount)+1)
                .Select(n => (n.ToString(),$"Move {n}",new List<Effect>{new(EffectKind.Chosen,id,Amount:n,Resume:w)})).ToList());
            return true;
        }
        if (w.Kind == WindowKind.AttackDamage) w.Amount = 0;
        else
        {
            Intel.Spend(e,s);
            w.Cancelled = true;
            s.Cards[w.SourceId].Counters["internal:effects-cancelled"] = 1;
        }
        e.Prepend(s,BlackWidow.Preparation.Resolved(id));
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Intel.Add(e,s,effect.SourceId,effect.Amount);
        var window = effect.Resume!;
        window.Amount = Math.Max(0, window.Amount - effect.Amount);
        e.Prepend(s,BlackWidow.Preparation.Resolved(effect.SourceId),new Effect(EffectKind.ResumeWindow,effect.SourceId,Resume:window));
    }
}

[Card("50046")]
internal sealed class SecretAgent : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.PreparationResolved && s.Player.Form == Form.Hero && Controls(s,w.SourceId) &&
        Intel.Suit(s) != null && e.SchemeTargets(s,id).Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Prepend(s,new Effect(EffectKind.Chosen,id));
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id = effect.SourceId;
        if (effect.TargetId is { } target) Intel.Add(e,s,id,e.RemoveSchemeThreat(s,target,1,id));
        else
        {
            var options = e.SchemeTargets(s,id).Select(c => (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList();
            if (options.Count > 0) e.Pause(s,id,"Move one threat from a scheme.",options);
        }
    }
}
