namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorPoolDto
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public int Cycle { get; set; }

	public string CycleName { get; set; } = string.Empty;

	public bool IsBox { get; set; }

	public bool Open { get; set; }

	public int Owned { get; set; }

	public int Total { get; set; }

	public string? HowToOpen { get; set; }
}
