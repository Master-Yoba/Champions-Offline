using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40132","40133","40134","40135")]
internal sealed class BlackTom : CardScript
{
    static bool Willow(GameState s,string c) => s.Cards[c].DefinitionId=="40133";
    public override bool PreventsDamage(GameEngine e, GameState s, string id, string source) =>
        s.Cards[id].DefinitionId=="40132" && s.Zones[Zone.Minions].Any(c=>Willow(s,c));
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword==Keyword.Surge && s.Cards[source].DefinitionId=="40134" && Willow(s,target) ? 1 : 0;
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        if (s.Cards[id].DefinitionId=="40132") Search(e,s,false);
    }
    static void Search(GameEngine e, GameState s, bool reveal)
    {
        var willow = s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c=>Willow(s,c));
        if (willow != null)
        {
            if (reveal) { Move(s,willow,Zone.Resolving); e.Prepend(s,new Effect(EffectKind.RevealCard,willow)); }
            else e.PutMinionIntoPlay(s,willow);
        }
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (Willow(s,id)) s.Player.Status.Stunned = 1;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (Willow(s,id) && ev.Kind==EventKind.EnemyAttacked && ev.SourceId==id && ev.Amount>0 &&
            ev.TargetId is {} target && GameEngine.FriendlyCharacters(s).Contains(target))
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>GameEngine.CharacterStatus(s,target).Stunned=1);
    }
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var attacks = GameEngine.EachPlayerEffects(s,id,()=>s.Zones[Zone.Minions].Where(c=>Willow(s,c) && GameEngine.EngagedWithYou(s,c))
            .Select(c=>new Effect(EffectKind.Activate,c,id,Detail:"attack")).ToList()).ToList();
        if (!s.Zones[Zone.Minions].Any(c=>Willow(s,c) && GameEngine.EngagedWithYou(s,c) && s.Cards[c].Status.Stunned==0))
            attacks.Add(new(EffectKind.Chosen,id));
        e.Prepend(s,[..attacks]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect) => Search(e,s,true);
}
