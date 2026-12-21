using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.TricksterTakeover;

[Card("55004b","55005b")]
internal sealed class CharmReplacement : CardScript;

[Card("55004a","55005a")]
internal sealed class Sorceress : CardScript
{
    public override void SchemeSetup(GameEngine e,GameState s,string id)
    {
        var pool=s.Zones[Zone.SetAside].Where(c=>GameEngine.Script(s,c) is Gaze).ToList();
        // Keep instance ordering independent of the concealed backs.
        var faces=pool.Select(c=>s.Cards[c].DefinitionId).ToList();
        foreach(var player in s.Players)
        {
            var card=pool[0];pool.RemoveAt(0);
            var n=e.Rng.Next(s.Random,faces.Count);
            s.Cards[card]=s.Cards[card] with {DefinitionId=faces[n],AttachedTo=player.IdentityId};
            faces.RemoveAt(n);
            Move(s,card,Zone.Attachments);
        }
        foreach(var card in pool){s.Cards[card]=s.Cards[card] with {DefinitionId=faces[0]};faces.RemoveAt(0);}
    }
    public override void MainSchemeRevealed(GameEngine e,GameState s,string id)
    {
        if(s.Cards[id].DefinitionId!="55005b")return;
        if(s.Zones[Zone.Attachments].Any(c=>s.Cards[c].DefinitionId=="55016"))
            foreach(var p in s.Players.Where(p=>!p.Eliminated))p.Status.Stunned=1;
        else Enchantment.Find(e,s,id,"55016");
    }
}

[Card("55007a","55008a","55009a","55010a","55011a")]
internal sealed class Gaze : CardScript
{
    public override CardPresentation Presentation=>new(HiddenFront:"55007a");
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>
        s.Cards[source].AttachedTo==target ? ["Defiant"] : [];
}

