using System.Text.Json;
using System.Text.Json.Nodes;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Compatibility;

// A projection from domain state, never a stored board snapshot. No fixture reads.
public sealed partial class EngineProjection(GameEngine engine)
{
    private static JsonObject Obj(object value) => JsonSerializer.SerializeToNode(value)!.AsObject();
    private static JsonArray Array<T>(IEnumerable<T> values) => JsonSerializer.SerializeToNode(values)!.AsArray();
    // Allies and minions: printed hit points plus attachment modifiers; other cards print their own.
    // A divided amount's target: a villain, a minion or a scheme (Giant Wasp).
    private static int DivideCurrent(GameState s,string id)=>s.Villains.FirstOrDefault(v=>v.CardId==id) is {} v?v.Health:s.Zones[Zone.Minions].Contains(id)?-1:id==s.MainScheme.CardId?s.MainScheme.Threat:s.Cards[id].Counters.GetValueOrDefault("threat");
    private int DivideMaximum(GameState s,string id)=>s.Villains.FirstOrDefault(v=>v.CardId==id) is {} v?v.MaxHealth:s.Zones[Zone.Minions].Contains(id)?MaxHp(s,id):id==s.MainScheme.CardId?s.MainScheme.Limit:DivideCurrent(s,id);
    private static bool DivideTough(GameState s,string id)=>s.Villains.FirstOrDefault(v=>v.CardId==id) is {} v?v.Status.Tough>0:s.Zones[Zone.Minions].Contains(id)&&s.Cards[id].Status.Tough>0;
    private int MaxHp(GameState s,string id)=>engine.Definition(s,id).Type is "ally" or "minion"?engine.HitPoints(s,id):engine.Definition(s,id).Health;
    // Card text as the client's prompts show it: plain text, no markup or icon tokens (the
    // interrupt selector prints descriptions verbatim).
    private static string? Plain(string? text)=>text is null?null:System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(
        System.Text.RegularExpressions.Regex.Replace(System.Text.RegularExpressions.Regex.Replace(text,"<[^>]+>",""),@"\[\[([^\]]+)\]\]","$1").Replace("[star]","★"),@"\[([a-z_]+)\]",m=>m.Groups[1].Value.Replace('_',' ')),@"\s+"," ").Trim();
    private static string? PrintedBoost(string text){var m=System.Text.RegularExpressions.Regex.Match(text,@"\[star\] <b>Boost</b>: ([^\n]*)");return m.Success?System.Text.RegularExpressions.Regex.Replace(m.Groups[1].Value,"<[^>]+>","").Trim():null;}
    private static string Art(string definition) => "/images/cards/" + definition + ".jpg";
    private static string Art(GameState s,string id) => s.Cards[id].FacedownSourceId is null ? Art(s.Cards[id].DefinitionId) : "/images/player-card-back.svg";
    // The code the player may see: a facedown card shows its in-play role, not the physical card.
    private string Code(GameState s,string id) => engine.Definition(s,id).Id;
    private static string Title(string value) => value.Length == 0 ? "" : char.ToUpperInvariant(value[0]) + value[1..];
    private static bool IsHiddenCounter(string key) =>
        key.Contains(':') || key.StartsWith("mg_", StringComparison.Ordinal) || key is
            "dealt-reveal" or "searched" or "triggered" or "revealed" or "statuses" or "dealt" or
            "attacked" or "thwarted" or "knock" or "damage-order" or "genres-exhausted" or "surge" or
            "encounter-cards-owed";
    private string[] CharacterActiveKeywords(GameState s, string id)
    {
        var list = new List<string>();
        foreach (var k in new[] { Keyword.Guard, Keyword.Patrol, Keyword.Stalwart, Keyword.Steady, Keyword.Piercing, Keyword.Overkill, Keyword.Ranged, Keyword.Villainous })
            if (engine.HasKeyword(s, id, k)) list.Add(k.ToString());
        if (engine.KeywordValue(s, id, Keyword.Retaliate) is var ret and > 0) list.Add($"Retaliate {ret}");
        return list.ToArray();
    }
    public JsonObject Card(GameState s, string id)
    {
        var instance = s.Cards[id]; var d = engine.Definition(s, id); var presentation = engine.Presentation(d.Id);
        var playable = engine.CanPlay(s, id, out var reason);
        var projected = Obj(new {
            uniqueId=id, cardId=d.Id, name=d.Name, type=d.Type switch { "side_scheme"=>"SideScheme", "player_side_scheme"=>"PlayerSideScheme", _=>Title(d.Type) }, cardType="", aspect=d.Aspect=="hero"?null:Title(d.Aspect), cost=Math.Max(0,d.Cost)*(d.CostPerHero?s.Players.Count:1),
            traits=engine.Traits(s,id), text=d.Text, hitPoints=d.Health>0?(int?)MaxHp(s,id):null, unique=d.Unique, maxPerDeck=3,
            resources=engine.ShownResources(s,id).Select(r=>new{symbol=r.Symbol,amount=r.Amount}), keywords=System.Array.Empty<string>(), set="Core", imageUrl=Art(s,id), abilityText=d.Text,
            released=true, tags=System.Array.Empty<string>(), attack=d.Type=="ally"?engine.Value(s,id,Stat.Attack):d.Attack, thwart=d.Type=="ally"?engine.AllyThwart(s,id):d.Thwart, defense=d.Defense,
            health=d.Health>0?(int?)(MaxHp(s,id)-instance.Damage):null,maxHealth=d.Health>0?(int?)MaxHp(s,id):null,recovery=d.Recovery,handSize=d.HandSize,
            ready=instance.Ready||(instance.Zone==Zone.Allies&&s.Activation?.DefenderId==id&&s.Acknowledgment?.Kind=="BoostReveal"), faceUp=instance.FacedownSourceId is null,stunned=instance.Status.Stunned>0,confused=instance.Status.Confused>0,tough=instance.Status.Tough>0,stunnedCount=instance.Status.StunCards,confusedCount=instance.Status.ConfuseCards,toughCount=instance.Status.Tough,
            weakened=false,empowered=false,retaliate=engine.KeywordValue(s,id,Keyword.Retaliate),activeKeywords=d.Type=="ally"?CharacterActiveKeywords(s,id):System.Array.Empty<string>(),
            tokens=instance.Counters.Where(c=>c.Value>0&&!IsHiddenCounter(c.Key)).Select(c=>c.Key==d.Rules.Get(Keyword.Uses)?.Detail||(d.Type is "support" or "upgrade")&&c.Key=="threat"||c.Key.StartsWith("space-",StringComparison.Ordinal)||c.Key is "arrow" or "boom" or "energy" or "infamy" or "madness" or "time" or "glory" or "mystic" or "ammo" or "delay" or "test" or "barrage" or "evasion" or "poison" or "charge" or "power" or "invocation" or "sand" or "chime" or "shift" or "momentum" or "ratings" or "teleport" or "stake" or "sword" or "fury" or "rage" or "speed" or "backup" or "snoop" or "medical" or "chi" or "command" or "assembly" or "safehouse" or "pouch" or "prep" or "charm" or "synergy" or "shatter"?(object)new{type=Title(c.Key),count=c.Value}:new{name=c.Key,count=c.Value}).Concat(instance.Damage>0&&d.Type is "attachment" or "environment" or "support"?instance.Counters.Any(c=>c.Key.StartsWith("internal:damage:"))?instance.Counters.Where(c=>c.Key.StartsWith("internal:damage:")).Select(c=>(object)new{type="Damage",count=c.Value}):new[]{new{type="Damage",count=instance.Damage}}:System.Array.Empty<object>()),accelerationIcons=GameEngine.TextBlanked(s,id)?0:d.Acceleration,hideFlipSide=false,hasThirdSide=false,
            canPlay=playable,cannotPlayReason=playable?null:reason,variableCost=presentation.VariableCost,canOverpay=presentation.CanOverpay,isPhantom=false,canUseAbility=engine.CanUseAbility(s,id),
            forOther=presentation.ResourceBonusAspect is {} bonus?Title(bonus):null,otherAmount=presentation.ResourceBonusMultiplier,doubleResourcesWhenPaying=engine.DoubledResourceSymbols(s,id),extraResourcePotential=0,attachedCards=System.Array.Empty<object>()
        });
        if (presentation.HiddenFront is {} front)
        {
            projected["cardId"]=front;
            projected["imageUrl"]=Art(front);
            projected["hideFlipSide"]=true;
        }
        if (d.Type == "player_side_scheme")
        {
            projected["baseThreat"] = d.BaseThreat;
            projected["maxPerDeck"] = d.DeckLimit;
        }
        // Multi-handed (I9 client): whose card it is, for a team-mate defending ("She-Hulk steps in") and for cards attached
        // in another player's play area. The owner is named by their identity's current face.
        if(s.Players.Count>1&&s.Players.FindIndex(p=>p.Id==instance.OwnerId) is var owner and >=0)projected["ownerName"]=engine.Definition(s,s.Players[owner].IdentityId).Name;
        // A facedown upgrade in play (Spectrum's energy forms): its back shows; its owner still knows which it is.
        if(instance.Counters.ContainsKey(GameEngine.FacedownCounter)){projected["faceUp"]=false;projected["imageUrl"]="/images/player-card-back.svg";}
        // Facedown, its hit points do not show either (an ally under Operation Zero Tolerance).
        if(instance.Zone==Zone.Captured&&!engine.HeldFaceUp(s,id)){projected["faceUp"]=false;projected["imageUrl"]="/images/player-card-back.svg";projected["type"]="Tucked";projected["health"]=null;projected["maxHealth"]=null;}
        // A facedown encounter-held card (a Captive ally beneath Captured by Hydra) is hidden: only its back shows.
        // Held beneath an identity (boost cards placed on it: Venom) or a player's ally (Noir's treacheries), an encounter card
        // shows the encounter back.
        if(instance.Zone==Zone.Captured&&instance.OwnerId=="encounter"&&!engine.HeldFaceUp(s,id)&&(s.Players.Any(p=>p.IdentityId==instance.AttachedTo)||instance.AttachedTo is {} holder&&s.Cards.TryGetValue(holder,out var h)&&h.Zone==Zone.Allies))projected["imageUrl"]="/images/encounter-card-back.svg";
        // An encounter card in a player's deck (Mysterio): its back shows, and only its back (rulebook FAQ: backs are not hidden).
        if(instance.Zone==Zone.PlayerDeck&&instance.OwnerId=="encounter"){projected["faceUp"]=false;projected["imageUrl"]="/images/encounter-card-back.svg";}
        if(instance.OwnerId=="encounter" && (instance.Zone==Zone.PlayerDeck || instance.Zone==Zone.Captured && (!engine.HeldFaceUp(s,id) || engine.ShowsBoostField(s,id))))
            foreach(var (field,value) in new (string,JsonNode?)[]{("cardId",""),("name","Facedown card"),("text",""),("abilityText",""),("traits",new JsonArray()),("resources",new JsonArray()),("aspect",null),("cost",0),("attack",0),("thwart",0),("hitPoints",null),("health",null),("maxHealth",null),("unique",false)})
                projected[field]=value;
        if(instance.Zone==Zone.Captured&&engine.ShowsBoostField(s,id))
        {
            projected["type"]="Tucked"; projected["name"]=$"Boost icons ({d.Boost})";
            projected["imageUrl"]="/images/encounter-card-back.svg"; projected["boostIcons"]=d.Boost;
        }
        projected["attachedCards"]=AttachedCards(s,id);
        var payingFor=s.Payment?.CardId??engine.WindowOptions(s).FirstOrDefault(o=>o.FromHand)?.CardId;
        if(instance.Zone==Zone.Hand&&payingFor is not null&&d.Resources.Length>0&&engine.ResourceValue(s,id,payingFor)==0)projected["localUnspendable"]=true;
        return projected;
    }
    private JsonArray AttachedCards(GameState s,string target)=>new(s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Attachments]).Concat(s.Zones[Zone.Captured]).Where(id=>s.Cards[id].AttachedTo==target).OrderBy(id=>s.Events.LastOrDefault(e=>e.Kind=="Attach"&&e.SourceId==id)?.Sequence??0).Select(id=>(JsonNode)Card(s,id)).ToArray());
    // The resources a paid ability needs, one entry per point of cost ("Energy,Mental" lists them). The I9 client keeps
    // the rest of the hand open until they are among the picked resources (wild counts). "Different" (Red Dagger) names
    // no symbol, so the hand stays open and the engine checks the types when the payment is sent.
    private static string[] Requirement(string? required,int cost)=>required is null?System.Array.Empty<string>():required.Contains(',')?required.Split(','):Enumerable.Repeat(required,cost).ToArray();
    private JsonArray Cards(GameState s, Zone zone) => new(s.Zones[zone].Where(id=>s.Cards[id].AttachedTo is null&&!(zone==Zone.Upgrades&&engine.Definition(s,id).Rules.AttachTo is not null)).Select(id => (JsonNode)Card(s,id)).ToArray());
    private JsonObject TargetCard(GameState s,string id)
    {
        var card=Card(s,id);
        if(GameEngine.VillainOf(s,id) is {} v){
            card["health"]=v.Health;card["maxHealth"]=v.MaxHealth;card["attack"]=engine.VillainAttack(s,id);card["scheme"]=engine.Value(s,id,Stat.Scheme);
            card["stunned"]=v.Status.Stunned>0;card["stunnedCount"]=v.Status.StunCards;
            card["confused"]=v.Status.Confused>0;card["confusedCount"]=v.Status.ConfuseCards;
            card["tough"]=v.Status.Tough>0;card["toughCount"]=0; // observed target DTO keeps the flag but omits its stack count
        }
        if(engine.Definition(s,id).Type=="minion")card["scheme"]=engine.Value(s,id,Stat.Scheme);
        return card;
    }
    private JsonObject Decision(GameState s)
    {
        var d = s.Decision;
        var decision = Obj(new {
            decisionId=d?.Id ?? s.Player.IdentityId,ownerPlayerNumber=s.CurrentPlayer+1,decisionType=d is null?"Mulligan":"CardChoice",
            prompt=d?.Prompt ?? "Select opening cards to replace, or keep your hand.",
            boostIconsMin=0,boostIconsMax=0,pendingBoostCount=0,options=System.Array.Empty<object>(),defenderSelected=false,attackAlreadyDefended=false,
            interruptOptions=System.Array.Empty<object>(),cardChoiceOptions=System.Array.Empty<object>(),sourceCardShortName=d is null?null:engine.Definition(s,d.SourceId).Name,
            allowPass=false,allowCancel=false,minSelections=1,maxSelections=1,revealedEncounterCards=System.Array.Empty<object>(),showBoostIcons=false
        });
        if(d is not null)
        {
            decision["sourceCard"]=Card(s,d.SourceId);
            if(d.IndirectAmount is {} amount)
            {
                decision["decisionType"]="IndirectDamage";decision["totalIndirectDamage"]=amount;
                if(d.Continuation==EffectKind.Divide)
                    decision["allocationUnit"]=d.Options.FirstOrDefault()?.Effects?.FirstOrDefault()?.Kind switch {
                        EffectKind.RemoveThreat=>"threat", EffectKind.Damage=>"damage", _=>null
                    };
                // A divided amount (Giant Wasp) lists the enemies or schemes, each able to take all of it.
                decision["indirectDamageTargets"]=d.Continuation==EffectKind.Divide?Array(d.Options.Select(o=>new {
                    targetId=o.Value,targetName=engine.DisplayName(s,o.Value),currentHealth=s.Zones[Zone.Minions].Contains(o.Value)?MaxHp(s,o.Value)-s.Cards[o.Value].Damage:DivideCurrent(s,o.Value),
                    maxHealth=DivideMaximum(s,o.Value),maxAssignable=amount,assignedDamage=0,hasTough=DivideTough(s,o.Value),
                    isIdentity=false,imageUrl=Art(s,o.Value)})):Array(engine.IndirectDamageTargets(s).Select(p=>new {
                    targetId=p.Key,targetName=engine.DisplayName(s,p.Key),currentHealth=p.Value,
                    maxHealth=p.Key==s.Player.IdentityId?s.Player.MaxHealth:MaxHp(s,p.Key),maxAssignable=p.Value,
                    assignedDamage=0,hasTough=(p.Key==s.Player.IdentityId?s.Player.Status:s.Cards[p.Key].Status).Tough>0,
                    isIdentity=p.Key==s.Player.IdentityId,imageUrl=Art(s,p.Key)}));
                return decision;
            }
            decision["minSelections"]=d.MinSelections;decision["maxSelections"]=d.MaxSelections;
            var sourcePresentation=engine.Presentation(Code(s,d.SourceId));
            var options=sourcePresentation.ChoiceOrder is {} order
                ? d.Options.OrderBy(o=>order.GetValueOrDefault(o.Value,int.MaxValue)) : d.Options.AsEnumerable();
            decision["cardChoiceOptions"]=Array(options.Select(o=>{
                var physical=s.Cards.ContainsKey(o.Value);
                var target=physical?TargetCard(s,o.Value):null;
                var name=physical?engine.DisplayName(s,o.Value):o.Label;
                var allyChoice=physical&&o.Effects?.FirstOrDefault()?.Kind is EffectKind.Heal or EffectKind.Discard;
                var scheme=physical&&(o.Value==s.MainScheme.CardId||s.Zones[Zone.SideSchemes].Contains(o.Value));
                var description=o.Label;
                if(physical){
                    description=allyChoice?$"{name} ({(o.Value==s.Player.IdentityId?s.Player.Health:MaxHp(s,o.Value)-s.Cards[o.Value].Damage)}/{(o.Value==s.Player.IdentityId?s.Player.MaxHealth:MaxHp(s,o.Value))} HP)":
                        GameEngine.IsVillain(s,o.Value)?name+" (Villain)":GameEngine.MainSchemeOf(s,o.Value) is not null?SchemeName(s,o.Value)+" (MainScheme)":name+" ("+(scheme?"SideScheme":Title(engine.Definition(s,o.Value).Type))+")";
                    if(allyChoice||scheme)foreach(var key in new[]{"health","maxHealth","attack","scheme"})target![key]=null;
                    target!["name"]=name;
                }
                if(sourcePresentation.ChoiceDescriptions?.TryGetValue(o.Value,out var observed)==true)description=observed;
                return new {choiceId=o.Id,description,effectType=physical?sourcePresentation.TargetChoiceEffectType:"Effect",amount=0,card=target,requiresTarget=false,targetType=(string?)null,resourceValues=(object?)null};
            }));
        }
        return decision;
    }
    // An optional triggered ability of the identity or a card in play (e.g. Spider-Sense), offered as use/pass.
    public static bool IsOfferedAbility(GameState s)=>s.Decision?.Offered is not null;
    private JsonObject OfferedAbilityDecision(GameState s)
    {
        var d=s.Decision!;var offer=d.Offered!;var dto=Decision(s);dto["decisionType"]="InterruptSelection";dto["prompt"]="Use an ability?";
        dto["cardChoiceOptions"]=new JsonArray();dto["triggerType"]="Collected";dto["triggerDescription"]=offer.TriggerText;dto["allowPass"]=true;
        if(offer.TriggerSourceId is {} trigger)dto["triggerSourceCard"]=Obj(new{cardId=engine.Definition(s,trigger).Id,name=engine.DisplayName(s,trigger),imageUrl=Art(s,trigger),cardType=Title(engine.Definition(s,trigger).Type)});
        var source=Code(s,d.SourceId);
        dto["interruptOptions"]=Array(new[]{new{interruptId=d.Id+":"+d.SourceId,sourceCardUniqueId=d.SourceId,sourceCardId=source,sourceCardName=engine.DisplayName(s,d.SourceId),sourceLocation="play",description=Plain(offer.Description),abilityText=Plain(offer.AbilityText),cost=0,isFree=true,isForced=false,imageUrl=Art(s,d.SourceId)}});return dto;
    }
    private JsonObject RoomDecision(GameState s)
    {
        var d=s.Decision!;var dto=Decision(s);dto["decisionType"]="InterruptSelection";dto["allowPass"]=true;dto["cardChoiceOptions"]=new JsonArray();
        var source=Code(s,d.SourceId);
        dto["interruptOptions"]=Array(new[]{new{interruptId=d.Id+":"+d.SourceId,sourceCardUniqueId=d.SourceId,sourceCardId=source,sourceCardName=engine.DisplayName(s,d.SourceId),cost=0,isFree=true,isForced=false,imageUrl=Art(s,d.SourceId),description=Plain(engine.Presentation(source).OfferDescription),sourceLocation="play"}});return dto;
    }
    // What the window is about, worded like the live game's "Use an ability? (…)" prompts.
    private string WindowContext(GameState s,InterruptWindow w)
    {
        string Name(string id)=>s.Cards.ContainsKey(id)?engine.DisplayName(s,id):"";
        return w.Kind switch{
            WindowKind.AttackDamage or WindowKind.CharacterDamage=>$"{Name(w.TargetId)} is taking {w.Amount} damage!",
            WindowKind.VillainScheme=>$"{Name(w.SourceId)} schemes for {w.Amount} threat!",
            WindowKind.ThreatPlacement=>$"About to place +{w.Amount} threat on {Name(w.TargetId)}",
            WindowKind.Treachery=>$"Treachery revealed: {Name(w.SourceId)}",
            WindowKind.HeroAttackResolved=>$"{Name(s.Player.IdentityId)} attacked {Name(w.TargetId)}{(w.Defeated?" and defeated it":"")}",
            WindowKind.AllyAttackResolved=>$"{Name(w.SourceId)} attacked {Name(w.TargetId)}{(w.Defeated?" and defeated it":"")}",
            WindowKind.HeroThwartResolved=>$"{Name(s.Player.IdentityId)} thwarted {Name(w.TargetId)}",
            WindowKind.EncounterReveal=>$"{Name(w.SourceId)} is being revealed.",
            WindowKind.CharacterDefeat=>$"{Name(w.TargetId)} would be defeated.",
            WindowKind.EventPlaying=>$"Playing {Name(w.SourceId)}.",
            WindowKind.EventPlayed=>$"Played {Name(w.SourceId)}.",
            WindowKind.BoostRevealed or WindowKind.MinionBoostRevealed=>$"{Name(w.SourceId)}: {w.Amount} boost icons.",
            // Still facedown: the enemy, not the card (Defiance).
            WindowKind.BoostTurning=>$"A boost card on {Name(w.TargetId)} would be turned faceup.",
            WindowKind.AttackInitiated=>$"{Name(w.SourceId)} initiates an attack.",
            WindowKind.EnemyActivating=>$"{Name(w.SourceId)} would activate.",
            WindowKind.BasicPowerUsed=>$"{Name(s.Player.IdentityId)} used a basic power ({w.Detail}).",
            WindowKind.HeroDefending=>$"Your hero is defending against {Name(w.SourceId)}.",
            WindowKind.EnemyAttackResolved=>$"{Name(w.SourceId)} attacked you and dealt {w.Amount} damage to your identity.",
            WindowKind.HeroDefended=>$"Your hero defended against {Name(w.SourceId)}.",
            WindowKind.MinionEntered=>$"{Name(w.TargetId)} entered play",
            WindowKind.MinionWouldEngage=>$"{Name(w.TargetId)} would engage a player.",
            WindowKind.MinionEngaging=>$"{Name(w.TargetId)} engages you.",
            // A mass form changed (Vision): its new side, Intangible or Dense.
            WindowKind.FormChanged=>$"Changed to {(w.Detail?.StartsWith(GameEngine.MassFormDetail)==true?Name(w.Detail[GameEngine.MassFormDetail.Length..]):Name(s.Player.IdentityId))}",
            WindowKind.PreparationResolved=>$"Resolved {Name(w.SourceId)}.",
            WindowKind.Surge=>$"{Name(w.SourceId)} surges.",
            WindowKind.AllyPlayed=>$"Played {Name(w.SourceId)}.",
            WindowKind.BasicPower when w.Detail=="recovery"=>$"{Name(w.SourceId)} recovers {w.Amount} hit points.",
            WindowKind.BasicPower=>$"{Name(s.Player.IdentityId)} {(w.Detail=="attack"?"attacks":"thwarts")} {Name(w.TargetId)} for {w.Amount}.",
            WindowKind.BoostCounted=>$"Counting the boost icons on {Name(w.SourceId)}: {w.Amount}.",
            WindowKind.SchemeCleared=>$"All threat removed from {Name(w.TargetId)}.",
            WindowKind.AllyAttacking=>$"{Name(w.SourceId)} attacks {Name(w.TargetId)} for {w.Amount}.",
            _=>w.Kind.ToString()};
    }
    private JsonObject InterruptDecision(GameState s)
    {
        var w=s.Window!;
        var dto=Decision(s);
        dto["decisionId"]=w.Id;dto["decisionType"]="InterruptSelection";
        var response=w.Kind is WindowKind.HeroAttackResolved or WindowKind.HeroThwartResolved or WindowKind.AllyAttackResolved or WindowKind.FormChanged or WindowKind.MinionEntered or WindowKind.HeroDefended or WindowKind.EnemyAttackResolved or WindowKind.EventPlayed or WindowKind.PreparationResolved or WindowKind.AllyPlayed or WindowKind.SchemeCleared;
        dto["prompt"]="Use an ability? ("+WindowContext(s,w)+")";dto["triggerType"]=w.Kind.ToString();
        dto["triggerDescription"]=response?"Resolve or pass the available response.":"Resolve or pass the available interrupt.";dto["allowPass"]=true;
        if(w.Kind==WindowKind.ThreatPlacement&&s.Cards.ContainsKey(w.TargetId))
            dto["incomingThreat"]=$"{w.Amount} threat on {engine.DisplayName(s,w.TargetId)}";
        if(w.Kind==WindowKind.AttackDamage&&s.Activation is {} attack)
            dto["attackLine"]=$"{engine.DisplayName(s,attack.EnemyId)} attacks {engine.DisplayName(s,w.TargetId)} for {w.Amount} damage.";
        dto["sourceCard"]=Card(s,w.SourceId);
        // Events and play-area abilities may require payment; the option supplies its cost.
        dto["interruptOptions"]=Array(engine.WindowOptions(s).Select(o=>{var id=o.CardId;var d=engine.Definition(s,id);var text=Plain(o.FromHand?d.Text:w.Offers.FirstOrDefault(x=>x.SourceId==id)?.Prompt??engine.Presentation(d.Id).OfferDescription??d.Text);return new {
            interruptId=w.Id+":"+id,sourceCardUniqueId=id,sourceCardId=Code(s,id),sourceCardName=engine.DisplayName(s,id),
            sourceLocation=o.FromHand?"Hand":"play",description=text,abilityText=text,cost=o.Cost,
            isFree=o.Cost==0,isForced=false,imageUrl=Art(s,id),aspect=o.FromHand?Title(d.Aspect):null,requirement=o.FromHand?(engine.RequiredResources(s,id)?.Split(',')??System.Array.Empty<string>()):Requirement(o.Required,o.Cost)};
        }));
        // Local-only (the frozen client ignores it): the one symbol a paid ability accepts, so the
        // client patch can keep other resources out of its interrupt payment.
        var options=engine.WindowOptions(s);var projected=(JsonArray)dto["interruptOptions"]!;
        for(var i=0;i<options.Count;i++)if(options[i].Required is {} required&&required is "Energy" or "Mental" or "Physical"&&projected[i] is JsonObject option)option["localRequired"]=required;
        return dto;
    }
    private JsonArray BoostCards(GameState s,IEnumerable<string>? ids=null)=>Array((ids??s.Zones[Zone.Boost]).Select(id=>new {uniqueId=id,cardId=s.Cards[id].DefinitionId,name=engine.Definition(s,id).Name,imageUrl=Art(s.Cards[id].DefinitionId),type=Title(engine.Definition(s,id).Type),boostIcons=engine.Definition(s,id).Boost,hasBoostAbility=false /* observed wire flag; engine still resolves the boost ability */,boostAbilityText=engine.Definition(s,id).BoostStar?engine.Presentation(s.Cards[id].DefinitionId).BoostAbilityText??PrintedBoost(engine.Definition(s,id).Text):null,hasSurge=false}));
    private JsonObject PhaseDecision(GameState s,MarvelChampions.Local.Engine.Acknowledgment a)
    {
        var d=Decision(s);d["decisionId"]=a.Id;d["decisionType"]="VillainPhaseStep";d["prompt"]=a.Message;
        d["villainPhaseStepType"]=a.Kind switch {"EncounterCard"=>"DealEncounterCard","EncounterComplete" or "EncounterSchemeComplete"=>"EncounterCardRevealed","GameStep" or "MinionComplete"=>"MinionActivates",_=>"VillainActivates"};
        d["villainPhaseStepDetails"]=a.Message;
        d["revealedEncounterCards"]=Array((a.Kind=="EncounterSchemeComplete"?(s.EncounterReveals.Count>1?s.EncounterReveals:Enumerable.Empty<string>()):a.Kind=="SchemeComplete"?Enumerable.Empty<string>():a.Cards).Select(id=>new {cardId=s.Cards[id].DefinitionId,uniqueId=id,name=engine.Definition(s,id).Name,cardType=engine.Definition(s,id).Type=="side_scheme"?"SideScheme":Title(engine.Definition(s,id).Type),imageUrl=Art(s.Cards[id].DefinitionId),wasCancelled=false}));
        d["villainPhaseBoostCards"]=a.Kind=="BoostReveal"?BoostCards(s):a.Kind=="SchemeComplete"||a.Kind=="EncounterSchemeComplete"&&s.EncounterReveals.Count<=1?BoostCards(s,a.Cards):new JsonArray();return d;
    }
    private JsonObject DefenderDecision(GameState s)
    {
        var a=s.Activation!;var current=s.CurrentPlayer;var d=Decision(s);d["decisionId"]=a.Id;d["decisionType"]="DefendDecision";d["ownerPlayerNumber"]=s.CurrentPlayer+1;
        d["prompt"]=a.TargetId!=s.Player.IdentityId?$"{engine.DisplayName(s,a.TargetId)} is being attacked. Choose a defender or let that ally take the hit.":"Choose a defender or take the hit.";d["attackerUniqueId"]=a.EnemyId;d["attackerName"]=engine.Definition(s,a.EnemyId).Name;d["incomingDamage"]=a.Amount;d["pendingBoostCount"]=a.DefenderSelected?0:a.BoostIds.Count;d["defenderSelected"]=a.DefenderSelected;d["boostIconsMax"]=a.DefenderSelected?0:s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.Boost]).Select(id=>engine.Definition(s,id).Boost).DefaultIfEmpty().Max();
        if (a.AwaitingDefender && a.DefenderId != null)
        {
            d["attackAlreadyDefended"] = true;
            d["prompt"] = "Already defended. Use your hero’s basic defense as well?";
        }
        d["attackSourceName"]=a.EncounterCardId is {} cause?engine.Definition(s,cause).Name:null;
        if(a.EncounterCardId is {} trigger&&engine.Definition(s,trigger).Type=="treachery"){d["attackTriggerKind"]="Treachery";d["attackerName"]=engine.Definition(s,a.EnemyId).Name+" (from "+engine.Definition(s,trigger).Name+")";}
        d["attackPiercing"]=engine.Piercing(s,a);
        d["attackedPlayerId"]=WireId(s,s.CurrentPlayer);
        // Another player's hero or ally may defend (M1.3): it is shown as theirs, with their hero's health and DEF.
        d["options"]=Array(engine.Defenders(s).Select(id=>{
            var owner=id=="none"?s.CurrentPlayer:Operations.PlayerIndex(s,s.Cards[id].ControllerId??s.Cards[id].OwnerId)??s.CurrentPlayer;
            return Operations.AsPlayer(s,owner,()=>{
            var hero=id==s.Player.IdentityId;var none=id=="none";var other=owner!=current;
            // Taking the hit leaves it on the original target, which can be an ally.
            var target=none?a.TargetId:id;
            var identity=target==s.Player.IdentityId;
            var health=identity?s.Player.Health:MaxHp(s,target)-s.Cards[target].Damage;
            return new {id=hero&&!other?"identity":none?"no_defend":id,defenderId="",name=none?"Take the hit":engine.Definition(s,id).Name,defenderName=none?"Take the hit":engine.Definition(s,id).Name,
                type=none?"None":hero?"Identity":"Ally",defenderType=none?"None":hero?"Identity":"Ally",health,currentHealth=health,maxHealth=identity?s.Player.MaxHealth:MaxHp(s,target),
                defense=hero?engine.Value(s,id,Stat.Defense):0,defenseValue=hero?engine.Value(s,id,Stat.Defense):0,hasTough=(identity?s.Player.Status:s.Cards[target].Status).Tough>0,canDefend=true,ownerPlayerNumber=owner+1,ownerName=$"Player {owner+1}",isOtherPlayer=other,imageUrl=none?(string?)null:Art(s.Cards[id].DefinitionId)};});
        }));return d;
    }
    // Each seat's board from that player's own view (local multiplayer, M1.2): "your" cards are theirs.
    private JsonObject PlayerDto(GameState s,int index,int shownDealt)
    {
        var current=s.CurrentPlayer;s.CurrentPlayer=index;
        try
        {
        var hero=s.Player.Form==Form.Hero;var identity=engine.Identity(s);var status=s.Player.Status;
        var setup=index==0?s.Setup:s.Setup.ForSeat(s.Setup.Seats![index-1]);
        var aspect=setup.DeckList?.Aspect??engine.Catalog.Decks[setup.Deck].Aspect;
        var player=Obj(new {
            identityModeLabel=hero&&identity.SecondHeroFace is not null?engine.FormMode(s.Cards[s.Player.IdentityId].DefinitionId):null,
            heroTitle=$"{engine.Catalog.Definitions[identity.HeroFace].Name} ({engine.Catalog.Definitions[identity.AlterEgoFace].Name})",
            aspect=string.IsNullOrEmpty(aspect)?"basic":aspect.Split('/')[0],
            playerId=WireId(s,index),playerName=s.Setup.IsBotSeat(index)?"Computer":$"Player {index+1}",heroName=engine.DisplayName(s,s.Player.IdentityId),playerNumber=index+1,isActivePlayer=s.Players.Count>1?index==current:s.Phase==Phase.Player,isEliminated=s.Player.Eliminated,
            identityCardId=s.Cards[s.Player.IdentityId].DefinitionId,identityUniqueId=s.Player.IdentityId,isHeroForm=hero,isTextBoxBlanked=GameEngine.TextBlanked(s,s.Player.IdentityId),
            health=s.Player.Health,maxHealth=s.Player.MaxHealth,attack=hero?engine.Value(s,s.Player.IdentityId,Stat.Attack):0,thwart=hero?engine.ThwartValue(s):0,defense=hero?engine.Value(s,s.Player.IdentityId,Stat.Defense):0,recovery=engine.IdentityRecovery(s),handSize=engine.HandSize(s),
            ready=s.Cards[s.Player.IdentityId].Ready||s.Activation is {BoostIds.Count:0}&&s.Activation.DefenderId==s.Player.IdentityId&&s.Window?.Kind==WindowKind.AttackDamage,stunned=status.Stunned>0,confused=status.Confused>0,tough=status.Tough>0,
            stunnedCount=status.StunCards,confusedCount=status.ConfuseCards,toughCount=status.Tough,toughStacks=GameEngine.FriendlyToughLimit(s,s.Player.IdentityId)>1,weakened=false,empowered=false,retaliate=0,
            activeKeywords=CharacterActiveKeywords(s,s.Player.IdentityId),threat=0,tokens=s.Cards[s.Player.IdentityId].Counters.Where(c=>c.Value>0&&c.Key is "growth" or "vengeance" or "ammo" or "progress" or "toon" or "charge").Select(c=>(object)new{type=Title(c.Key),count=c.Value}).ToArray(),isConnected=true,canChangeForm=GameEngine.CanChangeForm(s),
            heroImageUrl=Art(hero?s.Cards[s.Player.IdentityId].DefinitionId:identity.HeroFace),alterEgoImageUrl=Art(identity.AlterEgoFace),identityHasThirdForm=identity.SecondHeroFace is not null,identityAttachments=System.Array.Empty<object>(),obligations=System.Array.Empty<object>(),
            deckCount=s.Zones[Zone.PlayerDeck].Count,discardCount=s.Zones[Zone.PlayerDiscard].Count,handCount=s.Zones[Zone.Hand].Count,dealtEncounterCount=s.Players.Count>1?s.Zones[Zone.DealtEncounter].Count(c=>s.Cards[c].AssignedTo==s.Player.Id):shownDealt,
            invocationDeckCount=s.Zones[Zone.InvocationDeck].Count,invocationDiscardCount=s.Zones[Zone.InvocationDiscard].Count,senseDeckCount=0,weatherDeckCount=s.Zones[Zone.WeatherDeck].Count,revealedTopCardPlayable=false,availableResourceAbilities=System.Array.Empty<object>()
        });
        foreach(var (key,zone) in new[]{("hand",Zone.Hand),("discardPile",Zone.PlayerDiscard),("allies",Zone.Allies),("supports",Zone.Supports),("upgrades",Zone.Upgrades)})player[key]=Cards(s,zone);
        // Encounter environments (Ebony Maw's Spells, C10.1 included) are not supports: they belong in the shared
        // Environment list beside the side schemes, which Board projects at root["environments"] with the owner's name.
        // The I9 client lists what is left in the deck ("in name order, not draw order"); the order would give away the
        // next draws, so the deck goes by name, then by card code and ID.
        // Encounter cards in the deck (Mysterio) are listed first, masked, so their place in the name order names none of them.
        player["deck"]=new JsonArray(s.Zones[Zone.PlayerDeck].OrderBy(id=>s.Cards[id].OwnerId=="encounter"?0:1).ThenBy(id=>s.Cards[id].OwnerId=="encounter"?"":engine.Definition(s,id).Name,StringComparer.Ordinal).ThenBy(id=>s.Cards[id].OwnerId=="encounter"?"":s.Cards[id].DefinitionId,StringComparer.Ordinal).ThenBy(id=>id,StringComparer.Ordinal).Select(id=>(JsonNode)Card(s,id)).ToArray());
        // The back of the deck's top card is not hidden (rulebook FAQ): an encounter card there shows as the "Top of deck" card.
        if(s.Zones[Zone.PlayerDeck].FirstOrDefault() is {} top && (s.Cards[top].OwnerId=="encounter" || engine.ShowsDeckTop(s)))
        {
            player["revealedTopCard"]=Card(s,top);
            player["revealedTopCardPlayable"]=s.Cards[top].OwnerId==s.Player.Id && engine.CanPlay(s,top,out _);
        }
        // Obligations in your play area (Kang's, the expert campaign's) show in the client's Obligations zone.
        var obligations=s.Zones[Zone.Supports].Where(id=>s.Cards[id].AttachedTo is null&&engine.Definition(s,id).Type=="obligation").ToHashSet();
        player["supports"]=new JsonArray(player["supports"]!.AsArray().Where(c=>!obligations.Contains(c!["uniqueId"]!.GetValue<string>())).Select(c=>c!.DeepClone()).ToArray());
        player["obligations"]=new JsonArray(obligations.Select(id=>(JsonNode)Card(s,id)).ToArray());
        // Encounter attachments on the identity (Counterspell, All Tied Up): "Attached to you".
        // Facedown encounter cards held beneath the identity (boost cards placed on it: Venom) show among them, masked.
        // Upgrades attached to the identity (SP//dr on the Suit, Warrior of the Great Web) are shown there too, not among the upgrades.
        player["identityAttachments"]=new JsonArray(s.Zones[Zone.Attachments].Concat(s.Zones[Zone.Captured]).Concat(s.Zones[Zone.Upgrades]).Where(id=>s.Cards[id].AttachedTo==s.Player.IdentityId).Select(id=>(JsonNode)Card(s,id)).ToArray());
        // The Invocation deck: the client shows index 0 as the faceup top card, from the end of the
        // mulligan (FFG ruling); the rest follow by name, so their order stays hidden.
        if(s.Zones[Zone.WeatherDeck].Count>0 && s.Phase!=Phase.Mulligan)
            player["weatherDeck"]=new JsonArray(s.Zones[Zone.WeatherDeck].OrderBy(id=>engine.Definition(s,id).Name,StringComparer.Ordinal).Select(id=>(JsonNode)Card(s,id)).ToArray());
        var invocation=s.Zones[Zone.InvocationDeck];
        player["invocationDeck"]=s.Phase==Phase.Mulligan||invocation.Count==0?new JsonArray():new JsonArray(invocation.Take(1).Concat(invocation.Skip(1).OrderBy(id=>engine.Definition(s,id).Name,StringComparer.Ordinal)).Select(id=>(JsonNode)Card(s,id)).ToArray());
        player["invocationDiscards"]=Cards(s,Zone.InvocationDiscard);
        // HandPayment finds its target only in Hand. A phantom renders the recruited ally
        // without adding it to the engine hand or allowing it to be spent as a resource.
        var phantomCards=engine.DiscardPlayCards(s).Concat(s.Payment is {} pmt&&(pmt.FromDeckTop||s.Zones[Zone.PlayerDiscard].Contains(pmt.CardId)||s.Zones[Zone.Captured].Contains(pmt.CardId)||s.Zones[Zone.SetAside].Contains(pmt.CardId))?new[]{pmt.CardId}:System.Array.Empty<string>()).Distinct();
        foreach(var id in phantomCards)
        {
            var phantom=Card(s,id);phantom["isPhantom"]=true;
            // A card of yours held facedown and playable as if in hand (George Stacy's events): you know it, so its face shows.
            if(s.Cards[id].Zone==Zone.Captured&&s.Cards[id].OwnerId==s.Player.Id){phantom["faceUp"]=true;phantom["imageUrl"]=Art(s,id);phantom["type"]=Title(engine.Definition(s,id).Type);}
            player["hand"]!.AsArray().Add(phantom);
        }
        // What each source generates right now; a source can generate several resources (Pepper Potts).
        var generated=engine.ResourceAbilities(s,s.Payment?.CardId??engine.WindowOptions(s).FirstOrDefault(o=>o.FromHand)?.CardId).GroupBy(a=>a.Id).ToDictionary(g=>g.Key,g=>g.GroupBy(a=>a.Symbol).Select(x=>(Symbol:x.Key,Amount:x.Count())).ToList());
        var available=generated.Keys.ToHashSet();
        // Every resource ability source (identity face or card in play), whether or not it is usable now.
        // The new tally accepts each additional symbol with its full amount. Do not also count the legacy extra type.
        // A source whose resources are spent one at a time (Spider-Ham's toon counters) is one entry per resource, told apart by
        // the client's AbilityKey ("card#n"), which the payment sends back.
        var localResources=s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Attachments]).Concat(s.Zones[Zone.Environments]).Prepend(s.Player.IdentityId);
        var sharedSupports=generated.Keys.Select(GameEngine.ResourceCard).Where(id=>s.Cards[id].Zone is Zone.Supports or Zone.Allies);
        player["availableResourceAbilities"]=Array(localResources.Union(sharedSupports)
            .Select(id=>(id,info:engine.Presentation(s.Cards[id].DefinitionId).ResourceAbility)).Where(x=>x.info is not null)
            .SelectMany(x=>engine.SpendsResourcesSeparately(s,x.id)&&generated.Keys.Where(k=>GameEngine.ResourceCard(k)==x.id&&k!=x.id).ToList() is {Count:>0} keys?keys.Select(k=>(x.id,x.info,key:(string?)k)):[(x.id,x.info,key:null)])
            .Select(x=>{var (id,info,key)=x;var identityCard=id==s.Player.IdentityId;var uses=engine.Definition(s,id).Rules.Get(Keyword.Uses)?.Detail;var source=key??id;var ability=new {
            sourceCardUniqueId=id,sourceCardId=Code(s,id),sourceCardName=engine.DisplayName(s,id),
            sourceCardType=identityCard?"Identity":Title(engine.Definition(s,id).Type),resourceType=generated.TryGetValue(source,out var now)?now[0].Symbol:info!.Symbol,amount=now?[0].Amount??1,
            extraResources=now?.Skip(1).Select(r=>new {symbol=r.Symbol,amount=r.Amount}).ToArray()??[],available=available.Contains(source),imageUrl=Art(s.Cards[id].DefinitionId),
            description=info!.Description,unavailableReason=available.Contains(source)?null:info.UnavailableReason,
            isExhausted=!identityCard&&!s.Cards[id].Ready,usesRemaining=uses is null?(int?)null:s.Cards[id].Counters.GetValueOrDefault(uses),requiresAspectCard=false,overpayOnly=false
        };return key is null?(object)ability:new {ability.sourceCardUniqueId,ability.sourceCardId,ability.sourceCardName,ability.sourceCardType,ability.resourceType,ability.amount,ability.extraResources,ability.available,ability.imageUrl,ability.description,ability.unavailableReason,ability.isExhausted,ability.usesRemaining,ability.requiresAspectCard,ability.overpayOnly,abilityKey=key};}));
        player["topOfDiscard"]=s.Zones[Zone.PlayerDiscard].Count>0?new JsonArray(Card(s,s.Zones[Zone.PlayerDiscard][^1])):null;
        // The game area this player is in (M1.5): 0 for the central one, as live sends before separate areas exist.
        player["gameAreaId"]=s.Player.Area is {} area?area+1:0;
        return player;
        }
        finally{s.CurrentPlayer=current;}
    }
    // The client's player id: the engine's for a solo game, "local_1" to "local_4" for local multiplayer (live server).
    public static string WireId(GameState s,int index)=>s.Players.Count>1?$"local_{index+1}":s.Players[index].Id;
    public JsonElement Snapshot(GameState s) => Snapshot(s, 0);
    // Only the direct undo reply reports a step. Rejoins and subsequent state reads are neutral.
    internal JsonElement Snapshot(GameState s, int undoneSteps)
    {
        var root=Board(s,undoneSteps);
        root["beats"]=Playback(s,root);
        return JsonSerializer.SerializeToElement(root);
    }

    private JsonObject Board(GameState s, int undoneSteps)
    {
        var hero=s.Player.Form==Form.Hero;var identity=engine.Identity(s);
        // Match the observed client's pile counters while keeping in-flight cards out of engine reshuffles.
        var pendingBoost=s.Activation?.AwaitingDefender==true?s.Zones[Zone.Boost]:new List<string>();
        var shownBoost=s.Acknowledgment?.Kind=="BoostReveal"?s.Zones[Zone.Boost]:new List<string>();
        // The encounter deck being dealt from: the active villain's own deck, or the shared one.
        var deck=GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).ToList();
        var shownDealt=s.Zones[Zone.DealtEncounter].Count+s.Cards.Values.Count(c=>c.Counters.ContainsKey("dealt-reveal"));
        // The first villain in activation order stays in the main villain slot; the others are
        // AdditionalVillains, and IsActiveVillain marks the active counter.
        var shownVillains=GameEngine.VillainsInPlay(s).OrderBy(v=>v.Order).DefaultIfEmpty(s.Villain).ToList();
        var villain=Villain(s,shownVillains[0]);
        var schemes=MainSchemesDto(s);
        var phase=s.Phase switch {Phase.Mulligan=>"Mulligan Phase",Phase.Discard=>"Discard Phase",Phase.Villain or Phase.VillainBoundary=>"Villain Phase",Phase.GameOver=>"Game Over",_=>"Player Phase"};
        // The client treats zero as unsequenced. Undo creates a new revision too.
        var root=Obj(new {
            gameId=s.GameId,turnNumber=s.Turn,currentPhase=phase,activePlayerId=WireId(s,s.CurrentPlayer),gameOver=s.Phase==Phase.GameOver,result=s.Result,resultMessage=s.BoundaryReason??"",tutorialId=s.Setup.TutorialId,
            accelerationTokens=s.Counters.GetValueOrDefault("acceleration"),totalAccelerationThreat=engine.Acceleration(s),
            encounterDeckCount=deck.Count+pendingBoost.Count,encounterDiscardCount=s.Zones[Zone.EncounterDiscard].Count+shownBoost.Count,
            victoryDisplayCount=s.Zones[Zone.VictoryDisplay].Count,setAsideCount=s.Zones[Zone.SetAside].Count+s.Zones[Zone.MainSchemeDeck].Count,dealtEncounterCardsCount=shownDealt,dealtBoostCardsCount=s.Activation is {Attack:false}?s.Zones[Zone.Boost].Count:0,canPeekEncounterTop=GameEngine.EncounterTopVisible(s),
            currentPlayerNumber=s.CurrentPlayer+1,playerCount=s.Players.Count,firstPlayerNumber=s.FirstPlayer+1,isLocalMultiplayer=s.Players.Count>1&&!s.Setup.HasBots,viewerPlayerId=ViewerId(s),availableActionsAreByRequest=false,
            undoneSteps,undoHistory=s.UndoHistory.Select(step=>new { description=step.Description,seat=step.Seat,blockedReason=(string?)null }),
            canUndo=s.UndoDescription is not null,undoDescription=s.UndoDescription,undoBlockedReason=s.UndoDescription is not null?null:s.Phase==Phase.GameOver?"Finished games cannot be undone.":"No action to undo.",pendingAcknowledgment=(object?)null,
            pendingUpgradePayment=(object?)null,gameStats=GameStats(s),altArt=(object?)null,localRevision=s.Revision,stateSequence=s.Revision+1,
            iconSources=new {
                crisis=s.Zones[Zone.SideSchemes].Concat(s.Zones[Zone.Attachments]).Where(id=>engine.Definition(s,id).Crisis>0),
                hazard=engine.HazardSources(s).Select(x=>x.Id).Distinct(),
                acceleration=engine.AccelerationSources(s).Select(x=>x.Id).Distinct(),
                amplify=engine.AmplifySources(s).Select(x=>x.Id)
            },
            textBlankedCardIds=s.Cards.Values.Where(c=>c.Zone is Zone.Identity or Zone.Allies or Zone.Supports or Zone.Upgrades
                or Zone.Villain or Zone.Minions or Zone.Attachments or Zone.SideSchemes or Zone.MainScheme or Zone.Environments)
                .Where(c=>c.FacedownSourceId is null&&!c.Counters.ContainsKey(GameEngine.FacedownCounter)&&GameEngine.TextBlanked(s,c.Id)).Select(c=>c.Id),
            collectionCount=s.Zones[Zone.Collection].Count,infinityStoneDeckCount=0,infinityStoneDiscardCount=0,holdingCellDeckCount=s.Counters.GetValueOrDefault("holding-cell-deck")
        });
        // Sector Scan: the encounter deck's top card, sent only while a player may look at it.
        if(GameEngine.VisibleEncounterTop(s) is {} top)root["topEncounterCard"]=Card(s,top);
        foreach(var key in new[]{"additionalVillains","sideSchemes","minions","environments","collection","infinityStoneDeck","infinityStoneDiscard","victoryDisplay","obligations","revealedBoostCards","debugSearchResults"})root[key]=new JsonArray();
        // Active keywords: printed or gained (The Sentinel Factory: "Each SENTINEL minion gains guard").
        root["minions"]=new JsonArray(s.Zones[Zone.Minions].Select(id=>{
            var c=s.Cards[id];var d=engine.Definition(s,id);
            var minion=Obj(new {uniqueId=id,minionId=d.Id,name=d.Name,health=MaxHp(s,id)-c.Damage,maxHealth=MaxHp(s,id),attack=engine.Value(s,id,Stat.Attack),scheme=engine.Value(s,id,Stat.Scheme),
                stunned=c.Status.Stunned>0,confused=c.Status.Confused>0,tough=c.Status.Tough>0,stunnedCount=c.Status.StunCards,confusedCount=c.Status.ConfuseCards,toughCount=c.Status.Tough,
                engagedWithPlayerId=WireId(s,s.Players.IndexOf(GameEngine.EngagedPlayer(s,id))),imageUrl=Art(s,id),keywords=d.Rules.Keywords.Select(k=>k.Kind.ToString()).ToArray(),activeKeywords=CharacterActiveKeywords(s,id),retaliate=engine.KeywordValue(s,id,Keyword.Retaliate),tokens=s.Cards[id].Counters.Where(c=>c.Value>0&&!IsHiddenCounter(c.Key)).Select(c=>(object)new{type=Title(c.Key),count=c.Value}).ToArray()});
            minion["hasActionAbility"]=engine.CanUseAbility(s,id);minion["attachments"]=AttachedCards(s,id);return (JsonNode)minion;
        }).ToArray());
        // Environments render in the client's Environment list beside the side schemes (as live does). A Spell that enters a
        // player's play area (Ebony Maw, C10.1) is assigned to that player, so in multiplayer it carries the owner's name.
        root["environments"]=new JsonArray(s.Zones[Zone.Environments].Where(id=>s.Cards[id].AttachedTo is null).Select(id=>{var card=Card(s,id);if(s.Players.Count>1&&s.Cards[id].AssignedTo is {} assigned&&s.Players.FindIndex(p=>p.Id==assigned) is var owner and >=0)card["ownerName"]=engine.Definition(s,s.Players[owner].IdentityId).Name;return (JsonNode)card;}).ToArray());
        // The Collection and the victory display (C8.2): out-of-play areas shared by all players, faceup.
        root["collection"]=Cards(s,Zone.Collection);root["victoryDisplay"]=Cards(s,Zone.VictoryDisplay);
        if (s.Evidence is { } dossier)
        {
            // Derive the public grid from the catalog. Never iterate either shuffled envelope here.
            var rows=engine.Catalog.Definitions.Values.Where(d=>d.Type.StartsWith("evidence_",StringComparison.Ordinal))
                .OrderBy(d=>d.Id,StringComparer.Ordinal).GroupBy(d=>d.Type).Select(group=>new {
                    category=Title(group.Key["evidence_".Length..]),
                    items=group.Select(d=>new {name=d.Name,cardId=d.Id,imageUrl=Art(d.Id),ruledOut=dossier.RuledOut.Contains(d.Id)})
                });
            root["evidence"]=Obj(new {aimSealed=dossier.MoleName==null?dossier.Sealed.Count:0,
                shieldRemaining=dossier.Remaining.Count,rows,moleName=dossier.MoleName});
        }
        root["sideSchemes"]=SideSchemesDto(s);
        root["gameAreas"]=GameAreas(s);
        root["additionalVillains"]=new JsonArray(shownVillains.Skip(1).Select(v=>(JsonNode)Villain(s,v)).ToArray());
        // Each villain's own encounter deck by villain name (read by the client's debug sheet).
        root["villainEncounterDecks"]=new JsonObject(GameEngine.VillainsInPlay(s).Where(v=>v.Pile is not null).Select(v=>KeyValuePair.Create(engine.DisplayName(s,v.CardId),
            (JsonNode?)new JsonArray(GameEngine.EncounterPile(s,Zone.EncounterDeck,v.Pile).Select(id=>(JsonNode)Card(s,id)).ToArray()))));
        root["byRequestActionsBySeat"]=new JsonObject();
        root["villain"]=villain;root["mainSchemes"]=schemes;root["players"]=new JsonObject(Enumerable.Range(0,s.Players.Count).Select(i=>KeyValuePair.Create(WireId(s,i),(JsonNode?)PlayerDto(s,i,shownDealt))));
        root["encounterDeck"]=new JsonArray(pendingBoost.Concat(deck).Select(id=>(JsonNode)Card(s,id)).ToArray());root["encounterDiscard"]=new JsonArray(s.Zones[Zone.EncounterDiscard].Concat(shownBoost).Reverse().Select(id=>(JsonNode)Card(s,id)).ToArray());
        // The set-aside kits filed apart from the nemesis sets (Iceman's Frostbite): their own piles, by set name.
        var kitSets=engine.Catalog.Identities.Values.Select(i=>i.SetAsideSet).OfType<string>().ToHashSet();
        root["setAside"]=new JsonArray(new JsonNode?[]{
            // A villain deck (Mansion Attack) is facedown and shuffled: a spoiler group, in no telling order.
            engine.Catalog.Scenarios[s.Setup.Scenario].VillainDeck
                ?new JsonObject{["label"]="Villain Deck",["isSpoiler"]=true,["cards"]=new JsonArray(s.Zones[Zone.SetAside].Where(id=>engine.Definition(s,id).Type is ("villain" or "leader")&&!engine.Presentation(s.Cards[id].DefinitionId).ConcealSetAside).OrderBy(id=>engine.Definition(s,id).Id,StringComparer.Ordinal).Select(id=>(JsonNode)Card(s,id)).ToArray())}
                :new JsonObject{["label"]="Villain Stages",["isSpoiler"]=false,["cards"]=new JsonArray(s.Zones[Zone.SetAside].Where(id=>engine.Definition(s,id).Type is ("villain" or "leader")&&!engine.Presentation(s.Cards[id].DefinitionId).ConcealSetAside).Select(id=>(JsonNode)Card(s,id)).ToArray())},
            // Live lists later main scheme stages only when the scenario has some (not for a single-stage main scheme).
            s.Zones[Zone.MainSchemeDeck].Count==0?null:new JsonObject{["label"]="Main Scheme Stages",["isSpoiler"]=true,["cards"]=new JsonArray(s.Zones[Zone.MainSchemeDeck].Select(id=>(JsonNode)StageCard(s,id)).ToArray())},
            new JsonObject{["label"]="Nemesis Set",["isSpoiler"]=false,["cards"]=new JsonArray(s.Zones[Zone.SetAside].Where(id=>engine.Definition(s,id).Type is not ("villain" or "leader")&&engine.SetAsidePile(s,id) is null&&!kitSets.Contains(engine.Definition(s,id).SetCode)).OrderBy(id=>engine.Definition(s,id).Type=="minion"?0:1).Select(id=>(JsonNode)Card(s,id)).ToArray())}}
            // A character's set-aside kit (Iceman's Frostbite): its own pile per set, labelled with the set name; not part of the nemesis set.
            .Concat(s.Zones[Zone.SetAside].Where(id=>kitSets.Contains(engine.Definition(s,id).SetCode)).GroupBy(id=>engine.Definition(s,id).SetCode).Select(pile=>(JsonNode?)new JsonObject{["label"]=engine.Catalog.SetNames.GetValueOrDefault(pile.Key,pile.Key),["isSpoiler"]=false,["cards"]=new JsonArray(pile.Select(id=>(JsonNode)Card(s,id)).ToArray())}))
            // Set-aside piles of their own (C10.3: the Infinity Stone deck, facedown, and its discard pile), in pile order.
            .Concat(s.Zones[Zone.SetAside].Where(id=>engine.SetAsidePile(s,id) is not null).GroupBy(id=>engine.SetAsidePile(s,id)!.Value).Select(pile=>(JsonNode?)new JsonObject{["label"]=pile.Key.Label,["isSpoiler"]=pile.Key.Facedown,["cards"]=new JsonArray(pile.Select(id=>(JsonNode)Card(s,id)).ToArray())}))
            .OfType<JsonNode>().ToArray());
        root["pendingDecision"]=s.Window is not null?InterruptDecision(s):IsOfferedAbility(s)?OfferedAbilityDecision(s):s.Decision?.Continuation==EffectKind.Interrogation?RoomDecision(s):s.Decision is not null||s.Phase==Phase.Mulligan?Decision(s):s.Activation?.AwaitingDefender==true||s.Acknowledgment?.Kind=="BoostReveal"&&s.Activation?.Attack==true?DefenderDecision(s):s.Acknowledgment is {Kind:not ("PlayerDiscard" or "ForcedInterrupt" or "EncounterCardDealt")} ack?PhaseDecision(s,ack):null;
        if(s.Acknowledgment is {Kind:"PlayerDiscard"} discard)
            root["pendingAcknowledgment"]=Obj(new{acknowledgmentId=discard.Id,acknowledgmentType="EncounterDiscard",title=discard.Message,message="From the top of your deck, in order:",cards=discard.Cards.Select((id,i)=>new{cardId=s.Cards[id].DefinitionId,name=engine.Definition(s,id).Name,type=Title(engine.Definition(s,id).Type),imageUrl=Art(s.Cards[id].DefinitionId),resultText="#"+(i+1),resultType="discard"})});
        if(s.Acknowledgment is {Kind:"ForcedInterrupt" or "EncounterCardDealt"} forced)
            root["pendingAcknowledgment"]=Obj(new{acknowledgmentId=forced.Id,acknowledgmentType=forced.Kind,title=forced.Message.StartsWith("Stunned")?"Stunned":forced.Cards.Count>0?engine.Definition(s,forced.Cards[0]).Name:forced.Message,message=forced.Message,cards=(object?)null});
        root["revealedBoostCards"]=s.Acknowledgment?.Kind=="BoostReveal"?BoostCards(s):new JsonArray();
        root["pendingCardPayment"]=s.Payment is { } payment?Obj(new{cardUniqueId=payment.CardId,cardId=s.Cards[payment.CardId].DefinitionId,cardName=(payment.Ability?engine.PaidAbilityName(s,payment.CardId):null)??engine.Definition(s,payment.CardId).Name,originalCost=payment.Ability?payment.Cost:Math.Max(0,engine.Definition(s,payment.CardId).Cost),currentCost=payment.Cost,targetCardId=payment.TargetId,imageUrl=Art(s.Cards[payment.CardId].DefinitionId),
            variableCost=payment.Variable||!payment.Ability&&engine.Presentation(s.Cards[payment.CardId].DefinitionId).VariableCost,canOverpay=payment.Variable||!payment.Ability&&engine.Presentation(s.Cards[payment.CardId].DefinitionId).CanOverpay,requirement=payment.Ability?Requirement(payment.Required,payment.Cost):System.Array.Empty<string>(),
            // RR Alliance (C11.2): in a local multiplayer game the client then offers the other seats' hand cards and resource abilities.
            alliance=!payment.Ability&&(engine.AllianceHelpers(s,payment.CardId).Count>0||engine.SharedHandResources(s).Count>0),payerPlayerNumber=s.CurrentPlayer+1}):null;
        if(s.Payment is {Ability:false} restricted&&engine.RequiredPlaySymbol(s,restricted.CardId) is {} only)root["pendingCardPayment"]!["localRequired"]=only;
        // Local-only (the frozen client ignores it): the symbol a "spend X" payment counts, so the
        // client patch can show X while resources are picked.
        if(engine.SpendXSymbol(s) is {} spendX&&root["pendingCardPayment"] is JsonObject pending)pending["localSpendX"]=spendX;
        root["availableActions"]=Array(engine.LegalActions(s).Where(a=>a.Kind is not(CommandKind.Choose or CommandKind.CancelPayment)).Select(a=>new{
            actionType=a.Kind switch {CommandKind.InitiatePlay=>"PlayCard",CommandKind.EndTurn=>"Pass",_=>a.Kind.ToString()},sourceCardId=a.Kind==CommandKind.UseAbility&&a.SourceId==s.Player.IdentityId?s.Cards[s.Player.IdentityId].DefinitionId:a.SourceId,sourceCardName=a.SourceId is null?null:engine.Definition(s,a.SourceId).Name,
            description=a.Kind==CommandKind.InitiatePlay?"Play "+engine.Definition(s,a.SourceId!).Name:a.Description??a.Kind.ToString(),abilityIndex=a.AbilityIndex,
            requiresTarget=a.Targets is {Count:>0},validTargets=a.Kind==CommandKind.ChangeForm?null:a.Targets,targetOptions=a.Kind==CommandKind.ChangeForm?FormOptions(a.Targets):a.Targets?.Select(t=>(object)new{targetId=t,label=engine.Definition(s,t).Name,name=engine.Definition(s,t).Name}),
            resourceCost=a.SourceId is null?(int?)null:engine.Definition(s,a.SourceId).Cost,isEnabled=true}));
        if(s.Mission is {} mission)root["mission"]=Mission(s,mission);
        root["recentLog"]=Array(s.Events.TakeLast(40).Select(e=>new{timestamp=DateTime.UnixEpoch.AddSeconds(e.Sequence).ToString("O"),turnNumber=s.Turn,phase,actionType=e.Kind,actorPlayerId=s.Player.Id,message=e.Message,details=(object?)null}));
        root["narration"]=Obj(new{currentAction=s.Events.LastOrDefault()?.Message,currentActionDetail=(string?)null,currentPhase=phase,currentStep=(string?)null,
            recentEvents=s.Events.TakeLast(10).Select(e=>new{type="AbilityUsed",description=e.Message,cardName=e.SourceId is null?null:engine.Definition(s,e.SourceId).Name,cardId=e.SourceId,turn=s.Turn,isMajor=false})});
        return root;
    }
    // A three-sided identity's form choice (Ant-Man): the client offers each option by its name (live TargetOptionDto).
    private IEnumerable<object>? FormOptions(List<string>? faces)=>faces?.Select(f=>(object)new{targetId=f,targetName=engine.FormLabel(f),targetType="Form",health=(int?)null,maxHealth=(int?)null,threat=(int?)null});
    // Every main scheme in play (two in Tower Defense, C10.2), in stage order.
    private JsonArray MainSchemesDto(GameState s)=>new(GameEngine.MainSchemes(s).OrderBy(m=>s.Cards[m.CardId].DefinitionId,StringComparer.Ordinal).Select(m=>(JsonNode)MainSchemeDto(s,m)).ToArray());
    private JsonObject MainSchemeDto(GameState s,SchemeState m)=>Obj(new {schemeId=m.CardId,uniqueId=m.CardId,name=SchemeName(s,m.CardId),type="Main",threat=m.Threat,threatLimit=engine.MainSchemeLimit(s,m),
        canThwart=engine.SchemeTargets(s).Contains(m.CardId)&&(GameEngine.Gliderless(s,m)||!engine.Patrolled(s)),crisis=false,assault=false,accelerationIcons=0,amplifyIcons=engine.Definition(s,m.CardId).Amplify,imageUrl=Art(s.Cards[m.CardId].DefinitionId),attachedCards=AttachedCards(s,m.CardId),tokens=s.Cards[m.CardId].Counters.Where(c=>c.Value>0&&!IsHiddenCounter(c.Key)).Select(c=>new{type=Title(c.Key),count=c.Value}).Concat(GliderTokens(s,m)),canUseAbility=engine.CanUseAbility(s,m.CardId),stage=engine.Scenario(s).ShuffledMainSchemes?engine.Scenario(s).MainSchemeStages.Count-s.Zones[Zone.MainSchemeDeck].Count:engine.Scenario(s).SelectedStages(s.Setup).IndexOf(s.Cards[m.CardId].DefinitionId)+1,totalStages=engine.Scenario(s).MainSchemeStages.Count,isFinalStage=engine.CompletionLoses(s,m.CardId)});
    // Venom Goblin: the glider counter on its scheme, and each scheme's own acceleration tokens, as typed tokens.
    private static IEnumerable<object> GliderTokens(GameState s,SchemeState m)
    {
        if(s.GliderlessMainSchemes is null)yield break;
        if(m==s.MainScheme)yield return new{type="Glider",count=1};
        if(s.Cards[m.CardId].Counters.GetValueOrDefault(GameEngine.SchemeAcceleration) is var tokens and >0)yield return new{type="Acceleration",count=tokens};
    }
    private JsonArray SideSchemesDto(GameState s)=>Array(s.Zones[Zone.SideSchemes].Select(id=>new {schemeId=id,uniqueId=id,name=engine.Definition(s,id).Name,type="Side",threat=s.Cards[id].Counters.GetValueOrDefault("threat"),
        canThwart=engine.SchemeTargets(s).Contains(id),crisis=engine.Definition(s,id).Crisis>0,accelerationIcons=engine.Definition(s,id).Acceleration,amplifyIcons=engine.Definition(s,id).Amplify,canUseAbility=engine.CanUseAbility(s,id),assault=false /* observed DTO flag; engine still applies printed hazard */,imageUrl=Art(s.Cards[id].DefinitionId),attachedCards=s.Zones[Zone.Captured].Where(c=>s.Cards[c].AttachedTo==id).Select(c=>{var card=Card(s,c);card["type"]="Tucked";return card;})
            .Concat(s.Zones[Zone.Attachments].Where(c=>s.Cards[c].AttachedTo==id).Select(c=>Card(s,c))),tokens=System.Array.Empty<object>()}));
    // Separate game areas (M1.5, Kang): the client's GameAreaDto list, its game area strip. The table is the central area
    // (stage 2B); each other area is projected as one of its players sees it. None while there is only one area.
    private JsonArray GameAreas(GameState s)
    {
        if(s.Areas is not {} areas)return new JsonArray();
        var list=new List<JsonNode>();var current=s.CurrentPlayer;
        JsonObject Area(int id,string label,bool table,int player,int? area)
        {
            var keep=s.Players[player].Area;s.CurrentPlayer=player;s.Players[player].Area=area;
            try
            {
                var shown=GameEngine.VillainsInPlay(s).OrderBy(v=>v.Order).FirstOrDefault()??s.Villains.FirstOrDefault();
                var dto=Obj(new {id,label,isTable=table,seatNumbers=s.Players.Select((p,i)=>(p,i)).Where(x=>x.p.Area==area).Select(x=>x.i+1).ToArray(),
                    accelerationTokens=table?s.Counters.GetValueOrDefault("kang:held-acceleration")+s.Counters.GetValueOrDefault("acceleration"):0});
                dto["villain"]=shown is null?null:Villain(s,shown);dto["mainSchemes"]=MainSchemesDto(s);dto["sideSchemes"]=SideSchemesDto(s);
                return dto;
            }
            finally{s.Players[player].Area=keep;s.CurrentPlayer=current;}
        }
        list.Add(Area(0,engine.Definition(s,s.StoredMainScheme.CardId).Name,true,current,null));
        for(var i=0;i<areas.Count;i++)
            if(!areas[i].Closed&&s.Players.FindIndex(p=>p.Area==i) is var player and >=0)list.Add(Area(i+1,engine.Definition(s,areas[i].MainScheme.CardId).Name,false,player,i));
        return new JsonArray(list.ToArray());
    }
    private JsonObject Villain(GameState s,EnemyState v)
    {
        var id=v.CardId;
        var villain=Obj(new {
            // Infinite HP renders as infinity. NoHitPoints would replace it with a dash.
            activationOrder=GameEngine.ActivationOrder(s,v),
            uniqueId=id,villainId=engine.DisplayName(s,id),name=engine.DisplayName(s,id),stage=engine.Definition(s,id).Stage switch { "I"=>1,"II"=>2,"III"=>3,"IV"=>4,_=>v.Stage },health=v.MaxHealth==GameEngine.InfiniteHitPoints?GameEngine.InfiniteHitPoints:v.Health,maxHealth=v.MaxHealth,attack=engine.VillainAttack(s,id),scheme=engine.Value(s,id,Stat.Scheme),
            stunned=v.Status.Stunned>0,confused=v.Status.Confused>0,tough=v.Status.Tough>0,
            stunnedCount=v.Status.StunCards,confusedCount=v.Status.ConfuseCards,toughCount=v.Status.Tough,weakened=false,empowered=false,retaliate=engine.KeywordValue(s,id,Keyword.Retaliate),
            tokens=s.Cards[id].Counters.Where(c=>c.Value>0&&!IsHiddenCounter(c.Key)).Select(c=>(object)new{type=Title(c.Key),count=c.Value}).ToArray(),attachments=System.Array.Empty<object>(),imageUrl=Art(s.Cards[id].DefinitionId),boostCardCount=s.Zones[Zone.Boost].Count(b=>s.Cards[b].AttachedTo==id),isActiveVillain=v==s.Villain,activeKeywords=CharacterActiveKeywords(s,id)
        });
        villain["attachments"]=AttachedCards(s,id);return villain;
    }
    // A main scheme stage not reached yet, by its setup (A) side as the live game lists it: "The Infinity Stone 2A".
    private JsonObject StageCard(GameState s,string id)
    {
        var card=Card(s,id);var code=s.Cards[id].DefinitionId;
        var front=engine.Scenario(s).MainSchemeStage1Options is null&&code.EndsWith('b')&&engine.Catalog.Definitions.TryGetValue(code[..^1]+"a",out var a)?a:engine.Definition(s,id);
        card["cardId"]=front.Id;card["name"]=(front.Name+" "+front.Stage).Trim();card["type"]="MainScheme";card["imageUrl"]=Art(front.Id);card["text"]=front.Text;card["abilityText"]=front.Text;
        return card;
    }
    // I9: the result screen's Stats tab, once the game is over. Each player is credited with the damage to villains and
    // minions and the threat removed from main and side schemes by cards they own, the attacks their characters defended
    // and the cards they played. Damage prevented is not tracked locally (0). No duration: the client then shows none.
    private object? GameStats(GameState s)
    {
        if(s.Phase!=Phase.GameOver)return null;
        string? Owner(string? id)=>id is not null&&s.Cards.TryGetValue(id,out var card)?card.OwnerId:null;
        string Type(string? id)=>id is not null&&s.Cards.ContainsKey(id)?engine.Definition(s,id).Type:"";
        var played=s.Events.Where(e=>e.Kind=="PlayCard"&&e.SourceId is not null&&s.Cards.ContainsKey(e.SourceId)).ToList();
        var players=s.Players.Select((p,i)=>{
            bool Mine(DomainEvent e)=>Owner(e.SourceId)==p.Id;
            var seat=i==0?new SeatSetup(s.Setup.Identity,s.Setup.Deck,s.Setup.DeckList):s.Setup.Seats![i-1];
            var aspects=(seat.DeckList?.Aspect??engine.Catalog.Decks[seat.Deck].Aspect).Split('/').Select(Title).ToArray();
            var hero=engine.Catalog.Definitions[engine.Catalog.Identities[seat.Identity].HeroFace].Name;
            var damage=s.Events.Where(e=>e.Kind=="Damage"&&Mine(e)).ToList();var thwart=s.Events.Where(e=>e.Kind=="Thwart"&&Mine(e)).ToList();
            var cards=played.Where(Mine).Select(e=>engine.Definition(s,e.SourceId!)).ToList();
            return new{playerNumber=i+1,heroName=hero,displayName=hero,aspectName=aspects[0],aspectNames=aspects,finalHeroHealth=p.Health,maxHeroHealth=p.MaxHealth,
                damageToVillains=damage.Where(e=>Type(e.TargetId)=="villain").Sum(e=>e.Amount),damageToMinions=damage.Where(e=>Type(e.TargetId)=="minion").Sum(e=>e.Amount),
                threatFromMainSchemes=thwart.Where(e=>Type(e.TargetId)=="main_scheme").Sum(e=>e.Amount),threatFromSideSchemes=thwart.Where(e=>Type(e.TargetId) is "side_scheme" or "player_side_scheme").Sum(e=>e.Amount),
                damagePrevented=0,attacksDefended=s.Stats?.GetValueOrDefault("attacksDefended:"+p.Id)??0,cardsPlayed=cards.Count,
                mostPlayedCards=cards.GroupBy(d=>d.Name).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key,StringComparer.Ordinal).Take(3).Select(g=>new{cardName=g.Key,count=g.Count(),cardType=Title(g.First().Type)}).ToArray()};
        }).ToList();
        var first=players[0];
        return new{gameId=s.GameId,result=s.Result??"",resultMessage=s.BoundaryReason??"",totalTurns=s.Turn,heroName=first.heroName,aspectName=first.aspectName,aspectNames=first.aspectNames,
            finalHeroHealth=first.finalHeroHealth,maxHeroHealth=first.maxHeroHealth,players,damageDealt=players.Sum(p=>p.damageToVillains+p.damageToMinions),
            threatRemoved=players.Sum(p=>p.threatFromMainSchemes+p.threatFromSideSchemes),villainName=engine.OpponentName(s),villainStage=s.Villain.Stage,villainHealth=s.Villain.Health,
            villainMaxHealth=s.Villain.MaxHealth,mainSchemeStage=engine.MainSchemeStageNumber(s),mainSchemeThreat=s.MainScheme.Threat,totalCardsPlayed=played.Count,
            timesDefended=s.Stats?.GetValueOrDefault("attacksDefended")??0,attacksUndefended=s.Stats?.GetValueOrDefault("attacksUndefended")??0};
    }
    private string SchemeName(GameState s,string id){var d=engine.Definition(s,id);return d.Name+" "+d.Stage;}
    public JsonElement Session(GameState s)
    {
        var identity=engine.Catalog.Identities[s.Setup.Identity];
        // An imported deck's Setup.Deck is its client deck reference (C4).
        var deck=s.Setup.DeckList is {} list?new{list.Name,list.Aspect,MarvelCdbDeckId=long.Parse(s.Setup.Deck,System.Globalization.CultureInfo.InvariantCulture)}
            :engine.Catalog.Decks[s.Setup.Deck] is var known?new{known.Name,known.Aspect,MarvelCdbDeckId=(long)known.MarvelCdbDeckId}:null!;
        var hero=engine.Catalog.Definitions[identity.HeroFace].Name;var alterEgo=engine.Catalog.Definitions[identity.AlterEgoFace].Name;var villain=engine.OpponentName(s);
        return JsonSerializer.SerializeToElement(new {
        id=s.GameId,name=hero+" vs "+villain,status=s.Phase==Phase.GameOver?2:1,maxPlayers=s.Players.Count,currentPlayerCount=s.Players.Count,villainName=villain,difficulty=Title(s.Setup.Difficulty),
        // The difficulty sets as the client names them, an alternative set by its own name ("Standard II", C11.3).
        modules=engine.Scenario(s).DifficultySets[s.Setup.Difficulty].Select(set=>engine.Catalog.AlternativeSets.FirstOrDefault(a=>a.Replaces==set&&s.Setup.AlternativeSets?.Contains(a.Set)==true) is {} alternative?engine.Catalog.SetNames.GetValueOrDefault(alternative.Set,alternative.Set):Title(set)).Concat((engine.Scenario(s).ClientFixedModules??[]).Concat(s.Setup.Modules).Select(m=>engine.Catalog.ClientModuleIds.GetValueOrDefault(m,m.Replace('_','-')))).ToArray(),
        hostUserId=s.Player.Id,hostDisplayName="Local Player",createdAt=DateTime.UnixEpoch,startedAt=DateTime.UnixEpoch,
        players=s.Players.Count==1?new[]{new{userId=s.Player.Id,displayName=alterEgo,playerNumber=1,heroName=alterEgo,deckName=deck.Name,isReady=true,isConnected=true,isHost=true,aspect=deck.Aspect,marvelCdbDeckId=deck.MarvelCdbDeckId}}
            // Local multiplayer: each seat with its identity and deck.
            :s.Players.Select((p,i)=>{var seat=i==0?new SeatSetup(s.Setup.Identity,s.Setup.Deck,s.Setup.DeckList):s.Setup.Seats![i-1];var name=engine.Catalog.Definitions[engine.Catalog.Identities[seat.Identity].AlterEgoFace].Name;
                var seatDeck=seat.DeckList is {} l?new{l.Name,l.Aspect,MarvelCdbDeckId=long.TryParse(seat.Deck,out var n)?n:0L}:new{engine.Catalog.Decks[seat.Deck].Name,engine.Catalog.Decks[seat.Deck].Aspect,MarvelCdbDeckId=(long)engine.Catalog.Decks[seat.Deck].MarvelCdbDeckId};
                var display=s.Setup.IsBotSeat(i)?$"{name} (computer)":name;
                return new{userId=WireId(s,i),displayName=display,playerNumber=i+1,heroName=name,deckName=seatDeck.Name,isReady=true,isConnected=true,isHost=i==0,aspect=seatDeck.Aspect,marvelCdbDeckId=seatDeck.MarvelCdbDeckId};}).ToArray(),
        joinCode=(string?)null,mainSchemeStage1=s.Setup.MainSchemeStage1,mainSchemeStage2=s.Setup.MainSchemeStage2,endeavorVtChallengeId=(string?)null,endeavorExpert=false,endeavorStandardTier=1,endeavorExpertTier=0,yourUserId=ViewerId(s)??s.Player.Id,lfgAvailable=false,lfgPosted=false,lfgWants=(object?)null
        });
    }
    // B1.6: in bot games, use BoardV2's online view with ViewerPlayerId pinned to a human seat
    // (switching only between human seats when 2+ humans play with bots, never to a bot seat).
    private static string? ViewerId(GameState s)
    {
        if (s.Players.Count == 1) return s.Player.Id;
        if (!s.Setup.HasBots) return null;
        if (!s.Setup.IsBotSeat(s.CurrentPlayer)) return WireId(s, s.CurrentPlayer);
        for (var i = 0; i < s.Players.Count; i++)
            if (!s.Players[i].Eliminated && !s.Setup.IsBotSeat(i)) return WireId(s, i);
        for (var i = 0; i < s.Players.Count; i++)
            if (!s.Setup.IsBotSeat(i)) return WireId(s, i);
        return WireId(s, 0);
    }
}
