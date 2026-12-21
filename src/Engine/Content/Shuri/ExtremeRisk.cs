using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.AgentsOfShield;

namespace MarvelChampions.Local.Engine.Content.Shuri;

[Card("51039")]
internal sealed class Joystick : CardScript
{
    public override void Activating(GameEngine e, GameState s, string id, Activation a) =>
        e.Pause(s,id,"Choose Joystick's activation effect.",[
            ("boost","Give an additional boost card and draw a card.",ExtremeRisk.BoostAndDraw(id)),
            ("tough","Give Joystick tough.",[new(EffectKind.Chosen,id)])]);

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail=="boost") e.GiveBoostCard(s,s.Activation!);
        else e.GiveTough(s,effect.SourceId);
    }
}

[Card("51040")]
internal sealed class EnergyTruncheon : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) =>
        s.Zones[Zone.Minions].FirstOrDefault(c=>s.Cards[c].DefinitionId=="51039") ?? s.Villain.CardId;

    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword==Keyword.Piercing && s.Cards[source].AttachedTo==target ? 1 : 0;

    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form==Form.Hero && s.Cards[id].AttachedTo!=null;

    public override void UseAbility(GameEngine e, GameState s, string id, string? target) =>
        e.Prepend(s,new Effect(EffectKind.Activate,s.Cards[id].AttachedTo!,id,Detail:"attack"));

    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (asBoost || !a.Attack) return;
        if (s.Cards[id].Zone==Zone.Attachments) e.Discard(s,id);
        e.Prepend(s,new Effect(EffectKind.Draw,id,Amount:1));
    }
}

[Card("51041")]
internal sealed class PlayingForKeeps : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat==Stat.HandSize && target==s.Player.IdentityId ? 1 : 0;

    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind is EventKind.AttackInitiated or EventKind.SchemeInitiated)
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>e.GiveBoostCard(s,s.Activation!));
    }
}

[Card("51042")]
internal class ExtremeRisk : CardScript
{
    protected virtual string MinionCode => "51039";
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var found=s.Zones[Zone.Minions].Concat(s.Zones[Zone.EncounterDeck]).Concat(s.Zones[Zone.EncounterDiscard])
            .FirstOrDefault(c=>s.Cards[c].DefinitionId==MinionCode);
        if (found==null) { e.Surge(s,id); return; }
        e.Prepend(s,new Effect(EffectKind.Chosen,id,found));
        if (s.Cards[found].Zone==Zone.Minions) return;
        Move(s,found,Zone.Resolving);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
        e.Prepend(s,new Effect(EffectKind.RevealCard,found));
    }

    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (effect.Detail=="boost") { e.GiveBoostCard(s,s.Activation!); return; }
        if (effect.Detail=="check")
        {
            e.Surge(s,effect.SourceId);
            return;
        }
        var enemy=effect.TargetId!;
        if (s.Cards[enemy].Zone!=Zone.Minions) { e.Surge(s,effect.SourceId); return; }
        Backup.Engage(e,s,enemy);
        e.Prepend(s,new Effect(EffectKind.Activate,enemy,effect.SourceId,Detail:"normal"),
            new(EffectKind.Chosen,effect.SourceId,Detail:"check"));
    }

    public override void OnActivationStarted(GameEngine e,GameState s,string id,Activation a) =>
        s.Queue.RemoveAll(effect=>effect.SourceId==id && effect.Detail=="check");

    internal static List<Effect> BoostAndDraw(string id) =>
        [new(EffectKind.Chosen,id,Detail:"boost"),new(EffectKind.Draw,id,Amount:1)];

    public override bool BoostRevealsCard => true;
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a) =>
        e.Pause(s,id,"Give the enemy an additional boost card to draw a card?",[
            ("boost","Give a boost card and draw.",BoostAndDraw(id)),("pass","Pass",[])]);
}
