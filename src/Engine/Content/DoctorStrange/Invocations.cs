using static MarvelChampions.Local.Engine.Operations;
namespace MarvelChampions.Local.Engine.Content.DoctorStrange;

// Invocation cards resolve their "Special" ability from the top of the Invocation deck. Each can
// always resolve, even if only to place itself in the Invocation discard pile (FFG ruling, Nov 2023).
[Card("09032")]
internal sealed class CrimsonBandsOfCyttorak : CardScript
{
    // Special: stun an enemy and deal 7 damage to it.
    public override void InvocationSpecial(GameEngine e,GameState s,string id)=>
        e.Pause(s,id,"Crimson Bands of Cyttorak: choose an enemy.",e.EnemyTargets(s).Select(t=>(t,e.DisplayName(s,t),new List<Effect>{new(EffectKind.Chosen,id,t)})).ToList());
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var enemy=effect.TargetId!;if(!e.EnemyTargets(s).Contains(enemy))return;
        e.EnemyStatus(s,enemy).Stunned=1;Emit(s,"Status","Stunned "+e.DisplayName(s,enemy)+".",effect.SourceId,enemy);
        e.Prepend(s,new Effect(EffectKind.Damage,effect.SourceId,enemy,7,Detail:"damage"));
    }
}
[Card("09033")]
internal sealed class ImagesOfIkonn : CardScript
{
    // Special: confuse the villain and remove 4 threat from a scheme.
    public override void InvocationSpecial(GameEngine e,GameState s,string id)
    {
        if(s.Villain.Health>0){s.Villain.Status.Confused=1;Emit(s,"Status","Confused "+e.DisplayName(s,s.Villain.CardId)+".",id,s.Villain.CardId);}
        e.QueueTarget(s,id,EffectKind.RemoveThreat,4,"scheme");
    }
}
[Card("09034")]
internal sealed class SevenRingsOfRaggadorr : CardScript
{
    // Special: give up to 3 characters each a tough status card (one tough status card per character).
    public override void InvocationSpecial(GameEngine e,GameState s,string id)=>
        e.PauseMulti(s,id,"Seven Rings of Raggadorr: give up to 3 characters a tough status card.",
            Mystic.Characters(e,s).Where(c=>GameEngine.CharacterPlayer(s,c)>=0?e.CanGainTough(s,c):Mystic.StatusOf(e,s,c).Tough==0).Select(c=>(c,e.DisplayName(s,c),new List<Effect>{new(EffectKind.Chosen,id,c)})).ToList(),0,3);
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        if(effect.TargetId is not {} target||!Mystic.Characters(e,s).Contains(target))return;
        if(GameEngine.CharacterPlayer(s,target)>=0)e.GainTough(s,target);else Mystic.StatusOf(e,s,target).Tough=1;Emit(s,"Status","Gave "+e.DisplayName(s,target)+" a tough status card.",effect.SourceId,target);
    }
}
[Card("09035")]
internal sealed class VaporsOfValtorr : CardScript
{
    // Special: choose a status card in play and replace it with a different one. It resolves even with
    // no status card in play (FFG ruling, May 2024). A character keeps one status card of each kind,
    // so the replacement must be one it does not already have.
    private static readonly string[] Kinds=["stunned","confused","tough"];
    private static int Get(Statuses st,string kind)=>kind switch{"stunned"=>st.Stunned,"confused"=>st.Confused,_=>st.Tough};
    private static void Set(Statuses st,string kind,int value){if(kind=="stunned")st.Stunned=value;else if(kind=="confused")st.Confused=value;else st.Tough=value;}
    static bool CanReceive(GameEngine e, GameState s, string target, Statuses status, string kind) =>
        kind == "tough" && GameEngine.CharacterPlayer(s, target) >= 0 ? e.CanGainTough(s, target) : Get(status, kind) == 0;
    public override void InvocationSpecial(GameEngine e,GameState s,string id)
    {
        var choices=new List<(string,string,List<Effect>)>();
        foreach(var c in Mystic.Characters(e,s))
        {
            var st=Mystic.StatusOf(e,s,c);
            foreach(var from in Kinds.Where(k=>Get(st,k)>0))
                foreach(var to in Kinds.Where(k=>k!=from&&CanReceive(e,s,c,st,k)))
                    choices.Add((c+":"+from+":"+to,$"{e.DisplayName(s,c)}: {from} → {to}",[new(EffectKind.Chosen,id,c,Detail:from+">"+to)]));
        }
        e.Pause(s,id,"Vapors of Valtorr: replace a status card.",choices);
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect effect)
    {
        var target=effect.TargetId!;if(!Mystic.Characters(e,s).Contains(target))return;
        var kinds=effect.Detail!.Split('>');var st=Mystic.StatusOf(e,s,target);
        if(Get(st,kinds[0])==0||!CanReceive(e,s,target,st,kinds[1]))return;
        if (kinds[0] == "tough" && GameEngine.CharacterPlayer(s, target) >= 0) e.DiscardTough(s, target);
        else Set(st,kinds[0],Get(st,kinds[0])-1);
        Set(st,kinds[1],Get(st,kinds[1])+1);
        Emit(s,"Status",$"Replaced {e.DisplayName(s,target)}'s {kinds[0]} status card with {kinds[1]}.",effect.SourceId,target);
    }
}
[Card("09036")]
internal sealed class WindsOfWatoomb : CardScript
{
    // Special: draw 3 cards.
    public override void InvocationSpecial(GameEngine e,GameState s,string id)=>e.DrawCards(s,3);
}
