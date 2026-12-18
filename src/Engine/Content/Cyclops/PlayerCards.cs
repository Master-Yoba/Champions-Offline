using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Cyclops;

[Card("33002","33011","33014")]
internal sealed class Recruit : CardScript
{
    static IEnumerable<string> Choices(GameEngine e,GameState s,string id) => s.Cards[id].DefinitionId switch
    {
        "33002" => Team.Discard(e,s),
        "33011" => s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c=>e.Definition(s,c).Type=="resource"),
        _ => GameEngine.EncounterPile(s,Zone.EncounterDeck,s.Villain.Pile).Take(5)
    };
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId==id && Choices(e,s,id).Any())
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,Detail:"choose")],
                Offer:($"Use {e.DisplayName(s,id)}?","use","Use response"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;var code=s.Cards[id].DefinitionId;
        if(x.Detail=="choose")
            Team.Choose(e,s,id,Choices(e,s,id),"select",code=="33014"?"discard one encounter card.":"choose a card for your hand.");
        else if(code=="33014")Move(s,x.TargetId!,Zone.EncounterDiscard);
        else Team.Take(e,s,id,x.TargetId!,code=="33011");
    }
}

[Card("33012")]
internal sealed class Dust : CardScript
{
    public override bool InterceptsAllyAttack(GameEngine e,GameState s,string id,string target)
    {
        if(!s.Zones[Zone.Minions].Contains(target))return false;
        var targets=e.AllyAttackTargets(s,id).Where(s.Zones[Zone.Minions].Contains).ToList();
        foreach(var minion in targets)s.Queue.Add(new(EffectKind.Chosen,id,minion,Detail:"hit"));
        s.Queue.Add(new(EffectKind.Consequence,id,Amount:e.Value(s,id,Stat.AttackConsequence)+1));
        return true;
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(s.Zones[Zone.Allies].Contains(x.SourceId) && s.Zones[Zone.Minions].Contains(x.TargetId!))
            e.Prepend(s,new Effect(EffectKind.Damage,x.SourceId,x.TargetId,e.AttackValue(s,x.SourceId,x.TargetId),Detail:"ally-attack"));
    }
}

[Card("33015")]
internal sealed class DangerRoomTraining : Training
{
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        s.Cards[source].AttachedTo==target && stat is Stat.Thwart or Stat.Attack or Stat.HitPoints ? 1 : 0;
}
internal abstract class Training : CardScript
{
    public override bool RequiresPlayTarget => true;
    internal static bool Trained(GameEngine e,GameState s,string target) =>
        Team.Upgrades(s).Any(u=>s.Cards[u].AttachedTo==target && e.HasTrait(s,u,"Training"));
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) =>
        e.AllyUpgradeTargets(s,id).Where(a=>e.HasTrait(s,a,"X-Men") && !Trained(e,s,a)).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols) =>
        e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
}

[Card("33016")]
internal sealed class CoordinatedAttack : EnemyUpgrade
{
    public override int AllyAttackConsequenceReduction(GameState s,string source,string target) => s.Cards[source].AttachedTo==target?1:0;
}
[Card("33018","36021")]
internal sealed class EffectiveLeadership : CardScript
{
    public override void OnSpent(GameEngine e,GameState s,string id,string payingFor)
    {
        if(s.Cards.TryGetValue(payingFor,out var card) && card.Zone==Zone.Hand && e.Definition(s,payingFor).Type=="ally")
            foreach(var stat in new[]{Stat.Attack,Stat.Thwart})s.LastingEffects.Add(new(LastingKind.StatModifier,id,1,Expiry.EndOfPhase,payingFor,stat));
    }
}
[Card("33019")]
internal sealed class Angel : CardScript
{
    public override int OwnCostModifier(GameEngine e,GameState s,string id) =>
        e.Traits(s,s.Player.IdentityId).Any(t=>t is "Mutant" or "X-Men")?-1:0;
}
[Card("33020","36024")]
internal sealed class Utopia : CardScript
{
    static IEnumerable<string> Targets(GameEngine e,GameState s) =>
        GameEngine.FriendlyCharacters(s).Where(c=>!s.Cards[c].Ready && e.HasTrait(s,c,"X-Men") && CanReady(s,c));
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat) =>
        stat==Stat.AllyLimit && target==s.Player.IdentityId && s.Zones[Zone.Allies].All(c=>e.HasTrait(s,c,"X-Men")) ? 1 : 0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.CardEnteredPlay && ev.SourceId is {} ally && s.Cards[ally].Zone==Zone.Allies &&
            e.HasTrait(s,ally,"X-Men") && s.Cards[id].Ready && Targets(e,s).Any())
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,Detail:"choose")],
                Offer:("Exhaust Utopia to ready an X-Men character?","use","Ready a character"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="choose")Team.Choose(e,s,x.SourceId,Targets(e,s),"ready","choose an X-Men character.");
        else {Exhaust(s,x.SourceId);Ready(s,x.TargetId!);}
    }
}
[Card("33021")]
internal sealed class DangerRoom : CardScript
{
    static IEnumerable<string> TrainingCards(GameEngine e,GameState s,string ally) =>
        s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c=>e.Definition(s,c).Type=="upgrade" &&
            e.HasTrait(s,c,"Training") && e.PlayTargets(s,c).Contains(ally));
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind!=EventKind.CardEnteredPlay || ev.SourceId is not {} ally || s.Cards[ally].Zone!=Zone.Allies ||
            !s.Cards[id].Ready || !e.HasTrait(s,ally,"X-Men"))yield break;
        var players=GameEngine.AreaPlayers(s).Where(p=>p.Form==Form.AlterEgo &&
            (Controls(s,p.IdentityId) || e.HasTrait(s,p.IdentityId,"Mutant"))).Select(p=>s.Players.IndexOf(p)).ToList();
        if(players.Count>0)yield return new(id,AbilityType.Response,Effects:[new(EffectKind.Chosen,id,ally,Detail:"players",Cards:players.Select(i=>s.Players[i].IdentityId).ToList())],
            Offer:("Exhaust Danger Room to find a Training upgrade?","use","Search for Training"));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var id=x.SourceId;var ally=x.TargetId!;
        if(x.Detail=="players")
        {
            var options=x.Cards!.Select(c=>(c,e.DisplayName(s,c),GameEngine.AsCharacterPlayerOf(s,s.Players.FindIndex(p=>p.IdentityId==c),
                new Effect(EffectKind.Chosen,id,ally,Detail:"search")).ToList())).ToList();
            if(options.Count==1)e.Prepend(s,[..options[0].Item3]);else e.Pause(s,id,"Danger Room: choose a player.",options);
        }
        else if(x.Detail=="search")
        {
            if(!s.Cards[id].Ready || s.Cards[ally].Zone!=Zone.Allies)return;
            Exhaust(s,id);
            var cards=TrainingCards(e,s,ally).ToList();
            if(cards.Count==0)Shuffle(s,Zone.PlayerDeck,e.Rng);
            else Team.Choose(e,s,id,cards,"attach","choose a Training upgrade.",ally);
        }
        else
        {
            var upgrade=x.TargetId!;
            Move(s,upgrade,Zone.Upgrades);s.Cards[upgrade].Ready=true;e.EntersPlay(s,upgrade);
            Shuffle(s,Zone.PlayerDeck,e.Rng);
            e.Prepend(s,new Effect(EffectKind.Target,upgrade,x.Cards![0],Detail:"attach"));
        }
    }
}

