using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.TricksterTakeover;

[Card("55056","55057","55058","55059")]
internal sealed class Enthralled : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        source==target && stat==Stat.Attack && s.Cards[source].DefinitionId=="55056"
            ? GameEngine.AsEngagedPlayer(s,source,()=>s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades])
                .Select(c=>e.Definition(s,c).Cost).DefaultIfEmpty().Max()) : 0;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        source==target && keyword==Keyword.Overkill && s.Cards[source].DefinitionId=="55057" ? 1 : 0;
    public override void AfterAttacking(GameEngine e,GameState s,string id,Activation a)
    {
        if(s.Cards[id].DefinitionId=="55058" && s.Zones[Zone.SideSchemes].Count>0)
            e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:s.Zones[Zone.SideSchemes].Count));
    }
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        if(s.Cards[id].DefinitionId!="55059")return;
        var n=e.DiscardTopOfDeck(s,4).Sum(c=>Defiant.Energy(e,s,c));
        if(n>0)e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:n));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind!=EventKind.EnemyDefeated || ev.TargetId!=id)yield break;
        var link=e.Definition(s,id).Name+" minion";
        var ally=s.Zones[Zone.SetAside].FirstOrDefault(c=>e.Definition(s,c).Rules.Get(Keyword.Linked)?.Detail==link);
        if(ally!=null)yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{
            s.Cards[ally]=s.Cards[ally] with {OwnerId=s.Player.Id};
            Move(s,ally,Zone.Allies);
            if(s.Cards[ally].DefinitionId=="55066")Defiant.Search(e,s,ally);
        });
    }
}

[Card("55060")]
internal sealed class Tango : CardScript
{
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        keyword==Keyword.Stalwart && GameEngine.IsVillain(s,target)?1:0;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if(a.Attack)a.Overkill=true;
    }
}

[Card("55061")]
internal sealed class PuppetMaster : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        if(s.Setup.Difficulty=="expert")s.Cards[id].Counters["threat"]+=GameEngine.PlayerCount(s);
    }
    public override bool AllowsThreatRemovalFrom(GameEngine e,GameState s,string source)=>!s.Zones[Zone.Allies].Contains(source);
    public override bool BlocksAllyDefense(GameEngine e,GameState s,string source,string ally,string enemy)=>GameEngine.IsVillain(s,enemy);
}

[Card("55062")]
internal sealed class Triangle : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e,GameState s,string id)=>[..s.Zones[Zone.Allies]];
    public override bool AllowsAttachedAttack(GameState s,string source,string target)=>s.Cards[target].Zone!=Zone.Villain;
    public override bool BlocksAllyDefense(GameEngine e,GameState s,string source,string ally,string enemy)=>
        s.Cards[source].AttachedTo==ally && GameEngine.IsVillain(s,enemy);
    public override bool AbilityExhausts=>false;
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>1;
    public override string AbilityRequiredSymbol=>"Mental";
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo &&
        s.Cards[id].AttachedTo is {} ally && s.Cards[ally].Ready;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>CanResolvePaidAbility(e,s,id)&&e.SingleResourceSources(s,id,"Mental").Any();
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)
    {
        Exhaust(s,s.Cards[id].AttachedTo!);
        e.Discard(s,id);
    }
}

[Card("55063","55064","55065","55066")]
internal sealed class Defiant : CardScript
{
    public override bool IgnoresAllyLimit=>true;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        source==target && s.Cards[source].DefinitionId=="55064" && keyword is Keyword.Piercing or Keyword.Overkill ? 1 : 0;
    internal static int Energy(GameEngine e,GameState s,string id)=>e.Definition(s,id).Resources.Where(r=>r.Symbol=="Energy").Sum(r=>r.Amount);
    internal static void Search(GameEngine e,GameState s,string id)
    {
        var options=s.Zones[Zone.PlayerDeck].Take(5).Where(c=>Energy(e,s,c)>0)
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"search")})).ToList();
        options.Add(("skip","Shuffle without taking a card",[new(EffectKind.Chosen,id,Detail:"search")]));
        options.Add(("pass","Decline",[]));
        e.Pause(s,id,"Search for an energy resource.",options);
    }
    public override bool OffersPowerCost(GameEngine e,GameState s,string id,string target,bool attack)
    {
        var options=new List<(string,string,List<Effect>)>();
        void Option(string key,string label)=>options.Add((key,label,[new(EffectKind.Chosen,id,target,attack?1:0,Detail:key)]));
        if(s.Cards[id].DefinitionId=="55063")
            foreach(var c in s.Zones[Zone.Upgrades].Concat(s.Zones[Zone.Supports]).Where(c=>s.Cards[c].Ready))Option(c,"Exhaust "+e.TargetName(s,c));
        if(s.Cards[id].DefinitionId=="55065" && attack)Option("wind","Remove threat from each scheme");
        if(options.Count==0)return false;
        Option("pass","Decline");
        e.Pause(s,id,"Use the ally's interrupt?",options);
        return true;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(effect.Detail=="search")
        {
            if(effect.TargetId!=null)Move(s,effect.TargetId,Zone.Hand);
            Shuffle(s,Zone.PlayerDeck,e.Rng);
            return;
        }
        var bonus=0;
        if(effect.Detail=="wind")
            foreach(var scheme in e.SchemeTargets(s,id,ignoreThwart:true).ToArray())
                bonus+=e.RemoveSchemeThreat(s,scheme,1,id,ignoreThwart:true);
        else if(effect.Detail!="pass")
        {
            Exhaust(s,effect.Detail!);
            bonus=Math.Clamp(e.Definition(s,effect.Detail!).Cost,0,3);
        }
        s.Cards[id].Counters["power"]=bonus;
        e.ResumeAllyPower(s,id,effect.TargetId!,effect.Amount==1);
        s.Cards[id].Counters.Remove("power");
    }
    public override int AllyPowerBonus(GameEngine e,GameState s,string id,bool attack)=>s.Cards[id].Counters.GetValueOrDefault("power");
}
