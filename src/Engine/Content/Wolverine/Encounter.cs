using static MarvelChampions.Local.Engine.Operations;
using MarvelChampions.Local.Engine.Content.CoreSet;
namespace MarvelChampions.Local.Engine.Content.Wolverine;

[Card("35027")]
internal sealed class PastDemons : ObligationCard
{
    protected override string ConsequenceLabel=>"Become stunned and confused";
    protected override void Consequence(GameEngine e,GameState s,string id)=>s.Player.Status.Stunned=s.Player.Status.Confused=1;
}

[Card("35028")]
internal sealed class OmegaRed : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.AttackInitiated && ev.SourceId==id)
            yield return new(id,AbilityType.ForcedInterrupt,Effects:s.Zones[Zone.Allies].Prepend(s.Player.IdentityId)
                .Select(c=>new Effect(EffectKind.DamageFriendly,id,c,1)).ToList());
    }
}

[Card("35029")]
internal sealed class Synthesizer : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyWouldBeDefeated && ev.TargetId is {} m && s.Cards[m].DefinitionId=="35028")
            yield return new(id,AbilityType.ForcedInterrupt,ReplaceIf:()=>true);
    }
}

[Card("35030")]
internal sealed class DeathFactor : CardScript
{
    public override string? AttachmentTarget(GameEngine e,GameState s,string id)=>s.Player.IdentityId;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(s.Cards[id].AttachedTo!=s.Player.IdentityId)yield break;
        if(ev.Kind==EventKind.PlayerTurnEnded)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.DamageFriendly,id,s.Player.IdentityId,1)]);
        if(ev.Kind==EventKind.Recovering)
            yield return new(id,AbilityType.Interrupt,Effects:[new(EffectKind.Discard,id,id)],Offer:("Discard Death Factor instead of healing?","use","Discard"));
    }
}

[Card("35031")]
internal sealed class TentacleStrike : CardScript
{
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>WhenRevealed(e,s,id);
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var amount=s.Player.Status.Stunned>0?4:1;s.Player.Status.Stunned=1;
        e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,amount));
    }
}

[Card("35034")]
internal sealed class Deathstrike : CardScript
{
    public override void AfterAttacking(GameEngine e,GameState s,string id,Activation a)
    {
        foreach(var c in a.Damaged.Distinct())
        {
            var p=GameEngine.CharacterPlayer(s,c);
            if(p>=0)AsPlayer(s,p,()=>e.RandomDiscard(s));
        }
    }
}

[Card("35035")]
internal sealed class SeekingVengeance : CardScript
{
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id)
    {
        if(s.Zones[Zone.Minions].FirstOrDefault(c=>s.Cards[c].DefinitionId=="35034") is {} enemy)
        {e.Prepend(s,new Effect(EffectKind.Activate,enemy,id,Detail:"normal"));return;}
        var card=GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Concat(s.Zones[Zone.EncounterDiscard])
            .FirstOrDefault(c=>s.Cards[c].DefinitionId=="35034");
        if(card!=null)e.PutMinionIntoPlay(s,card);
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
}

[Card("35036")]
internal sealed class Adamantium : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e,GameState s,string id)=>e.EnemyTargets(s).Where(t=>
        !s.Zones[Zone.Attachments].Any(a=>s.Cards[a].AttachedTo==t && s.Cards[a].DefinitionId=="35036")).ToList();
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword)=>
        keyword==Keyword.Piercing && s.Cards[source].AttachedTo==target?1:0;
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>3;
    public override string? AbilityRequiredSymbol=>"Energy,Mental,Physical";
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero && s.Zones[Zone.Attachments].Contains(id);
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>CanResolvePaidAbility(e,s,id) && e.CanPaySymbols(s,["Energy","Mental","Physical"]);
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id,List<string> symbols)=>e.Discard(s,id);
}

[Card("35037","43033")]
internal sealed class HackAndSlash : CardScript
{
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>WhenRevealed(e,s,id);
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(e.RandomDiscard(s) is {} card)e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,e.Definition(s,card).Resources.Sum(r=>r.Amount)));
    }
}
