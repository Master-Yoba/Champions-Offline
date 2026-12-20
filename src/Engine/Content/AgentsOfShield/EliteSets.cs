using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50132","50144","50149","50153","50157","50158")]
internal sealed class BoltEquipment : CardScript
{
    public override string? AttachmentTarget(GameEngine e,GameState s,string id)
    {
        var code=s.Cards[id].DefinitionId;
        if (code=="50153") return s.Player.IdentityId;
        var preferred=code switch {"50144"=>"50143","50149"=>"50148","50157" or "50158"=>"50156",_=>null};
        return s.Zones[Zone.Minions].FirstOrDefault(c=>s.Cards[c].DefinitionId==preferred) ??
            (code=="50157"?e.EnemyTargets(s).MaxBy(c=>e.Value(s,c,Stat.Attack)):s.Villain.CardId);
    }
    public override void InitializeInPlay(GameEngine e,GameState s,string id)
    {
        if (s.Cards[id].DefinitionId=="50132") e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"normal"));
        if (s.Cards[id].DefinitionId=="50158") s.Cards[id].Counters["missile"]=4;
    }
    public override bool RemovesKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        s.Cards[source].DefinitionId=="50144" && s.Cards[source].AttachedTo==target && keyword==Keyword.Stalwart;
    public override void SweepStatuses(GameEngine e,GameState s,string source)
    {
        if (s.Cards[source].DefinitionId!="50144" || s.Cards[source].AttachedTo is not { } target) return;
        var status=e.EnemyStatus(s,target);
        if (status.StunCards>0) status.Stunned=0;
        else if (status.ConfuseCards>0) status.Confused=0;
        else return;
        e.Discard(s,source);
    }
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        s.Cards[source].DefinitionId=="50157" && s.Cards[source].AttachedTo==target && keyword is Keyword.Ranged or Keyword.Overkill ? 1 : 0;
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)
    {
        if (s.Cards[source].DefinitionId!="50153" || s.Cards[source].AttachedTo!=target) return 0;
        return stat switch {Stat.Scheme=>1,Stat.Thwart=>-1,Stat.Attack when e.HasTrait(s,target,"Gamma")=>2,_=>0};
    }
    public override int RedirectEnemyDamage(GameEngine e,GameState s,string id,string target,string source,int amount,bool attack)
    {
        if (!attack || s.Cards[id].AttachedTo!=target || s.Cards[id].DefinitionId!="50149") return amount;
        e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Cards[source].Zone==Zone.Allies?source:s.Player.IdentityId,amount));
        e.Discard(s,id);
        return 0;
    }
    public override string WindowSymbol(GameState s,string id)=>s.Cards[id].DefinitionId=="50132"?"Physical":"Energy";
    public override int WindowAbilityCost=>2;
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind==WindowKind.HeroAttackResolved && w.Amount>0 && w.TargetId==s.Cards[id].AttachedTo && s.Cards[id].DefinitionId is "50132" or "50157" &&
        e.CanPaySymbols(s,Enumerable.Repeat(s.Cards[id].DefinitionId=="50132"?"Physical":"Energy",2));
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w) { e.Discard(s,id); return false; }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        var host=s.Cards[id].AttachedTo;
        if (ev.Kind==EventKind.EnemyAttacked && !ev.AtAlly && ev.SourceId==host && s.Cards[id].DefinitionId=="50158")
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{
                if (--s.Cards[id].Counters["missile"]==0) e.Discard(s,id);
                e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:2));
            });
        if (ev.Kind==EventKind.Recovered && host==s.Player.IdentityId && s.Cards[id].DefinitionId=="50153" && s.Zones[Zone.Hand].Count>0)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.Pause(s,id,"Discard a card.",s.Zones[Zone.Hand].Select(c=>
                (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.DiscardFromHand,id,c),new(EffectKind.Discard,id,id)})).ToList()));
    }
}

[Card("50140","50146","50150","50154","50159","50162")]
internal sealed class BoltSchemes : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        s.Cards[source].DefinitionId=="50140" && stat==Stat.Attack && e.HasTrait(s,target,"Aerial")?1:0;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (s.Cards[id].DefinitionId=="50140" && e.HasTrait(s,a.EnemyId,"Aerial")) e.GiveBoostCard(s,a);
    }
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        if (s.Cards[id].DefinitionId=="50150")
            s.Cards[id].Counters["threat"]+=GameEngine.AreaPlayers(s).Sum(p=>s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades].Count(c=>e.HasTrait(s,c,"Preparation")));
    }
    public override int RedirectEnemyDamage(GameEngine e,GameState s,string id,string target,string source,int amount,bool attack)
    {
        if (s.Cards[id].DefinitionId=="50146")
        {
            // A second packet can arrive while defeat of the depleted scheme is queued.
            if (s.Cards[id].Counters.GetValueOrDefault("threat") == 0) return amount;
            e.RemoveSchemeThreat(s,id,amount,id);
            return 0;
        }
        if (s.Cards[id].DefinitionId=="50159" && attack && e.HasTrait(s,target,"Aerial") && !e.HasTrait(s,source,"Aerial") && !e.HasKeyword(s,source,Keyword.Ranged))
            return Math.Max(0,amount-2);
        return amount;
    }
    public override int FriendlyAttackDamageReduction(GameEngine e,GameState s,string id,string target) =>
        s.Cards[id].DefinitionId=="50159" && s.Activation is { } a && !e.Ranged(s,a) && e.HasTrait(s,target,"Aerial") && !e.HasTrait(s,a.EnemyId,"Aerial") ? 2 : 0;
    public override void OnEncounterEntered(GameEngine e,GameState s,string id,string card)
    {
        if (s.Cards[id].DefinitionId!="50162" || s.Cards[card].Zone!=Zone.Minions) return;
        Engaged(e,s,id,card);
    }
    internal static void Engaged(GameEngine e,GameState s,string id,string card)
    {
        Emit(s,"Discard",e.TargetName(s,card)+" triggers Coup de Foudre.",id,card);
        foreach (var c in s.Zones[Zone.PlayerDeck].Take(e.Definition(s,card).Boost).ToList())
        {
            Move(s,c,Zone.PlayerDiscard);
            s.Cards[id].Counters["threat"]+=e.Definition(s,c).Resources.Where(r=>r.Symbol=="Energy").Sum(r=>r.Amount);
        }
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (s.Cards[id].DefinitionId=="50154" && ev.Kind==EventKind.EnemyDamaged && ev.TargetId is { } target && s.Cards[target].DefinitionId=="50152")
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{
                s.Cards[id].Counters["threat"]+=ev.Amount;
                if (s.Cards[id].Counters["threat"]<10) return;
                e.Prepend(s,[..GameEngine.FriendlyCharacters(s).Select(c=>new Effect(EffectKind.DamageFriendly,id,c,10)),
                    ..e.EnemyTargets(s).Select(c=>new Effect(EffectKind.Damage,id,c,10)),new Effect(EffectKind.Discard,id,id)]);
            });
    }
}

[Card("50145")]
internal sealed class HardSoundBindings : CardScript
{
    public override bool CancelsHeroAttacks=>true;
    public override string AttachmentTarget(GameEngine e,GameState s,string id)=>s.Player.IdentityId;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (s.Player.Status.Stunned>0) e.GiveBoostCard(s,a); else s.Player.Status.Stunned=1;
    }
}
