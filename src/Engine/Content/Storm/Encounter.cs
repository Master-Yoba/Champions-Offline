using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.Cyclops;
namespace MarvelChampions.Local.Engine.Content.Storm;

[Card("36030")]
internal sealed class Claustrophobia : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(s.Player.Form==Form.Hero)e.SetForm(s,Form.AlterEgo);
        Move(s,id,Zone.Supports);
    }
    public override bool BlocksHeroChange=>true;
    public override bool AbilityExhausts=>false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target){Exhaust(s,s.Player.IdentityId);Move(s,id,Zone.Removed);}
}

[Card("36031")]
internal sealed class Callisto : CardScript;

[Card("36032","36037")]
internal sealed class Schemes : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(s.Cards[x.SourceId].DefinitionId=="36032")Phoenix.BurningHunger.Search(e,s,"36034");
        else if(x.TargetId!=null)e.Discard(s,x.TargetId);
        else Team.Choose(e,s,x.SourceId,s.Zones[Zone.Attachments].Where(a=>s.Cards[a].DefinitionId=="36038"),"discard","discard Possessed.");
    }
    public override bool BoostRevealsCard=>true;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if(s.Cards[id].DefinitionId=="36037" && ShadowKing.Controlled(e,s).Any(m=>GameEngine.EngagedPlayer(s,m)==s.Player))
        {Move(s,id,Zone.Resolving);e.Prepend(s,new Effect(EffectKind.RevealCard,id));}
    }
}

[Card("36033")]
internal sealed class Switchblade : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e,GameState s,string id)=>
        s.Zones[Zone.Minions].GroupBy(c=>e.Definition(s,c).Attack).OrderByDescending(g=>g.Key).FirstOrDefault()?.ToList()??[];
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        s.Cards[source].AttachedTo==target && keyword==Keyword.Piercing?1:0;
}

[Card("36034")]
internal sealed class KnifeFight : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        foreach(var m in s.Zones[Zone.Minions].Where(m=>s.Cards[m].DefinitionId=="36031"))e.EnemyStatus(s,m).Tough=1;
        if(s.Player.Form==Form.AlterEgo){e.Surge(s,id);return;}
        Team.Choose(e,s,id,e.EnemyTargets(s).GroupBy(c=>e.Value(s,c,Stat.Attack)).OrderByDescending(g=>g.Key).First(),"fight","choose the highest ATK enemy.");
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)=>
        e.Prepend(s,new Effect(EffectKind.DamageFriendly,x.SourceId,s.Player.IdentityId,e.Value(s,x.TargetId!,Stat.Attack)),
            new Effect(EffectKind.Damage,x.SourceId,x.TargetId,e.Value(s,s.Player.IdentityId,Stat.Attack)));
}

[Card("36036")]
internal sealed class ShadowKing : CardScript
{
    internal static IEnumerable<string> Controlled(GameEngine e,GameState s)=>s.Zones[Zone.Minions].Where(m=>e.HasTrait(s,m,"Controlled"));
    public override bool PreventsDamage(GameEngine e,GameState s,string id,string source)=>Controlled(e,s).Any();
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)=>
        RedSkull.ZolaLab.Reveal(e,s,GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId=="36038"));
}

[Card("36038")]
internal sealed class Possessed : CardScript
{
    public override bool RevealsOwnHost=>true;
    public override CardDefinition? MinionDefinition(CardDefinition printed)=>printed with
    {
        Type="minion",Traits=["Controlled"],Text="",Printed=null,Scheme=printed.Thwart,Thwart=0,
        AttackConsequence=0,ThwartConsequence=0,Resources=[],Cost=0
    };
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var allies=GameEngine.AreaPlayers(s).SelectMany(p=>s.ZonesOf(s.Players.IndexOf(p))[Zone.Allies])
            .Where(a=>!GameEngine.Script(s,a).RefusesAttachments && s.Cards[a].AllySourceId==null)
            .GroupBy(a=>e.Value(s,a,Stat.Thwart)).OrderBy(g=>g.Key).FirstOrDefault()?.ToList()??[];
        if(allies.Count==0){e.Surge(s,id);Move(s,id,Zone.EncounterDiscard);return;}
        Team.Choose(e,s,id,allies,"possess","choose an ally with the lowest THW.");
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var ally=x.TargetId!;var seat=GameEngine.CharacterPlayer(s,ally);
        AsPlayer(s,seat,()=>Move(s,ally,Zone.Minions));
        Move(s,x.SourceId,Zone.Attachments);s.Cards[x.SourceId].AttachedTo=ally;
        s.Cards[ally].MinionSourceId=x.SourceId;s.Cards[ally].AssignedTo=s.Players[seat].Id;
    }
    public override void OnDetached(GameEngine e,GameState s,string id,string host)
    {
        if(s.Cards[host].Zone!=Zone.Minions || s.Cards[host].Counters.ContainsKey("internal:leaving-play"))return;
        var player=GameEngine.EngagedPlayer(s,host);
        s.Cards[host].ControllerId=player.Id;
        Move(s,host,Zone.Allies);e.Prepend(s,GameEngine.AsCharacterPlayer(s,host,new Effect(EffectKind.AllyLimit,id)).ToArray());
    }
}

[Card("36039")]
internal sealed class AstralAttack : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var enemies=ShadowKing.Controlled(e,s).ToArray();
        if(enemies.Length==0)e.Surge(s,id);
        else e.Prepend(s,[..enemies.Select(m=>new Effect(EffectKind.Activate,m,id,Detail:"normal"))]);
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        foreach(var c in s.Zones[Zone.EncounterDiscard].Where(c=>e.Definition(s,c).SetCode=="shadow_king").ToList())Move(s,c,Zone.EncounterDeck);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}
