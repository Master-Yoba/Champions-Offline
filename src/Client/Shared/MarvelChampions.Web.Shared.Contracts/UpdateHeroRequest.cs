using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class UpdateHeroRequest
{
	[Required(ErrorMessage = "Hero ID is required")]
	[StringLength(100, ErrorMessage = "Hero ID cannot exceed 100 characters")]
	public string HeroId { get; set; } = string.Empty;

	public string Aspect { get; set; } = "aggression";

	public long? DeckId { get; set; }

	public Dictionary<string, int>? DeckSlots { get; set; }
}
