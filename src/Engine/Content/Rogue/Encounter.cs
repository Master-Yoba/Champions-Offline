using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Rogue;

[Card("38024")]
internal sealed class DeadlyTouch : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(Contact.Host(s) is {} c && GameEngine.CharacterPlayer(s,c)>=0)
            e.Prepend(s,GameEngine.AsCharacterPlayer(s,c,new Effect(EffectKind.DamageFriendly,id,c,2)).ToArray());
        else e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,2));
    }
}

[Card("38025","38026")]
internal sealed class Mystique : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id && s.Cards[id].Zone==Zone.Minions ||
           ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var pool=GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Concat(s.Zones[Zone.EncounterDiscard]);
        if(s.Cards[x.SourceId].DefinitionId=="38025")pool=pool.Concat(s.Zones[Zone.SetAside]);
        if(pool.FirstOrDefault(c=>s.Cards[c].DefinitionId=="38027") is {} card)
        {Move(s,card,Zone.PlayerDeck);Shuffle(s,Zone.PlayerDeck,e.Rng);}
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}

[Card("38027")]
internal sealed class Misled : MutantGenesis.ShapeshifterTreachery
{
    public override void EnteredHand(GameEngine e,GameState s,string id)=>e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,2));
}

[Card("38029","38030","38031")]
internal sealed class Reaver : CardScript
{
    public override void InitializeInPlay(GameEngine e, GameState s, string id)
    {
        if (s.Phase == Phase.Mulligan) s.Cards[id].Counters[GameEngine.RevealAfterMulligan] = 1;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(s.Phase!=Phase.Mulligan && ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var n=s.Zones[Zone.Minions].Count(m=>GameEngine.EngagedPlayer(s,m)==s.Player && e.HasTrait(s,m,"Reaver"));
        switch(s.Cards[x.SourceId].DefinitionId)
        {
            case "38029":
                if(s.Zones[Zone.EncounterDiscard].LastOrDefault(c=>e.Definition(s,c).Type=="minion" && e.HasTrait(s,c,"Reaver")) is {} m)
                {Move(s,m,Zone.Resolving);e.Prepend(s,new Effect(EffectKind.RevealCard,m));}
                break;
            case "38030":e.Prepend(s,new Effect(EffectKind.AddThreat,x.SourceId,s.MainScheme.CardId,n));break;
            default:e.Prepend(s,new Effect(EffectKind.IndirectDamage,x.SourceId,Amount:n));break;
        }
    }
}

[Card("38032","38033")]
internal sealed class Enhanced : CardScript
{
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        if(GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId=="38035") is {} a)
        {Move(s,a,Zone.Attachments);s.Cards[a].AttachedTo=id;e.EntersPlay(s,a);}
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}

[Card("38034")]
internal sealed class Reavers : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(e.DiscardUntil(s,d=>d.Type=="minion" && d.Traits.Contains("Reaver")) is {} m)e.Prepend(s,new Effect(EffectKind.RevealCard,m));
    }
}

[Card("38035")]
internal sealed class Cybernetics : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e,GameState s,string id)=>s.Zones[Zone.Minions].ToList();
    public override bool BlocksDamageTo(GameEngine e,GameState s,string id,string target)=>s.Cards[id].AttachedTo==target;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked && ev.SourceId==s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.Discard(s,id));
    }
}
