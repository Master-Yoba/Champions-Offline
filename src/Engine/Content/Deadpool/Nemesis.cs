using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Deadpool;

[Card("44032")]
internal sealed class Merc : CardScript
{
    public override bool BlocksOtherPlayers => true;
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        e.AttachEncounterCard(s,id,s.Player.IdentityId);
        foreach (var ally in s.Zones[Zone.Allies]) s.Cards[ally].Ready = false;
    }
    public override bool BlocksReadying(GameState s,string id,string target) =>
        s.Cards[id].AttachedTo == s.Player.IdentityId && s.Zones[Zone.Allies].Contains(target);
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerTurnEnded && ev.Amount == 1 && s.Cards[id].AttachedTo is {} hero)
            yield return new(id,AbilityType.ForcedResponse,Effects:GameEngine.AsCharacterPlayer(s,hero,new Effect(EffectKind.Chosen,id)));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x) =>
        e.Pause(s,x.SourceId,"Did you talk this player phase?",[("yes","Yes",[]),("no","No, discard this obligation",[new(EffectKind.Discard,x.SourceId,x.SourceId)])]);
}

[Card("44033")]
internal sealed class Butler : CardScript
{
    public override string? SchemeRedirect(GameEngine e,GameState s,string id) =>
        s.Zones[Zone.SideSchemes].FirstOrDefault(c => s.Cards[c].DefinitionId == "44034");
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a) => s.Player.Status.Confused = Math.Max(1,s.Player.Status.Confused);
}

[Card("44034")]
internal sealed class Procedures : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.IdentityDamaged && ev.SourceId is {} hero && s.Cards[hero].DefinitionId == "44001a")
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.AddThreat,id,id,1),new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (s.Cards[x.SourceId].Counters.GetValueOrDefault("threat") < 10) return;
        e.Discard(s,x.SourceId);
        Move(s,x.SourceId,Zone.Removed);
    }
}

[Card("44035")]
internal sealed class Tabula : CardScript
{
    public override string AttachmentTarget(GameEngine e,GameState s,string id) => s.Player.IdentityId;
    public override bool BlanksAttachedIdentity => true;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a) => e.AttachEncounterCard(s,id,s.Player.IdentityId);
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id) => 2;
    public override string AbilityRequiredSymbol => "Mental,Mental";
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id) =>
        s.Player.Form == Form.AlterEgo && s.Cards[id].AttachedTo == s.Player.IdentityId;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        CanResolvePaidAbility(e,s,id) && e.CanPaySymbols(s,["Mental","Mental"]);
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id,List<string> symbols) => e.Discard(s,id);
}

[Card("44036")]
internal sealed class Soldier : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind is EventKind.EnemySchemed or EventKind.EnemyAttacked && ev.SourceId == id && s.Cards[id].Damage>0)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Heal,id,id,s.Cards[id].Damage)]);
    }
}
