using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50181a","50182a","50183a","50181b","50182b","50183b")]
internal sealed class Board : CardScript
{
    internal static IEnumerable<string> Members(GameState s)=>s.Zones[Zone.Environments].Where(c=>s.Cards[c].DefinitionId is "50181a" or "50182a" or "50183a");
    internal static IEnumerable<string> Attachments(GameState s)=>s.Zones[Zone.Attachments].Where(c=>s.Cards[c].DefinitionId is "50181b" or "50182b" or "50183b");
    internal static IEnumerable<string> All(GameState s)=>Members(s).Concat(Attachments(s));
    internal static int Secrets(GameState s,string id)=>s.Cards[id].Counters.GetValueOrDefault("secret");
    internal static void Flip(GameEngine e,GameState s,string id)
    {
        e.FlipEncounter(s,id,s.Cards[id].DefinitionId[..^1]+"b");
        Move(s,id,Zone.Attachments);
        s.Cards[id].AttachedTo=s.Villain.CardId;
        if (Attachments(s).Count()>=3) e.EndGame(s,"Defeat","All three Board Members betrayed S.H.I.E.L.D.");
    }
    internal static void Add(GameEngine e,GameState s,string id,int amount)
    {
        if (amount<=0 || s.Phase==Phase.GameOver) return;
        s.Cards[id].Counters["secret"]=Secrets(s,id)+amount;
        if (s.Cards[id].Zone==Zone.Attachments) e.Prepend(s,new Effect(EffectKind.Chosen,id));
        else if (Secrets(s,id)>=(s.Setup.Difficulty=="expert"?3:4)) Flip(e,s,id);
    }
    public override string CounterType=>"secret";
    public override void InitializeInPlay(GameEngine e,GameState s,string id)
    {
        if (s.Setup.Modules.Contains(e.Definition(s,id).SetCode)) s.Cards[id].Counters["secret"]=2;
    }
    public override bool AbilityExhausts=>false;
    public override int? AbilityResourceCost(GameEngine e,GameState s,string id)=>2;
    public override string AbilityRequiredSymbolFor(GameEngine e,GameState s,string id)=>s.Cards[id].DefinitionId switch
    {
        "50181a"=>"Energy","50182a"=>"Mental",_=>"Physical"
    };
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id)=>s.Player.Form==Form.Hero && Members(s).Contains(id) && Secrets(s,id)>0;
    public override bool CanUseAbility(GameEngine e,GameState s,string id)=>CanResolvePaidAbility(e,s,id) && e.CanPaySymbols(s,Enumerable.Repeat(AbilityRequiredSymbolFor(e,s,id),2));
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)
    {
        s.Cards[id].Counters["secret"]--;
        var code=s.Cards[id].DefinitionId;
        var choices=new List<(string,string,List<Effect>)>();
        if (code=="50181a")
            foreach (var c in e.HealTargets(s)) choices.Add((c,e.TargetName(s,c),GameEngine.AsCharacterPlayer(s,c,new Effect(EffectKind.Heal,id,c,1))));
        else if (code=="50182a")
            foreach (var c in e.SchemeTargets(s,id)) choices.Add((c,e.TargetName(s,c),[new(EffectKind.RemoveThreat,id,c,2)]));
        else foreach (var c in e.EnemyTargets(s)) choices.Add((c,e.TargetName(s,c),[new(EffectKind.Damage,id,c,2)]));
        e.Pause(s,id,"Choose a target.",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if (effect.Detail=="heal") { s.Villain.Health=Math.Min(s.Villain.MaxHealth,s.Villain.Health+2); return; }
        if (s.Cards[id].DefinitionId=="50182b") { e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,2)); return; }
        var medical=s.Cards[id].DefinitionId=="50181b";
        var choices=new List<(string,string,List<Effect>)>();
        if (medical && s.Villain.Health<s.Villain.MaxHealth) choices.Add(("heal","Heal 2 damage from the villain",[effect with{Detail="heal"}]));
        var characters=GameEngine.FriendlyCharacters(s);
        if (medical) characters=characters.GroupBy(c=>s.Cards[c].Zone==Zone.Identity?s.Players.Single(p=>p.IdentityId==c).Health:e.HitPoints(s,c)-s.Cards[c].Damage).OrderBy(g=>g.Key).First().ToList();
        foreach (var c in characters) choices.Add((c,e.TargetName(s,c),GameEngine.AsCharacterPlayer(s,c,new Effect(EffectKind.DamageFriendly,id,c,medical?1:2))));
        e.Pause(s,id,"Resolve "+e.TargetName(s,id)+".",choices);
    }
}

[Card("50184a","50184b","50184c")]
internal sealed class Interference : CardScript
{
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)=>WhenRevealed(e,s,id);
    public override void WhenRevealed(GameEngine e,GameState s,string id)=>
        e.Prepend(s,Board.All(s).Select(c=>new Effect(EffectKind.Chosen,id,c)).ToArray());
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        var symbol=s.Cards[id].DefinitionId switch {"50184a"=>"Energy","50184b"=>"Mental",_=>"Physical"};
        if (effect.Detail=="add") { Board.Add(e,s,effect.TargetId!,1); return; }
        if (effect.Detail!=null) { e.SpendOne(s,id,effect.Detail,symbol); return; }
        var choices=e.SingleResourceSources(s,id,symbol).Select(x=>(x.Id,"Spend "+x.Label,new List<Effect>{effect with{Detail=x.Id}})).ToList();
        if (choices.Count==0) { Board.Add(e,s,effect.TargetId!,1); return; }
        choices.Add(("add","Place a secret",[effect with{Detail="add"}]));
        e.Pause(s,id,"Prevent a secret on "+e.TargetName(s,effect.TargetId!)+"?",choices);
    }
}
