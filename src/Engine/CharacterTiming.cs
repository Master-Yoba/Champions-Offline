using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    internal void DefeatCharacter(GameState s,string id)
    {
        if(DiscardVulnerable(s,id))return;
        // A defeated ally may remain in play while its interrupt resolves. Removing an
        // unrelated HP modifier must not open the same defeat a second time.
        if(s.Window is {Kind:WindowKind.CharacterDefeat} current&&current.TargetId==id||s.Queue.Any(e=>e.Resume is {Kind:WindowKind.CharacterDefeat} pending&&pending.TargetId==id))return;
        if (s.Cards[id].Counters.ContainsKey("internal:lethal-consequence") && Script(s,id).ReplaceConsequentialDefeat(this,s,id))
        {
            s.Cards[id].Counters.Remove("internal:lethal-consequence");
            s.Cards[id].Counters.Remove(ExcessConsequentialDamage);
            return;
        }
        if (id == s.Player.IdentityId && s.Player.Health == 0 &&
            AreaPlayers(s).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades]).Prepend(id).ToList()
                .Any(source => Script(s,source).ReplaceIdentityDefeat(this,s,source,id))) return;
        var w=new InterruptWindow{Kind=WindowKind.CharacterDefeat,SourceId=id,TargetId=id};
        if(Options(s,w).Count==0){FinishCharacterDefeat(s,id);return;}
        w.Id=NextId(s);s.Window=w;
    }
    private void FinishCharacterDefeat(GameState s,string id)
    {
        if(s.Players.FirstOrDefault(p=>p.IdentityId==id) is {} player){if(player.Health==0)EliminatePlayer(s,player);}
        else if(s.Zones[Zone.Allies].Contains(id)&&s.Cards[id].Damage>=HitPoints(s,id))
        {
            var excess=s.Cards[id].Counters.ContainsKey(ExcessConsequentialDamage);
            var consequential=s.Cards[id].Counters.ContainsKey("internal:lethal-consequence");
            Count(s,"alliesDefeated");Discard(s,id,defeated:true);
            if(s.Zones[Zone.PlayerDiscard].Contains(id)){Script(s,id).WhenDefeated(this,s,id,excess);if(s.Zones[Zone.PlayerDiscard].Contains(id))QueueTriggers(s,CollectTriggers(s,new(EventKind.AllyDefeated,id,id,Amount:consequential?1:0)),prepend:true);}
        }
    }
    // On an ally: the excess consequential damage it took, until it is defeated by it (SP//dr).
    internal const string ExcessConsequentialDamage="internal:excess-consequential";
    private void OfferTriggerOrder(GameState s,List<TriggerOffer> offers)
    {
        if(offers.Count==0)return;
        Pause(s,offers[0].SourceId,"Choose a response to resolve, or pass the remaining responses.",offers.Select((o,i)=>(i.ToString(),Definition(s,o.SourceId).Name+": "+o.Label,
            o.Effects.Append(new Effect(EffectKind.OfferTriggers,o.SourceId,Offers:offers.Where((_,n)=>n!=i).ToList())).ToList())).ToList(),true);
    }
}
