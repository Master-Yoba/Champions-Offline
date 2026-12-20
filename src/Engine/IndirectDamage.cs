using System.Text.Json;
using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine;

public sealed partial class GameEngine
{
    private bool IndirectDamageBlocked(GameState s,string target)=>ModifierSources(s).Concat(LastingAbilitySources(s)).Any(m=>Script(s,m).BlocksDamageTo(this,s,m,target));
    public Dictionary<string,int> IndirectDamageTargets(GameState s) => s.Zones[Zone.Allies].Prepend(s.Player.IdentityId)
        .ToDictionary(id=>id,id=>IndirectDamageBlocked(s,id)?0:Math.Max(0,id==s.Player.IdentityId?s.Player.Health:HitPoints(s,id)-s.Cards[id].Damage));

    // "Assign N indirect damage among players" (Museum Ship): the group divides it among every player's identity and allies
    // (RR Indirect Damage: "dealt to a group of players … divided as the group chooses among friendly characters"); the
    // player acting now assigns it, and each character's part resolves as its player.
    public Dictionary<string,int> GroupIndirectTargets(GameState s) => FriendlyCharacters(s)
        .ToDictionary(id=>id,id=>OfCharacter(s,id,()=>IndirectDamageBlocked(s,id)?0:Math.Max(0,id==s.Player.IdentityId?s.Player.Health:HitPoints(s,id)-s.Cards[id].Damage)));
    public const string AmongPlayers="among-players";
    private void BeginIndirectDamage(GameState s,string source,int amount,bool group=false)
    {
        if(amount<=0)return;
        var targets=(group?GroupIndirectTargets(s):IndirectDamageTargets(s)).Where(p=>p.Value>0).ToList();
        if(targets.Count==0)return;
        var id=NextId(s);
        s.Decision=new(id,s.Player.Id,source,"Assign "+amount+" indirect damage among "+(group?"the players' characters.":"your characters."),TimingWindow.Resolution,EffectKind.IndirectDamage,
            targets.Select((p,i)=>new DecisionOption(id+":"+i,TargetName(s,p.Key),p.Key,[])).ToList(),IndirectAmount:amount);
    }
    // An amount divided among targets as the player chooses (Giant Wasp's basic powers, Wasp Sting, Giant Help), with
    // the client's allocation panel. Each option carries its target's effect for 1; the amount assigned scales it. Each
    // target receiving some is attacked or thwarted (Wasp rulesheet).
    internal void Divide(GameState s,string source,int amount,List<Effect> perTarget,string prompt)
    {
        if(amount<=0||perTarget.Count==0)return;
        if(perTarget.Count==1){Prepend(s,perTarget[0] with {Amount=amount});return;}
        var id=NextId(s);
        s.Decision=new(id,s.Player.Id,source,prompt,TimingWindow.Resolution,EffectKind.Divide,
            perTarget.Select((t,i)=>new DecisionOption(id+":"+i,TargetName(s,t.TargetId!),t.TargetId!,[t])).ToList(),IndirectAmount:amount);
    }
    // A basic power whose amount the identity divides (Giant Wasp): among the enemies she may attack or the schemes.
    private void DivideBasicPower(GameState s,Effect e)
    {
        var spec=e.Damage ?? DamageSpec.Decode(e.Detail);
        var attack=spec.Against;
        var targets=attack?EnemyTargets(s,true):SchemeTargets(s,s.Player.IdentityId);
        Divide(s,e.SourceId,e.Amount,targets.Select(t=>attack ? spec.Packet(e.SourceId,t,1) : new Effect(EffectKind.RemoveThreat,e.SourceId,t,1,Detail:Thwarting)).ToList(),
            attack?$"Divide {e.Amount} damage among enemies.":$"Divide {e.Amount} threat removal among schemes.");
    }
    // The characters or schemes of an allocation decision, with how much each may take.
    public Dictionary<string,int> AllocationTargets(GameState s,PendingDecision d)=>
        d.Continuation==EffectKind.Divide?d.Options.ToDictionary(o=>o.Value,_=>d.IndirectAmount!.Value):GroupAllocation(s,d)?GroupIndirectTargets(s):IndirectDamageTargets(s);
    // A group packet offers another player's characters.
    private bool GroupAllocation(GameState s,PendingDecision d)=>d.Options.Any(o=>!IndirectDamageTargets(s).ContainsKey(o.Value));
    private void ResolveIndirectDamage(GameState s,Command c,PendingDecision d)
    {
        // RR Indirect Damage: allocate the whole packet before resolving any damage; Tough
        // does not increase capacity. Validate the complete object before changing state.
        Dictionary<string,int> allocation=[];
        try
        {
            using var json=JsonDocument.Parse(c.ChoiceId??"");
            Require(json.RootElement.ValueKind==JsonValueKind.Object,"Expected a damage allocation");
            foreach(var p in json.RootElement.EnumerateObject())
                Require(p.Value.TryGetInt32(out var n)&&allocation.TryAdd(p.Name,n),"Invalid or duplicate damage allocation");
        }
        catch(JsonException){throw new RuleViolation("Invalid damage allocation JSON");}
        var targets=AllocationTargets(s,d);
        Require(allocation.All(p=>targets.TryGetValue(p.Key,out var cap)&&p.Value>=0&&p.Value<=cap),"Damage allocation exceeds a character's remaining health");
        Require(allocation.Values.Sum(n=>(long)n)==Math.Min(d.IndirectAmount!.Value,targets.Values.Sum()),"Assign all possible indirect damage");
        s.Decision=null;
        if(d.Continuation==EffectKind.Divide)
        {
            var parts=d.Options.Where(o=>allocation.GetValueOrDefault(o.Value)>0).Select(o=>o.Effects![0] with {Amount=allocation[o.Value]}).ToList();
            // A divided attack damages its targets simultaneously; their retaliate follows, in the order she chooses (RR v1.8
            // FAQ, Wasp; Q3.3 P8). The closing effect collects the targets that retaliate.
            bool attacked=false;
            for (int i=0;i<parts.Count;i++)
            {
                var part=parts[i];
                if (part.Kind!=EffectKind.Damage || (part.Damage ?? DamageSpec.Decode(part.Detail)) is not { Against:true } spec) continue;
                parts[i]=part with { Damage=spec with { AdditionalTarget=attacked } };
                attacked=true;
            }
            if(attacked)parts.Add(new Effect(EffectKind.DividedRetaliate,d.SourceId,Cards:[]));
            Prepend(s,parts.ToArray());
            return;
        }
        // Keep allocations fixed while prevention windows resolve. Resolve identity last so
        // defeat cannot erase damage already assigned to allies from the same packet.
        Prepend(s,allocation.Where(p=>p.Value>0).OrderBy(p=>p.Key==s.Player.IdentityId)
            .SelectMany(p=>AsCharacterPlayer(s,p.Key,new Effect(EffectKind.DamageFriendly,d.SourceId,p.Key,p.Value,Detail:"indirect"))).ToArray());
    }
    internal void GiveFacedownBoost(GameState s)
    {
        if(TakeEncounter(s,Zone.Boost) is {} id)s.Cards[id].AttachedTo=s.Villain.CardId;
    }
    // Discard a fixed number of encounter cards. Unlike "discard until" (DiscardUntil), this continues
    // through a deck reset (FFG ruling, Wicked Ambitions): the emptied deck is reshuffled as usual.
    internal List<string> DiscardEncounterCards(GameState s,int count)
    {
        var result=new List<string>();
        for(var i=0;i<count;i++){if(TakeEncounter(s,Zone.EncounterDiscard) is not {} id)break;result.Add(id);}
        return result;
    }
    internal void ShuffleEncounterCard(GameState s,string id)
    {
        if(s.Cards[id].Zone is not (Zone.EncounterDiscard or Zone.Boost))return;
        Move(s,id,Zone.EncounterDeck);ShufflePile(s,s.Cards[id].Pile);
    }
    internal void FlipEncounter(GameState s,string id,string face)
    {
        var before=Value(s,id,s.Activation?.Attack==true?Stat.Attack:Stat.Scheme);
        s.Cards[id]=s.Cards[id] with {DefinitionId=face};
        if(s.Activation is {} a&&a.EnemyId==id)a.Amount+=Value(s,id,a.Attack?Stat.Attack:Stat.Scheme)-before;
        Emit(s,"Flip",Definition(s,id).Name+" is now faceup.",id);
    }
}
