using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    private bool EncounterEffect(GameState s,Effect e)
    {
        switch(e.Kind)
        {
            case EffectKind.VillainPhaseStepOneEnded:if(s.Cards[e.SourceId].Zone is Zone.MainScheme or Zone.SideSchemes or Zone.Villain)Script(s,e.SourceId).AfterVillainPhaseStepOne(this,s,e.SourceId);break;
            case EffectKind.RestoreActivation:s.Activation=e.Suspended;foreach(var gone in s.Players.Where(p=>p.Eliminated).ToList())EndActivationAgainst(s,gone);break;
            case EffectKind.IndirectDamage:BeginIndirectDamage(s,e.SourceId,e.Amount,e.Detail==AmongPlayers);break;
            case EffectKind.Divide:DivideBasicPower(s,e);break;
            case EffectKind.CountBoost:CountBoost(s,e);break;
            case EffectKind.CompleteScheme:Script(s,e.SourceId).MainSchemeCleared(this,s,e.SourceId);break;
            case EffectKind.RepeatReveal:RepeatWhenRevealed(s,e.SourceId);break;
            case EffectKind.StartVillainPhase:ReadyForVillainPhase(s);break;
            case EffectKind.BeginVillainPhase:StartVillainPhase(s);break;
            case EffectKind.AddThreat:
                if(MainSchemeOf(s,e.TargetId) is null&&!s.Zones[Zone.SideSchemes].Contains(e.TargetId!))break;
                // Tower Defense: "Encounter cards that refer to 'the main scheme' refer to both main scheme cards" (rulebook p. 10).
                if(s.OtherMainScheme is {} second&&e.TargetId==s.MainScheme.CardId&&e.Detail!="phase-start"&&s.Cards.TryGetValue(e.SourceId,out var from)&&MainSchemeOf(s,e.SourceId) is null&&Definition(s,from.Id).Aspect=="encounter")
                    s.Queue.Insert(0,e with {TargetId=second.CardId,Detail="both-main-schemes"});
                s.Window=new(){Id=NextId(s),Kind=WindowKind.ThreatPlacement,SourceId=e.SourceId,TargetId=e.TargetId!,Amount=e.Amount,Detail=e.Detail};RefreshWindow(s);break;
            case EffectKind.SetPlayer when e.Detail=="perspective":
                // Another player's ability resolves as that player, then play returns (M1.3); an eliminated player's
                // part is skipped, up to its end.
                if(s.Players[e.Amount].Eliminated){for(var depth=0;s.Queue.Count>0;){var skipped=s.Queue[0];s.Queue.RemoveAt(0);if(skipped is {Kind:EffectKind.SetPlayer,Detail:"perspective"})depth++;else if(skipped is {Kind:EffectKind.SetPlayer,Detail:"perspective-end"}&&depth--==0)break;}break;}
                (s.Perspectives??=[]).Add(s.CurrentPlayer);s.CurrentPlayer=e.Amount;break;
            case EffectKind.SetPlayer when e.Detail=="perspective-end":
                if(s.Perspectives is {Count:>0} back)
                {
                    var to=back[^1];back.RemoveAt(back.Count-1);if(back.Count==0)s.Perspectives=null;
                    // Eliminated meanwhile: the next player still in the game.
                    if(s.Players[to].Eliminated)to=Enumerable.Range(1,s.Players.Count).Select(i=>(to+i)%s.Players.Count).FirstOrDefault(i=>!s.Players[i].Eliminated,s.CurrentPlayer);
                    s.CurrentPlayer=to;
                }
                break;
            case EffectKind.SetPlayer when e.Detail=="perspective-set":
                if(!s.Players[e.Amount].Eliminated)s.CurrentPlayer=e.Amount;break;
            case EffectKind.SetPlayer:
                // The villain phase turns to a player (local multiplayer); an eliminated player is skipped.
                if(!s.Players[e.Amount].Eliminated){s.CurrentPlayer=e.Amount;break;}
                // An eliminated player's villain activation and minions are skipped.
                if(s.Queue.FirstOrDefault() is {Kind:EffectKind.Activate,Detail:"active-villain"})s.Queue.RemoveAt(0);
                if(s.Queue.FirstOrDefault() is {Kind:EffectKind.ActivateMinions})s.Queue.RemoveAt(0);
                break;
            case EffectKind.GiveControl:GiveControl(s,e.SourceId,e.TargetId!);break;
            case EffectKind.CampaignStep:CampaignGame.For(s.Setup.Campaign?.CampaignId)?.Step(this,s,e);break;
            case EffectKind.PlayerSetup:
                // A player's setup abilities after the mulligans (local multiplayer), as that player.
                if(s.Players[e.Amount].Eliminated)break;
                s.CurrentPlayer=e.Amount;Script(s,s.Player.IdentityId).PlayerSetup(this,s,s.Player.IdentityId);break;
            case EffectKind.ActivateMinions:
                var activated=e.Cards??[];
                // The minions engaged with the player whose turn of the villain phase this is.
                var next=s.Zones[Zone.Minions].FirstOrDefault(id=>!activated.Contains(id)&&EngagedWithYou(s,id));
                if(next is not null)Prepend(s,new Effect(EffectKind.Activate,next,Detail:"normal"),e with {Cards=activated.Append(next).ToList()});
                else if(activated.Count==0)Prepend(s,new Effect(EffectKind.Acknowledge,s.Villain.CardId,Detail:"No minions to activate."));
                break;
            case EffectKind.EnterMinion:
                EnterMinion(s,e.SourceId,e.Detail=="reveal",e.Optional,e.Amount!=0);
                break;
            case EffectKind.Activate:StartActivation(s,e);break;
            case EffectKind.SelectDefender:
                DealActivationBoost(s);
                // A defense ability may change seats before the basic defense choice.
                // An explicit declaration (Shieldmaiden) also completes that choice.
                if(s.Activation!.DefenderId is {} declared && OtherController(s,declared) is {} defending)
                {
                    s.Activation.Home=s.CurrentPlayer;
                    s.CurrentPlayer=defending;
                }
                if(s.Activation.DefenderSelected)
                {
                    Prepend(s,new Effect(EffectKind.RevealBoost,s.Activation.EnemyId));
                    if(s.Activation.DefenderId==s.Player.IdentityId)OpenAfterWindow(s,WindowKind.HeroDefending,s.Activation.EnemyId,s.Player.IdentityId);
                    break;
                }
                s.Activation.AwaitingDefender=true;break;
            case EffectKind.RevealBoost:DealActivationBoost(s);RevealBoost(s);break;
            case EffectKind.ResolveActivation:ResolveActivation(s);break;
            case EffectKind.FinishActivation:FinishActivation(s,e.Detail=="prevented");break;
            case EffectKind.DealEncounters when e.Detail=="replace":
                var eligible=e.Cards!.Where(c=>Script(s,c).CanReplaceDeal(s,c)).ToList();
                if(eligible.Count==0){Prepend(s,e with {Detail="unprevented"});break;}
                var guard=eligible[0];
                var controller=OtherController(s,guard)??s.CurrentPlayer;
                AsPlayerFor(s,controller,guard,()=>Pause(s,guard,"Prevent the encounter card for "+TargetName(s,e.SourceId)+"?",[
                    (guard,TargetName(s,guard),[new(EffectKind.Chosen,guard,e.SelectedEncounter,Detail:"prevent")]),
                    ("pass","Pass",[e with {Cards=eligible.Skip(1).ToList()}])
                ]));
                break;
            case EffectKind.DealEncounters when e.Detail=="unprevented":
                AsPlayer(s,s.Players.FindIndex(p=>p.Id==e.TargetId),()=>{
                    if(e.SelectedEncounter is {} card) DealSelected(s,card,s.Player);
                    else DealFromDeck(s);
                });
                break;
            case EffectKind.DealEncounters when e.TargetId is { } dealRecipient:
                AsPlayer(s,s.Players.FindIndex(p=>p.Id==dealRecipient),()=>DealEncounter(s));
                break;
            case EffectKind.DealEncounters:
                if(e.Detail == null && Script(s,s.MainScheme.CardId).BeforeDealing(this,s))break;
                SettleEncounterDebt(s);
                // One card to each player in player order, then one per hazard icon, continuing in player order.
                // Resolve responses to each deal before drawing the next player's card.
                var order=PlayerOrder(s).ToList();
                Prepend(s,Enumerable.Range(0,order.Count+HazardIcons(s))
                    .Select(i=>e with {TargetId=order[i%order.Count].Id}).ToArray());
                break;
            case EffectKind.RevealNext:
                SettleEncounterDebt(s);
                // RR Villain Phase step 4: each player reveals their dealt cards in dealt order, in player order.
                if(PlayerOrder(s).Select(p=>(p,card:s.Zones[Zone.DealtEncounter].FirstOrDefault(id=>(s.Cards[id].AssignedTo??s.Players[s.FirstPlayer].Id)==p.Id))).FirstOrDefault(x=>x.card is not null) is {card:{} dealt} nextDealt)
                {s.CurrentPlayer=s.Players.IndexOf(nextDealt.p);Prepend(s,new Effect(EffectKind.RevealCard,dealt,Detail:"dealt",Cards:e.Cards),e);}
                break;
            case EffectKind.RevealCard:
                // "When you would reveal an encounter card" (Scarlet Spider, Spider-Tingle), each card in play asked once per reveal,
                // before it is seen; the reveal resumes after each decision (several copies may trigger: FFG ruling 89).
                if(ModifierSources(s).ToList().FirstOrDefault(source=>s.Cards[e.SourceId].Counters.TryAdd(RevealAsked+source,1)&&Script(s,source).BeforeEncounterReveal(this,s,source,e.SourceId)) is not null)
                {Prepend(s,e);break;}
                foreach(var asked in s.Cards[e.SourceId].Counters.Keys.Where(k=>k.StartsWith(RevealAsked,StringComparison.Ordinal)).ToList())s.Cards[e.SourceId].Counters.Remove(asked);
                s.EncounterReveals.Add(e.SourceId);
                // Remember the origin before the card moves into the common resolving zone.
                if (Script(s,e.SourceId).SurgesFromEncounterDeck &&
                    s.Cards[e.SourceId].Zone is Zone.EncounterDeck or Zone.DealtEncounter or Zone.Resolving)
                    s.Cards[e.SourceId].Counters["internal:deck-reveal"] = 1;
                if(e.Detail is "dealt" or "surge-dealt")s.Cards[e.SourceId].Counters["dealt-reveal"]=1;
                s.Cards[e.SourceId].Counters.Remove("internal:reveal-cancelled");
                Move(s,e.SourceId,Zone.Resolving);
                foreach(var source in ModifierSources(s).ToList())Script(s,source).OnEncounterRevealed(this,s,source,e.SourceId);
                Prepend(s,new Effect(EffectKind.WhenRevealed,e.SourceId,Detail:"open"),new(EffectKind.FinishReveal,e.SourceId,Detail:e.Detail=="surge-obligation"?"without-art":null,Cards:(e.Cards??[]).Append(e.SourceId).ToList()));
                if(e.Detail!="surge-obligation")Notify(s,e.Cards is {Count:>0}?"EncounterComplete":"EncounterCard","Revealed "+Definition(s,e.SourceId).Name+".",(e.Cards??[]).Append(e.SourceId).ToArray());break;
            case EffectKind.WhenRevealed:
                // Its "When Revealed" effects cancelled as it was revealed (Cosmic Ward): nothing resolves; it is discarded.
                if(s.Cards[e.SourceId].Counters.ContainsKey("internal:effects-cancelled"))break;
                // Every ability on this window cancels the revealed card, so a card that cannot be canceled opens none (Q3.3 E11).
                if(e.Detail=="open" && Cancelable(s,e.SourceId) && Options(s,new InterruptWindow{Kind=WindowKind.EncounterReveal,SourceId=e.SourceId,TargetId=s.Player.IdentityId}).Count>0)
                {
                    s.Window=new(){Id=NextId(s),Kind=WindowKind.EncounterReveal,SourceId=e.SourceId,TargetId=s.Player.IdentityId,After=[e with {Detail="after-reveal"}]};RefreshWindow(s);
                }
                else if(e.Detail is "open" or "after-reveal"&&Definition(s,e.SourceId).Type=="treachery"&&Cancelable(s,e.SourceId))
                {
                    s.Window=new(){Id=NextId(s),Kind=WindowKind.Treachery,SourceId=e.SourceId,TargetId=s.Player.IdentityId,After=[e with {Detail="resolve"}]};RefreshWindow(s);
                }
                else RevealEffects(s,e.SourceId,deferQuickstrike:e.Detail=="incited"&&e.Optional,incited:e.Detail=="incited");
                break;
            case EffectKind.FinishReveal:
                // RR Surge: the player resolving the obligation gets the extra card.
                // Keep that perspective until the reveal and all nested effects finish.
                var recipient=ObligationRecipient(s,e.SourceId);
                if(recipient>=0 && recipient!=s.CurrentPlayer && !s.Players[recipient].Eliminated)
                {
                    Prepend(s,AsPerspective(recipient,e.SourceId),e,EndPerspective(e.SourceId));
                    break;
                }
                s.Cards[e.SourceId].Counters.Remove("internal:deck-reveal");
                var wasDealt=s.Cards[e.SourceId].Counters.Remove("dealt-reveal");
                var surge=s.Cards[e.SourceId].Counters.Remove("surge")|Definition(s,e.SourceId).Rules.Has(Keyword.Surge)|GrantedKeyword(s,e.SourceId,Keyword.Surge)>0;
                if(s.Cards[e.SourceId].Counters.Remove(WhenRevealedCancelled))surge=false;
                // Cancelling a card's effects cancels its keywords too (FFG ruling on Grappling Hook).
                var cancelledEffects=s.Cards[e.SourceId].Counters.Remove("internal:effects-cancelled");
                if(cancelledEffects)surge=false;
                // A resolved treachery a card in play takes instead of its discard (Noir, the SP//dr pack's ally): some of its effects resolved.
                var took=s.Cards[e.SourceId].Zone==Zone.Resolving&&Definition(s,e.SourceId).Type=="treachery"&&!cancelledEffects
                    &&ModifierSources(s).ToList().Any(m=>Script(s,m).TakesResolvedTreachery(this,s,m,e.SourceId));
                if(!took&&s.Cards[e.SourceId].Zone==Zone.Resolving)Discard(s,e.SourceId);
                // Discarding it can end the game (a hit point bonus lost with it defeats the last hero).
                if(s.Phase==Phase.GameOver)break;
                EnsureEncounterDeck(s);
                if (Definition(s,e.SourceId).Type == "treachery" && !cancelledEffects)
                    QueueTriggers(s,CollectTriggers(s,new(EventKind.TreacheryRevealed,e.SourceId,s.Player.IdentityId)),prepend:true);
                var history=s.EncounterReveals.Count>0?s.EncounterReveals.ToList():e.Detail=="scheme"?[e.SourceId]:e.Cards??[e.SourceId];
                for(var i=0;i<s.Queue.Count;i++)if(s.Queue[i].Kind==EffectKind.RevealNext)s.Queue[i]=s.Queue[i] with {Cards=history};
                var surges=1+(s.Cards[e.SourceId].Counters.Remove("internal:surge-repeats",out var repeated)?repeated:0);
                if(surge&&TakeEncounter(s,Zone.Resolving) is {} extra){
                    var detail=Definition(s,e.SourceId).Type=="obligation"?"surge-obligation":wasDealt?"surge-dealt":"surge";
                    for(var n=1;n<surges;n++)if(TakeEncounter(s,Zone.Resolving) is {} more)Prepend(s,new Effect(EffectKind.RevealCard,more,Detail:detail,Cards:history));
                    Prepend(s,new Effect(EffectKind.RevealCard,extra,Detail:detail,Cards:history));
                    // Interrupts to the surge keyword resolving (Espionage) come before the next card.
                    OpenAfterWindow(s,WindowKind.Surge,e.SourceId,s.Player.IdentityId);break;
                }
                if(s.Zones[Zone.DealtEncounter].Count>0&&s.Queue.FirstOrDefault()?.Kind==EffectKind.RevealNext)break;
                if(e.Detail=="scheme")Notify(s,"EncounterSchemeComplete",Definition(s,e.SourceId).Name+" scheme resolved.",(e.Cards??[]).ToArray());
                else Notify(s,"EncounterComplete",Definition(s,e.SourceId).Name+" resolved.",e.Detail=="without-art"?[]:history.ToArray());
                break;
            case EffectKind.StageSetup:Script(s,e.SourceId).OnStageEntered(this,s,e.SourceId);break;
            case EffectKind.AttachEncounter:
                Require(AttachmentHosts(s,e.SourceId).Contains(e.TargetId!),"Attachment target is no longer legal");
                Move(s,e.SourceId,Zone.Attachments);s.Cards[e.SourceId].AttachedTo=e.TargetId;Script(s,e.SourceId).InitializeInPlay(this,s,e.SourceId);RefreshVillainHitPoints(s);
                Emit(s,"Attach",Definition(s,e.SourceId).Name+" attached to "+TargetName(s,e.TargetId!)+".",e.SourceId);break;
            case EffectKind.RoundEnd:EndRound(s);break;
            // Damage to the identity or an ally; nothing if that ally has left play meanwhile (retaliate).
            case EffectKind.DamageFriendly:
            {
                var amount=e.Amount;
                if(e.Detail=="indirect" && s.Activation is { Attack:true, Indirect:true } a &&
                    a.EnemyId==e.SourceId && e.TargetId==s.Player.IdentityId)
                    foreach(var support in ModifierSources(s).Where(c=>s.Cards[c].Zone==Zone.Supports).ToArray())
                        amount-=Math.Min(amount,Script(s,support).PreventEnemyAttackDamage(this,s,support,a.EnemyId,amount));
                if(amount>0 && (e.TargetId==s.Player.IdentityId||s.Zones[Zone.Allies].Contains(e.TargetId!)))
                    DamageCharacter(s,e.TargetId!,amount,indirect:e.Detail=="indirect");
                break;
            }
            case EffectKind.ShuffleNemesis:
                ShuffleNemesis(s);break;
            case EffectKind.AssignDamage:
                if(e.TargetId is not null)s.Cards[e.SourceId].Counters["assigned:"+e.TargetId]=s.Cards[e.SourceId].Counters.GetValueOrDefault("assigned:"+e.TargetId)+1;
                AssignDamage(s,e.SourceId,e.Amount);break;
            case EffectKind.ResolveAssigned:
                foreach(var pair in s.Cards[e.SourceId].Counters.Where(p=>p.Key.StartsWith("assigned:")).ToArray())
                {if(s.Phase==Phase.GameOver)break;DamageCharacter(s,pair.Key[9..],pair.Value);}
                break;
            case EffectKind.RandomDiscard:RandomDiscard(s);break;
            case EffectKind.Acknowledge:
                if(e.Detail?.StartsWith("notice:")==true){var notice=e.Detail[7..].Split('\n',2);Notify(s,notice[0],notice[1],(e.Cards??[]).Where(s.Cards.ContainsKey).ToArray());}
                else if(e.Detail?.StartsWith("forced:")==true)Notify(s,"ForcedInterrupt",e.Detail[7..],e.SourceId);
                else Notify(s,"GameStep",e.Detail??"Continue.");break;
            default:return false;
        }
        return true;
    }
    // RR Hazard Icon: each hazard icon on a card in play (a side scheme, the main scheme, an environment or an attachment:
    // Kree Command Ship, Vandarian Power Wand) deals one additional encounter card.
    internal int HazardIcons(GameState s)=>HazardSources(s).Sum(x=>x.Count);
    public IEnumerable<(string Id,int Count)> HazardSources(GameState s)=>
        s.Zones[Zone.MainScheme].Concat(s.Zones[Zone.SideSchemes]).Concat(s.Zones[Zone.Environments]).Concat(s.Zones[Zone.Attachments])
        // Hazard on player cards (Venom, Symbiote Suit) also deals one extra card in total.
        .Concat(PlayerIconSources(s))
        .Select(id=>(id,SuppressedIcons(s,id)?0:Definition(s,id).Hazard))
        // A scheme can grant several icons, e.g. one for each enemy.
        .Concat(s.Zones[Zone.SideSchemes].Select(id=>(id,SuppressedIcons(s,id)?0:Script(s,id).HazardIconsGranted(this,s,id)))).Where(x=>x.Item2>0);
    // Find only searches eligible areas. In particular, never inspect a dealt encounter card.
    internal string? FindCard(GameState s, Func<CardDefinition, bool> matches) =>
        s.AllZoneLists().Where(area => InPlayZone(area.Zone) || area.Zone is Zone.SetAside or Zone.PlayerDeck
            or Zone.PlayerDiscard or Zone.EncounterDeck or Zone.EncounterDiscard or Zone.Hand)
            .SelectMany(area => area.Ids).FirstOrDefault(id => matches(Definition(s, id)));

    internal void ShuffleNemesis(GameState s,string? keepAside=null)
    {
        foreach(var id in s.Zones[Zone.SetAside].Where(id=>id!=keepAside&&Definition(s,id).SetCode==Identity(s).NemesisSet).ToArray())Move(s,id,Zone.EncounterDeck);
        ShufflePile(s,null);
    }
    private void DealActivationBoost(GameState s)
    {
        var a=s.Activation!;if(a.BoostDealt)return;a.BoostDealt=true;
        // RR Villainous: a minion with villainous is given one boost card when it activates.
        // Facedown boost cards an enemy was given beforehand (the villain's; Solus) turn faceup with this activation's.
        foreach(var id in s.Zones[Zone.Boost].Where(id=>s.Cards[id].AttachedTo==a.EnemyId).ToArray())
        {s.Cards[id].AttachedTo=null;a.BoostIds.Add(id);}
        if(!IsVillain(s,a.EnemyId))
        {if(HasKeyword(s,a.EnemyId,Keyword.Villainous)&&!a.SkipBaseBoost&&TakeEncounter(s,Zone.Boost,BoostPile(s,a.EnemyId)) is {} dealt)a.BoostIds.Add(dealt);return;}
        if(!a.SkipBaseBoost&&TakeEncounter(s,Zone.Boost,BoostPile(s,a.EnemyId)) is {} boost)a.BoostIds.Add(boost);
    }
    // Discard cards from the top of the encounter deck until one matches; returns that card (now in
    // the encounter discard pile), or null at the first deck reset without a match.
    internal string? DiscardUntil(GameState s,Func<CardDefinition,bool> match)
    {
        EnsureEncounterDeck(s);
        // RR Encounter Deck: a discard-until effect ends at the first deck reset.
        var limit=EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Count();
        for(var i=0;i<limit;i++)
        {
            if(TakeEncounter(s,Zone.EncounterDiscard) is not {} id)return null;
            Emit(s,"Discard","Discarded "+Definition(s,id).Name+" from the encounter deck.",id);
            if(match(Definition(s,id)))return id;
        }
        return null;
    }
    // Search the encounter deck (and discard pile) for a card, shuffle the encounter deck, then
    // reveal the card found (villain stage and main scheme setup abilities).
    internal void SearchAndReveal(GameState s,Func<CardDefinition,bool> match,bool discardPile)
    {
        var zones=discardPile?s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]):s.Zones[Zone.EncounterDeck];
        var found=zones.FirstOrDefault(x=>match(Definition(s,x)));
        var fromDeck=found is not null&&s.Zones[Zone.EncounterDeck].Contains(found);
        if(found is not null)Move(s,found,Zone.Resolving);
        Shuffle(s,Zone.EncounterDeck,random);
        if(found is not null)
        {
            if(fromDeck&&Options(s,new InterruptWindow{Kind=WindowKind.EncounterReveal,SourceId=found,TargetId=s.Player.IdentityId}).Count>0)
                Prepend(s,new Effect(EffectKind.RevealCard,found));
            else RevealEffects(s,found);
        }
    }
    // Offers responses to a minion entering play (Hawkeye), revealed or put into play.
    private void MinionEnteredResponse(GameState s,string id)
    {
        // Forced responses to any minion entering play (Taskmaster's Training Camp: give it a tough status card).
        QueueTriggers(s,CollectTriggers(s,new(EventKind.CardEnteredPlay,id)).Where(t=>t.Type==AbilityType.ForcedResponse).ToList(),prepend:true);
        if(Options(s,new InterruptWindow{Kind=WindowKind.MinionEntered,SourceId=id,TargetId=id}).Count>0)
            Prepend(s,new Effect(EffectKind.AfterWindow,id,id,Detail:nameof(WindowKind.MinionEntered)));
    }
    // The top card of a separate encounter deck with its own discard pile (Red Skull's side-scheme
    // deck), moved to Resolving. The deck reshuffles its discard pile, without an acceleration token, as soon as it is
    // empty (Red Skull rulebook: "If the side-scheme deck is ever empty"), so the card just taken is not in the new deck.
    internal string? TakeFromPile(GameState s,string pile)
    {
        ResetPile(s,pile);
        if(EncounterPile(s,Zone.EncounterDeck,pile).FirstOrDefault() is not {} id)return null;
        Move(s,id,Zone.Resolving);ResetPile(s,pile);return id;
    }
    private void ResetPile(GameState s,string pile)
    {
        if(EncounterPile(s,Zone.EncounterDeck,pile).Any())return;
        var discard=EncounterPile(s,Zone.EncounterDiscard,pile).ToArray();if(discard.Length==0)return;
        foreach(var card in discard)Move(s,card,Zone.EncounterDeck);
        ShufflePile(s,pile);Emit(s,"Shuffle","Reshuffled the side-scheme discard pile into its deck.");
    }
    internal void ShuffleEncounterPile(GameState s,string pile)=>ShufflePile(s,pile);
    // A side scheme's threat as it enters play: its starting threat (per player unless printed without the per-player
    // icon, base_threat_fixed), a script's extra per player, and hinder X ("enters play with X threat on it", in addition
    // to its starting threat; RR Hinder X), per player when printed with the icon.
    internal int SideSchemeStartingThreat(GameState s,string id)
    {
        var d=Definition(s,id);var players=PlayerCount(s);
        var hinder=d.Rules.Get(Keyword.Hinder) is {} h?h.Value*(h.Detail==KeywordParser.PerPlayer?players:1):0;
        return Script(s,id).StartingThreat(s,id) ?? d.BaseThreat*(d.BaseThreatFixed?1:players)+Script(s,id).InitialThreatPerPlayer*players+hinder;
    }
    // "Put into play" (Hunting Down Heroes' setup: Hydra Patrol): no When Revealed text.
    internal void PutSideSchemeIntoPlay(GameState s,string id)
    {
        var d=Definition(s,id);
        Move(s,id,Zone.SideSchemes);s.Cards[id].Counters["threat"]=SideSchemeStartingThreat(s,id);
        Emit(s,"SideScheme",d.Name+" enters play.",id);
        if (d.Type == "player_side_scheme") CheckPlayerSchemeLimit(s,id);
        RefreshVillainHitPoints(s);
    }
    // RR Unique Icon: a non-villain card matches a unique card in play when both share a title
    // without subtitles, or one's subtitle matches the other's title or subtitle. Every player's identity and allies count.
    internal bool MatchesUniqueInPlay(GameState s,string id)
    {
        var d=Definition(s,id);if(!d.Unique)return false;
        var shared=s.Zones[Zone.Villain].Concat(s.Zones[Zone.Minions]).Concat(s.Zones[Zone.Attachments]).Concat(s.Zones[Zone.Environments]);
        var playerCards=Enumerable.Range(0,s.Players.Count).Where(p=>!s.Players[p].Eliminated)
            .SelectMany(p=>s.ZonesOf(p)[Zone.Allies].Concat(s.ZonesOf(p)[Zone.Upgrades]).Concat(s.ZonesOf(p)[Zone.Supports]));
        if(shared.Concat(playerCards).Where(c=>c!=id).Any(c=>DeckRules.MatchesUnique(d,Definition(s,c))))return true;
        return Enumerable.Range(0,s.Players.Count).Where(p=>!s.Players[p].Eliminated)
            .Any(p=>AsPlayer(s,p,()=>DeckRules.MatchesUnique(d,Catalog.Definitions[Identity(s).HeroFace],rightAlterEgo:Catalog.Definitions[Identity(s).AlterEgoFace].Name)));
    }
    // FFG ruling (December 2025, ahead of a Rules Reference update): a unique non-villain card that would be revealed
    // while another unique card with its name is in play is discarded instead, and the player revealing it is dealt a
    // facedown encounter card; when put into play (not revealed), it is discarded without dealing a replacement card.
    internal bool UniqueClash(GameState s,string id,bool dealReplacement=true)
    {
        if(!MatchesUniqueInPlay(s,id))return false;
        s.Cards[id].Counters.Remove("dealt-reveal");
        Discard(s,id);
        if(dealReplacement)DealEncounter(s);
        Emit(s,"Unique",dealReplacement
            ? $"{Definition(s,id).Name} is unique and already in play: it is discarded, and {DisplayName(s,s.Player.IdentityId)} is dealt a facedown encounter card."
            : $"{Definition(s,id).Name} is unique and already in play: it is discarded.",id);
        return true;
    }
    // A revealed attachment's legal hosts: its own targets, without a character that cannot have encounter cards attached.
    private string AttachmentHost(GameState s,string id,string host)=>IsVillain(s,host)
        ?s.Zones[Zone.Minions].FirstOrDefault(c=>Script(s,c).TakesVillainAttachment(this,s,c,id))??host:host;
    private bool Cancelable(GameState s,string id)=>!Script(s,id).CannotBeCanceled &&
        (Definition(s,id).Type!="treachery"||!s.Zones[Zone.Attachments].Any(c=>Script(s,c).PreventsTreacheryCancellation));
    private List<string> AttachmentHosts(GameState s,string id)=>Script(s,id).AttachmentTargets(this,s,id)
        .Select(t=>AttachmentHost(s,id,t)).Distinct().Where(t=>!s.Cards.ContainsKey(t)||!Script(s,t).RefusesAttachments).ToList();
    // An encounter attachment put into play attached to a card (setup's Power Stone, Nebula's Techniques): no reveal.
    internal void AttachEncounterCard(GameState s,string id,string host)
    {
        host=AttachmentHost(s,id,host);
        Move(s,id,Zone.Attachments);s.Cards[id].AttachedTo=host;Script(s,id).InitializeInPlay(this,s,id);RefreshVillainHitPoints(s);
        Emit(s,"Attach",Definition(s,id).Name+" attached to "+TargetName(s,host)+".",id);
    }
    // An encounter support the first player controls (the Milano): in their play area, owned by the scenario. Already in play: nothing.
    internal void PutEncounterSupportIntoPlay(GameState s,string id)
    {
        if(s.Cards[id].Zone==Zone.Supports)return;
        if(Definition(s,id).Type!="support")throw new InvalidDataException("Only an encounter support can begin the game in play: "+Definition(s,id).Name);
        var first=s.Players[s.FirstPlayer];
        AsPlayer(s,s.FirstPlayer,()=>Move(s,id,Zone.Supports));
        ZoneList(s,s.Cards[id]).Remove(id);s.Cards[id]=s.Cards[id] with {ControllerId=first.Id,AssignedTo=null};ZoneList(s,s.Cards[id]).Add(id);
        s.Cards[id].Ready=true;EntersPlay(s,id);
        Emit(s,"Support",Definition(s,id).Name+" enters play under "+DisplayName(s,first.IdentityId)+"'s control.",id);
    }
    // An encounter card with the setup keyword begins the game in play (RR Appendix II, step 11): an attachment on its
    // target (the villain by default), an environment (Formidable Foe), or a support the first player controls.
    internal void PutSetupCardIntoPlay(GameState s,string id)
    {
        switch(Definition(s,id).Type)
        {
            case "side_scheme":PutSideSchemeIntoPlay(s,id);break;
            case "attachment":AttachEncounterCard(s,id,Script(s,id).AttachmentTarget(this,s,id)??s.Villain.CardId);break;
            case "environment":PutEnvironmentIntoPlay(s,id);break;
            case "ally":
                s.Cards[id] = s.Cards[id] with { ControllerId = s.Players[s.FirstPlayer].Id };
                Move(s,id,Zone.Allies); s.Cards[id].Ready = true; EntersPlay(s,id); break;
            default:PutEncounterSupportIntoPlay(s,id);break;
        }
    }
    // The modular sets a scenario set aside (The Hood) that are still set aside, in the setup's order.
    internal List<string> SetAsideModules(GameState s)=>Catalog.Scenarios[s.Setup.Scenario].ModulesSetAside?s.Setup.Modules.Where(set=>s.Zones[Zone.SetAside].Any(c=>s.Cards[c].OwnerId=="encounter"&&!Definition(s,c).Rules.Has(Keyword.Linked)&&Definition(s,c).SetCode==set)).ToList():[];
    // "Choose 1 set-aside modular encounter set at random, then shuffle it into the encounter deck" (The Hood). Its setup
    // cards enter play as the set is added (FFG ruling, Apr 2025: "Setup and Permanent cards come into play when that set
    // is added to the encounter deck"). Nothing happens once every set is in.
    internal void ShuffleInSetAsideModule(GameState s,string source)
    {
        var sets=SetAsideModules(s);
        if(sets.Count==0){Emit(s,"Shuffle","No modular encounter set is left set aside.",source);return;}
        var set=sets[random.Next(s.Random,sets.Count)];
        var cards=s.Zones[Zone.SetAside].Where(c=>s.Cards[c].OwnerId=="encounter"&&!Definition(s,c).Rules.Has(Keyword.Linked)&&Definition(s,c).SetCode==set).ToList();
        foreach(var c in cards)Move(s,c,Zone.EncounterDeck);
        Emit(s,"Shuffle",$"{Catalog.SetNames.GetValueOrDefault(set,set)} is shuffled into the encounter deck.",source);
        foreach(var c in cards.Where(c=>Definition(s,c).Rules.Has(Keyword.Setup)))PutSetupCardIntoPlay(s,c);
        Shuffle(s,Zone.EncounterDeck,random);
    }
    // Setup and boost entry bypass reveal and surge; the main scheme can replace other environments.
    internal void PutEnvironmentIntoPlay(GameState s,string id)
    {
        Script(s,s.MainScheme.CardId).BeforeEnvironmentEntered(this,s,s.MainScheme.CardId,id);
        Move(s,id,Zone.Environments);
        EntersPlay(s,id);
        Emit(s,"Environment",Definition(s,id).Name+" enters play.",id);
    }
    // "Put into play engaged with you": no When Revealed text, but entry keywords still apply.
    internal void PutMinionIntoPlay(GameState s,string id)
    {
        Script(s,id).BeforeEnteringPlay(this,s,id);
        if(UniqueClash(s,id,dealReplacement:false))return;
        BeginMinionEntry(s,id,false,false,false);
    }

    // Resolve engagement replacements before entry, including the choice of
    // player for entry triggers and Quickstrike. Ordinary interrupts follow.
    private void BeginMinionEntry(GameState s,string id,bool reveal,bool deferQuickstrike,bool cancelled)
    {
        if (Options(s,new InterruptWindow{Kind=WindowKind.MinionWouldEngage,SourceId=id,TargetId=id}).Count>0)
        {
            Prepend(s,new Effect(EffectKind.AfterWindow,id,id,Detail:nameof(WindowKind.MinionWouldEngage)),
                new(EffectKind.EnterMinion,id,Amount:cancelled?1:0,Detail:reveal?"reveal":"put",Optional:deferQuickstrike));
            return;
        }
        EnterMinion(s,id,reveal,deferQuickstrike,cancelled);
    }

    private void EnterMinion(GameState s,string id,bool reveal,bool deferQuickstrike,bool cancelled)
    {
        Move(s,id,Zone.Minions);
        var card=s.Cards[id];
        card.Damage=0;
        card.Status=new();
        if (reveal) card.Counters.Remove("dealt-reveal");
        else { card.Counters.Clear(); card.AttachedTo=null; }
        EntersPlay(s,id);
        if (!reveal) Emit(s,"Minion",Definition(s,id).Name+" enters play engaged with you.",id);
        MinionEnteredResponse(s,id);
        if (reveal)
        {
            if (!cancelled) Script(s,id).OnMinionEntered(this,s,id,deferQuickstrike);
            foreach (var watcher in ModifierSources(s).ToList()) Script(s,watcher).OnEncounterEntered(this,s,watcher,id);
        }
        if (!deferQuickstrike && HasKeyword(s,id,Keyword.Quickstrike) && EngagedPlayer(s,id).Form==Form.Hero)
            Prepend(s,[.. AsCharacterPlayerOf(s,s.Players.IndexOf(EngagedPlayer(s,id)),new Effect(EffectKind.Activate,id,id,Detail:"quickstrike"))]);
        Teamwork(s,id);
        MinionEngaging(s,id);
    }
    // Teamwork (TRAIT): after this minion enters play and engages a player, if another minion with that trait is in play, each
    // minion with the same teamwork keyword activates against the player it is engaged with. Like quickstrike, the activations
    // initiate before responses to the minion entering (FFG rulings 129, 147; rulebook p. 3).
    private void Teamwork(GameState s,string id)
    {
        string? Team(string minion) => Definition(s,minion).Rules.Get(Keyword.Teamwork)?.Detail ??
            s.Zones[Zone.SideSchemes].Select(c => Script(s,c).GrantedTeamwork(this,s,c,minion)).FirstOrDefault(t => t != null);
        if(!s.Zones[Zone.Minions].Contains(id)||Team(id) is not {} trait)return;
        if(!s.Zones[Zone.Minions].Any(m=>m!=id&&HasTrait(s,m,trait)))return;
        var team=s.Zones[Zone.Minions].Where(m=>Team(m)==trait).ToList();
        Emit(s,"Teamwork",$"Teamwork ({trait}): {string.Join(", ",team.Select(m=>TargetName(s,m)))} activate.",id);
        Prepend(s,[.. team.SelectMany(m=>AsCharacterPlayerOf(s,s.Players.IndexOf(EngagedPlayer(s,m)),new Effect(EffectKind.Activate,m,Detail:"normal")))]);
    }
    // "When you engage a minion" interrupts (Anticipation): offered as it engages, before its quickstrike attack and its
    // other abilities resolve.
    private void MinionEngaging(GameState s,string id)
    {
        if(Options(s,new InterruptWindow{Kind=WindowKind.MinionEngaging,SourceId=id,TargetId=id}).Count>0)
            Prepend(s,new Effect(EffectKind.AfterWindow,id,id,Detail:nameof(WindowKind.MinionEngaging)));
    }
    // Several minions put into play at once, each engaged with its player (Drang (III)): all engage first; then their
    // quickstrike attacks, then their responses (FFG ruling, Nov 2024: "after they've all engaged, resolve all Quickstrike
    // … abilities on those minions, then any Response abilities").
    internal void PutMinionsIntoPlay(GameState s,string source,List<(string Minion,int Player)> minions)
    {
        minions=minions.Where(x=>!AsPlayer(s,x.Player,()=>{Script(s,x.Minion).BeforeEnteringPlay(this,s,x.Minion);return UniqueClash(s,x.Minion,dealReplacement:false);})).ToList();
        foreach(var (m,p) in minions)AsPlayer(s,p,()=>
        {
            Move(s,m,Zone.Minions);s.Cards[m].Damage=0;s.Cards[m].Status=new();s.Cards[m].Counters.Clear();s.Cards[m].AttachedTo=null;
            EntersPlay(s,m);Emit(s,"Minion",Definition(s,m).Name+" enters play engaged with "+DisplayName(s,s.Player.IdentityId)+".",m);
        });
        // Each prepend goes in front: responses first in reverse order, then the quickstrike attacks ahead of them.
        foreach(var (m,p) in Enumerable.Reverse(minions))AsPlayerFor(s,p,source,()=>MinionEnteredResponse(s,m));
        foreach(var (m,p) in Enumerable.Reverse(minions))
            if(HasKeyword(s,m,Keyword.Quickstrike)&&s.Players[p].Form==Form.Hero)Prepend(s,[.. AsCharacterPlayerOf(s,p,new Effect(EffectKind.Activate,m,m,Detail:"quickstrike"))]);
        // Teamwork with the quickstrike attacks (FFG ruling 38, Nov 2024): each entering minion with teamwork checks.
        foreach(var (m,_) in Enumerable.Reverse(minions))Teamwork(s,m);
    }
    // Give the attacking enemy another boost card for this activation (Klaw).
    internal void GiveBoostCard(GameState s,Activation a)
    {
        if(!a.NoBoostCards&&TakeEncounter(s,Zone.Boost,BoostPile(s,a.EnemyId)) is {} boost)a.BoostIds.Add(boost);
    }
    // A revealed card whose "When Revealed" effects were cancelled, except a treachery's (effects-cancelled).
    internal const string WhenRevealedCancelled="internal:when-revealed-cancelled";
    // On an encounter card about to be revealed: the "when you would reveal" interrupts were asked.
    private const string RevealAsked="internal:reveal-asked:";
    internal void Surge(GameState s,string id){s.Cards[id].Counters["surge"]=1;Emit(s,"Surge",Definition(s,id).Name+" gains surge.",id);}
    internal string? RandomDiscard(GameState s)
    {
        if(s.Zones[Zone.Hand].Count==0)return null;
        var id=s.Zones[Zone.Hand][random.Next(s.Random,s.Zones[Zone.Hand].Count)];Move(s,id,Zone.PlayerDiscard);Emit(s,"RandomDiscard","Discarded "+Definition(s,id).Name+" at random.",id);return id;
    }
    // Change form through a card effect (does not use the once-per-turn form change). With
    // responses:false the caller opens the FormChanged window once its whole ability has resolved.
    internal void SetForm(GameState s,Form form,bool responses=true)
    {
        if(!CanChangeFormByEffect(s))return;
        var fromAlterEgo=s.Player.Form==Form.AlterEgo;
        Script(s,s.MainScheme.CardId).CharacterLeavingOrFlipping(this,s,s.Player.IdentityId);
        s.Player.Form=form;s.Cards[s.Player.IdentityId]=s.Cards[s.Player.IdentityId] with {DefinitionId=Identity(s).FaceFor(form)};
        Script(s,s.Player.IdentityId).FaceEntered(this,s,s.Player.IdentityId);
        Emit(s,"ChangeForm","Changed to "+form+".",s.Player.IdentityId);
        if(responses)OpenAfterWindow(s,WindowKind.FormChanged,s.Player.IdentityId,s.Player.IdentityId,form.ToString(),fromAlterEgo:fromAlterEgo);
    }
    // The faces the identity may change to: the other side, or for a three-sided identity (Ant-Man) either other face.
    public List<string> FormTargets(GameState s)=>Identity(s).Faces.Where(f=>f!=s.Cards[s.Player.IdentityId].DefinitionId).ToList();
    // Change to a face: the player's form follows it, and the after window's detail names the form (Hero for either hero
    // face), so "after you change to this form" responds through the new face's script.
    internal void ChangeFace(GameState s,string face,bool responses=true)
    {
        var fromAlterEgo=s.Player.Form==Form.AlterEgo;
        Script(s,s.MainScheme.CardId).CharacterLeavingOrFlipping(this,s,s.Player.IdentityId);
        s.Player.Form=face==Identity(s).AlterEgoFace?Form.AlterEgo:Form.Hero;
        s.Cards[s.Player.IdentityId]=s.Cards[s.Player.IdentityId] with {DefinitionId=face};
        Script(s,s.Player.IdentityId).FaceEntered(this,s,s.Player.IdentityId);
        Emit(s,"ChangeForm",Identity(s).SecondHeroFace is null?$"Changed to {s.Player.Form} form.":$"Changed to {FormLabel(face)}.",s.Player.IdentityId);
        if(responses)OpenAfterWindow(s,WindowKind.FormChanged,s.Player.IdentityId,s.Player.IdentityId,s.Player.Form.ToString(),fromAlterEgo:fromAlterEgo);
    }
    // Ant-Man's other hero form (Resize, Swarm Tactics): a card effect, not the turn's form change.
    // With responses:false the caller queues the FormChanged after window once its whole ability has resolved.
    internal bool ChangeToOtherHeroForm(GameState s,bool responses=true)
    {
        var current=s.Cards[s.Player.IdentityId].DefinitionId;
        if(s.Player.Form!=Form.Hero||!CanChangeFormByEffect(s)||Identity(s).HeroFaces.FirstOrDefault(f=>f!=current) is not {} other)return false;
        ChangeFace(s,other,responses);return true;
    }
    // A form's label: "Ant-Man (Giant)" for a hero face (a three-sided identity's share a name), else the face's name.
    public string? FormMode(string face) => Catalog.Definitions[face].Traits.FirstOrDefault(t=>t is "Giant" or "Tiny");
    public string FormLabel(string face)
    {
        var d=Catalog.Definitions[face];
        return d.Type=="hero"?$"{d.Name} ({FormMode(face)??"hero"})":d.Name;
    }
    // A card leaving play to its owner's hand: attachments are discarded and its state reset.
    internal void ReturnToHand(GameState s,string id)
    {
        if(s.Cards[id].Zone==Zone.Minions && ReplaceMinionDeparture(s,id))return;
        var leavingAlly=s.Cards[id].Zone==Zone.Allies;
        if(leavingAlly)Script(s,id).BeforeLeavingPlay(this,s,id);
        if(s.Phase!=Phase.GameOver&&CardRegistry.For(s.Cards[id].DefinitionId).LossMessageOnLeave is {} loss){EndGame(s,"Defeat",loss);return;}
        s.Cards[id].Counters["internal:leaving-play"]=1;
        DetachFromHost(s, id);
        s.LastingEffects.RemoveAll(l=>l.TargetId==id);
        Move(s,id,Zone.Hand);s.Cards[id].AttachedTo=null;s.Cards[id].Counters.Clear();s.Cards[id].Damage=0;s.Cards[id].Status=new();s.Cards[id].Ready=true;
        Emit(s,"ReturnCard","Returned "+Definition(s,id).Name+" to hand.",id);
        RefreshPlayerHitPoints(s);
        if(leavingAlly)QueueTriggers(s,CollectTriggers(s,new(EventKind.AllyLeftPlay,id)),prepend:true);
    }
    internal void AssignDamage(GameState s,string id,int left)
    {
        var targets=s.Zones[Zone.Allies].ToList();if(s.Player.Form==Form.Hero)targets.Insert(0,s.Player.IdentityId);
        if(left==0||targets.Count==0){Prepend(s,new Effect(EffectKind.ResolveAssigned,id));return;}
        Pause(s,id,$"{Definition(s,id).Name}: assign {left} remaining damage among heroes and allies.",targets.Select(t=>(t,TargetName(s,t),new List<Effect>{new(EffectKind.AssignDamage,id,t,left-1)})).ToList());
    }
    private void RepeatWhenRevealed(GameState s,string id)
    {
        var script=Script(s,id);
        switch(Definition(s,id).Type)
        {
            case "minion":script.OnMinionEntered(this,s,id,true);break;
            case "side_scheme":script.OnSideSchemeEntered(this,s,id);break;
            case "treachery":case "obligation":script.WhenRevealed(this,s,id);break;
        }
    }
    // Include eliminated identities here. A generic obligation has no designated player.
    private int ObligationRecipient(GameState s,string id)
    {
        var card=Definition(s,id);
        return card.Type=="obligation"
            ? s.Players.FindIndex(p=>Catalog.Identities[p.Identity??s.Setup.Identity].AtVersion(p.Version).Obligation==card.Id)
            : -1;
    }
    internal void RevealEffects(GameState s,string id,bool deferQuickstrike=false,bool incited=false)
    {
        var d=Definition(s,id);
        var recipient=ObligationRecipient(s,id);
        if(recipient>=0 && s.Players[recipient].Eliminated)
        {
            // RR Obligation: ignore its text and reveal a replacement. This is not surge.
            Move(s,id,Zone.Removed);
            Emit(s,"Removed",d.Name+" cannot be given to its player.",id);
            if(TakeEncounter(s,Zone.Resolving) is {} replacement)
                Prepend(s,new Effect(EffectKind.RevealCard,replacement));
            return;
        }
        // Its "When Revealed" effects cancelled (Pirouette and Punch): a treachery resolves nothing (effects-cancelled); any
        // other card still enters play, without its When Revealed text, Incite or surge (RR v1.8 Surge).
        var cancelled=s.Cards[id].Counters.ContainsKey(WhenRevealedCancelled);
        if(cancelled)incited=true;
        // Incite X is "When Revealed: place X threat on the main scheme" (RR Incite X), printed first,
        // so it resolves before the card's other text and even if that text fails (FFG ruling, Twisted Reality).
        if(!incited && KeywordValue(s,id,Keyword.Incite) is var incite && incite>0)
        {Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,incite),new Effect(EffectKind.WhenRevealed,id,Detail:"incited",Optional:deferQuickstrike));return;}
        // "When Revealed abilities that you reveal" (Media Coverage): only the revealing player's own attachment (Q3.4 a).
        var repeats=s.Zones[Zone.Attachments].Where(a=>s.Cards[a].AttachedTo==s.Player.IdentityId).Sum(a=>Script(s,a).ExtraWhenRevealed);
        for(var i=0;i<repeats;i++)Prepend(s,new Effect(EffectKind.RepeatReveal,id));
        // RR v1.8 Surge is a "When Revealed" ability, so Media Coverage repeats it too.
        if(repeats>0)s.Cards[id].Counters["internal:surge-repeats"]=repeats;
        if(d.Type=="obligation")s.Cards[id].Counters.Remove("dealt-reveal");
        if(d.Type=="environment") { PutEnvironmentIntoPlay(s,id); if(!cancelled)Script(s,id).OnEnvironmentRevealed(this,s,id); return; }
        if(d.Type=="attachment")
        {
            // A card in play reacting to an attachment's reveal (Nebula: the first Technique revealed each round surges).
            foreach(var watcher in s.Zones[Zone.Villain].ToList())Script(s,watcher).OnAttachmentRevealed(this,s,watcher,id);
            if(UniqueClash(s,id))return;
            // Attachments choose their own target (the villain unless the card says otherwise);
            // with no legal target the card gains surge and is discarded after it resolves.
            if(Script(s,id).RevealsOwnHost){if(!cancelled)Script(s,id).WhenRevealed(this,s,id);return;}
            var targets=AttachmentHosts(s,id);
            // Counterspell with no hero to attach to is discarded without surge (FFG ruling, Apr 2025).
            if(targets.Count==0){if(!Script(s,id).DiscardWithoutTarget)Surge(s,id);Emit(s,"Attach",d.Name+" has nothing to attach to.",id);return;}
            if(targets.Count>1){Pause(s,id,"Choose a minion to attach "+d.Name+" to.",targets.Select(t=>(t,TargetName(s,t),new List<Effect>{new(EffectKind.AttachEncounter,id,t)})).ToList());return;}
            var host=targets[0];
            Move(s,id,Zone.Attachments);s.Cards[id].AttachedTo=host;Script(s,id).InitializeInPlay(this,s,id);Emit(s,"Attach",d.Name+" attached to "+TargetName(s,host)+".",id);RefreshVillainHitPoints(s);return;
        }
        if(d.Type=="minion")
        {
            Script(s,id).BeforeEnteringPlay(this,s,id);
            if(UniqueClash(s,id))return;
            BeginMinionEntry(s,id,true,deferQuickstrike,cancelled);
            return;
        }
        if(d.Type=="side_scheme")
        {
            Move(s,id,Zone.SideSchemes);s.Cards[id].Counters["threat"]=SideSchemeStartingThreat(s,id);
            if(!cancelled)Script(s,id).OnSideSchemeEntered(this,s,id);
            foreach(var watcher in ModifierSources(s).ToList())Script(s,watcher).OnEncounterEntered(this,s,watcher,id);
            RefreshVillainHitPoints(s);
            return;
        }
        // An obligation is given to its hero's player ("Give to the T'Challa player"): it resolves as that player (M1.4).
        if(recipient>=0 && recipient!=s.CurrentPlayer)
            AsPlayerFor(s,recipient,id,()=>Script(s,id).WhenRevealed(this,s,id));
        else Script(s,id).WhenRevealed(this,s,id);
        Emit(s,"WhenRevealed","Resolved "+d.Name+".",id);
    }
}
