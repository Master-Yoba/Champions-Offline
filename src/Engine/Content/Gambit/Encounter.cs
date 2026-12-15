using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Gambit;

[Card("37025")]
internal sealed class Business : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>Move(s,id,Zone.Supports);
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>1;
    public override string? AbilityRequiredSymbol=>"Energy";
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>
        s.Zones[Zone.Supports].Contains(id) && s.Player.Form==Form.AlterEgo && s.Cards[s.Player.IdentityId].Ready;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>CanResolvePaidAbility(e,s,id) && e.CanPaySymbol(s,"Energy",id);
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id,List<string> symbols)
    {Exhaust(s,s.Player.IdentityId);Move(s,id,Zone.Removed);}
}

[Card("37026","37027","37028")]
internal sealed class Assassins : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind!=EventKind.EnemyAttacked || ev.SourceId is not {} enemy || ev.TargetId is not {} victim || ev.Amount<=0)return [];
        if(s.Cards[victim].Zone==Zone.Allies || victim==s.Player.IdentityId && s.Player.Health>0)return [];
        var scheme=s.Cards[id].DefinitionId=="37027";
        if(scheme? !e.HasTrait(s,enemy,"Assassin") || e.Definition(s,enemy).Type!="minion":enemy!=id)return [];
        return [new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.AddThreat,id,scheme?id:s.MainScheme.CardId,s.Cards[id].DefinitionId=="37028"?1:2)])];
    }
}

[Card("37029","37035")]
internal sealed class Assault : CardScript
{
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var attack=s.Cards[id].DefinitionId=="37029";
        var enemies=s.Zones[Zone.Minions].Where(m=>attack?e.HasTrait(s,m,"Assassin"):
            e.HasTrait(s,m,"Acolyte") && GameEngine.EngagedPlayer(s,m)==s.Player).ToList();
        if(enemies.Count>0)e.Prepend(s,[..enemies.Select(m=>new Effect(EffectKind.Activate,m,id,Detail:attack?"attack":"normal"))]);
        else if(!attack)e.Surge(s,id);
        else
        {
            var cards=GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Concat(s.Zones[Zone.EncounterDiscard])
                .Where(m=>e.Definition(s,m).Type=="minion" && e.HasTrait(s,m,"Assassin")).ToList();
            if(cards.Count==0)Shuffle(s,Zone.EncounterDeck,e.Rng);
            else Cyclops.Team.Choose(e,s,id,cards,"reveal","choose an Assassin.");
        }
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)=>RedSkull.ZolaLab.Reveal(e,s,x.TargetId);
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        if(s.Cards[id].DefinitionId=="37035")s.Player.Status.Stunned=s.Player.Status.Confused=1;
    }
}

[Card("37032","37033")]
internal sealed class Exodus : CardScript
{
    static string? Find(GameState s,string code)=>GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile)
        .Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId==code);
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        if(Find(s,"37034") is {} shield)
        {Move(s,shield,Zone.Attachments);s.Cards[shield].AttachedTo=id;e.EntersPlay(s,shield);}
        Shuffle(s,Zone.EncounterDeck,e.Rng);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)=>RedSkull.ZolaLab.Reveal(e,s,Find(s,"37032"));
}

[Card("37034")]
internal sealed class Shield : CardScript
{
    public override List<string> AttachmentTargets(GameEngine e,GameState s,string id)=>s.Zones[Zone.Minions].ToList();
    public override bool ReplacesMinionDeparture(GameEngine e,GameState s,string source,string minion)
    {
        s.Cards[minion].Damage=0;e.Discard(s,source);
        Emit(s,"Heal","Psionic Shield keeps "+e.DisplayName(s,minion)+" in play.",source,minion);return true;
    }
}