[Card("33022")]
internal sealed class GameTime : CardScript
{
    public override bool RequiresPlayTarget=>true;
    public override List<string> PlayTargets(GameEngine e,GameState s,string id) =>
        GameEngine.FriendlyCharacters(s).Where(c=>s.Cards[c].Zone==Zone.Allies && Training.Trained(e,s,c)
            && (!s.Cards[c].Ready || s.Cards[c].Damage>0)).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        if(target is null)Team.Choose(e,s,id,PlayTargets(e,s,id),"ready","choose a trained ally.");
        else HandleEffect(e,s,new(EffectKind.Chosen,id,target));
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        Ready(s,x.TargetId!);e.Prepend(s,new Effect(EffectKind.Heal,x.SourceId,x.TargetId,1));
    }
}
[Card("33023","34023")]
internal sealed class PsychicRapport : CardScript
{
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)
    {
        foreach(var c in GameEngine.FriendlyCharacters(s).Where(c=>e.Definition(s,c).Name is "Cyclops" or "Phoenix"))Ready(s,c);
        var choices=Team.Discard(e,s).Select(c=>(c,"Return "+e.DisplayName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c,Detail:"take")})).ToList();
        if(Team.Upgrades(s).FirstOrDefault(c=>s.Cards[c].DefinitionId is "34002a" or "34002b") is {} force)
            choices.Add((force,"Place 2 power counters",[new(EffectKind.Chosen,id,force,Detail:"power")]));
        if(choices.Count>0)e.Pause(s,id,"Psychic Rapport: choose an effect.",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        if(x.Detail=="take")Team.Take(e,s,x.SourceId,x.TargetId!);
        else Phoenix.Force.Change(s,2,x.TargetId);
    }
}
[Card("33032")]
internal sealed class Marked : EnemyUpgrade
{
    public override bool GrantsOverkillAgainst(GameState s,string source,string target)=>s.Cards[source].AttachedTo==target;
}
[Card("33033")]
internal sealed class Befuddle : EnemyUpgrade
{
    public override bool WindowAbilityEligible(GameEngine e,GameState s,string id,InterruptWindow w) =>
        (w.Kind==WindowKind.BasicPower && w.Detail=="attack" || w.Kind==WindowKind.AllyAttacking) && s.Cards[id].AttachedTo==w.TargetId;
    public override bool ResolveWindowAbility(GameEngine e,GameState s,string id,InterruptWindow w)
    {
        w.Amount=Math.Max(0,w.Amount-e.AttackValue(s,w.SourceId,w.TargetId)+e.Value(s,w.SourceId,Stat.Thwart));return false;
    }
}
[Card("33035", "42032")]
internal sealed class Honorary : CardScript
{
    static string Trait(GameState s, string id) => s.Cards[id].DefinitionId == "42032" ? "X-Force" : "X-Men";
    public override bool RequiresPlayTarget=>true;
    public override bool CanPlayExtra(GameEngine e,GameState s,string id)=>e.HasTrait(s,s.Player.IdentityId,Trait(s,id));
    public override List<string> PlayTargets(GameEngine e,GameState s,string id)=>GameEngine.FriendlyCharacters(s)
        .Where(c=>!Team.Upgrades(s).Any(u=>s.Cards[u].AttachedTo==c && e.Definition(s,u).Name==e.Definition(s,id).Name)).ToList();
    public override void OnPlayed(GameEngine e,GameState s,string id,string? target,List<string> symbols)=>e.QueueTarget(s,id,EffectKind.Target,0,"attach",target);
    public override int ModifyStat(GameEngine e,GameState s,string source,string target,Stat stat)=>stat==Stat.HitPoints && s.Cards[source].AttachedTo==target?1:0;
    public override IEnumerable<string> GrantedTraits(GameEngine e,GameState s,string source,string target)=>s.Cards[source].AttachedTo==target?[Trait(s,source)]:[];
}
