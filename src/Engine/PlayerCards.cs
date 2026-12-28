using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    private IEnumerable<string> InPlay(GameState s)=>s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]).Concat(s.Zones[Zone.Attachments]);
    // byAlly: an ally attacks, so restrictions on your identity's attacks (Fear of Kang) do not apply.
    public List<string> EnemyTargets(GameState s,bool attack=false,bool byAlly=false,bool ignoreGuard=false)
    {
        var ids=s.Zones[Zone.Minions].ToList();
        // RR Guard: while a Guard minion is engaged with you, you cannot attack any villain; another player's Guard minion
        // does not stop you (Q3.3 E16).
        if(!attack || ignoreGuard || !byAlly&&IdentityIgnores(s,"guard") || !ids.Any(id=>HasKeyword(s,id,Keyword.Guard)&&EngagedWithYou(s,id))) ids.InsertRange(0,VillainsInPlay(s).Where(v=>v.Health>0||Script(s,v.CardId).CountsAsHavingHitPoints(s,v.CardId)).OrderBy(v=>v.Order).Select(v=>v.CardId));
        if(attack)ids.AddRange(s.Zones[Zone.Attachments].Where(a=>Script(s,a).AttackableAttachment));
        if(attack)ids.RemoveAll(target=>ModifierSources(s).Concat(LastingAbilitySources(s)).Any(source=>Script(s,source).PreventsAttack(this,s,source,target)||(byAlly?Script(s,source).PreventsAllyAttack(this,s,source,target):Script(s,source).PreventsIdentityAttack(this,s,source,target))));
        return ids;
    }
    // Printed keywords, plus keywords a card has gained (stored as a counter of that name, e.g. "surge").
    public bool HasKeyword(GameState s,string id,Keyword keyword)=>!KeywordLost(s,id,keyword)&&(PrintedRules(s,id).Has(keyword)||s.Cards[id].Counters.GetValueOrDefault(keyword.ToString().ToLowerInvariant())>0||GrantedKeyword(s,id,keyword)>0);
    // A keyword a card in play takes away (Physical Strain).
    private bool KeywordLost(GameState s,string id,Keyword keyword) =>
        ModifierSources(s).Any(m => Script(s,m).RemovesKeyword(this,s,m,id,keyword)) ||
        s.Players.Count > 1 && OtherPlayers(s).Any(i => s.ZonesOf(i)[Zone.Identity].Any(m =>
            Script(s,m).RemovesKeyword(this,s,m,id,keyword)));
    // A keyword's value (retaliate X): printed, plus what cards in play grant (Solid-Sound Body).
    public int KeywordValue(GameState s,string id,Keyword keyword)=>(PrintedRules(s,id).Get(keyword)?.Value??0)+GrantedKeyword(s,id,keyword);
    // Printed keywords, none while the card's text box is blank (Tech Theft).
    private PrintedRules PrintedRules(GameState s,string id)=>TextBlanked(s,id)?Engine.PrintedRules.None:Definition(s,id).Rules;
    // Cards in play grant keywords; so does a lasting ability whose source has left play ("she gains retaliate 1 until the end
    // of the phase": Pulsar Shield).
    private int GrantedKeyword(GameState s,string id,Keyword keyword)=>
        s.Cards[id].Zone is Zone.Identity or Zone.Allies && !Controls(s,id)
            ? OfCharacter(s,id,()=>Grants(s,id,keyword)) : Grants(s,id,keyword);
    private int Grants(GameState s,string id,Keyword keyword)=>ModifierSources(s).Sum(source=>Script(s,source).GrantedKeyword(this,s,source,id,keyword))
        +s.LastingEffects.Where(l=>l.Kind==LastingKind.Ability&&l.TargetId==id&&s.Cards.ContainsKey(l.SourceId)&&!InPlayZone(s.Cards[l.SourceId].Zone)).Sum(l=>Script(s,l.SourceId).GrantedKeyword(this,s,l.SourceId,id,keyword));
    // Events whose ability is a Hero Action/Interrupt, and cards printed "Hero form only.", need hero form to play.
    private static bool HeroFormOnly(CardDefinition d)=>d.Rules.HeroFormOnly||d.Type=="event"&&d.Text.StartsWith("<b>Hero ",StringComparison.Ordinal);
    // Interrupt events are played only in their matching timing window.
    private static bool InterruptEvent(CardDefinition d)=>d.Type=="event"&&(d.Text.StartsWith("<b>Interrupt</b>",StringComparison.Ordinal)||d.Text.StartsWith("<b>Hero Interrupt</b>",StringComparison.Ordinal)
        ||d.Text.StartsWith("<b>Response</b>",StringComparison.Ordinal)||d.Text.StartsWith("<b>Hero Response</b>",StringComparison.Ordinal));
    // Events whose ability is an Alter-Ego Action need alter-ego form to play.
    private static bool AlterEgoFormOnly(CardDefinition d)=>d.Type=="event"&&d.Text.StartsWith("<b>Alter-Ego ",StringComparison.Ordinal);
    // Schemes threat can be removed from. With a source that thwarts (the identity, an ally, or a
    // "(thwart)" ability), schemes whose attachments forbid thwarting are left out (Held Hostage).
    public List<string> SchemeTargets(GameState s,string? source=null,bool ignoreThwart=false,bool ignoreCrisis=false)
    {
        var thwarting=!ignoreThwart&&source is not null&&Thwarts(s,source);
        // The identity, or a card of the player's other than an ally (its events and upgrades), thwarting as the identity.
        var byIdentity=source is not null&&s.Cards.ContainsKey(source)&&(source==s.Player.IdentityId||Definition(s,source).Type!="ally"&&s.Cards[source].OwnerId==s.Player.Id);
        var ids=s.Zones[Zone.SideSchemes].Where(id=>s.Cards[id].Counters.GetValueOrDefault("threat")>0&&!Script(s,id).ThreatRemovalBlocked(this,s,id)
            &&(source is null || Script(s,id).AllowsThreatRemovalFrom(this,s,source))
            &&!(thwarting&&(ThwartBlocked(s,id)||Script(s,id).BlocksAllyThwarting&&s.Zones[Zone.Allies].Contains(source!)))
            // A side scheme stopping threat removal from the others (Brute Force Barricade).
            &&!s.Zones[Zone.SideSchemes].Any(o=>o!=id&&Script(s,o).BlocksOtherSchemesThreatRemoval(this,s,o,id))
            // "The engaged player cannot thwart side schemes" (Life-Size Decoy), as patrol does for the main scheme.
            &&!(thwarting&&s.Zones[Zone.Minions].Any(m=>EngagedPlayer(s,m)==s.Player&&Script(s,m).BlocksSideSchemeThwarts))
            // An additional cost to thwart it that cannot be paid now (Giant Monster Attack).
            &&!(thwarting&&!Script(s,id).ThwartCostPayable(this,s,id))).ToList();
        // Either main scheme (Tower Defense): crisis and patrol apply to both. Venom Goblin's: only to the glider's.
        foreach(var main in MainSchemes(s).Reverse())
            if(main.Threat>0 && !s.Zones[Zone.SideSchemes].Any(o=>Script(s,o).BlocksOtherSchemesThreatRemoval(this,s,o,main.CardId)) && !Script(s,main.CardId).ThreatRemovalBlocked(this,s,main.CardId) && !(thwarting&&!Gliderless(s,main)&&Patrolled(s)&&!(byIdentity&&IdentityIgnores(s,"patrol"))&&!(s.Cards.ContainsKey(source!)&&(Script(s,source!).IgnoresPatrol||Script(s,source!).BypassSchemeProtection(s,source!)))) && (source is not null&&s.Cards.ContainsKey(source)&&(Script(s,source).IgnoresCrisis||Script(s,source).BypassSchemeProtection(s,source)||s.Cards[source].Counters.ContainsKey(IgnoreCrisis)||byIdentity&&IdentityIgnores(s,"crisis")) || ignoreCrisis || Gliderless(s,main) || !CrisisSources(s).Any())) ids.Insert(0,main.CardId);
        if (source != null && s.Cards.ContainsKey(source)) ids.RemoveAll(target=>!Script(s,source).CanThwartTarget(this,s,source,target));
        return ids;
    }
    // The schemes your hero's basic thwart may target: only the most-threatened ones under a restriction (Retinal Display).
    internal List<string> BasicThwartTargets(GameState s)
    {
        var targets=SchemeTargets(s,s.Player.IdentityId);
        if(targets.Count==0||!ModifierSources(s).Any(m=>Script(s,m).LimitsBasicThwartToMostThreat(this,s,m)))return targets;
        int Threat(string c)=>MainSchemeOf(s,c) is {} m?m.Threat:s.Cards[c].Counters.GetValueOrDefault("threat");
        var most=targets.Max(Threat);return targets.Where(c=>Threat(c)==most).ToList();
    }
    // A card that ignores crisis icons this time (Crisis Averted paid with [mental]).
    internal const string IgnoreCrisis="ignore-crisis";
    internal bool IdentityIgnores(GameState s,string what)=>ModifierSources(s).Any(m=>Script(s,m).IdentityIgnores(this,s,m,what));
    private bool Thwarts(GameState s,string source)=>source==s.Player.IdentityId||Definition(s,source).Type=="ally"||Definition(s,source).Text.Contains("(thwart)",StringComparison.Ordinal);
    // RR Patrol: while a patrol minion is engaged with you, you cannot use cards you control to thwart the main scheme.
    public bool Patrolled(GameState s)=>s.Zones[Zone.Minions].Any(m=>EngagedPlayer(s,m)==s.Player&&HasKeyword(s,m,Keyword.Patrol));
    private bool ThwartBlocked(GameState s,string scheme)=>Script(s,scheme).BlocksThwarting||s.Zones[Zone.Attachments].Any(a=>s.Cards[a].AttachedTo==scheme&&Script(s,a).BlocksThwarting);
    public List<string> HealTargets(GameState s)
    {
        var ids=s.Zones[Zone.Allies].Concat(s.Zones[Zone.Minions]).Where(id=>s.Cards[id].Damage>0).ToList();
        if(!s.Player.Eliminated&&s.Player.Health<s.Player.MaxHealth) ids.Insert(0,s.Player.IdentityId);
        foreach(var player in AreaPlayers(s).Where(p=>p!=s.Player))
        {
            if(player.Health<player.MaxHealth) ids.Add(player.IdentityId);
            ids.AddRange(s.ZonesOf(s.Players.IndexOf(player))[Zone.Allies].Where(id=>s.Cards[id].Damage>0));
        }
        ids.AddRange(VillainsInPlay(s).Where(v=>v.Health<v.MaxHealth&&v.Health>0).OrderBy(v=>v.Order).Select(v=>v.CardId));
        // "[He] cannot be healed by player card effects" (Protect the Senator).
        ids.RemoveAll(id=>ModifierSources(s).Any(m=>Script(s,m).BlocksHealing(this,s,m,id)));
        return ids;
    }
    // Cards playable from outside the hand: the discard pile (Lockjaw), cards held by a card that
    // lets them be played as if in hand (Hawkeye's Quiver), and set-aside cards your identity lets you
    // play (Valkyrie's Death-Glow). The client shows them as phantom hand cards.
    public IEnumerable<string> DiscardPlayCards(GameState s)=>s.Zones[Zone.PlayerDiscard].Where(id=>Script(s,id).PlayFromDiscard)
        .Concat(s.Zones[Zone.Captured].Where(id=>PlayableAttached(s,id))).Concat(s.Zones[Zone.SetAside].Where(id=>PlayableSetAside(s,id)));
    // A set-aside card of yours your identity lets you play as if it were in your hand (Valkyrie's Death-Glow).
    internal bool PlayableSetAside(GameState s,string id)=>s.Cards[id].Zone==Zone.SetAside&&s.Cards[id].OwnerId==s.Player.Id&&Script(s,s.Player.IdentityId).PlaysSetAsideCard(this,s,s.Player.IdentityId,id);
    public bool ShowsBoostField(GameState s,string id)=>s.Cards[id].AttachedTo is {} holder&&Script(s,holder).ShowsBoostField;
    public bool HeldFaceUp(GameState s,string id)=>s.Cards[id].AttachedTo is {} holder&&s.Cards.ContainsKey(holder)&&Script(s,holder).HoldsFaceUp;
    internal bool PlayableAttached(GameState s,string id)=>s.Cards[id].Zone==Zone.Captured&&s.Cards[id].AttachedTo is {} holder&&s.Cards.ContainsKey(holder)&&InPlay(s).Contains(holder)&&Script(s,holder).PlaysAttachedCard(this,s,holder,id);
    // An upgrade is never attached to a card refusing player cards (Robert Kelly).
    // "Attach to an ally. Max 1 per ally" counts all printings and all controllers.
    internal IEnumerable<string> AllyUpgradeTargets(GameState s,string upgrade) =>
        FriendlyCharacters(s).Where(a=>s.Cards[a].Zone==Zone.Allies &&
            !AreaPlayers(s).SelectMany(p=>s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades])
                .Any(u=>s.Cards[u].AttachedTo==a && Definition(s,u).Name==Definition(s,upgrade).Name))
        .Concat(s.Mission is {Finished:false} m ? m.Allies(s).Where(a=>!m.Upgrades(s,a).Any(u=>Definition(s,u).Name==Definition(s,upgrade).Name)) : []);

    public List<string> PlayTargets(GameState s,string id)=>Script(s,id).PlayTargets(this,s,id).Where(t=>Definition(s,id).Type!="upgrade"||!s.Cards.ContainsKey(t)||!Script(s,t).RefusesPlayerAttachments(this,s,t)).ToList();
    // Cards whose actions the player acting now may use: their identity and play area, minions, and the encounter cards
    // with player actions (a First Player Action on a main or side scheme or an environment; the script checks who acts).
    private static IEnumerable<string> HandActions(GameState s) => s.Zones[Zone.Hand].Where(c => Script(s,c).ActionFromHand);
    private IEnumerable<string> ActionSources(GameState s) => InPlay(s).Concat(HandActions(s)).Concat(OtherPlayers(s).SelectMany(p => s.ZonesOf(p)[Zone.Supports]).Where(id => Script(s,id).SharedAction)).Concat(s.Zones[Zone.Minions]).Concat(s.Zones[Zone.MainScheme]).Concat(s.Zones[Zone.SideSchemes]).Concat(s.Zones[Zone.Environments]).Prepend(s.Player.IdentityId);
    // A card in play forbids playing this card (Depowered: "You cannot play hero-specific cards").
    // Allies counting against the ally limit (not Stinger).
    // "You cannot choose to discard this card from your hand" (System Shock): not for a mulligan, the discard step or a cost.
    public bool Discardable(GameState s,string id)=>!Script(s,id).HeldInHand;
    // The discard step is done at hand size, or when only cards that cannot be chosen are left above it.
    internal bool DiscardedDownToHandSize(GameState s)=>HandCount(s)<=HandSize(s)||!s.Zones[Zone.Hand].Any(id=>Discardable(s,id)&&Script(s,id).CountsTowardHandSize);
    // The cards in hand that count toward hand size (Connection to the Worldmind does not), for drawing up to it and the
    // discard step.
    internal int HandCount(GameState s)=>s.Zones[Zone.Hand].Count(id=>Script(s,id).CountsTowardHandSize);
    internal int CountedAllies(GameState s)=>s.Zones[Zone.Allies].Count(a=>!Script(s,a).ExemptFromAllyLimit(this,s,a));
    private bool EntryPrevented(GameState s,string id)=>CampaignGame.For(s.Setup.Campaign?.CampaignId)?.PreventsEntry(this,s,id)==true;
    internal bool PlayPrevented(GameState s,string id)=>EntryPrevented(s,id)||ModifierSources(s).Any(source=>Script(s,source).PreventsPlaying(this,s,source,id))||!TeamUpInPlay(s,id)||LabelPrevented(s,id);
    // An (attack) ability while your identity cannot attack; a (defense) ability during an attack while it cannot defend.
    // The same for an (attack) or (defense) ability of your upgrade or support (Pulse Grenade, Counterattack, Lie in Wait).
    internal bool AbilityLabelPrevented(GameState s,string id)=>s.Cards[id].Zone is Zone.Upgrades or Zone.Supports&&s.Cards[id].OwnerId!="encounter"&&LabelPrevented(s,id);
    private bool LabelPrevented(GameState s,string id)
    {
        var attack=IdentityCannotAttack(s);
        // A defense ability can establish a defender before the basic defense choice.
        // Another seat cannot take over that defense or defend a target-only attack.
        var defend = s.Activation is { Attack: true } a && (IdentityCannotDefend(s) ||
            a.OnlyTargetDefends && a.TargetId != s.Player.IdentityId ||
            a.DefenderId is {} defender && OtherController(s, defender) != null);
        if(!attack&&!defend)return false;
        var labels=Script(s,id).PlayLabels(this,s,id)??Labels(Definition(s,id));
        return attack&&labels.Contains("attack")||defend&&labels.Contains("defense");
    }
    // RR Team-Up names friendly characters, including those at another seat in the same area.
    private bool TeamUpInPlay(GameState s,string id)=>DeckRules.TeamUp(Definition(s,id)) is not {} names ||
        names.All(name=>AreaPlayers(s).Any(player=>AsPlayer(s,s.Players.IndexOf(player),()=>MatchesTeamUp(s,name))));

    private bool MatchesTeamUp(GameState s,string name)
    {
        var title=Definition(s,s.Player.IdentityId).Name;
        var parts=name.Split('/',2);
        if(parts.Length==2)
            return s.Player.Form==Form.Hero && title==parts[0] && Catalog.Definitions[Identity(s).AlterEgoFace].Name==parts[1] ||
                s.Zones[Zone.Allies].Any(a=>Controls(s,a) && (Definition(s,a).Name==parts[1] ||
                    Definition(s,a).Name==parts[0] && Definition(s,a).Subname==parts[1]));
        return title==name || s.Zones[Zone.Allies].Any(a=>Controls(s,a) &&
            (Definition(s,a).Name==name || Definition(s,a).Subname==name));
    }
    public bool ShowsDeckTop(GameState s) => Script(s,s.Player.IdentityId).RevealsDeckTop && !TextBlanked(s,s.Player.IdentityId);
    internal bool PlayableTop(GameState s,string id) =>
        s.Zones[Zone.PlayerDeck].FirstOrDefault() == id && s.Cards[id].OwnerId == s.Player.Id &&
        ShowsDeckTop(s) && Script(s,s.Player.IdentityId).PlaysDeckTop(s) && s.Payment?.FromDeckTop != true;
    internal IEnumerable<string> PlayFromHandCandidates(GameState s)
    {
        var top = s.Zones[Zone.PlayerDeck].FirstOrDefault();
        return top != null && PlayableTop(s,top) ? s.Zones[Zone.Hand].Append(top) : s.Zones[Zone.Hand];
    }
    public bool CanPlay(GameState s,string id,out string reason,bool ignorePayment=false,bool waiveResourceCost=false)
    {
        reason="Card is not in your hand.";
        if(!s.Cards.ContainsKey(id))return false;
        if(!s.Zones[Zone.Hand].Contains(id)&&!(s.Zones[Zone.PlayerDiscard].Contains(id)&&Script(s,id).PlayFromDiscard)&&!PlayableAttached(s,id)&&!PlayableSetAside(s,id)
            && !PlayableTop(s,id) && !(ignorePayment && s.Payment is {FromDeckTop:true} pending && pending.CardId == id))return false;
        reason="Resolve the pending operation first.";
        if(s.Phase!=Phase.Player||s.Decision is not null||s.Window is not null||s.Acknowledgment is not null||s.Activation is not null||(!ignorePayment&&s.Payment is not null))return false;
        return MeetsPlayRequirements(s, id, out reason, ignorePayment, waiveResourceCost);
    }
    // A search effect supplies the zone and timing permission. All printed restrictions still apply.
    internal bool CanPlayFromDeckWithoutResourceCost(GameState s, string id) =>
        s.Cards[id].Zone == Zone.PlayerDeck && !Definition(s,id).Rules.Has(Keyword.Requirement) &&
        MeetsPlayRequirements(s, id, out _, false, true) && Script(s,id).PaidRequirementMet(this,s,id);

    internal bool CanPlayByEffect(GameState s, string id, bool waiveResourceCost=false) => s.Zones[Zone.Hand].Contains(id) && MeetsPlayRequirements(s, id, out _, false, waiveResourceCost);
    private bool MeetsPlayRequirements(GameState s, string id, out string reason, bool ignorePayment, bool waiveResourceCost)
    {
        var d=Definition(s,id);var script=Script(s,id);
        if (d.Type == "player_side_scheme" && (s.Phase != Phase.Player || s.Perspectives is { Count: > 0 } && s.Perspectives[0] != s.CurrentPlayer))
        {
            reason = "Play a player side scheme only on your turn.";
            return false;
        }
        reason="Spend resource cards during payment.";if(d.Type=="resource")return false;
        // An encounter card in hand (Mystique's Shapeshifter treacheries) is never played; only discarded.
        reason="An encounter card cannot be played.";if(s.Cards[id].OwnerId=="encounter"&&!script.PlayedAsAction)return false;
        reason="This interrupt needs its matching timing window.";if(InterruptEvent(d))return false;
        reason="Team-Up: both named characters must be in play.";if(!TeamUpInPlay(s,id))return false;
        reason="A card in play prevents playing it.";if(PlayPrevented(s,id))return false;
        reason="Hero form required.";if(HeroFormOnly(d)&&s.Player.Form!=Form.Hero)return false;
        reason="Alter-ego form required.";if(AlterEgoFormOnly(d)&&s.Player.Form!=Form.AlterEgo)return false;
        reason="A copy is already in play.";
        if(d.Unique&&UniqueInPlay(s,id)||d.Rules.MaxPerPlayer>0&&InPlay(s).Count(c=>Definition(s,c).Name==d.Name)>=d.Rules.MaxPerPlayer)return false;
        reason="Card requirements are not met.";if(!script.CanPlayExtra(this,s,id)||IdentityThwartBlocked(s)&&d.Type=="event"&&d.Text.Contains("(thwart)"))return false;
        reason="No eligible target.";
        if(script.RequiresPlayTarget && PlayTargets(s,id).Count==0)return false;
        // A pending payment may cost less than the card (Team-Building Exercise).
        reason="Insufficient available resources.";if(!waiveResourceCost&&!CanAfford(s,id,s.Payment is {Ability:false} p&&p.CardId==id?p.Cost:Math.Max(0,MinimumCost(s,id)-(d.Type=="ally" && s.Mission is {Discount:true,Finished:false}?2:0)-PlayDiscount(s,id)-script.PossibleDiscount(s,id))))return false;
        // RR Requirement (Resources): the listed resources must be spent while paying, so they must be available.
        if(!(ignorePayment&&s.Payment is {Ability:false} paying&&paying.CardId==id)&&!RequirementAvailable(s,id))return false;
        reason="";return true;
    }
    // A card is played from hand: the identity's play interrupt (Star-Lord), and what each player played this round and
    // turn (Gamora's cards: "the first card you have played this round", "if you have played a thwart event this turn").
    internal void CardPlaying(GameState s,string id)
    {
        Script(s,s.Player.IdentityId).OnCardPlaying(this,s,s.Player.IdentityId,id);
        s.RoundUses[CardsPlayedKey(s)]=s.RoundUses.GetValueOrDefault(CardsPlayedKey(s))+1;
        if(Definition(s,id).Type=="event")foreach(var trait in Traits(s,id).ToList())s.TurnUses[EventsPlayedKey(s,trait)]=s.TurnUses.GetValueOrDefault(EventsPlayedKey(s,trait))+1;
    }
    internal static string CardsPlayedKey(GameState s)=>"cards-played:"+s.Player.Id;
    internal static string EventsPlayedKey(GameState s,string trait)=>"events-played:"+trait+":"+s.Player.Id;
    // Cards the player acting now has played this round, and events with a trait this turn.
    public static int CardsPlayedThisRound(GameState s)=>s.RoundUses.GetValueOrDefault(CardsPlayedKey(s));
    public static int EventsPlayedThisTurn(GameState s,string trait)=>s.TurnUses.GetValueOrDefault(EventsPlayedKey(s,trait));
    // The largest discount your identity's play interrupt offers for a card in your hand (Star-Lord).
    internal int PlayDiscount(GameState s,string id)=>s.Zones[Zone.Hand].Contains(id)&&s.Payment is null?Script(s,s.Player.IdentityId).PlayDiscountOffer(this,s,s.Player.IdentityId,id):0;
    internal void PlayWithoutResourceCost(GameState s,string id)
    {
        CardPaid(s,id);
        var outside = s.PlayingOutsideHand;
        s.PlayingOutsideHand = !s.Zones[Zone.Hand].Contains(id);
        try { PlayPaid(s,id,null,[]); }
        finally { s.PlayingOutsideHand = outside; }
    }
    internal void PlacePlayedAlly(GameState s,string id,bool atMission,List<string> symbols)
    {
        if (!atMission)
        {
            s.Cards[id].Counters["internal:play-area"]=1;
            PlayPaid(s,id,null,symbols);
            return;
        }
        Move(s,id,Zone.Mission);
        s.Cards[id].AttachedTo=null;
        s.Cards[id].Damage=0;
        s.Cards[id].Status=new();
        s.Mission!.Discount=false;
        CardPlaying(s,id);
        Emit(s,"PlayCard",Definition(s,id).Name+" joined the mission.",id);
    }
    private void PlayPaid(GameState s,string id,string? target,List<string> symbols,bool played=true,string? controller=null)
    {
        if (played && Script(s,id).BeginAdditionalCost(this,s,id,symbols)) return;
        FinishPaidPlay(s,id,target,symbols,played,controller);
    }

    internal void FinishPaidPlay(GameState s,string id,string? target,List<string> symbols,bool played=true,string? controller=null)
    {
        var d=Definition(s,id);
        if(played&&s.Zones[Zone.Supports].FirstOrDefault(c=>Script(s,c).CancelsPlayedCards) is {} spell)
        {
            Move(s,id,Zone.PlayerDiscard);
            Emit(s,"Cancel",Definition(s,spell).Name+" cancelled "+d.Name+".",spell,id);
            Discard(s,spell);
            Notify(s,"ForcedInterrupt",Definition(s,spell).Name+" cancelled "+d.Name+".",spell);
            return;
        }
        if (played && d.Type=="ally" && s.Mission is {Finished:false} mission && !s.Cards[id].Counters.Remove("internal:play-area"))
        {
            Pause(s,id,"Where do you want to play "+d.Name+"?",[
                ("area","Your play area",[new(EffectKind.CampaignStep,mission.Team,id,Detail:"area",Symbols:symbols)]),
                ("mission","Mission area",[new(EffectKind.CampaignStep,mission.Team,id,Detail:"mission")])]);
            return;
        }
        var exhausted=s.Cards[id].Zone==Zone.Captured && s.Cards[id].AttachedTo is {} holder && Script(s,holder).AttachedAllyEntersExhausted;
        var zone=d.Type switch {"ally"=>Zone.Allies,"support"=>Zone.Supports,"upgrade"=>Zone.Upgrades,"player_side_scheme"=>Zone.SideSchemes,_=>Zone.PlayerDiscard};
        if (zone == Zone.SideSchemes) PutSideSchemeIntoPlay(s,id);
        else Move(s,id,zone);
        if(controller is not null)GiveControl(s,id,controller);s.Cards[id].Ready=!exhausted;s.Cards[id].Damage=0;s.Cards[id].Status=new();s.Cards[id].AttachedTo=null;
        Emit(s,"PlayCard","Played "+d.Name+".",id);
        if(played)CardPlaying(s,id);
        if(played&&d.Type=="ally")s.RoundUses["allies-played"]=s.RoundUses.GetValueOrDefault("allies-played")+1;
        if(zone!=Zone.PlayerDiscard){EntersPlay(s,id);RefreshPlayerHitPoints(s);}
        if(HasKeyword(s,id,Keyword.Restricted))s.Queue.Add(new(EffectKind.RestrictedLimit,id));
        var script=Script(s,id);
        if(played&&EventCountered(s,id))return;
        if(d.Type=="event")BeginEvent(s,id,target,symbols);
        else{script.OnPlayed(this,s,id,target,symbols);if(d.Type=="event"&&s.Zones[Zone.PlayerDiscard].Contains(id)&&script.EventDestination(this,s,id) is var destination and not Zone.PlayerDiscard)PlaceEvent(s,id,destination);}
        // Amount 1: the card was played, not put into play (Knowhere: "after a player plays a Guardian ally").
        if(zone!=Zone.PlayerDiscard)QueueTriggers(s,CollectTriggers(s,new(EventKind.CardEnteredPlay,id,Amount:played?1:0)),prepend:false);
        // RR Ally Limit: checked at once, before abilities that trigger on entering play (Q1).
        if(zone==Zone.Allies&&CountedAllies(s)>AllyLimit(s))s.Queue.Insert(0,new(EffectKind.AllyLimit,id));
        // "After you play [ally] from your hand" responses with a resource cost (Taskmaster's captive
        // allies). Queued only when such an ability can be used; the window checks again as it opens.
        if(played&&d.Type=="ally"&&Options(s,new InterruptWindow{Kind=WindowKind.AllyPlayed,SourceId=id,TargetId=id}).Count>0)
            s.Queue.Add(new(EffectKind.AfterWindow,id,id,Detail:nameof(WindowKind.AllyPlayed)));
        if(played)OfferControl(s,id);
        // "After you play a [trait] card" (Sky-Destroyer), once it has resolved or entered play.
        if(played)QueueTriggers(s,CollectTriggers(s,new(EventKind.CardPlayed,id)),prepend:false);
    }
    // "Play under any player's control" (M1.4): the player who played it chooses whose play area it is in, one per
    // player for "Max 1 per player".
    private void OfferControl(GameState s,string id)
    {
        var d=Definition(s,id);
        if(s.Players.Count==1||s.Cards[id].Zone is not (Zone.Upgrades or Zone.Supports)||!d.Text.Contains("under any player's control",StringComparison.OrdinalIgnoreCase))return;
        var single=d.Text.Contains("Max 1 per player",StringComparison.OrdinalIgnoreCase);
        var players=PlayerOrder(s).Where(p=>AsPlayer(s,s.Players.IndexOf(p),()=>Script(s,id).CanControl(this,s,id))).Where(p=>p==s.Player||!single||!AsPlayer(s,s.Players.IndexOf(p),()=>s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Any(c=>Definition(s,c).Name==d.Name))).ToList();
        if(players.Count<=1)
        {
            if(players.Count==1 && players[0]!=s.Player)GiveControl(s,id,players[0].Id);
            return;
        }
        Pause(s,id,d.Name+": choose the player who controls it.",players.Select(p=>("player:"+(s.Players.IndexOf(p)+1),$"{DisplayName(s,p.IdentityId)} (Player {s.Players.IndexOf(p)+1})",new List<Effect>{new(EffectKind.GiveControl,id,p.Id)})).ToList());
    }
    // Put a card in play under a player's control: it moves to their play area, its owner unchanged.
    internal void GiveControl(GameState s,string id,string player)
    {
        var card=s.Cards[id];if(card.Zone is not (Zone.Allies or Zone.Upgrades or Zone.Supports)||(card.ControllerId??card.OwnerId)==player)return;
        ZoneList(s,card).Remove(id);s.Cards[id]=card with {ControllerId=player==card.OwnerId?null:player};ZoneList(s,s.Cards[id]).Add(id);
        foreach(var p in PlayerOrder(s).Select(x=>s.Players.IndexOf(x)).ToList())AsPlayer(s,p,()=>RefreshPlayerHitPoints(s));
        Emit(s,"Control",Definition(s,id).Name+" is now under "+DisplayName(s,s.Players.First(x=>x.Id==player).IdentityId)+"'s control.",id);
    }
    // Unique: one card with this title and subtitle among your identity and cards in play.
    // The players as a group have one copy of each unique card in play (rulebook FAQ, The Galaxy's Most Wanted: the Groot
    // ally while another player's Groot hero is in play): every player's identity and cards in play count.
    internal bool UniqueInPlay(GameState s,string id)=>UniqueInPlayFor(s,id)||OtherPlayers(s).Any(p=>AsPlayer(s,p,()=>UniqueInPlayFor(s,id)));
    private bool UniqueInPlayFor(GameState s,string id)=>InPlay(s).Any(c=>c!=id&&DeckRules.MatchesUnique(Definition(s,c),Definition(s,id)))||
        Identity(s).HeroFaces.Any(face => DeckRules.MatchesUnique(Definition(s,id),Catalog.Definitions[face],rightAlterEgo:Catalog.Definitions[Identity(s).AlterEgoFace].Name));
    internal bool CanPutAlly(GameState s,string id)=>!EntryPrevented(s,id)&&Definition(s,id).Type=="ally"&&(!Definition(s,id).Unique||!UniqueInPlay(s,id));
    internal void PutAlly(GameState s,string id,string? controller=null){Require(CanPutAlly(s,id),"Ally is not eligible");PlayPaid(s,id,null,[],played:false,controller:controller);}
    internal bool CanPutPermanent(GameState s, string id)
    {
        var d = Definition(s, id);
        if (d.Type == "ally") return CanPutAlly(s, id);
        if (d.Type is not ("support" or "upgrade") || d.Unique && UniqueInPlay(s, id)) return false;
        if (d.Rules.MaxPerPlayer > 0 && InPlay(s).Count(c => Definition(s, c).Name == d.Name) >= d.Rules.MaxPerPlayer) return false;
        return Script(s,id).CanControl(this,s,id) && (!Script(s, id).RequiresPlayTarget || PlayTargets(s, id).Count > 0);
    }

    internal void PutPlayerCard(GameState s, string id, string? target = null)
    {
        Require(CanPutPermanent(s, id), "Card cannot enter play");
        PlayPaid(s, id, target, [], played: false);
    }
    // "While [this minion] is engaged with you, you cannot thwart" (Baron Zemo): only its engaged player (Q3.4 a).
    internal bool IdentityThwartBlocked(GameState s)=>s.Zones[Zone.Minions].Any(id=>Script(s,id).BlocksIdentityThwart&&EngagedPlayer(s,id)==s.Player)
        ||IdentityCards(s).Any(c=>Script(s,c).PreventsIdentityThwarting(s,c));
    // The enemies an ally can attack: Drax (Gamora pack) cannot attack minions.
    // An ally that ignores the guard keyword (Wasp, Nadia Van Dyne) may attack past a Guard minion.
    public List<string> AllyAttackTargets(GameState s,string id)=>s.Zones[Zone.Attachments].Any(a => s.Cards[a].AttachedTo == id && Script(s,a).PreventsIdentityAttacking(s,a)) ? [] : EnemyTargets(s,true,byAlly:true,ignoreGuard:Script(s,id).IgnoresGuard).Where(t=>Script(s,id).CanAttackTarget(this,s,id,t)&&s.Zones[Zone.Attachments].All(a=>s.Cards[a].AttachedTo!=id||Script(s,a).AllowsAttachedAttack(s,a,t))).ToList();
    public bool CanAllyAttack(GameState s,string id)=>s.Zones[Zone.Allies].Contains(id)&&s.Cards[id].Ready&&Script(s,id).CanAttack(this,s,id);
    private bool AbilityUsable(GameState s,string id,int index)=>!HeroTriggersBlocked(s,id)&&Script(s,id).CanUseAbility(this,s,id,index)&&!AttachmentDiscardBlocked(s,id)&&!AbilityLabelPrevented(s,id);
    // "Players cannot discard attachments that are attached to friendly characters" (Powerful Enchantments): an
    // attachment on an identity or ally, whose actions all discard it (or shuffle it away), cannot use them.
    internal bool AttachmentDiscardBlocked(GameState s,string id)=>s.Cards[id].Zone==Zone.Attachments&&s.Cards[id].AttachedTo is {} host
        &&(s.Players.Any(p=>p.IdentityId==host)||s.Cards.TryGetValue(host,out var ally)&&ally.Zone==Zone.Allies)
        &&ModifierSources(s).Any(m=>Script(s,m).BlocksAttachmentDiscard(this,s,m,id));
    public bool CanUseAbility(GameState s,string id)
    {
        if(!Free(s)||!ActionSources(s).Contains(id))return false;
        return Enumerable.Range(0,Script(s,id).AbilityCount).Any(index=>AbilityUsable(s,id,index));
    }
    internal int PhysicalResources(GameState s)=>ResourceAbilities(s).Count(a=>a.Symbol is "Physical" or "Wild")+s.Zones[Zone.Hand].Where(id=>CanSpendFromHand(s,id)).Sum(id=>HandResources(s,id).Where(r=>r.Symbol is "Physical" or "Wild").Sum(r=>r.Amount));
    internal bool CanPayPhysical(GameState s)=>CanPaySymbol(s,"Physical");
    // Every symbol in `symbols` can be paid at once from hand and resource abilities (wild substitutes).
    internal bool RequirementAvailable(GameState s,string id)=>RequiredResources(s,id) is not {} requirement||Covers(ResourceAbilities(s,id).Select(a=>a.Symbol)
        .Concat(s.Zones[Zone.Hand].Where(c=>c!=id&&CanSpendFromHand(s,c)).SelectMany(c=>HandResources(s,c).SelectMany(r=>Enumerable.Repeat(r.Symbol,r.Amount)))),requirement.Split(','));
    internal bool CanPaySymbols(GameState s,IEnumerable<string> symbols)=>
        Covers(ResourceAbilities(s).Select(a=>a.Symbol).Concat(s.Zones[Zone.Hand].Where(id=>CanSpendFromHand(s,id)).SelectMany(id=>HandResources(s,id).SelectMany(r=>Enumerable.Repeat(r.Symbol,r.Amount)))),symbols);
    internal static bool Covers(IEnumerable<string> available,IEnumerable<string> needed)
    {
        var pool=available.ToList();
        foreach(var symbol in needed)if(!pool.Remove(symbol)&&!pool.Remove("Wild"))return false;
        return true;
    }
    // At least one resource of `symbol` (or wild) is available from hand or a resource ability.
    // payingFor: the card whose cost or ability is paid, so resources limited to some cards count (Finesse for an aspect
    // card's ability, Jarnbjorn: RR v1.8 FAQ; Q3.3 P7).
    internal bool CanPaySymbol(GameState s,string symbol,string? payingFor=null)=>ResourceAbilities(s,payingFor).Any(a=>a.Symbol==symbol||a.Symbol=="Wild")||s.Zones[Zone.Hand].Any(id=>CanSpendFromHand(s,id)&&HandResources(s,id).Any(r=>r.Symbol==symbol||r.Symbol=="Wild"));
    private void UseAbility(GameState s,Command c)
    {
        Require(c.SourceId is not null&&CanUseAbility(s,c.SourceId),"Ability is unavailable");
        var id=c.SourceId!;var script=Script(s,id);
        var eligible=Enumerable.Range(0,script.AbilityCount).Where(i=>AbilityUsable(s,id,i)).ToList();
        // The frozen client omits the index when only one action is enabled.
        var index=c.AbilityIndex??(eligible.Count==1?eligible[0]:0);
        Require(index>=0&&index<script.AbilityCount&&AbilityUsable(s,id,index),"Unknown or unavailable ability index");
        script.ActivateAbility(this,s,id,index,c.TargetId);
    }
    internal void UseDefaultAbility(GameState s,string id,string? target)
    {
        var script=Script(s,id);
        Require(target is null||script.IsValidAbilityTarget(this,s,id,target),"Invalid ability target");
        if(script.AbilityResourceCost(this,s,id) is {} cost) {s.Payment=new(NextId(s),s.Player.Id,id,cost,Ability:true,Required:script.AbilityRequiredSymbolFor(this,s,id),Variable:script.VariableAbilityCost);return;}
        if(script.AbilityExhausts)Exhaust(s,id);
        script.UseAbility(this,s,id,target);
        AfterPlayerAbility(s,id);
    }
    // An additional cost for each basic attack (Mother's Orders): the card that imposes it.
    internal string? BasicAttackCostSource(GameState s)=>ModifierSources(s).FirstOrDefault(source=>Script(s,source).BasicAttackCost(this,s,source)>0);
    internal void GrantedBasicPower(GameState s,string source,string character,string target,bool attack)
    {
        foreach(var stat in new[]{Stat.Attack,Stat.Thwart})
            AddLastingEffect(s,new(LastingKind.StatModifier,source,1,Expiry.UntilUsed,character,stat,CardType:"granted-power"));
        var pending=s.Queue.ToArray();
        s.Queue.Clear();
        try
        {
            if(character==s.Player.IdentityId) BasicPower(s,new(attack?CommandKind.Attack:CommandKind.Thwart,s.Player.Id,TargetId:target));
            else AllyPower(s,new(attack?CommandKind.AllyAttack:CommandKind.AllyThwart,s.Player.Id,SourceId:character,TargetId:target));
        }
        finally
        {
            // Additional costs may pause before the power reads its stats. Resume or cancel before cleanup.
            if(s.Payment!=null || s.Decision!=null)
                s.Queue.Add(new(EffectKind.EndGrantedPower,source,character));
            else EndGrantedPower(s,source,character);
            s.Queue.AddRange(pending);
        }
    }
    private static void EndGrantedPower(GameState s,string source,string character) =>
        s.LastingEffects.RemoveAll(l=>l.SourceId==source && l.TargetId==character && l.CardType=="granted-power");
    internal void ResumeBasicAttack(GameState s,string target)=>BasicPower(s,new(CommandKind.Attack,s.Player.Id,TargetId:target),paid:true);
    internal void ResumeAllyPower(GameState s,string ally,string target,bool attack)=>AllyPower(s,new(attack?CommandKind.AllyAttack:CommandKind.AllyThwart,s.Player.Id,SourceId:ally,TargetId:target),paid:true);
    private void BasicPower(GameState s,Command c,bool paid=false)
    {
        var attack=c.Kind==CommandKind.Attack;
        Require(attack?CanAttack(s):CanThwart(s),"Basic power is unavailable");
        Require(c.SourceId is null||c.SourceId==s.Player.IdentityId,"Invalid basic power source");
        var targets=attack?EnemyTargets(s,true):BasicThwartTargets(s);
        Require(c.TargetId is not null&&(targets.Contains(c.TargetId)||!attack&&s.Player.Status.Confused>0&&c.TargetId==s.MainScheme.CardId),"Invalid basic power target");
        // Pay the additional cost first; the paid ability resumes the attack.
        if(attack&&!paid&&BasicAttackCostSource(s) is {} costly)
        {
            s.Payment=new(NextId(s),s.Player.Id,costly,Script(s,costly).BasicAttackCost(this,s,costly),c.TargetId,Ability:true);
            Emit(s,"Payment",$"{Definition(s,costly).Name}: pay {s.Payment.Cost} to make a basic attack.",costly);return;
        }
        Exhaust(s,s.Player.IdentityId);
        if(attack&&s.Player.Status.Stunned>0){s.Player.Status.Stunned--;Notify(s,"ForcedInterrupt","Stunned: the attack is cancelled and stunned is removed.");}
        else if(!attack&&s.Player.Status.Confused>0)s.Player.Status.Confused--;
        else if(HeroAttackWebbed(s,thwart:!attack)){}
        else
        {
            // "When you use your basic attack/thwart power" interrupts (Mean Swing, Teamwork) change
            // the power's amount; the window opens only when one can be used.
            var w=new InterruptWindow{Kind=WindowKind.BasicPower,SourceId=s.Player.IdentityId,TargetId=c.TargetId!,Amount=attack?AttackValue(s,s.Player.IdentityId,c.TargetId):HasKeyword(s,c.TargetId!,Keyword.Assault)?Value(s,s.Player.IdentityId,Stat.Attack):Script(s,c.TargetId!).BasicThwartMayUseAttack?Math.Max(Value(s,s.Player.IdentityId,Stat.Thwart),Value(s,s.Player.IdentityId,Stat.Attack)):Value(s,s.Player.IdentityId,Stat.Thwart),Detail=attack?"attack":"thwart"};
            if (!attack) w.Amount += Script(s,w.TargetId).BasicThwartBonus(this,s,w.TargetId,w.SourceId);
            var interrupted = attack && Script(s,w.SourceId).BeforeHeroAttack(this,s,w.SourceId,w);
            if (!interrupted)
            {
                if(Options(s,w).Count>0){w.Id=NextId(s);s.Window=w;}
                else s.Queue.AddRange(BasicPowerEffects(s,w));
            }
            // "After you use a basic hero power" (Weakened), after the power resolves.
            QueueTriggers(s,CollectTriggers(s,new(EventKind.BasicPowerUsed,s.Player.IdentityId)),prepend:false);
            // "After [hero] uses a basic power" responses from hand (Ghost Kick, Phantom Flip), once the power has resolved.
            s.Queue.Add(new(EffectKind.AfterWindow,s.Player.IdentityId,c.TargetId,Detail:nameof(WindowKind.BasicPowerUsed)+"|"+(attack?"attack":"thwart")));
        }
    }
    // A basic attack or thwart from the window, then the thwart's after window ("after you make a basic thwart": I've Got a
    // Plan); the attack's opens with its damage.
    private IEnumerable<Effect> BasicPowerEffects(GameState s,InterruptWindow w)
    {
        // An interrupt may have defeated the chosen minion before basic attack damage.
        if(w.Detail=="attack" && !EnemyTargets(s).Contains(w.TargetId) && !s.Zones[Zone.Attachments].Contains(w.TargetId))yield break;
        yield return BasicPowerEffect(s,w);
        if(w.Detail!="attack")yield return new(EffectKind.AfterWindow,s.Player.IdentityId,w.TargetId,Detail:nameof(WindowKind.HeroThwartResolved));
    }
    // Giant Wasp divides a basic power among targets (Divide).
    private Effect BasicPowerEffect(GameState s,InterruptWindow w)
    {
        var piercing=w.Piercing||HasKeyword(s,s.Player.IdentityId,Keyword.Piercing);
        var ranged=w.Ranged||HasKeyword(s,s.Player.IdentityId,Keyword.Ranged);
        var attack=w.Detail=="attack" ? new DamageSpec(DamageOrigin.Basic,ranged,piercing,w.Overkill) : null;
        if(Script(s,s.Player.IdentityId).DividesBasicPower(this,s,attack!=null))
            return new Effect(EffectKind.Divide,s.Player.IdentityId,w.TargetId,w.Amount,Detail:attack!=null?"basic-attack":"basic-thwart"){Damage=attack};
        return attack != null
            ? attack.Packet(s.Player.IdentityId,w.TargetId!,w.Amount)
            : new Effect(EffectKind.RemoveThreat,s.Player.IdentityId,w.TargetId,w.Amount,Detail:Thwarting);
    }
    private string? AllyTax(GameState s)=>s.Zones[Zone.SideSchemes].FirstOrDefault(c=>Script(s,c).ChargesAllyPower(s,c));
    internal void ResumeTaxedPower(GameState s,string ally,string target,bool attack)=>
        AllyPower(s,new(attack?CommandKind.AllyAttack:CommandKind.AllyThwart,s.Player.Id,SourceId:ally,TargetId:target),taxPaid:true);
    private void AllyPower(GameState s,Command c,bool paid=false,bool taxPaid=false)
    {
        var id=c.SourceId;var attack=c.Kind==CommandKind.AllyAttack;
        Require(id is not null&&s.Zones[Zone.Allies].Contains(id)&&s.Cards[id].Ready,"Ally cannot act");
        Require(attack||Script(s,id!).HasStat(s,id!,Stat.Thwart),"Ally has no thwart power");
        Require(c.TargetId is not null&&((attack?AllyAttackTargets(s,id!):SchemeTargets(s,id)).Contains(c.TargetId)||!attack&&s.Cards[id!].Status.Confused>0&&c.TargetId==s.MainScheme.CardId),"Invalid ally target");
        if(!paid && !taxPaid && AllyTax(s) is { } tax)
        {
            Require(CanAfford(s,tax,1),"Pay a resource to use an ally");
            Prepend(s,new Effect(EffectKind.Chosen,tax,id,Detail:attack?"attack":"thwart",Cards:[c.TargetId!]));
            return;
        }
        if(attack){Require(Script(s,id!).CanAttack(this,s,id!)||paid,"Ally attack cost cannot be paid");if(!paid&&Script(s,id!).PayAttackCost(this,s,id!,c.TargetId!))return;}
        if(!paid&&Script(s,id!).OffersPowerCost(this,s,id!,c.TargetId!,attack))return;
        var d=Definition(s,id!);var status=s.Cards[id!].Status;
        Exhaust(s,id!);
        if(attack&&status.Stunned>0){status.Stunned--;return;}
        if(!attack&&status.Confused>0){status.Confused--;return;}
        if(attack&&Script(s,id!).InterceptsAllyAttack(this,s,id!,c.TargetId!))return;
        if(!attack&&Script(s,c.TargetId!).AllyThwartMayUseAttack(this,s,c.TargetId!,id!))
        {
            Pause(s,c.TargetId!,$"{d.Name} thwarts {TargetName(s,c.TargetId!)}: use THW or ATK?",
                [("thw",$"Thwart with THW ({Value(s,id!,Stat.Thwart)})",[new(EffectKind.Chosen,c.TargetId!,id,Detail:"ally-thw")]),
                 ("atk",$"Use ATK instead ({Value(s,id!,Stat.Attack)})",[new(EffectKind.Chosen,c.TargetId!,id,Detail:"ally-atk")])]);
            return;
        }
        var bonus=Script(s,id!).AllyPowerBonus(this,s,id!,attack);
        // An attack's target is live while its ATK is computed (Dragonfang, Shark-Girl: +1 ATK per upgrade on the enemy
        // it is attacking), as it is for a basic attack's AttackValue.
        var stat=attack || HasKeyword(s,c.TargetId!,Keyword.Assault) ? Stat.Attack : Stat.Thwart;
        var prevAttackingTarget=s.AttackingTarget;if(stat==Stat.Attack)s.AttackingTarget=c.TargetId;
        int amount;try{amount=Value(s,id!,stat);}finally{s.AttackingTarget=prevAttackingTarget;}
        amount+=bonus;
        s.LastingEffects.RemoveAll(l=>l.TargetId==id && l.Kind==LastingKind.StatModifier && l.CardType=="next-ally-power");
        if(attack)
        {
            // "When an ally you control attacks" interrupts (Last Stand) change the attack.
            var w=new InterruptWindow{Kind=WindowKind.AllyAttacking,SourceId=id!,TargetId=c.TargetId!,Amount=amount};
            if(Options(s,w).Count>0){w.Id=NextId(s);s.Window=w;}
            else s.Queue.AddRange(AllyAttackEffects(s,id!,c.TargetId!,amount));
        }
        else
        {
            amount += Script(s,c.TargetId!).BasicThwartBonus(this,s,c.TargetId!,id!);
            var w=new InterruptWindow{Kind=WindowKind.AllyThwarting,SourceId=id!,TargetId=c.TargetId!,Amount=amount};
            if(Options(s,w).Count>0){w.Id=NextId(s);s.Window=w;}
            else AllyThwartEffects(s,w);
        }
    }
    private void AllyThwartEffects(GameState s,InterruptWindow w)
    {
        var id=w.SourceId;
        Script(s,id).QueueThwartInterrupt(this,s,id);
        var bonus = s.Zones[Zone.SideSchemes].Contains(w.TargetId)
            ? ModifierSources(s).Sum(c => Script(s,c).AllySideSchemeBonus(this,s,c,id)) : 0;
        s.Queue.Add(new(EffectKind.RemoveThreat,id,w.TargetId,w.Amount + bonus,Detail:Thwarting));
        var start = s.Queue.Count;
        Script(s,id).QueueThwartConsequence(this,s,id,Definition(s,id));
        var assault = HasKeyword(s, w.TargetId, Keyword.Assault);
        if (bonus > 0 || assault)
            for (var index = start; index < s.Queue.Count; index++)
                if (s.Queue[index] is {Kind:EffectKind.Consequence} cost && cost.SourceId == id)
                    s.Queue[index] = cost with {Amount = Math.Max(0, (assault ? Value(s, id, Stat.AttackConsequence) : cost.Amount) - bonus)};
        QueueTriggers(s,CollectTriggers(s,new(EventKind.AllyThwarted,id,w.TargetId)),prepend:false);
    }
    // Overkill from the attack (Hand Cannon's window) or the ally's own keyword (Laser Blaster).
    private List<Effect> AllyAttackEffects(GameState s,string ally,string target,int amount,bool overkill=false)=>
        [new DamageSpec(DamageOrigin.Ally,Overkill:overkill||HasKeyword(s,ally,Keyword.Overkill)).Packet(ally,target,amount),new(EffectKind.Consequence,ally,Amount:Math.Max(0,Value(s,ally,Stat.AttackConsequence)+Script(s,ally).ExtraAttackConsequence(s,ally,target)
            -s.Zones[Zone.Environments].Concat(s.Zones[Zone.Upgrades]).Concat(OtherPlayers(s).SelectMany(p=>s.ZonesOf(p)[Zone.Upgrades])).Sum(u=>Script(s,u).AllyAttackConsequenceReduction(s,u,target))))];
    private bool ForcedActionPending(GameState s)=>s.Zones[Zone.Attachments].Any(c=>Script(s,c).ForcedAction && AbilityUsable(s,c,0));
    public List<LegalAction> LegalActions(GameState s)
    {
        var actions=new List<LegalAction>();
        if(s.Window is not null||s.Acknowledgment is not null||s.Activation?.AwaitingDefender==true)return actions;
        if(s.Phase==Phase.Mulligan)return [new(CommandKind.Mulligan)];
        if(s.Decision is not null)return [new(CommandKind.Choose,s.Decision.SourceId)];
        if(s.Payment is not null)return [new(CommandKind.PlayCard,s.Payment.CardId),new(CommandKind.CancelPayment)];
        if(s.Phase==Phase.Discard)return s.Zones[Zone.Hand].Where(id=>Discardable(s,id)).Select(id=>new LegalAction(CommandKind.DiscardCard,id)).Concat(DiscardedDownToHandSize(s)?[new(CommandKind.ConfirmDiscard)]:Array.Empty<LegalAction>()).ToList();
        if(!Free(s))return actions;
        if(CanAttack(s)&&EnemyTargets(s,true).Count>0&&(BasicAttackCostSource(s) is not {} costly||CanAfford(s,costly,Script(s,costly).BasicAttackCost(this,s,costly))))actions.Add(new(CommandKind.Attack,Targets:EnemyTargets(s,true)));
        if(CanThwart(s))actions.Add(new(CommandKind.Thwart,Targets:BasicThwartTargets(s).Count>0?BasicThwartTargets(s):[s.MainScheme.CardId]));
        if(CanRecover(s))actions.Add(new(CommandKind.Recover));
        if(CanChangeForm(s))actions.Add(new(CommandKind.ChangeForm,Targets:Identity(s).SecondHeroFace is null?null:FormTargets(s)));
        foreach(var id in s.Zones[Zone.Hand].Concat(DiscardPlayCards(s)).Distinct().Where(id=>CanPlay(s,id,out _)))actions.Add(new(CommandKind.InitiatePlay,id));
        foreach(var id in s.Zones[Zone.Allies].Where(id=>s.Cards[id].Ready))
        {
            if(CanAllyAttack(s,id)&&AllyAttackTargets(s,id) is {Count:>0} allyTargets)actions.Add(new(CommandKind.AllyAttack,id,allyTargets));
            if(Script(s,id).HasStat(s,id,Stat.Thwart)&&(SchemeTargets(s,id).Count>0||s.Cards[id].Status.Confused>0))actions.Add(new(CommandKind.AllyThwart,id,SchemeTargets(s,id).Count>0?SchemeTargets(s,id):[s.MainScheme.CardId]));
        }
        foreach(var id in ActionSources(s))
            for(var index=0;index<Script(s,id).AbilityCount;index++)
                if(AbilityUsable(s,id,index))actions.Add(new(CommandKind.UseAbility,id,Description:Script(s,id).AbilityDescription(this,s,id,index),AbilityIndex:index));
        if(!ForcedActionPending(s))actions.Add(new(CommandKind.EndTurn));return actions;
    }
}
