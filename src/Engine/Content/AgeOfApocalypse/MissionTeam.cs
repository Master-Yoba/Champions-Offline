using static MarvelChampions.Local.Engine.Operations;
using static MarvelChampions.Local.Engine.Content.MadTitansShadow.MadTitanCampaign;
namespace MarvelChampions.Local.Engine.Content.AgeOfApocalypse;

[Card("45171a","45171b")]
internal sealed class MissionTeam : CardScript
{
    public override bool FollowsFirstPlayer=>true;
    public override bool CannotBeRemovedByAbilities=>true;
    public override bool CanUseAbility(GameEngine e,GameState s,string id) =>
        s.Mission!=null && s.FirstPlayer==s.CurrentPlayer && s.Cards[id].Ready;
    static Effect Step(MissionState m,string detail,string? target=null,int n=0) =>
        new(EffectKind.Chosen,m.Team,target,n,Detail:detail);
    public override void UseAbility(GameEngine e,GameState s,string id,string? target)
    {
        var m=s.Mission!;
        if (m.Finished)
        {
            e.Pause(s,id,"Choose a player to draw a card.",GameEngine.PlayerOrder(s).Select(p=>
                (p.Id,e.TargetName(s,p.IdentityId),GameEngine.AsCharacterPlayerOf(s,s.Players.IndexOf(p),new Effect(EffectKind.Draw,id,Amount:1)))).ToList());
            return;
        }
        var options=new List<(string,string,List<Effect>)>{
            ("discount","Reduce the next mission ally cost by 2 this phase",[Step(m,"discount")])};
        if (m.Allies(s).Any()) options.Add(("attempt","Make a mission attempt",[Step(m,"attempt")]));
        e.Pause(s,id,"Use Mission Team.",options);
    }
    static void Begin(GameEngine e,GameState s,MissionState m)
    {
        m.Assigned.Clear(); m.Participants.Clear(); m.UsedIcons.Clear();
        var count=m.Allies(s).Count();
        for (int i=0;i<count && e.EnsurePlayerDeck(s);i++)
        {
            var c=s.Zones[Zone.PlayerDeck][0];
            Move(s,c,Zone.Mission);
            m.Discards.Add(c);
            if (s.Zones[Zone.PlayerDeck].Count==0) e.EnsurePlayerDeck(s);
        }
        Emit(s,"Mission","Discarded "+m.Discards.Count+" cards for a mission attempt.",m.Team);
        var boss=m.Overseer;
        var hits=0;
        if (m.Enemies(s).Contains(boss))
        {
            int Count(string symbol)=>m.Discards.Sum(c=>e.Definition(s,c).Resources.Where(r=>r.Symbol==symbol).Sum(r=>r.Amount));
            switch(s.Cards[boss].DefinitionId)
            {
                case "45180a": m.Threat+=2*Count("Mental"); break;
                case "45181a":
                    foreach(var c in m.Discards.Where(c=>e.Definition(s,c).Resources.Any(r=>r.Symbol=="Wild")).ToArray())
                    { m.Discards.Remove(c); s.Cards[c].AttachedTo=boss; }
                    break;
                case "45182a": s.Cards[boss].Damage=Math.Max(0,s.Cards[boss].Damage-3*Count("Physical")); break;
                case "45183a": hits=Count("Energy"); break;
            }
        }
        e.Prepend(s,[..Enumerable.Repeat(Step(m,"hit"),hits),Step(m,"assign")]);
    }
    static void Assign(GameEngine e,GameState s,MissionState m)
    {
        var allies=m.Allies(s).Except(m.Assigned).ToArray();
        if (allies.Length>0 && m.Discards.Count>0)
        {
            var card=m.Discards[0];
            var icons=e.Definition(s,card).Resources.Select(r=>r.Symbol).ToArray();
            if (s.Cards[m.Overseer].Zone==Zone.Mission && s.Cards[m.Overseer].DefinitionId=="45179a" && icons.Intersect(m.UsedIcons).Any())
            {
                Move(s,card,Zone.PlayerDiscard);
                m.Discards.RemoveAt(0);
                e.Prepend(s,Step(m,"assign"));
                return;
            }
            e.Pause(s,m.Team,"Assign "+e.Definition(s,card).Name+" ("+string.Join(", ",icons)+").",allies.Select(c=>{
                var resources=m.Icons(e,s,c).ToList();
                var match=icons.Any(i=>resources.Any(r=>r==i || i=="Wild" || r=="Wild"));
                return (c,e.Definition(s,c).Name+(match?" (participates)":" (no match)"),new List<Effect>{Step(m,"pair",c,match?1:0)});
            }).ToList());
            return;
        }
        foreach(var c in m.Discards) Move(s,c,Zone.PlayerDiscard);
        m.Discards.Clear();
        m.Damage=m.Participants.Sum(c=>m.Value(e,s,c,Stat.Attack));
        m.Thwart=m.Participants.Sum(c=>m.Value(e,s,c,Stat.Thwart));
        m.LastAttempt=$"{m.Participants.Count} participating allies, {m.Damage} ATK, {m.Thwart} THW";
        e.Prepend(s,Step(m,"damage"));
    }
    internal static void Hit(GameEngine e,GameState s,MissionState m,string id)
    {
        var card=s.Cards[id];
        if (card.Status.Tough>0) { card.Status.Tough--; return; }
        if (++card.Damage<m.Value(e,s,id,Stat.HitPoints)) return;
        foreach(var c in s.Zones[Zone.Mission].Where(c=>s.Cards[c].AttachedTo==id).ToArray())
        { s.Cards[c].AttachedTo=null; Move(s,c,Zone.PlayerDiscard); }
        Move(s,id,id==m.Overseer?Zone.VictoryDisplay:card.OwnerId=="encounter"?Zone.EncounterDiscard:Zone.PlayerDiscard);
        Emit(s,"Mission",e.Definition(s,id).Name+" was defeated at the mission.",id);
    }
    static void Finish(GameEngine e,GameState s,MissionState m)
    {
        m.Damage=0;
        m.Threat=Math.Max(0,m.Threat-m.Thwart);
        m.Defeated=m.Threat==0 && !m.Enemies(s).Any();
        if (!m.Defeated)
        {
            m.Attempts++;
            foreach(var c in m.Allies(s).ToArray()) Hit(e,s,m,c);
            if (m.Attempts<4) return;
        }
        m.Finished=true; m.Discount=false;
        var shuffled=new HashSet<int>();
        foreach(var c in s.Zones[Zone.Mission].ToArray())
        {
            s.Cards[c].AttachedTo=null;
            if (m.Defeated && PlayerIndex(s,s.Cards[c].OwnerId) is {} p)
            {
                Move(s,c,Zone.PlayerDeck); shuffled.Add(p);
            }
            else Move(s,c,Zone.Removed);
        }
        foreach(var p in shuffled.Order()) AsPlayer(s,p,()=>Shuffle(s,Zone.PlayerDeck,e.Rng));
        if (m.Defeated) s.Cards[m.Team]=s.Cards[m.Team] with {DefinitionId="45171b"};
        else Move(s,m.Team,Zone.Removed);
        s.Cards[m.Scheme]=s.Cards[m.Scheme] with {DefinitionId=s.Cards[m.Scheme].DefinitionId[..^1]+"b"};
        Emit(s,"Mission",m.Defeated?"Mission defeated.":"Mission failed.",m.Scheme);
        var code=s.Cards[m.Scheme].DefinitionId;
        if (code=="45168b" && e.FindCard(s,d=>d.Id=="45177") is {} wall)
        {
            if (m.Defeated) Move(s,wall,Zone.Removed);
            else { e.RevealEffects(s,wall); Shuffle(s,Zone.EncounterDeck,e.Rng); return; }
        }
        if (!m.Defeated && code=="45170b") { e.EndGame(s,"Defeat","Professor X was lost."); return; }
        if (!m.Defeated && code=="45166b") { e.Prepend(s,new Effect(EffectKind.AddThreat,m.Team,s.MainScheme.CardId,2*GameEngine.PlayerCount(s))); return; }
        e.Prepend(s,[..GameEngine.EachPlayerEffects(s,m.Team,()=>[Step(m,"outcome")])]);
    }
    static void Outcome(GameEngine e,GameState s,MissionState m)
    {
        var code=s.Cards[m.Scheme].DefinitionId;
        void Choose(IEnumerable<string> pool,string detail,string prompt)
        {
            var choices=pool.Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{Step(m,detail,c)})).ToList();
            if (choices.Count>0) e.Pause(s,m.Team,prompt,choices);
        }
        if (!m.Defeated)
        {
            if (code=="45167b") e.DealEncounter(s);
            if (code=="45169b") Choose(s.Zones[Zone.Hand],"discard","Discard a card.");
            return;
        }
        switch(code)
        {
            case "45166b": Move(s,Create(s,"45176",s.Player.Id),Zone.Hand); break;
            case "45168b": Choose(e.EnemyTargets(s),"strike","Deal 3 damage to an enemy."); break;
            case "45169b": Choose(s.Zones[Zone.SetAside].Where(c=>EraCampaign.Allies.Contains(s.Cards[c].DefinitionId)),"ally","Choose a campaign ally."); break;
            default: Choose(s.Zones[Zone.PlayerDeck].Concat(s.Zones[Zone.PlayerDiscard]).Where(c=>code!="45170b" || e.Definition(s,c).Type=="ally"),"take","Add a card to your hand."); break;
        }
    }
    public override void HandleEffect(GameEngine e,GameState s,Effect x)
    {
        var m=s.Mission!;
        var target=x.TargetId!;
        switch(x.Detail)
        {
            case "discount": m.Discount=true; break;
            case "attempt": Begin(e,s,m); break;
            case "hit":
                if (m.Allies(s).Any()) e.Pause(s,m.Team,"Deal 1 damage to a mission ally.",m.Allies(s).Select(c=>
                    (c,e.Definition(s,c).Name,new List<Effect>{Step(m,"hurt",c)})).ToList());
                break;
            case "hurt": Hit(e,s,m,target); break;
            case "assign": Assign(e,s,m); break;
            case "pair":
                m.Assigned.Add(target);
                if (x.Amount>0) m.Participants.Add(target);
                var card=m.Discards[0];
                m.UsedIcons.AddRange(e.Definition(s,card).Resources.Select(r=>r.Symbol));
                Move(s,card,Zone.PlayerDiscard); m.Discards.RemoveAt(0);
                e.Prepend(s,Step(m,"assign"));
                break;
            case "damage":
                var enemies=m.Enemies(s).ToList();
                if (m.Damage==0 || enemies.Count==0) Finish(e,s,m);
                else e.Pause(s,m.Team,$"Assign 1 of {m.Damage} damage.",enemies.Where(c=>c!=m.Overseer || enemies.Count==1)
                    .Select(c=>(c,e.Definition(s,c).Name,new List<Effect>{Step(m,"deal",c)})).ToList());
                break;
            case "deal": Hit(e,s,m,target); m.Damage--; e.Prepend(s,Step(m,"damage")); break;
            case "outcome": Outcome(e,s,m); break;
            case "discard": Move(s,target,Zone.PlayerDiscard); break;
            case "strike": e.Prepend(s,new Effect(EffectKind.Damage,m.Team,target,3)); break;
            case "ally": s.Cards[target]=s.Cards[target] with {OwnerId=s.Player.Id}; EraGame.AddToHand(e,s,target); break;
            case "take": EraGame.AddToHand(e,s,target); Shuffle(s,Zone.PlayerDeck,e.Rng); break;
        }
    }
}
