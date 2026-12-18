using System.Text.Json.Nodes;
using MarvelChampions.Local.Engine;
namespace MarvelChampions.Local.Compatibility;

public sealed partial class EngineProjection
{
    private JsonObject Mission(GameState s,MissionState m)
    {
        var enemies=m.Enemies(s).ToList();
        JsonObject Member(string id)
        {
            var d=engine.Definition(s,id);
            var seat=s.Players.FindIndex(p=>p.Id==s.Cards[id].OwnerId);
            var hp=m.Value(engine,s,id,Stat.HitPoints);
            return Obj(new {
                uniqueId=id,name=d.Name,cardId=d.Id,imageUrl=Art(s,id),health=hp-s.Cards[id].Damage,maxHealth=hp,
                attack=m.Value(engine,s,id,Stat.Attack),thwart=m.Value(engine,s,id,Stat.Thwart),icons=m.Icons(engine,s,id),
                ownerSeat=seat+1,ownerHero=seat<0?null:engine.DisplayName(s,s.Players[seat].IdentityId),
                isOverseer=id==m.Overseer,cannotTakeDamage=id==m.Overseer && enemies.Count>1,
                ability=seat<0?d.Text:null,attachments=m.Upgrades(s,id).Select(c=>engine.Definition(s,c).Name),
                facedownCount=s.Zones[Zone.Mission].Count(c=>s.Cards[c].AttachedTo==id && id==m.Overseer),tough=s.Cards[id].Status.Tough>0
            });
        }
        var scheme=engine.Definition(s,m.Scheme);
        return Obj(new {
            schemeId=m.Scheme,missionName=scheme.Name,cardId=scheme.Id,imageUrl=Art(s,m.Scheme),
            threat=m.Threat,attemptCounters=m.Attempts,maxAttempts=4,finished=m.Finished,defeated=m.Defeated,
            finishedText=m.Finished?scheme.Text:null,costReductionPending=m.Discount,lastAttempt=m.LastAttempt,
            enemies=enemies.Select(Member),allies=m.Allies(s).Select(Member),
            rules=new[]{"Mission allies retain traits only and ignore ally limits.","Defeat every enemy before completing the mission."},
            attemptSteps=new[]{"Discard one card per ally.","Match resources to different allies.","Pool their ATK.","Assign damage one at a time.","Remove threat equal to their THW."}
        });
    }
}
