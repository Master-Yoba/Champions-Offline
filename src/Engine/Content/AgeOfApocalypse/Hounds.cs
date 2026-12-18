using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45097","45098")]
internal sealed class Hounds : CardScript
{
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        if (s.Cards[id].DefinitionId=="45097")
        {
            if (s.Zones[Zone.SideSchemes].FirstOrDefault(c=>s.Cards[c].DefinitionId=="45100") is {} side)
                e.Prepend(s,new Effect(EffectKind.AddThreat,id,side,3));
            else if (e.FindCard(s,d=>d.Id=="45100") is {} found) e.RevealEffects(s,found);
        }
        else if (s.Player.Form==Form.Hero) e.Prepend(s,new Effect(EffectKind.Activate,id,id,Detail:"attack"));
        else if (GameEngine.CanChangeFormByEffect(s)) e.SetForm(s,Form.Hero);
    }
}

[Card("45099")]
internal sealed class Spear : CardScript
{
    public override string AttachmentTarget(GameEngine e,GameState s,string id) =>
        s.Zones[Zone.Minions].FirstOrDefault(c=>s.Cards[c].DefinitionId=="45097")??s.Villain.CardId;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.AttackInitiated && s.Cards[id].AttachedTo==ev.SourceId)
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>{
                if (s.Activation is {} a) { a.Overkill=true; a.Piercing=true; a.ChargeIds.Add(id); }
            });
    }
}

[Card("45100")]
internal sealed class ReleaseHounds : CardScript
{
    public override void OnEncounterRevealed(GameEngine e,GameState s,string id,string revealed)
    {
        if (s.Cards[revealed].DefinitionId=="45098" && s.RoundUses.TryAdd("hound:"+s.Phase,1)) e.Surge(s,revealed);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind!=EventKind.SchemeDefeated || ev.TargetId!=id) yield break;
        yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>{
            if (s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId=="45098") is {} hound)
                Move(s,hound,Zone.DealtEncounter);
            Shuffle(s,Zone.EncounterDeck,e.Rng);
        });
    }
}
