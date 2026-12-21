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
            AreaPlayers(s).SelectMany(p => s.ZonesOf(s.Players.IndexOf(p))[Zone.Upgrades]).Prepend(id).Append(s.MainScheme.CardId).ToList()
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
    // Old combined decisions stored every unchosen offer on each branch.
    // Reconstruct from the first two branches and issue fresh decision IDs.
    private void RestoreResponseGroup(GameState s)
    {
        if (s.Players.Count < 2 || s.Decision is not { Prompt: "Choose a response to resolve, or pass the remaining responses." } d ||
            d.Options.Count < 3 || d.Options[0].Effects?.LastOrDefault()?.Offers is not { Count: > 0 } rest ||
            d.Options[1].Effects?.LastOrDefault()?.Offers is not [var first, ..]) return;
        s.Decision = null;
        OfferTriggerOrder(s, new(EffectKind.OfferTriggers, first.SourceId, Offers:[first, .. rest]));
    }

    // One timing occurrence. Each branch carries its own immutable continuation.
    private void OfferTriggerOrder(GameState s, Effect group)
    {
        if (group.Offers is not { Count: > 0 } offers) return;
        var order = AreaPlayers(s).Select(p => p.Id).ToList();
        var start = Math.Max(0, order.IndexOf(group.Rotation?.NextPlayerId!));
        var rotated = order.Skip(start).Concat(order.Take(start)).ToList();
        var remaining = offers.Select(o => o.PlayerId != null ? o : o with
        {
            PlayerId = o.Effects.FirstOrDefault() is { Kind:EffectKind.SetPlayer, Detail:"perspective" } seat
                ? s.Players[seat.Amount].Id : s.Player.Id
        }).Where(o => order.Contains(o.PlayerId!) && (!PerilActive(s) || o.PlayerId == s.Player.Id)).ToList();
        // Recheck only uninitiated offers. Never replay a trigger or its costs to test eligibility.
        remaining.RemoveAll(o =>
        {
            var seat = s.Players.FindIndex(p => p.Id == o.PlayerId);
            if (o.PersonalZone is {} zone && !s.ZonesOf(seat)[zone].Contains(o.SourceId)) return true;
            return !AsPlayer(s,seat,() => Script(s,o.SourceId).CanStillRespond(s,o.SourceId));
        });
        var owner = rotated.FirstOrDefault(id => group.Rotation?.Passed.Contains(id) != true && remaining.Any(o => o.PlayerId == id));
        if (owner == null) return;
        var next = order[(order.IndexOf(owner) + 1) % order.Count];
        var own = remaining.Where(o => o.PlayerId == owner).ToList();
        var source = own[0].SourceId;
        var home = s.CurrentPlayer;
        (s.Perspectives ??= []).Add(home);
        s.CurrentPlayer = s.Players.FindIndex(p => p.Id == owner);
        List<Effect> Continue(TriggerOffer? chosen)
        {
            // Older offers include another perspective pair. It is balanced
            // inside this one and must finish before the next player's turn.
            List<Effect> effects = [.. chosen?.Effects ?? [], EndPerspective(source)];
            var rest = remaining.Where(o => !ReferenceEquals(o, chosen)).ToList();
            if (rest.Count > 0)
                effects.Add(new Effect(EffectKind.OfferTriggers, rest[0].SourceId, Offers:rest)
                    { Rotation = new(next, chosen == null ? [.. group.Rotation?.Passed ?? [], owner] : []) });
            return effects;
        }
        var choices = own.Select((o,i) => (own.Count == 1 ? o.Value : i.ToString(),
            own.Count == 1 ? o.Label : Definition(s,o.SourceId).Name + ": " + o.Label, Continue(o))).ToList();
        Pause(s,source,own.Count == 1 ? own[0].Prompt : "Choose a response to resolve, or pass.",choices,true,offered:own.Count == 1 ? own[0].Presentation : null);
        s.Decision!.Options[^1] = s.Decision.Options[^1] with { Effects = Continue(null) };
    }

    // Resolve the spender's choice before continuing the payment queue.
    internal void PrependPaymentOffer(GameState s, string payingFor, TriggerOffer offer) =>
        Prepend(s, new Effect(EffectKind.OfferTriggers, offer.SourceId, payingFor, Detail: "single", Offers: [offer]));
}
