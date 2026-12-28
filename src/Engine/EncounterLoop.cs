using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    // Controlled scenario entry points for rules tests; never exposed over HTTP.
    public GameState RevealEncounter(GameState state,string id)
    {
        var s=Restore(Checkpoint(state));RequireQuiet(s);Require((s.Cards[id].OwnerId=="encounter"||s.Cards[id].Zone==Zone.EncounterDeck)&&s.Cards[id].Zone is Zone.EncounterDeck or Zone.EncounterDiscard or Zone.DealtEncounter or Zone.SetAside,"Card cannot be revealed from this zone");
        s.EncounterReveals.Clear();Prepend(s,new Effect(EffectKind.RevealCard,id));Drain(s);return s;
    }
    public GameState ActivateEnemy(GameState state,string id,bool attack,bool stunDamaged=false)
    {
        var s=Restore(Checkpoint(state));RequireQuiet(s);Require(EnemyTargets(s).Contains(id),"Enemy is not in play");
        Prepend(s,new Effect(EffectKind.Activate,id,Detail:attack?(stunDamaged?"stampede":"attack"):"scheme"));Drain(s);return s;
    }
    // An acceleration token on one of two main schemes (an expert campaign's heal in Tower Defense) adds to that one only.
    public const string SchemeAcceleration="internal:acceleration";
    internal static IEnumerable<string> PlayerIconSources(GameState s) =>
        AreaPlayers(s).SelectMany(p =>
        {
            var zones = s.ZonesOf(s.Players.IndexOf(p));
            return zones[Zone.Allies].Concat(zones[Zone.Upgrades]).Concat(zones[Zone.Supports]);
        }).Where(c => !TextBlanked(s,c));
    // Shadowcat: a side scheme chosen while she enters play loses each acceleration, amplify, crisis and hazard icon
    // until the end of the round (the marker is the round it was chosen).
    internal const string IconsSuppressed = "internal:icons-suppressed";
    internal static bool SuppressedIcons(GameState s,string id)=>s.Cards[id].Counters.GetValueOrDefault(IconsSuppressed)==s.Round;
    // "If this attack defeats that enemy, ready your hero" (Surprise Move): the interrupt marks the enemy it boosted;
    // the attack's resolution (DealDamage's AfterAttack) consumes the marker and readies the attacker on a defeat.
    internal const string SurpriseMarked = "internal:surprise-marked";
    public IEnumerable<string> CrisisSources(GameState s) => s.Zones[Zone.SideSchemes].Concat(s.Zones[Zone.Attachments])
        .Concat(PlayerIconSources(s)).Where(c => !SuppressedIcons(s,c) && Definition(s,c).Crisis > 0);
    public int Acceleration(GameState s)=>s.Counters.GetValueOrDefault("acceleration")+AccelerationSources(s).Sum(x=>x.Count);
    public IEnumerable<(string Id,int Count)> AccelerationSources(GameState s)=>
        s.Zones[Zone.SideSchemes].Concat(PlayerIconSources(s)).Select(id=>(id,SuppressedIcons(s,id)?0:Definition(s,id).Acceleration))
        .Concat(s.Zones[Zone.Environments].Concat(s.Zones[Zone.SideSchemes]).Concat(s.Zones[Zone.Minions])
            .Concat(AreaPlayers(s).Select(p => p.IdentityId))
            .Select(id=>(id,SuppressedIcons(s,id)?0:Script(s,id).AccelerationIcons(this,s,id)))).Where(x=>x.Item2>0);
    private bool DirectAllyAttacks(GameState s) =>
        Catalog.Packs.GetValueOrDefault(Definition(s,s.Villain.CardId).PackCode)?.DirectAllyAttacks == true;

    internal void Prepend(GameState s,params Effect[] effects)=>s.Queue.InsertRange(0,effects);
    internal void Notify(GameState s,string kind,string message,params string[] cards)
    {
        // A response offered while this step finishes (Quake after a minion schemes) pauses first;
        // the notice follows once that choice and its effects have resolved.
        if(s.Decision is not null||s.Window is not null){Prepend(s,new Effect(EffectKind.Acknowledge,s.MainScheme.CardId,Detail:"notice:"+kind+"\n"+message,Cards:cards.ToList()));return;}
        s.Acknowledgment=new(NextId(s),kind,message,cards.ToList());Emit(s,"Notice",message,cards.FirstOrDefault());
    }
    private void Acknowledge(GameState s,Command c)
    {
        Require(s.Acknowledgment is {} a&&a.Id==c.DecisionId,"Stale acknowledgment");s.Acknowledgment=null;
    }
    internal void EndGame(GameState s,string result,string message)
    {
        if (result=="Victory") Script(s,s.Villain.CardId).RecordVictory(this,s,s.Villain.CardId);
        s.Phase=Phase.GameOver;s.Result=result;s.BoundaryReason=message;s.Queue.Clear();s.Decision=null;s.Window=null;s.Payment=null;s.Acknowledgment=null;s.Activation=null;
        Emit(s,"GameOver",message);
    }
    private void StartVillainPhase(GameState s)
    {
        if(s.Mission is {} mission)mission.Discount=false;
        s.Phase=Phase.Villain;s.BoundaryReason=null;s.EncounterReveals.Clear();
        foreach(var player in s.Players)s.Cards[player.IdentityId].Counters.Remove("blank-until-villain-phase");
        // "When the villain phase begins" (Museum Ship, Nebula's Ship): before step one.
        QueueTriggers(s,CollectTriggers(s,new(EventKind.VillainPhaseBegan)),prepend:false);
        // Step one for each game area with players in it (M1.5), as its first player.
        var areas=PlayerOrder(s).GroupBy(p=>p.Area).Select(g=>s.Players.IndexOf(g.First())).ToList();
        foreach(var first in areas)
        {
            if(areas.Count>1)s.Queue.Add(AsPerspective(first,s.Villain.CardId));
            AsPlayer(s,first,()=>{
                foreach(var main in MainSchemes(s).ToList())
                    s.Queue.Add(new(EffectKind.AddThreat,main.CardId,main.CardId,Value(s,main.CardId,Stat.EscalationThreat)*(Definition(s,main.CardId).EscalationFixed?1:PlayerCount(s))+(Gliderless(s,main)?0:Acceleration(s))+s.Cards[main.CardId].Counters.GetValueOrDefault(SchemeAcceleration),Detail:"phase-start"));
                // "After resolving step one of the villain phase" on the main scheme or a side scheme (Bombardment).
                foreach(var scheme in s.Zones[Zone.MainScheme].Concat(s.Zones[Zone.SideSchemes]).Concat(s.Zones[Zone.Villain]).Where(id=>Script(s,id).UsesVillainPhaseStepOne))s.Queue.Add(new(EffectKind.VillainPhaseStepOneEnded,scheme));
            });
            if(areas.Count>1)s.Queue.Add(EndPerspective(s.Villain.CardId));
        }
        // The villain holding the active counter when step 2 begins activates (R7), against each player in player order,
        // then that player's minions activate (RR Villain Phase step 2; local multiplayer: observed on the live server).
        foreach(var player in PlayerOrder(s).ToList())
        {
            if(s.Players.Count>1)s.Queue.Add(new(EffectKind.SetPlayer,s.Villain.CardId,Amount:s.Players.IndexOf(player)));
            s.Queue.Add(new(EffectKind.Activate,s.Villain.CardId,Detail:"active-villain"));
            s.Queue.Add(new(EffectKind.ActivateMinions,s.Villain.CardId,Cards:[]));
        }
        s.Queue.Add(new(EffectKind.DealEncounters,s.Villain.CardId));
        s.Queue.Add(new(EffectKind.RevealNext,s.Villain.CardId));
        s.Queue.Add(new(EffectKind.RoundEnd,s.Villain.CardId));
        // Local pacing (P06, kept deliberately: decision D036), not a live-game step.
        Notify(s,"VillainPhase","Villain phase: place threat, activate enemies, then reveal encounter cards.");
    }
    // The active villain's encounter deck unless a pile is named; each deck reshuffles its own discard.
    internal bool EnsureEncounterDeck(GameState s)=>EnsureEncounterDeck(s,s.Villain.Pile);
    private bool EnsureEncounterDeck(GameState s,string? pile)
    {
        if(EncounterPile(s,Zone.EncounterDeck,pile).Any())return true;
        var discard=EncounterPile(s,Zone.EncounterDiscard,pile).ToArray();
        if(discard.Length==0)return false;
        foreach(var id in discard)Move(s,id,Zone.EncounterDeck);
        ShufflePile(s,pile);PlaceAccelerationToken(s);
        Script(s,s.MainScheme.CardId).EncounterDeckReset(this,s);
        Emit(s,"EncounterDeckReset","Reshuffled the encounter discard; added an acceleration token.");return true;
    }
    // An acceleration token placed next to (or on) the main scheme, unless its card sends tokens elsewhere (Q3.3 E9).
    internal void PlaceAccelerationToken(GameState s,int count=1)
    {
        var key=Script(s,s.MainScheme.CardId).AccelerationCounter(this,s,s.MainScheme.CardId)??"acceleration";
        s.Counters[key]=s.Counters.GetValueOrDefault(key)+count;
        if(key=="acceleration")Script(s,s.MainScheme.CardId).AccelerationTokensPlaced(this,s,s.MainScheme.CardId,count);
    }
    internal string? TakeEncounter(GameState s,Zone destination)=>TakeEncounter(s,destination,s.Villain.Pile);
    internal string? TakeEncounter(GameState s,Zone destination,string? pile)
    {
        if(!EnsureEncounterDeck(s,pile))return null;
        var id=EncounterPile(s,Zone.EncounterDeck,pile).First();Move(s,id,destination);
        // A player card shuffled into the encounter deck (In-Betweener) is discarded to its owner's discard pile.
        if(destination==Zone.EncounterDiscard&&s.Cards[id].OwnerId!="encounter"){s.Cards[id].Pile=null;Move(s,id,Zone.PlayerDiscard);}
        if(destination==Zone.EncounterDiscard && s.Cards[id].Zone==Zone.EncounterDiscard)
            foreach(var scheme in s.Zones[Zone.SideSchemes].ToArray())
                Script(s,scheme).EncounterDiscardedFromDeck(this,s,scheme,id);
        EnsureEncounterDeck(s,pile);
        if (destination == Zone.DealtEncounter) EncounterDealt(s,id,s.Player);
        return id;
    }
    internal void DealEncounter(GameState s,string id,PlayerState? recipient=null)
    {
        recipient??=s.Player;
        if(!OfferDealReplacement(s,recipient,id)) DealSelected(s,id,recipient);
    }
    private void DealSelected(GameState s,string id,PlayerState recipient)
    {
        if(s.Cards[id].Zone==Zone.Captured) s.Cards[id].AttachedTo=null;
        Move(s,id,Zone.DealtEncounter);
        EncounterDealt(s,id,recipient);
    }
    private void EncounterDealt(GameState s,string id,PlayerState recipient)
    {
        s.Cards[id].AssignedTo=recipient.Id;
        QueueTriggers(s,CollectTriggers(s,new(EventKind.EncounterDealt,id,recipient.IdentityId)),prepend:true);
    }
    internal void DealEncounter(GameState s)
    {
        if(!OfferDealReplacement(s,s.Player,null)) DealFromDeck(s);
    }
    private bool OfferDealReplacement(GameState s,PlayerState recipient,string? selected)
    {
        var guards=AllTriggerSources(s).Where(c=>Script(s,c).CanReplaceDeal(s,c)).ToList();
        if(guards.Count==0)return false;
        // Draw/discard loops continue immediately. Reserve a selected player-deck card
        // so the next iteration cannot select the same card again.
        if(selected!=null && s.Cards[selected].Zone==Zone.PlayerDeck) Move(s,selected,Zone.Resolving);
        Prepend(s,new Effect(EffectKind.DealEncounters,recipient.IdentityId,recipient.Id,Detail:"replace",Cards:guards)
            {SelectedEncounter=selected});
        return true;
    }
    private void DealFromDeck(GameState s)
    {
        if(TakeEncounter(s,Zone.DealtEncounter) is null)s.Counters["encounter-cards-owed"]=s.Counters.GetValueOrDefault("encounter-cards-owed")+1;
    }
    private void SettleEncounterDebt(GameState s)
    {
        while(s.Counters.GetValueOrDefault("encounter-cards-owed")>0&&EnsureEncounterDeck(s))
        { s.Counters["encounter-cards-owed"]--;TakeEncounter(s,Zone.DealtEncounter); }
    }
    // The "would activate" window was offered for this activation, which now continues.
    internal const string ActivatingOffered="internal:activating-offered";
    private void StartActivation(GameState s,Effect e)
    {
        if (e.Detail=="active-villain" && Script(s,s.Villain.CardId).ReplacePhaseActivation(this,s,s.Villain.CardId)) return;
        if(e.Detail=="active-villain")e=e with {SourceId=s.Villain.CardId,Detail="normal"};
        // "When a villain would activate, if no villain is in play, resolve Ambush!; continue that activation" (The Sinister
        // Six's main schemes): a villain enters and activates instead.
        if(!VillainsInPlay(s).Any()&&s.Villains.Any(v=>v.CardId==e.SourceId)){if(Script(s,s.MainScheme.CardId).VillainWouldActivate(this,s,s.MainScheme.CardId) is {} entered)e=e with {SourceId=entered};else return;}
        // A villain held at 0 hit points (Proxima Midnight: "cannot be defeated while Corvus Glaive has any hit points
        // remaining") is still in play: it still activates.
        if(!EnemyTargets(s).Contains(e.SourceId)&&VillainOf(s,e.SourceId) is not {Health:0})return;
        if (s.LastingEffects.Any(l=>l.Kind==LastingKind.Ability && l.TargetId==e.SourceId && l.CardType=="cannot-activate")) return;
        if(AreaPlayers(s).SelectMany(p=>s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades]).Any(u=>s.Cards[u].AttachedTo==e.SourceId && Script(s,u).BlocksActivation(s,u,e.SourceId)))return;
        // "When the attached enemy would activate, discard this instead" (Frozen Solid): a forced interrupt, so it
        // replaces the activation before the "would activate" window is offered (RR: forced interrupts first).
        var wouldActivate=CollectTriggers(s,new(EventKind.EnemyWouldActivate,e.SourceId));
        if(ResolveReplacement(wouldActivate))return;
        QueueTriggers(s,wouldActivate.Where(t=>t.Type!=AbilityType.ForcedInterrupt).ToList(),prepend:true);
        // "When an enemy would activate" interrupts (Web Binding: cancel that activation), before anything of the activation.
        if(!s.Cards[e.SourceId].Counters.Remove(ActivatingOffered))
        {
            var activating=new InterruptWindow{Kind=WindowKind.EnemyActivating,SourceId=e.SourceId,TargetId=s.Player.IdentityId,After=[e]};
            if(Options(s,activating).Count>0){s.Cards[e.SourceId].Counters[ActivatingOffered]=1;activating.Id=NextId(s);s.Window=activating;return;}
        }
        // A scheme transition can put a Quickstrike minion into play during the current
        // activation. Suspend that activation until the nested one finishes (RR Quickstrike).
        if(s.Activation is {} suspended)
        {Prepend(s,new Effect(EffectKind.RestoreActivation,suspended.EnemyId,Suspended:suspended));s.Activation=null;}
        // "attack-noboost": an attack dealt no boost cards at all (Hydra Jet-Trooper's boost).
        // "attack-overkill": a card makes the enemy attack, and that attack gains overkill (Total Annihilation, Calvin Zabo).
        var attack=e.Detail is "attack" or "stampede" or "quickstrike" or "attack-noboost" or "attack-self" or "attack-overkill"||(e.Detail=="normal"&&s.Player.Form==Form.Hero);
        if (attack && Script(s,e.SourceId).SchemesInsteadOfAttacking(s,e.SourceId)) attack = false;
        var status=EnemyStatus(s,e.SourceId);
        if(attack&&status.Stunned>0){status.Stunned--;Emit(s,"Status","Stunned replaced the attack.",e.SourceId);if(IsVillain(s,e.SourceId))Notify(s,"ActivationPrevented",TargetName(s,e.SourceId)+" is stunned. Attack skipped.");return;}
        if(!attack&&status.Confused>0){status.Confused--;Emit(s,"Status","Confused replaced the scheme.",e.SourceId);return;}
        if (attack && Script(s,s.MainScheme.CardId).ForcedAttackTargets(this,s,s.MainScheme.CardId,e.SourceId) is {Count:>0} forced &&
            (e.Cards is not {Count:>0} || !forced.Contains(e.Cards[0])))
        {
            s.Cards[e.SourceId].Counters[ActivatingOffered]=1;
            if (forced.Count==1) Prepend(s,[..AsCharacterPlayer(s,forced[0],e with {Cards=forced})]);
            else Pause(s,e.SourceId,"Choose the ally attacked instead.",forced.Select(c=>
                (c,TargetName(s,c),AsCharacterPlayer(s,c,e with {Cards=[c]}))).ToList());
            return;
        }
        if (attack && e.Cards is not {Count: > 0})
        {
            if (Script(s,s.MainScheme.CardId).ForcedAttackTarget(this,s,s.MainScheme.CardId,e.SourceId) is {} ally)
            {
                s.Cards[e.SourceId].Counters[ActivatingOffered] = 1;
                Prepend(s,[..AsCharacterPlayer(s,ally,e with {Cards=[ally]})]);
                return;
            }
            var interceptors = s.Zones[Zone.Allies].Where(c => Script(s,c).InterceptsDirectAttacks).ToList();
            if (interceptors.Count > 1)
            {
                s.Cards[e.SourceId].Counters[ActivatingOffered] = 1;
                Pause(s, e.SourceId, "Choose the ally attacked instead.", interceptors.Select(c =>
                    (c, TargetName(s,c), new List<Effect> { e with {Cards = [c]} })).ToList());
                return;
            }
            if (interceptors.Count == 1) e = e with { Cards = interceptors };
        }
        // A card-directed attack can target an ally even when that ally does not defend.
        var atAlly=attack&&e.Cards is {Count:>0}&&e.Cards[0]!=s.Player.IdentityId;
        string? replacement = null;
        if (attack && !atAlly && s.Zones[Zone.Upgrades].FirstOrDefault(c =>
            Script(s,c).RedirectAttackToScheme(this,s,c)) is { } redirect)
        {
            if (status.Confused > 0)
            {
                status.Confused--;
                Emit(s,"Status","Confused replaced the new scheme activation.",e.SourceId);
                return;
            }
            attack = false;
            replacement = redirect;
            e = e with {Detail="scheme",Amount=0};
        }
        // MC50 p. 4 differs from the later RRG controller ruling.
        var triggers=CollectTriggers(s,new(attack?EventKind.AttackInitiated:EventKind.SchemeInitiated,e.SourceId,AtAlly:atAlly && DirectAllyAttacks(s)));
        if(ResolveReplacement(triggers)){if(IsVillain(s,e.SourceId))Notify(s,"ActivationPrevented",TargetName(s,e.SourceId)+"'s attack was prevented.");return;}
        var villain=IsVillain(s,e.SourceId);
        var a=new Activation{Id=NextId(s),EnemyId=e.SourceId,EncounterCardId=e.TargetId,Attack=attack,OnlyTargetDefends=e.Detail=="attack-self",TargetId=s.Player.IdentityId,
            Amount=Value(s,e.SourceId,attack?Stat.Attack:Stat.Scheme)+e.Amount,SkipBaseBoost=e.Optional||e.Detail=="attack-noboost",NoBoostCards=e.Detail=="attack-noboost",StunDamaged=e.Detail=="stampede"};
        a.SchemeReplacement = replacement;
        if(atAlly){a.TargetId=e.Cards![0];a.AttackedAllyId=a.TargetId;a.AtAlly=true;}
        if(attack)a.Amount=Math.Max(0,a.Amount-s.LastingEffects.Where(l=>l.Kind==LastingKind.Ability && l.CardType=="attack-reduction" && l.TargetId==s.Player.IdentityId && (villain || EngagedPlayer(s,e.SourceId)==s.Player)).Sum(l=>l.Amount));
        if(attack)a.Overkill=HasKeyword(s,e.SourceId,Keyword.Overkill)||e.Detail=="attack-overkill";
        // A treachery that makes the enemy attack stays in Resolving until its reveal finishes, after the attack, so a deck
        // reset its boost card causes does not shuffle it back (RR v1.8 FAQ, Assault; Q3.3 E10).
        s.Activation=a;
        if(a.EncounterCardId is {} cause&&s.Cards.ContainsKey(cause))Script(s,cause).OnActivationStarted(this,s,cause,a);
        Prepend(s,new Effect(attack?EffectKind.SelectDefender:EffectKind.RevealBoost,e.SourceId));
        Script(s,a.EnemyId).Activating(this,s,a.EnemyId,a);
        // The causing card's later sentences run once the attack's initiation interrupts have
        // resolved, before the attack itself (FFG ruling 147: Weapon Master and Crossbones' Machine Gun).
        if(attack&&a.EncounterCardId is {} initiated&&Script(s,initiated).ResolvesAfterAttackInitiation)
            Prepend(s,new Effect(EffectKind.Chosen,initiated,Detail:"attack-initiated"));
        Emit(s,"Activation",TargetName(s,e.SourceId)+(attack?" attacks.":" schemes."),e.SourceId);
        // Cards in play and, for interrupt events (Gamora's First Hit), in hand.
        if(attack&&(AllTriggerSources(s).Any(id=>Script(s,id).UsesAttackInitiationWindow)||s.Players.Where(p=>!p.Eliminated).Any(p=>AsPlayer(s,s.Players.IndexOf(p),()=>PlayFromHandCandidates(s).Any(id=>Script(s,id).UsesAttackInitiationWindow)))))
        {
            Prepend(s,new Effect(EffectKind.OfferAttackInitiation,e.SourceId,Offers:triggers.Where(t=>t.Offer is not null).Select(t=>new TriggerOffer(t.SourceId,t.Offer!.Value.Prompt,t.Offer.Value.Value,t.Offer.Value.Label,t.Effects??[])).ToList()),new Effect(EffectKind.CancelDefeatedAttack,e.SourceId));
            QueueTriggers(s,triggers.Where(t=>t.Offer is null).ToList(),prepend:true);
        }
        else QueueTriggers(s,triggers,prepend:true);
    }
    // RR Defense: the attacked player's hero or a ready ally; in local multiplayer (M1.3) another player's ready hero or
    // ally may defend instead. The original ally remains the target if the defender leaves play.
    public List<string> Defenders(GameState s)
    {
        bool Available(string id) => s.Cards[id].Ready &&
            (s.Activation is not {} a || !s.Zones[Zone.SideSchemes].Concat(s.Zones[Zone.Attachments]).Any(c => Script(s,c).BlocksAllyDefense(this,s,c,id,a.EnemyId))) && (AllyTax(s) is not {} tax || CanAfford(s,tax,1)) && (!Script(s,id).CannotDefend || TextBlanked(s,id));
        var others=OtherPlayers(s).Select(p=>AsPlayer(s,p,()=>(Hero:s.Player.Form==Form.Hero&&s.Cards[s.Player.IdentityId].Ready&&!IdentityCannotDefend(s)?s.Player.IdentityId:null,Allies:s.Zones[Zone.Allies].Where(Available).ToList()))).ToList();
        if(s.Activation is {} tracked&&s.Zones[Zone.Attachments].Any(c=>s.Cards[c].AttachedTo==tracked.EnemyId&&Script(s,c).PreventsDefenseOf(this,s,c)))return ["none"];
        // After a defense ability only that hero may add a basic defense.
        // Passing preserves the ability's defender and does not apply DEF.
        if (s.Activation is { DefenderSelected: false, DefenderId: {} hero } active)
            return hero == s.Player.IdentityId && s.Player.Form == Form.Hero && s.Cards[hero].Ready &&
                !IdentityCannotDefend(s) && Script(s,active.EnemyId).CanDefendAgainst(this,s,active.EnemyId,hero)
                ? [hero, "none"] : ["none"];
        var own=s.Zones[Zone.Allies].Where(Available).ToList();
        var ids=own.Concat(others.SelectMany(o=>o.Allies)).ToList();
        // "Must defend with an ally they control, if able" (Melter, Ramming Speed): the attacked player's own allies; with
        // none, any defender as usual (Q3.4 a).
        if(own.Count>0&&s.Activation is {OnlyTargetDefends:false} attack&&(Script(s,attack.EnemyId).MustDefendWithAlly(attack)||s.Zones[Zone.Attachments].Any(c=>s.Cards[c].AttachedTo==attack.EnemyId&&Script(s,c).MustDefendWithAlly(attack))))return own;
        if(s.Player.Form==Form.Hero&&s.Cards[s.Player.IdentityId].Ready&&!IdentityCannotDefend(s)){if(IsVillain(s,s.Activation?.EnemyId)||s.Activation?.EncounterCardId is not null)ids.Insert(0,s.Player.IdentityId);else ids.Add(s.Player.IdentityId);}
        ids.AddRange(others.Select(o=>o.Hero).OfType<string>());
        if(s.Activation is {OnlyTargetDefends:true})ids.RemoveAll(c=>c!=s.Player.IdentityId);
        if (s.Activation is { } activation) ids.RemoveAll(c=>!Script(s,activation.EnemyId).CanDefendAgainst(this,s,activation.EnemyId,c));
        ids.Add("none");return ids;
    }
    // The player controlling a card (its controller, else its owner: Make the Call, the campaign's Cosmo and Odin), when it
    // is not the player acting now (Q3.4 a).
    private static int? OtherController(GameState s,string id)=>s.Cards.TryGetValue(id,out var card)&&PlayerIndex(s,card.ControllerId??card.OwnerId) is {} p&&p!=s.CurrentPlayer?p:null;
    private void SelectDefender(GameState s,Command c)
    {
        var a=s.Activation??throw new RuleViolation("No attack");
        if(c.TargetId=="confirm")
        {
            Require(c.DecisionId==a.Id&&a.Attack&&a.DefenderSelected&&s.Acknowledgment?.Kind=="BoostReveal","Stale defense confirmation");
            s.Acknowledgment=null;return;
        }
        Require(a.Attack&&a.AwaitingDefender&&!a.DefenderSelected&&s.Decision is null&&s.Acknowledgment is null&&s.Window is null&&c.DecisionId==a.Id,"Stale defender decision");
        Require(c.TargetId is not null&&Defenders(s).Contains(c.TargetId),"Defender unavailable");
        a.DefenderSelected=true;a.AwaitingDefender=false;
        if(c.TargetId!="none"&&OtherController(s,c.TargetId!) is {} defending){a.Home=s.CurrentPlayer;s.CurrentPlayer=defending;}
        if(c.TargetId!="none")
        {
            if(!s.LastingEffects.Any(l=>l.Kind==LastingKind.Ability && l.CardType=="defend-ready" && l.TargetId==c.TargetId))
                Exhaust(s,c.TargetId!);
            a.DefenderId=c.TargetId;a.TargetId=c.TargetId!;
            if(c.TargetId==s.Player.IdentityId)a.Defense=Value(s,c.TargetId,Stat.Defense);
        }
        Prepend(s,new Effect(EffectKind.RevealBoost,a.EnemyId));
        if(a.DefenderId is { } taxedAlly && s.Cards[taxedAlly].Zone==Zone.Allies && AllyTax(s) is { } tax)
            Prepend(s,new Effect(EffectKind.Chosen,tax,taxedAlly,Detail:"defend"));
        if(a.DefenderId==s.Player.IdentityId)OpenAfterWindow(s,WindowKind.HeroDefending,a.EnemyId,s.Player.IdentityId);
        // "When [this ally] defends" interrupts (Spider-UK), as it is declared the defender.
        else if(a.DefenderId is {} ally)QueueTriggers(s,CollectTriggers(s,new(EventKind.CharacterDefending,a.EnemyId,ally)),prepend:true);
    }
    internal void ResolveBoostAbility(GameState s, string id, Activation a)
    {
        // RR Attacks Against Allies. A defender from another seat takes damage, but
        // "you" on a boost still refers to the attacked ally's controller.
        if (a.AtAlly && a.Home is {} player) AsPlayerFor(s, player, id, () => Script(s,id).OnBoostRevealed(this,s,id,a));
        else Script(s,id).OnBoostRevealed(this,s,id,a);
    }

    private void RevealBoost(GameState s)
    {
        // Boost cards are turned faceup one at a time when one of them can be interrupted
        // (Preemptive Strike on a villain attack; Attacrobatics and Target Acquired on any villain activation).
        var dealt=s.Activation!;
        bool Interruptible(string id)=>Options(s,RevealedBoostWindow(s,dealt,id)).Count>0;
        // The attack probe keeps the original one-icon test (Preemptive Strike), as before C5.6.
        var attackProbe=dealt.Attack&&Options(s,new InterruptWindow{Kind=WindowKind.BoostRevealed,SourceId=dealt.EnemyId,TargetId=dealt.EnemyId,Amount=1,Detail="attack"}).Count>0;
        if(IsVillain(s,dealt.EnemyId)&&(attackProbe||dealt.BoostIds.Any(id=>Script(s,id).BoostRevealsCard))
            ||(dealt.Attack||IsVillain(s,dealt.EnemyId))&&dealt.BoostIds.Any(Interruptible)
            ||dealt.Attack&&dealt.BoostIds.Any(id=>Options(s,TurningWindow(s,id)).Count>0)){RefreshActivationAttack(s);Prepend(s,new Effect(EffectKind.BoostCard,dealt.EnemyId));return;}
        var a=s.Activation!;RefreshActivationAttack(s);var queuedBefore=s.Queue.Count;
        // Index loop: a boost ability may give the villain another boost card (Titania's Fury).
        for(var i=0;i<a.BoostIds.Count;i++)
        {
            var id=a.BoostIds[i];
            // A prior boost can deal more boosts. If one reveals a card, finish earlier queued
            // effects first and resolve the remaining boosts one at a time from this index.
            if(Script(s,id).BoostRevealsCard)
            { s.Queue.Insert(s.Queue.Count-queuedBefore,new Effect(EffectKind.BoostCard,a.EnemyId,Amount:i)); return; }
            var d=Definition(s,id);var icons=a.IgnoreBoostEffects?0:CountedBoostIcons(s,id)+AmplifyIcons(s)+a.ExtraBoostIcons;a.Amount+=icons;
            if(!a.IgnoreBoostEffects)ResolveBoostAbility(s,id,a);
            if(s.Phase==Phase.GameOver)return;
            if(s.Cards[id].Zone==Zone.Boost&&s.Cards.ContainsKey(a.EnemyId))Script(s,a.EnemyId).AfterBoostResolved(this,s,a.EnemyId,id,a);
            Emit(s,"Boost",$"{d.Name}: {icons} boost icon(s)"+(d.BoostStar?" and a boost ability.":"."),id);
        }
        // Boost abilities resolve before the activation's damage: effects they queued sit at the front,
        // so ResolveActivation goes right after them. This assumes boost abilities prepend (every
        // current one does); one that appended would need its effects moved ahead explicitly.
        s.Queue.Insert(s.Queue.Count-queuedBefore,new Effect(EffectKind.ResolveActivation,a.EnemyId));
        if(a.BoostIds.Count>0&&a.Attack)Notify(s,"BoostReveal",$"{TargetName(s,a.EnemyId)} {(a.Attack?"attack":"scheme")}: {a.Amount} before defense.",a.BoostIds.ToArray());
    }
    private void RefreshActivationAttack(GameState s)
    {
        if(s.Activation is not {Attack:true} a)return;
        var bonus=Script(s,a.EnemyId).ActivationAttackBonus(this,s,a.EnemyId)
            +s.Zones[Zone.Attachments].Where(c=>s.Cards[c].AttachedTo==a.EnemyId).Sum(c=>Script(s,c).AttachedAttackBonus(this,s,c,a));
        a.Amount+=bonus-a.DynamicAttackBonus;a.DynamicAttackBonus=bonus;
    }
    private void ResolveActivation(GameState s)
    {
        RefreshActivationAttack(s);
        var a=s.Activation!;
        // RR Defense: an ally defeated by a boost leaves the attack undefended (against the attacked player).
        if(a.Attack && a.TargetId!=s.Player.IdentityId && !s.Zones[Zone.Allies].Contains(a.TargetId))
        {if(a.Home is {} home){s.CurrentPlayer=home;a.Home=null;}a.TargetId=a.AttackedAllyId is {} original && s.Zones[Zone.Allies].Contains(original) ? original : s.Player.IdentityId;a.DefenderId=null;a.Defense=0;}
        if(!a.Attack && a.EncounterCardId is {} cause && Script(s,cause).BeforeSchemeResolution(this,s,cause,a)) return;
        if(!a.Attack&&a.EncounterCardId is {} encounter&&s.Cards[encounter].Zone==Zone.Resolving)Discard(s,encounter);
        if(a.Attack)foreach(var id in a.BoostIds.Where(id=>s.Cards[id].Zone==Zone.Boost).ToArray())DiscardBoost(s,id);
        // Discarding a boost can lower the attacked hero's hit points to 0: that player is eliminated and the attack ends.
        if(s.Activation!=a||s.Phase==Phase.GameOver)return;
        Prepend(s,new Effect(EffectKind.FinishActivation,a.EnemyId));
        s.Window=new(){Id=NextId(s),Kind=a.Attack?WindowKind.AttackDamage:WindowKind.VillainScheme,SourceId=a.EnemyId,TargetId=a.Attack?a.TargetId:SchemeActivationTarget(s,a.EnemyId),Amount=Math.Max(0,a.Amount-a.Defense)};
        // "When an enemy resolves an undefended attack against you, deal that damage to [this ally]" (Robert Kelly).
        if(a.Attack&&a.DefenderId is null&&!a.AtAlly&&a.TargetId==s.Player.IdentityId&&s.Window.Amount>0
            &&s.Zones[Zone.Allies].FirstOrDefault(c=>Controls(s,c)&&Script(s,c).TakesUndefendedAttacks(this,s,c)) is {} taker)
        {s.Window.TargetId=taker;Emit(s,"ForcedInterrupt",$"{TargetName(s,taker)} takes the damage of the undefended attack.",taker,taker,s.Window.Amount);}
        if(a.Attack&&s.Window.Amount>0)Dealt(a,s.Window.TargetId,s.Window.Amount);
        // Damage dealt triggers boost effects even when prevention reduces damage taken to zero.
        if(a.Attack&&a.PreventAll)s.Window.Amount=0;
        RefreshWindow(s);
    }
    private static void Dealt(Activation a,string target,int amount){a.AmountDealt+=amount;if(!(a.DealtTo??=[]).Contains(target))a.DealtTo.Add(target);}
    // A player card used as a boost card (a Cosmic Entity event shuffled in) goes to the encounter discard pile (RR v1.8 FAQ,
    // In-Betweener; Q3.3 E11, which the Rules Reference decides over the earlier rulings).
    private void DiscardBoost(GameState s,string id){if(s.Cards[id].OwnerId=="encounter")Discard(s,id);else LeavePlay(s,id,false,Zone.EncounterDiscard);}
    private void FinishActivation(GameState s,bool prevented=false)
    {
        foreach(var id in s.Activation!.ChargeIds.Where(id=>s.Zones[Zone.Attachments].Contains(id)).ToArray())Discard(s,id);
        var a=s.Activation;if(!a.Attack)foreach(var id in a.BoostIds.Where(id=>s.Cards[id].Zone==Zone.Boost).ToArray())DiscardBoost(s,id);var message=TargetName(s,a.EnemyId)+(a.Attack?" attack resolved.":" scheme resolved.");
        if(a.EncounterCardId is {} encounter&&!a.Attack)
            for(var i=0;i<s.Queue.Count;i++)if(s.Queue[i].Kind==EffectKind.FinishReveal&&s.Queue[i].SourceId==encounter)s.Queue[i]=s.Queue[i] with {Detail="scheme",Cards=a.BoostIds.ToList()};
        if (a.Attack && HasKeyword(s,a.EnemyId,Keyword.Ranged)) a.Ranged=true;
        s.Activation=null;
        // "After this attack" effects run once everything the activation triggered has resolved.
        if(a.Then.Count>0)Prepend(s,a.Then.ToArray());
        // Another player defended: what the attack triggered resolves as the defender's player, then play returns.
        if(a.Home is {} attacked)Prepend(s,SetPerspective(attacked,a.EnemyId));
        if(!a.Attack)
        {
            if(a.EncounterCardId is {} cause)Script(s,cause).AfterActivation(this,s,cause,a,asBoost:false);
            if(!a.IgnoreBoostEffects)foreach(var id in a.BoostIds)Script(s,id).AfterActivation(this,s,id,a,asBoost:true);
            QueueTriggers(s,CollectTriggers(s,new(EventKind.EnemySchemed,a.EnemyId,s.MainScheme.CardId,a.ThreatPlaced)),prepend:true);
        }
        if(a.Attack&&a.StunDealt)
            foreach(var hit in (a.DealtTo??[]).Where(c=>GameEngine.CharacterPlayer(s,c)>=0))
            {GameEngine.CharacterStatus(s,hit).Stunned=1;Emit(s,"Status",TargetName(s,hit)+" is stunned.",a.EnemyId,hit);}
        if(a.Attack)
        {
            // "If this attack deals damage" on the treachery that caused it (Klaw's Vengeance) and on
            // boost abilities (Sonic Boom), then abilities of cards in play (Sonic Converter, Tiger Shark).
            if(a.EncounterCardId is {} cause)Script(s,cause).AfterActivation(this,s,cause,a,asBoost:false);
            if(!a.IgnoreBoostEffects)foreach(var id in a.BoostIds)Script(s,id).AfterActivation(this,s,id,a,asBoost:true);
            // Each prepend runs before the previous one. Resolution order: Retaliate, forced
            // responses to the attack (Ultron I), then optional hero-defense responses (Counter-Punch).
            if(a.ReadyIfUndamaged&&!a.Damaged.Contains(s.Player.IdentityId)&&!s.Cards[s.Player.IdentityId].Ready)
            {Ready(s,s.Player.IdentityId);Emit(s,"Ready","Desperate Defense readied "+TargetName(s,s.Player.IdentityId)+".",s.Player.IdentityId);}
            if(a.StunIfUndamaged&&!a.Damaged.Contains(s.Player.IdentityId)&&EnemyTargets(s).Contains(a.EnemyId))
            {EnemyStatus(s,a.EnemyId).Stunned=1;Emit(s,"Status","Never Back Down: "+TargetName(s,a.EnemyId)+" is stunned.",a.EnemyId);}
            if(a.DefenderId==s.Player.IdentityId && s.Player.Form==Form.Hero)
                QueueTriggers(s,CollectTriggers(s,new(EventKind.BasicPowerUsed,s.Player.IdentityId)),prepend:false);
            // "After [hero] uses a basic power" (Ghost Kick): after the defense, once its damage is dealt (FFG ruling, Oct 2022).
            if(a.DefenderId==s.Player.IdentityId && s.Player.Form==Form.Hero)
                Prepend(s,new Effect(EffectKind.AfterWindow,s.Player.IdentityId,a.EnemyId,Detail:nameof(WindowKind.BasicPowerUsed)+"|defense"));
            if(a.DefenderId==s.Player.IdentityId && s.Player.Form==Form.Hero)
            {
                // Detail "undamaged": the attack dealt the hero no damage (tough counts; Unflappable ruling).
                if (!a.Damaged.Contains(s.Player.IdentityId) && a.UndamagedResponses is {} effects) Prepend(s,[..effects]);
                Prepend(s,new Effect(EffectKind.AfterWindow,a.EnemyId,s.Player.IdentityId,Amount:1+a.DefenseBonus,Detail:nameof(WindowKind.HeroDefended)+(a.Damaged.Contains(s.Player.IdentityId)?"":"|undamaged")));
                QueueTriggers(s,CollectTriggers(s,new(EventKind.HeroDefended,a.EnemyId,s.Player.IdentityId,a.Damaged.Contains(s.Player.IdentityId)?1:0)),prepend:true);
            }
            if(s.Player.Form==Form.Hero)
                // The characters the attack damaged (Shake it Off) as the window's detail.
                Prepend(s,new Effect(EffectKind.AfterWindow,a.EnemyId,s.Player.IdentityId,a.IdentityDamageDealt??(a.TargetId==s.Player.IdentityId?a.DamageDealt:0),Detail:nameof(WindowKind.EnemyAttackResolved)+"|"+string.Join(",",a.Damaged)));
            if(a.ThwartIfUndamaged is {} response && !a.Damaged.Contains(s.Player.IdentityId))
                Prepend(s,new Effect(EffectKind.Target,response,Amount:2,Detail:"scheme"));
            Count(s,a.DefenderId is null?"attacksUndefended":"attacksDefended");
            // The result screen's Stats tab credits each defence to the player whose character defended (I9).
            if(a.DefenderId is {} defender&&s.Cards.TryGetValue(defender,out var defending))Count(s,"attacksDefended:"+defending.OwnerId);
            QueueTriggers(s,CollectTriggers(s,new(EventKind.EnemyAttacked,a.EnemyId,a.Damaged.FirstOrDefault()??a.TargetId,a.DamageDealt,AtAlly:a.AtAlly && DirectAllyAttacks(s),Undefended:a.DefenderId is null,Dealt:a.AmountDealt,Defender:a.DefenderId)),prepend:true);
            // Retaliate belongs to the character actually attacked, even on an undefended attack.
            var target=a.TargetId;var alive=target==s.Player.IdentityId?s.Player.Health>0:s.Zones[Zone.Allies].Contains(target);
            // A ranged attack ignores retaliate (RR Ranged).
            if(alive && !Ranged(s,a) && EnemyTargets(s).Contains(a.EnemyId) && (KeywordValue(s,target,Keyword.Retaliate)+(target==s.Player.IdentityId?a.RetaliateBonus:0)) is var retaliate && retaliate>0)
                Prepend(s,new Effect(EffectKind.Damage,target,a.EnemyId,retaliate,Detail:"damage"));
        }
        // Delayed effects of this activation (Hydra Jet-Trooper's boost) run before its retaliate and
        // responses (FFG ruling 109), so they are prepended last.
        // The attacking enemy's own "if your identity takes damage from that attack" (Sandman's Sand Blast), before its retaliate
        // and the responses to the attack.
        if(a.Attack&&s.Cards.ContainsKey(a.EnemyId))Script(s,a.EnemyId).AfterAttacking(this,s,a.EnemyId,a);
        if(s.Phase==Phase.GameOver)return;
        if(a.Delayed is {Count:>0})Prepend(s,a.Delayed.ToArray());
        if(a.EncounterCardId is null&&!prevented)Notify(s,!IsVillain(s,a.EnemyId)?"MinionComplete":!a.Attack?"SchemeComplete":"ActivationComplete",message,!a.Attack?a.BoostIds.ToArray():[]);
    }
    private bool PiercingBlocked(GameState s,string target)=>s.Zones[Zone.Attachments].Any(c=>Script(s,c).PreventsPiercing(s,c,target));
    public bool Piercing(GameState s,Activation a)=>(a.Piercing||HasKeyword(s,a.EnemyId,Keyword.Piercing))&&!PiercingBlocked(s,a.TargetId);
    internal bool Ranged(GameState s,Activation a)=>a.Ranged||HasKeyword(s,a.EnemyId,Keyword.Ranged);
    private void AttackDamage(GameState s,InterruptWindow w)
    {
        var a=s.Activation;
        // RR Activation: an activating minion that left play (an interrupt defeated it) ends its activation; its damage is not dealt.
        if(a is not null&&!IsVillain(s,a.EnemyId)&&s.Cards.TryGetValue(a.EnemyId,out var attacker)&&Definition(s,a.EnemyId).Type=="minion"&&attacker.Zone!=Zone.Minions)return;
        if(a?.RedirectDamageTo is {} recipient && w.TargetId==s.Player.IdentityId && EnemyTargets(s).Contains(recipient))
        {
            if(w.Amount>0)Prepend(s,new Effect(EffectKind.Damage,a.EnemyId,recipient,w.Amount));
            return;
        }
        // An attack that deals indirect damage (Starshark): its damage, after defense, is dealt as indirect damage to the
        // attacked player in step four; only the defender (or the identity, undefended) counts as attacked (RR Indirect
        // Damage; FFG ruling 193).
        if(a is not null&&w.Amount>0&&w.TargetId==a.TargetId&&(Script(s,a.EnemyId).AttackDealsIndirect(this,s,a.EnemyId)
            ||s.Zones[Zone.SideSchemes].Any(c=>Script(s,c).AttackDealsIndirect(this,s,c))
            ||s.Zones[Zone.Attachments].Any(c=>s.Cards[c].AttachedTo==a.EnemyId&&Script(s,c).AttackDealsIndirect(this,s,c))))
        {a.DamageDealt+=w.Amount;a.Indirect=true;Prepend(s,new Effect(EffectKind.IndirectDamage,a.EnemyId,Amount:w.Amount));return;}
        // An attack divided as evenly as possible among the attacked player's characters (Bombshell): the identity first, then
        // the allies in play order, take the remainder.
        if(a is not null&&w.Amount>0&&w.TargetId==a.TargetId&&Script(s,a.EnemyId).DividesAttackAmongCharacters)
        {
            var characters=s.Zones[Zone.Allies].Where(c=>Controls(s,c)).Prepend(s.Player.IdentityId).ToList();
            a.DamageDealt+=w.Amount;a.Indirect=true;
            Prepend(s,[.. characters.Select((c,i)=>new Effect(EffectKind.DamageFriendly,a.EnemyId,c,w.Amount/characters.Count+(i<w.Amount%characters.Count?1:0))).Where(x=>x.Amount>0)]);
            Emit(s,"Damage",$"{TargetName(s,a.EnemyId)} divides {w.Amount} damage among your characters.",a.EnemyId);return;
        }
        // Piercing: before the attack deals damage to the attacked character, discard its tough status cards;
        // an attack dealing no damage discards none. Overkill reaching the identity is not an attack against it
        // (RR Piercing, Overkill), so that identity's tough card still absorbs it.
        if(a is not null&&w.Amount>0&&w.TargetId==a.TargetId&&Piercing(s,a))
        {
            var status=w.TargetId==s.Player.IdentityId?s.Player.Status:s.Cards[w.TargetId].Status;
            if(status.Tough>0){DiscardTough(s,w.TargetId,status.Tough);Emit(s,"Status","Piercing discarded "+TargetName(s,w.TargetId)+"'s tough status card.",a.EnemyId,w.TargetId);}
        }
        // "When [the enemy]'s attack would deal any amount of damage to an identity, … prevent" an amount, with a cost of its own
        // (the Ringing Bell Tower's chime counters): before tough, overkill reaching the identity too (FFG ruling 162).
        if(a is not null&&w.Amount>0&&w.TargetId==s.Player.IdentityId)
            foreach(var m in ModifierSources(s).ToList())
                if(w.Amount>0&&Script(s,m).PreventEnemyAttackDamage(this,s,m,a.EnemyId,w.Amount) is var stopped and >0)
                {w.Amount-=Math.Min(stopped,w.Amount);Emit(s,"Prevent",$"{Definition(s,m).Name} prevents {stopped} damage to {TargetName(s,w.TargetId)}.",m,w.TargetId,stopped);}
        var tough=w.TargetId==s.Player.IdentityId?s.Player.Status.Tough:s.Cards[w.TargetId].Status.Tough;
        // "Reduce the damage [this character] takes from each attack" (Wide Stance): a constant, so before a tough status card,
        // which is kept when no damage is left (RR v1.8 FAQ, General Questions; replaces FFG ruling 83, Q3.3 P21).
        if(a is not null&&w.Amount>0&&w.TargetId==a.TargetId&&ModifierSources(s).Sum(m=>Script(s,m).FriendlyAttackDamageReduction(this,s,m,w.TargetId)) is var reduced and >0)
        {w.Amount=Math.Max(0,w.Amount-reduced);Emit(s,"Reduce",$"{TargetName(s,w.TargetId)} takes {reduced} less damage from the attack.",a.EnemyId,w.TargetId,reduced);}
        // "When [this enemy]'s attack would deal any amount of damage to a character, increase that amount" (Controller).
        if(a is not null&&tough==0&&w.Amount>0&&Script(s,a.EnemyId).AttackDamageIncrease(this,s,a.EnemyId,w.TargetId) is var more and >0)
        {w.Amount+=more;Emit(s,"Increase",$"{TargetName(s,a.EnemyId)}'s attack deals {more} more damage to {TargetName(s,w.TargetId)}.",a.EnemyId,w.TargetId,more);}
        // A forced interrupt on taking attack damage only sees damage left after constants and Tough.
        if(tough==0&&w.Amount>0)
            foreach(var u in AreaPlayers(s).SelectMany(p=>s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades]).ToArray())
                if(s.Cards[u].AttachedTo==w.TargetId && Script(s,u).ReplacesAttackDamage(this,s,u,w.TargetId,w.Amount)){w.Amount=0;break;}
        if (a?.IdentityDamageLimit is {} limit && w.TargetId == s.Player.IdentityId)
            w.Amount = Math.Min(w.Amount, Math.Max(0, limit - a.IdentityDamageDealt.GetValueOrDefault()));
        var health=w.TargetId==s.Player.IdentityId?s.Player.Health:HitPoints(s,w.TargetId)-s.Cards[w.TargetId].Damage;
        if (a is {Overkill:true} && w.TargetId != s.Player.IdentityId && tough == 0 && w.Amount > 0)
            health -= ModifierSources(s).Sum(m => Script(s,m).FriendlyDamageIncrease(this,s,m,w.TargetId));
        var overflow=a is {Overkill:true}&&w.TargetId!=s.Player.IdentityId&&tough==0?Math.Max(0,w.Amount-health):0;
        DamageCharacter(s,w.TargetId,w.Amount,resolved:true,attackDamage:true);
        if(s.Phase==Phase.GameOver)return;
        if(a is not null&&tough==0&&w.Amount>health)
            foreach(var attached in s.Zones[Zone.Attachments].Where(c=>s.Cards[c].AttachedTo==a.EnemyId).ToArray())Script(s,attached).ExcessDamage(this,s,attached,a,w.Amount-health);
        if(a is not null&&w.Amount>0&&tough==0){a.DamageDealt+=w.Amount;if(!a.Damaged.Contains(w.TargetId))a.Damaged.Add(w.TargetId);}
        if(a is not null&&w.TargetId==s.Player.IdentityId&&w.Amount>0&&tough==0)a.IdentityDamageDealt=a.IdentityDamageDealt.GetValueOrDefault()+w.Amount;
        if(a is {StunDamaged:true}&&w.Amount>0&&tough==0&&(w.TargetId==s.Player.IdentityId||s.Zones[Zone.Allies].Contains(w.TargetId)))
        {if(w.TargetId==s.Player.IdentityId)s.Player.Status.Stunned=1;else s.Cards[w.TargetId].Status.Stunned=1;}
        if(overflow>0)
        {
            // Overkill is attack damage, so Backflip can prevent the identity portion.
            Dealt(a!,s.Player.IdentityId,overflow);
            if(s.Window is not null)Prepend(s,new Effect(EffectKind.BeginWindow,w.SourceId,s.Player.IdentityId,overflow,Detail:nameof(WindowKind.AttackDamage)));
            else {s.Window=new(){Id=NextId(s),Kind=WindowKind.AttackDamage,SourceId=w.SourceId,TargetId=s.Player.IdentityId,Amount=overflow};RefreshWindow(s);}
        }
    }
    // The current villain stage reached zero hit points: the next stage of this difficulty
    // enters play with full hit points, keeping attachments, statuses and counters; defeating
    // the final stage wins the game.
    private void AdvanceVillain(GameState s)=>AdvanceVillain(s,s.Villain);
    internal void AdvanceVillain(GameState s,EnemyState villain,string? source=null,bool attack=false,bool fromScheme=false)
    {
        var stages=VillainStages(s,villain);var current=Definition(s,villain.CardId);
        if(!fromScheme&&Script(s,villain.CardId).ReplacesVillainDefeat(this,s,villain.CardId))return;
        if(villain.Stage>=stages.Count){DefeatVillain(s,villain);return;}
        if(Script(s,villain.CardId).DefersVillainAdvance(this,s,villain.CardId))return;
        var old=villain.CardId;
        // RR Villain Defeat: this stage is defeated. Forced interrupts resolve before it leaves play (Death-Glow is set
        // aside); the other abilities after the next stage is revealed.
        List<Trigger> defeat=fromScheme?[]:CollectTriggers(s,new(EventKind.VillainStageDefeated,source,old,Attack:attack));
        QueueTriggers(s,defeat.Where(t=>t.Type==AbilityType.ForcedInterrupt).ToList(),prepend:true);
        var next=s.Zones[Zone.SetAside].First(id=>s.Cards[id].DefinitionId==stages[villain.Stage]);
        s.Cards[next]=s.Cards[next] with {DefinitionId=Script(s,old).NextStageFace(this,s,current.Id,s.Cards[next].DefinitionId)};
        Script(s,s.MainScheme.CardId).CharacterLeavingOrFlipping(this,s,old);
        var keep=Script(s,old).KeepsStateOnStageChange;
        if(!keep)
        {
            DetachFromHost(s, old);
            villain.Status=new();s.Cards[old].Counters.Clear();s.LastingEffects.RemoveAll(l=>l.TargetId==old);
        }
        Move(s,old,Zone.Removed);Move(s,next,Zone.Villain);villain.CardId=next;villain.Stage++;villain.MaxHealth=villain.Health=VillainHitPoints(s,next);
        EntersPlay(s,next);
        if(s.Activation?.EnemyId==old)
        {
            var activation=s.Activation;activation.EnemyId=next;
            activation.Amount+=activation.Attack?Definition(s,next).Attack-current.Attack:Definition(s,next).Scheme-current.Scheme;
        }
        foreach(var counter in s.Cards[old].Counters)s.Cards[next].Counters[counter.Key]=counter.Value;
        s.Cards[old].Counters.Clear();
        // Only live attachments can follow a stage. Boost and captured links
        // belong to the ongoing activation or scenario and retain their host.
        foreach(var card in s.Cards.Values.Where(c=>c.AttachedTo==old))
        {
            if (card.Zone is Zone.PlayerDiscard or Zone.EncounterDiscard or Zone.Removed or Zone.VictoryDisplay)
                card.AttachedTo=null;
            else if (!keep && card.Zone is (Zone.Upgrades or Zone.Attachments) && CanLeavePlay(s,card.Id))
                card.AttachedTo=null;
            else card.AttachedTo=next;
        }
        for(var i=0;i<s.Queue.Count;i++)
        {
            var effect=s.Queue[i];
            if(effect.Resume is {Kind:WindowKind.BasicPower or WindowKind.AllyAttacking or WindowKind.AbilityAttack} power && power.TargetId==old)power.TargetId=next;
            // An already-triggered card ability still resolves using its original script.
            // For example, Retaliate can defeat Ultron I before his queued Drone choice.
            s.Queue[i]=effect with {SourceId=effect.SourceId==old&&!IsCardContinuation(effect.Kind)?next:effect.SourceId,TargetId=effect.TargetId==old?next:effect.TargetId};
        }
        Prepend(s,new Effect(EffectKind.StageSetup,next));
        QueueTriggers(s,defeat.Where(t=>t.Type!=AbilityType.ForcedInterrupt).ToList(),prepend:true);
        var d=Definition(s,next);
        Emit(s,"VillainStage",$"{d.Name} {d.Stage} enters play with {villain.Health} health."+(keep?" Attachments and statuses remain.":""),next);
    }
    // The main scheme reached its threat limit: the next stage replaces it, or the players lose.
    private void CompleteMainSchemeStage(GameState s)
    {
        if(s.Queue.Any(e=>e.Kind==EffectKind.CompleteScheme&&e.SourceId==s.MainScheme.CardId))return;
        if(Script(s,s.MainScheme.CardId).TakesOverCompletion(this,s,s.MainScheme.CardId)){Script(s,s.MainScheme.CardId).MainSchemeCompleted(this,s,s.MainScheme.CardId);return;}
        Prepend(s,new Effect(EffectKind.CompleteScheme,s.MainScheme.CardId));
        Script(s,s.MainScheme.CardId).MainSchemeCompleted(this,s,s.MainScheme.CardId);
    }
    // Target threat of the main scheme: printed per player, changed by cards attached to it.
    // A main scheme stage's starting threat: per player unless printed without the per-player icon (base_threat_fixed).
    internal static int StartingThreat(GameState s,CardDefinition d)=>d.BaseThreat*(d.BaseThreatFixed?1:PlayerCount(s));
    public int MainSchemeLimit(GameState s)=>MainSchemeLimit(s,s.MainScheme);
    internal void AdvanceMainSchemeStage(GameState s)
    {
        var old=Definition(s,s.MainScheme.CardId);
        if(s.Zones[Zone.MainSchemeDeck].Count==0){EndGame(s,"Defeat",$"{old.Name} reached {MainSchemeLimit(s)} threat. {OpponentName(s)} wins.");return;}
        // RR Main Scheme: cards attached to the completed stage are discarded.
        DetachFromHost(s, s.MainScheme.CardId);
        var next=s.Zones[Zone.MainSchemeDeck][0];Move(s,s.MainScheme.CardId,Zone.Removed);Move(s,next,Zone.MainScheme);s.MainScheme.CardId=next;
        var d=Definition(s,next);s.MainScheme.Limit=d.TargetThreat*PlayerCount(s);s.MainScheme.Threat=StartingThreat(s,d);
        Emit(s,"MainSchemeStage",$"{d.Name} {d.Stage} is the new main scheme.",next);
        RevealMainSchemeStage(s,setup:false);
    }
    // A main scheme stage is revealed: during setup, stage 1's A-side "Setup" ability; later, the
    // A side's "When Revealed". Then the B side's "When Revealed" (Rules Reference Appendix II).
    private void RevealMainSchemeStage(GameState s,bool setup)
    {
        var id=s.MainScheme.CardId;var b=s.Cards[id].DefinitionId;
        if(b.EndsWith('b')&&Catalog.Definitions.ContainsKey(b[..^1]+"a"))
        {
            var a=CardRegistry.For(b[..^1]+"a");
            if(setup)a.SchemeSetup(this,s,id);else a.MainSchemeRevealed(this,s,id);
        }
        // A stage played on its A side, its B side another card type (Venom Goblin's Manhattans): its own Setup.
        else if(setup&&!b.EndsWith('b'))CardRegistry.For(b).SchemeSetup(this,s,id);
        CardRegistry.For(b).MainSchemeRevealed(this,s,id);
    }
    // The villain's hit points: printed (per player), plus modifiers from cards in play.
    internal int VillainHitPoints(GameState s,string id)=>Script(s,id).InfiniteHitPoints?InfiniteHitPoints:HitPoints(s,Definition(s,id))+ModifierSources(s).Sum(source=>Script(s,source).ModifyStat(this,s,source,id,Stat.HitPoints));
    // RR Hit Points: infinite hit points (∞), the client's sentinel (VillainStateDto.MaxHealth == int.MaxValue).
    public const int InfiniteHitPoints=int.MaxValue;
    // After a hit-point modifier enters or leaves play. Damage stays, so losing hit points can
    // defeat the villain (The "Immortal" Klaw).
    internal void RefreshVillainHitPoints(GameState s)
    {
        foreach(var villain in VillainsInPlay(s).ToArray())
        {
            if(villain.Defeated||s.Phase==Phase.GameOver)continue;
            var max=VillainHitPoints(s,villain.CardId);if(max==villain.MaxHealth||villain.Health==0)continue;
            var damage=villain.MaxHealth-villain.Health;villain.MaxHealth=max;villain.Health=Math.Max(0,max-damage);
            Emit(s,"HitPoints",$"{TargetName(s,villain.CardId)} now has {max} hit points. {villain.Health} health remaining.",villain.CardId);
            if(villain.Health==0)AdvanceVillain(s,villain);
        }
    }
    private void EndRound(GameState s)
    {
        QueueTriggers(s,CollectTriggers(s,new(EventKind.RoundEnded)),prepend:false);
        if(s.Phase==Phase.GameOver)return;
        // The villain phase ends with the round: its end-of-phase effects expire too.
        s.LastingEffects.RemoveAll(l=>l.Until==Expiry.EndOfRound);PassFirstPlayer(s);
        s.PrioritySeat=PlayerOrder(s).Select(p=>(int?)s.Players.IndexOf(p))
            .FirstOrDefault(i=>s.ZonesOf(i!.Value)[Zone.Upgrades].Any(u=>Script(s,u).TakesFirstTurn));
        s.CurrentPlayer=s.PrioritySeat??s.FirstPlayer;s.Round++;s.Turn++;StartRoundLimits(s);StartTurnLimits(s);EndTurnEffects(s);EndPhaseEffects(s);s.Phase=Phase.Player;s.BoundaryReason=null;
        Emit(s,"Round","A new player turn begins.");
        QueueTriggers(s,CollectTriggers(s,new(EventKind.PlayerPhaseBegan)),prepend:false);QueueTriggers(s,CollectTriggers(s,new(EventKind.PlayerTurnBegan)),prepend:false);
    }
}