[Card("55007b","55008b","55009b","55010b","55011b","55012","55013","55014")]
internal sealed class Enchantment : CardScript
{
    static bool Trance(GameState s,string id)=>s.Cards[id].DefinitionId.EndsWith('b');
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>
        Trance(s,source)&&s.Cards[source].AttachedTo==target ? ["Enthralled"] : [];
    public override string AttachmentTarget(GameEngine e,GameState s,string id)=>s.Player.IdentityId;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>e.Prepend(s,new Effect(EffectKind.RevealCard,id));
    internal static void Charm(GameEngine e,GameState s,string source)
    {
        var id=s.Zones[Zone.Attachments].FirstOrDefault(c=>s.Cards[c].AttachedTo==s.Player.IdentityId && GameEngine.Script(s,c) is Gaze);
        if(id==null)
        {
            if(e.HasTrait(s,s.Player.IdentityId,"Enthralled"))e.Prepend(s,new Effect(EffectKind.AddThreat,source,s.MainScheme.CardId,1));
            return;
        }
        var card=s.Cards[id];
        card.Counters["charm"]=card.Counters.GetValueOrDefault("charm")+1;
        if(card.Counters["charm"]<5)return;
        card.Counters.Remove("charm");
        s.Cards[id]=card with {DefinitionId=card.DefinitionId[..^1]+"b"};
        Emit(s,"Flip","Revealed "+e.Definition(s,id).Name+".",id);
        e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"flip"));
    }
    internal static void Pick(GameEngine e,GameState s,string id,string prompt,IEnumerable<string> cards,EffectKind kind,int amount=0)
    {
        var options=cards.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(kind,id,c,amount)})).ToList();
        if(options.Count>0)e.Pause(s,id,prompt,options);
    }
    internal static void Find(GameEngine e,GameState s,string id,string type,int top=0)
    {
        var deck=s.Zones[Zone.EncounterDeck];
        var cards=(top>0?deck.Take(top):deck.Concat(s.Zones[Zone.EncounterDiscard]).Where(c=>e.Definition(s,c).Type==type||s.Cards[c].DefinitionId==type)).ToList();
        Shuffle(s,Zone.EncounterDeck,e.Rng);
        if(cards.Count==1)e.Prepend(s,new Effect(EffectKind.RevealCard,cards[0]));
        else if(cards.Count>1)e.Pause(s,id,"Choose a card to reveal.",cards.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.RevealCard,c)})).ToList());
    }
    internal static void DiscardControlled(GameEngine e,GameState s,string id,bool fallback)
    {
        var cards=s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades])
            .Where(c=>!e.HasKeyword(s,c,Keyword.Permanent)).ToList();
        if(cards.Count==0 && fallback)e.DiscardTopOfDeck(s,8);
        else Pick(e,s,id,"Discard a card you control.",cards,EffectKind.Discard);
    }
    static void Flip(GameEngine e,GameState s,string id)
    {
        var hero=s.Player.IdentityId;
        switch(s.Cards[id].DefinitionId)
        {
            case "55007b":DiscardControlled(e,s,id,true);break;
            case "55008b":
                if(s.Player.Status.Confused>0||e.HasKeyword(s,hero,Keyword.Stalwart))e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,hero,2));
                else s.Player.Status.Confused=1;
                break;
            case "55009b":
                if(s.Cards[hero].Ready)Exhaust(s,hero);
                else e.Prepend(s,new Effect(EffectKind.RandomDiscard,id));
                break;
            case "55010b":
                if(s.Player.Status.Stunned>0||e.HasKeyword(s,hero,Keyword.Stalwart))e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,2));
                else s.Player.Status.Stunned=1;
                break;
            case "55011b":Find(e,s,id,"",5);break;
        }
    }
    public override bool ForcedAction=>true;
    public override int AbilityCount=>2;
    public override bool CanUseAbility(GameEngine e,GameState s,string id,int index)=>s.Cards[id].Ready &&
        s.Cards[id].AttachedTo==s.Player.IdentityId && (index==0 || !Trance(s,id)&&s.Player.Form==Form.AlterEgo);
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index)=>index==0?"Forced action: "+e.Definition(s,id).Name:"Discard "+e.Definition(s,id).Name;
    public override void ActivateAbility(GameEngine e,GameState s,string id,int index,string? target)
    {
        Exhaust(s,id);
        if(index==1){e.Discard(s,id);return;}
        e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"action"));
        if(!Trance(s,id))Charm(e,s,id);
    }
    static List<string?> AffordableTargets(GameEngine e,GameState s,string card,int discount)
    {
        IEnumerable<string?> targets=GameEngine.Script(s,card).RequiresPlayTarget?e.PlayTargets(s,card):new string?[]{null};
        return targets.Where(t=>e.CanAfford(s,card,Math.Max(0,e.Cost(s,card,t)-discount))).ToList();
    }
    static void OfferPlay(GameEngine e,GameState s,string id,string? drawn)
    {
        var greed=Trance(s,id);
        var discount=greed?0:1;
        var cards=s.Zones[Zone.Hand].Where(c=>(!greed||c==drawn)&&e.CanPlayByEffect(s,c,true)
            && AffordableTargets(e,s,c,discount).Count>0).ToList();
        if(cards.Count>0)e.Pause(s,id,"Play a card.",cards.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,discount,Detail:"play")})).ToList());
        else if(greed)e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,1));
    }
    public override void PaymentCancelled(GameEngine e,GameState s,string holder,string card)=>OfferPlay(e,s,holder,card);
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        switch(effect.Detail)
        {
            case "flip":Flip(e,s,id);return;
            case "discard":Pick(e,s,id,"Discard a card.",s.Zones[Zone.Hand],EffectKind.DiscardFromHand);return;
            case "minion":Pick(e,s,id,"Deal 2 damage.",s.Zones[Zone.Minions],EffectKind.Damage,2);return;
            case "side":Pick(e,s,id,"Remove 2 threat.",e.SchemeTargets(s).Where(c=>s.Cards[c].Zone==Zone.SideSchemes),EffectKind.RemoveThreat,2);return;
            case "play":
                var card=effect.TargetId!;
                var targets=AffordableTargets(e,s,card,effect.Amount);
                if(targets.Count==1)e.OpenPayment(s,card,effect.Amount,targets[0],id);
                else e.Pause(s,id,"Choose a target.",targets.Select(t=>(t!,e.TargetName(s,t!),new List<Effect>{
                    new(EffectKind.Chosen,id,t,effect.Amount,Detail:"pay",Cards:[card])})).ToList());
                return;
            case "pay":e.OpenPayment(s,effect.Cards!.Single(),effect.Amount,effect.TargetId,id);return;
        }
        switch(s.Cards[id].DefinitionId)
        {
            case "55007b":e.GiveFacedownBoost(s);Ready(s,s.Player.IdentityId);break;
            case "55008b":case "55012":
                var before=s.Zones[Zone.Hand].ToHashSet();
                if(Trance(s,id))e.DrawCards(s,1);
                OfferPlay(e,s,id,s.Zones[Zone.Hand].FirstOrDefault(c=>!before.Contains(c)));
                break;
            case "55009b":e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,1),new Effect(EffectKind.Chosen,id,Detail:"side"));break;
            case "55010b":case "55013":
                if(Trance(s,id))s.Villain.Health=Math.Min(s.Villain.MaxHealth,s.Villain.Health+1);
                e.Prepend(s,new Effect(EffectKind.Draw,id,Amount:1),new Effect(EffectKind.Chosen,id,Detail:"discard"));break;
            case "55011b":e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:1),new Effect(EffectKind.Chosen,id,Detail:"minion"));break;
            case "55014":Ready(s,s.Player.IdentityId);break;
        }
    }
}
