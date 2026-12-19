using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Magneto;

[Card("49001a")]
internal sealed class MagneticPull : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        !s.RoundUses.ContainsKey("pull:"+id) && s.Zones[Zone.PlayerDeck].Count>0;
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index) => "Discard until you find a Magnetic card and add it to your hand.";
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        UseLimit(s.RoundUses,"pull:"+id);
        var deck=s.Zones[Zone.PlayerDeck];
        var index=deck.FindIndex(c=>e.HasTrait(s,c,"Magnetic"));
        var discarded=e.DiscardTopOfDeck(s,index<0?deck.Count:index+1);
        var found=discarded.LastOrDefault(c=>e.HasTrait(s,c,"Magnetic"));
        if(found!=null && s.Cards[found].Zone is Zone.PlayerDiscard or Zone.PlayerDeck) Move(s,found,Zone.Hand);
        e.QueueTriggers(s,e.CollectTriggers(s,new(EventKind.DeckSearchResolved,id,found,discarded.Count,Discarded:discarded)),prepend:false);
    }
}

[Card("49001b")]
internal sealed class Survivor : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.FormChanged && ev.SourceId==id && s.Player.Form==Form.AlterEgo && s.Zones[Zone.PlayerDiscard].Count>0)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        foreach(var c in s.Zones[Zone.PlayerDiscard].TakeLast(3).ToArray()) Move(s,c,Zone.PlayerDeck);
        Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}

[Card("49002")]
internal sealed class Asteroid : CardScript
{
    static string? Top(GameEngine e,GameState s)=>s.Zones[Zone.PlayerDiscard].LastOrDefault(c=>e.HasTrait(s,c,"Magnetic"));
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Player.Form==Form.AlterEgo && s.Cards[id].Ready && (Top(e,s)!=null || e.HealTargets(s).Contains(s.Player.IdentityId));
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index) => "Shuffle back the topmost Magnetic card and heal 1 damage.";
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        if(Top(e,s) is {} c) {Move(s,c,Zone.PlayerDeck); Shuffle(s,Zone.PlayerDeck,e.Rng);}
        e.Prepend(s,new Effect(EffectKind.Heal,id,s.Player.IdentityId,1,Optional:true));
    }
}

[Card("49003")]
internal sealed class Helmet : CardScript
{
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        target==s.Player.IdentityId && s.Player.Form==Form.Hero && keyword==Keyword.Steady ? 1:0;
    public override bool ResourceFor(GameEngine e,GameState s,string id,string? payingFor) =>
        payingFor!=null && e.HasTrait(s,payingFor,"Magnetic");
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id) => s.Cards[id].Ready ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id) => Exhaust(s,id);
}

[Card("49004","49005")]
internal sealed class PullResponse : CardScript
{
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target) =>
        s.Cards[source].DefinitionId=="49005" && target==s.Player.IdentityId && s.Player.Form==Form.Hero ? ["Aerial"] : [];
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind!=EventKind.DeckSearchResolved || ev.SourceId!=s.Player.IdentityId || ev.TargetId==null) yield break;
        if(s.Cards[id].DefinitionId=="49005")
        {
            if(s.Cards[id].Ready && !s.Cards[s.Player.IdentityId].Ready && CanReady(s,s.Player.IdentityId))
                yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,Detail:"ready")]);
            yield break;
        }
        var icons=ev.Discarded!.SelectMany(c=>e.Definition(s,c).Resources).Select(r=>r.Symbol).Distinct().ToList();
        if(icons.Any(i=>i!="Wild")) yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,Symbols:icons)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.Detail=="ready") {Exhaust(s,effect.SourceId); Ready(s,s.Player.IdentityId); return;}
        foreach(var (symbol,stat) in new[]{("Mental",Stat.Thwart),("Physical",Stat.Attack),("Energy",Stat.Defense)})
            if(effect.Symbols!.Contains(symbol))
                GameEngine.AddLastingEffect(s,new(LastingKind.StatModifier,effect.SourceId,1,Expiry.EndOfRound,s.Player.IdentityId,stat));
    }
}

[Card("49006")]
internal sealed class MagneticBubble : CardScript
{
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        target==s.Player.IdentityId && keyword==Keyword.Retaliate && s.Player.Form==Form.Hero ? 1:0;
    public override int ForcedIdentityDamagePrevention(GameEngine e,GameState s,string id,int amount)
    {
        if((s.Cards[id].Damage+=amount)>=6) e.Discard(s,id);
        return amount;
    }
}

[Card("49007")]
internal sealed class Wrapped : Cyclops.EnemyUpgrade
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => s.Player.Form==Form.Hero;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) =>
        s.Zones[Zone.Minions].Where(m=>!e.HasTrait(s,m,"Elite")).ToList();
    public override bool BlocksActivation(GameState s,string id,string enemy) => s.Cards[id].AttachedTo==enemy;
    public override bool BlanksHost => true;
}

[Card("49027")]
internal sealed class OldGrievances : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        Move(s,id,Zone.Supports);
        e.EntersPlay(s,id);
    }
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) => s.Player.Form==Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready;
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index) => "Exhaust Erik Lehnsherr to discard Old Grievances.";
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        Exhaust(s,s.Player.IdentityId);
        e.Discard(s,id);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.DeckSearchResolved && ev.SourceId==s.Player.IdentityId && ev.Amount>0)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,ev.Amount)]);
    }
}
