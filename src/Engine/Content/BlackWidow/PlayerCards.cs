using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.BlackWidow;

[Card("08011","50047")]
internal sealed class AgentCoulson : CardScript
{
    // Response: after Agent Coulson enters play, search your deck and discard pile for a Preparation card; shuffle.
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay&&ev.SourceId==id&&s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Any(c=>Preparation.Is(e,s,c)))
            yield return new(id,AbilityType.Response,Offer:("Agent Coulson: search for a Preparation card?","search","Search for a Preparation card"),Effects:[new(EffectKind.Chosen,id,Detail:"search")]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail=="search"){Preparation.Search(e,s,effect.SourceId,"Agent Coulson: choose a Preparation card.");return;}
        Move(s,effect.TargetId!,Zone.Hand);Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}
[Card("08012","50048")]
internal sealed class Quake : CardScript
{
    // Response: after a minion schemes, exhaust Quake → deal 2 damage to that minion.
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemySchemed&&ev.SourceId is {} minion&&s.Zones[Zone.Minions].Contains(minion)&&s.Zones[Zone.Allies].Contains(id)&&s.Cards[id].Ready)
            yield return new(id,AbilityType.Response,Offer:("Quake: deal 2 damage to "+e.DisplayName(s,minion)+"?","damage","Exhaust Quake: deal 2 damage"),Effects:[new(EffectKind.Chosen,id,minion)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(!s.Zones[Zone.Allies].Contains(effect.SourceId)||!s.Cards[effect.SourceId].Ready)return;
        Exhaust(s,effect.SourceId);if(s.Zones[Zone.Minions].Contains(effect.TargetId!))e.Prepend(s,new Effect(EffectKind.Damage,effect.SourceId,effect.TargetId,2,Detail:"damage"));
    }
}
[Card("08013","37014")]
internal sealed class StealthStrike : CardScript
{
    // Hero Action (attack): deal 4 damage to an enemy. If it is defeated by this attack, remove 2 threat from a scheme.
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;Emit(s,"Status","Stunned replaced the attack.",id);return;}
        e.QueueTarget(s,id,EffectKind.Damage,4,"attack",target);
        // The villain's stage before the attack: a stage change or a defeat means it was defeated.
        s.Queue.Add(new(EffectKind.Chosen,id,target,GameEngine.VillainOf(s,target)?.Stage??0));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var target=effect.TargetId!;
        var defeated=GameEngine.VillainOf(s,target) is {} villain?villain.Defeated||villain.Stage!=effect.Amount:!s.Zones[Zone.Minions].Contains(target);
        if(defeated)e.Prepend(s,new Effect(EffectKind.Target,effect.SourceId,Amount:2,Detail:"scheme"));
    }
}
[Card("08017")]
internal sealed class Counterintelligence : CardScript
{
    // Interrupt: when any amount of threat would be placed on the main scheme, discard → prevent 3 of it.
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.ThreatPlacement&&w.TargetId==s.MainScheme.CardId&&w.Amount>0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){e.Discard(s,id);w.Amount=Math.Max(0,w.Amount-3);e.Prepend(s,Preparation.Resolved(id));return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Discard Counterintelligence: prevent 3 threat.");
}
[Card("08018")]
internal sealed class Spycraft : CardScript
{
    // Play only if you control a Spy character. Interrupt: when you reveal an encounter card, discard →
    // cancel its effects and discard it; then reveal another card (as the Core Black Widow ally).
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>Preparation.SpyInPlay(e,s);
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.EncounterReveal&&ConcernsYou(s);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Discard(s,id);
        s.Queue.RemoveAll(x=>x.Kind==EffectKind.FinishReveal&&x.SourceId==w.SourceId);
        e.Discard(s,w.SourceId);w.Cancelled=true;e.FinishWindow(s);
        e.Prepend(s,Preparation.Resolved(id));
        if(e.TakeEncounter(s,Zone.Resolving) is {} next)e.Prepend(s,new Effect(EffectKind.RevealCard,next));
        return true;
    }
    public override CardPresentation Presentation=>new(OfferDescription:"Discard Spycraft: discard this encounter card and reveal another.");
}
[Card("08023", "13025", "23023")]
internal sealed class Quincarrier : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,"Avenger");
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Cards[id].Ready?["Wild"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>Exhaust(s,id);
    public override CardPresentation Presentation=>new(ResourceAbility:new("Wild","Exhaust to generate a wild resource.","Quincarrier is exhausted."));
}
[Card("08024")]
internal sealed class TargetAcquired : CardScript
{
    // Hero Response: after a boost card is turned faceup, discard → cancel that card's boost ability.
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.BoostRevealed&&s.Player.Form==Form.Hero&&e.Definition(s,w.SourceId).BoostStar&&!s.Cards[w.SourceId].Counters.ContainsKey("boost:ability-cancelled");
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){e.Discard(s,id);s.Cards[w.SourceId].Counters["boost:ability-cancelled"]=1;e.Prepend(s,Preparation.Resolved(id));return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Discard Target Acquired: cancel the boost ability.");
}
[Card("08030")]
internal sealed class Counterattack : CardScript
{
    // Hero Response (attack): after you take damage from an enemy attack, discard → deal that much damage to the enemy.
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked&&ev.TargetId==s.Player.IdentityId&&ev.Amount>0&&s.Player.Form==Form.Hero&&ev.SourceId is {} enemy&&e.EnemyTargets(s).Contains(enemy))
            yield return new(id,AbilityType.Response,Offer:($"Counterattack: deal {ev.Amount} damage to {e.DisplayName(s,enemy)}?","counter","Discard Counterattack: deal "+ev.Amount+" damage"),
                Effects:[new(EffectKind.Discard,id,id),new(EffectKind.Chosen,id,enemy,ev.Amount)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        // A stun replaces the attack, and then no Preparation response follows (FFG ruling, Oct 2024).
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;Emit(s,"Status","Stunned replaced the attack.",effect.SourceId);return;}
        e.Prepend(s,Preparation.Resolved(effect.SourceId));
        if(e.EnemyTargets(s).Contains(effect.TargetId!))e.Prepend(s,new Effect(EffectKind.Damage,effect.SourceId,effect.TargetId,effect.Amount,Detail:"attack"));
    }
}
[Card("08031")]
internal sealed class RapidResponse : CardScript
{
    // Hero Response: after an ally you control is defeated, discard → put it into play from your discard pile and deal 1 damage to it.
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AllyDefeated&&ev.SourceId is {} ally&&s.Player.Form==Form.Hero&&s.Zones[Zone.PlayerDiscard].Contains(ally)&&e.CanPutAlly(s,ally))
            yield return new(id,AbilityType.Response,Offer:("Rapid Response: return "+e.DisplayName(s,ally)+" to play?","return","Discard Rapid Response: return the ally"),
                Effects:[new(EffectKind.Discard,id,id),new(EffectKind.Chosen,id,ally),Preparation.Resolved(id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var ally=effect.TargetId!;if(!s.Zones[Zone.PlayerDiscard].Contains(ally)||!e.CanPutAlly(s,ally))return;
        e.PutAlly(s,ally);e.Prepend(s,new Effect(EffectKind.DamageFriendly,effect.SourceId,ally,1));
    }
}
[Card("08032")]
internal sealed class DefensiveStance : CardScript
{
    // Hero Interrupt: when you would take any amount of damage, discard → prevent 3 of it.
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind is WindowKind.AttackDamage or WindowKind.CharacterDamage&&w.TargetId==s.Player.IdentityId&&w.Amount>0&&s.Player.Form==Form.Hero;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){e.Discard(s,id);w.Amount=Math.Max(0,w.Amount-3);e.Prepend(s,Preparation.Resolved(id));return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Discard Defensive Stance: prevent 3 damage.");
}
[Card("08033")]
internal sealed class Espionage : CardScript
{
    // Play only if you control a Spy character. Interrupt: when surge would resolve, discard → draw 2 cards.
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>Preparation.SpyInPlay(e,s);
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.Surge;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){e.Discard(s,id);e.DrawCards(s,2);e.Prepend(s,Preparation.Resolved(id));return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Discard Espionage: draw 2 cards.");
}
// Printed resource values and deck limits are handled by the engine.
[Card("08020","08021","08022")] internal sealed class BasicResources : CardScript;
