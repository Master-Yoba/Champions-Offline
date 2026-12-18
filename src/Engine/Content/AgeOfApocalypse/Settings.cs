using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45128","45129","45130","45131","45132")]
internal sealed class SavageLand : CardScript
{
    static bool Active(GameState s) => s.Zones[Zone.Environments].Any(c=>s.Cards[c].DefinitionId=="45127");
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        if (s.Cards[id].DefinitionId=="45128") JourneySetting.Special(e,s);
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (s.Cards[id].DefinitionId=="45128" && Active(s)) Move(s,id,Zone.DealtEncounter);
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if (Active(s))
        {
            var n=JourneySetting.Special(e,s);
            if (n>0) e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:n));
        }
        else if (e.FindCard(s,d=>d.Id=="45127") is {} env) e.Prepend(s,new Effect(EffectKind.RevealCard,env));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.AttackInitiated && ev.SourceId==id && s.Cards[id].DefinitionId=="45129")
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>{
                var cards=e.DiscardTopOfDeck(s,1);
                s.Activation!.Amount+=cards.Sum(c=>e.Definition(s,c).Resources.Sum(r=>r.Amount));
            });
        if (ev.TargetId!=id) yield break;
        if (ev.Kind==EventKind.EnemyDefeated && s.Cards[id].DefinitionId=="45130")
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>JourneySetting.Special(e,s));
        if (ev.Kind==EventKind.SchemeDefeated)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>GameEngine.EachPlayer(s,id,()=>JourneySetting.Special(e,s)));
    }
}

[Card("45134","45135","45136","45138")]
internal sealed class Genosha : CardScript
{
    static string? Host(GameState s) =>
        s.Zones[Zone.Attachments].Where(c=>s.Cards[c].DefinitionId=="45137").Select(c=>s.Cards[c].AttachedTo).FirstOrDefault();
    public override int BoostIconBonus(GameEngine e,GameState s,string id) =>
        s.Cards[id].DefinitionId=="45134" && Host(s)==s.Player.IdentityId ? 3 : 0;
    public override void InitializeInPlay(GameEngine e,GameState s,string id)
    {
        if (s.Cards[id].DefinitionId=="45135" && s.Players.FirstOrDefault(p=>!p.Eliminated && p.IdentityId==Host(s)) is {} owner)
            s.Cards[id].AssignedTo=owner.Id;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        var code=s.Cards[id].DefinitionId;
        if (ev.TargetId==id && (code=="45134" && ev.Kind==EventKind.EnemyDefeated || code=="45138" && ev.Kind==EventKind.SchemeDefeated))
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{
                if (e.FindCard(s,d=>d.Id=="45137") is not {} card) return;
                if (code=="45134") e.AttachEncounterCard(s,card,s.Player.IdentityId);
                else e.Prepend(s,new Effect(EffectKind.RevealCard,card));
            });
        if (code=="45135" && ev.Kind==EventKind.EnemyAttacked && ev.SourceId==id)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>JourneySetting.Special(e,s));
        if (code=="45136" && ev.Kind==EventKind.AllyDefeated && s.Activation is {Attack:true} a && a.EnemyId==id && a.TargetId==ev.SourceId)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{JourneySetting.Special(e,s); JourneySetting.Special(e,s);});
    }
}

[Card("45140","45141","45142","45143","45144","45146")]
internal sealed class ImperialGuard : CardScript
{
    static bool Trial(GameState s) => s.Zones[Zone.SideSchemes].Any(c=>s.Cards[c].DefinitionId=="45146");
    public override bool PreventsDamage(GameEngine e,GameState s,string id,string source) =>
        s.Cards[id].DefinitionId=="45140" && Trial(s);
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (s.Cards[id].DefinitionId=="45140" && Trial(s)) Move(s,id,Zone.DealtEncounter);
    }
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "45140": return;
            case "45141" when s.Player.Status.Confused==0: s.Player.Status.Confused=1; return;
            case "45142" when s.Player.Status.Stunned==0: s.Player.Status.Stunned=1; return;
            case "45143" when s.Cards[s.Player.IdentityId].Ready: Exhaust(s,s.Player.IdentityId); return;
            case "45144":
                if (e.DiscardEncounterCards(s,1).FirstOrDefault() is {} card && e.Definition(s,card).Type=="minion" && e.HasTrait(s,card,"Imperial Guard"))
                {
                    e.Prepend(s,new Effect(EffectKind.RevealCard,card));
                    return;
                }
                break;
        }
        JourneySetting.Special(e,s);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{
                foreach(var c in s.Zones[Zone.EncounterDiscard].Where(c=>e.Definition(s,c).Type=="minion" && e.HasTrait(s,c,"Imperial Guard")).ToList())
                    Move(s,c,Zone.EncounterDeck);
                Shuffle(s,Zone.EncounterDeck,e.Rng);
            });
    }
}

[Card("45145")]
internal sealed class Guardsman : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e,GameState s,string id) => [..s.Zones[Zone.Minions]];
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        stat==Stat.HitPoints && s.Cards[source].AttachedTo==target ? 4 : 0;
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target) =>
        s.Cards[source].AttachedTo==target ? ["Imperial Guard"] : [];
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.EnemyDefeated && ev.TargetId==s.Cards[id].AttachedTo)
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>JourneySetting.Special(e,s));
    }
}
