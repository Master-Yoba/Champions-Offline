namespace MarvelChampions.Web.Client.Components.Game.V2;

public sealed class PanelCard
{
	public string Key { get; init; } = "";

	public string? Art { get; set; }

	public string Name { get; set; } = "";

	public bool Wide { get; set; }

	public bool FaceUp { get; set; }

	public string? Tag { get; set; }

	public int? Icons { get; set; }

	public int Lit { get; set; }

	public string? Ability { get; set; }

	public string AbilityState { get; set; } = "";

	public bool Now { get; set; }

	public string? Note { get; set; }
}
