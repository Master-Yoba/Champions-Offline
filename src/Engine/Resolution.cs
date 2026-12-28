using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    // The identity card's definition follows its current face, so its name does too.
    internal string TargetName(GameState s,string id)=>Definition(s,ResourceCard(id)).Name;
    // Choose between `min` and `max` of the options (hand cards, typically); see PendingDecision.
    internal void PauseMulti(GameState s,string source,string prompt,List<(string Value,string Label,List<Effect> Effects)> choices,int min,int max)
    {
        if(choices.Count==0)return;
        var id=NextId(s);
        s.Decision=new(id,s.Player.Id,source,prompt,TimingWindow.Resolution,EffectKind.Chosen,choices.Select((c,i)=>new DecisionOption(id+":"+i,c.Label,c.Value,c.Effects)).ToList(),MinSelections:min,MaxSelections:Math.Min(max,choices.Count));
        Emit(s,"Decision",prompt,source);
    }
    internal void Pause(GameState s,string source,string prompt,List<(string Value,string Label,List<Effect> Effects)> choices,bool optional=false,EffectKind continuation=EffectKind.Target,OfferedAbility? offered=null)
    {
        if(optional)choices.Add(("pass","Pass",[]));
        if(choices.Count==0)return;
        var id=NextId(s);
        s.Decision=new(id,s.Player.Id,source,prompt,TimingWindow.Response,continuation,choices.Select((c,i)=>new DecisionOption(id+":"+i,c.Label,c.Value,c.Effects)).ToList(),optional,offered);
        Emit(s,"Decision",prompt,source);
    }
    private void ResolveChoice(GameState s,Command c)
    {
        var d=s.Decision??throw new RuleViolation("No pending decision");
        Require(c.DecisionId==d.Id&&c.PlayerId==d.OwnerId,"Stale or foreign decision");
        if(d.IndirectAmount is not null){ResolveIndirectDamage(s,c,d);return;}
        if(d.MaxSelections>1||d.Continuation==EffectKind.Chosen)
        {
            var ids=(c.ChoiceId??"").Split(',',StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
            Require(ids.Length==ids.Distinct().Count()&&ids.Length>=d.MinSelections&&ids.Length<=d.MaxSelections,"Choose between "+d.MinSelections+" and "+d.MaxSelections+" options");
            var chosen=ids.Select(id=>d.Options.SingleOrDefault(o=>o.Id==id)??throw new RuleViolation("Invalid decision option")).ToList();
            s.Decision=null;
            s.Queue.InsertRange(0,chosen.SelectMany(o=>o.Effects??[]).Append(new Effect(EffectKind.Chosen,d.SourceId,Amount:chosen.Count)));
            return;
        }
        var option=d.Options.SingleOrDefault(o=>o.Id==c.ChoiceId)??throw new RuleViolation("Invalid decision option");
        s.Decision=null;
        s.Queue.InsertRange(0,option.Effects??throw new RuleViolation("Missing decision continuation"));
    }
    internal void QueueTarget(GameState s,string source,EffectKind kind,int amount,string category,string? target=null,bool optional=false)
    {
        if (kind == EffectKind.Damage && DamageSpec.Decode(category) is { Against:true } attack)
        {
            QueueAttack(s,source,amount,attack,target,optional);
            return;
        }
        if(target is not null)s.Queue.Add(new(kind,source,target,amount,Detail:category));
        else s.Queue.Add(new(EffectKind.Target,source,Amount:amount,Detail:category,Optional:optional));
    }
    internal void QueueAttack(GameState s,string source,int amount,DamageSpec attack,string? target,bool optional=false)
    {
        if (!attack.Against) throw new RuleViolation("Expected a player attack");
        s.Queue.Add(target is null
            ? new Effect(EffectKind.Target,source,Amount:amount,Detail:"attack",Optional:optional) { Damage=attack }
            : attack.Packet(source,target,amount));
    }

    private void TargetDecision(GameState s,Effect e)
    {
        var attack = e.Damage ?? DamageSpec.Decode(e.Detail);
        var targets=attack.Against ? PlayTargets(s,e.SourceId) : e.Detail switch {
            "damage"=>EnemyTargets(s),"stun"=>EnemyTargets(s).Where(id=>EnemyStatus(s,id).Stunned==0&&!HasKeyword(s,id,Keyword.Stalwart)).ToList(),
            "scheme"=>SchemeTargets(s,e.SourceId),"heal"=>HealTargets(s),"attach"=>PlayTargets(s,e.SourceId),_=>new List<string>()};
        var kind=attack.Against ? EffectKind.Damage : e.Detail switch {"damage"=>EffectKind.Damage,"scheme"=>EffectKind.RemoveThreat,"heal"=>EffectKind.Heal,"stun"=>EffectKind.Stun,_=>EffectKind.Target};
        if(targets.Count==0)return;
        var script=Script(s,e.SourceId);
        var detail=script.TargetDetail(e.Detail);
        Effect ForTarget(string id) => attack.Against
            ? attack.Packet(e.SourceId,id,e.Amount) : new(kind,e.SourceId,id,e.Amount,Detail:detail);
        if(targets.Count==1&&e.Detail!="attach"&&script.AutoSelectSoleTarget)
        {Prepend(s,ForTarget(targets[0]));return;}
        Pause(s,e.SourceId,Definition(s,e.SourceId).Name+": choose a target.",targets.Select(id=>(id,TargetName(s,id),new List<Effect>{ForTarget(id)})).ToList(),e.Optional);
    }
    // Effects resolved by the source card's own script. A villain stage change keeps their
    // source, so an already-triggered ability still resolves with its original card text.
    internal static bool IsCardContinuation(EffectKind kind)=>
        kind is EffectKind.FuryResponse or EffectKind.BlackCat or EffectKind.Interrogation or EffectKind.Chosen or EffectKind.ObligationChoice or EffectKind.ObligationResolve;
    // RR Stalwart: a stalwart character cannot have stunned or confused status cards; one that has them when it gains
    // stalwart loses them (rulebook FAQ, The Galaxy's Most Wanted). Checked as the queue advances, before anything reads them.
    // State-based checks as the queue advances: stalwart, and a main scheme's own losing condition ("If there are at least
    // 5 per player cards in The Collection … the players lose the game").
    private void StateChecks(GameState s)
    {
        ApplyStalwart(s);
        ApplyContinuousStatuses(s);
        ApplySteady(s);
        ApplyToughLimits(s);
        if(s.Phase!=Phase.GameOver&&Script(s,s.MainScheme.CardId).LossCondition(this,s,s.MainScheme.CardId) is {} loss)EndGame(s,"Defeat",loss);
        if(s.Phase!=Phase.GameOver&&Script(s,s.MainScheme.CardId).WinCondition(this,s,s.MainScheme.CardId) is {} win)EndGame(s,"Victory",win);
    }
    private void ApplyContinuousStatuses(GameState s)
    {
        for(var p=0;p<s.Players.Count;p++)AsPlayer(s,p,()=>
        {
            var id=s.Player.IdentityId;
            if(HasKeyword(s,id,Keyword.Stalwart))return;
            var need=HasKeyword(s,id,Keyword.Steady)?2:1;
            var sources=ModifierSources(s).ToList();
            if(sources.Any(m=>Script(s,m).ContinuousIdentityConfused(this,s,m))&&s.Player.Status.ConfuseCards<need)
            {
                s.Player.Status.Confused+=need-s.Player.Status.ConfuseCards;
                Emit(s,"Status",$"{TargetName(s,id)} is confused.",id);
            }
            if(sources.Any(m=>Script(s,m).ContinuousIdentityStunned(this,s,m))&&s.Player.Status.StunCards<need)
            {
                s.Player.Status.Stunned+=need-s.Player.Status.StunCards;
                Emit(s,"Status",$"{TargetName(s,id)} is stunned.",id);
            }
        });
    }
    private void ApplyStalwart(GameState s)
    {
        foreach(var id in VillainsInPlay(s).Select(v=>v.CardId).Concat(s.Zones[Zone.Minions]).ToList())
        {
            var status=EnemyStatus(s,id);
            if((status.StunCards>0||status.ConfuseCards>0)&&HasKeyword(s,id,Keyword.Stalwart))
            {status.Stunned=0;status.Confused=0;Emit(s,"Status",TargetName(s,id)+" is stalwart: not stunned or confused.",id);}
        }
        foreach(var source in ModifierSources(s).ToList())Script(s,source).SweepStatuses(this,s,source);
        // A stalwart identity or ally (Unyielding Persistence, Vision's Cape) cannot be stunned or confused either.
        for(var p=0;p<s.Players.Count;p++)AsPlayer(s,p,()=>
        {
            foreach(var id in s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).ToList())
            {
                var status=id==s.Player.IdentityId?s.Player.Status:s.Cards[id].Status;
                if((status.StunCards>0||status.ConfuseCards>0)&&HasKeyword(s,id,Keyword.Stalwart))
                {status.Stunned=0;status.Confused=0;Emit(s,"Status",TargetName(s,id)+" is stalwart: not stunned or confused.",id);}
            }
        });
    }
    // Steady (The Hood insert): a steady character with one stunned (confused) status card holds it and is not stunned
    // (confused); a second card stuns it. Every enemy and friendly character, as for stalwart.
    private void ApplySteady(GameState s)
    {
        void Apply(string id,Statuses status)
        {
            if(status.Stunned+status.HeldStun+status.Confused+status.HeldConfuse==0)return;
            var (stun,confuse)=(status.HeldStun,status.HeldConfuse);
            status.Hold(HasKeyword(s,id,Keyword.Steady));
            if(DiscardVulnerable(s,id))return;
            if(status.HeldStun>stun)Emit(s,"Status",TargetName(s,id)+" is steady: 1 stunned card, not stunned yet.",id);
            if(status.HeldConfuse>confuse)Emit(s,"Status",TargetName(s,id)+" is steady: 1 confused card, not confused yet.",id);
        }
        foreach(var id in VillainsInPlay(s).Select(v=>v.CardId).Concat(s.Zones[Zone.Minions]).ToList())Apply(id,EnemyStatus(s,id));
        for(var p=0;p<s.Players.Count;p++)AsPlayer(s,p,()=>
        {
            foreach(var id in s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).ToList())Apply(id,id==s.Player.IdentityId?s.Player.Status:s.Cards[id].Status);
        });
    }
    // An additional cost to ready (Mister Fear; Operations.Ready marked the card): its player is asked, as that player, to
    // pay it or leave the card exhausted (FFG ruling, Apr 2025: players may choose not to pay).
    private void AskReadyCosts(GameState s)
    {
        // One question at a time: the next waits for this one's payment, which may spend a card it would offer.
        if(s.Queue.Any(e=>e.Detail is ReadyCostAsk or ReadyCostPay))return;
        for(var p=0;p<s.Players.Count;p++)
        {
            var owed=AsPlayer(s,p,()=>s.Zones[Zone.Identity].Concat(s.Zones[Zone.Allies]).Concat(s.Zones[Zone.Supports]).FirstOrDefault(c=>s.Cards[c].Counters.ContainsKey(ReadyCostOwed)));
            if(owed is null)continue;
            s.Cards[owed].Counters.Remove(ReadyCostOwed);
            if(AsPlayer(s,p,()=>ReadyCost(s,owed)) is not {} enemy){AsPlayer(s,p,()=>{s.Cards[owed].Counters[ReadyCostPaid]=1;Ready(s,owed,byRules:true);});continue;}
            Prepend(s,[.. AsCharacterPlayerOf(s,p,new Effect(EffectKind.Chosen,enemy,owed,Detail:ReadyCostAsk))]);
            return;
        }
    }
    internal const string ReadyCostAsk="ready-cost-ask",ReadyCostPay="ready-cost-pay";
    // The question itself, as the card's player: each hand card or resource ability that pays the symbol, or leave it.
    internal void AskReadyCost(GameState s,string enemy,string owed)
    {
        var symbol=Script(s,enemy).ReadyCostSymbol(s,enemy,owed)!;
        var options=SingleResourceSources(s,enemy,symbol).Select(x=>("spend:"+x.Id,$"Spend {x.Label} to ready {TargetName(s,owed)}",new List<Effect>{new(EffectKind.Chosen,enemy,owed,Cards:[x.Id],Detail:ReadyCostPay)})).ToList();
        options.Add(("leave",$"Leave {TargetName(s,owed)} exhausted",[]));
        Pause(s,enemy,$"{Definition(s,enemy).Name}: spend a [{symbol.ToLowerInvariant()}] resource to ready {TargetName(s,owed)}?",options);
    }
    internal void PayReadyCost(GameState s,string enemy,string owed,string source)
    {
        SpendOne(s,enemy,source,Script(s,enemy).ReadyCostSymbol(s,enemy,owed)??throw new RuleViolation("That cost no longer applies"));
        s.Cards[owed].Counters[ReadyCostPaid]=1;Ready(s,owed,byRules:true);
        Emit(s,"Ready",$"{TargetName(s,owed)} readies.",enemy,owed);
    }
    private void Drain(GameState s)
    {
        EnsurePlayerDeck(s);
        while(s.Payment is null&&s.Decision is null&&s.Acknowledgment is null&&s.Activation?.AwaitingDefender!=true&&s.Phase!=Phase.GameOver)
        {
            StateChecks(s);
            AskReadyCosts(s);
            // A window opened for a player with nothing to use asks the next player who has something (M1.3).
            if(s.Window is not null){if(s.Players.Count>1&&InterruptOptions(s).Count==0&&!AskNextSeat(s))FinishWindow(s);if(s.Window is not null)break;continue;}
            if(s.Queue.Count==0)break;
            var e=s.Queue[0];s.Queue.RemoveAt(0);
            switch(e.Kind)
            {
                // The payment opens after a play interrupt was used or passed (Amount: its discount); the card is still in hand.
                case EffectKind.Target when e.Detail is "pay-open" or "pay-open-mission":
                    Require(s.Zones[Zone.Hand].Contains(e.SourceId),"Card is no longer in hand");
                    var toMission=e.Detail=="pay-open-mission";
                    var playCost=Cost(s,e.SourceId,e.TargetId)-e.Amount-(toMission?2:0);
                    s.Payment=new(NextId(s),s.Player.Id,e.SourceId,Math.Max(0,playCost),e.TargetId,Variable:Script(s,e.SourceId).SpendXSymbol is not null){ToMission=toMission};
                    Emit(s,"Payment",$"Pay {s.Payment.Cost} to play {Definition(s,e.SourceId).Name}.",e.SourceId);
                    break;
                case EffectKind.Target:
                    if(Script(s,e.SourceId).TargetLapsesWhenSourceLeaves&&!s.Zones[Zone.Allies].Contains(e.SourceId))break;
                    if(e.TargetId is not null&&e.Detail=="pay")
                    {
                        Require(CanPlay(s,e.SourceId,out _)&&PlayTargets(s,e.SourceId).Contains(e.TargetId),"Card is no longer playable there");
                        s.Payment=new(NextId(s),s.Player.Id,e.SourceId,Cost(s,e.SourceId,e.TargetId),e.TargetId);
                        Emit(s,"Payment",$"Pay {s.Payment.Cost} to play {Definition(s,e.SourceId).Name}.",e.SourceId);
                    }
                    else if(e.TargetId is not null&&e.Detail=="attach")
                    {
                        Require(PlayTargets(s,e.SourceId).Contains(e.TargetId),"Attachment target is no longer legal");
                        if(s.Cards[e.TargetId].Zone==Zone.Mission)Move(s,e.SourceId,Zone.Mission);
                        s.Cards[e.SourceId].AttachedTo=e.TargetId;Script(s,e.SourceId).OnUpgradeAttached(this,s,e.SourceId,e.TargetId);
                        for(var p=0;p<s.Players.Count;p++)AsPlayer(s,p,()=>RefreshPlayerHitPoints(s));
                        Emit(s,"Attach",$"Attached {Definition(s,e.SourceId).Name} to {TargetName(s,e.TargetId)}.",e.SourceId,e.TargetId);
                    }
                    else TargetDecision(s,e);break;
                case EffectKind.OfferAttackInitiation:
                    var initiation=new InterruptWindow{Kind=WindowKind.AttackInitiated,SourceId=e.SourceId,TargetId=s.Player.IdentityId,Offers=e.Offers??[]};
                    if(Options(s,initiation).Count>0){initiation.Id=NextId(s);s.Window=initiation;}break;
                case EffectKind.ResolveEvent:ResolveEvent(s,e);break;
                case EffectKind.FinishEvent:FinishEvent(s,e.SourceId,e.Symbols);break;
                case EffectKind.BoostCard:RevealNextBoost(s,e.Amount);break;
                case EffectKind.FinishBoostCard:FinishBoostCard(s,e.SourceId);break;
                case EffectKind.FinishBoosts:FinishBoosts(s);break;
                case EffectKind.CancelDefeatedAttack:CancelDefeatedAttack(s);break;
                case EffectKind.OfferTriggers:
                    if(e.Detail=="single"&&e.Offers is [var single])
                        Pause(s,single.SourceId,single.Prompt,[(single.Value,single.Label,single.Effects)],true,offered:single.Presentation);
                    else OfferTriggerOrder(s,e);
                    break;
                case EffectKind.DefeatScheme:
                    // Interrupts may have left the scheme or put threat back on it.
                    if(!s.Zones[Zone.SideSchemes].Contains(e.TargetId!)||s.Cards[e.TargetId!].Counters.GetValueOrDefault("threat")>0)break;
                    var responses=CollectTriggers(s,new(EventKind.SchemeDefeated,e.SourceId,e.TargetId)).Where(t=>t.Type is AbilityType.Response or AbilityType.ForcedResponse).ToList();
                    var removed=Script(s,e.TargetId!).DefeatedRemovesFromGame(this,s,e.TargetId!);
                    Count(s,"sideSchemesDefeated");
                    Discard(s,e.TargetId!,defeated:true);
                    if(removed){Move(s,e.TargetId!,Zone.Removed);Emit(s,"Remove",Definition(s,e.TargetId!).Name+" was removed from the game.",e.TargetId);}
                    QueueTriggers(s,responses,prepend:true);break;
                case EffectKind.EndGrantedPower:EndGrantedPower(s,e.SourceId,e.TargetId!);break;
                case EffectKind.AllyAttackPaid:AllyPower(s,new(CommandKind.AllyAttack,s.Player.Id,e.SourceId,e.TargetId),paid:true);break;
                case EffectKind.RestrictedLimit:
                    var restricted=InPlay(s).Where(id=>HasKeyword(s,id,Keyword.Restricted)).ToList();
                    var discardable=restricted.Where(id=>!HasKeyword(s,id,Keyword.Permanent)).ToList();
                    if(restricted.Count>RestrictedLimit(s,restricted)&&discardable.Count>0)Pause(s,e.SourceId,$"Choose a Restricted card to discard (limit {RestrictedLimit(s,restricted)}).",discardable.Select(id=>(id,TargetName(s,id),new List<Effect>{new(EffectKind.Discard,e.SourceId,id),e})).ToList());break;
                case EffectKind.DiscardFromHand:
                    if(s.Zones[Zone.Hand].Contains(e.TargetId!)){Move(s,e.TargetId!,Zone.PlayerDiscard);Emit(s,"Discard","Discarded "+Definition(s,e.TargetId!).Name+".",e.TargetId);}break;
                // An ability already initiated resolves with its card's printed text, even if that text was blanked or the card
                // became a minion since (Manipulated Mind on the Venom ally answering a reveal).
                case var kind when IsCardContinuation(kind):
                    CardRegistry.For(s.Cards[e.SourceId].DefinitionId).HandleEffect(this,s,e);break;
                case EffectKind.FinishOverkillDefeat:
                    DefeatMinion(s,e.TargetId!,e.SourceId,e.Amount==1,replacementChecked:true,attack:true);
                    break;
                case EffectKind.Damage:
                    var spec = e.Damage ?? DamageSpec.Decode(e.Detail);
                    if (e.Damage is null && spec.Ranged && CardRegistry.For(s.Cards[e.SourceId].DefinitionId).DeferredAttack)
                        spec = spec with { Ranged = false, Deferred = true };
                    spec.Validate();
                    if (!e.AttackChecked && spec.Against &&
                        Script(s,e.TargetId!).InterruptIncomingAttack(this,s,e.TargetId!,e with {AttackChecked=true, Damage=spec})) break;
                    DealDamage(s,e.SourceId,e.TargetId!,e.Amount,e.Detail,spec);
                    break;
                case EffectKind.DividedRetaliate:
                {
                    var left=(e.Cards??[]).Where(t=>EnemyTargets(s).Contains(t)&&KeywordValue(s,t,Keyword.Retaliate)>0).ToList();
                    Effect Hit(string t)=>new(EffectKind.DamageFriendly,t,s.Player.IdentityId,KeywordValue(s,t,Keyword.Retaliate));
                    if(left.Count==1)Prepend(s,Hit(left[0]));
                    else if(left.Count>1)Pause(s,e.SourceId,"Choose the next retaliate to resolve.",left.Select(t=>(t,TargetName(s,t),new List<Effect>{Hit(t),new(EffectKind.DividedRetaliate,e.SourceId,Cards:left.Where(x=>x!=t).ToList())})).ToList());
                    break;
                }
                case EffectKind.AfterWindow:
                    var after=e.Detail!.Split('|');var resolved=after[0]==nameof(WindowKind.EnemyAttackResolved);OpenAfterWindow(s,Enum.Parse<WindowKind>(after[0]),e.SourceId,e.TargetId!,after.ElementAtOrDefault(1),!resolved&&e.Amount>0,resolved?e.Amount:Math.Max(0,e.Amount-1));break;
                case EffectKind.RemoveThreat when e.Detail==ByEncounterCard:
                    // An encounter card's own ability removes the threat, not a player: crisis and patrol do not apply (FFG
                    // ruling, Nov 2024: Library Labyrinth).
                    if(e.TargetId==s.MainScheme.CardId)RemoveMainSchemeThreat(s,e.SourceId,e.Amount);
                    else if(MainSchemeOf(s,e.TargetId) is {} second){var gone=RemoveThreat(second,e.Amount);Emit(s,"Threat",$"Removed {gone} threat.",e.SourceId,second.CardId,gone);}
                    else if(s.Zones[Zone.SideSchemes].Contains(e.TargetId!)&&s.Cards[e.TargetId!].Counters.GetValueOrDefault("threat")>0)RemoveSchemeThreat(s,e.TargetId!,e.Amount,e.SourceId,ignoreThwart:true);
                    break;
                case EffectKind.RemoveThreat:
                    // An interrupt can clear the selected scheme before a committed thwart resolves.
                    if(e.Detail==Thwarting && !SchemeTargets(s,e.SourceId).Contains(e.TargetId!))break;
                    if(e.Detail=="surveillance")SpendCounter(s,e.SourceId,"snoop");
                    RemoveSchemeThreat(s,e.TargetId!,e.Amount+s.Cards[e.SourceId].Counters.GetValueOrDefault("event:threat"),e.SourceId,thwart:e.Detail==Thwarting);break;
                case EffectKind.BasicRecovery:
                    // An accepted replacement may already have removed the attachment instead of healing.
                    if (e.Cards!.Any(c => !s.Zones[Zone.Attachments].Contains(c)))
                    {
                        QueueTriggers(s, CollectTriggers(s, new(EventKind.Recovered, e.SourceId)), prepend: true);
                        break;
                    }
                    var recovery = new InterruptWindow { Kind = WindowKind.BasicPower, Detail = "recovery",
                        SourceId = e.SourceId, TargetId = e.SourceId, Amount = Value(s, e.SourceId, Stat.Recovery) };
                    if (Options(s, recovery).Count > 0) { recovery.Id = NextId(s); s.Window = recovery; }
                    else FinishRecovery(s, recovery);
                    break;
                case EffectKind.Heal:
                    if(!e.Optional || HealTargets(s).Contains(e.TargetId!)) Heal(s,e.TargetId!,e.Amount);
                    break;
                case EffectKind.Stun:
                    if (e.Optional && !EnemyTargets(s).Contains(e.TargetId!)) break;
                    Require(EnemyTargets(s).Contains(e.TargetId!),"Enemy is no longer in play");
                    EnemyStatus(s,e.TargetId!).Stunned=1;Emit(s,"Status","Stunned "+TargetName(s,e.TargetId!)+".",e.SourceId,e.TargetId);break;
                case EffectKind.Draw:DrawCards(s,e.Amount,e.Detail==UpToHandSize);break;
                case EffectKind.Consequence:
                    if(e.Amount>0 && !e.Optional && s.Zones[Zone.Allies].Contains(e.SourceId) &&
                        ModifierSources(s).Where(c=>Script(s,c).CanPreventConsequence(this,s,c,e.SourceId)).ToList() is { Count:>0 } shields)
                    {
                        var options=shields.Select(c=>(c,TargetName(s,s.Cards[c].AttachedTo!),new List<Effect>{
                            new(EffectKind.Chosen,c), e with {Amount=e.Amount-1}})).ToList();
                        options.Add(("pass","Take damage",[e with {Optional=true}]));
                        Pause(s,e.SourceId,"Exhaust a character to prevent one consequential damage?",options);
                        break;
                    }
                    // "Does not take consequential damage for this use" (Cosmo): a one-use marker on the ally.
                    if(s.Cards[e.SourceId].Counters.Remove(NoConsequentialDamage))break;
                    if (s.LastingEffects.Any(l => l.Kind == LastingKind.IgnoreAllyConsequence && l.TargetId == s.Player.IdentityId)) break;
                    if(s.Zones[Zone.Allies].Contains(e.SourceId)){
                        // Taken, not prevented by tough: "after [ally] takes consequential damage from performing an attack, if
                        // that attack defeated an enemy" (Martyr; FFG ruling February 2023).
                        // "Reduce all consequential damage [this ally] takes by N" (the Venom ally of Nebula's pack).
                        var consequence=Math.Max(0,e.Amount-Script(s,e.SourceId).ConsequentialDamageReduction(this,s,e.SourceId));
                        s.Cards[e.SourceId].Counters.Remove(DefeatedMinionByAttack);
                        // A card in play preventing some of it, paying for that itself (Field Agent).
                        foreach(var guard in ModifierSources(s).ToList())consequence-=Math.Min(consequence,Script(s,guard).PreventConsequentialDamage(this,s,guard,e.SourceId,consequence));
                        var taken=consequence>0&&s.Cards[e.SourceId].Status.Tough==0;
                        // Damage beyond its remaining hit points (SP//dr: "defeated by taking excess consequential damage"; FFG ruling,
                        // January 2025), kept until it is defeated by it.
                        if(taken&&consequence>=HitPoints(s,e.SourceId)-s.Cards[e.SourceId].Damage)s.Cards[e.SourceId].Counters["internal:lethal-consequence"]=1;
                        if(taken&&consequence>HitPoints(s,e.SourceId)-s.Cards[e.SourceId].Damage)s.Cards[e.SourceId].Counters[ExcessConsequentialDamage]=1;
                        if(e.Detail=="defer-defeat")s.Cards[e.SourceId].Damage+=consequence;
                        else if(consequence==0&&s.Cards[e.SourceId].Damage>=HitPoints(s,e.SourceId))DefeatCharacter(s,e.SourceId);
                        else DamageCharacter(s,e.SourceId,consequence);
                        if(s.Zones[Zone.Allies].Contains(e.SourceId)&&s.Cards[e.SourceId].Damage<HitPoints(s,e.SourceId))s.Cards[e.SourceId].Counters.Remove(ExcessConsequentialDamage);
                        if(taken&&e.Detail==AfterDefeat)QueueTriggers(s,CollectTriggers(s,new(EventKind.ConsequentialDamage,e.SourceId,Amount:consequence)),prepend:true);
                    }break;
                case EffectKind.Discard:
                    if (e.TargetId is not { } discarded || !InPlay(s).Contains(discarded)) break;
                    if (s.Cards.TryGetValue(e.SourceId,out var cause) && cause.OwnerId == "encounter" &&
                        ModifierSources(s).Any(m => m != discarded && Script(s,m).OfferEncounterDiscardReplacement(this,s,m,discarded))) break;
                    Discard(s,discarded);
                    break;
                case EffectKind.DeckDiscardResponses:
                    if (s.Zones[Zone.PlayerDiscard].Contains(e.SourceId))
                    {
                        var ev = new GameEvent(EventKind.DeckDiscard, e.SourceId);
                        var discardResponses = CollectTriggers(s, ev);
                        discardResponses.AddRange(Script(s, e.SourceId).Triggers(this, s, e.SourceId, ev));
                        QueueTriggers(s, discardResponses, prepend: true);
                    }
                    break;
                case EffectKind.RecheckCompletion:
                    if (MainSchemeOf(s, e.SourceId) is {} main && main.Threat >= MainSchemeLimit(s, main)) CompleteMainSchemeStage(s, main);
                    break;
                case EffectKind.PlayerSchemeLimit:ResolvePlayerSchemeLimit(s,e);break;
                case EffectKind.AllyLimit:
                    if(CountedAllies(s)>AllyLimit(s))Pause(s,e.SourceId,$"Choose an ally to discard (limit {AllyLimit(s)}).",s.Zones[Zone.Allies].Select(id=>(id,TargetName(s,id),new List<Effect>{new(EffectKind.Discard,e.SourceId,id),new(EffectKind.AllyLimit,e.SourceId)})).ToList());break;
                case EffectKind.BeginWindow:
                    s.Window=new(){Id=NextId(s),Kind=Enum.Parse<WindowKind>(e.Detail!),Detail=e.Optional?"indirect":null,SourceId=e.SourceId,TargetId=e.TargetId!,Amount=e.Amount};
                    RefreshWindow(s);break;
                case EffectKind.ResumeWindow:s.Window=e.Resume;RefreshWindow(s);break;
                case EffectKind.ReadyHero:Ready(s,s.Player.IdentityId);break;
                case EffectKind.FinishInvocation:FinishInvocation(s,e);break;
                default:if(!EncounterEffect(s,e))throw new RuleViolation("Unknown effect continuation");break;
            }
            if(s.Phase!=Phase.GameOver)EnsurePlayerDeck(s);
        }
        if(s.Phase!=Phase.GameOver)StateChecks(s);
    }
    public const string NoConsequentialDamage="internal:no-consequential-damage";
    internal const string ResumeAttackDetail="resume-attack:",AttackedFirst="internal:attacked-first";
    // A player's attack held up by the enemy attacking first (Speed Demon): its damage, unless the enemy or the attacking
    // character has left play.
    internal void ResumeAttack(GameState s,string enemy,string source,int amount,string attacker,string? detail,DamageSpec? spec)
    {
        var present=attacker==s.Player.IdentityId?s.Player.Health>0:s.Zones[Zone.Allies].Contains(attacker);
        if(!EnemyTargets(s).Contains(enemy)||!present){Emit(s,"Attack","The attack ends: its attacker or target left play.",source,enemy);return;}
        // Older speed-interrupt continuations already included this bonus.
        if (spec is null) amount -= s.Cards[source].Counters.GetValueOrDefault("event:damage");
        s.Cards[enemy].Counters[AttackedFirst]=1;DealDamage(s,source,enemy,amount,detail,spec ?? DamageSpec.Decode(detail));
    }
    // RR Restricted: 2 per player, plus what the player's cards allow (Venom), plus weapon-only slots (Side Holster) as
    // far as Weapons fill them.
    internal int RestrictedLimit(GameState s,List<string> restricted)=>2+ModifierSources(s).Sum(m=>Script(s,m).RestrictedBonus(this,s,m))
        +Math.Min(restricted.Count(id=>HasTrait(s,id,"Weapon")),ModifierSources(s).Sum(m=>Script(s,m).RestrictedWeaponBonus(this,s,m)));
    const string AfterDefeat="after-defeat";
    internal const string DefeatedMinionByAttack="internal:defeated-minion";
    const string OfferSuffix="|offer:";
    public const string PlayerAttacks="player-attacks";
    internal Statuses EnemyStatus(GameState s,string id)=>VillainOf(s,id)?.Status??s.Cards[id].Status;
    // Gives an enemy a tough status card: a second one only to a character that can have any number (Armadillo; Nova
    // rulesheet). Returns whether one was given.
    internal bool GiveTough(GameState s,string id)
    {
        var status=EnemyStatus(s,id);
        if(status.Tough>0&&!(VillainOf(s,id) is null&&Script(s,id).StacksTough))return false;
        status.Tough++;return true;
    }
    internal void FinishDividedAttack(GameState s, string source, List<string> targets)
    {
        s.TurnUses[PlayerAttacks] = s.TurnUses.GetValueOrDefault(PlayerAttacks) + 1;
        var defeats = s.Cards[source].DeferredDefeats;
        s.Cards[source].DeferredDefeats = null;
        // A redirect can defeat a different enemy. Resolve stage changes before grouping repeated hits.
        var current = targets.Select(t => CurrentCharacter(s, t)).Distinct().ToList();
        var outcomes = new Dictionary<string,int>();
        if (defeats != null)
            foreach (var (id, excess) in defeats)
            {
                var target = CurrentCharacter(s,id);
                if (!current.Contains(target)) current.Add(target);
                outcomes[target] = 1 + excess;
            }
        // RR FAQ Jarnbjorn. One attack can open a response against each attacked enemy.
        foreach (var target in current.AsEnumerable().Reverse())
            Prepend(s, new Effect(EffectKind.AfterWindow, source, target, outcomes.GetValueOrDefault(target), Detail: nameof(WindowKind.HeroAttackResolved)+"|event"));
        foreach (var target in current.AsEnumerable().Reverse())
            QueueTriggers(s, CollectTriggers(s, new(EventKind.AttackResolved, source, target, outcomes.ContainsKey(target) ? 1 : 0, ByIdentity:true)), prepend:true);
        if (!HasKeyword(s,source,Keyword.Ranged))
            Prepend(s, new Effect(EffectKind.DividedRetaliate, source, Cards:current));
    }
    internal int ExcessDamage(GameState s,int amount,int remaining,bool heroAttack=true) =>
        amount<=remaining ? 0 : amount-remaining+(heroAttack ? ModifierSources(s).Sum(m=>Script(s,m).ExcessDamageBonus(this,s,m)) : 0);

    // Damage to an enemy. `detail` marks attacks ("basic-attack", event "attack", "ally-attack"):
    // after the attack, and after any forced responses to a defeat, an after window lets
    // responses such as One-Two Punch or Chase Them Down trigger.
    private void DealDamage(GameState s,string source,string target,int baseAmount,string? detail,DamageSpec spec)
    {
        var amount=baseAmount;
        var attachment=spec.Against&&s.Zones[Zone.Attachments].Contains(target)&&Script(s,target).AttackableAttachment;
        Require(attachment||EnemyTargets(s).Contains(target),$"Invalid damage target for {Definition(s,source).Name} on {Definition(s,target).Name}");
        if(amount>0 && Script(s,target).ChooseDamageReplacement(this,s,new Effect(EffectKind.Damage,source,target,amount,Detail:detail){Damage=spec,AttackChecked=true}))return;
        // The answer to a card's offer to replace this damage ("|offer:<card>:yes|no", the Bell Tower), carried by the resumed damage.
        string? offerer=null;var accepted=false;
        if(detail?.IndexOf(OfferSuffix,StringComparison.Ordinal) is int at and >=0){var answer=detail[(at+OfferSuffix.Length)..].Split(':');offerer=answer[0];accepted=answer[1]=="yes";detail=detail[..at];}
        var asGiven=detail;
        var gainsPiercing=spec.Piercing;
        var attack=spec.Origin switch {DamageOrigin.Basic=>"basic",DamageOrigin.Ability=>"event",DamageOrigin.Ally=>"ally",_=>null};
        var fromAttack=spec.FromAttack;
        if(spec.Origin!=DamageOrigin.Spillover) amount+=s.Cards[source].Counters.GetValueOrDefault("event:damage");
        // "When a character attacks [this enemy], [it] attacks that character" first (Speed Demon); the attack's damage
        // resumes after (ResumeAttack).
        if(attack is not null&&Script(s,target).AttacksAttackerFirst&&!(s.Cards.TryGetValue(target,out var first)&&first.Counters.Remove(AttackedFirst)))
        {
            var attacker=attack=="ally"?source:s.Player.IdentityId;
            Prepend(s,new Effect(EffectKind.Activate,target,target,Detail:"attack",Cards:[attacker]),new Effect(EffectKind.Chosen,target,source,baseAmount,Detail:ResumeAttackDetail+asGiven,Cards:[attacker]){Damage=spec});
            return;
        }
        // "When any amount of damage would be dealt to [this enemy] by an attack, (you may) … instead" (the Quiet Bell Tower): the
        // attacking player answers first, then the damage resumes with the answer (overkill is damage from an attack: RR v1.8).
        if(fromAttack&&amount>0&&offerer is null&&ModifierSources(s).FirstOrDefault(m=>Script(s,m).AttackDamageOffer(this,s,m,target) is not null) is {} offering)
        {
            var label=Script(s,offering).AttackDamageOffer(this,s,offering,target)!;
            // The damage effect adds an event's stored bonus again as it resumes (Damage below), so it is taken out here.
            var resumed=baseAmount;
            Pause(s,offering,$"{Definition(s,offering).Name}: {label}",
                [("no","Deal the damage",[new Effect(EffectKind.Damage,source,target,resumed,Detail:asGiven+OfferSuffix+offering+":no"){Damage=spec,AttackChecked=true}]),("yes",label,[new Effect(EffectKind.Damage,source,target,resumed,Detail:asGiven+OfferSuffix+offering+":yes"){Damage=spec,AttackChecked=true}])]);
            return;
        }
        // A player's attack gains piercing or ranged from its source (Black Knight, War Machine; Arrow
        // events through Hawkeye's Bow). Piercing discards the target's tough before damage; ranged ignores retaliate.
        if(attack=="event" && s.Cards[source].Counters.Remove("event:pierce-first"))gainsPiercing=true;
        var piercing=attack is not null&&(gainsPiercing||HasKeyword(s,source,Keyword.Piercing))&&!PiercingBlocked(s,target);
        var ranged=attack is not null&&(spec.Ranged||HasKeyword(s,source,Keyword.Ranged)||Script(s,source).RangedAttack(s,source));
        // "Each [[Attack]] event deals 1 additional damage" (Keep Up the Pressure, defeated): a lasting ability of the
        // scheme read after it left play, added once per damage instance of the event.
        if(attack=="event"&&amount>0)amount+=LastingAbilitySources(s).Sum(m=>Script(s,m).EventDamageBonus(this,s,m,source,target));
        // A defeating attack's after window carries its excess damage (Moment of Triumph) as Amount.
        void AfterAttack(bool defeated,int excess=0)
        {
            if(attack is null)return;
            if(spec.Deferred)
            {
                if(defeated) (s.Cards[source].DeferredDefeats ??= [])[target] = excess;
                return;
            }
            // "If this attack defeats that enemy, ready your hero" (Surprise Move): the interrupt marked the enemy it
            // boosted; the marker is consumed here and readies the attacker only when the attack defeats that enemy.
            if(attack=="basic"&&s.Cards.TryGetValue(target,out var surpriseMarked)&&surpriseMarked.Counters.Remove(SurpriseMarked)&&defeated)Ready(s,source);
            // Attacks made this turn ("if this is the first attack this turn": Venom (III)'s Retribution).
            if (!spec.AdditionalTarget) s.TurnUses[PlayerAttacks]=s.TurnUses.GetValueOrDefault(PlayerAttacks)+1;
            // An ally's attack that defeated its target: its consequential damage says so (Martyr).
            if(attack=="ally"&&defeated&&s.Queue.FindIndex(q=>q.Kind==EffectKind.Consequence&&q.SourceId==source&&q.Detail is null) is var c and >=0)s.Queue[c]=s.Queue[c] with {Detail=AfterDefeat};
            // "After he attacks and defeats a minion" (Cannonball's lesser consequential damage), read by that consequence.
            if(attack=="ally"&&defeated&&s.Cards.TryGetValue(target,out var beaten)&&Definition(s,target).Type=="minion")s.Cards[source].Counters[DefeatedMinionByAttack]=1;
            Prepend(s,new Effect(EffectKind.AfterWindow,source,target,defeated?1+excess:0,Detail:(attack=="ally"?nameof(WindowKind.AllyAttackResolved):nameof(WindowKind.HeroAttackResolved))+"|"+attack));
            // Forced responses to the attack (Superhuman Strength, Hulk) resolve before the optional ones.
            QueueTriggers(s,CollectTriggers(s,new(EventKind.AttackResolved,source,target,defeated?1:0,ByIdentity:attack!="ally")),prepend:true);
            if(attack is "basic" or "event"&&VillainOf(s,target) is not null&&IdentityIgnores(s,"guard")&&s.Zones[Zone.Minions].Any(m=>HasKeyword(s,m,Keyword.Guard)&&EngagedPlayer(s,m)==s.Player))
                QueueTriggers(s,CollectTriggers(s,new(EventKind.GuardIgnored,source,target)),prepend:true);
            // Retaliate X: after this character is attacked, deal X damage to the attacker (the hero
            // for basic and event attacks). The character must still be in play (Rules Reference).
            var retaliate=KeywordValue(s,target,Keyword.Retaliate);
            var divided=attack!="ally"?s.Queue.FindIndex(q=>q.Kind==EffectKind.DividedRetaliate):-1;
            if(retaliate>0&&!defeated&&!ranged&&divided>=0)s.Queue[divided]=s.Queue[divided] with {Cards=[.. s.Queue[divided].Cards??[],target]};
            else if(retaliate>0&&!defeated&&!ranged)Prepend(s,new Effect(EffectKind.DamageFriendly,target,attack=="ally"?source:s.Player.IdentityId,retaliate));
        }
        if(attachment){Script(s,target).TakeAttachmentDamage(this,s,target,amount);AfterAttack(false);return;}
        if(!CanDamage(s,source,target)){AfterAttack(false);return;}
        // "Reduce the damage attached enemy takes from each attack by 1" (Vibration Resistance).
        var raw=amount;
        var dealtRaw=raw;
        // Excess damage dealt, counted before tough and reductions ("Murdered You!": FFG rulings June 2023, January 2026).
        // Queued before the attack's after window and retaliate, so its responses follow the attack (ruling August 2022).
        void ExcessDealt(int remaining)
        {
            if(raw>remaining)QueueTriggers(s,CollectTriggers(s,new(EventKind.ExcessDamageDealt,source,target,ExcessDamage(s,raw,remaining,attack is "basic" or "event"))),prepend:true);
        }
        foreach (var m in ModifierSources(s).ToList())
            if (amount > 0) amount = Script(s,m).RedirectEnemyDamage(this,s,m,target,source,amount,fromAttack);
        if (amount > 0) amount = Script(s,target).ModifyDamageTaken(this,s,target,source,amount,piercing);
        if(fromAttack)amount=Math.Max(0,amount-Script(s,target).ReduceAttackFrom(this,s,target,source)-ModifierSources(s).Sum(m=>Script(s,m).AttackDamageReduction(this,s,m,target)));
        amount=Math.Max(0,amount-ModifierSources(s).Sum(m=>Script(s,m).EnemyDamageReduction(this,s,m,target)));
        // "Increase all damage [this enemy] takes by 1" (the Ringing Bell Tower): not an amount of 0 (FFG ruling 195).
        var increase=0;
        if(amount>0)increase+=ModifierSources(s).Sum(m=>Script(s,m).EnemyDamageIncrease(this,s,m,target)+Script(s,m).DamageIncreaseFromCard(this,s,m,target,source));
        if(fromAttack && amount>0)
            increase+=s.Zones[Zone.Upgrades].Concat(OtherPlayers(s).SelectMany(p=>s.ZonesOf(p)[Zone.Upgrades]))
                .Sum(u=>Script(s,u).AttackDamageBonusAgainst(s,u,target,source));
        if(fromAttack && amount>0) increase+=s.LastingEffects.Where(l=>l.Kind==LastingKind.AttackDamage && l.TargetId==target).Sum(l=>l.Amount);
        amount+=increase;
        dealtRaw+=increase;
        // Damage dealt to an enemy, after increases and before tough/prevention ("deals N or more damage": RR v1.8 Prevent).
        void EmitDealtDamage(){if(dealtRaw>0)QueueTriggers(s,CollectTriggers(s,new(EventKind.EnemyDealtDamage,source,target,dealtRaw,Attack:fromAttack)),prepend:true);}
        var marked=attack is not null && (HasKeyword(s,source,Keyword.Overkill) || attack=="event" && HasKeyword(s,s.Player.IdentityId,Keyword.Overkill) || s.Zones[Zone.Upgrades].Concat(OtherPlayers(s).SelectMany(p=>s.ZonesOf(p)[Zone.Upgrades]))
            .Any(u=>Script(s,u).GrantsOverkillAgainst(s,u,target)));
        // Interrupt reductions come after the constant ones (FFG ruling 2024, Jetpack), and only when no tough card takes the hit.
        if (fromAttack && amount > 0 && EnemyStatus(s,target).Tough == 0)
        {
            // Each interrupt sees the damage remaining after earlier interrupts.
            foreach (var m in ModifierSources(s).ToList())
            {
                amount = Math.Max(0, amount - Script(s,m).AttackDamageInterruptReduction(this,s,m,target,amount));
                if (amount == 0) break;
            }
        }
        // "Cannot take more than N damage from a single attack" (Cutthroat Ambition).
        if(fromAttack&&ModifierSources(s).Select(m=>Script(s,m).AttackDamageCap(this,s,m,target)).Where(c=>c is not null).Min() is {} cap)amount=Math.Min(amount,cap);
        // "Cannot have more than N sustained damage" (Boarding Party), "no more than 3 damage each phase" (Nimrod): a constant on the
        // damage taken, before the interrupts that redirect it (FFG ruling 205, Magnetic Bubble).
        if(ModifierSources(s).Select(m=>Script(s,m).EnemyDamageTakenCap(this,s,m,target)).Where(c=>c is not null).Min() is {} takenCap)amount=Math.Min(amount,Math.Max(0,takenCap));
        // "This damage ignores tough status cards" (Lightning Strike): dealt, and the tough card stays.
        var ignoresTough=spec.IgnoreTough;
        // RR Piercing: discard the target's tough status card before the damage (only if damage would be dealt).
        if(piercing&&amount>0&&EnemyStatus(s,target).Tough>0){EnemyStatus(s,target).Tough=0;Emit(s,"Status","Piercing discarded "+TargetName(s,target)+"'s tough status card.",source,target);}
        if(accepted&&s.Cards.ContainsKey(offerer!)&&amount>0){Script(s,offerer!).ReplaceAttackDamage(this,s,offerer!,target,amount);AfterAttack(false);return;}
        if(VillainOf(s,target) is {} villain)
        {
            if(DamageReplaced(s,source,target,amount,ignoresTough?new Statuses():villain.Status,fromAttack)){AfterAttack(false);return;}
            EmitDealtDamage();
            var tough=villain.Status.Tough;if(ignoresTough)villain.Status.Tough=0;var before=villain.Health;
            var dealt=Damage(villain,amount);if(ignoresTough)villain.Status.Tough=tough;if(dealt>0)Script(s,target).TookDamage(this,s,target,dealt);Emit(s,"Damage",$"{TargetName(s,target)} took {dealt} damage. {villain.Health} health remaining.",source,target,dealt);
            ExcessDealt(before);
            var reset = villain.Health == 0 && Script(s,target).ReplacesZeroHealth;
            AfterAttack(villain.Health==0 && !reset,Math.Max(0,amount-before));
            if(dealt>0)QueueTriggers(s,CollectTriggers(s,new(EventKind.EnemyDamaged,source,target,dealt,Attack:fromAttack,Dealt:raw,Against:attack is not null)),prepend:true);
            if(villain.Health==0)AdvanceVillain(s,villain,source,fromAttack);
            return;
        }
        var card=s.Cards[target];
        if(DamageReplaced(s,source,target,amount,ignoresTough?new Statuses():card.Status,fromAttack)){AfterAttack(false);return;}
        EmitDealtDamage();
        var remaining=HitPoints(s,target)-card.Damage;
        if(card.Status.Tough>0&&amount>0&&!ignoresTough){card.Status.Tough--;ExcessDealt(remaining);AfterAttack(false);return;}
        card.Damage+=amount;Emit(s,"Damage",$"{Definition(s,target).Name} took {amount} damage.",source,target,amount);
        if(amount>0)Script(s,target).TookDamage(this,s,target,amount);
        ExcessDealt(remaining);
        var defeated=card.Damage>=HitPoints(s,target)&&!MinionDefeatReplaced(s,target,source);
        // Excess damage: dealt beyond a defeated minion's remaining hit points; your hero's attack's excess can be increased
        // (Follow Through).
        var excess=defeated?ExcessDamage(s,amount,remaining,attack is "basic" or "event"):0;
        // The attack's after window carries the excess damage dealt, counted before reductions (Moment of Triumph: "excess
        // damage dealt"; FFG ruling, August 3, 2026; Q3.3); overkill below carries the excess taken.
        var excessDealt=defeated?ExcessDamage(s,raw,remaining,attack is "basic" or "event"):0;
        AfterAttack(defeated,excessDealt);
        if(amount>0)QueueTriggers(s,CollectTriggers(s,new(EventKind.EnemyDamaged,source,target,amount,Attack:fromAttack,Dealt:raw,Against:attack is not null)),prepend:true);
        var identityDefeat=defeated && (source==s.Player.IdentityId || Definition(s,source).Type is "event" or "upgrade");
        // Overkill: damage beyond a defeated minion's remaining hit points goes to the villain
        // (RR FAQ: with several villains, the one with the active counter).
        if(defeated&&(marked||spec.Overkill||attack=="event"&&s.Cards.ContainsKey(source)&&Script(s,source).OverkillAgainst(this,s,source,target))&&excess>0&&s.Villain.Health>0)
        {
            // Resolve the zero-HP interrupt before collecting the minion's defeat responses.
            var overflow = new Effect(EffectKind.Damage,source,s.Villain.CardId,excess,Detail:"overkill");
            if (Script(s,s.Villain.CardId).ReplacesZeroHealth)
            {
                Prepend(s,overflow,new Effect(EffectKind.FinishOverkillDefeat,source,target,identityDefeat?1:0));
                return;
            }
            Prepend(s,overflow);
        }
        if(defeated)DefeatMinion(s,target,source,identityDefeat,replacementChecked:true,attack:fromAttack);
    }
    internal void DealResolvedVillainDamage(GameState s, string source, EnemyState villain, int amount, bool fromAttack = false)
    {
        var target = villain.CardId;
        var dealt = Damage(villain, amount);
        if (dealt > 0) Script(s, target).TookDamage(this, s, target, dealt);
        Emit(s, "Damage", $"{TargetName(s, target)} took {dealt} damage. {villain.Health} health remaining.", source, target, dealt);
        if (dealt > 0) QueueTriggers(s, CollectTriggers(s, new(EventKind.EnemyDamaged, source, target, dealt, Attack: fromAttack, Dealt: amount, Against: fromAttack)), prepend: true);
        if (villain.Health == 0) AdvanceVillain(s, villain, source, fromAttack);
    }
    private bool ReplaceMinionDeparture(GameState s,string target)=>s.Zones[Zone.Attachments].ToArray()
        .Any(a=>s.Cards[a].AttachedTo==target && Script(s,a).ReplacesMinionDeparture(this,s,a,target));
    // MC50 p. 3. Check raw card counts too, since lethal damage can be
    // resolved inside the same effect before the next Steady sweep.
    private bool DiscardVulnerable(GameState s,string id)
    {
        var card=s.Cards[id];
        if(card.Zone is not (Zone.Minions or Zone.Allies))return false;
        var count=Math.Max(card.Status.StunCards,card.Status.ConfuseCards);
        if(count==0||!HasKeyword(s,id,Keyword.Vulnerable)||HasKeyword(s,id,Keyword.Stalwart))return false;
        if(count<2&&HasKeyword(s,id,Keyword.Steady))return false;
        Discard(s,id);
        return true;
    }
    private bool MinionDefeatReplaced(GameState s,string target,string source)=>
        DiscardVulnerable(s,target)||ReplaceMinionDeparture(s,target)||ResolveReplacement(CollectTriggers(s,new(EventKind.EnemyWouldBeDefeated,source,target)));
    // "Defeat a minion" by a card's ability (Nova Prime).
    internal void DefeatByAbility(GameState s,string minion,string source,bool attack=false,bool ignoreWhenDefeated=false) =>
        DefeatMinion(s,minion,source,Definition(s,source).Type is "event" or "upgrade"||source==s.Player.IdentityId,
            attack:attack,ignoreWhenDefeated:ignoreWhenDefeated);
    private void DefeatMinion(GameState s,string target,string source,bool identityDefeat=false,bool replacementChecked=false,bool attack=false,bool ignoreWhenDefeated=false)
    {
        if(!s.Zones[Zone.Minions].Contains(target))return;
        if(!replacementChecked&&MinionDefeatReplaced(s,target,source))return;
        var triggers=CollectTriggers(s,new(EventKind.EnemyDefeated,source,target,ByIdentity:identityDefeat,Attack:attack));
        if(ignoreWhenDefeated)triggers.RemoveAll(t=>t.SourceId==target);
        Count(s,"minionsDefeated");
        // Forced interrupts resolve before the defeated minion leaves play.
        QueueTriggers(s,triggers.Where(t=>t.Type==AbilityType.ForcedInterrupt).ToList(),prepend:true);
        Discard(s,target,defeated:true);
        QueueTriggers(s,triggers.Where(t=>t.Type!=AbilityType.ForcedInterrupt).ToList(),prepend:true);
    }
    // "Would be dealt damage" forced interrupts that replace the damage. Tough status cards have
    // timing priority over them, except for abilities flagged with an observed earlier ordering.
    internal bool CanDamage(GameState s,string source,string target)=>!Script(s,target).PreventsDamage(this,s,target,source)&&!ModifierSources(s).Concat(LastingAbilitySources(s)).Any(m=>Script(s,m).BlocksDamageTo(this,s,m,target)||Script(s,m).BlocksDamageFrom(this,s,m,source,target));
    // The cards whose lasting ability goes on after they left play ("Go for Champions!", removed from the game).
    private IEnumerable<string> LastingAbilitySources(GameState s)=>s.LastingEffects.Where(l=>l.Kind==LastingKind.Ability&&l.TargetId is null&&s.Cards.ContainsKey(l.SourceId)&&!InPlayZone(s.Cards[l.SourceId].Zone)).Select(l=>l.SourceId).Distinct();
    private bool DamageReplaced(GameState s,string source,string target,int amount,Statuses status,bool attack=false)
    {
        var triggers=CollectTriggers(s,new(EventKind.DamageWouldBeDealt,source,target,amount,Attack:attack));
        if(ResolveReplacement(triggers.Where(t=>t.BeforeStatusCards)))return true;
        return !(status.Tough>0&&amount>0)&&ResolveReplacement(triggers.Where(t=>!t.BeforeStatusCards));
    }
    // A basic thwart's or an ally's thwart's threat removal (Effect.Detail); a (thwart) event's is told by its text.
    public const string Thwarting="thwart";
    // `thwart`: the threat is removed by a thwart (RR Thwart: a basic thwart, an ally's, or a (thwart) ability), which cards in
    // play respond to (Overwatch, Lady Spider).
    internal int RemoveSchemeThreat(GameState s,string target,int amount,string source,bool ignoreThwart=false,bool thwart=false)
    {
        Require(SchemeTargets(s,source,ignoreThwart).Contains(target),$"Invalid threat target for {Definition(s,source).Name} on {Definition(s,target).Name}");
        int removed;
        if(MainSchemeOf(s,target) is {} main)removed=RemoveThreat(main,amount);
        else {var card=s.Cards[target];removed=Math.Min(amount,card.Counters.GetValueOrDefault("threat"));card.Counters["threat"]-=removed;if(card.Counters["threat"]==0&&!Script(s,target).PersistsAtZeroThreat(this,s,target)&&!s.Queue.Any(e=>e.Kind==EffectKind.DefeatScheme&&e.TargetId==target)){Prepend(s,new Effect(EffectKind.DefeatScheme,source,target));
            QueueTriggers(s,CollectTriggers(s,new(EventKind.SchemeDefeated,source,target)).Where(t=>t.Type is AbilityType.Interrupt or AbilityType.ForcedInterrupt).ToList(),prepend:true);}}
        Emit(s,"Thwart",$"Removed {removed} threat.",source,target,removed);
        if (s.Cards.ContainsKey(source)) Script(s,source).AfterRemovingThreat(this,s,source,removed);
        if(removed>0&&MainSchemeOf(s,target) is null)Script(s,target).OnThreatRemoved(this,s,target,source,removed);
        if(removed>0&&(thwart||ThwartEvent(s,source)))foreach(var card in ModifierSources(s).ToList())Script(s,card).ThreatThwarted(this,s,card,source,target,removed);
        if(target==s.MainScheme.CardId)MainSchemeThreatRemoved(s,removed);
        // "After your hero thwarts and removes all threat from a scheme" (Turn the Tide): the hero or its thwart event.
        if(removed>0&&(MainSchemeOf(s,target) is {} cleared?cleared.Threat:s.Cards[target].Counters.GetValueOrDefault("threat"))==0&&s.Cards.ContainsKey(source)
            &&(source==s.Player.IdentityId||ThwartEvent(s,source)))
        {
            // Keep the outcome across the remaining targets and any intervening responses.
            if(s.Cards[source].Zone==Zone.Resolving) s.Cards[source].Counters["event:cleared"]=1;
            Prepend(s,new Effect(EffectKind.AfterWindow,source,target,Detail:nameof(WindowKind.SchemeCleared)));
            Script(s,source).ClearedByThwart(this,s,source,target);
        }
        // Forced responses before that window: the last threat removed from a scheme (Unleash Nova Force), by the identity or
        // one of its events or upgrades as for a defeat (ByIdentity), not an encounter card's ability (FFG ruling, August 8,
        // 2024).
        if(removed>0&&(MainSchemeOf(s,target) is {} left?left.Threat:s.Cards[target].Counters.GetValueOrDefault("threat"))==0)
            QueueTriggers(s,CollectTriggers(s,new(EventKind.ThreatCleared,source,target,removed,ByIdentity:s.Cards.ContainsKey(source)&&(source==s.Player.IdentityId||Definition(s,source).Type is "event" or "upgrade"))),prepend:true);
        if(MainSchemeOf(s,target) is {} schemeMain&&!Gliderless(s,schemeMain))
        {
            var byId=s.Cards.ContainsKey(source)&&(source==s.Player.IdentityId||Definition(s,source).Type!="ally"&&s.Cards[source].OwnerId==s.Player.Id);
            var isThwart=!ignoreThwart&&(thwart||ThwartEvent(s,source));
            var ignored=new List<Trigger>();
            if(isThwart&&Patrolled(s)&&(byId&&IdentityIgnores(s,"patrol")||s.Cards.ContainsKey(source)&&(Script(s,source).IgnoresPatrol||Script(s,source).BypassSchemeProtection(s,source))))
                ignored.AddRange(CollectTriggers(s,new(EventKind.PatrolIgnored,source,target)));
            if(CrisisSources(s).Any()&&s.Cards.ContainsKey(source)&&(Script(s,source).IgnoresCrisis||Script(s,source).BypassSchemeProtection(s,source)||s.Cards[source].Counters.ContainsKey(IgnoreCrisis)||byId&&IdentityIgnores(s,"crisis")))
                ignored.AddRange(CollectTriggers(s,new(EventKind.CrisisIgnored,source,target)));
            if(ignored.Count>0)QueueTriggers(s,ignored,prepend:true);
        }
        return removed;
    }
    // One of your events with a (thwart) ability.
    private bool ThwartEvent(GameState s,string source)=>s.Cards.ContainsKey(source)&&Definition(s,source).Type=="event"&&s.Cards[source].OwnerId==s.Player.Id&&Labels(Definition(s,source)).Contains("thwart");
    // A main scheme whose last threat was just removed advances (The Missing Milano: "the players win by advancing").
    private void MainSchemeThreatRemoved(GameState s,int removed)
    {
        if(removed>0&&s.MainScheme.Threat==0&&Script(s,s.MainScheme.CardId).AdvancesWhenCleared&&!s.Queue.Any(e=>e.Kind==EffectKind.CompleteScheme))
            Prepend(s,new Effect(EffectKind.CompleteScheme,s.MainScheme.CardId));
    }
    public const string ByEncounterCard="by-encounter-card";
    // Threat removed from the main scheme by an encounter card's ability (Collector A1's flip): not a thwart, so neither
    // crisis nor patrol applies.
    internal void RemoveMainSchemeThreat(GameState s,string source,int amount)
    {
        if(Script(s,s.MainScheme.CardId).ThreatRemovalBlocked(this,s,s.MainScheme.CardId)){Emit(s,"Threat","Threat cannot be removed from the main scheme.",source);return;}
        var removed=RemoveThreat(s.MainScheme,amount);
        Emit(s,"Threat",$"Removed {removed} threat from the main scheme.",source,s.MainScheme.CardId,removed);
        MainSchemeThreatRemoved(s,removed);
    }
    internal void Heal(GameState s,string target,int amount)
    {
        Require(HealTargets(s).Contains(target),"Target has no healable damage");
        if(s.Players.FirstOrDefault(p=>p.IdentityId==target) is {} player)player.Health=Math.Min(player.MaxHealth,player.Health+amount);
        else if(VillainOf(s,target) is {} villain)villain.Health=Math.Min(villain.MaxHealth,villain.Health+amount);
        else s.Cards[target].Damage=Math.Max(0,s.Cards[target].Damage-amount);
        Emit(s,"Heal",$"Healed {TargetName(s,target)}.",target,target,amount);
    }
    internal bool DamageBlocked(GameState s,string target) =>
        ModifierSources(s).Concat(LastingAbilitySources(s)).Any(m=>Script(s,m).BlocksDamageTo(this,s,m,target));

    internal void DamageCharacter(GameState s,string target,int amount,bool resolved=false,bool indirect=false,bool attackDamage=false)
    {
        if(amount<=0)return;
        // A friendly character that cannot take damage ("Go for Champions!") takes none, and keeps a tough status card: it
        // would take no damage (RR v1.8 Tough).
        if(DamageBlocked(s,target)){Emit(s,"Prevent",$"{TargetName(s,target)} cannot take damage.",target,target,amount);return;}
        if(!resolved && target==s.Player.IdentityId && s.Player.Status.Tough==0 &&
            Options(s,new InterruptWindow{Kind=WindowKind.CharacterDamage,SourceId=target,TargetId=target,Amount=amount}).Count>0)
        {
            Prepend(s,new Effect(EffectKind.BeginWindow,target,target,amount,Detail:nameof(WindowKind.CharacterDamage),Optional:indirect));return;
        }
        // "When a [stunned or confused] friendly character would take any amount of damage, increase that amount" (Beast
        // Mode): after a tough status card, which prevents it all.
        int Increased(Statuses status)=>status.Tough>0?amount:amount+ModifierSources(s).Sum(m=>Script(s,m).FriendlyDamageIncrease(this,s,m,target));
        if(target==s.Player.IdentityId)
        {
            if(s.Player.Status.Tough>0){DiscardTough(s,target);return;}
            amount=Increased(s.Player.Status);
            if (indirect && s.Activation is { Attack:true, Indirect:true } active)
            {
                attackDamage = true;
                if (active.IdentityDamageLimit is {} limit) amount = Math.Min(amount, Math.Max(0, limit - active.IdentityDamageDealt.GetValueOrDefault()));
            }
            // A forced prevention of the identity's own, after status cards (Groot's Flora Colossus: rulebook FAQ).
            amount-=Math.Min(amount,Script(s,target).PreventIdentityDamage(this,s,target,amount));
            // Forced preventions of cards in play (Forcefield Generator), after tough (RR Status Cards).
            foreach(var card in ModifierSources(s).ToList())if(amount>0)amount-=Math.Min(amount,Script(s,card).ForcedIdentityDamagePrevention(this,s,card,amount));
            if(amount<=0)return;
            s.Player.Health=Math.Max(0,s.Player.Health-amount);
            IndirectlyDamaged(s,target,amount);
            if(s.Player.Health==0)DefeatCharacter(s,target);
            else QueueTriggers(s,CollectTriggers(s,new(EventKind.IdentityDamaged,target,target,amount,Attack:attackDamage)),prepend:true);
        }
        else
        {
            Require(s.Zones[Zone.Allies].Contains(target),"Invalid damage recipient");
            var card=s.Cards[target];if(card.Status.Tough>0){DiscardTough(s,target);return;}
            amount=Increased(card.Status);
            // An ally's own replacement of this damage (Starhawk returns to his owner's hand).
            if(Script(s,target).ReplacesAllyDamage(this,s,target,amount))return;
            card.Damage+=amount;IndirectlyDamaged(s,target,amount);if(card.Damage>=HitPoints(s,target))DefeatCharacter(s,target);
            else QueueTriggers(s,CollectTriggers(s,new(EventKind.AllyDamaged,target,target,amount)),prepend:true);
        }
        if(indirect)foreach(var scheme in s.Zones[Zone.SideSchemes])Script(s,scheme).AfterIndirectDamage(this,s,scheme,target);
        Emit(s,"Damage",$"{Definition(s,target).Name} took {amount} damage.",target,target,amount);
    }
    // Damage an attack deals as indirect damage is damage from that attack (Sandman's "if your identity takes any amount of
    // damage from that attack"; Shake It Off), though only the defender is attacked (FFG ruling 193).
    private static void IndirectlyDamaged(GameState s,string target,int amount)
    {
        if(s.Activation is not {Attack:true,Indirect:true} a)return;
        if(!a.Damaged.Contains(target))a.Damaged.Add(target);
        if(target==s.Player.IdentityId)a.IdentityDamageDealt=a.IdentityDamageDealt.GetValueOrDefault()+amount;
    }
    // Cards in play (the zones a card "from play" leaves): Collector's replacement applies only to these (rulebook FAQ).
    private static bool InPlayZone(Zone zone)=>zone is Zone.Allies or Zone.Upgrades or Zone.Supports or Zone.Minions or Zone.SideSchemes or Zone.Attachments or Zone.Environments;
    // The villain whose forced interrupt puts cards leaving play for a discard pile into The Collection (Collector).
    internal string? Collector(GameState s)=>VillainsInPlay(s).Select(v=>v.CardId).FirstOrDefault(v=>Script(s,v).CollectsDiscards);
    // `defeated`: the card leaves play because it was defeated (a minion, an ally or a side scheme), so Victory X applies.
    internal void TuckPaymentCard(GameState s,string id,string host)
    {
        if(s.Cards[id].Zone==Zone.PlayerDiscard)Move(s,id,Zone.Captured);
        else LeavePlay(s,id,false,Zone.Captured);
        if(s.Cards[id].Zone==Zone.Captured&&s.Cards[id].AttachedTo==null)s.Cards[id].AttachedTo=host;
    }
    internal void RemoveFromPlay(GameState s,string id) => LeavePlay(s,id,false,Zone.Removed);
    internal void Discard(GameState s,string id,bool defeated=false)=>LeavePlay(s,id,defeated,null);
    // Snapshot in storage order. A previous departure can move another
    // attachment or change its host. Captured and boost cards have their own rules.
    internal void DetachFromHost(GameState s, string host)
    {
        var links = s.Players.SelectMany((_, p) => s.ZonesOf(p)[Zone.Upgrades])
            .Concat(s.Zones[Zone.Attachments]).Where(id => s.Cards[id].AttachedTo == host).ToArray();
        foreach (var id in links)
        {
            var card = s.Cards[id];
            if (card.AttachedTo != host || card.Zone is not (Zone.Upgrades or Zone.Attachments)
                || card.Counters.ContainsKey("internal:leaving-play")) continue;
            LeavePlayWithHost(s, host, id);
        }
    }

    // An attachment leaves with its host: discarded, unless its script sets itself aside instead — a permanent attachment
    // cannot be discarded (RR Permanent), so Frostbite returns to its set-aside pool instead of stranding unattached
    // (changelog lead #311, MCDG #1297).
    internal void LeavePlayWithHost(GameState s,string host,string attached)
    {
        if(Script(s,attached).SetAsideWhenHostLeaves(this,s,attached))
        {
            Move(s,attached,Zone.SetAside);s.Cards[attached].AttachedTo=null;s.Cards[attached].Counters.Clear();s.Cards[attached].Damage=0;
            s.Cards[attached].Status=new();
            s.LastingEffects.RemoveAll(l=>l.TargetId==attached);
            Emit(s,"SetAside",Definition(s,attached).Name+" is set aside as its host leaves play.",attached);
        }
        else Discard(s,attached);
    }
    // "Put … faceup into The Collection" (Infiltrate the Museum): from play, as a card leaving play (its attachments go
    // with the usual rules); from a hand, deck or discard pile, moved directly.
    internal void PutIntoCollection(GameState s,string id)
    {
        if(InPlayZone(s.Cards[id].Zone)){LeavePlay(s,id,false,Zone.Collection);return;}
        Move(s,id,Zone.Collection);s.Cards[id].AttachedTo=null;
        Emit(s,"Collection",Definition(s,id).Name+" goes into The Collection.",id);
    }
    // RR Permanent: a permanent card cannot leave play, so effects that would discard it cannot choose it.
    internal bool CanLeavePlay(GameState s,string id)=>!Definition(s,id).Rules.Has(Keyword.Permanent)&&!Script(s,id).CannotBeRemovedByAbilities;
    internal void DealMinionFacedown(GameState s,string id,PlayerState recipient)
    {
        LeavePlay(s,id,false,Zone.DealtEncounter);
        if(s.Cards[id].Zone==Zone.DealtEncounter) EncounterDealt(s,id,recipient);
    }
    private void LeavePlay(GameState s,string id,bool defeated,Zone? into)
    {
        if(!defeated && s.Cards[id].Zone==Zone.Minions && ReplaceMinionDeparture(s,id))return;
        // RR Permanent: effects cannot remove a permanent card from play (none in their own sets do).
        if(Definition(s,id).Rules.Has(Keyword.Permanent)&&s.Cards[id].Zone is Zone.Upgrades or Zone.Supports or Zone.Allies or Zone.Attachments or Zone.Environments or Zone.SideSchemes&&s.Phase!=Phase.GameOver)return;
        s.Cards[id].Counters["internal:leaving-play"]=1;
        var leavingAlly=s.Cards[id].Zone==Zone.Allies;
        if(leavingAlly || s.Cards[id].Zone==Zone.Minions)Script(s,s.MainScheme.CardId).CharacterLeavingOrFlipping(this,s,id);
        if(leavingAlly)Script(s,id).BeforeLeavingPlay(this,s,id);
        if(s.Phase!=Phase.GameOver&&CardRegistry.For(s.Cards[id].DefinitionId).LossMessageOnLeave is {} loss){EndGame(s,"Defeat",loss);return;}
        if(!Script(s,id).KeepCapturedOnLeave)foreach(var held in s.Zones[Zone.Captured].Where(c=>s.Cards[c].AttachedTo==id).ToArray())
        if(IsInvocationCard(s,held))ReturnInvocation(s,held);else
        // An encounter card held facedown (the treacheries Noir holds) goes to the encounter discard pile.
        if(s.Cards[held].OwnerId=="encounter"){Move(s,held,Zone.EncounterDiscard);s.Cards[held].AttachedTo=null;}else
        {Move(s,held,Script(s,id).DiscardCapturedOnLeave?Zone.PlayerDiscard:Zone.Hand);s.Cards[held].AttachedTo=null;Emit(s,"ReturnCard",Script(s,id).DiscardCapturedOnLeave?"Discarded an attached card.":Definition(s,id).Name+" returned a captured card.",held);}
        var returnMinion = s.Cards[id].Zone == Zone.Minions && s.Zones[Zone.Attachments].Any(a => s.Cards[a].AttachedTo == id && Script(s,a).ShuffleAttachedMinionOnDiscard);
        // Every player's upgrades: one attached to an enemy engaged with another player (Death-Glow, Spider-Tracer).
        DetachFromHost(s, id);
        s.LastingEffects.RemoveAll(l=>l.TargetId==id);
        // A minion's facedown boost cards (Solus) are discarded with it.
        if(s.Cards[id].Zone==Zone.Minions)foreach(var boost in s.Zones[Zone.Boost].Where(c=>s.Cards[c].AttachedTo==id).ToArray()){s.Cards[boost].AttachedTo=null;Move(s,boost,Zone.EncounterDiscard);}
        var limitBefore=AllyLimit(s);
        var card=s.Cards[id];var encounter=card.OwnerId=="encounter";var scheme=card.Zone is Zone.SideSchemes or Zone.Attachments;
        if(encounter&&card.Zone==Zone.SideSchemes&&card.Pile is null&&ModifierSources(s).Select(m=>Script(s,m).SideSchemeDiscardPile(this,s,m)).FirstOrDefault(p=>p is not null) is {} sidePile)card.Pile=sidePile;
        // RR Victory X: a defeated character or side scheme goes to the victory display instead of its owner's discard pile,
        // so it is never placed into a discard pile (and Collector does not take it).
        var collector=into is null&&InPlayZone(card.Zone)?Collector(s):null;
        // "When [this card] leaves play, remove him from the game" (Cosmo, Odin's King side). A two-sided card is removed from the
        // game entering any out-of-play area but the victory display (RR Double-Sided Card): defeated with Victory X, it goes
        // there (Jubilee; the Magneto ally, FFG ruling 259).
        var captor = leavingAlly ? s.Zones[Zone.SideSchemes].FirstOrDefault(c => Script(s,c).CapturesDepartingAlly(this,s,c,id)) : null;
        var destination=into??(defeated&&HasKeyword(s,id,Keyword.Victory)?Zone.VictoryDisplay:Script(s,id).LeavesPlayRemoved?Zone.Removed:collector is not null?Zone.Collection:encounter?Zone.EncounterDiscard:Zone.PlayerDiscard);
        if (captor != null) destination = Zone.Captured;
        if (destination == Zone.EncounterDiscard && card.Zone == Zone.Environments && Script(s,s.MainScheme.CardId).SetAsideOnDiscard(this,s,s.MainScheme.CardId,id)) destination = Zone.SetAside;
        // "When a player card would be placed into a discard pile from play, … shuffle that card into its owner's deck
        // instead" (Pinpoint): the current player's own cards.
        var reshuffled=destination==Zone.PlayerDiscard&&card.OwnerId==s.Player.Id&&ModifierSources(s).FirstOrDefault(m=>m!=id&&Script(s,m).ReplacesDiscardFromPlay(this,s,m,id)) is not null;
        if(reshuffled)destination=Zone.PlayerDeck;
        if(card.Zone is Zone.Attachments or Zone.Upgrades && card.AttachedTo is {} host)Script(s,id).OnDetached(this,s,id,host);
        if (returnMinion && destination == Zone.EncounterDiscard) destination = Zone.EncounterDeck;
        Move(s,id,destination);
        if (returnMinion && destination == Zone.EncounterDeck) Shuffle(s,Zone.EncounterDeck,random);
        if(destination==Zone.EncounterDiscard && Definition(s,id).Type=="obligation")
            QueueTriggers(s,CollectTriggers(s,new(EventKind.ObligationDiscarded,id)),prepend:true);
        if(reshuffled){Shuffle(s,Zone.PlayerDeck,random);Emit(s,"Shuffle",Definition(s,id).Name+" is shuffled into its owner's deck instead of discarded.",id);}
        s.Cards[id].AttachedTo=null;s.Cards[id].Counters.Clear();s.Cards[id].Damage=0;s.Cards[id].Status=new();
        if(destination==Zone.Captured && into==Zone.Captured)Emit(s,"Capture","Tucked "+Definition(s,id).Name+".",id);
        else Emit(s,destination==Zone.Collection?"Collection":destination==Zone.VictoryDisplay?"Victory":"Discard",
            destination==Zone.Collection?Definition(s,id).Name+" goes into The Collection.":destination==Zone.VictoryDisplay?Definition(s,id).Name+" goes to the victory display.":destination==Zone.Removed?Definition(s,id).Name+" is removed from the game.":"Discarded "+Definition(s,id).Name+".",id);
        if (captor != null) s.Cards[id].AttachedTo = captor;
        if(collector is not null)Script(s,collector).OnCollected(this,s,collector,id);
        // Amount 1: it was defeated (Operation Zero Tolerance: "after an enemy attacks and defeats an ally", wherever it went).
        if (destination == Zone.PlayerDiscard && card.Zone is Zone.Upgrades or Zone.Supports && s.Phase != Phase.GameOver)
            QueueTriggers(s,CollectTriggers(s,new(EventKind.DiscardedFromPlay,id,card.ControllerId ?? card.OwnerId)),prepend:true);
        if (destination==Zone.EncounterDiscard && card.Zone==Zone.Minions && s.Phase!=Phase.GameOver)
            QueueTriggers(s,CollectTriggers(s,new(EventKind.MinionDiscardedFromPlay,id)),prepend:true);
        if(leavingAlly&&s.Phase!=Phase.GameOver)QueueTriggers(s,CollectTriggers(s,new(EventKind.AllyLeftPlay,id,Amount:defeated?1:0)),prepend:true);
        // A side scheme's or attachment's constant modifiers end as it leaves play (The "Immortal" Klaw, Distracting Taunts).
        if(scheme&&s.Phase!=Phase.GameOver)RefreshVillainHitPoints(s);
        RefreshPlayerHitPoints(s);
        // A defeat replacement can discard an attachment and recursively heal another minion.
        // Recheck each candidate when visited, rather than retaining stale lethal-HP results.
        foreach(var minion in s.Zones[Zone.Minions].ToArray())
            if(s.Cards[minion].Zone==Zone.Minions&&!s.Cards[minion].Counters.ContainsKey("internal:leaving-play")&&s.Cards[minion].Damage>=HitPoints(s,minion))DefeatMinion(s,minion,id);
        foreach(var ally in s.Zones[Zone.Allies].ToArray())
            if(!s.Cards[ally].Counters.ContainsKey("internal:leaving-play")&&s.Cards[ally].Damage>=HitPoints(s,ally))DefeatCharacter(s,ally);
        if(AllyLimit(s)<limitBefore&&CountedAllies(s)>AllyLimit(s)&&s.Phase!=Phase.GameOver)Prepend(s,new Effect(EffectKind.AllyLimit,id));
    }
    internal bool EnsurePlayerDeck(GameState s)
    {
        if(s.Zones[Zone.PlayerDeck].Count>0)return true;
        if(s.Zones[Zone.PlayerDiscard].Count==0)return false;
        foreach(var id in s.Zones[Zone.PlayerDiscard].ToArray())Move(s,id,Zone.PlayerDeck);
        Shuffle(s,Zone.PlayerDeck,random);
        DealEncounter(s);
        // "After your deck runs out" / "after a player resets their deck" (Soul World, Universal Church of Truth).
        QueueTriggers(s,CollectTriggers(s,new(EventKind.PlayerDeckReset,s.Player.IdentityId)),prepend:true);
        Emit(s,"DeckExhausted","Player deck reset; an encounter card is dealt or owed. Reveal waits for the encounter phase.");
        Emit(s,"Shuffle","Reshuffled the player discard into the player deck.");return true;
    }
    // RR Player Deck: reset an emptied deck, but stop this discard effect at that boundary.
    // Unlike drawing, discarding does not continue into the newly shuffled deck.
    internal List<string> DiscardTopOfDeck(GameState s,int count)
    {
        var discarded=new List<string>();var dealt=0;
        for(var i=0;i<count&&s.Zones[Zone.PlayerDeck].Count>0;i++){var id=s.Zones[Zone.PlayerDeck][0];if(DealtFromDeck(s,id)){dealt++;continue;}Move(s,id,Zone.PlayerDiscard);discarded.Add(id);}
        Emit(s,"Discard",$"Discarded the top {discarded.Count} card(s) of the deck: {string.Join(", ",discarded.Select(id=>Definition(s,id).Name))}.",amount:discarded.Count);
        if(s.Zones[Zone.PlayerDeck].Count==0)EnsurePlayerDeck(s);
        // The encounter cards dealt instead are replaced from the (reshuffled) deck once the discard is done (FFG ruling,
        // June 2022: Masterful Mirage).
        if(dealt>0)DrawCards(s,dealt);
        DeckDiscardResponses(s, discarded);
        return discarded;
    }
    // A deck reset or a successful search can remove cards before the response window.
    private void DeckDiscardResponses(GameState s, List<string> discarded)
    {
        if (discarded.Count == 0) return;
        var listeners = s.Zones[Zone.Supports].Concat(s.Zones[Zone.SideSchemes]).Any(c => Script(s, c).RespondsFromDiscard);
        var effects = discarded.Where(c => s.Cards[c].Zone == Zone.PlayerDiscard && (listeners || Script(s,c).RespondsFromDiscard))
            .Select(c => new Effect(EffectKind.DeckDiscardResponses, c)).ToList();
        if (effects.Count > 0) Prepend(s, [.. effects]);
    }
    // "Discard cards from the top of your deck until …, then add it to your hand": the match goes to hand; the discarding
    // stops when the deck empties, and it does not continue into the newly shuffled deck (RR Player Deck; Q3.3 P4).
    internal string? DigPlayerDeck(GameState s,Func<string,bool> match)
    {
        var dealt=0;string? found=null;var discarded=new List<string>();
        while(s.Zones[Zone.PlayerDeck].FirstOrDefault() is {} card)
        {
            if(DealtFromDeck(s,card)){dealt++;if(s.Zones[Zone.PlayerDeck].Count==0){EnsurePlayerDeck(s);break;}continue;}
            Move(s,card,Zone.PlayerDiscard);discarded.Add(card);
            if(match(card)){Move(s,card,Zone.Hand);EnsurePlayerDeck(s);found=card;break;}
            if(s.Zones[Zone.PlayerDeck].Count==0){EnsurePlayerDeck(s);break;}
        }
        if(dealt>0)DrawCards(s,dealt);
        DeckDiscardResponses(s, discarded);
        return found;
    }
    // Printed resources of one symbol on the given cards (Repulsor Blast, Electromagnetic Backlash).
    internal int PrintedResources(GameState s,IEnumerable<string> cards,string symbol)=>cards.Sum(id=>Definition(s,id).Resources.Where(r=>r.Symbol==symbol).Sum(r=>r.Amount));
    // An encounter card in a player's deck (Mysterio) the main scheme deals instead of letting it be drawn or discarded
    // ("When you would draw or discard an encounter card from your deck, deal it to yourself as a facedown encounter card
    // → draw 1 card": Maze of Mirrors). The caller draws the replacements once its own draw or discard is done: cards drawn
    // together are dealt after the draw, and the hand ends no larger (rulebook FAQ; FFG ruling, July 2022).
    internal bool DealtFromDeck(GameState s,string card)
    {
        if(s.Cards[card].OwnerId!="encounter"||!Script(s,s.MainScheme.CardId).DealsEncounterCardsFromDeck)return false;
        DealEncounter(s,card);
        Emit(s,"Deal",$"{Definition(s,s.MainScheme.CardId).Name}: an encounter card from your deck is dealt to you facedown.",s.MainScheme.CardId);
        return true;
    }
    // Drawing up to hand size (setup, mulligan, end of turn) checks hand size after each card: a card that does not count
    // toward it is replaced by another draw (Connection to the Worldmind; Boggs's clarifications, ruling September 2023).
    internal void DrawCards(GameState s,int count,bool upToHandSize=false)
    {
        var drawn=0;
        // Each encounter card dealt instead of drawn is replaced; a deck of nothing else stops at its reshuffle (bounded).
        for(int i=0,guard=count+s.Zones[Zone.PlayerDeck].Count+s.Zones[Zone.PlayerDiscard].Count+1;i<count&&guard-->0;i++)
        {
            if(!EnsurePlayerDeck(s))break;
            var top=s.Zones[Zone.PlayerDeck][0];
            if(DealtFromDeck(s,top)){EnsurePlayerDeck(s);i--;continue;}
            // Expert campaign: an obligation drawn from a player deck is put into play immediately and not replaced.
            if(Definition(s,top).Type=="obligation"&&s.Cards[top].OwnerId==s.Player.Id&&!Script(s,top).HeldInHand){Move(s,top,Zone.Supports);s.Cards[top].Ready=true;EntersPlay(s,top);Emit(s,"Obligation",Definition(s,top).Name+" was drawn and is put into play.",top);EnsurePlayerDeck(s);continue;}
            Move(s,top,Zone.Hand);drawn++;EnsurePlayerDeck(s);
            if(upToHandSize&&!Script(s,top).CountsTowardHandSize)i--;
            // An encounter card with an "after this card enters your hand" ability (Shapeshifter Surprise) resolves it at once,
            // before the rest of the draw: cards are drawn one at a time (FFG ruling, August 14, 2025). The rest is queued after.
            if((s.Cards[top].OwnerId=="encounter" || s.Mission!=null)&&Script(s,top).RespondsWhenEnteringHand)
            {
                Emit(s,"Draw",$"Drew {drawn} card(s).",amount:drawn);
                Prepend(s,[new Effect(EffectKind.Chosen,top,Detail:CardScript.EnteredHandDetail),.. count-i-1>0?new[]{new Effect(EffectKind.Draw,s.Player.IdentityId,Amount:count-i-1,Detail:upToHandSize?UpToHandSize:null)}:[]]);
                return;
            }
        }
        Emit(s,"Draw",$"Drew {drawn} card(s).",amount:drawn);
    }
    internal const string UpToHandSize="up-to-hand-size";
}
