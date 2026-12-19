using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40151","40155","40159")]
internal sealed class Superpower : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Villain.CardId;
    public override IEnumerable<string> GrantedTraits(GameEngine e, GameState s, string source, string target)
    {
        if (s.Cards[source].AttachedTo == target)
            yield return s.Cards[source].DefinitionId switch { "40151"=>"Aerial","40155"=>"Brute",_=>"Psionic" };
    }
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        s.Cards[source].AttachedTo==target && (s.Cards[source].DefinitionId,keyword) is
            ("40151",Keyword.Overkill) or ("40155",Keyword.Steady) or ("40159",Keyword.Retaliate) ? 1 : 0;
}

[Card("40152","40153","40156")]
internal sealed class PowerAttachment : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Villain.CardId;
    public override int AttachedAttackBonus(GameEngine e, GameState s, string source, Activation a) =>
        s.Cards[source].DefinitionId=="40152" && !e.HasTrait(s,a.TargetId,"Aerial") ? 1 : 0;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword==Keyword.Ranged && s.Cards[source].DefinitionId=="40152" && s.Cards[source].AttachedTo==target &&
        s.Activation is { Attack:true } a && !e.HasTrait(s,a.TargetId,"Aerial") ? 1 : 0;
    public override bool BlocksDamageFrom(GameEngine e, GameState s, string id, string source, string target)
    {
        if (s.Cards[id].DefinitionId!="40153" || s.Cards[id].AttachedTo!=target) return false;
        if (!s.Cards.ContainsKey(source)) return true;
        return !e.HasTrait(s,source,"Aerial") && !e.HasKeyword(s,source,Keyword.Ranged) &&
            (e.Definition(s,source).Type=="ally" || !e.HasTrait(s,s.Player.IdentityId,"Aerial"));
    }
    public override int AttackDamageReduction(GameEngine e, GameState s, string id, string target) =>
        s.Cards[id].DefinitionId=="40156" && s.Cards[id].AttachedTo==target ? 1 : 0;
    public override string? AbilityRequiredSymbolFor(GameEngine e, GameState s, string id) =>
        s.Cards[id].DefinitionId switch { "40152"=>"Mental","40153"=>"Energy",_=>"Physical" };
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => 2;
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        CanResolvePaidAbility(e,s,id) && e.CanPaySymbols(s,Enumerable.Repeat(AbilityRequiredSymbolFor(e,s,id)!,2));
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form==Form.Hero && (s.Cards[id].DefinitionId=="40156" || s.Cards[s.Player.IdentityId].Ready);
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id)
    {
        if (s.Cards[id].DefinitionId=="40156") e.EnemyStatus(s,s.Cards[id].AttachedTo!).Tough=1;
        else Exhaust(s,s.Player.IdentityId);
        e.Discard(s,id);
    }
}

[Card("40157")]
internal sealed class ThrownObject : CardScript
{
    public override string? AttachmentTarget(GameEngine e, GameState s, string id) => s.Villain.CardId;
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword==Keyword.Ranged && s.Cards[source].AttachedTo==target ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.Kind==EventKind.EnemyAttacked && ev.SourceId==s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>e.Discard(s,id));
    }
}

[Card("40154","40158","40162")]
internal sealed class PowerTreachery : CardScript
{
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        var v = s.Villain.CardId;
        switch (s.Cards[id].DefinitionId)
        {
            case "40154":
                foreach (var c in GameEngine.FriendlyCharacters(s)) GameEngine.CharacterStatus(s,c).Tough=0;
                e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:e.HasTrait(s,v,"Brute")?4:2,Detail:GameEngine.AmongPlayers));
                break;
            case "40158":
                int order = e.HasTrait(s,v,"Psionic") ? -1 : 1;
                var options = s.Zones[Zone.Upgrades].Where(c=>Controls(s,c)&&e.CanLeavePlay(s,c)).GroupBy(c=>e.Definition(s,c).Cost)
                    .OrderBy(g=>order*g.Key).FirstOrDefault()?
                    .Select(c=>(c,e.TargetName(s,c),new List<Effect>{ new(EffectKind.Discard,id,c), new(EffectKind.Chosen,id,c) })).ToList();
                if (options is {Count:>0}) e.Pause(s,id,"Choose an upgrade to discard.",options);
                else s.Cards[id].Counters["surge"]=1;
                break;
            case "40162":
                e.Prepend(s,[..Enumerable.Repeat(new Effect(EffectKind.RandomDiscard,id),e.HasTrait(s,v,"Aerial")?2:1)]);
                break;
        }
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        if (s.Zones[Zone.Upgrades].Contains(effect.TargetId!)) s.Cards[effect.SourceId].Counters["surge"]=1;
    }
    public override void OnBoostRevealed(GameEngine e, GameState s, string id, Activation a)
    {
        if (!a.Attack || a.EnemyId!=s.Villain.CardId) return;
        if (s.Cards[id].DefinitionId=="40154") a.Piercing=true;
        if (s.Cards[id].DefinitionId=="40162") a.Overkill=true;
    }
}

[Card("40160","40161")]
internal sealed class PsionicObligation : CardScript
{
    static Zone Kind(GameState s,string id) => s.Cards[id].DefinitionId == "40160" ? Zone.Supports : Zone.Allies;
    public override void WhenRevealed(GameEngine e, GameState s, string id)
    {
        e.AttachEncounterCard(s,id,s.Player.IdentityId);
        var ready = s.Zones[Kind(s,id)].Where(c=>Controls(s,c) && s.Cards[c].Ready).ToList();
        if (ready.Count==0) s.Cards[id].Counters["surge"]=1;
        foreach (var c in ready) Exhaust(s,c);
    }
    public override bool BlocksReadying(GameState s, string id, string target)
    {
        var card=s.Cards[target];
        return card.Zone==Kind(s,id) && s.Players.Any(p=>p.IdentityId==s.Cards[id].AttachedTo &&
            p.Id==(card.ControllerId??card.OwnerId));
    }
    public override bool AbilityExhausts => false;
    public override int? AbilityResourceCost(GameEngine e, GameState s, string id) => Kind(s,id)==Zone.Allies ? 2 : null;
    public override string? AbilityRequiredSymbol => "Mental";
    public override bool CanUseAbility(GameEngine e, GameState s, string id) =>
        CanResolvePaidAbility(e,s,id) && (Kind(s,id)==Zone.Supports ? s.Cards[s.Player.IdentityId].Ready :
            e.CanPaySymbols(s,["Mental","Mental"]));
    public override bool CanResolvePaidAbility(GameEngine e, GameState s, string id) =>
        s.Player.Form==Form.AlterEgo && s.Cards[id].AttachedTo==s.Player.IdentityId;
    public override void ResolvePaidAbility(GameEngine e, GameState s, string id) => e.Discard(s,id);
    public override void ActivateAbility(GameEngine e, GameState s, string id, int index, string? target)
    {
        if (Kind(s,id)==Zone.Allies) { e.UseDefaultAbility(s,id,target); return; }
        Exhaust(s,s.Player.IdentityId);
        e.DiscardTopOfDeck(s,s.Zones[Zone.Supports].Count(c=>Controls(s,c)));
        e.Discard(s,id);
    }
}
