using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Cyclops;
namespace MarvelChampions.Local.Engine.Content.Rogue;

[Card("38001a","38001b")]
internal sealed class Contact : CardScript
{
    internal static string Find(GameState s)=>s.Cards.Values.Single(c=>c.DefinitionId=="38002" && c.OwnerId==s.Player.Id).Id;
    internal static string? Host(GameState s)=>s.Zones[Zone.Upgrades].Where(u=>s.Cards[u].DefinitionId=="38002").Select(u=>s.Cards[u].AttachedTo).FirstOrDefault();
    internal static IEnumerable<string> Targets(GameEngine e,GameState s)=>GameEngine.FriendlyCharacters(s).Concat(e.EnemyTargets(s))
        .Where(c=>c!=s.Player.IdentityId && !GameEngine.Script(s,c).RefusesPlayerAttachments(e,s,c));
    static void SetAside(GameState s)
    {
        var card=Find(s);s.Cards[card].AttachedTo=null;
        if(s.Cards[card].Zone!=Zone.SetAside)Move(s,card,Zone.SetAside);
    }
    public override void SetupBeforeDraw(GameEngine e,GameState s,string id)=>SetAside(s);
    public override void PlayerSetup(GameEngine e,GameState s,string id)=>SetAside(s);
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.PlayerPhaseBegan || ev.Kind==EventKind.FormChanged && ev.SourceId==id && s.Player.Form==Form.AlterEgo)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>SetAside(s));
    }
    public override bool AbilityExhausts=>false;
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index)=>"Skin Contact";
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero && id==s.Player.IdentityId && !s.RoundUses.ContainsKey("skin:"+id) && Targets(e,s).Any();
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)=>Team.Choose(e,s,id,Targets(e,s),"touch","attach Touched.");
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        UseLimit(s.RoundUses,"skin:"+x.SourceId);Attach(e,s,x.TargetId!);
    }
    internal static void Attach(GameEngine e,GameState s,string target)
    {
        var card=Find(s);var shuffle=s.Cards[card].Zone==Zone.PlayerDeck;
        if(s.Cards[card].Zone!=Zone.Upgrades)Move(s,card,Zone.Upgrades);
        s.Cards[card].AttachedTo=target;
        if(shuffle)Shuffle(s,Zone.PlayerDeck,e.Rng);
        foreach(var trait in e.Traits(s,target).ToArray())
            s.LastingEffects.Add(new(LastingKind.Trait,card,1,Expiry.EndOfRound,s.Player.IdentityId,Trait:trait));
        Emit(s,"Attach","Touched attached to "+e.DisplayName(s,target)+".",card,target);
    }
}

[Card("38002")]
internal sealed class Touched : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>false;
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>
        target==s.Player.IdentityId && s.Cards[source].AttachedTo is {} a && s.Cards[a].Zone==Zone.Allies?["Aerial"]:[];
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)
    {
        if(s.Cards[source].AttachedTo is not {} a || s.Player.Form!=Form.Hero)return 0;
        if(keyword==Keyword.Overkill && s.Cards[a].Zone==Zone.Minions && (target==s.Player.IdentityId || s.Cards[target].Zone==Zone.Resolving && Controls(s,target)))return 1;
        if(target!=s.Player.IdentityId)return 0;
        if(keyword==Keyword.Retaliate && s.Cards[a].Zone==Zone.Villain)return 1;
        return keyword==Keyword.Stalwart && e.Definition(s,a).Type=="hero"?1:0;
    }
}

[Card("38003")]
internal sealed class GambitAlly : CardScript
{
    public override void InitializeInPlay(GameEngine e,GameState s,string id)=>s.Cards[id].Counters["charge"]=3;
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>w.Kind==WindowKind.AllyAttacking && w.SourceId==id && s.Cards[id].Counters.GetValueOrDefault("charge")>0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        e.SpendCounter(s,id,"charge",false);e.Prepend(s,new Effect(EffectKind.Target,id,Amount:1,Detail:"damage"));return false;
    }
}

[Card("38004")]
internal sealed class Jacket : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>
        target==s.Player.IdentityId && s.Player.Form==Form.Hero && Contact.Host(s) is {} h &&
        stat==(s.Cards[h].Zone is Zone.Minions or Zone.Villain?Stat.Attack:Stat.Thwart)?1:0;
}

