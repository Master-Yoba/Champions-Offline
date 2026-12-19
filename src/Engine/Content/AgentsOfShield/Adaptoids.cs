using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50109","50110","50111","50112")]
internal sealed class Upgrade : CardScript
{
    static bool Applies(GameState s,string target) => s.Cards[target].DefinitionId=="50113";
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        Applies(s,target) && (s.Cards[source].DefinitionId,stat) is ("50109",Stat.Scheme) or ("50111" or "50112",Stat.Attack) ? 1 : 0;
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target) =>
        Applies(s,target) ? [s.Cards[source].DefinitionId switch {"50109"=>"Aerial","50110"=>"Psionic","50111"=>"Elite",_=>"Brute"}] : [];
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        Applies(s,target) && (s.Cards[source].DefinitionId,keyword) is ("50109",Keyword.Incite) or ("50110",Keyword.Villainous)
            or ("50111",Keyword.Overkill or Keyword.Ranged) or ("50112",Keyword.Toughness) ? 1 : 0;
}

[Card("50113","50123")]
internal sealed class Adaptoid : CardScript
{
    internal static void Search(GameEngine e,GameState s,string id)
    {
        GameEngine.EachPlayer(s,id,()=>{
            var c=s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId=="50113");
            if (c==null) { e.DealEncounter(s); return; }
            Move(s,c,Zone.Resolving);
            e.Prepend(s,new Effect(EffectKind.RevealCard,c));
        });
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id) => Search(e,s,id);
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>Cell.Unlock(e,s,1));
    }
    public override void AfterActivation(GameEngine e,GameState s,string id,Activation a,bool asBoost)
    {
        if (!asBoost || s.Cards[id].DefinitionId!="50113") return;
        Move(s,id,Zone.EncounterDeck);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}

[Card("50122","50124")]
internal sealed class PsionicBlast : CardScript
{
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (s.Cards[id].DefinitionId=="50122") e.GiveBoostCard(s,a);
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if (s.Player.Form==Form.Hero)
            e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:e.Value(s,s.Villain.CardId,Stat.Scheme)));
        else
        {
            s.Player.Status.Confused=1;
            e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"scheme"));
        }
    }
    public override void AfterIndirectDamage(GameEngine e,GameState s,string id,string target) => GameEngine.CharacterStatus(s,target).Confused=1;
}

[Card("50125","50126","50127","50128")]
internal sealed class ScientistSupreme : CardScript
{
    static int Count(GameEngine e,GameState s) => s.Zones[Zone.VictoryDisplay].Count(c=>e.Definition(s,c).Type=="minion" && e.HasTrait(s,c,"A.I.M"));
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        source==target && (s.Cards[source].DefinitionId switch
        {
            "50125"=>keyword is Keyword.Piercing or Keyword.Ranged,
            "50126"=>keyword==Keyword.Villainous && s.Zones[Zone.VictoryDisplay].Any(c=>s.Cards[c].DefinitionId=="50125"),
            _=>false
        }) ? 1 : 0;
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id) => s.Cards[id].Counters["acceleration"]=Count(e,s);
    public override int AccelerationIcons(GameEngine e,GameState s,string id) => s.Cards[id].Counters.GetValueOrDefault("acceleration");
    public override int BoostIconBonus(GameEngine e,GameState s,string id) => s.Cards[id].DefinitionId=="50128"?Count(e,s):0;
    public override void WhenRevealed(GameEngine e,GameState s,string id) =>
        e.Prepend(s,Enumerable.Repeat(new Effect(EffectKind.Chosen,id),Count(e,s)).ToArray());
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if (s.Zones[Zone.Hand].Count>0) e.Pause(s,effect.SourceId,"Discard a card.",s.Zones[Zone.Hand].Select(c=>
            (c,e.TargetName(s,c),new List<Effect>{new(EffectKind.DiscardFromHand,effect.SourceId,c)})).ToList());
    }
}

