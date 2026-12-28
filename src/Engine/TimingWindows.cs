using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    // System entry points for the M6 encounter coordinator. These are not HTTP/debug
    // endpoints. Tests use real computed transitions from controlled domain states.
    public GameState BeginAttack(GameState state,string attacker,int damage,string? defender=null)
    {
        var s=Restore(Checkpoint(state));RequireQuiet(s);Require(EnemyTargets(s).Contains(attacker)&&damage>=0,"Invalid attack");
        var status=EnemyStatus(s,attacker);
        if(status.Stunned>0){status.Stunned--;Emit(s,"Status","Stunned replaced the enemy attack.",attacker);return s;}
        var triggers=CollectTriggers(s,new(EventKind.AttackInitiated,attacker));
        if(ResolveReplacement(triggers))return s;
        var target=defender??s.Player.IdentityId;
        if(defender is not null)
        {
            Require(defender==s.Player.IdentityId&&s.Player.Form==Form.Hero||s.Zones[Zone.Allies].Contains(defender),"Invalid defender");
            Exhaust(s,defender);if(defender==s.Player.IdentityId)damage=Math.Max(0,damage-Value(s,defender,Stat.Defense));
        }
        s.Queue.Add(new(EffectKind.BeginWindow,attacker,target,damage,Detail:WindowKind.AttackDamage.ToString()));
        QueueTriggers(s,triggers,prepend:false);
        Drain(s);return s;
    }
    public GameState BeginScheme(GameState state,int threat)
    {
        var s=Restore(Checkpoint(state));RequireQuiet(s);Require(threat>=0,"Negative scheme amount");
        if(s.Villain.Status.Confused>0){s.Villain.Status.Confused--;return s;}
        s.Window=new(){Id=NextId(s),Kind=WindowKind.VillainScheme,SourceId=s.Villain.CardId,TargetId=s.MainScheme.CardId,Amount=threat};
        RefreshWindow(s);Drain(s);return s;
    }
    public GameState BeginThreat(GameState state,string scheme,int amount)
    {
        var s=Restore(Checkpoint(state));RequireQuiet(s);Require(amount>=0&&(scheme==s.MainScheme.CardId||s.Zones[Zone.SideSchemes].Contains(scheme)),"Invalid threat placement");
        s.Window=new(){Id=NextId(s),Kind=WindowKind.ThreatPlacement,SourceId=scheme,TargetId=scheme,Amount=amount};RefreshWindow(s);Drain(s);return s;
    }
    public GameState BeginTreachery(GameState state,string card,IEnumerable<Effect> whenRevealed)
    {
        var s=Restore(Checkpoint(state));RequireQuiet(s);Require(s.Cards.ContainsKey(card)&&Definition(s,card).Type=="treachery","Expected treachery");
        s.Window=new(){Id=NextId(s),Kind=WindowKind.Treachery,SourceId=card,TargetId=s.Player.IdentityId,After=whenRevealed.ToList()};RefreshWindow(s);Drain(s);return s;
    }
    private static void RequireQuiet(GameState s)=>Require(s.Payment is null&&s.Decision is null&&s.Window is null&&s.Queue.Count==0&&s.Acknowledgment is null&&s.Activation is null&&s.Phase!=Phase.GameOver,"Finish pending resolution first");
    // Everything the player asked now may use in the current window: interrupt/response events in hand (paid when
    // played), then abilities of the identity and cards in play.
    public List<WindowOption> WindowOptions(GameState s)=>s.Window is {} w?SeatOptions(s,w):[];
    public List<string> InterruptOptions(GameState s)=>WindowOptions(s).Select(o=>o.CardId).ToList();
    // Local multiplayer (M1.3): a window asks its own player first, then each other player in turn as that player
    // (paying from their own hand), until every player has passed since the last ability used. Another player is asked
    // only about their own cards, and the window still concerns its own player ("you" in its text).
    private List<WindowOption> SeatOptions(GameState s,InterruptWindow w)
    {
        if(ToughFirst(s,w))return [];
        if(w.Home is not {} home||home==s.CurrentPlayer)return PlayerOptions(s,w,TriggerSources(s)).Concat(w.Offers.Where(o=>!w.UsedCards.Contains(o.SourceId)).Select(o=>new WindowOption(o.SourceId,false,0))).ToList();
        var concerned=s.Concerned;s.Concerned=home;
        // The first player is also asked about encounter cards' First Player Interrupts (Kree Command Ship).
        try{return PlayerOptions(s,w,OwnSources(s).Concat(s.CurrentPlayer==s.FirstPlayer?SharedSources(s).Where(id=>Script(s,id).FirstPlayerWindowAbility):[])).ToList();}finally{s.Concerned=concerned;}
    }
    // What anyone may use: the player asked now, else the next other player with something (probes and opening).
    private List<WindowOption> Options(GameState s,InterruptWindow w)=>SeatOptions(s,w) is {Count:>0} own?own:NextSeat(s,w) is {} p?AsSeat(s,w,p,()=>SeatOptions(s,w)):[];
    // A tough status card prevents an attack's damage before any "would take damage" interrupt (RR Damage, steps 2 and 3; RR
    // v1.8 FAQ, General Questions), so none is offered; piercing discards it first (Q3.4 b).
    private bool ToughFirst(GameState s,InterruptWindow w)=>w.Kind==WindowKind.AttackDamage&&w.Amount>0&&s.Activation is {} a&&!Piercing(s,a)
        &&(GameEngine.CharacterPlayer(s,w.TargetId)>=0?GameEngine.CharacterStatus(s,w.TargetId).Tough>0:false);
    // RR Peril: while a player resolves a peril card, other players cannot play cards or trigger abilities.
    public bool PerilActive(GameState s)=>s.Phase==Phase.Player&&s.Zones[Zone.Attachments].Any(a=>s.Cards[a].AttachedTo==s.Player.IdentityId&&Script(s,a).BlocksOtherPlayers)||s.Zones[Zone.Resolving].Any(id=>HasKeyword(s,id,Keyword.Peril));
    private int? NextSeat(GameState s,InterruptWindow w)=>PlayersOwnWindow(w.Kind)||PerilActive(s)?null:OtherPlayers(s).Where(p=>w.Passed?.Contains(p)!=true).Cast<int?>().FirstOrDefault(p=>AsSeat(s,w,p!.Value,()=>SeatOptions(s,w).Count>0));
    private static T AsSeat<T>(GameState s,InterruptWindow w,int player,Func<T> read)
    {
        var home=w.Home;w.Home??=s.CurrentPlayer;
        try{return AsPlayer(s,player,read);}finally{w.Home=home;}
    }
    // The player asked now has passed or has nothing: ask the next player who has something, else none is left.
    private bool AskNextSeat(GameState s)
    {
        var w=s.Window!;if(PlayersOwnWindow(w.Kind)||s.Players.Count==1)return false;
        if((w.Passed??=[]).Contains(s.CurrentPlayer)is false)w.Passed.Add(s.CurrentPlayer);
        if(NextSeat(s,w) is not {} next)return false;
        w.Home??=s.CurrentPlayer;s.CurrentPlayer=next;return true;
    }
    // Windows after something one player did (changed form, attacked, defended, played an event or ally, used a basic
    // power, cleared a scheme): their responses are that player's ("after you change form", "after your hero defends").
    private static bool PlayersOwnWindow(WindowKind kind)=>kind is WindowKind.FormChanged or WindowKind.HeroAttackResolved or WindowKind.HeroThwartResolved or WindowKind.AllyAttackResolved or WindowKind.AllyAttacking or WindowKind.AllyThwarting
        or WindowKind.HeroDefended or WindowKind.HeroDefending or WindowKind.BasicPower or WindowKind.AbilityAttack or WindowKind.EventPlaying or WindowKind.EventPlayed or WindowKind.AllyPlayed or WindowKind.PreparationResolved or WindowKind.SchemeCleared or WindowKind.BasicPowerUsed;
    private IEnumerable<WindowOption> PlayerOptions(GameState s,InterruptWindow w,IEnumerable<string> sources)=>
        // Cards played as if from hand count as hand cards (Jocasta's attached Defense event).
        PlayFromHandCandidates(s).Concat(DiscardPlayCards(s)).Where(id=>!w.UsedCards.Contains(id)&&!PlayPrevented(s,id)&&CanAfford(s,id)&&RequirementAvailable(s,id)&&Script(s,id).InterruptEligible(this,s,id,w))
            // An ally put into play by its own interrupt (Pip the Troll) pays that interrupt's symbols, not its cost.
            .Select(id=>Definition(s,id).Type=="ally"&&Script(s,id).WindowSymbol(s,id) is {} required?new WindowOption(id,true,required.Split(',').Length,required):new WindowOption(id,true,Cost(s,id)))
        .Concat(sources.Where(id=>!w.UsedCards.Contains(id)&&!HeroTriggersBlocked(s,id)&&Script(s,id).WindowAbilityEligible(this,s,id,w)&&!AbilityLabelPrevented(s,id)).Select(id=>new WindowOption(id,false,Script(s,id).WindowCost(this,s,id,w),Script(s,id).WindowSymbol(s,id))));
    // After windows open only when something can respond, so no identifier is consumed otherwise.
    // The FormChanged window's detail when an energy form changes, followed by the form's card id.
    public const string EnergyFormDetail = "EnergyForm:";
    // The same when a mass form changes (Vision), followed by the mass form upgrade's id.
    public const string MassFormDetail = "MassForm:";
    internal static bool AdditionalFormDetail(string? detail) => detail?.StartsWith(EnergyFormDetail) == true || detail?.StartsWith(MassFormDetail) == true;
    internal const string FlippedToSolid = "internal:flipped-to-solid";
    internal static void ClearFlippedToSolid(GameState s) { foreach (var u in s.Zones[Zone.Upgrades]) s.Cards[u].Counters.Remove(FlippedToSolid); }
    internal bool IsEventAction(GameState s,string source,string label)=>
        (Script(s,source).PlayLabels(this,s,source) ?? Labels(Definition(s,source))).Contains(label) && !LabelCancelled(s,source);

    internal void OpenAfterWindow(GameState s,WindowKind kind,string source,string target,string? detail=null,bool defeated=false,int amount=0,List<string>? paidTypes=null,bool fromAlterEgo=false)
    {
        // Amount 1: an additional form changed (Spectrum's energy forms, Vision's mass forms: "after you change form", not "to
        // hero form").
        if(kind==WindowKind.FormChanged)QueueTriggers(s,CollectTriggers(s,new(EventKind.FormChanged,source,target,AdditionalFormDetail(detail)?1:0,FromAlterEgo:fromAlterEgo)),prepend:true);
        var w=new InterruptWindow{Kind=kind,SourceId=source,TargetId=target,Detail=detail,Defeated=defeated,Amount=amount,PaidTypes=paidTypes};
        if ((kind == WindowKind.AbilityAttack || kind == WindowKind.EventPlaying &&
            IsEventAction(s,source,"attack")) &&
            Script(s,s.Player.IdentityId).BeforeHeroAttack(this,s,s.Player.IdentityId,w)) return;
        if(Options(s,w).Count==0){if(kind is WindowKind.HeroAttackResolved or WindowKind.HeroDefended)ClearFlippedToSolid(s);return;}
        w.Id=NextId(s);s.Window=w;
        if(SeatOptions(s,w).Count==0)AskNextSeat(s);
    }
    private void ResolveInterrupt(GameState s,Command c)
    {
        if(s.Decision is {Continuation:EffectKind.Interrogation} room){
            Require(c.DecisionId==room.Id,"Stale Interrogation Room decision");
            Require((c.CardIds?.Count??0)==0&&(c.ResourceAbilityIds?.Count??0)==0&&(c.SourceId is null||c.SourceId==room.SourceId),"Invalid Interrogation Room cost or source");
            ResolveChoice(s,c with {Kind=CommandKind.Choose,ChoiceId=room.Options.Single(o=>o.Value==(c.SourceId is null?"pass":"use")).Id});return;
        }
        var w=s.Window??throw new RuleViolation("No interrupt window");
        if((w.Kind is WindowKind.AttackDamage or WindowKind.VillainScheme)&&IsVillain(s,s.Activation?.EnemyId))
            for(var i=0;i<s.Queue.Count;i++)if(s.Queue[i].Kind==EffectKind.FinishActivation)s.Queue[i]=s.Queue[i] with {Detail="prevented"};
        Require(c.DecisionId==w.Id,"Stale interrupt window");
        if(c.SourceId is null)
        {
            Require((c.CardIds?.Count??0)==0&&(c.ResourceAbilityIds?.Count??0)==0,"Pass cannot spend resources");
            if(!AskNextSeat(s))FinishWindow(s);return;
        }
        var queueBefore=s.Queue.Count;
        var option=WindowOptions(s).FirstOrDefault(o=>o.CardId==c.SourceId)??throw new RuleViolation("Interrupt is not eligible");
        // After an ability is used every player may respond again.
        w.Passed=null;
        w.OfferZeroContinuation=false;
        var id=c.SourceId;
        if(!option.FromHand)
        {
            if(w.Offers.FirstOrDefault(o=>o.SourceId==id) is {} offer)
            {
                Require((c.CardIds?.Count??0)==0&&(c.ResourceAbilityIds?.Count??0)==0,"This interrupt has no resource cost");
                w.UsedCards.Add(id);Prepend(s,offer.Effects.ToArray());ResumeAfterEffects(s,w,queueBefore);return;
            }
            // A single required symbol applies to every resource of the cost (Distracting Taunts: two physical).
            var script=Script(s,id);
            List<string> payment=[];
            if(option.Cost>0)payment=Spend(s,id,option.Cost,c,script.WindowSymbol(s,id),script.VariableAbilityCost?int.MaxValue:option.Cost);
            else Require((c.CardIds?.Count??0)==0&&(c.ResourceAbilityIds?.Count??0)==0,"This ability has no resource cost");
            w.UsedCards.Add(id);Emit(s,"Interrupt","Used "+Definition(s,id).Name+".",id);
            var resolved = script.ResolveWindowAbility(this,s,id,w,payment);
            AfterPlayerAbility(s,id);
            if(resolved)return;
            ResumeAfterEffects(s,w,queueBefore);return;
        }
        // An ally whose interrupt puts it into play from hand (Pip the Troll): it pays its symbols and enters play under the
        // control of the player the window concerns.
        var fromTop = PlayableTop(s,id);
        if (fromTop) Script(s,s.Player.IdentityId).DeckTopPlayed(s);
        if(Definition(s,id).Type=="ally")
        {
            var required=Script(s,id).WindowSymbol(s,id);var paid=Spend(s,id,option.Cost,c,required,required?.Split(',').Length??1);CardPaid(s,id);
            var controller=s.Players.FirstOrDefault(p=>p.IdentityId==w.TargetId)?.Id;
            w.UsedCards.Add(id);PlayPaid(s,id,null,paid,played:Script(s,id).PlayedByInterrupt,controller:controller is null||controller==s.Player.Id?null:controller);
            if (fromTop) EnsurePlayerDeck(s);
            Emit(s,"Interrupt",Definition(s,id).Name+" enters play.",id);ResumeAfterEffects(s,w,queueBefore);return;
        }
        var symbols=Spend(s,id,option.Cost,c,RequiredResources(s,id));CardPaid(s,id);Move(s,id,Zone.PlayerDiscard);s.Cards[id].AttachedTo=null;
        if (fromTop) EnsurePlayerDeck(s);
        Emit(s,"Interrupt","Played "+Definition(s,id).Name+".",id);
        CardPlaying(s,id);
        if(EventCountered(s,id)){ResumeAfterEffects(s,w,queueBefore);return;}
        s.Window=null;BeginEvent(s,id,null,symbols,w);
    }
    // The open window, or the one waiting to resume after a card's choice (Teamwork).
    internal static InterruptWindow? PendingWindow(GameState s)=>s.Window??s.Queue.FirstOrDefault(e=>e.Kind==EffectKind.ResumeWindow)?.Resume;
    private void ResumeAfterEffects(GameState s,InterruptWindow w,int queueBefore)
    {
        if(s.Window==w&&(s.Queue.Count>queueBefore||s.Decision is not null))
        {
            s.Queue.Insert(s.Queue.Count-queueBefore,new Effect(EffectKind.ResumeWindow,w.SourceId,Resume:w));
            s.Window=null;
        }
        else RefreshWindow(s);
    }
    private void RefreshWindow(GameState s)
    {
        if(s.Window is {} w&&(w.Cancelled||(w.Kind is WindowKind.VillainScheme or WindowKind.ThreatPlacement)&&w.Amount==0&&!w.AllowZeroThreat||InterruptOptions(s).Count==0&&!AskNextSeat(s)))FinishWindow(s);
    }
    private void FinishRecovery(GameState s, InterruptWindow w)
    {
        Heal(s, w.SourceId, w.Amount);
        QueueTriggers(s, CollectTriggers(s, new(EventKind.Recovered, w.SourceId)), prepend: true);
    }

    internal void FinishWindow(GameState s)
    {
        var w=s.Window!;s.Window=null;
        if(w.Home is {} home)s.CurrentPlayer=home;
        if(w.Cancelled)
        {
            if(w.Kind==WindowKind.EncounterReveal&&s.Cards.TryGetValue(w.SourceId,out var cancelledCard))
                cancelledCard.Counters["internal:reveal-cancelled"]=1;
            return;
        }
        switch(w.Kind)
        {
            case WindowKind.AttackDamage:AttackDamage(s,w);break;
            case WindowKind.CharacterDamage:DamageCharacter(s,w.TargetId,w.Amount,resolved:true,indirect:w.Detail=="indirect");break;
            case WindowKind.CharacterDefeat:FinishCharacterDefeat(s,w.TargetId);break;
            case WindowKind.VillainScheme:
                // A scheme can remove threat instead. Only redirect threat still being placed.
                if (s.Activation?.SchemeReplacement is { } redirect && w.Amount>0 && s.Zones[Zone.Upgrades].Contains(redirect))
                    w.Amount-=Script(s,redirect).RedirectSchemeThreat(this,s,redirect,w.Amount);
                s.Window=new(){Id=NextId(s),Kind=WindowKind.ThreatPlacement,SourceId=w.SourceId,TargetId=w.TargetId,Amount=w.Amount};RefreshWindow(s);break;
            case WindowKind.ThreatPlacement:
                w.Amount=Math.Max(0,w.Amount);
                if(MainSchemeOf(s,w.TargetId) is {} placedOn){PlaceThreat(placedOn,w.Amount);if(placedOn.Threat>=MainSchemeLimit(s,placedOn))CheckSchemeCompletion(s,placedOn);}
                else s.Cards[w.TargetId].Counters["threat"]=s.Cards[w.TargetId].Counters.GetValueOrDefault("threat")+w.Amount;
                Emit(s,"Threat",$"Placed {w.Amount} threat.",w.SourceId,w.TargetId,w.Amount);
                // On a main scheme too (Night of the Sentinels: "after threat is placed here"), unless it was just completed.
                if(w.Amount>0&&s.Phase!=Phase.GameOver&&s.Cards[w.TargetId].Zone is Zone.MainScheme or Zone.SideSchemes)QueueTriggers(s,CollectTriggers(s,new(EventKind.ThreatPlaced,w.SourceId,w.TargetId,w.Amount)),prepend:true);
                if(s.Activation is {Attack:false} activation && w.SourceId==activation.EnemyId)activation.ThreatPlaced+=w.Amount;
                if(w.Detail=="phase-start" && w.Amount>0 && w.TargetId==s.MainScheme.CardId && s.Phase!=Phase.GameOver && !s.Queue.Any(e=>e.Kind==EffectKind.CompleteScheme&&e.SourceId==w.TargetId))Script(s,w.TargetId).AfterPhaseThreat(this,s,w.TargetId);
                if(w.OfferZeroContinuation&&s.Phase!=Phase.GameOver){
                    s.Window=new(){Id=NextId(s),Kind=WindowKind.ThreatPlacement,SourceId=w.SourceId,TargetId=w.TargetId,Amount=0,AllowZeroThreat=true};RefreshWindow(s);
                }break;
            case WindowKind.EncounterReveal:case WindowKind.Treachery:s.Queue.InsertRange(0,w.After);break;
            // Then what an interrupt left for after the power (Leading Blow: "if that attack still deals damage").
            case WindowKind.AbilityAttack:
                if(EnemyTargets(s,true).Contains(w.TargetId))
                    Prepend(s,new DamageSpec(DamageOrigin.Ability,Overkill:w.Overkill).Packet(w.SourceId,w.TargetId!,w.Amount));
                break;
            case WindowKind.BasicPower when w.Detail == "recovery": FinishRecovery(s, w); break;
            case WindowKind.BasicPower:s.Queue.InsertRange(0,BasicPowerEffects(s,w).Concat(w.After));break;
            case WindowKind.BoostCounted:s.Queue.InsertRange(0,w.After);break;
            case WindowKind.EnemyActivating:s.Queue.InsertRange(0,w.After);break;
            case WindowKind.BoostTurning:s.Queue.InsertRange(0,w.After);if(s.Activation is not null)OpenBoostRevealed(s,w.SourceId);break;
            case WindowKind.SchemeCleared:s.Queue.InsertRange(0,w.After);break;
            case WindowKind.AllyThwarting:AllyThwartEffects(s,w);s.Queue.AddRange(w.After);break;
            case WindowKind.AllyAttacking:if(EnemyTargets(s).Contains(w.TargetId)||s.Zones[Zone.Attachments].Contains(w.TargetId)&&Script(s,w.TargetId).AttackableAttachment)s.Queue.InsertRange(0,AllyAttackEffects(s,w.SourceId,w.TargetId,w.Amount,w.Overkill).Concat(w.After));break;
            // After windows resolve nothing themselves; responses already queued their effects.
            case WindowKind.EventPlaying:case WindowKind.EventPlayed:case WindowKind.BoostRevealed:case WindowKind.MinionBoostRevealed:case WindowKind.AttackInitiated:case WindowKind.HeroAttackResolved:case WindowKind.HeroThwartResolved:case WindowKind.AllyAttackResolved:case WindowKind.FormChanged:case WindowKind.MinionEntered:case WindowKind.MinionWouldEngage:case WindowKind.MinionEngaging:case WindowKind.HeroDefended:case WindowKind.HeroDefending:case WindowKind.PreparationResolved:case WindowKind.Surge:case WindowKind.AllyPlayed:case WindowKind.BasicPowerUsed:
                if(w.Kind is WindowKind.HeroAttackResolved or WindowKind.HeroDefended)ClearFlippedToSolid(s);
                s.Queue.InsertRange(0,w.After);break;
        }
    }
    public GameState CompleteRound(GameState state)
    {
        var s=Restore(Checkpoint(state));RequireQuiet(s);Require(s.Phase==Phase.VillainBoundary&&VillainsInPlay(s).Any(v=>v.Health>0),"Round cannot advance");
        QueueTriggers(s,CollectTriggers(s,new(EventKind.RoundEnded)),prepend:false);
        s.LastingEffects.RemoveAll(l=>l.Until==Expiry.EndOfRound);PassFirstPlayer(s);s.CurrentPlayer=s.FirstPlayer;s.Round++;s.Turn++;StartRoundLimits(s);StartTurnLimits(s);EndTurnEffects(s);EndPhaseEffects(s);s.Phase=Phase.Player;s.BoundaryReason=null;
        Emit(s,"Round","A new player turn begins.");QueueTriggers(s,CollectTriggers(s,new(EventKind.PlayerPhaseBegan)),prepend:false);QueueTriggers(s,CollectTriggers(s,new(EventKind.PlayerTurnBegan)),prepend:false);Drain(s);return s;
    }
}
