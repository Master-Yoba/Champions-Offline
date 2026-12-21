using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Shuri;

[Card("51001b")]
internal sealed class Inventor : CardScript
{
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Player.Form==Form.AlterEgo && s.Cards[id].Ready && s.RoundUses.GetValueOrDefault(id)==0 && s.Zones[Zone.PlayerDeck].Count>0;

    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        UseLimit(s.RoundUses,id);
        var choices=s.Zones[Zone.PlayerDeck].Where(c=>e.Definition(s,c).Type=="upgrade" &&
            (e.HasTrait(s,c,"Black Panther") || e.HasTrait(s,c,"Tech")) && e.CanPlayFromDeckWithoutResourceCost(s,c))
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList();
        choices.Add(("done","Finish search",[new(EffectKind.Chosen,id)]));
        e.Pause(s,id,"Inventor: play an upgrade for 2 less.",choices);
    }

    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if (effect.Detail=="finish")
        {
            if (s.Zones[Zone.Hand].Contains(effect.TargetId!)) Move(s,effect.TargetId!,Zone.PlayerDeck);
        }
        else if (effect.TargetId is {} card)
        {
            Move(s,card,Zone.Hand);
            e.Prepend(s,effect with {Detail="finish"});
            s.Payment=new(NextId(s),s.Player.Id,card,Math.Max(0,e.Cost(s,card)-2)){ByEffect=true};
            return;
        }
        Shuffle(s,Zone.PlayerDeck,e.Rng);
    }
}

[Card("51001a","51002","51003","51004","51005")]
internal sealed class PantherSpecials : CardScript
{
    private static List<string> Upgrades(GameState s) => s.Zones[Zone.Upgrades]
        .Where(c=>CardRegistry.For(s.Cards[c].DefinitionId) is ShuriUpgrade).ToList();

    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (s.Player.Form!=Form.Hero || Upgrades(s).Count==0) yield break;
        var used=id==s.Player.IdentityId ? ev.Kind==EventKind.BasicPowerUsed && ev.SourceId==id :
            ev.Kind==EventKind.CharacterDefending && ev.TargetId==id ||
            ev.Kind is EventKind.AttackResolved or EventKind.AllyThwarted && ev.SourceId==id;
        if (used) yield return new(id,AbilityType.Response,Offer:("Resolve a Black Panther Special?","special","Resolve Special"),
            Effects:[new(EffectKind.Chosen,id)]);
    }

    public override bool RequiresPlayTarget => false;
    public override bool CanPlayExtra(GameEngine e,GameState s,string id) =>
        s.Cards[id].DefinitionId=="51002" || PlayTargets(e,s,id).Count>0;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) => s.Cards[id].DefinitionId switch
    {
        "51003"=>e.EnemyTargets(s,true),
        "51004"=>e.SchemeTargets(s,id),
        "51005"=>Upgrades(s),
        _=>[]
    };
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "51003":
                if (s.Player.Status.Stunned>0) { s.Player.Status.Stunned--; return; }
                e.QueueAttack(s,id,4,new(DamageOrigin.Ability),target);
                break;
            case "51004":
                if (s.Player.Status.Confused>0) { s.Player.Status.Confused--; return; }
                e.QueueTarget(s,id,EffectKind.RemoveThreat,3,target==null?"scheme":GameEngine.Thwarting,target);
                break;
            case "51005":
                s.Queue.Add(new(EffectKind.Chosen,id,Cards:Upgrades(s)));
                return;
            default: return;
        }
        s.Queue.Add(new(EffectKind.Chosen,id));
    }

    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var remaining=Upgrades(s).Where(c=>effect.Cards==null || effect.Cards.Contains(c)).ToList();
        if (remaining.Count==0) return;
        e.Pause(s,effect.SourceId,"Choose a Black Panther Special.",remaining.Select(c=>{
            var effects=new List<Effect>{new(EffectKind.Chosen,c,Detail:"special")};
            if (effect.Cards!=null && remaining.Count>1) effects.Add(effect with {Cards=remaining.Where(u=>u!=c).ToList()});
            return (c,e.TargetName(s,c),effects);
        }).ToList());
    }
}

