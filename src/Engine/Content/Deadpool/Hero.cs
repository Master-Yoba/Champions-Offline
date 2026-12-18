using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Deadpool;

internal static class Pink
{
    internal static int Tokens(GameState s,string? scheme = null) =>
        s.Counters.GetValueOrDefault("acceleration") + s.Cards[scheme ?? s.MainScheme.CardId].Counters.GetValueOrDefault(GameEngine.SchemeAcceleration);
    internal static int Boost(GameEngine e,GameState s,string card) => e.Definition(s,card).Boost + (e.Definition(s,card).BoostStar ? 1 : 0);
    internal static bool CanTake(GameEngine e,GameState s) => s.Player.Status.Tough == 0 && !e.DamageBlocked(s,s.Player.IdentityId);
    internal static void Choose(GameEngine e,GameState s,string id,IEnumerable<string> options,string prompt,string detail = "resolve")
    {
        var choices = Venom.Symbiote.Choices(e,s,options,id,detail);
        if (choices.Count == 1) s.Queue.InsertRange(0,choices[0].Item3);
        else if (choices.Count > 1) e.Pause(s,id,prompt,choices);
    }
}

[Card("44001a","44028")]
internal sealed class Recovery : CardScript
{
    static string Result(GameState s) => $"internal:previous-result:{s.Player.Id}";
    public override int PossibleDiscount(GameState s,string id) => s.Counters.ContainsKey(Result(s)) ? 0 : 2;
    public override int OwnCostModifier(GameEngine e,GameState s,string id) => s.Counters.GetValueOrDefault(Result(s)) >= 2 ? -2 : 0;
    public override bool BeforePayment(GameEngine e,GameState s,string id)
    {
        if (s.Counters.ContainsKey(Result(s))) return false;
        e.Pause(s,id,"Did you win your previous game?",[
            ("won","Yes",[new(EffectKind.Chosen,id,Amount:1)]),
            ("lost","No",[new(EffectKind.Chosen,id,Amount:2)]),
            ("unknown","First game or unsure",[new(EffectKind.Chosen,id,Amount:3)])]);
        return true;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        s.Counters[Result(s)] = effect.Amount;
        e.Prepend(s,new Effect(EffectKind.Target,effect.SourceId,Detail:"pay-open"));
    }
    public override bool ReplaceIdentityDefeat(GameEngine e,GameState s,string source,string identity)
    {
        s.Player.Health = 1;
        if (s.Player.Form == Form.Hero) e.SetForm(s,Form.AlterEgo);
        if (source == identity) e.PlaceAccelerationToken(s);
        else Move(s,source,Zone.Removed);
        return true;
    }
}

[Card("44001b")]
internal sealed class Wade : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        !s.RoundUses.ContainsKey(id) && s.Zones[Zone.Hand].Any(c => e.Discardable(s,c));
    public override void UseAbility(GameEngine e,GameState s,string id,string? target) =>
        Pink.Choose(e,s,id,s.Zones[Zone.Hand].Where(c => e.Discardable(s,c)),"Discard a card","discard");
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if (effect.Detail == "found") { Venom.Symbiote.Found(e,s,effect); return; }
        s.RoundUses[effect.SourceId] = 1;
        Move(s,effect.TargetId!,Zone.PlayerDiscard);
        Venom.Symbiote.Search(e,s,effect.SourceId,c => e.Definition(s,c) is {SetCode:"deadpool",Type:"event"},"Choose a Deadpool event");
    }
}

[Card("44002","44007","44011")]
internal sealed class Acceleration : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        source == target && stat is Stat.Attack or Stat.Thwart ? Math.Min(3,Pink.Tokens(s)) : 0;
    public override Resource[]? DynamicResources(GameEngine e,GameState s,string id) =>
        s.Cards[id].DefinitionId == "44007" ? [.. e.Definition(s,id).Resources,new("Wild",Math.Min(3,Pink.Tokens(s)))] : null;
    public override bool RequiresPlayTarget => false;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) =>
        s.Cards[id].DefinitionId == "44011" ? s.Zones[Zone.MainScheme].ToList() : [];
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if (s.Cards[id].DefinitionId == "44011") s.Cards[id].AttachedTo = target ?? s.MainScheme.CardId;
    }
    public override int TargetThreatModifier(GameEngine e,GameState s,string id) => 2*Pink.Tokens(s,s.Cards[id].AttachedTo);
}

