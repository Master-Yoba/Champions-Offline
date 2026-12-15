using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class CreateGameRequest
{
	[Required(ErrorMessage = "Game name is required")]
	[StringLength(100, MinimumLength = 1, ErrorMessage = "Game name must be between 1 and 100 characters")]
	public string Name { get; set; } = string.Empty;

	[Range(1, 4, ErrorMessage = "Max players must be between 1 and 4")]
	public int MaxPlayers { get; set; } = 4;

	[StringLength(100, ErrorMessage = "Villain ID cannot exceed 100 characters")]
	public string VillainId { get; set; } = string.Empty;

	[RegularExpression("^(Standard|Expert|Heroic)$", ErrorMessage = "Difficulty must be Standard, Expert, or Heroic")]
	public string Difficulty { get; set; } = "Standard";

	[MaxLength(16, ErrorMessage = "Cannot select more than 16 modules")]
	public List<string> ModuleIds { get; set; } = new List<string>();

	[MaxLength(5, ErrorMessage = "Cannot set aside more than 5 modules")]
	public List<string> SetAsideModuleIds { get; set; } = new List<string>();

	public string? HeroId { get; set; }

	public long? MarvelCdbDeckId { get; set; }

	public Dictionary<string, int>? DeckSlots { get; set; }

	public string? Aspect { get; set; }

	public string? MainSchemeStage1 { get; set; }

	public string? MainSchemeStage2 { get; set; }

	public string? EndeavorVtChallengeId { get; set; }

	public bool EndeavorExpert { get; set; }

	public int EndeavorStandardTier { get; set; } = 1;

	public int EndeavorExpertTier { get; set; }

	public string? LadderChallengeId { get; set; }

	public int LadderStandardLevel { get; set; } = 1;

	public int LadderExpertLevel { get; set; }

	public int? CampaignRunId { get; set; }

	public CompetitiveTableDto? Competitive { get; set; }

	public int CompetitiveSide { get; set; }
}
