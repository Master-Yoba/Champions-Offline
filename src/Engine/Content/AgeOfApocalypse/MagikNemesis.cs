using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45053")]
internal sealed class Darkchilde : CoreSet.ObligationCard
{
    protected override string ConsequenceLabel => "Deal 1 damage to each character you control.";
    protected override void Consequence(GameEngine e,GameState s,string id) =>
        e.Prepend(s,[.. s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Select(c => new Effect(EffectKind.DamageFriendly,id,c,1))]);
}

[Card("45054")]
internal sealed class Belasco : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.SourceId == id && ev.Kind is EventKind.EnemyAttacked or EventKind.EnemySchemed)
            yield return new(id,AbilityType.ForcedResponse,Resolve:() =>
            {
                var discarded = e.DiscardTopOfDeck(s,3);
                if (Ruler.Scheme(s) is {} scheme)
                    foreach (var card in discarded.Where(c => s.Cards[c].Zone == Zone.PlayerDiscard)) Ruler.Hold(s,scheme,card);
            });
    }
}

[Card("45055")]
internal sealed class Ruler : CardScript
{
    internal static string? Scheme(GameState s) => s.Zones[Zone.SideSchemes].FirstOrDefault(c => s.Cards[c].DefinitionId == "45055");
    internal static void Hold(GameState s,string scheme,string card)
    {
        Move(s,card,Zone.Captured);
        s.Cards[card].AttachedTo = scheme;
    }
    public override bool DiscardCapturedOnLeave => true;
    public override bool ThreatRemovalBlocked(GameEngine e,GameState s,string id) => s.Zones[Zone.Minions].Any(c => s.Cards[c].DefinitionId == "45054");
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        if (e.FindCard(s,d => d.Id == "45032") is {} limbo)
        {
            var owner = s.Players.FindIndex(p => p.Id == s.Cards[limbo].OwnerId);
            if (owner < 0) return;
            AsPlayer(s,owner,() =>
            {
                var inDeck = s.Cards[limbo].Zone == Zone.PlayerDeck;
                if (s.Cards[limbo].Zone == Zone.Supports) e.Discard(s,limbo);
                Hold(s,id,limbo);
                if (inDeck) { Shuffle(s,Zone.PlayerDeck,e.Rng); e.EnsurePlayerDeck(s); }
            });
        }
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.SchemeDefeated && ev.TargetId == id &&
            s.Zones[Zone.Captured].FirstOrDefault(c => s.Cards[c].AttachedTo == id && s.Cards[c].DefinitionId == "45032") is {} card)
            yield return new(id,AbilityType.ForcedResponse,Resolve:() =>
            {
                var owner = s.Players.FindIndex(p => p.Id == s.Cards[card].OwnerId);
                if (owner < 0 || s.Players[owner].Eliminated) return;
                AsPlayer(s,owner,() => { Move(s,card,Zone.Supports); s.Cards[card].Ready = true; e.EntersPlay(s,card); });
            });
    }
}

[Card("45056")]
internal sealed class Sym : CardScript
{
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike) =>
        e.Prepend(s,new Effect(EffectKind.AddThreat,id,Ruler.Scheme(s) ?? s.MainScheme.CardId,2));
}

[Card("45057")]
internal sealed class Witchfire : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.AllyDefeated && s.Activation is { Attack:true } a && a.EnemyId == id && a.TargetId == ev.SourceId)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.AddThreat,id,Ruler.Scheme(s) ?? s.MainScheme.CardId,1)]);
    }
}

[Card("45058")]
internal sealed class BattleForLimbo : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var effects = s.Zones[Zone.Minions].Where(m => e.HasTrait(s,m,"Limbo")).SelectMany(m =>
            GameEngine.AsCharacterPlayerOf(s,s.Players.IndexOf(GameEngine.EngagedPlayer(s,m)),
                new Effect(EffectKind.Activate,m,id,Detail:"normal"))).ToArray();
        if (effects.Length == 0) e.Surge(s,id);
        else e.Prepend(s,effects);
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (Ruler.Scheme(s) is {} scheme) e.Prepend(s,new Effect(EffectKind.AddThreat,id,scheme,2));
    }
}
