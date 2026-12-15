using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class CreateChallengeRequest
{
	[Required(ErrorMessage = "Challenge name is required")]
	[StringLength(100, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 100 characters")]
	public string Name { get; set; } = string.Empty;

	[StringLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
	public string? Description { get; set; }

	public long? DeckId { get; set; }

	[StringLength(100)]
	public string? HeroName { get; set; }

	[StringLength(50)]
	public string? Aspect { get; set; }

	[Required(ErrorMessage = "Villain is required")]
	[StringLength(100)]
	public string VillainId { get; set; } = string.Empty;

	[MaxLength(10, ErrorMessage = "Cannot select more than 10 modules")]
	public List<string> ModuleIds { get; set; } = new List<string>();

	[Required]
	[RegularExpression("^(Standard|Expert)$", ErrorMessage = "Difficulty must be Standard or Expert")]
	public string Difficulty { get; set; } = "Standard";

	public DateTime? ExpiresAt { get; set; }

	public List<int> AllowedPlayerCounts { get; set; } = new List<int> { 1 };
}
