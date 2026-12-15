namespace MarvelChampions.Web.Client.Components.Game.V2;

public sealed class SpendableSource
{
	public string Key { get; init; } = "";

	public string Name { get; init; } = "";

	public string? ImageUrl { get; init; }

	public string Detail { get; init; } = "";

	public int Worth { get; init; }

	public bool Boosted { get; init; }

	public bool Usable { get; init; }

	public bool Picked { get; init; }

	public string? Group { get; init; }
}