[Card("51010","51011","51012","51013")]
internal sealed class ShuriUpgrade : CardScript
{
    private static void Offer(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if (s.Cards[id].Zone!=Zone.Upgrades) return;
        e.Pause(s,id,"Discard "+e.TargetName(s,id)+" for its additional effect?",[
            ("keep","Keep upgrade",[effect with {Detail="keep"}]),
            ("discard","Discard upgrade",[effect with {Detail="discard"}])]);
    }

    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        var code=s.Cards[id].DefinitionId;
        switch (effect.Detail)
        {
            case "special":
                if (!s.Zones[Zone.Upgrades].Contains(id)) return;
                if (code=="51010" && s.Player.Status.Confused>0) { s.Player.Status.Confused--; return; }
                if (code is "51011" or "51013" && s.Player.Status.Stunned>0) { s.Player.Status.Stunned--; return; }
                Begin(e,s,id,code);
                return;
            case "offer":
                Offer(e,s,effect);
                return;
            case "confuse":
                e.EnemyStatus(s,effect.TargetId!).Confused=1;
                return;
            case "move":
                e.Heal(s,s.Player.IdentityId,1);
                e.Prepend(s,new DamageSpec(DamageOrigin.Ability).Packet(id,effect.TargetId!,1));
                return;
        }
        var enhanced=effect.Detail=="discard";
        if (enhanced) e.Discard(s,id);
        if (code=="51011")
        {
            var attack=new DamageSpec(DamageOrigin.Ability,Piercing:enhanced);
            e.Pause(s,id,"Choose an enemy.",e.EnemyTargets(s,true).Where(c=>e.CanDamage(s,id,c)).Select(c=>
                (c,e.TargetName(s,c),new List<Effect>{attack.Packet(id,c,enhanced?5:2)})).ToList());
            return;
        }
        if (!enhanced) return;
        switch (code)
        {
            case "51010":
                e.Pause(s,id,"Confuse an enemy.",e.EnemyTargets(s).Select(c=>(c,e.TargetName(s,c),
                    new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"confuse")})).ToList());
                break;
            case "51012":
                e.Prepend(s,effect.Cards!.Where(c=>e.EnemyTargets(s).Contains(c))
                    .Select(c=>new Effect(EffectKind.Stun,id,c,Optional:true)).ToArray());
                break;
            case "51013":
                e.GainTough(s,s.Player.IdentityId);
                break;
        }
    }

    private static void Begin(GameEngine e,GameState s,string id,string code)
    {
        var offer=new Effect(EffectKind.Chosen,id,Detail:"offer");
        switch (code)
        {
            case "51010":
                e.Prepend(s,offer);
                e.Pause(s,id,"Remove 1 threat.",e.SchemeTargets(s,id).Select(c=>(c,e.TargetName(s,c),
                    new List<Effect>{new(EffectKind.RemoveThreat,id,c,1,Detail:GameEngine.Thwarting)})).ToList());
                break;
            case "51011":
                // Piercing applies to the whole attack, so commit before resolving damage.
                Offer(e,s,offer);
                break;
            case "51012":
                var choices=GameEngine.AreaPlayers(s).Select(player=>{
                    var enemies=e.EnemyTargets(s).Where(c=>c==s.Villain.CardId ||
                        s.Cards[c].Zone==Zone.Minions && GameEngine.EngagedPlayer(s,c)==player).ToList();
                    var effects=enemies.Select(c=>new Effect(EffectKind.Damage,id,c,1,Detail:"damage")).ToList();
                    effects.Add(offer with {Cards=enemies});
                    return (player.Id,e.TargetName(s,player.IdentityId),effects);
                }).ToList();
                if (choices.Count==1) e.Prepend(s,choices[0].effects.ToArray());
                else e.Pause(s,id,"Choose a player for Spider Bites.",choices);
                break;
            case "51013":
                e.Prepend(s,offer);
                if (e.HealTargets(s).Contains(s.Player.IdentityId))
                    e.Pause(s,id,"Move 1 damage.",e.EnemyTargets(s,true).Where(c=>e.CanDamage(s,id,c)).Select(c=>(c,e.TargetName(s,c),
                        new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"move")})).ToList());
                break;
        }
    }
}
