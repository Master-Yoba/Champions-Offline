using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.AgentsOfShield;

[Card("50133")]
internal sealed class Jolt : CardScript
{
    public override bool AbilityExhausts => false;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) => s.Player.Form==Form.Hero && s.Cards[s.Player.IdentityId].Ready;
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        Exhaust(s,s.Player.IdentityId);
        var counters=s.Cards[id].Counters;
        counters["parley"]=counters.GetValueOrDefault("parley")+1;
        if (counters["parley"]>=3) e.RemoveFromPlay(s,id);
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (ev.Kind==EventKind.EnemyDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.AddThreat,id,s.MainScheme.CardId,3)]);
    }
}

[Card("50134")]
internal sealed class Bystanders : CardScript
{
    public override void PaymentCancelled(GameEngine e,GameState s,string holder,string card)
    {
        e.Prepend(s,new Effect(EffectKind.AddThreat,card,s.MainScheme.CardId,s.Setup.Difficulty=="expert"?2:1));
        ResolvePaidAbility(e,s,card);
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        e.AttachEncounterCard(s,id,s.Player.IdentityId);
        s.Cards[id].Counters["bystander"]=4;
    }
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if (s.Cards[id].AttachedTo!=s.Player.IdentityId || !(ev.Kind==EventKind.AttackResolved && ev.ByIdentity || ev.Kind==EventKind.EnemyAttacked && !ev.AtAlly)) yield break;
        yield return new(id,AbilityType.ForcedResponse,Resolve:()=>{
            var options=new List<(string,string,List<Effect>)>();
            if (e.CanAfford(s,id,1)) options.Add(("pay","Spend one resource",[new(EffectKind.Chosen,id,Detail:"pay")]));
            options.Add(("threat","Place threat",[new(EffectKind.AddThreat,id,s.MainScheme.CardId,s.Setup.Difficulty=="expert"?2:1),new(EffectKind.Chosen,id)]));
            e.Pause(s,id,"Innocent Bystanders",options);
        });
    }
    public override bool CanResolvePaidAbility(GameEngine e,GameState s,string id) => true;
    public override void ResolvePaidAbility(GameEngine e,GameState s,string id)
    {
        if (--s.Cards[id].Counters["bystander"]==0) e.Discard(s,id);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if (effect.Detail=="pay") s.Payment=new(NextId(s),s.Player.Id,effect.SourceId,1,Ability:true){ByEffect=true};
        else ResolvePaidAbility(e,s,effect.SourceId);
    }
}

