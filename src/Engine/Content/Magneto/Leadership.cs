using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Magneto;

[Card("49020")]
internal sealed class NewRecruits : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => e.HasTrait(s,s.Player.IdentityId,"X-Men");
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[..GameEngine.EachPlayerEffects(s,id,()=>[new Effect(EffectKind.Chosen,id)])]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(effect.TargetId is {} ally)
        {
            s.Cards[ally]=s.Cards[ally] with{OwnerId=s.Player.Id};
            Move(s,ally,Zone.Hand);
            return;
        }
        var options=s.Zones[Zone.SetAside].Where(c=>s.Cards[c].OwnerId==s.Cards[id].OwnerId &&
            e.Definition(s,c).Type=="ally" && e.HasTrait(s,c,"New"))
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{effect with{TargetId=c}})).ToList();
        if(options.Count>0) e.Pause(s,id,"Choose a New ally to add to your hand.",options);
    }
}

[Card("49033","49034","49035","49036")]
internal sealed class Recruit : CardScript
{
    static bool Active(GameEngine e,GameState s) => MutantGenesis.Mutants.Either(e,s,s.Player.IdentityId);
    public override bool ExemptFromAllyLimit(GameEngine e,GameState s,string id) => Active(e,s);
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        source==target && s.Cards[source].DefinitionId=="49035" && keyword==Keyword.Toughness && Active(e,s) ? 1:0;
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        source==target && Active(e,s) ? (s.Cards[source].DefinitionId,stat) switch
        {
            ("49033",Stat.Attack)=>1, ("49034",Stat.Thwart)=>1, ("49036",Stat.HitPoints)=>2, _=>0
        } : 0;
}

[Card("49037")]
internal sealed class ChildrenOfTheAtom : CardScript
{
    static readonly string[] Teams=["X-Factor","X-Force","X-Men"];
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)
    {
        if(target!=s.Player.IdentityId && !s.Zones[Zone.Allies].Contains(target)) return [];
        return e.Definition(s,target).Traits.Intersect(Teams).Any() ||
            s.LastingEffects.Any(l=>l.Kind==LastingKind.Trait && l.TargetId==target && Teams.Contains(l.Trait)) ? Teams : [];
    }
}

[Card("49016")]
internal sealed class WontStayDown : CardScript
{
    internal static bool MutantTeam(GameEngine e,GameState s,string c) => e.HasTrait(s,c,"X-Force") || e.HasTrait(s,c,"X-Men");
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) => MutantTeam(e,s,s.Player.IdentityId);
    static IEnumerable<string> Options(GameEngine e,GameState s)=>s.Zones[Zone.PlayerDiscard].Where(c=>e.Definition(s,c).Type=="ally" && MutantTeam(e,s,c));
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) => s.Player.Form==Form.AlterEgo && Options(e,s).Any();
    public override string AbilityDescription(GameEngine e,GameState s,string id,int index) => "Discard this card to return an X-Force or X-Men ally.";
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        e.Discard(s,id);
        e.Pause(s,id,"Return an ally to hand.",Options(e,s).Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect) => Move(s,effect.TargetId!,Zone.Hand);
}

[Card("49012","49013","49014","49015","49021")]
internal sealed class MutantAllies : CardScript
{
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) =>
        s.Cards[id].DefinitionId!="49021" || WontStayDown.MutantTeam(e,s,s.Player.IdentityId);
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id && Choices(e,s,id).Any())
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id)]);
    }
    static IEnumerable<(string,string,List<Effect>)> Choices(GameEngine e,GameState s,string id)
    {
        var code=s.Cards[id].DefinitionId;
        if(code=="49013")
        {
            foreach(var type in new[]{"Energy","Mental"})
                foreach(var (source,label) in e.SingleResourceSources(s,id,type))
                    yield return (source+type,type+" — "+label,[new(EffectKind.Chosen,id,source,Detail:type)]);
            yield break;
        }
        if(code=="49021")
        {
            foreach(var c in GameEngine.FriendlyCharacters(s).Concat(e.EnemyTargets(s)))
            {
                var status=Status(e,s,c);
                foreach(var (name,n) in new[]{("stunned",status.StunCards),("confused",status.ConfuseCards),("tough",status.Tough)})
                    if(n>0) yield return (c+name,e.TargetName(s,c)+" — "+name,[new(EffectKind.Chosen,id,c,Detail:name)]);
            }
            yield break;
        }
        IEnumerable<string> targets=code switch
        {
            "49012"=>s.Zones[Zone.Minions].Where(m=>e.HitPoints(s,m)-s.Cards[m].Damage<e.HitPoints(s,id)-s.Cards[id].Damage),
            "49014"=>GameEngine.FriendlyCharacters(s).Where(c=>s.Cards[c].Zone==Zone.Allies && GameEngine.OfCharacter(s,c,()=>e.HasTrait(s,c,"X-Men"))),
            _=>e.EnemyTargets(s)
        };
        foreach(var c in targets) yield return (c,e.TargetName(s,c),[new(EffectKind.Chosen,id,c)]);
    }
    static Statuses Status(GameEngine e,GameState s,string c) => GameEngine.CharacterPlayer(s,c)>=0 ?
        GameEngine.CharacterStatus(s,c) : e.EnemyStatus(s,c);
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(effect.TargetId is not {} c)
        {
            var choices=Choices(e,s,id).ToList();
            if(choices.Count>0) e.Pause(s,id,e.TargetName(s,id)+": choose a target.",choices);
            return;
        }
        switch(s.Cards[id].DefinitionId)
        {
            case "49012": e.DefeatByAbility(s,c,id); break;
            case "49013":
                e.SpendOne(s,id,c,effect.Detail!);
                var attack=effect.Detail=="Energy";
                e.Prepend(s,[..(attack?e.EnemyTargets(s):e.SchemeTargets(s,id)).Select(t=>new Effect(attack?EffectKind.Damage:EffectKind.RemoveThreat,id,t,1))]);
                break;
            case "49014":
                GameEngine.OfCharacter(s,c,()=>{ if(CanReady(s,c)) Ready(s,c); return 0; });
                e.Prepend(s,[..GameEngine.AsCharacterPlayer(s,c,new Effect(EffectKind.Heal,id,c,1,Optional:true))]);
                break;
            case "49015":
                GameEngine.AddLastingEffect(s,new(LastingKind.AttackDamage,id,1,Expiry.EndOfPhase,c));
                break;
            case "49021":
                var status=Status(e,s,c);
                // Discard exactly one card. Decreasing the active status also clears its held card.
                if(effect.Detail=="stunned")
                {
                    if(status.HeldStun>0) status.HeldStun--;
                    else status.Stunned--;
                }
                else if(effect.Detail=="confused")
                {
                    if(status.HeldConfuse>0) status.HeldConfuse--;
                    else status.Confused--;
                }
                else if(GameEngine.CharacterPlayer(s,c)>=0) e.DiscardTough(s,c);
                else status.Tough--;
                break;
        }
    }
}
