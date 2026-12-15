using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class GameSessionDto
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public GameStatus Status { get; set; }

	public int MaxPlayers { get; set; } = 4;

	public int CurrentPlayerCount { get; set; }

	public string VillainName { get; set; } = string.Empty;

	public string Difficulty { get; set; } = "Standard";

	public List<string> Modules { get; set; } = new List<string>();

	public string HostUserId { get; set; } = string.Empty;

	public string HostDisplayName { get; set; } = string.Empty;

	public DateTime CreatedAt { get; set; }

	public DateTime? StartedAt { get; set; }

	public List<GamePlayerDto> Players { get; set; } = new List<GamePlayerDto>();

	public string? JoinCode { get; set; }

	public string? MainSchemeStage1 { get; set; }

	public string? MainSchemeStage2 { get; set; }

	public string? EndeavorVtChallengeId { get; set; }

	public bool EndeavorExpert { get; set; }

	public int EndeavorStandardTier { get; set; } = 1;

	public int EndeavorExpertTier { get; set; }

	public int? CampaignRunId { get; set; }

	public string? CampaignChapterTitle { get; set; }

	public string? YourUserId { get; set; }

	public bool LfgAvailable { get; set; }

	public bool LfgPosted { get; set; }

	public string? LfgWants { get; set; }

	public CompetitiveTableDto? Competitive { get; set; }
}
