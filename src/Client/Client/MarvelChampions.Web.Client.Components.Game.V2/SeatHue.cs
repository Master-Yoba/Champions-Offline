namespace MarvelChampions.Web.Client.Components.Game.V2;

public static class SeatHue
{
	public static string Css(string? aspect)
	{
		return aspect?.Trim().TrimStart('\'').ToLowerInvariant() switch
		{
			"aggression" => "asp-aggression",
			"justice" => "asp-justice",
			"leadership" => "asp-leadership",
			"protection" => "asp-protection",
			"pool" => "asp-pool",
			"determination" => "asp-determination",
			"venomized" => "asp-venomized",
			_ => "asp-basic",
		};
	}
}
