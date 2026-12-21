using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Shuri;

[Card("51014")]
internal sealed class Manifold : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id)
            yield return new(id,AbilityType.Response,Offer:("Search for a player side scheme?","search","Search"),
                Effects:[new(EffectKind.Chosen,id,Detail:"player")]);
    }

    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Detail=="player") e.ChoosePlayer(s,id,"Choose a player.",()=>[new(EffectKind.Chosen,id,Detail:"search")]);
        else if (effect.Detail=="search")
        {
            var options=s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c=>e.Definition(s,c).Type=="player_side_scheme")
                .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList();
            options.Add(("done","Finish search",[new(EffectKind.Chosen,id)]));
            e.Pause(s,id,"Add a player side scheme to hand.",options);
        }
        else
        {
            if (effect.TargetId is {} card) Move(s,card,Zone.Hand);
            Shuffle(s,Zone.PlayerDeck,e.Rng);
        }
    }
}

[Card("51022","51023","51024","51030")]
internal sealed class DoraMilaje : CardScript
{
    private static IEnumerable<string> Allies(GameEngine e,GameState s,string id) =>
        GameEngine.FriendlyCharacters(s).Where(c=>c!=id && s.Cards[c].Zone==Zone.Allies && e.HasTrait(s,c,"Dora Milaje"));

    public override int OwnCostModifier(GameEngine e,GameState s,string id) =>
        s.Cards[id].DefinitionId=="51030" && e.HasTrait(s,s.Player.IdentityId,"Wakanda") ? -e.Definition(s,id).Cost : 0;

    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Cards[id].Zone==Zone.Supports && s.Cards[id].Ready && Allies(e,s,id).Any();

    public override void UseAbility(GameEngine e,GameState s,string id,string? target) =>
        HandleEffect(e,s,new(EffectKind.Chosen,id,Detail:"choose"));

    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if ((ev.Kind==EventKind.CharacterDefending && ev.TargetId==id ||
            ev.Kind is EventKind.AttackResolved or EventKind.AllyThwarted && ev.SourceId==id) && Allies(e,s,id).Any())
            yield return new(id,AbilityType.Response,Offer:("Resolve another Dora Milaje Special?","special","Resolve Special"),
                Effects:[new(EffectKind.Chosen,id,Detail:"choose")]);
    }

    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Detail=="choose")
        {
            e.Pause(s,id,"Choose a Dora Milaje ally.",Allies(e,s,id).Select(c=>{
                var effects=new List<Effect>{new(EffectKind.Chosen,c,Detail:"special")};
                if (s.Cards[id].Zone==Zone.Supports) effects.AddRange(GameEngine.AsCharacterPlayer(s,c,new Effect(EffectKind.Heal,id,c,1,Optional:true)));
                return (c,e.TargetName(s,c),effects);
            }).ToList());
            return;
        }
        if (effect.Detail=="bonus")
        {
            foreach (var stat in new[]{Stat.Attack,Stat.Thwart})
                GameEngine.AddLastingEffect(s,new(LastingKind.StatModifier,id,1,Expiry.EndOfPhase,effect.TargetId,stat));
            return;
        }
        var (targets,kind)=s.Cards[id].DefinitionId switch
        {
            "51022"=>(e.SchemeTargets(s,id),EffectKind.RemoveThreat),
            "51023"=>(e.EnemyTargets(s),EffectKind.Damage),
            _=>(GameEngine.FriendlyCharacters(s).Where(c=>e.HasTrait(s,c,"Wakanda") &&
                (s.Cards[c].Zone==Zone.Allies || s.Players.Any(p=>p.IdentityId==c && p.Form==Form.Hero))).ToList(),EffectKind.Chosen)
        };
        e.Pause(s,id,"Choose a target for "+e.TargetName(s,id)+".",targets.Select(c=>(c,e.TargetName(s,c),
            new List<Effect>{new(kind,id,c,1,Detail:kind==EffectKind.Chosen?"bonus":"damage")})).ToList());
    }
}

[Card("51037")]
internal sealed class WhiteWolf : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.AttackResolved && ev.SourceId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.AddThreat,id,s.MainScheme.CardId,1)]);
    }
}

[Card("51025")]
internal sealed class HeartOfThePanther : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        var choices=s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c=>e.Definition(s,c).Type=="upgrade" &&
            e.HasTrait(s,c,"Black Panther") && e.CanPutPermanent(s,c))
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"put")})).ToList();
        choices.Add(("done","Finish search",[new(EffectKind.Chosen,id,Detail:"put")]));
        e.Pause(s,id,"Put a Black Panther upgrade into play.",choices);
    }

    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Detail=="put")
        {
            if (effect.TargetId is {} card) e.PutPlayerCard(s,card);
            Shuffle(s,Zone.PlayerDeck,e.Rng);
            e.Prepend(s,new Effect(EffectKind.Chosen,id,Amount:4,Cards:CoreSet.Panther.Upgrades(e,s)));
            return;
        }
        var remaining=effect.Cards!.Where(s.Zones[Zone.Upgrades].Contains).ToList();
        if (effect.TargetId is {} selected)
        {
            e.Prepend(s,effect with {TargetId=null,Amount=effect.Amount-1,Cards=remaining.Where(c=>c!=selected).ToList()});
            if (CardRegistry.For(s.Cards[selected].DefinitionId) is CoreSet.PantherUpgrade upgrade)
                upgrade.Special(e,s,selected,false);
            else e.Prepend(s,new Effect(EffectKind.Chosen,selected,Detail:"special"));
            return;
        }
        if (effect.Amount>0 && remaining.Count>0)
            e.Pause(s,id,"Choose a Special to resolve.",remaining.Select(c=>(c,e.TargetName(s,c),new List<Effect>{effect with {TargetId=c}})).ToList(),effect.Amount<4);
    }
}
