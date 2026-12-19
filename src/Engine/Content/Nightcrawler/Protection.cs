using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Nightcrawler;

[Card("48012")]
internal sealed class RogueAlly : CardScript
{
    static IEnumerable<string> Targets(GameState s,string id) => GameEngine.FriendlyCharacters(s)
        .Where(c=>c!=id && GameEngine.CharacterStatus(s,c).Tough==0);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) => !s.RoundUses.ContainsKey(id) && Targets(s,id).Any();
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index) => "Deal 1 damage to copy a friendly character's traits and base powers.";
    public override void UseAbility(GameEngine e,GameState s,string id,string? target) =>
        e.Pause(s,id,"Choose another friendly character.",Targets(s,id).Select(t=>
            (t,e.TargetName(s,t),GameEngine.AsCharacterPlayer(s,t,new Effect(EffectKind.Chosen,id,t)))).ToList());
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        var t=effect.TargetId!;
        UseLimit(s.RoundUses,id);
        foreach(var stat in new[]{Stat.Attack,Stat.Thwart})
            GameEngine.AddLastingEffect(s,new(LastingKind.StatModifier,id,e.BasePower(s,t,stat),Expiry.EndOfRound,id,stat));
        foreach(var trait in e.Traits(s,t).ToArray())
            GameEngine.AddLastingEffect(s,new(LastingKind.Trait,id,1,Expiry.EndOfRound,id,Trait:trait));
        e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,t,1));
    }
}

[Card("48013")]
internal sealed class Northstar : CardScript
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind is WindowKind.BoostRevealed or WindowKind.MinionBoostRevealed && s.Activation is {Attack:true} && w.Amount>0 && s.Cards[id].Status.Tough==0;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        w.Amount=0;
        s.Cards[w.SourceId].Counters["boost:cancelled"]=1;
        e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,id,1));
        return false;
    }
}

[Card("48014")]
internal sealed class ChangeOfFortune : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(s.Phase==Phase.Villain && ev.Kind is EventKind.EnemyDefeated or EventKind.VillainStageDefeated &&
           ev.ByIdentity && s.Cards[id].Ready)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        Exhaust(s,effect.SourceId);
        e.DrawCards(s,2);
    }
}

[Card("48015")]
internal sealed class UnderControl : Cyclops.EnemyUpgrade
{
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) => s.Zones[Zone.Minions]
        .Where(m=>!s.Cards.Values.Any(c=>c.AttachedTo==m && c.DefinitionId=="48015")).ToList();
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.HeroDefended && ev.Amount==0 && ev.SourceId==s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,ev.SourceId)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.TargetId is {} attacker && e.EnemyTargets(s).Contains(attacker))
            e.Prepend(s,new Effect(EffectKind.Damage,effect.SourceId,attacker,4));
    }
}

[Card("48020")]
internal sealed class Astonishing : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked && ev.Defender is {} c && ev.Amount==0 && e.HasTrait(s,c,"X-Men"))
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.RemoveThreat,id,id,1)]);
        if(ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        foreach(var enemy in e.EnemyTargets(s))
        {
            Psylocke.PsiEnergy.StunEnemy(e,s,enemy);
            Psylocke.PsiEnergy.ConfuseEnemy(e,s,enemy);
        }
    }
}

[Card("48021")]
internal sealed class Gambit : CardScript
{
    public override bool HoldsFaceUp => true;
    public override bool ShowsBoostField => true;
    static string? Held(GameState s,string id) => s.Zones[Zone.Captured].FirstOrDefault(c=>s.Cards[c].AttachedTo==id);
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        target==source && stat is Stat.Attack or Stat.Thwart && Held(s,source) is {} card ? e.Definition(s,card).Boost : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(!s.Zones[Zone.Allies].Contains(id)) return;
        if(effect.TargetId is {} card)
        {
            Move(s,card,Zone.Captured);
            s.Cards[card].AttachedTo=id;
            e.EnsureEncounterDeck(s);
            return;
        }
        if(!e.EnsureEncounterDeck(s)) return;
        e.Pause(s,id,"Tuck one card under Gambit.",s.Zones[Zone.EncounterDeck].Take(3).Select(c=>
            (c,e.TargetName(s,c)+" ("+e.Definition(s,c).Boost+" boost)",new List<Effect>{effect with{TargetId=c}})).ToList());
    }
    public override void BeforeLeavingPlay(GameEngine e,GameState s,string id)
    {
        if(Held(s,id) is not {} card) return;
        s.Cards[card].AttachedTo=null;
        Move(s,card,Zone.EncounterDiscard);
    }
}
