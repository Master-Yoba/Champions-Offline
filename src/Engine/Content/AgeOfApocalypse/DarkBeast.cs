using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45127","45133","45139")]
internal sealed class JourneySetting : TheHood.Setting
{
    internal static string? Current(GameEngine e,GameState s) =>
        s.Zones[Zone.Environments].FirstOrDefault(c=>e.HasTrait(s,c,"Setting"));
    internal static int Special(GameEngine e,GameState s)
    {
        if (Current(e,s) is not {} id) return 0;
        switch (s.Cards[id].DefinitionId)
        {
            case "45127": return e.DiscardTopOfDeck(s,3).Sum(c=>e.Definition(s,c).Resources.Sum(r=>r.Amount));
            case "45133": e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,1)); break;
            case "45139": e.Prepend(s,new Effect(EffectKind.DamageFriendly,id,s.Player.IdentityId,1)); break;
        }
        return 0;
    }
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        (s.Cards[source].DefinitionId,keyword) switch {
            ("45127",Keyword.Retaliate) or ("45133",Keyword.Steady) when target==s.Villain.CardId=>1,
            ("45139",Keyword.Guard) when s.Zones[Zone.Minions].Contains(target)=>1,
            _=>0 };
}

[Card("45118","45119","45120","45121a")]
internal sealed class DarkBeast : CardScript
{
    public override void SchemeSetup(GameEngine e,GameState s,string id)
    {
        if (s.Setup.Difficulty=="expert") e.RevealEffects(s,s.Zones[Zone.EncounterDeck].First(c=>s.Cards[c].DefinitionId=="45122"));
    }
    public override void OnStageEntered(GameEngine e,GameState s,string id)
    {
        var pool=s.Zones[Zone.SetAside].Where(c=>e.Definition(s,c).Type=="environment" && e.HasTrait(s,c,"Setting") &&
            e.Scenario(s).SetAsideSets!.Contains(e.Definition(s,c).SetCode)).ToList();
        if (pool.Count>0)
        {
            var setting=pool[e.Rng.Next(s.Random,pool.Count)];
            e.RevealEffects(s,setting);
            foreach(var c in s.Zones[Zone.SetAside].Where(c=>e.Definition(s,c).SetCode==e.Definition(s,setting).SetCode).ToArray())
                Move(s,c,Zone.EncounterDeck);
            Shuffle(s,Zone.EncounterDeck,e.Rng);
        }
        if (s.Cards[id].DefinitionId!="45118") GameEngine.EachPlayer(s,id,()=>e.DealEncounter(s));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.AttackInitiated && ev.SourceId==id)
            yield return new(id,AbilityType.ForcedInterrupt,Resolve:()=>JourneySetting.Special(e,s));
    }
}

[Card("45122","45123","45137")]
internal sealed class JourneyCost : CardScript
{
    public override bool AbilityExhausts => false;
    static bool Mutant(GameState s,string id) => s.Cards[id].DefinitionId=="45137";
    public override string AttachmentTarget(GameEngine e,GameState s,string id) => Mutant(s,id)?s.Player.IdentityId:s.Villain.CardId;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Zones[Zone.Attachments].Contains(id) && JourneySetting.Current(e,s) is {} setting &&
        s.Cards[setting].DefinitionId is "45127" or "45133" or "45139" &&
        (Mutant(s,id) ? s.Player.Form==Form.AlterEgo && s.Cards[id].AttachedTo==s.Player.IdentityId :
            s.Player.Form==Form.Hero && s.Cards[s.Player.IdentityId].Ready);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        if (!Mutant(s,id)) Exhaust(s,s.Player.IdentityId);
        e.Prepend(s,new Effect(EffectKind.Discard,id,id));
        JourneySetting.Special(e,s);
    }
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        keyword==Keyword.Quickstrike && Mutant(s,source) && s.Zones[Zone.Minions].Contains(target) &&
        GameEngine.EngagedPlayer(s,target).IdentityId==s.Cards[source].AttachedTo && e.HasTrait(s,target,"Genosha") ? 1 : 0;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if (!Mutant(s,id)) e.AttachEncounterCard(s,id,s.Villain.CardId);
    }
}

[Card("45124")]
internal sealed class CruelExperiment : CardScript
{
    public override bool RevealsOwnHost => true;
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if (e.DiscardUntil(s,d=>d.Type=="minion") is {} m)
            e.Prepend(s,new Effect(EffectKind.RevealCard,m),new(EffectKind.Chosen,id,m));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if (x.TargetId is {} m && s.Zones[Zone.Minions].Contains(m)) e.AttachEncounterCard(s,x.SourceId,m);
    }
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        s.Cards[source].AttachedTo==target && stat==Stat.HitPoints ? 2 : 0;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        s.Cards[source].AttachedTo==target && keyword==Keyword.Guard ? 1 : 0;
}

[Card("45125","45126")]
internal sealed class EvilGenius : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if (s.Player.Form==Form.Hero) e.GiveFacedownBoost(s);
        else s.Villain.Status.Tough=1;
        e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"normal"));
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id && JourneySetting.Current(e,s) is {} setting)
            yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{
                if (e.DiscardUntil(s,d=>d.SetCode==e.Definition(s,setting).SetCode) is {} card)
                    e.Prepend(s,new Effect(EffectKind.RevealCard,card));
            });
    }
}
