namespace MarvelChampions.Web.Shared.Models;

public class DefeatNoticeDto
{
	public int Seq { get; set; }

	public string Name { get; set; } = "";

	public string? By { get; set; }

	public bool IsHero { get; set; }

	public int PlayerNumber { get; set; }
}