[Card("50135","50136","50137","50138","50141","50142","50147","50151","50155","50160","50163","50164")]
internal sealed class CallIn : CardScript
{
    static void Rotate(GameEngine e,GameState s)
    {
        var players=GameEngine.AreaPlayers(s).ToList();
        if (players.Count<2) return;
        foreach (var m in s.Zones[Zone.Minions].Where(c=>s.Cards[c].AttachedTo==null).ToList())
        {
            var next=players[(players.IndexOf(GameEngine.EngagedPlayer(s,m))+players.Count-1)%players.Count];
            AsPlayer(s,s.Players.IndexOf(next),()=>Backup.Engage(e,s,m));
        }
    }
    public override void OnSideSchemeEntered(GameEngine e,GameState s,string id) => Rotate(e,s);
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        var code=s.Cards[id].DefinitionId;
        if (code=="50164") { Rotate(e,s); return; }
        if (code=="50142")
        {
            if (s.Player.Form==Form.AlterEgo)
            {
                var targets=s.Zones[Zone.Allies].Concat(s.Zones[Zone.Supports]).Where(c=>e.CanLeavePlay(s,c)).ToList();
                if (targets.Count==0) e.Surge(s,id);
                else e.Pause(s,id,"Discard an ally or support.",targets.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Discard,id,c)})).ToList());
            }
            else
            {
                var least=GameEngine.FriendlyCharacters(s).GroupBy(c=>s.Cards[c].Zone==Zone.Identity?s.Players.Single(p=>p.IdentityId==c).Health:e.HitPoints(s,c)-s.Cards[c].Damage).OrderBy(g=>g.Key).First();
                e.Pause(s,id,"Damage a character.",least.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.DamageFriendly,id,c,e.Value(s,s.Player.IdentityId,Stat.Attack))})).ToList());
            }
            return;
        }
        if (code=="50137")
        {
            var defeated=s.Zones[Zone.VictoryDisplay].Where(c=>Citizen.Bolt(e,s,c)).ToList();
            if (defeated.Count==0) { e.Surge(s,id); return; }
            var m=defeated[e.Rng.Next(s.Random,defeated.Count)];
            e.Prepend(s,new Effect(EffectKind.RevealCard,m),new Effect(EffectKind.Chosen,id,m,Detail:"return"));
            return;
        }
        if (code=="50138")
        {
            var group=Citizen.Team(e,s).Where(c=>!GameEngine.EngagedWithYou(s,c)).GroupBy(c=>s.Cards[c].Damage).OrderBy(g=>g.Key).FirstOrDefault();
            if (group==null) e.Prepend(s,new Effect(EffectKind.Activate,s.Villain.CardId,id,Detail:"normal"));
            else e.Pause(s,id,"Engage a Thunderbolt.",group.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList());
            return;
        }
        var name=code switch {"50141"=>"50139","50147"=>"50143","50151"=>"50148","50155"=>"50152","50160"=>"50156",_=>"50161"};
        var found=s.Zones[Zone.Minions].Concat(s.Zones[Zone.EncounterDeck]).Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId==name);
        if (found==null) { e.Surge(s,id); return; }
        e.Prepend(s,new Effect(EffectKind.Chosen,id,found));
        if (s.Cards[found].Zone!=Zone.Minions)
        {
            Move(s,found,Zone.Resolving);
            Shuffle(s,Zone.EncounterDeck,e.Rng);
            e.Prepend(s,new Effect(EffectKind.RevealCard,found));
        }
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var c=effect.TargetId!;
        if (effect.Detail=="exhaust") { Exhaust(s,c); return; }
        if (s.Cards[c].Zone!=Zone.Minions) { e.Surge(s,effect.SourceId); return; }
        if (effect.Detail=="return")
        {
            s.Cards[c].Damage=Math.Max(0,e.HitPoints(s,c)-5);
            Move(s,effect.SourceId,Zone.Removed);
            return;
        }
        Backup.Engage(e,s,c);
        if (effect.Detail!="engage") e.Prepend(s,new Effect(EffectKind.Activate,c,effect.SourceId,Detail:"normal"));
    }
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        switch (s.Cards[id].DefinitionId)
        {
            case "50141":
                var choices=s.Zones[Zone.Allies].Prepend(s.Player.IdentityId).Where(c=>s.Cards[c].Ready).ToList();
                if (choices.Count>0) e.Pause(s,id,"Exhaust a character.",choices.Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"exhaust")})).ToList());
                break;
            case "50147": e.GiveBoostCard(s,a); break;
            case "50151":
                if (s.Player.Status.Confused>0) e.Prepend(s,new Effect(EffectKind.AddThreat,id,s.MainScheme.CardId,1));
                else s.Player.Status.Confused=1;
                break;
            case "50155": e.Prepend(s,new Effect(EffectKind.IndirectDamage,id,Amount:2)); break;
            case "50160": a.Overkill=a.Ranged=true; break;
            case "50163": Elite.Discard(e,s,id); break;
        }
    }
    public override void AfterActivation(GameEngine e,GameState s,string id,Activation a,bool asBoost)
    {
        if (asBoost && a.Attack && s.Cards[id].DefinitionId=="50164" && s.Zones[Zone.Minions].FirstOrDefault(c=>!GameEngine.EngagedWithYou(s,c)) is { } m) Backup.Engage(e,s,m);
    }
}
