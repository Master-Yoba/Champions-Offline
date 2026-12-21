using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.WinterSoldier;

[Card("54027")]
internal sealed class Programming : CoreSet.ObligationCard
{
    protected override string ConsequenceLabel=>"Discard the highest cost card and take indirect damage.";
    protected override void Consequence(GameEngine e,GameState s,string id)
    {
        var hand=s.Zones[Zone.Hand];
        if(hand.Count==0)return;
        var cost=hand.Max(c=>e.Definition(s,c).Cost);
        var highest=hand.Where(c=>e.Definition(s,c).Cost==cost).ToList();
        if(highest.Count>1&&highest.Any(c=>e.Discardable(s,c)))highest.RemoveAll(c=>!e.Discardable(s,c));
        e.Pause(s,id,"Choose a card to discard.",highest
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,cost)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Kind!=EffectKind.Chosen){base.HandleEffect(e,s,x);return;}
        // The indirect damage depends on printed cost even if a replacement saves the card.
        if(x.Amount>0)e.Prepend(s,new Effect(EffectKind.IndirectDamage,x.SourceId,Amount:x.Amount));
        if(!s.Zones[Zone.Supports].Any(c=>CardRegistry.For(s.Cards[c].DefinitionId).OfferEncounterDiscardReplacement(e,s,c,x.TargetId!)))
            e.Prepend(s,new Effect(EffectKind.DiscardFromHand,x.SourceId,x.TargetId));
    }
}

[Card("54028")]
internal sealed class Crossbones : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AllyDefeated&&s.Activation is {Attack:true} a&&a.EnemyId==id&&a.TargetId==ev.SourceId)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.AddThreat,id,s.MainScheme.CardId,2)]);
    }
}

[Card("54029")]
internal sealed class HitSquad : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        s.Zones[Zone.Minions].Contains(target)&&e.HasTrait(s,target,"Hydra")?stat switch {Stat.Attack=>1,Stat.HitPoints=>2,_=>0}:0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.SchemeDefeated&&ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.TargetId is {} target){Move(s,target,Zone.Resolving);e.Prepend(s,new Effect(EffectKind.RevealCard,target));}
        else
        {
            var options=s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Where(c=>e.Definition(s,c).Type=="minion"&&e.HasTrait(s,c,"Hydra"))
                .Select(c=>(c,e.TargetName(s,c),new List<Effect>{x with {TargetId=c}})).ToList();
            if(options.Count>0){e.Pause(s,x.SourceId,"Reveal a Hydra minion.",options);return;}
        }
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}

[Card("54030")]
internal sealed class Armament : CardScript
{
    public override string? AttachmentTarget(GameEngine e,GameState s,string id)=>s.Zones[Zone.Minions].FirstOrDefault(c=>e.Definition(s,c).Name=="Crossbones")??s.Villain.CardId;
    public override void InitializeInPlay(GameEngine e,GameState s,string id)=>e.Prepend(s,new Effect(EffectKind.Activate,s.Cards[id].AttachedTo!,id,Detail:s.Player.Form==Form.Hero?"attack":"scheme"));
    static IEnumerable<string> ReadyCharacters(GameState s)=>s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c=>s.Cards[c].Ready);
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&ReadyCharacters(s).Any();
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>e.Pause(s,id,"Exhaust a character.",ReadyCharacters(s)
        .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    public override void HandleEffect(GameEngine e,GameState s,Effect x){Exhaust(s,x.TargetId!);e.Discard(s,x.SourceId);}
}

[Card("54034")]
internal sealed class Blizzard : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked&&ev.SourceId==id&&ev.TargetId!=null)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,ev.TargetId)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var target=x.TargetId!;
        if(!GameEngine.FriendlyCharacters(s).Contains(target))return;
        var ice=s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId=="54035");
        if(ice!=null)e.AttachEncounterCard(s,ice,target);
        else GameEngine.CharacterStatus(s,target).Stunned=1;
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}

[Card("54035")]
internal sealed class Ice : CardScript
{
    public override string? AttachmentTarget(GameEngine e,GameState s,string id)=>s.Player.IdentityId;
    public override bool AttackableAttachment=>true;
    public override bool AllowsAttachedAttack(GameState s,string source,string target)=>target==source;
    public override bool PreventsIdentityAttack(GameEngine e,GameState s,string source,string target)=>s.Cards[source].AttachedTo==s.Player.IdentityId&&target!=source;
    public override void TakeAttachmentDamage(GameEngine e,GameState s,string id,int amount)
    {
        var card=s.Cards[id];
        card.Damage+=amount;
        if(card.Damage<3)return;
        if(card.Damage>3)e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,card.AttachedTo,card.Damage-3));
        e.Discard(s,id);
    }
}

[Card("54036")]
internal sealed class Slippery : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay&&ev.SourceId is {} c&&s.Cards[c].Zone==Zone.Allies)
            yield return new(id,AbilityType.ForcedResponse,()=>Exhaust(s,c));
    }
}

[Card("54037")]
internal sealed class Whiteout : Shuri.ExtremeRisk
{
    protected override string MinionCode=>"54034";
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if(s.Player.Status.Stunned>0)e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,1));
        else s.Player.Status.Stunned=1;
    }
}
