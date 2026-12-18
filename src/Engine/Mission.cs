namespace MarvelChampions.Local.Engine;

// Mission cards use their own shared zone. The ordinary play areas and target lists
// never include them. All pending choices refer to physical instance IDs.
public sealed class MissionState
{
    public required string Scheme { get; init; }
    public required string Team { get; init; }
    public required string Overseer { get; init; }
    public int Threat { get; set; }
    public int Attempts { get; set; }
    public bool Finished { get; set; }
    public bool Defeated { get; set; }
    public bool Discount { get; set; }
    public string? LastAttempt { get; set; }
    public List<string> Discards { get; set; } = [];
    public List<string> Assigned { get; set; } = [];
    public List<string> Participants { get; set; } = [];
    public List<string> UsedIcons { get; set; } = [];
    public int Damage { get; set; }
    public int Thwart { get; set; }
    public IEnumerable<string> Allies(GameState s) => s.Zones[Zone.Mission].Where(c=>s.Cards[c].OwnerId!="encounter" && s.Cards[c].AttachedTo==null && !Discards.Contains(c));
    public IEnumerable<string> Enemies(GameState s) => s.Zones[Zone.Mission].Where(c=>c!=Scheme && s.Cards[c].OwnerId=="encounter" && s.Cards[c].AttachedTo==null);
    public IEnumerable<string> Upgrades(GameState s,string id) => s.Zones[Zone.Mission].Where(c=>s.Cards[c].AttachedTo==id && id!=Overseer);
    public IEnumerable<string> Icons(GameEngine e,GameState s,string id) =>
        e.Definition(s,id).Resources.SelectMany(r=>Enumerable.Repeat(r.Symbol,r.Amount))
        .Concat(Upgrades(s,id).Where(c=>GameEngine.Script(s,c).AddsWildToMission).Select(_=>"Wild"));
    public int Value(GameEngine e,GameState s,string id,Stat stat)
    {
        var d=e.Definition(s,id);
        int printed=stat switch {Stat.Attack=>d.Attack,Stat.Thwart=>d.Thwart,Stat.HitPoints=>GameEngine.HitPoints(s,d),_=>0};
        return printed+Upgrades(s,id).Sum(c=>GameEngine.Script(s,c).ModifyStat(e,s,c,id,stat));
    }
}