[Card("50114","50115","50116","50117","50118","50119")]
internal sealed class ModokEquipment : CardScript
{
    public override bool DiscardCapturedOnLeave => true;
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)
    {
        if (s.Cards[source].AttachedTo!=target) return 0;
        if (stat==Stat.HitPoints && s.Cards[source].DefinitionId=="50114") return 5;
        if (s.Cards[source].DefinitionId!="50119" || stat is not (Stat.Attack or Stat.Scheme)) return 0;
        var card=s.Zones[Zone.Captured].FirstOrDefault(c=>s.Cards[c].AttachedTo==source);
        return card==null ? 0 : Math.Max(0,e.Definition(s,card).Cost);
    }
    public override void InitializeInPlay(GameEngine e,GameState s,string id)
    {
        if (s.Cards[id].DefinitionId!="50119") return;
        var choices=s.Zones[Zone.Upgrades].ToList();
        if (choices.Count==0) choices.AddRange(s.Zones[Zone.PlayerDeck].Take(1));
        if (choices.Count>0) e.Pause(s,id,"Tuck an upgrade.",choices.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        Move(s,effect.TargetId!,Zone.Captured);
        s.Cards[effect.TargetId!].AttachedTo=effect.SourceId;
    }
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        s.Cards[source].AttachedTo==target && (s.Cards[source].DefinitionId,keyword) is ("50117",Keyword.Stalwart) or ("50118",Keyword.Piercing) ? 1 : 0;
    public override int RedirectEnemyDamage(GameEngine e,GameState s,string id,string target,string source,int amount,bool attack)
    {
        if (s.Cards[id].DefinitionId!="50117" || s.Cards[id].AttachedTo!=target) return amount;
        s.Cards[id].Damage+=amount;
        if (s.Cards[id].Damage>=5) e.Discard(s,id);
        return 0;
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (s.Cards[id].DefinitionId=="50117") e.AttachEncounterCard(s,id,a.EnemyId);
        if (s.Cards[id].DefinitionId=="50118") a.Piercing=true;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (s.Cards[id].DefinitionId=="50116" && ev.SourceId==s.Villain.CardId && ev.Kind is EventKind.EnemySchemed or EventKind.EnemyAttacked)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>s.Villain.Health=Math.Min(s.Villain.MaxHealth,s.Villain.Health+1));
    }
}

[Card("50120","50121")]
internal sealed class Jailer : CardScript
{
    static IEnumerable<string> Rescued(GameEngine e,GameState s) => GameEngine.FriendlyCharacters(s).Where(c=>s.Cards[c].Zone==Zone.Allies && e.HasTrait(s,c,"Rescued"));
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        var allies=Rescued(e,s).GroupBy(c=>e.HitPoints(s,c)-s.Cards[c].Damage).OrderBy(g=>g.Key).FirstOrDefault();
        if (allies!=null) e.Pause(s,id,"Attack a rescued ally.",allies.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Activate,id,id,Detail:"attack",Cards:[c])})).ToList());
        else if (Cell.Top(s) is { } top) s.Cards[top].Counters["lock"]++;
    }
    public override bool BlocksDamageTo(GameEngine e,GameState s,string id,string target) => s.Cards[id].DefinitionId=="50121" && s.Villain.CardId==target;
    public override bool HoldsFaceUp => true;
    public override bool KeepCapturedOnLeave => true;
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        var allies=Rescued(e,s).ToList();
        if (allies.Count>0) e.Pause(s,id,"Attach a rescued ally.",allies.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        Move(s,effect.TargetId!,Zone.Captured);
        s.Cards[effect.TargetId!].AttachedTo=effect.SourceId;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id && s.Zones[Zone.Captured].FirstOrDefault(c=>s.Cards[c].AttachedTo==id) is { } ally)
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>MadTitansShadow.MadTitanCampaign.PutAllyIntoPlay(e,s,ally,s.CurrentPlayer));
    }
}
