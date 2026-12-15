using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.CaptainAmerica;

[Card("03026")]
internal sealed class ManOutOfTime : ObligationCard
{
    protected override string ConsequenceLabel=>"Discard half of your hand (rounded down)";
    protected override void Consequence(GameEngine e,GameState s,string id)
    {
        var count=s.Zones[Zone.Hand].Count/2;
        if(count==0)return;
        e.PauseMulti(s,id,"Man Out of Time: discard "+count+" cards.",s.Zones[Zone.Hand].Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.DiscardFromHand,id,c)})).ToList(),count,count);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {if(effect.Kind!=EffectKind.Chosen)base.HandleEffect(e,s,effect);}
}
[Card("03027")]
internal sealed class HitSquad : CardScript
{
    // In player order, each player (M1.4).
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)=>GameEngine.EachPlayer(s,id,()=>e.CountBoostIconsThen(s,id,e.DiscardEncounterCards(s,1),"squad"));
    public override void HandleEffect(GameEngine e,GameState s,Effect effect){if(effect.Detail=="squad")e.Prepend(s,new Effect(EffectKind.DamageFriendly,effect.SourceId,s.Player.IdentityId,e.CountedIcons(s,effect.Cards)));}
}
[Card("03028")]
internal sealed class BaronZemo : CardScript
{
    public override bool BlocksIdentityThwart=>true;
}
[Card("03030","04057","04147")]
internal sealed class HailHydra : CardScript
{
    // Each Hydra minion engaged with a hero attacks that hero; each player not attacked this way searches (M1.4: per player).
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>e.Prepend(s,[.. GameEngine.EachPlayerEffects(s,id,()=>
    {
        var attackers=s.Player.Form==Form.Hero?s.Zones[Zone.Minions].Where(m=>e.HasTrait(s,m,"Hydra")&&GameEngine.EngagedPlayer(s,m)==s.Player).ToList():[];
        // Stun replaces an attack, so it does not count as having attacked for this card.
        var attacked=attackers.Any(m=>s.Cards[m].Status.Stunned==0);
        var effects=attackers.Select(m=>new Effect(EffectKind.Activate,m,id,Detail:"attack")).ToList();
        if(!attacked)effects.Add(new(EffectKind.Chosen,id));return effects;
    })]);
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var candidates=s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).Where(m=>e.Definition(s,m).Type=="minion"&&e.HasTrait(s,m,"Hydra")).ToList();
        if(effect.TargetId is {} chosen){e.PutMinionIntoPlay(s,chosen);Shuffle(s,Zone.EncounterDeck,e.Rng);return;}
        if(candidates.Count==0){Shuffle(s,Zone.EncounterDeck,e.Rng);return;}
        e.Pause(s,effect.SourceId,"Hail Hydra: choose a Hydra minion to put into play.",candidates.Select(m=>(m,e.Definition(s,m).Name,new List<Effect>{new(EffectKind.Chosen,effect.SourceId,m)})).ToList());
    }
}
