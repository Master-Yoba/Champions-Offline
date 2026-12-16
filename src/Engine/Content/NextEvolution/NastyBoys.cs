using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40112","40113","40114","40115","40116")]
internal sealed class NastyBoy : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind != EventKind.AttackInitiated || ev.SourceId != id) yield break;
        switch (s.Cards[id].DefinitionId)
        {
            case "40112":
                yield return new(id,AbilityType.ForcedInterrupt,Effects:[new(EffectKind.Chosen,id,Detail:"exhaust")]);
                break;
            case "40114":
                yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>s.Activation!.Piercing=true);
                break;
            case "40116":
                yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>
                {
                    int growth = s.Cards[id].Counters.GetValueOrDefault("growth") + 1;
                    s.Cards[id].Counters["growth"] = growth;
                    s.Activation!.Amount += growth;
                });
                break;
        }
    }
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (s.Cards[id].DefinitionId == "40115")
            foreach (var c in s.Zones[Zone.Allies].Where(c=>Controls(s,c)).Prepend(s.Player.IdentityId))
                GameEngine.CharacterStatus(s,c).Stunned = 1;
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "40112": e.Prepend(s,new Effect(EffectKind.Chosen,id,Detail:"exhaust")); break;
            case "40114" when a.Attack && a.EnemyId == s.Villain.CardId: a.Piercing = true; break;
            case "40115": s.Player.Status.Stunned = 1; break;
        }
    }
    public override void AfterActivation(GameEngine e, GameState s, string id, Activation a, bool asBoost)
    {
        if (!asBoost || s.Cards[id].DefinitionId != "40113") return;
        Move(s,id,Zone.EncounterDeck);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => MarauderTactics.Affect(e,s,effect);
}

[Card("40117")]
internal sealed class GetNasty : CardScript
{
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat == Stat.Attack && s.Zones[Zone.Minions].Contains(target) ? 1 : 0;
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        s.Cards[id].Counters["threat"] += s.Zones[Zone.Minions].Sum(c=>e.HasTrait(s,c,"Nasty Boy") ? 2 : 1);
        var options = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard])
            .Where(c=>e.Definition(s,c).Type=="minion" && e.HasTrait(s,c,"Nasty Boy"))
            .Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList();
        if (options.Count > 0) e.Pause(s,id,"Choose a Nasty Boy to reveal.",options);
        else Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        Move(s,effect.TargetId!,Zone.Resolving);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
        e.Prepend(s,new Effect(EffectKind.RevealCard,effect.TargetId!));
    }
}
