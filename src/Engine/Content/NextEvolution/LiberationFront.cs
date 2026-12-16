using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.NextEvolution;

[Card("40180","40181","40182","40183","40184")]
internal sealed class ExtremeMeasures : CardScript
{
    static IEnumerable<string> Characters(GameState s) => s.Zones[Zone.Allies].Where(c=>Controls(s,c)).Prepend(s.Player.IdentityId);
    public override int ModifyStat(GameEngine e, GameState s, string source, string target, Stat stat) =>
        stat==Stat.HandSize && target==s.Player.IdentityId && s.Cards[source].DefinitionId=="40181" && GameEngine.EngagedWithYou(s,source) ? 1 : 0;
    public override int ReduceAttackFrom(GameEngine e, GameState s, string id, string source) =>
        s.Cards[id].DefinitionId=="40182" && !e.HasTrait(s,source,"Tiny") &&
            (e.Definition(s,source).Type!="event" || !e.HasTrait(s,s.Player.IdentityId,"Tiny")) ? 1 : 0;
    public override void OnMinionEntered(GameEngine e, GameState s, string id, bool deferQuickstrike)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "40180":
                var damage=Characters(s).Select(c=>new Effect(EffectKind.DamageFriendly,id,c,1)).ToList();
                if (Characters(s).Any(c=>GameEngine.CharacterStatus(s,c).Stunned==0))
                    e.Pause(s,id,"Choose a Strobe effect.",[("stun","Stun each character",[new(EffectKind.Chosen,id,Detail:"stun")]),
                        ("damage","Damage each character",damage)]);
                else e.Prepend(s,[..damage]);
                break;
            case "40182": PsionicEncounter.Return(e,s,id,Zone.Upgrades); break;
            case "40183":
                var attack=new Effect(EffectKind.Activate,id,Detail:"attack");
                if (s.Zones[Zone.Supports].Any(c=>Controls(s,c) && e.CanLeavePlay(s,c)))
                    e.Pause(s,id,"Choose a Wildside effect.",[("attack","Wildside attacks",[attack]),
                        ("return","Return a support",[new(EffectKind.Chosen,id,Detail:"support")])]);
                else e.Prepend(s,attack);
                break;
        }
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (s.Cards[id].DefinitionId=="40181" && ev.SourceId==id && ev.Kind is EventKind.EnemySchemed or EventKind.EnemyAttacked)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,Detail:"discard")]);
        if (s.Cards[id].DefinitionId=="40184" && ev.Kind==EventKind.CardEnteredPlay && ev.SourceId is {} card &&
            s.Cards[card].OwnerId!="encounter" && e.Definition(s,card).Cost is >0 and var cost)
            yield return new(id,AbilityType.ForcedResponse,Effects:GameEngine.AsCharacterPlayerOf(s,
                PlayerIndex(s,s.Cards[card].ControllerId??s.Cards[card].OwnerId)??s.CurrentPlayer,new Effect(EffectKind.IndirectDamage,id,Amount:cost)));
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        switch (effect.Detail)
        {
            case "stun": foreach (var c in Characters(s)) GameEngine.CharacterStatus(s,c).Stunned=1; break;
            case "discard": e.DiscardTopOfDeck(s,2*s.Zones[Zone.Hand].Count); break;
            case "support": PsionicEncounter.Return(e,s,effect.SourceId,Zone.Supports); break;
            case "hand": e.ReturnToHand(s,effect.TargetId!); break;
        }
    }
}

[Card("40185","40186","40187","40188","40189")]
internal sealed class MutantInsurrection : CardScript
{
    public override int GrantedKeyword(GameEngine e, GameState s, string source, string target, Keyword keyword) =>
        keyword==Keyword.Toughness && s.Cards[source].DefinitionId=="40189" && s.Zones[Zone.Minions].Contains(target) ? 1 : 0;
    public override void OnSideSchemeEntered(GameEngine e, GameState s, string id)
    {
        var count=GameEngine.FriendlyCharacters(s).Concat(e.EnemyTargets(s)).Count(c=>e.HasTrait(s,c,"Mutant Liberation Front"));
        if (count==0) s.Cards[id].Counters["surge"]=1;
        else s.Cards[id].Counters["threat"]+=2*count;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e, GameState s, string id, GameEvent ev)
    {
        if (ev.SourceId!=id) yield break;
        if ((s.Cards[id].DefinitionId,ev.Kind) is ("40185", EventKind.AttackInitiated or EventKind.SchemeInitiated)
            or ("40187",EventKind.AttackInitiated))
            yield return new(id,AbilityType.ForcedInterrupt,Effects:[new(EffectKind.Chosen,id)]);
        if (ev.Kind==EventKind.EnemyAttacked && s.Cards[id].DefinitionId is "40186" or "40188")
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e, GameState s, Effect effect)
    {
        var id=effect.SourceId;
        int Resources(string type) => s.Zones[Zone.Hand].SelectMany(c=>e.Definition(s,c).Resources).Where(r=>r.Symbol==type).Sum(r=>r.Amount);
        switch (s.Cards[id].DefinitionId)
        {
            case "40185": if (s.Activation is {} a) a.Amount+=Resources("Energy"); break;
            case "40186": e.DiscardTopOfDeck(s,Resources("Physical")); break;
            case "40187":
                int mental=Resources("Mental");
                if (mental>=2) s.Player.Status.Stunned=1;
                if (mental>=4) s.Cards[s.Player.IdentityId].Ready=false;
                break;
            case "40188":
                var charge=s.Cards[id].Counters.GetValueOrDefault("charge")+1;
                s.Cards[id].Counters["charge"]=charge;
                var choices=s.Zones[Zone.Allies].Concat(s.Zones[Zone.Upgrades]).Concat(s.Zones[Zone.Supports])
                    .Where(c=>Controls(s,c) && e.Definition(s,c).Cost>=charge && e.CanLeavePlay(s,c))
                    .Select(c=>(c,"Discard "+e.TargetName(s,c),new List<Effect>{ new(EffectKind.Discard,id,c) })).ToList();
                choices.Add(("damage",$"Take {charge} damage",[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,charge)]));
                e.Pause(s,id,"Choose a Samurai effect.",choices);
                break;
        }
    }
}
