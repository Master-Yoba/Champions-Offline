using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Shuri;

[Card("51031")]
internal sealed class Shadow : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        Move(s,id,Zone.Supports);
        e.EntersPlay(s,id);
        s.Cards[id].Counters["doubt"]=4;
    }

    public override int PlayCostModifier(GameEngine e,GameState s,string source,string card) =>
        s.Zones[Zone.Supports].Contains(source)?1:0;

    private static void RemoveDoubt(GameState s,string id)
    {
        if (s.Zones[Zone.Supports].Contains(id) && --s.Cards[id].Counters["doubt"]==0)
            Move(s,id,Zone.VictoryDisplay);
    }

    public override void ThreatThwarted(GameEngine e,GameState s,string id,string source,string scheme,int removed)
    {
        if (source==s.Player.IdentityId || e.Definition(s,source).Type is "event" or "upgrade") RemoveDoubt(s,id);
    }

    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.AttackResolved && ev.ByIdentity ||
            ev.Kind==EventKind.HeroDefended && ev.TargetId==s.Player.IdentityId)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>RemoveDoubt(s,id));
    }
}

[Card("51032")]
internal sealed class Klaw : CardScript
{
    public override void Activating(GameEngine e,GameState s,string id,Activation a)
    {
        if (a.Attack) e.GiveBoostCard(s,a);
    }
}

[Card("51033","51034")]
internal sealed class Music : CardScript
{
    private static string? Find(GameEngine e,GameState s,string code)
    {
        var card=s.Zones[Zone.EncounterDiscard].Concat(s.Zones[Zone.EncounterDeck]).Concat(s.Zones[Zone.SetAside])
            .FirstOrDefault(c=>s.Cards[c].DefinitionId==code);
        if (card!=null && s.Cards[card].Zone==Zone.EncounterDeck)
        {
            Move(s,card,Zone.Resolving);
            Shuffle(s,Zone.EncounterDeck,e.Rng);
        }
        return card;
    }

    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        if (Find(e,s,"51034") is {} minion) e.PutMinionIntoPlay(s,minion);
    }

    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        if (Find(e,s,"51033") is {} scheme) e.PutSideSchemeIntoPlay(s,scheme);
    }

    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.TargetId!=id) yield break;
        if (ev.Kind==EventKind.SchemeDefeated && s.Zones[Zone.Minions].FirstOrDefault(c=>s.Cards[c].DefinitionId=="51034") is {} minion)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.Discard(s,minion));
        if (ev.Kind==EventKind.EnemyDefeated && s.Zones[Zone.SideSchemes].FirstOrDefault(c=>s.Cards[c].DefinitionId=="51033") is {} scheme)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{
                var amount=s.Cards[scheme].Counters["threat"];
                s.Cards[scheme].Counters["threat"]=0;
                e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,amount),new(EffectKind.DefeatScheme,id,scheme));
            });
    }
}

[Card("51035")]
internal sealed class Scream : CardScript
{
    private static void Stun(GameEngine e,GameState s,string id,string character)
    {
        var status=GameEngine.CharacterStatus(s,character);
        if (status.Stunned>0) e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,character,1));
        else status.Stunned=1;
    }

    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        foreach (var character in s.Zones[Zone.Allies].Prepend(s.Player.IdentityId)) Stun(e,s,id,character);
    }

    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a) =>
        Stun(e,s,id,s.Player.IdentityId);
}
