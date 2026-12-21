using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    // RR Defense: a [[Defense]] interrupt event played against an undefended attack makes the
    // hero its defender, whichever hero plays it (Shield Block, Backflip, Wiggle Room).
    // A cancelled one (RR Labeled Ability: Crosscounter while stunned or confused) defends nothing.
    private bool StartsHeroDefense(GameState s,string id)=>HasTrait(s,id,"Defense")&&s.Player.Form==Form.Hero&&s.Activation is {Attack:true,DefenderId:null}&&!LabelCancelled(s,id);
    // The labels of an event's ability ("Hero Interrupt (attack/defense/thwart)").
    internal static string[] Labels(CardDefinition d)=>System.Text.RegularExpressions.Regex.Match(d.Text,@"</b>\s*<i>\(([a-z/]+)\)</i>") is {Success:true} m?m.Groups[1].Value.Split('/'):[];
    // RR Labeled Ability: a status card that cancels any of the ability's labels (stunned: attack, confused: thwart) cancels
    // the entire ability except its costs. Only multi-labelled abilities need this; single labels are handled as they
    // resolve.
    internal bool LabelCancelled(GameState s,string id)=> (Script(s,id).PlayLabels(this,s,id)??Labels(Definition(s,id))) is var labels&&(labels.Contains("attack")&&s.Player.Status.Stunned>0||labels.Contains("thwart")&&s.Player.Status.Confused>0);
    // Cancels the ability if a status card does, removing each status card that cancels one of its labels.
    internal bool CancelLabelled(GameState s,string id)
    {
        if(!LabelCancelled(s,id))return false;
        var labels=Script(s,id).PlayLabels(this,s,id)??Labels(Definition(s,id));var removed=new List<string>();
        if(labels.Contains("attack")&&s.Player.Status.Stunned>0){s.Player.Status.Stunned--;removed.Add("stunned");}
        if(labels.Contains("thwart")&&s.Player.Status.Confused>0){s.Player.Status.Confused--;removed.Add("confused");}
        s.Cards[id].Counters[StatusReplaced]=1;
        Emit(s,"Status",$"{Definition(s,id).Name} is cancelled: {string.Join(" and ",removed)} removed.",id);
        return true;
    }
    // On an event whose ability a stunned or confused status card replaced: it was not resolved (FFG ruling 165).
    public const string StatusReplaced="internal:status-replaced";
    private void BeginEvent(GameState s,string id,string? target,List<string> symbols,InterruptWindow? interrupt=null)
    {
        s.Cards[id].Counters.Remove(StatusReplaced);
        Move(s,id,Zone.Resolving);
        // Spending a resource can offer an interrupt to this event. All sources have been
        // paid, so a card drawn by one of these interrupts cannot pay for the same event.
        var offers=s.Queue.FindAll(q=>q.Kind==EffectKind.OfferTriggers && q.TargetId==id);
        var afterSpend=s.Queue.FindAll(q=>q.Kind==EffectKind.Chosen && q.Detail=="resource-after");
        if(afterSpend.Count>0) s.Queue.RemoveAll(q=>q.Kind==EffectKind.Chosen && q.Detail=="resource-after");
        Prepend(s,new Effect(EffectKind.ResolveEvent,id,target,Symbols:symbols,Resume:interrupt));
        if(offers.Count==0 && afterSpend.Count==0) OpenAfterWindow(s,WindowKind.EventPlaying,id,s.Player.IdentityId);
        else
        {
            s.Queue.RemoveAll(q=>q.Kind==EffectKind.OfferTriggers && q.TargetId==id);
            Prepend(s,new Effect(EffectKind.AfterWindow,id,s.Player.IdentityId,Detail:nameof(WindowKind.EventPlaying)));
            s.Queue.InsertRange(0,offers);
            s.Queue.InsertRange(0,afterSpend);
        }
    }
    private void ResolveEvent(GameState s,Effect effect)
    {
        // RR Defense: the hero becomes defender before the event resolves, with
        // neither an exhaust cost nor basic DEF reduction. Existing allies keep defense.
        // At attack initiation the card declares a defender before SelectDefender opens HeroDefending.
        if(effect.Resume is { Kind: not WindowKind.AttackInitiated }&&effect.Detail!="defense-started"&&StartsHeroDefense(s,effect.SourceId)&&s.Activation is {} attack)
        {
            attack.DefenderId=s.Player.IdentityId;attack.TargetId=s.Player.IdentityId;
            Prepend(s,effect with {Detail="defense-started"});OpenAfterWindow(s,WindowKind.HeroDefending,attack.EnemyId,s.Player.IdentityId);return;
        }
        if(effect.Resume is {} w)
        {
            // Interrupts see the pending queue (Backflip marks the activation as prevented) and,
            // like other window effects, prepend what they add; the event finishes after those.
            var before=s.Queue.Count;var last=before>0?s.Queue[^1]:null;s.Window=w;
            var finished=Script(s,effect.SourceId).ResolveInterrupt(this,s,effect.SourceId,w,effect.Symbols??[]);
            if(s.Phase==Phase.GameOver)return;
            if(!finished)s.Window=null;
            // An effect the interrupt appended (QueueTarget: Forcefield Projection's 3 damage) resolves with the ones it prepended,
            // before the event finishes and the window resumes, not after what was already pending (C14.2: after an enemy's
            // activation had finished, in another player's perspective).
            var lastAt=last is null?-1:s.Queue.FindLastIndex(q=>ReferenceEquals(q,last));
            var appended=lastAt>=0&&lastAt<s.Queue.Count-1?s.Queue.GetRange(lastAt+1,s.Queue.Count-lastAt-1):[];
            s.Queue.RemoveRange(s.Queue.Count-appended.Count,appended.Count);
            var at=Math.Max(0,s.Queue.Count-before);
            s.Queue.InsertRange(at,appended);at+=appended.Count;
            s.Queue.Insert(at,new(EffectKind.FinishEvent,effect.SourceId,Symbols:effect.Symbols?.Distinct().ToList()));
            if(!finished)s.Queue.Insert(at+1,new(EffectKind.ResumeWindow,w.SourceId,Resume:w));
            return;
        }
        var pending=s.Queue.ToList();s.Queue.Clear();
        Script(s,effect.SourceId).OnPlayed(this,s,effect.SourceId,effect.TargetId,effect.Symbols??[]);
        if(s.Phase==Phase.GameOver)return;
        s.Queue.Add(new(EffectKind.FinishEvent,effect.SourceId,Symbols:effect.Symbols?.Distinct().ToList()));
        s.Queue.AddRange(pending);
    }
    // A resolved event goes to its destination; one shuffled into the encounter deck (the Cosmic Entity events) joins the
    // active villain's deck, where it is an encounter card (FFG rulings, July 2023 and January 2026).
    internal void PlaceEvent(GameState s,string id,Zone destination)
    {
        Move(s,id,destination);
        if(destination!=Zone.EncounterDeck)return;
        s.Cards[id].Pile=s.Villain.Pile;ShufflePile(s,s.Villain.Pile);
        Emit(s,"Shuffle",Definition(s,id).Name+" is shuffled into the encounter deck.",id);
    }
    internal void AfterPlayerAbility(GameState s, string source)
    {
        foreach (var id in s.Zones[Zone.Attachments].ToArray())
            Script(s, id).AfterPlayerAbility(this, s, id, source);
    }

    private void FinishEvent(GameState s,string id,List<string>? paidTypes)
    {
        var cleared=s.Cards[id].Counters.Remove("event:cleared");
        PlaceEvent(s,id,s.Cards[id].Counters.Remove("event:return")?Zone.Hand:Script(s,id).EventDestination(this,s,id));
        s.Cards[id].Counters.Remove("event:attack-resource");s.Cards[id].Counters.Remove("event:damage");s.Cards[id].Counters.Remove("event:threat");
        s.Cards[id].Counters.Remove("event:pierce-first");
        s.Cards[id].Counters.Remove("event:charges");
        AfterPlayerAbility(s,id);
        OpenAfterWindow(s,WindowKind.EventPlayed,id,s.Player.IdentityId,detail:cleared?"cleared":null,paidTypes:paidTypes);
    }
    // Counterspell: an attachment on your hero cancels an event you play, then is discarded. Status
    // cards come first: an attack event played while stunned only removes the stun and leaves
    // Counterspell attached (FFG ruling, Oct 2024); likewise a thwart event while confused.
    private bool EventCountered(GameState s,string id)
    {
        var d=Definition(s,id);
        if(d.Type!="event"||d.Text.Contains("(attack)",StringComparison.Ordinal)&&s.Player.Status.Stunned>0||d.Text.Contains("(thwart)",StringComparison.Ordinal)&&s.Player.Status.Confused>0)return false;
        if(d.Text.Contains("(attack)",StringComparison.Ordinal)&&HeroAttackWebbed(s))return true;
        if(d.Text.Contains("(thwart)",StringComparison.Ordinal)&&HeroAttackWebbed(s,thwart:true))return true;
        if(!Script(s,id).CannotBeCanceled && s.Zones[Zone.Minions].Any(m=>Script(s,m).CounterPlayedEvent(this,s,m,id)))return true;
        if(s.Zones[Zone.Attachments].FirstOrDefault(a=>Script(s,a).CancelsAnyPlayedEvent || s.Cards[a].AttachedTo==s.Player.IdentityId&&Script(s,a).CancelsPlayedEvents) is not {} counter)return false;
        Emit(s,"Cancel",Definition(s,counter).Name+" cancelled "+d.Name+".",counter,id);
        Discard(s,counter);
        Notify(s,"ForcedInterrupt",Definition(s,counter).Name+" cancelled "+d.Name+".",counter);
        return true;
    }
    // Webbed Up: discarded instead of the hero's attack, then the hero is stunned. Status cards come first (the caller has
    // already let a stun cancel the attack).
    internal bool HeroAttackWebbed(GameState s,bool thwart=false)
    {
        if(s.Zones[Zone.Attachments].FirstOrDefault(a=>s.Cards[a].AttachedTo==s.Player.IdentityId&&(thwart ? Script(s,a).CancelsHeroThwarts : Script(s,a).CancelsHeroAttacks)) is not {} web)return false;
        Discard(s,web);
        if(Script(s,web).CancelsHeroThwarts){Notify(s,"ForcedInterrupt",Definition(s,web).Name+": discarded instead of the "+(thwart?"thwart":"attack")+".",web);return true;}
        s.Player.Status.Stunned=1;
        Notify(s,"ForcedInterrupt",Definition(s,web).Name+": discarded instead of the attack; you are stunned.",web);
        return true;
    }
    // "Resources of the same type" (Kree Combat Armor): one type, wild standing in for it.
    internal static bool SameResources(IEnumerable<string> symbols)=>symbols.Where(x=>x!="Wild").Distinct().Count()<=1;
    internal bool CanPaySame(GameState s,int count)=>new[]{"Energy","Mental","Physical"}.Any(t=>CanPaySymbols(s,Enumerable.Repeat(t,count)));
    internal static bool DifferentResources(IEnumerable<string> symbols)
    {
        var list=symbols.ToList();return list.Count>=2&&(list.Contains("Wild")||list.Distinct().Count()>1);
    }
    internal bool CanPayDifferent(GameState s)=>DifferentResources(ResourceAbilities(s).Select(a=>a.Symbol).Concat(s.Zones[Zone.Hand].Where(id=>CanSpendFromHand(s,id)).SelectMany(id=>HandResources(s,id).SelectMany(r=>Enumerable.Repeat(r.Symbol,r.Amount)))));
    // RR Amplify Icon: each amplify icon in play adds a boost icon to every boost card turned faceup during an enemy
    // activation ("Each boost card gains [boost]").
    public int AmplifyIcons(GameState s)=>AmplifySources(s).Sum(x=>x.Count);
    public IEnumerable<(string Id,int Count)> AmplifySources(GameState s)=>s.Zones[Zone.MainScheme].Concat(s.Zones[Zone.SideSchemes]).Concat(s.Zones[Zone.Environments])
        .Concat(s.Zones[Zone.Attachments]).Concat(s.Zones[Zone.Villain]).Concat(s.Zones[Zone.Minions]).Concat(PlayerIconSources(s)).Select(id=>(id,Script(s,id).SuppressAmplify(s,id)||SuppressedIcons(s,id)?0:Definition(s,id).Amplify+Script(s,id).AdditionalAmplify(s,id))).Where(x=>x.Item2>0);
    // The boost icons on an encounter card: printed, its own bonus (Time-Travel Tactics) and cards in play (The Next
    // Evolution).
    public int BoostIcons(GameState s,string id)=>Math.Max(0,Definition(s,id).Boost+Script(s,id).BoostIconBonus(this,s,id)+ModifierSources(s).Sum(m=>Script(s,m).BoostIconModifier(this,s,m,id)));
    // Boost icons as counted (Scarlet Witch rulesheet): Chaos Control replaces the count and her Crest adjusts it by 1,
    // recorded on the card during its count's window and used up here.
    internal const string CountOverride="boost:override",CountDelta="boost:delta";
    public int CountedBoostIcons(GameState s,string id)
    {
        var c=s.Cards[id].Counters;var icons=c.Remove(CountOverride,out var o)?o:BoostIcons(s,id);
        if(c.Remove(CountDelta,out var d))icons+=d;
        return Math.Max(0,icons);
    }
    // Count the boost icons on each card in turn, with a window for the abilities that change a count (Chaos Control,
    // the Crest); the source's continuation then reads CountedBoostIcons.
    public static IEnumerable<Effect> CountBoostEffects(string source,IEnumerable<string> cards)=>cards.Select(c=>new Effect(EffectKind.CountBoost,source,c));
    // A card that counts the boost icons on encounter cards: each card's count window now, then the source's continuation
    // (EffectKind.Chosen with Detail and the counted Cards) reads CountedIcons (Chaos Control answers every count: Scarlet
    // Witch rulesheet; Q3.3 P1).
    internal void CountBoostIconsThen(GameState s,string source,List<string> cards,string detail,string? target=null)=>
        Prepend(s,[.. CountBoostEffects(source,cards),new Effect(EffectKind.Chosen,source,target,Detail:detail,Cards:cards)]);
    internal int CountedIcons(GameState s,IEnumerable<string>? cards)=>(cards??[]).Where(s.Cards.ContainsKey).Sum(c=>CountedBoostIcons(s,c));
    private void CountBoost(GameState s,Effect e)
    {
        if(e.TargetId is not {} card||!s.Cards.ContainsKey(card))return;
        var w=new InterruptWindow{Kind=WindowKind.BoostCounted,SourceId=card,TargetId=e.SourceId,Amount=BoostIcons(s,card)};
        if(Options(s,w).Count>0){w.Id=NextId(s);s.Window=w;}
    }
    private void RevealNextBoost(GameState s,int index)
    {
        var a=s.Activation!;
        if(index>=a.BoostIds.Count){Prepend(s,new Effect(EffectKind.FinishBoosts,a.EnemyId));return;}
        var id=a.BoostIds[index];
        Prepend(s,new Effect(EffectKind.FinishBoostCard,id),new Effect(EffectKind.BoostCard,a.EnemyId,Amount:index+1));
        // "When a boost card on an enemy attacking you would be turned faceup" (Defiance), before it is: any enemy's attack.
        var turning=TurningWindow(s,id);
        if(a.Attack&&Options(s,turning).Count>0){turning.Id=NextId(s);s.Window=turning;}
        else OpenBoostRevealed(s,id);
    }
    internal InterruptWindow TurningWindow(GameState s,string id)=>new(){Kind=WindowKind.BoostTurning,SourceId=id,TargetId=s.Activation!.EnemyId,Detail=s.Activation.Attack?"attack":"scheme"};
    // The boost card is faceup: its window, unless it was discarded instead (Defiance).
    private InterruptWindow RevealedBoostWindow(GameState s,Activation a,string id) => new()
    {
        // Keep villain-only interrupts out of minion attacks.
        Kind=IsVillain(s,a.EnemyId)?WindowKind.BoostRevealed:WindowKind.MinionBoostRevealed,
        SourceId=id,TargetId=a.EnemyId,Amount=BoostIcons(s,id),Detail=a.Attack?"attack":"scheme"
    };
    private void OpenBoostRevealed(GameState s,string id)
    {
        if(s.Cards[id].Zone!=Zone.Boost)return;
        var w=RevealedBoostWindow(s,s.Activation!,id);
        if(Options(s,w).Count>0){w.Id=NextId(s);s.Window=w;}
    }
    private void FinishBoostCard(GameState s,string id)
    {
        var a=s.Activation!;var d=Definition(s,id);
        // Discarded instead of turned faceup (Defiance): no icons, no boost ability.
        if(s.Cards[id].Zone!=Zone.Boost)return;
        var icons=s.Cards[id].Counters.Remove("boost:cancelled")||a.IgnoreBoostEffects?0:CountedBoostIcons(s,id)+AmplifyIcons(s)+a.ExtraBoostIcons;
        // A cancelled boost ability (Target Acquired) keeps the card's icons.
        a.Amount+=icons;if(!s.Cards[id].Counters.Remove("boost:ability-cancelled")&&!a.IgnoreBoostEffects)ResolveBoostAbility(s,id,a);
        if(s.Phase!=Phase.GameOver&&s.Cards[id].Zone==Zone.Boost&&s.Cards.ContainsKey(a.EnemyId))Script(s,a.EnemyId).AfterBoostResolved(this,s,a.EnemyId,id,a);
        Emit(s,"Boost",$"{d.Name}: {icons} boost icon(s)"+(d.BoostStar?" and a boost ability.":"."),id);
    }
    private void FinishBoosts(GameState s)
    {
        var a=s.Activation!;Prepend(s,new Effect(EffectKind.ResolveActivation,a.EnemyId));
        if(a.BoostIds.Count>0&&a.Attack)Notify(s,"BoostReveal",$"{TargetName(s,a.EnemyId)} attack: {a.Amount} before defense.",a.BoostIds.ToArray());
    }
    // A defeated attacker's attack, or a cancelled one, ends. A hero who defended by cancelling it has still defended
    // (FFG ruling 114: Grasping Tendrils, then Indomitable).
    private void CancelDefeatedAttack(GameState s)
    {
        if(s.Activation is not {} a||EnemyTargets(s).Contains(a.EnemyId)&&!a.Cancelled)return;
        s.Queue.RemoveAll(e=>e.SourceId==a.EnemyId&&e.Kind is EffectKind.SelectDefender or EffectKind.RevealBoost);
        // The activation still ends, so "at the end of this activation" attachments are discarded (FFG ruling 153: Master of
        // the Stones and Grasping Tendrils).
        foreach(var id in a.ChargeIds.Where(id=>s.Zones[Zone.Attachments].Contains(id)).ToArray())Discard(s,id);
        s.Activation=null;
        if(a.Cancelled){Emit(s,"Cancel",TargetName(s,a.EnemyId)+"'s attack is cancelled.",a.EnemyId);if(a.DefenderId==s.Player.IdentityId&&s.Player.Form==Form.Hero){Prepend(s,new Effect(EffectKind.AfterWindow,a.EnemyId,s.Player.IdentityId,Detail:nameof(WindowKind.HeroDefended)+"|undamaged"));QueueTriggers(s,CollectTriggers(s,new(EventKind.HeroDefended,a.EnemyId,s.Player.IdentityId)),prepend:true);}}
    }
}
