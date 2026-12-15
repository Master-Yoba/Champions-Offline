using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class MissionAreaDto
{
	public Guid SchemeId { get; set; }

	public string MissionName { get; set; } = "";

	public string CardId { get; set; } = "";

	public string ImageUrl { get; set; } = "";

	public int Threat { get; set; }

	public int AttemptCounters { get; set; }

	public int MaxAttempts { get; set; } = 4;

	public bool Finished { get; set; }

	public bool Defeated { get; set; }

	public string? FinishedText { get; set; }

	public bool CostReductionPending { get; set; }

	public string? LastAttempt { get; set; }

	public List<MissionCardDto> Enemies { get; set; } = new List<MissionCardDto>();

	public List<MissionCardDto> Allies { get; set; } = new List<MissionCardDto>();

	public List<string> Rules { get; set; } = new List<string>();

	public List<string> AttemptSteps { get; set; } = new List<string>();
}
