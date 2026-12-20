using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Shuri;

[Card("51018")]
internal sealed class Raft : CardScript
{
    public override bool HoldsFaceUp => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.MinionDiscardedFromPlay && ev.SourceId is {} minion && s.Zones[Zone.Supports].Contains(id))
            yield return new(id,AbilityType.Response,Offer:("Tuck "+e.TargetName(s,minion)+" under The Raft?","tuck","Tuck minion"),
                Effects:[new(EffectKind.Chosen,id,minion)]);
    }

    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Detail=="recipient")
        {
            e.ChoosePlayer(s,id,"Deal a random tucked minion to which player?",()=>[new(EffectKind.Chosen,id,Detail:"deal")]);
            return;
        }
        if (effect.Detail=="deal")
        {
            var held=s.Zones[Zone.Captured].Where(c=>s.Cards[c].AttachedTo==id).ToList();
            if (held.Count<4) return;
            var random=held[e.Rng.Next(s.Random,held.Count)];
            s.Cards[random].AttachedTo=null;
            e.DealEncounter(s,random);
            return;
        }
        var minion=effect.TargetId!;
        if (!s.Zones[Zone.EncounterDiscard].Contains(minion) || !s.Zones[Zone.Supports].Contains(id)) return;
        Move(s,minion,Zone.Captured);
        s.Cards[minion].AttachedTo=id;
        if (s.Zones[Zone.Captured].Count(c=>s.Cards[c].AttachedTo==id)>=4)
            e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"recipient"));
        var amount=e.Definition(s,minion).Scheme;
        if (amount>0) e.Pause(s,id,"Remove threat equal to printed SCH.",e.SchemeTargets(s,id).Select(c=>
            (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.RemoveThreat,id,c,amount)})).ToList());
    }
}

[Card("51015")]
internal sealed class Infiltration : CardScript
{
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) => e.SchemeTargets(s,id);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if (s.Player.Status.Confused>0) { s.Player.Status.Confused--; return; }
        e.Pause(s,id,"How many encounter cards will you discard?",Enumerable.Range(1,5).Select(n=>
            (n.ToString(),n.ToString(),new List<Effect>{new(EffectKind.Chosen,id,target,n)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Detail=="put") { e.PutMinionIntoPlay(s,effect.TargetId!); return; }
        if (effect.Detail=="minion")
        {
            e.Pause(s,id,"Put a discarded minion into play.",effect.Cards!.Where(c=>s.Zones[Zone.EncounterDiscard].Contains(c) &&
                e.Definition(s,c).Type=="minion").Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"put")})).ToList());
            return;
        }
        var cards=e.DiscardEncounterCards(s,effect.Amount);
        e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"minion",Cards:cards));
        if (effect.TargetId is {} scheme) e.Prepend(s,new Effect(EffectKind.RemoveThreat,id,scheme,cards.Count,Detail:GameEngine.Thwarting));
        else e.Prepend(s,new Effect(EffectKind.Target,id,Amount:cards.Count,Detail:"scheme"));
    }
}

