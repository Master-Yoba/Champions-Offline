using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.MsMarvel;

[Card("05025")]
internal sealed class HomeByDawn : ObligationCard
{
    protected override string ConsequenceLabel=>"Discard a Persona support, or surge if none";
    protected override void Consequence(GameEngine e,GameState s,string id)
    {
        var supports=s.Zones[Zone.Supports].Where(c=>e.HasTrait(s,c,"Persona")).ToList();
        if(supports.Count==0){s.Cards[id].Counters["surge"]=1;return;}
        e.Pause(s,id,"Home by Dawn: discard a Persona support.",supports.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Discard,id,c)})).ToList());
    }
}
[Card("05026")]
internal sealed class GenerationWhy : CardScript
{
    // Each ally and Persona support in play (every player's), from each player's deck (M1.4).
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        var count=0;GameEngine.EachPlayer(s,id,()=>count+=s.Zones[Zone.Allies].Count+s.Zones[Zone.Supports].Count(c=>e.HasTrait(s,c,"Persona")));
        GameEngine.EachPlayer(s,id,()=>e.DiscardTopOfDeck(s,count));
    }
}
[Card("05027")]
internal sealed class ThomasEdison : CardScript
{
    // "While you are engaged with another minion": the player he is engaged with, whoever attacks (M1, Q2 LC-83).
    public override bool PreventsDamage(GameEngine e,GameState s,string id,string source)=>s.Zones[Zone.Minions].Any(c=>c!=id&&GameEngine.EngagedPlayer(s,c)==GameEngine.EngagedPlayer(s,id));
}
[Card("05028")]
internal sealed class GiantRobot : CardScript
{
    public override bool PreventsDamage(GameEngine e,GameState s,string id,string source)=>!s.LastingEffects.Any(l=>l.Kind==LastingKind.BlankText&&l.TargetId==id);
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero&&PreventsDamage(e,s,id,id)&&e.CanPaySymbol(s, "Mental", id);
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>1;
    public override string AbilityRequiredSymbol=>"Mental";
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>CanUseAbility(e,s,id);
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)=>GameEngine.AddLastingEffect(s,new(LastingKind.BlankText,id,0,Expiry.EndOfPhase,id));
}
[Card("05029")]
internal sealed class Harvest : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var supports=s.Zones[Zone.Supports].Where(c=>e.HasTrait(s,c,"Persona")&&s.Cards[c].Ready).ToList();
        foreach(var c in supports)Exhaust(s,c);
        if(supports.Count==0)s.Cards[id].Counters["surge"]=1;else if(s.Villain.Health<s.Villain.MaxHealth)e.Heal(s,s.Villain.CardId,supports.Count);
    }
}
