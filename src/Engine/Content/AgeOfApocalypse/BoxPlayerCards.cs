using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45041")]
internal sealed class Goldballs : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.AllyAttacking && w.SourceId == id && s.Zones[Zone.PlayerDeck].Count > 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        e.Pause(s,id,"How many cards do you want to discard?",Enumerable.Range(0,Math.Min(3,s.Zones[Zone.PlayerDeck].Count)+1)
            .Select(n => (n.ToString(),$"Discard {n}",new List<Effect> { new(EffectKind.Chosen,id,Amount:n) })).ToList());
        return false;
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        if (x.Amount > 0 && GameEngine.PendingWindow(s) is {} w)
            w.Amount += e.DiscardTopOfDeck(s,x.Amount).Count;
    }
}

[Card("45042")]
internal sealed class Tempus : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => e.HasTrait(s,s.Player.IdentityId,"X-Men");
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EnemyActivating && GameEngine.IsVillain(s,w.SourceId) && !w.Cancelled &&
        (w.After.FirstOrDefault()?.Detail is "scheme" || w.After.FirstOrDefault()?.Detail == "normal" && s.Player.Form == Form.AlterEgo);
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        w.Cancelled = true;
        s.Cards[w.SourceId].Counters.Remove(GameEngine.ActivatingOffered);
        e.Discard(s,id);
        e.DealEncounter(s);
        return false;
    }
}

[Card("45043")]
internal sealed class BloodRage : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.HeroAttackResolved && w.Detail == "basic" && w.Defeated && s.Cards[id].Ready &&
        Controls(s,id) && s.Player.Health > 1 && s.Player.Status.Tough == 0;
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        Exhaust(s,id);
        e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,1),new(EffectKind.Draw,id,Amount:1));
        return false;
    }
}

[Card("45044")]
internal sealed class TestTheDefense : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e, GameState s, string id, InterruptWindow w) =>
        w.Kind == WindowKind.EventPlayed && Controls(s,id) && e.HasTrait(s,w.SourceId,"Attack");
    public override bool ResolveWindowAbility(GameEngine e, GameState s, string id, InterruptWindow w)
    {
        var counters = s.Cards[id].Counters;
        counters["test"] = counters.GetValueOrDefault("test") + 1;
        if (counters["test"] == 5)
        {
            e.Discard(s,id);
            e.Prepend(s,new Effect(EffectKind.Target,id,Amount:5,Detail:"damage"));
        }
        return false;
    }
}

[Card("45045")]
internal sealed class FullBodyCharge() : CoreSet.AttackEvent(8)
{
    public override void OnPlayed(GameEngine e, GameState s, string id, string? target, List<string> symbols)
    {
        if (e.CancelLabelled(s,id)) return;
        e.QueueTarget(s,id,EffectKind.Damage,8,2*s.Player.Health < GameEngine.StartingHitPoints(s) ? "attack-overkill" : "attack",target);
    }
}

[Card("45048")]
internal sealed class Triage : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.CardEnteredPlay && ev.SourceId == id && e.HealTargets(s).Any(c => e.HasTrait(s,c,"X-Men")))
            yield return new(id,AbilityType.Response,Offer:("Use Triage?","heal","Heal 2 damage"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect x)
    {
        var targets = e.HealTargets(s).Where(c => e.HasTrait(s,c,"X-Men")).ToList();
        if (targets.Count > 0) e.Pause(s,x.SourceId,"Heal an X-Men character.",targets.Select(c =>
            (c,e.TargetName(s,c),new List<Effect> { new(EffectKind.Heal,x.SourceId,c,2) })).ToList());
    }
}

[Card("45049")]
internal sealed class Cuckoos : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => e.HasTrait(s,s.Player.IdentityId,"X-Men");
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind == WindowKind.Treachery && s.Cards[id].Ready && s.Cards[id].Counters.GetValueOrDefault("psi") > 0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        Exhaust(s,id);
        e.SpendCounter(s,id,"psi");
        w.Cancelled = true;
        s.Cards[w.SourceId].Counters["internal:effects-cancelled"] = 1;
        var finish = s.Queue.FindIndex(x => x.Kind == EffectKind.FinishReveal && x.SourceId == w.SourceId);
        s.Queue.Insert(finish+1,new(EffectKind.Chosen,id));
        return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (e.TakeEncounter(s,Zone.Resolving) is {} card) e.Prepend(s,new Effect(EffectKind.RevealCard,card));
    }
}

[Card("45050")]
internal sealed class Bloodgem : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => e.HasTrait(s,s.Player.IdentityId,"Mystic");
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id) =>
        s.Cards[id].Ready && s.Player.Health > 2 && s.Player.Status.Tough == 0 ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)
    {
        Exhaust(s,id);
        e.DamageCharacter(s,s.Player.IdentityId,2,resolved:true);
    }
    public override CardPresentation Presentation => new(ResourceAbility:new("Wild","Exhaust and take 2 damage.","Requires a ready Bloodgem and 2 damage payable."));
}

[Card("45051")]
internal sealed class BasicSpell : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => e.HasTrait(s,s.Player.IdentityId,"Mystic") && s.Player.Form == Form.Hero;
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var choices = e.HealTargets(s).Where(c => s.Cards[c].Zone == Zone.Identity)
            .Select(c => (c,"Heal 3 damage from "+e.TargetName(s,c),new List<Effect> { new(EffectKind.Heal,id,c,3) })).ToList();
        if (e.SchemeTargets(s,id).Count > 0) choices.Add(("threat","Remove 3 threat",[new(EffectKind.Target,id,Amount:3,Detail:"scheme")]));
        if (e.EnemyTargets(s).Count > 0) choices.Add(("damage","Deal 3 damage",[new(EffectKind.Target,id,Amount:3,Detail:"damage")]));
        if (choices.Count > 0) e.Pause(s,id,"Choose a spell effect.",choices);
    }
}
