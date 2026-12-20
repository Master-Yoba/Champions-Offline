namespace MarvelChampions.Local.Engine;

public sealed partial record GameSetup
{
    public static GameSetup Default => new("spider-man", "spider-man-justice-core", "rhino", "standard", ["bomb_scare"]);
}
