using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    public string? RequiredPlaySymbol(GameState s,string id)=>Script(s,id).SpendOnlySymbol;
    public bool CanSpendFromHand(GameState s,string id)=>Script(s,id).CanSpendFromHand(s);
    // The resources a card in hand generates: printed, unless its text counts them (Band Together: one per ally you control).
    // An attachment on your identity can treat each one's printed resource as another type (Haywire: [energy]), keeping
    // their number (FFG ruling, April 30, 2026).
    public Resource[] HandResources(GameState s,string id)=>HandResourceSymbol(s) is {} symbol?(Script(s,id).DynamicResources(this,s,id)??Definition(s,id).Resources).Select(r=>r with {Symbol=symbol}).ToArray():Script(s,id).DynamicResources(this,s,id)??Definition(s,id).Resources;
    private string? HandResourceSymbol(GameState s)=>s.Zones[Zone.Attachments].Where(a=>s.Cards[a].AttachedTo==s.Player.IdentityId).Select(a=>Script(s,a).HandResourceSymbol(this,s,a)).FirstOrDefault(x=>x is not null);
    // A card's resources as the client shows them: in hand, as converted (Haywire); otherwise printed.
    public IEnumerable<Resource> ShownResources(GameState s,string id)=>HandResourceSymbol(s) is {} symbol&&s.Zones[Zone.Hand].Contains(id)?Definition(s,id).Resources.Select(r=>r with {Symbol=symbol}):Definition(s,id).Resources;
    public IEnumerable<(string Id, string Symbol)> ResourceAbilities(GameState s,string? payingFor=null)
    {
        // One entry per resource generated; a source can generate several (Pepper Potts).
        foreach (var id in s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Allies]).Concat(s.Zones[Zone.Environments]).Prepend(s.Player.IdentityId)
            .Concat(OtherPlayers(s).SelectMany(p=>s.ZonesOf(p)[Zone.Supports]).Where(id=>Script(s,id).ResourceForAnyPlayer)))
        {
            var n=0;
            foreach (var symbol in Script(s,id).ResourceFor(this,s,id,payingFor)?Script(s,id).ResourcesForPayment(this,s,id,payingFor):[])
                yield return (Script(s,id).SpendsResourcesSeparately?$"{id}#{++n}":id, symbol);
        }
    }
    // A source whose resources are spent one at a time (Spider-Ham's toon counters) lists each as its own key, "card#n".
    public bool SpendsResourcesSeparately(GameState s,string id)=>Script(s,id).SpendsResourcesSeparately;
    public static string ResourceCard(string source)=>source.IndexOf('#') is var i and >=0?source[..i]:source;
    // Spends one listed resource ability source: the card's ability, or one of its separately spent resources.
    internal void SpendAbilityResource(GameState s,string source)=>Script(s,ResourceCard(source)).SpendResourceAbility(this,s,source);
    public int ResourceValue(GameState s, string id, string payingFor) => !Script(s,id).CanSpendFromHand(s)||Script(s,payingFor).SpendOnlySymbol is {} required&&HandResources(s,id).Any(r=>r.Symbol!=required&&r.Symbol!="Wild")?0:HandResources(s,id).Sum(r=>r.Amount*Factor(s,payingFor,r.Symbol)) * Script(s,id).ResourceMultiplier(this,s,id,payingFor);
    // "Double the number of [wild] resources generated while paying for this card" (Lightspeed Flight): each resource of that
    // symbol counts as this many while paying for `payingFor`.
    private int Factor(GameState s,string payingFor,string symbol)=>s.Cards.ContainsKey(payingFor)?Script(s,payingFor).GeneratedResourceFactor(symbol):1;
    // The symbols this card counts twice while paid for, for the client's payment total (CardDto.DoubleResourcesWhenPaying).
    public List<string> DoubledResourceSymbols(GameState s,string id)=>new[]{"Wild","Energy","Mental","Physical"}.Where(symbol=>Factor(s,id,symbol)==2).ToList();
    // Other players' hand cards that can be spent for any player (Everyday Hero), with their owners.
    public List<(int Player,string Card)> SharedHandResources(GameState s)=>OtherPlayers(s).SelectMany(p=>AsPlayer(s,p,()=>s.Zones[Zone.Hand].Where(c=>Script(s,c).SpentForAnyPlayer(this,s,c)).Select(c=>(p,c)).ToList())).ToList();
    internal bool CanAfford(GameState s, string id, int? cost = null, string? exclude = null) => s.Zones[Zone.Hand].Where(c=>c!=id&&c!=exclude).Sum(c=>ResourceValue(s,c,id)) + ResourceAbilities(s,id).GroupBy(a=>a.Id).Where(g=>Script(s,id).SpendOnlySymbol is not {} required||g.All(a=>a.Symbol==required||a.Symbol=="Wild")).Sum(g=>g.Sum(a=>Factor(s,id,a.Symbol)))
        + SharedHandResources(s).Where(x=>!AllianceHelpers(s,id).Contains(x.Player)).Sum(x=>AsPlayer(s,x.Player,()=>ResourceValue(s,x.Card,id)))
        + AllianceHelpers(s,id).Sum(p=>AsPlayer(s,p,()=>s.Zones[Zone.Hand].Where(c=>c!=exclude&&CanSpendFromHand(s,c)).Sum(c=>ResourceValue(s,c,id))+ResourceAbilities(s,id).Sum(a=>Factor(s,id,a.Symbol)))) >= (cost ?? Cost(s,id));
    // RR Alliance: "while paying costs for this card, any player may contribute": the other players still in the game, whose
    // hand cards and resource abilities the payment may use (one person plays every local seat).
    // A card whose cost has a part checked after its resources (the fuzzer tries such a payment before offering it).
    public bool HasPaidRequirement(GameState s,string id)=>Script(s,id).HasPaidRequirement;
    // RR Requirement (Resources): "When paying this card's resource cost, you must spend the following resources" (a comma
    // list of symbols, a wild resource counting as any).
    public string? RequiredResources(GameState s,string id)=>Definition(s,id).Rules.Get(Keyword.Requirement)?.Detail;
    public List<int> AllianceHelpers(GameState s,string id)=>s.Players.Count>1&&s.Cards.ContainsKey(id)&&Definition(s,id).Rules.Has(Keyword.Alliance)
        ?Enumerable.Range(0,s.Players.Count).Where(p=>p!=s.CurrentPlayer&&!s.Players[p].Eliminated).ToList():[];
    internal void BeginPayment(GameState s, Command c)
    {
        Require(c.SourceId is not null && CanPlay(s,c.SourceId,out _), "Card is not playable now");
        Require(c.TargetId is null || PlayTargets(s,c.SourceId!).Contains(c.TargetId), "Invalid play target");
        var id=c.SourceId!;
        if (s.Mission is {Finished:false,Discount:true} mission && Definition(s,id).Type=="ally")
        {
            var cost=Cost(s,id);
            var choices=new List<(string,string,List<Effect>)>();
            if (CanAfford(s,id,Math.Max(0,cost-PlayDiscount(s,id)))) choices.Add(("area",$"Play area (cost {cost})",[new(EffectKind.CampaignStep,mission.Team,id,cost,Detail:"pay-area")]));
            choices.Add(("mission",$"Mission area (cost {Math.Max(0,cost-2)})",[new(EffectKind.CampaignStep,mission.Team,id,Math.Max(0,cost-2),Detail:"pay-mission")]));
            Pause(s,id,"Choose where to play "+Definition(s,id).Name+".",choices);
            return;
        }
        // A target that changes the cost (Iron Man) is chosen before paying.
        if(c.TargetId is null&&Script(s,id).RequiresPlayTarget&&PlayTargets(s,id).Select(t=>Cost(s,id,t)).Distinct().Count()>1)
        {
            Pause(s,id,Definition(s,id).Name+": choose where to play it.",PlayTargets(s,id).Where(t=>CanAfford(s,id,Cost(s,id,t))).Select(t=>(t,$"{TargetName(s,t)} (cost {Cost(s,id,t)})",new List<Effect>{new(EffectKind.Target,id,t,Detail:"pay")})).ToList(),optional:true);
            return;
        }
        // "When you play a card from your hand" interrupts that pay part of the cost are offered first (Star-Lord); the play
        // can still be cancelled at the payment that follows.
        if (Script(s,id).BeforePayment(this,s,id)) return;
        OfferPlayPayment(s,id,Cost(s,id,c.TargetId),c.TargetId);
    }
    internal void OfferPlayPayment(GameState s,string id,int cost,string? target=null,bool toMission=false)
    {
        if(PlayDiscount(s,id) is var discount and >0)
        {
            var continuation=toMission?"pay-open-mission":"pay-open";
            var identity=s.Player.IdentityId;
            Pause(s,identity,$"{Definition(s,identity).Name}: play {Definition(s,id).Name} for {Math.Max(0,cost-discount)} instead of {cost}?",[
                ("discount",Script(s,identity).PlayDiscountLabel(this,s,identity,discount),[new(EffectKind.Chosen,identity,id,discount,Detail:"play-discount"),new(EffectKind.Target,id,target,discount,Detail:continuation)]),
                ("full",$"Pay the full cost ({cost})",[new(EffectKind.Target,id,target,0,Detail:continuation)])]);
            return;
        }
        s.Payment = new(NextId(s),s.Player.Id,id,cost,target,Variable:Script(s,id).SpendXSymbol is not null||Definition(s,id).Cost<0){ToMission=toMission};
        Emit(s,"Payment",$"Pay {s.Payment.Cost} to play {Definition(s,id).Name}.",id);
    }
    // Cards and ability keys share the client's ResourceCardIds list. Validate every
    // source before committing; invalid symbols, duplicates and spent sources roll back.
    // The symbol a pending card payment counts as X, for the client's running total.
    public string? SpendXSymbol(GameState s)=>s.Payment is {Ability:false} p?Script(s,p.CardId).SpendXSymbol:null;
    private List<string> Spend(GameState s, string payingFor, int cost, Command c, string? required = null, int requiredCount = 1)
    {
        var ids=(c.CardIds ?? []).Concat(c.ResourceAbilityIds ?? []).ToList();
        Require(ids.Count==ids.Distinct().Count(),"Duplicate payment source");
        var abilities=ResourceAbilities(s,payingFor).GroupBy(a=>a.Id).ToDictionary(g=>g.Key,g=>g.Select(a=>a.Symbol).ToList());
        // Alliance: the other players' hand cards and resource abilities, each spent as its player.
        var payer=new Dictionary<string,int>();
        foreach(var p in AllianceHelpers(s,payingFor))
            foreach(var g in AsPlayer(s,p,()=>ResourceAbilities(s,payingFor).ToList()).GroupBy(a=>a.Id))
                if(abilities.TryAdd(g.Key,g.Select(a=>a.Symbol).ToList()))payer[g.Key]=p;
        var exhaustions = new HashSet<string>();
        var sources=new List<List<string>>();
        foreach(var id in ids)
        {
            Require(id!=payingFor,"Cannot spend the card being played");
            var generated=new List<string>();
            var helper=AllianceHelpers(s,payingFor).Cast<int?>().FirstOrDefault(p=>s.ZonesOf(p!.Value)[Zone.Hand].Contains(id))
                ??SharedHandResources(s).Where(x=>x.Card==id).Select(x=>(int?)x.Player).FirstOrDefault();
            if(helper is {} h)payer[id]=h;
            if(s.Zones[Zone.Hand].Contains(id)||helper is not null)
            {
                AsPlayer(s,helper??s.CurrentPlayer,()=>{
                    Require(Script(s,id).CanSpendFromHand(s),"This card cannot be spent in this form");
                    foreach (var card in Script(s,id).PaymentExhaustions(this,s,id))
                        Require(exhaustions.Add(card) && !ids.Any(x => ResourceCard(x) == card),"Cannot exhaust a payment source twice");
                    foreach(var r in HandResources(s,id))
                        generated.AddRange(Enumerable.Repeat(r.Symbol,r.Amount*Script(s,id).ResourceMultiplier(this,s,id,payingFor)));
                });
            }
            else if(abilities.TryGetValue(id,out var fromAbility)) generated.AddRange(fromAbility);
            else throw new RuleViolation("Resource source is unavailable or belongs to another player");
            sources.Add(generated.SelectMany(symbol=>Enumerable.Repeat(symbol,Factor(s,payingFor,symbol))).ToList());
        }
        // "Spend [symbol] resources" (Spend-only cards, "spend X [energy]"): each source must generate that symbol; what else a
        // multi-resource card generates (Shawarma) is not spent.
        var only=Script(s,payingFor).SpendOnlySymbol??(requiredCount==int.MaxValue&&required is not (null or "Same" or "Different")&&!required.Contains(',')?required:null);
        if(only is not null)Require(sources.All(x=>x.Any(y=>y==only||y=="Wild")),"Only "+only+" resources may be spent for this card");
        var symbols=sources.SelectMany(x=>only is null?x:x.Where(y=>y==only||y=="Wild")).ToList();
        Require(symbols.Count>=cost,"Insufficient resources");
        // A single required symbol applies to requiredCount resources (Ivory Horn: three physical;
        // a variable cost passes every paid resource, as in Energy Channel's "Spend X [energy]");
        // a comma list names each required symbol (Sonic Converter: energy, mental and physical).
        Require(required is null || (required=="Same"?SameResources(symbols):required=="Different"?DifferentResources(symbols):Covers(symbols,required.Contains(',')?required.Split(','):Enumerable.Repeat(required,Math.Min(requiredCount,symbols.Count)))),"Required resource symbol missing");
        foreach (var card in exhaustions) Exhaust(s,card);
        foreach(var id in ids.OrderBy(id=>abilities.ContainsKey(id)?0:1))
            AsPlayer(s,payer.TryGetValue(id,out var p)?p:s.CurrentPlayer,()=>
            {
                if(s.Zones[Zone.Hand].Contains(id)) Move(s,id,Zone.PlayerDiscard);
                else { SpendAbilityResource(s,id); Script(s,ResourceCard(id)).PaidWithAbility(this,s,ResourceCard(id),payingFor); }
            });
        foreach(var id in ids)
            AsPlayer(s,payer.TryGetValue(id,out var p)?p:s.CurrentPlayer,()=>{if(s.Cards.ContainsKey(id)&&s.Zones[Zone.PlayerDiscard].Contains(id))Script(s,id).OnSpent(this,s,id,payingFor);});
        // Paying a cost with hand cards or resource abilities generates resources, overpaid ones included (FFG ruling, April 4,
        // 2025): the paying player's own, once the cost is paid (M.O.R.B.I.U.S.).
        var generatedHere=ids.Select((id,i)=>(id,i)).Where(x=>!payer.ContainsKey(x.id)).Sum(x=>sources[x.i].Count);
        if(generatedHere>0)QueueTriggers(s,CollectTriggers(s,new(EventKind.ResourcesGenerated,s.Player.IdentityId,Amount:generatedHere)),prepend:true);
        return symbols;
    }
    // An additional cost asked outside a payment, in any phase (Mister Fear's [mental] to ready): each hand card and resource
    // ability that pays one `symbol` alone. SpendOne spends it as a payment would, its "after you spend" ability included.
    internal List<(string Id,string Label)> SingleResourceSources(GameState s,string payingFor,string symbol)=>
        s.Zones[Zone.Hand].Where(id=>CanSpendFromHand(s,id)&&HandResources(s,id).Any(r=>r.Amount>0&&(symbol=="Any"||r.Symbol==symbol||r.Symbol=="Wild"))).Select(id=>(id,TargetName(s,id)))
            .Concat(ResourceAbilities(s,payingFor).Where(a=>symbol=="Any"||a.Symbol==symbol||a.Symbol=="Wild").Select(a=>a.Id).Distinct().Select(id=>(id,TargetName(s,id)+"'s resource"))).ToList();
    internal void SpendDifferent(GameState s, string source, List<string> cards) =>
        Spend(s, source, 2, new Command(CommandKind.PlayCard, s.Player.Id, CardIds: cards), "Different");
    internal void SpendOne(GameState s,string payingFor,string source,string symbol)=>Spend(s,payingFor,1,new Command(CommandKind.PlayCard,s.Player.Id,CardIds:[source]),symbol=="Any"?null:symbol);
    // A card played by another card's ability (Team-Building Exercise), its cost reduced by `discount`.
    internal void OpenPayment(GameState s,string id,int discount,string? target=null,string? playSourceId=null)
    {
        target??=Script(s,id).RequiresPlayTarget?PlayTargets(s,id).Single():null;
        s.Payment=new(NextId(s),s.Player.Id,id,Math.Max(0,Cost(s,id,target)-discount),target,Variable:Script(s,id).SpendXSymbol is not null||Definition(s,id).Cost<0)
            {ByEffect=playSourceId!=null,PlaySourceId=playSourceId};
        Emit(s,"Payment",$"Pay {s.Payment.Cost} to play {Definition(s,id).Name}.",id);
    }
    private void PayAndPlay(GameState s, Command c)
    {
        Require(c.SourceId is not null,"Missing played card");
        var id=c.SourceId!;
        var p=s.Payment;
        if(p is null)
        {
            Require(CanPlay(s,id,out _) && Cost(s,id)==0,"Open card payment first");
            p=new("",s.Player.Id,id,0);
        }
        Require(p.CardId==id,"Payment belongs to a different card");
        if(p.Ability)
        {
            var script=Script(s,id);
            Require(script.CanResolvePaidAbility(this,s,id),"Ability cannot resolve now");
            Require(c.TargetId is null||c.TargetId==p.TargetId,"Unexpected ability target");
            var paid=Spend(s,id,p.Cost,c,p.Required,p.Variable?int.MaxValue:p.Cost);s.Payment=null;
            if(p.TargetId is {} named)script.ResolvePaidAbility(this,s,id,paid,named);
            else script.ResolvePaidAbility(this,s,id,paid);
            AfterPlayerAbility(s,id);
            return;
        }
        if(p.RecruitSource is not null)
        {
            Require(c.TargetId is null&&RecruitTargets(s).Contains(id),"Ally is no longer eligible");
            var paid=Spend(s,id,p.Cost,c);s.Payment=null;
            PlayPaid(s,id,null,paid,played:false,controller:s.Cards[id].OwnerId!=s.Player.Id?s.Player.Id:null);return;
        }
        Require(p.ByEffect?CanPlayByEffect(s,id):CanPlay(s,id,out _,true),"Card eligibility changed");
        var target=c.TargetId ?? p.TargetId;
        Require(p.TargetId is null || target==p.TargetId,"Payment target changed");
        Require(target is null || PlayTargets(s,id).Contains(target),"Invalid play target");
        var symbols=Spend(s,id,p.Cost,c,RequiredResources(s,id));
        Script(s,id).OnPaymentCards(this,s,id,(c.CardIds ?? []).Concat(c.ResourceAbilityIds ?? []).Select(ResourceCard).Distinct().ToList());
        Require(Script(s,id).PaidRequirementMet(this,s,id),"The rest of this card's cost cannot be paid");
        // A variable cost's card reads what it paid beyond its cost ("spend X").
        if(p.Variable)s.Cards[id].Counters["internal:cost"]=p.Cost;
        CardPaid(s,id); s.Payment=null;
        // An action taken from hand by "playing" the card (System Shock) is not a card played.
        var fromTop = p.FromDeckTop || PlayableTop(s,id);
        if (fromTop) Script(s,s.Player.IdentityId).DeckTopPlayed(s);
        s.PlayingOutsideHand=!fromTop && !s.Zones[Zone.Hand].Contains(id);
        if (p.ToMission) { PlacePlayedAlly(s,id,true,symbols); s.PlayingOutsideHand=false; }
        else try{PlayPaid(s,id,target,symbols,played:!Script(s,id).PlayedAsAction);}finally{s.PlayingOutsideHand=false;}
        if (fromTop) EnsurePlayerDeck(s);
    }
    // RR Make the Call FAQ: printed ally cost, matching Power resources; no play-cost discount.
    // An ally in any player's discard pile (M1.4: Make the Call), put into play under your control.
    internal List<string> RecruitTargets(GameState s,string? exclude=null) => AllDiscards(s).Where(id =>
        Definition(s,id).Type=="ally" && CanPutAlly(s,id) &&
        CanAfford(s,id,Definition(s,id).Cost,exclude)).ToList();
    internal static IEnumerable<string> AllDiscards(GameState s)=>s.Zones[Zone.PlayerDiscard].Concat(OtherPlayers(s).SelectMany(p=>s.ZonesOf(p)[Zone.PlayerDiscard]));
    internal void RecruitPayment(GameState s,string source,string ally)
    {
        Require(RecruitTargets(s).Contains(ally),"Ally is unavailable");
        s.Payment=new(NextId(s),s.Player.Id,ally,Definition(s,ally).Cost,RecruitSource:source);
    }
    // Uses (X counters) discards the card with its last counter; counters placed otherwise (Rocket Raccoon's charge
    // counters) leave it in play (rulebook FAQ).
    internal void SpendCounter(GameState s,string id,string counter,bool discardWhenEmpty=true)
    {
        Require(s.Cards[id].Counters.GetValueOrDefault(counter)>0,"No counters remain");
        if(--s.Cards[id].Counters[counter]==0&&discardWhenEmpty) Discard(s,id);
    }
}
