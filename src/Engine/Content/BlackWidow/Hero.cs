using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.BlackWidow;

// Preparation upgrades discard themselves to use their ability. After one resolves, a
// PreparationResolved window offers Widowmaker and Synth-Suit (RR errata: "resolve", not "trigger").
internal static class Preparation
{
    public const string Trait="Preparation";
    public static bool Is(GameEngine e,GameState s,string id)=>e.HasTrait(s,id,Trait);
    public static Effect Resolved(string id)=>new(EffectKind.AfterWindow,id,id,Detail:nameof(WindowKind.PreparationResolved));
    public static List<string> InPlay(GameEngine e,GameState s)=>s.Zones[Zone.Upgrades].Where(c=>Controls(s, c)&&Is(e,s,c)).ToList();
    public static bool SpyInPlay(GameEngine e,GameState s)=>s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Any(c=>e.HasTrait(s,c,"Spy"));
    // Search deck and discard pile for a Preparation card (one option per card name), then shuffle.
    public static void Search(GameEngine e,GameState s,string source,string prompt,bool deck=true)
    {
        var found=(deck?s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]):s.Zones[Zone.PlayerDiscard]).Where(c=>Is(e,s,c)).GroupBy(c=>s.Cards[c].DefinitionId).Select(g=>g.First()).ToList();
        if(found.Count==0){if(deck)Shuffle(s,Zone.PlayerDeck,e.Rng);return;}
        e.Pause(s,source,prompt,found.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,source,c,Detail:"found")})).ToList());
    }
}
[Card("08001a")]
internal sealed class BlackWidowHero : CardScript
{
    // Widowmaker — Response: after you resolve the ability of a Preparation card you control, deal 1 damage to an enemy.
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.PreparationResolved&&e.EnemyTargets(s).Count>0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){e.Prepend(s,new Effect(EffectKind.Target,id,Amount:1,Detail:"damage"));return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Widowmaker: deal 1 damage to an enemy.");
}
[Card("08001b")]
internal sealed class NatashaRomanoff : CardScript
{
    // Mission Prep — Response: after you play a Preparation card, draw 1 card (limit once per phase).
    private static string Key(GameState s)=>"mission-prep:"+(s.Phase is Phase.Villain or Phase.VillainBoundary?"villain":"player");
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay&&ev.SourceId is {} card&&Controls(s, card)&&Preparation.Is(e,s,card)&&s.RoundUses.GetValueOrDefault(Key(s))==0)
            yield return new(id,AbilityType.Response,Offer:("Mission Prep: draw 1 card?","draw","Draw 1 card"),Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect){UseLimit(s.RoundUses,Key(s));e.DrawCards(s,1);}
}
[Card("08002")]
internal sealed class WinterSoldier : CardScript
{
    public override int OwnCostModifier(GameEngine e,GameState s,string id)=>-Preparation.InPlay(e,s).Count;
}
[Card("08003")]
internal sealed class CovertOps : CardScript
{
    // Action (thwart): remove 4 threat from a scheme. Confuse the villain. Confused replaces the whole
    // thwart. It can be played to confuse the villain alone when no scheme can lose threat (FFG ruling).
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(s.Player.Status.Confused>0){s.Player.Status.Confused--;Emit(s,"Status","Confused replaced the thwart.",id);return;}
        e.QueueTarget(s,id,EffectKind.RemoveThreat,4,"scheme");s.Queue.Add(new(EffectKind.Chosen,id));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(s.Villain.Health>0){s.Villain.Status.Confused=1;Emit(s,"Status","Confused "+e.DisplayName(s,s.Villain.CardId)+".",effect.SourceId,s.Villain.CardId);}}
}
[Card("08004")]
internal sealed class DanceOfDeath : CardScript
{
    // Hero Action: three attacks in order, 1, 2 and 3 damage to an enemy each. A stunned hero
    // loses only the first (RR FAQ): each is a separate attack.
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var first=1;
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;Emit(s,"Status","Stunned replaced the first attack.",id);first=2;}
        for(var amount=first;amount<=3;amount++)s.Queue.Add(new(EffectKind.Target,id,Amount:amount,Detail:"attack"));
    }
}
[Card("08005")]
internal sealed class SafeHouse29 : CardScript
{
    // Alter-Ego Action: exhaust and choose a Preparation card in your discard pile → add it to your hand.
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo&&s.Cards[id].Ready&&s.Zones[Zone.PlayerDiscard].Any(c=>Preparation.Is(e,s,c));
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>Preparation.Search(e,s,id,"Safe House #29: choose a Preparation card.",deck:false);
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)=>Move(s,effect.TargetId!,Zone.Hand);
}
[Card("08006")]
internal sealed class Attacrobatics : CardScript
{
    // Hero Interrupt (attack): when a boost card is turned faceup, discard → cancel its boost icons
    // and deal 1 damage to the villain per icon cancelled. A card with no icons is no target (RR FAQ).
    // When the villain cannot be attacked (Guard, Distracting Taunts) it still cancels the icons (FFG
    // ruling, Oct 2024). A stun replaces the whole ability, and then no Preparation response follows.
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.BoostRevealed&&w.Amount>0&&s.Player.Form==Form.Hero;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Discard(s,id);
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;Emit(s,"Status","Stunned replaced the attack.",id);return false;}
        var icons=w.Amount;w.Amount=0;s.Cards[w.SourceId].Counters["boost:cancelled"]=1;
        if(e.EnemyTargets(s,true).Contains(w.TargetId))e.Prepend(s,new Effect(EffectKind.Damage,id,w.TargetId,icons,Detail:"attack"),Preparation.Resolved(id));
        else e.Prepend(s,Preparation.Resolved(id));
        return false;
    }
    public override CardPresentation Presentation=>new(OfferDescription:"Discard Attacrobatics: cancel the boost icons and deal that much damage to the villain.");
}
[Card("08007")]
internal sealed class BlackWidowsGauntlet : CardScript
{
    public override bool ResourceFor(GameEngine e,GameState s,string id,string? payingFor)=>payingFor is not null&&Preparation.Is(e,s,payingFor);
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id)=>s.Cards[id].Ready?["Wild"]:[];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id)=>Exhaust(s,id);
    public override CardPresentation Presentation=>new(ResourceAbility:new("Wild","Generate a wild resource for a Preparation card.","Requires a Preparation payment and a ready Gauntlet."));
}
[Card("08008")]
internal sealed class GrapplingHook : CardScript
{
    // Hero Interrupt: when you reveal a treachery, discard → cancel its effects and discard it. All its
    // effects, keywords included (FFG ruling: Grappling Hook cancels surge); the card is still revealed.
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.Treachery&&s.Player.Form==Form.Hero;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {e.Discard(s,id);w.Cancelled=true;s.Cards[w.SourceId].Counters["internal:effects-cancelled"]=1;e.Prepend(s,Preparation.Resolved(id));return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Discard Grappling Hook: cancel the treachery.");
}
[Card("08009")]
internal sealed class SynthSuit : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>target==s.Player.IdentityId&&s.Player.Form==Form.Hero&&stat==Stat.Defense?1:0;
    // Hero Response: after you resolve the ability of a Preparation card you control, exhaust → ready Black Widow.
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.PreparationResolved&&s.Player.Form==Form.Hero&&s.Cards[id].Ready&&!s.Cards[s.Player.IdentityId].Ready&&CanReady(s,s.Player.IdentityId);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w){Exhaust(s,id);Ready(s,s.Player.IdentityId);return false;}
    public override CardPresentation Presentation=>new(OfferDescription:"Exhaust Synth-Suit to ready Black Widow.");
}
[Card("08010")]
internal sealed class WidowsBite : CardScript
{
    // Hero Response (attack): after a minion enters play, discard → deal 2 damage to it and stun it.
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.MinionEntered&&s.Player.Form==Form.Hero&&s.Zones[Zone.Minions].Contains(w.TargetId);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Discard(s,id);
        if(s.Player.Status.Stunned>0){s.Player.Status.Stunned--;Emit(s,"Status","Stunned replaced the attack.",id);return false;}
        e.Prepend(s,new Effect(EffectKind.Damage,id,w.TargetId,2,Detail:"attack"),new Effect(EffectKind.Chosen,id,w.TargetId),Preparation.Resolved(id));return false;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(s.Zones[Zone.Minions].Contains(effect.TargetId!)){s.Cards[effect.TargetId!].Status.Stunned=1;Emit(s,"Status","Stunned "+e.DisplayName(s,effect.TargetId!)+".",effect.SourceId,effect.TargetId);}}
    public override CardPresentation Presentation=>new(OfferDescription:"Discard Widow's Bite: deal 2 damage to the minion and stun it.");
}
