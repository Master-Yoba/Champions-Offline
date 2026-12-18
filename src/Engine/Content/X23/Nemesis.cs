using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.X23;

[Card("43028")]
internal sealed class Isolation : CardScript
{
    public override bool DiscardCapturedOnLeave => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var ally = new[]{Zone.Hand,Zone.PlayerDeck,Zone.PlayerDiscard,Zone.Allies}.SelectMany(z => s.Zones[z])
            .FirstOrDefault(c => s.Cards[c].DefinitionId == "43003");
        if (ally == null) { e.DealEncounter(s); return; }
        if (s.Cards[ally].Zone == Zone.Allies) e.Discard(s,ally);
        e.AttachEncounterCard(s,id,s.Player.IdentityId);
        Move(s,ally,Zone.Captured);
        s.Cards[ally].AttachedTo = id;
        Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.Recovered && s.Cards[id].AttachedTo == s.Player.IdentityId)
            yield return new(id,AbilityType.Response,Offer: ("Discard Self-Isolation and Honey Badger?","discard","Discard"),Effects:[new(EffectKind.Discard,id,id)]);
    }
}

[Card("43029")]
internal sealed class Deathstrike : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.EnemyDefeated && ev.TargetId == id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (e.DiscardEncounterCards(s,1).FirstOrDefault() is {} card && e.Definition(s,card).Boost is > 0 and var n)
            e.Prepend(s,new Effect(EffectKind.IndirectDamage,effect.SourceId,Amount:n));
    }
}

[Card("43030")]
internal sealed class Vengeance : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword == Keyword.Retaliate && (s.Zones[Zone.Minions].Contains(target) || s.Zones[Zone.Villain].Contains(target)) ? 1 : 0;
}

[Card("43031")]
internal sealed class Cybermods : CardScript
{
    public override bool ShuffleAttachedMinionOnDiscard => true;
    public override bool RevealsOwnHost => true;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var host = s.Zones[Zone.Minions].FirstOrDefault(c => s.Cards[c].DefinitionId == "43029");
        if (host == null && (host = e.DiscardUntil(s,d => d.Type == "minion")) != null) e.PutMinionIntoPlay(s,host);
        if (host != null) e.AttachEncounterCard(s,id,host);
    }
}

[Card("43032")]
internal sealed class Wound : CardScript
{
    public override string AttachmentTarget(GameEngine e, GameState s, string id) => s.Player.IdentityId;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerTurnEnded && s.Cards[id].AttachedTo == s.Player.IdentityId)
            yield return new(id,AbilityType.ForcedInterrupt,Effects:[new(EffectKind.Discard,id,id),new(EffectKind.DamageFriendly,id,s.Player.IdentityId,4)]);
    }
}
