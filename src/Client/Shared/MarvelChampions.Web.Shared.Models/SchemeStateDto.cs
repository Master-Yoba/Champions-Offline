using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class SchemeStateDto
{
	public string SchemeId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Type { get; set; } = string.Empty;

	public int Threat { get; set; }

	public int? ThreatLimit { get; set; }

	public bool CanThwart { get; set; } = true;

	public bool Crisis { get; set; }

	public bool Assault { get; set; }

	public bool Siege { get; set; }

	public string? BasicThwartStat { get; set; }

	public int AccelerationIcons { get; set; }

	public int AmplifyIcons { get; set; }

	public List<string> CoveredIcons { get; set; } = new List<string>();

	public int? CardsLeft { get; set; }

	public string? CardsLeftLabel { get; set; }

	public string? ImageUrl { get; set; }

	public List<CardDto> AttachedCards { get; set; } = new List<CardDto>();

	public List<TokenDto> Tokens { get; set; } = new List<TokenDto>();

	public Guid UniqueId { get; set; }

	public bool CanUseAbility { get; set; }

	public int Stage { get; set; }

	public int TotalStages { get; set; }

	public bool IsFinalStage { get; set; }
}
