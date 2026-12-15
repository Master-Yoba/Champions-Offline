namespace MarvelChampions.Web.Shared.Contracts;

public class TierRowDto
{
	public string Name { get; set; } = "";

	public int Games { get; set; }

	public int WinRate { get; set; }

	public double? TrueWinRate { get; set; }

	public string Tier { get; set; } = "";
}
