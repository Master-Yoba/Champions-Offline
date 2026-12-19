using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.Nightcrawler;

[Card("48026")]
internal sealed class CrisisOfFaith : CoreSet.ObligationCard
{
    protected override string ConsequenceLabel => "Discard all Attack and Defense events in your hand.";
    protected override void Consequence(GameEngine e,GameState s,string id)
    {
        foreach(var c in s.Zones[Zone.Hand].Where(c=>e.Definition(s,c).Type=="event" &&
            (e.HasTrait(s,c,"Attack") || e.HasTrait(s,c,"Defense"))).ToArray()) Move(s,c,Zone.PlayerDiscard);
    }
}

[Card("48027")]
internal sealed class Azazel : CardScript
{
    public override bool RefusesPlayerAttachments(GameEngine e,GameState s,string id) => true;
    public override void OnBoostRevealed(GameEngine e,GameState s,string id,Activation a)
    {
        var p=s.Players.FirstOrDefault(p=>s.Cards[p.IdentityId].DefinitionId is "48001a" or "48001b");
        if(p==null) return;
        Move(s,id,Zone.DealtEncounter);
        s.Cards[id].AssignedTo=p.Id;
        s.Cards[id].AttachedTo=null;
    }
}

[Card("48028","48030")]
internal sealed class Brimstone : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.SchemeDefeated && ev.TargetId==id)
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(e.FindCard(s,d=>d.Id=="48027") is not {} azazel) return;
        if(s.Zones[Zone.Minions].Contains(azazel)) e.DealMinionFacedown(s,azazel,s.Player);
        else Move(s,azazel,Zone.DealtEncounter);
    }
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        if(e.FindCard(s,d=>d.Id=="48027") is not {} azazel) return;
        if(s.Player.Form==Form.AlterEgo) e.Prepend(s,new Effect(EffectKind.Activate,azazel,id,Detail:"scheme"));
        if(!s.Zones[Zone.Minions].Contains(azazel)) e.RevealEffects(s,azazel);
    }
}

[Card("48029")]
internal sealed class Sword : CardScript
{
    public override string AttachmentTarget(GameEngine e,GameState s,string id) =>
        s.Zones[Zone.Minions].FirstOrDefault(m=>s.Cards[m].DefinitionId=="48027") ?? s.Villain.CardId;
    public override int GrantedKeyword(GameEngine e,GameState s,string source,string target,Keyword keyword) =>
        keyword==Keyword.Piercing && s.Cards[source].AttachedTo==target ? 1:0;
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemyAttacked && ev.SourceId==s.Cards[id].AttachedTo && s.Player.Form==Form.Hero && s.Zones[Zone.Hand].Count>0)
            yield return new(id,AbilityType.Response,Effects:[new(EffectKind.RandomDiscard,id),new(EffectKind.Discard,id,id)]);
    }
}

[Card("48033")]
internal sealed class CrazyGang : CardScript
{
    public override IEnumerable<Trigger> Triggers(GameEngine e,GameState s,string id,GameEvent ev)
    {
        if(ev.Kind==EventKind.EnemySchemed && ev.SourceId is {} m && s.Zones[Zone.Minions].Contains(m) && !e.HasTrait(s,m,"Elite"))
            yield return new(id,AbilityType.ForcedResponse,Effects:[new(EffectKind.Chosen,id,m)]);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var m=effect.TargetId!;
        if(!s.Zones[Zone.Minions].Contains(m)) return;
        var players=GameEngine.AreaPlayers(s).ToList();
        var next=players[(players.IndexOf(s.Player)+1)%players.Count];
        e.DealMinionFacedown(s,m,next);
    }
}

[Card("48034","48035","48037")]
internal sealed class GangMembers : CardScript
{
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        if(s.Cards[id].DefinitionId=="48034")
        {
            if(s.Zones[Zone.SideSchemes].Any(c=>s.Cards[c].DefinitionId=="48033")) e.DealEncounter(s);
            else
            {
                var side=s.Zones[Zone.EncounterDeck].Concat(s.Zones[Zone.EncounterDiscard]).FirstOrDefault(c=>s.Cards[c].DefinitionId=="48033");
                if(side!=null) e.RevealEffects(s,side);
                Shuffle(s,Zone.EncounterDeck,e.Rng);
            }
            return;
        }
        var jester=s.Cards[id].DefinitionId=="48035";
        if(jester && s.Player.Status.Confused==0) { s.Player.Status.Confused=1; return; }
        if(!jester && s.Player.Status.Stunned==0) { s.Player.Status.Stunned=1; return; }
        var options=s.Zones[jester?Zone.Supports:Zone.Upgrades].Where(c=>e.CanLeavePlay(s,c) && s.Cards[c].OwnerId!="encounter")
            .Select(c=>(c,e.TargetName(s,c),new List<Effect>{new(EffectKind.Discard,id,c)})).ToList();
        if(options.Count>0) e.Pause(s,id,jester?"Discard a support.":"Discard an upgrade.",options);
    }
}

[Card("48036")]
internal sealed class Executioner : CardScript
{
    public override void OnMinionEntered(GameEngine e,GameState s,string id,bool deferQuickstrike)
    {
        var pool=GameEngine.FriendlyCharacters(s).GroupBy(c=>GameEngine.OfCharacter(s,c,()=>
            c==s.Player.IdentityId?s.Player.Health:e.HitPoints(s,c)-s.Cards[c].Damage)).OrderBy(g=>g.Key).First();
        var options=pool.Select(c=>(c,e.TargetName(s,c),GameEngine.AsCharacterPlayer(s,c,
            new Effect(EffectKind.Activate,id,id,Detail:"attack",Cards:[c])))).ToList();
        if(options.Count==1) e.Prepend(s,[..options[0].Item3]);
        else e.Pause(s,id,"Choose a character with the fewest hit points.",options);
    }
    public override void AfterAttacking(GameEngine e,GameState s,string id,Activation a)
    {
        if(a.DamageDealt>0 && s.Cards[a.TargetId].Zone==Zone.PlayerDiscard && e.Definition(s,a.TargetId).Type=="ally")
            Move(s,a.TargetId,Zone.Removed);
    }
}

[Card("48038","49032")]
internal sealed class MinionActivations : CardScript
{
    const string Activated = "internal:activated";
    static bool Match(GameState s,string id,CardDefinition d) =>
        d.Type=="minion" && (s.Cards[id].DefinitionId=="48038" || d.Traits.Contains("Acolyte"));
    public override void WhenRevealed(GameEngine e,GameState s,string id)
    {
        s.Cards[id].Counters.Remove(Activated);
        var activations=s.Zones[Zone.Minions].Where(m=>Match(s,id,e.Definition(s,m))).SelectMany(m=>
            GameEngine.AsCharacterPlayerOf(s,s.Players.IndexOf(GameEngine.EngagedPlayer(s,m)),
                new Effect(EffectKind.Activate,m,id,Detail:"normal"))).ToArray();
        e.Prepend(s,[..activations,new Effect(EffectKind.Chosen,id)]);
    }
    public override void OnActivationStarted(GameEngine e,GameState s,string id,Activation a) =>
        s.Cards[id].Counters[Activated]=1;
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var id=effect.SourceId;
        if(!s.Cards[id].Counters.Remove(Activated) && e.DiscardUntil(s,d=>Match(s,id,d)) is {} card)
            e.RevealEffects(s,card);
    }
}
