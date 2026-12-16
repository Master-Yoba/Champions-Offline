using static MarvelChampions.Local.Engine.Operations;
using static MarvelChampions.Local.Engine.Content.MadTitansShadow.MadTitanCampaign;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40190a","40191a","40192a","40193a","40194a","40195a")]
internal sealed class Preparation : CardScript
{
    public override bool IgnoresPlayerSchemeLimit => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id=effect.SourceId;
        s.Cards[id]=s.Cards[id] with {DefinitionId=s.Cards[id].DefinitionId[..^1]+"b"};
        s.Cards[id].Counters.Clear();
        e.PutEnvironmentIntoPlay(s,id);
    }
}

[Card("40190b","40191b","40192b","40193b","40194b","40195b")]
internal sealed class Reward : CardScript
{
    static string? Token(GameState s,string id) => s.Cards[id].DefinitionId switch
    {
        "40190b"=>"assembly","40191b"=>"safehouse","40192b"=>"pouch","40193b"=>"prep",_=>null
    };
    public override void InitializeInPlay(GameEngine e, GameState s, string id)
    {
        if (Token(s,id) is {} token) s.Cards[id].Counters[token]=1;
    }
    public override int PlayCostModifier(GameEngine e, GameState s, string source, string card) =>
        s.Cards[source].DefinitionId=="40194b" && e.Definition(s,card) is { Type:"event",Cost:>=3 } ? -1 : 0;
    static bool Defenses(GameState s,string source,string target) =>
        s.Cards[source].DefinitionId=="40195b" && s.Players.Any(p=>p.IdentityId==target && p.Form==Form.Hero);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat==Stat.Defense && Defenses(s,source,target) ? 1 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword==Keyword.Retaliate && Defenses(s,source,target) ? 1 : 0;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        Token(s,id) is {} token && s.Cards[id].Counters.GetValueOrDefault(token)>0;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        s.Cards[id].Counters.Remove(Token(s,id)!);
        if (s.Cards[id].DefinitionId=="40191b")
        {
            AsPlayer(s,s.FirstPlayer,()=>
            {
                var support=Give(e,s,"40197",Zone.Supports);
                s.Cards[support].Ready=true;
                e.EntersPlay(s,support);
            });
            return;
        }
        e.Prepend(s,[..GameEngine.EachPlayerEffects(s,id,()=>[new Effect(EffectKind.Chosen,id,Detail:"prepare")])]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id=effect.SourceId;
        if (s.Cards[id].DefinitionId=="40192b")
        {
            Give(e,s,"40196",Zone.PlayerDeck);
            Shuffle(s,Zone.PlayerDeck,e.Rng);
            return;
        }
        if (effect.Detail=="put")
        {
            if (effect.TargetId is {} card) e.PutPlayerCard(s,card);
            Shuffle(s,Zone.PlayerDeck,e.Rng);
            return;
        }
        var ally=s.Cards[id].DefinitionId=="40190b";
        var options=s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c=>
            (ally ? e.Definition(s,c) is {Type:"ally",Cost:<=3} : e.Definition(s,c) is {Type:"upgrade",Cost:<=2}) && e.CanPutPermanent(s,c))
            .Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{ new(EffectKind.Chosen,id,c,Detail:"put") })).ToList();
        options.Add(("pass","Finish search",[new(EffectKind.Chosen,id,Detail:"put")]));
        e.Pause(s,id,ally?"Find an ally costing up to 3.":"Find an upgrade costing up to 2.",options);
    }
}

[Card("40197")]
internal sealed class Safehouse : CardScript
{
    static string Key(GameState s) => "used:"+s.Player.Id;
    public override bool SharedAction => true;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form==Form.AlterEgo && s.Cards[id].Counters.GetValueOrDefault(Key(s),-1)!=s.Round;
    public override void UseAbility(GameEngine e, GameState s, string id, string? target)
    {
        s.Cards[id].Counters[Key(s)]=s.Round;
        List<(string,string,List<Effect>)> choices=[("draw","Draw a card",[new(EffectKind.Draw,id,Amount:1)])];
        if (s.Player.Health<s.Player.MaxHealth) choices.Add(("heal","Heal 2 damage",[new(EffectKind.Heal,id,s.Player.IdentityId,2)]));
        e.Pause(s,id,"Choose a Safehouse benefit.",choices);
    }
}