[Card("51017")]
internal sealed class Empathy : CardScript
{
    public override bool PersistsAtZeroThreat(GameEngine e,GameState s,string id)=>true;
    public override void OnThreatRemoved(GameEngine e,GameState s,string id,string source,int removed)
    {
        var targets=s.Zones[Zone.Minions].Where(c=>!e.HasTrait(s,c,"Elite")).ToList();
        if (targets.Count==0) { s.Cards[id].Counters["threat"]+=removed; return; }
        e.Pause(s,id,"Place threat on a non-Elite minion.",targets.Select(c=>(c,e.TargetName(s,c),
            new List<Effect>{new(EffectKind.Chosen,id,c,removed)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var minion=effect.TargetId!;
        var card=s.Cards[minion];
        var total=card.Counters["threat"]=card.Counters.GetValueOrDefault("threat")+effect.Amount;
        if (total<e.HitPoints(s,minion)-card.Damage) return;
        var linked=s.Zones[Zone.SetAside].FirstOrDefault(c=>s.Cards[c].DefinitionId=="51036" &&
            s.Cards[c].OwnerId==s.Cards[effect.SourceId].OwnerId);
        if (linked==null) return;
        Move(s,effect.SourceId,Zone.VictoryDisplay);
        Move(s,linked,Zone.Upgrades);
        s.Cards[linked].AttachedTo=minion;
        Move(s,minion,Zone.Allies);
        s.Cards[minion].AllySourceId=linked;
        s.Cards[minion].ControllerId=s.Player.Id;
        e.Prepend(s,new Effect(EffectKind.AllyLimit,linked));
    }
}

[Card("51036")]
internal sealed class Redemption : CardScript
{
    public override CardDefinition AllyDefinition(CardDefinition card)=>card with
    {
        Type="ally",Thwart=card.Scheme,AttackConsequence=1,ThwartConsequence=1,Text="",Printed=null,Traits=[..card.Traits,"Redeemed"]
    };
    public override void OnDetached(GameEngine e,GameState s,string id,string host)
    {
        var ally=s.Cards[host];
        if (ally.Zone==Zone.Allies && ally.AllySourceId==id && !ally.Counters.ContainsKey("internal:leaving-play"))
            AsPlayer(s,PlayerIndex(s,ally.ControllerId ?? s.Cards[id].OwnerId) ?? s.CurrentPlayer,()=>Move(s,host,Zone.Minions));
    }
}

[Card("51019")]
internal sealed class InvisibilityGear : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind==WindowKind.EnemyActivating && !w.Cancelled && w.TargetId==s.Player.IdentityId && w.After.FirstOrDefault() is {} activation &&
        (activation.Detail is "attack" or "quickstrike" or "stampede" or "attack-overkill" or "attack-noboost" ||
            activation.Detail=="normal" && s.Player.Form==Form.Hero);

    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.Discard(s,id);
        w.After[0]=w.After[0] with {Detail="scheme"};
        return false;
    }
}

[Card("51021")]
internal sealed class StingOperation : CardScript
{
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if (s.Zones[Zone.Minions].Contains(effect.TargetId!)) e.Discard(s,effect.TargetId!);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.EnemySchemed && ev.SourceId is {} m && s.Zones[Zone.Minions].Contains(m) && !e.HasTrait(s,m,"Elite"))
            yield return new(id,AbilityType.Response,Offer:("Discard Sting Operation to discard the minion?","sting","Discard minion"),
                Effects:[new(EffectKind.Discard,id,id),new(EffectKind.Chosen,id,m)]);
    }
}

[Card("51038")]
internal sealed class TargetSpotter : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind==WindowKind.MinionWouldEngage && s.Cards[id].Counters.GetValueOrDefault("target")>0 &&
        !s.LastingEffects.Any(l=>l.TargetId==w.TargetId && l.CardType=="cannot-activate");

    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.SpendCounter(s,id,"target");
        s.Cards[w.TargetId].AssignedTo=s.Player.Id;
        GameEngine.AddLastingEffect(s,new(LastingKind.Ability,id,1,Expiry.EndOfPhase,w.TargetId,CardType:"cannot-activate"));
        return false;
    }
}

[Card("51016")]
internal sealed class Undercover : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,Detail:"look")]);
    }

    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var deck=s.Zones[Zone.EncounterDeck];
        var id=effect.SourceId;
        if (effect.Detail=="look")
        {
            var cards=deck.Take(5).ToList();
            var scenario=e.Catalog.Scenarios[s.Setup.Scenario];
            var remaining=new Effect(EffectKind.Chosen,id,Cards:cards);
            var choices=cards.Where(c=>!scenario.EncounterSets.Contains(e.Definition(s,c).SetCode))
                .Select(c=>(c,e.TargetName(s,c),new List<Effect>{remaining with {TargetId=c,Detail="victory"}})).ToList();
            choices.Add(("skip","Skip",[remaining]));
            e.Pause(s,id,"Add a non-scenario card to the victory display?",choices);
            return;
        }
        if (effect.TargetId is {} target)
        {
            if (effect.Detail=="victory") Move(s,target,Zone.VictoryDisplay);
            else
            {
                deck.Remove(target);
                if (effect.Detail=="top") deck.Insert(0,target);
                else deck.Add(target);
            }
        }
        var rest=effect.Cards!.Where(c=>c!=effect.TargetId).ToList();
        if (rest.Count==0) return;
        e.Pause(s,id,"Place a card on top or bottom. The last card placed on top is drawn first.",
            rest.SelectMany(c=>new[]{"top","bottom"}.Select(end=>(end+c,e.TargetName(s,c)+" — "+end,
                new List<Effect>{effect with {Detail=end,TargetId=c,Cards=rest}}))).ToList());
    }
}
