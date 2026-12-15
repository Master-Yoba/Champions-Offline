using MarvelChampions.Local.Engine;
using static MarvelChampions.Local.Engine.Operations;

// Q3.1: a deck emptied by the card being resolved resets before that card reaches the discard pile, so it is not
// shuffled into the new deck (FFG ruling, April 30, 2026: Fearless Determination with one card left; Masterplan
// emptying the encounter deck; RR v1.8 Player Deck and Encounter Deck: the reset is immediate).
static class DeckResetChecks
{
    public static void Register(GameEngine e,List<(string Name,Func<Task> Run)> tests)
    {
        var k=new Kit(e);
        void Test(string name,Action run)=>tests.Add(("Q3.1 "+name,()=>{run();return Task.CompletedTask;}));
        void Check(bool ok,string why)=>Kit.Check(ok,why);
        GameState Restored(GameState s)=>e.Restore(e.Checkpoint(s));
        GameState Settle(GameState s)=>k.Settle(Restored(s));
        GameState Play(GameState s,string id)
        {s=k.Apply(Restored(s),new(CommandKind.InitiatePlay,s.Player.Id,id));return s.Payment is null?s:k.Apply(s,new(CommandKind.PlayCard,s.Player.Id,id,CardIds:[]));}
        // One card left in the deck and two in the discard pile, then the 0-cost Fearless Determination draws the last card.
        void LastDraw(string identity)
        {
            var s=k.Start(k.Setup(identity,"rhino"),13,true);k.ClearHand(s);
            foreach(var c in s.Zones[Zone.PlayerDeck].ToArray())Move(s,c,Zone.SetAside);
            foreach(var c in s.Zones[Zone.PlayerDiscard].ToArray())Move(s,c,Zone.SetAside);
            var last=k.Put(s,"01088",Zone.PlayerDeck);var old=new[]{k.Put(s,"01089",Zone.PlayerDiscard),k.Put(s,"01090",Zone.PlayerDiscard)};
            var fearless=k.Put(s,"03003",Zone.Hand);
            s=Settle(Play(s,fearless));
            Check(s.Zones[Zone.Hand].Contains(last),"The last card was drawn");
            Check(s.Zones[Zone.PlayerDeck].Count==2&&old.All(s.Zones[Zone.PlayerDeck].Contains),"The new deck is the old discard pile: "+string.Join(",",s.Zones[Zone.PlayerDeck].Select(id=>s.Cards[id].DefinitionId)));
            Check(s.Zones[Zone.PlayerDiscard].SequenceEqual([fearless]),"Fearless Determination is discarded after the reset");
        }
        Test("an event drawing a player's last card resets the deck without itself (Fearless Determination)",()=>LastDraw("captain-america"));
        // Ms. Marvel watches played events, so events resolve through the event-timing path there.
        Test("the same holds when events are tracked (Ms. Marvel)",()=>LastDraw("ms-marvel"));
        Test("a treachery emptying the encounter deck resets it without itself (Masterplan)",()=>
        {
            var s=k.Start(new("spider-man","spider-man-justice-core","rhino","expert",["bomb_scare"]),71,true);k.ClearHand(s);s.Player.Health=s.Player.MaxHealth=50;
            foreach(var zone in new[]{Zone.SideSchemes,Zone.EncounterDeck,Zone.EncounterDiscard})foreach(var c in s.Zones[zone].ToArray())Move(s,c,Zone.SetAside);
            var masterplan=k.Put(s,"01192",Zone.EncounterDeck);var minion=k.Put(s,"01103",Zone.EncounterDeck);var old=k.Put(s,"01104",Zone.EncounterDiscard);
            var acceleration=e.Acceleration(s);
            s=Settle(e.RevealEncounter(s,masterplan));
            Check(e.Acceleration(s)==acceleration+1,"The encounter deck reset once");
            Check(s.Zones[Zone.EncounterDeck].Count==2&&s.Zones[Zone.EncounterDeck].Contains(minion)&&s.Zones[Zone.EncounterDeck].Contains(old),"The new deck is the discard pile at the reset");
            Check(s.Zones[Zone.EncounterDiscard].SequenceEqual([masterplan]),"Masterplan is discarded after the reset");
        });
    }
}