[Card("38005","38006")]
internal sealed class Superpower : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>s.Cards[id].DefinitionId=="38005"?e.SchemeTargets(s,id):e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(target==null)Team.Choose(e,s,id,PlayTargets(e,s,id),"target","choose a target.");
        else Resolve(e,s,id,target);
    }
    static void Resolve(GameEngine e,GameState s,string id,string target)
    {
        var hero=s.Player.IdentityId;var thwart=s.Cards[id].DefinitionId=="38005";
        var n=(thwart?3:6)+(e.HasTrait(s,hero,"Aerial")?2:0);
        if(e.HasKeyword(s,hero,Keyword.Stalwart))e.Prepend(s,new Effect(EffectKind.Draw,id,Amount:1));
        if(e.HasKeyword(s,hero,Keyword.Retaliate))e.Prepend(s,new Effect(EffectKind.Chosen,id,target,Detail:thwart?"choose":"stun"));
        e.Prepend(s,new Effect(thwart?EffectKind.RemoveThreat:EffectKind.Damage,id,target,n,Detail:thwart?GameEngine.Thwarting:"attack"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var t=x.TargetId!;
        if(x.Detail=="target")Resolve(e,s,x.SourceId,t);
        else if(x.Detail=="choose")Team.Choose(e,s,x.SourceId,e.EnemyTargets(s).Where(m=>!e.HasKeyword(s,m,Keyword.Stalwart)),"confuse","confuse an enemy.");
        else if(e.EnemyTargets(s).Contains(t) && !e.HasKeyword(s,t,Keyword.Stalwart))
        {
            if(x.Detail=="stun")e.EnemyStatus(s,t).Stunned=1;
            else e.EnemyStatus(s,t).Confused=1;
        }
    }
}

[Card("38007")]
internal sealed class Transfer : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>Contact.Targets(e,s).Where(c=>c!=Contact.Host(s)).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(target==null)Team.Choose(e,s,id,PlayTargets(e,s,id),"move","move Touched.");
        else HandleEffect(e,s,new(EffectKind.Chosen,id,target,Detail:"move"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="finish")
        {
            Ready(s,s.Player.IdentityId);
            if(e.HealTargets(s).Contains(s.Player.IdentityId))e.Prepend(s,new Effect(EffectKind.Heal,x.SourceId,s.Player.IdentityId,2));
            return;
        }
        var t=x.TargetId!;Contact.Attach(e,s,t);
        var hit=GameEngine.CharacterPlayer(s,t)>=0?GameEngine.AsCharacterPlayer(s,t,new Effect(EffectKind.DamageFriendly,x.SourceId,t,2)):
            new List<Effect>{new(EffectKind.Damage,x.SourceId,t,2)};
        e.Prepend(s,[..hit,x with {Detail="finish"}]);
    }
}

[Card("38008")]
internal sealed class Belle : CardScript
{
    public override bool UsesAttackInitiationWindow=>true;
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w)=>
        w.Kind==WindowKind.AttackInitiated && w.SourceId==Contact.Host(s) && s.Player.Form==Form.Hero;
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        s.Activation!.PreventAll=true;e.GainTough(s,s.Player.IdentityId);return false;
    }
}

[Card("38009")]
internal sealed class Adaptation : CardScript
{
    static IEnumerable<string> Options(GameEngine e,GameState s)
    {
        if(Contact.Host(s) is not {} h || GameEngine.CharacterPlayer(s,h)<0)yield break;
        var owner=s.Players.FindIndex(p=>p.Id==s.Cards[h].OwnerId);
        if(owner<0)yield break;
        var kind=e.Definition(s,h).Aspect;
        foreach(var c in s.ZonesOf(owner)[Zone.PlayerDiscard])
            if(e.Definition(s,c) is {Type:"event"} d && (kind=="basic"?d.Aspect=="basic":DeckRules.Aspects.Contains(kind)?DeckRules.Aspects.Contains(d.Aspect):d.SetCode==e.Definition(s,h).SetCode))
                yield return c;
    }
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>Options(e,s).Any();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>Team.Choose(e,s,id,Options(e,s),"take","choose an event.");
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var c=x.TargetId!;Move(s,c,Zone.Hand);
        if(s.Cards[c].OwnerId!=s.Player.Id)
        {
            ZoneList(s,s.Cards[c]).Remove(c);s.Cards[c].ControllerId=s.Player.Id;s.Zones[Zone.Hand].Add(c);
        }
    }
}
