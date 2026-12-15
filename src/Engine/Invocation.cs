using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

// Doctor Strange's Invocation deck (rulesheet, "The Invocation Deck"): its top card is faceup during
// the game (after the mulligan, FFG ruling). A card whose "Special" ability resolves goes to the
// deck's own discard pile; an empty Invocation deck is reshuffled from that pile at no penalty.
// Invocation cards are resolved, not played (RR FAQ, Depowered): no cost modifiers, no event windows.
public sealed partial class GameEngine
{
    public string? InvocationTop(GameState s)=>s.Zones[Zone.InvocationDeck].FirstOrDefault();
    public string? PaidAbilityName(GameState s,string id)=>Script(s,id).PaidAbilityName(this,s,id);
    internal bool IsInvocationCard(GameState s,string id)=>Identity(s).InvocationSet is {} set&&Definition(s,id).SetCode==set;
    internal void EnsureInvocationDeck(GameState s)
    {
        if(s.Zones[Zone.InvocationDeck].Count>0||s.Zones[Zone.InvocationDiscard].Count==0)return;
        foreach(var id in s.Zones[Zone.InvocationDiscard].ToArray())Move(s,id,Zone.InvocationDeck);
        Shuffle(s,Zone.InvocationDeck,random);
        Emit(s,"Shuffle","Shuffled the Invocation discard pile into the Invocation deck.");
    }
    // Resolve the Special ability of the top Invocation card. The card stays out of the deck while
    // it resolves, so the next card is already revealed (FFG ruling, Sep 2025). `backOnTop`: Master of
    // the Mystic Arts places it back on top afterwards, after any reshuffle.
    internal void ResolveInvocation(GameState s,string source,bool backOnTop=false)
    {
        var id=InvocationTop(s)??throw new RuleViolation("The Invocation deck is empty");
        Move(s,id,Zone.Resolving);
        Emit(s,"Invocation",TargetName(s,source)+" resolved "+Definition(s,id).Name+".",id);
        var pending=s.Queue.ToList();s.Queue.Clear();
        Script(s,id).InvocationSpecial(this,s,id);
        if(s.Phase==Phase.GameOver)return;
        s.Queue.Add(new(EffectKind.FinishInvocation,id,Detail:backOnTop?"top":null));
        s.Queue.AddRange(pending);
    }
    private void FinishInvocation(GameState s,Effect e)
    {
        var id=e.SourceId;
        if(s.Cards[id].Zone!=Zone.Resolving)return;
        Move(s,id,Zone.InvocationDiscard);s.Cards[id].Counters.Clear();
        EnsureInvocationDeck(s);
        if(e.Detail!="top")return;
        s.Zones[s.Cards[id].Zone].Remove(id);s.Cards[id]=s.Cards[id] with {Zone=Zone.InvocationDeck};s.Zones[Zone.InvocationDeck].Insert(0,id);
        Emit(s,"Invocation","Placed "+Definition(s,id).Name+" back on top of the Invocation deck.",id);
    }
    // Stephen Strange's Natural Talent and Wong: discard the top card of the Invocation deck.
    internal void DiscardInvocationTop(GameState s,string source)
    {
        if(InvocationTop(s) is not {} top)return;
        Move(s,top,Zone.InvocationDiscard);
        Emit(s,"Discard",TargetName(s,source)+" discarded "+Definition(s,top).Name+" from the Invocation deck.",top);
        EnsureInvocationDeck(s);
    }
    // Open the Dark Dimension: the top Invocation card goes facedown under a scheme; when that card
    // leaves play it is shuffled back into the Invocation deck (Discard).
    internal void CaptureInvocationTop(GameState s,string holder)
    {
        if(InvocationTop(s) is not {} top)return;
        Move(s,top,Zone.Captured);s.Cards[top].AttachedTo=holder;
        Emit(s,"Invocation","Placed the top Invocation card facedown under "+TargetName(s,holder)+".",top,holder);
        EnsureInvocationDeck(s);
    }
    private void ReturnInvocation(GameState s,string id)
    {
        Move(s,id,Zone.InvocationDeck);s.Cards[id].AttachedTo=null;Shuffle(s,Zone.InvocationDeck,random);
        Emit(s,"Shuffle","Shuffled "+Definition(s,id).Name+" into the Invocation deck.",id);
    }
}
