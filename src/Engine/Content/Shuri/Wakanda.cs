using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Shuri;

[Card("51007")]
internal sealed class ElephantTrunk : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Player.Form==Form.AlterEgo && s.Cards[id].Ready;

    public override void UseAbility(GameEngine e,GameState s,string id,string? target) =>
        HandleEffect(e,s,new(EffectKind.Chosen,id,Amount:1));

    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if (effect.TargetId is {} card) Exhaust(s,card);
        var choices=s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Where(c=>s.Cards[c].Ready && e.HasTrait(s,c,"Wakanda"))
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{effect with {TargetId=c,Amount=effect.Amount+1}})).ToList();
        if (effect.Amount==3 || choices.Count==0) { e.DrawCards(s,effect.Amount); return; }
        choices.Add(("done",$"Draw {effect.Amount}",[new(EffectKind.Draw,effect.SourceId,Amount:effect.Amount)]));
        e.Pause(s,effect.SourceId,"Exhaust another Wakanda ally or support?",choices);
    }
}

[Card("51008")]
internal sealed class Ramonda : CardScript
{
    private static IEnumerable<string> Targets(GameEngine e,GameState s) =>
        GameEngine.AreaPlayers(s).Where(p=>p.Form==Form.AlterEgo && p.Health<p.MaxHealth && e.HasTrait(s,p.IdentityId,"Wakanda"))
            .Select(p=>p.IdentityId);

    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Player.Form==Form.AlterEgo && s.Cards[id].Ready && Targets(e,s).Any();

    public override void UseAbility(GameEngine e,GameState s,string id,string? target) =>
        e.Pause(s,id,"Heal a Wakanda alter-ego.",Targets(e,s).Select(c=>(c,e.TargetName(s,c),
            GameEngine.AsCharacterPlayer(s,c,new Effect(EffectKind.Chosen,id,c)))).ToList());

    public override void HandleEffect(GameEngine e,GameState s,Effect effect) =>
        e.Heal(s,effect.TargetId!,e.Value(s,effect.TargetId!,Stat.Recovery));
}

[Card("51009")]
internal sealed class AjaAdanna : CardScript
{
    private static IEnumerable<string> Targets(GameEngine e,GameState s) =>
        s.Zones[Zone.PlayerDiscard].Where(c=>e.Definition(s,c).Aspect=="hero");

    public override bool CanUseAbility(GameEngine e,GameState s,string id) => s.Cards[id].Ready && Targets(e,s).Any();
    public override void UseAbility(GameEngine e,GameState s,string id,string? target) =>
        e.Pause(s,id,"Shuffle an identity-specific card into your deck.",Targets(e,s).Select(c=>(c,e.TargetName(s,c),
            new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        Move(s,effect.TargetId!,Zone.PlayerDeck);
        Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}
