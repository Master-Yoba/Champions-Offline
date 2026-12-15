using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.Thor;

[Card("06026")]
internal sealed class OdinsAnger : ObligationCard
{
    protected override string ConsequenceLabel=>"Discard Mjolnir from your hand or from play; you are stunned";
    protected override void Consequence(GameEngine e,GameState s,string id)
    {
        if(s.Zones[Zone.Hand].FirstOrDefault(c=>s.Cards[c].DefinitionId==Mjolnir.Code) is {} held){Move(s,held,Zone.PlayerDiscard);Emit(s,"Discard","Discarded Mjolnir from hand.",held);}
        else if(Mjolnir.InPlay(s) is {} hammer)e.Discard(s,hammer);
        s.Player.Status.Stunned=1;Emit(s,"Status","Odin's Anger: you are stunned.",id);
    }
}
[Card("06027")]
internal sealed class FamilyFeud : CardScript
{
    // When Revealed: place 1 additional threat here for each Asgard card in play.
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        var inPlay=s.Zones[Zone.Identity].Concat(s.Zones[Zone.Allies]).Concat(s.Zones[Zone.Supports]).Concat(s.Zones[Zone.Upgrades]).Concat(s.Zones[Zone.Villain])
            .Concat(s.Zones[Zone.Minions]).Concat(s.Zones[Zone.Attachments]).Concat(s.Zones[Zone.Environments]).Concat(s.Zones[Zone.SideSchemes]).Concat(s.Zones[Zone.MainScheme]);
        var asgard=inPlay.Count(c=>e.HasTrait(s,c,"Asgard"));
        if(asgard>0)e.Prepend(s,new Effect(EffectKind.AddThreat,id,id,asgard));
    }
}
[Card("06028")]
internal sealed class Loki : CardScript
{
    // Forced Interrupt: when Loki would be defeated, discard the top encounter card. If it is a
    // treachery, heal all damage from Loki instead.
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyWouldBeDefeated&&ev.TargetId==id)
            yield return new(id,AbilityType.ForcedInterrupt,ReplaceIf:()=>
            {
                if(e.DiscardEncounterCards(s,1).FirstOrDefault() is not {} top)return false;
                Emit(s,"Discard","Loki discarded "+e.Definition(s,top).Name+" from the encounter deck.",top);
                if(e.Definition(s,top).Type!="treachery")return false;
                s.Cards[id].Damage=0;Emit(s,"Heal","Loki healed all damage.",id,id);return true;
            });
    }
}
[Card("06029")]
internal sealed class FrostGiant : CardScript
{
    // Boost: if the villain is attacking and this attack deals damage to a character, stun that character.
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a){if(a.Attack&&GameEngine.IsVillain(s,a.EnemyId))a.StunDealt=true;}
}
[Card("06030")]
internal sealed class Trickster : CardScript
{
    // When Revealed: discard the top 3 cards of your deck; 1 threat on the main scheme per different card type.
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var types=e.DiscardTopOfDeck(s,3).Select(c=>e.Definition(s,c).Type).Distinct().Count();
        if(types>0)e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,types));
    }
}
