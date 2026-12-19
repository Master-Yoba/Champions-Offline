using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Nightcrawler;

[Card("48001a","48001b")]
internal sealed class Teleportation : CardScript
{
    static string Key(GameState s,string id) => s.Player.Form == Form.Hero
        ? DoctorStrange.Mystic.PhaseKey(s,"teleport:"+id) : "kurt:"+id;
    static string? Copy(GameState s) => Bamf.Copy(s,s.Player.Form==Form.Hero ? Zone.PlayerDiscard : Zone.PlayerDeck);
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        !s.RoundUses.ContainsKey(Key(s,id)) && Copy(s)!=null && (s.Player.Form==Form.AlterEgo || e.CanAfford(s,id,1));
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id) => s.Player.Form==Form.Hero ? 1 : null;
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id) => Copy(s)!=null;
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index) => s.Player.Form==Form.Hero ?
        "Spend 1 resource to return Bamf! from your discard pile." : "Search your deck for Bamf!.";
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id) => UseAbility(e,s,id,null);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        UseLimit(s.RoundUses,Key(s,id));
        if(Copy(s) is {} c) Move(s,c,Zone.Hand);
        if(s.Player.Form==Form.AlterEgo) Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}

[Card("48006")]
internal sealed class Bamf : Cyclops.EnemyUpgrade
{
    internal static string? Copy(GameState s,Zone zone) => s.Zones[zone].FirstOrDefault(c=>s.Cards[c].DefinitionId=="48006");
    internal static string? On(GameState s,string enemy) => s.Cards.Values.FirstOrDefault(c=>
        c.Zone==Zone.Upgrades && c.DefinitionId=="48006" && c.AttachedTo==enemy)?.Id;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) => e.EnemyTargets(s).Where(t=>On(s,t)==null).ToList();
    public override bool UsesAttackInitiationWindow => true;
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind==WindowKind.AttackInitiated && s.Player.Form==Form.Hero && s.Cards[id].AttachedTo==w.SourceId &&
        s.Activation is {DefenderSelected:false} a && (!a.OnlyTargetDefends || a.TargetId==s.Player.IdentityId) &&
        !GameEngine.IdentityCannotDefend(s) && e.CanLeavePlay(s,id);
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        var a=s.Activation!;
        e.Discard(s,id);
        a.DefenderSelected=true;
        a.TargetId=a.DefenderId=s.Player.IdentityId;
        a.Defense=e.Value(s,a.TargetId,Stat.Defense);
        a.DefenseSource=id;
        return false;
    }
}

[Card("48011")]
internal sealed class TallyHo : CardScript
{
    public override bool InterruptEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        w.Kind==WindowKind.HeroDefending && s.Activation?.DefenseSource is {} c &&
        w.TargetId==s.Player.IdentityId && s.Zones[Zone.PlayerDiscard].Contains(c);
    public override bool ResolveInterrupt(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        Move(s,s.Activation!.DefenseSource!,Zone.Hand);
        if(e.EnemyTargets(s).Contains(w.SourceId)) e.Prepend(s,new Effect(EffectKind.Damage,id,w.SourceId,3));
        return false;
    }
}

[Card("48002")]
internal sealed class Daytripper : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(effect.Detail==null)
        {
            var choices = (from zone in new[]{Zone.PlayerDiscard,Zone.PlayerDeck}
                           let copy=Bamf.Copy(s,zone)
                           where copy!=null
                           from target in e.PlayTargets(s,copy)
                           let origin=zone==Zone.PlayerDiscard ? "discard pile" : "deck"
                           select (copy+"+"+target,e.TargetName(s,target)+" (from "+origin+")",
                               new List<Effect>{effect with{TargetId=target,Detail="attach",Cards=[copy]}})).ToList();
            if(choices.Count>0) { e.Pause(s,id,"Attach Bamf! to an enemy.",choices); return; }
        }
        if(effect.Detail=="attach")
        {
            // PutPlayerCard queues attachment. Count the newly attached copy after that effect resolves.
            e.PutPlayerCard(s,effect.Cards![0],effect.TargetId);
            s.Queue.Add(new(EffectKind.Chosen,id,Detail:"damage"));
            return;
        }
        Shuffle(s,Zone.PlayerDeck,e.Rng);
        e.Prepend(s,[..e.EnemyTargets(s).Where(t=>Bamf.On(s,t)!=null).Select(t=>new Effect(EffectKind.Damage,id,t,1))]);
    }
}

[Card("48003")]
internal sealed class Chapel : CardScript
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        target==s.Player.IdentityId && stat==Stat.Recovery ? 1:0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.Recovered && ev.SourceId==s.Player.IdentityId && s.Cards[id].Ready)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        Exhaust(s,effect.SourceId);
        e.Pause(s,effect.SourceId,"Choose a player to draw a card.",GameEngine.AreaPlayers(s).Select(p=>
            (p.Id,e.TargetName(s,p.IdentityId),GameEngine.AsCharacterPlayer(s,p.IdentityId,new Effect(EffectKind.Draw,effect.SourceId,Amount:1)))).ToList());
    }
}

[Card("48004")]
internal sealed class Cutlasses : CardScript
{
    public override int RestrictedBonus(GameEngine e,GameState s,string id) => -1;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        source==target && keyword==Keyword.Restricted || target==s.Player.IdentityId && keyword==Keyword.Retaliate && s.Player.Form==Form.Hero ? 1:0;
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        target==s.Player.IdentityId && stat is Stat.Attack or Stat.Defense && s.Player.Form==Form.Hero ? 1:0;
}

[Card("48005")]
internal sealed class Tail : CardScript
{
    public override int RestrictedBonus(GameEngine e,GameState s,string id) => 1;
    public override bool ResourceFor(GameEngine e,GameState s,string id,string? payingFor) =>
        payingFor!=null && e.Definition(s,payingFor).Type=="event";
    public override IEnumerable<string> ResourceAbilitySymbols(GameEngine e,GameState s,string id) => s.Cards[id].Ready ? ["Wild"] : [];
    public override void SpendResourceAbility(GameEngine e,GameState s,string id) => Exhaust(s,id);
}
