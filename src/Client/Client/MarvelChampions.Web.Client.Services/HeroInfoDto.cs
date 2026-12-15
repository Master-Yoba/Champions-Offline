namespace MarvelChampions.Web.Client.Services;

public class HeroInfoDto
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string AlterEgo { get; set; } = string.Empty;

	public string Aspect { get; set; } = string.Empty;

	public int Health { get; set; }

	public int HandSize { get; set; }

	public int Attack { get; set; }

	public int Thwart { get; set; }

	public int Defense { get; set; }

	public int Recovery { get; set; }

	public string Pack { get; set; } = string.Empty;

	public int SignatureCardCount { get; set; }
}
