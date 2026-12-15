using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class PlayPresetChallengeRequest
{
	[Required]
	[StringLength(100)]
	public string Name { get; set; } = string.Empty;

	[Required]
	[StringLength(100)]
	public string HeroId { get; set; } = string.Empty;

	[Required]
	[StringLength(100)]
	public string VillainId { get; set; } = string.Empty;

	public List<string> ModuleIds { get; set; } = new List<string>();

	[Required]
	[RegularExpression("^(Standard|Expert)$")]
	public string Difficulty { get; set; } = "Standard";

	[StringLength(500)]
	public string? Description { get; set; }

	public long? DeckId { get; set; }

	public Dictionary<string, int>? DeckSlots { get; set; }

	[StringLength(50)]
	public string? Aspect { get; set; }

	[StringLength(100)]
	public string? MainSchemeStage1 { get; set; }

	[StringLength(100)]
	public string? MainSchemeStage2 { get; set; }

	[StringLength(200)]
	public string? EndeavorVtChallengeId { get; set; }

	[StringLength(100)]
	public string? OneShotId { get; set; }

	[StringLength(100)]
	public string? OneShotScenarioId { get; set; }

	public bool EndeavorExpert { get; set; }

	public int EndeavorStandardTier { get; set; } = 1;

	public int EndeavorExpertTier { get; set; }

	public List<SeatSetup> ExtraSeats { get; set; } = new List<SeatSetup>();
}