[Card("44003")]
internal sealed class Personality : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var choices = Venom.Symbiote.Choices(e,s,GameEngine.AreaPlayers(s).Where(p => s.Cards[p.IdentityId].Ready && Pink.Tokens(s)>0).Select(p => p.IdentityId),id);
        choices.Add(("token","Place an acceleration token to stun and confuse the villain",[new(EffectKind.Chosen,id)]));
        e.Pause(s,id,"Exhaust an identity to draw or place a token",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if (effect.TargetId is {} target)
        {
            Exhaust(s,target);
            s.Queue.InsertRange(0,GameEngine.AsCharacterPlayer(s,target,new Effect(EffectKind.Draw,effect.SourceId,Amount:Pink.Tokens(s))));
        }
        else
        {
            e.PlaceAccelerationToken(s);
            Psylocke.PsiEnergy.StunEnemy(e,s,s.Villain.CardId);
            Psylocke.PsiEnergy.ConfuseEnemy(e,s,s.Villain.CardId);
        }
    }
}

[Card("44004","44006","44012")]
internal sealed class Effort : CardScript
{
    public override bool TriggersFromHandAtTurnEnd => true;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.PlayerTurnEnded && s.Cards[id].DefinitionId == "44012" && s.Zones[Zone.Hand].Contains(id))
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,1)]);
    }
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) =>
        s.Player.Form == Form.Hero && (s.Cards[id].DefinitionId == "44012" ? s.Player.MaxHealth > s.Player.Health : Pink.CanTake(e,s));
    public override bool RequiresPlayTarget => true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) =>
        s.Cards[id].DefinitionId == "44006" ? e.SchemeTargets(s,id) : e.EnemyTargets(s,true);
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if (e.CancelLabelled(s,id)) return;
        if (target == null) Pink.Choose(e,s,id,PlayTargets(e,s,id),"Choose a target");
        else Amount(e,s,id,target);
    }
    static void Amount(GameEngine e,GameState s,string id,string target)
    {
        if (s.Cards[id].DefinitionId == "44012")
            e.Prepend(s,new Effect(EffectKind.Damage,id,target,s.Player.MaxHealth-s.Player.Health,Detail:"attack"));
        else e.Pause(s,id,"How much damage will you take?",Enumerable.Range(1,s.Player.Health)
            .Select(n => (n.ToString(),$"Take {n} damage",new List<Effect>{ new(EffectKind.Chosen,id,target,n,Detail:"pay") })).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (x.Detail == "resolve") { Amount(e,s,x.SourceId,x.TargetId!); return; }
        if (x.Detail == "pay")
        {
            // Damage can trigger a scheme leaving play before the paid effect resolves.
            e.Prepend(s,x with { Detail = "paid" });
            e.DamageCharacter(s,s.Player.IdentityId,x.Amount,resolved:true);
            return;
        }
        bool thwart = s.Cards[x.SourceId].DefinitionId == "44006";
        if (thwart ? e.SchemeTargets(s,x.SourceId).Contains(x.TargetId!) : e.EnemyTargets(s).Contains(x.TargetId!))
            e.Prepend(s,new Effect(thwart ? EffectKind.RemoveThreat : EffectKind.Damage,x.SourceId,x.TargetId,x.Amount,Detail:thwart ? "scheme" : "attack"));
    }
}

[Card("44005")]
internal sealed class Meta : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind == WindowKind.EncounterReveal && s.Player.Form == Form.Hero && s.Cards[w.SourceId].OwnerId == "encounter";
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        s.Queue.RemoveAll(x => x.Kind == EffectKind.FinishReveal && x.SourceId == w.SourceId);
        e.Discard(s,w.SourceId);
        w.Cancelled = true;
        e.FinishWindow(s);
        e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,Pink.Boost(e,s,w.SourceId)));
        return true;
    }
}

[Card("44008")]
internal sealed class Truck : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind == EventKind.Recovered && ev.SourceId is {} c && s.Cards[id].Ready && !s.Cards[c].Ready && CanReady(s,c))
            yield return new(id,AbilityType.Response,Offer: ("Exhaust Chimichanga Truck to ready?","ready","Ready"),Effects:[new(EffectKind.Chosen,id,c)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        Exhaust(s,x.SourceId);
        Ready(s,x.TargetId!);
    }
}

[Card("44010","44052")]
internal sealed class Weapon : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Player.Form == Form.Hero && e.EnemyTargets(s,true).Count > 0 &&
        (s.Cards[id].DefinitionId == "44010" ? Pink.CanTake(e,s) && s.Cards[id].Ready : Icons.Count(e,s)>0);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        bool katana = s.Cards[id].DefinitionId == "44010";
        int n = katana ? 2 : Icons.Count(e,s);
        if (katana) { Exhaust(s,id); e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,1)); }
        else e.Discard(s,id);
        if (!e.CancelLabelled(s,id)) e.QueueTarget(s,id,EffectKind.Damage,n,"attack");
    }
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) => e.EnemyTargets(s,true);
    public override bool RangedAttack(GameState s,string id) => s.Cards[id].DefinitionId == "44052";
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        source == target && keyword == Keyword.Piercing && s.Cards[source].DefinitionId == "44010" ? 1 : 0;
}
