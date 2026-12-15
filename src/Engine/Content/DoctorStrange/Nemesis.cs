using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.DoctorStrange;

[Card("09027")]
internal sealed class PhysicalToll : ObligationCard
{
    // The next event you play costs 3 additional resources; the obligation's effect ends once you have
    // played an event (kept as a lasting cost increase consumed by that event).
    protected override string ConsequenceLabel=>"The next event you play costs 3 additional resources";
    protected override void Consequence(GameEngine e,GameState s,string id)
    {
        GameEngine.AddLastingEffect(s,new(LastingKind.CostReduction,id,-3,Expiry.UntilUsed,CardType:"event",ConsumeOnPlay:true){Player=s.Player.Id});
        Emit(s,"Cost","Physical Toll: your next event costs 3 additional resources.",id);
    }
}
[Card("09028")]
internal sealed class BaronMordo : CardScript
{
    // Forced Interrupt: when Baron Mordo attacks you, discard the top card of your deck. Its printed
    // resource: physical, you are stunned; energy, take 2 damage; mental, you are confused; wild, all.
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind!=EventKind.AttackInitiated||ev.SourceId!=id||ev.AtAlly)yield break;
        yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>
        {
            if(e.DiscardTopOfDeck(s,1).FirstOrDefault() is not {} card)return;
            var printed=e.Definition(s,card).Resources.Select(r=>r.Symbol).ToHashSet();bool Has(string symbol)=>printed.Contains(symbol)||printed.Contains("Wild");
            if(Has("Physical")){s.Player.Status.Stunned=1;Emit(s,"Status","Baron Mordo: you are stunned.",id);}
            if(Has("Mental")){s.Player.Status.Confused=1;Emit(s,"Status","Baron Mordo: you are confused.",id);}
            if(Has("Energy"))e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,2));
        });
    }
}
[Card("09029")]
internal sealed class OpenTheDarkDimension : CardScript
{
    // When Revealed: place the top Invocation card facedown under this scheme. When Defeated (or on
    // leaving play otherwise), it is shuffled back into the Invocation deck (GameEngine.Discard).
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)=>e.CaptureInvocationTop(s,id);
}
[Card("09030")]
internal sealed class Counterspell : CardScript
{
    // Attach to your hero. Forced Interrupt: when you play an event, cancel its effects and discard it;
    // then discard Counterspell. In alter-ego form it has no target: discarded, no surge (FFG ruling).
    public override string? AttachmentTarget(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero?s.Player.IdentityId:null;
    public override bool DiscardWithoutTarget=>true;
    public override bool CancelsPlayedEvents=>true;
}
[Card("09031")]
internal sealed class Thoughtcasting : CardScript
{
    // When Revealed: discard a card from your hand with the highest cost; alter-ego: place threat on the
    // main scheme equal to its printed cost; hero: take that much damage.
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var hand=s.Zones[Zone.Hand].ToList();if(hand.Count==0)return;
        var highest=hand.Max(c=>e.Definition(s,c).Cost);
        var tied=hand.Where(c=>e.Definition(s,c).Cost==highest).GroupBy(c=>s.Cards[c].DefinitionId).Select(g=>g.First()).ToList();
        if(tied.Count==1){HandleEffect(e,s,new(EffectKind.Chosen,id,tied[0]));return;}
        e.Pause(s,id,"Thoughtcasting: discard a card with the highest cost.",tied.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var card=effect.TargetId!;if(!s.Zones[Zone.Hand].Contains(card))return;
        Move(s,card,Zone.PlayerDiscard);var cost=e.Definition(s,card).Cost;
        Emit(s,"Discard","Thoughtcasting discarded "+e.Definition(s,card).Name+".",card);
        if(cost<=0)return;
        if(s.Player.Form==Form.Hero)e.Prepend(s,new Effect(EffectKind.DamageFriendly,effect.SourceId,s.Player.IdentityId,cost));
        else e.Prepend(s,new Effect(EffectKind.AddThreat,effect.SourceId,s.MainScheme.CardId,cost));
    }
}
