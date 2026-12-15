using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class IdentityCard
{
	public string CardId { get; set; } = "";

	public string Name { get; set; } = "";

	public string AlterEgo { get; set; } = "";

	public int HandSize { get; set; }

	public int HitPoints { get; set; }

	public List<string> Traits { get; set; } = new List<string>();

	public List<DeckBuilderCard> RequiredCards { get; set; } = new List<DeckBuilderCard>();

	public string? SpecialRequirement { get; set; }

	public string ImageUrl { get; set; } = "";

	public string AlterEgoImageUrl { get; set; } = "";
}
