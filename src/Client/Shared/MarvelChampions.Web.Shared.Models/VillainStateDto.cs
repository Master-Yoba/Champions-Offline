using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class VillainStateDto
{
	public Guid UniqueId { get; set; }

	public string VillainId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public int Stage { get; set; }

	public string? StageLabel { get; set; }

	public bool NoHitPoints { get; set; }

	public int Health { get; set; }

	public int MaxHealth { get; set; }

	public int Attack { get; set; }

	public int Scheme { get; set; }

	public bool Stunned { get; set; }

	public bool Confused { get; set; }

	public int StunnedCount { get; set; }

	public int ConfusedCount { get; set; }

	public bool Tough { get; set; }

	public int ToughCount { get; set; }

	public bool Weakened { get; set; }

	public bool Empowered { get; set; }

	public bool Cloaked { get; set; }

	public int CloakedCount { get; set; }

	public bool Dazed { get; set; }

	public int Retaliate { get; set; }

	public List<TokenDto> Tokens { get; set; } = new List<TokenDto>();

	public List<CardDto> Attachments { get; set; } = new List<CardDto>();

	public string? ImageUrl { get; set; }

	public List<CardDto> OtherForms { get; set; } = new List<CardDto>();

	public int BoostCardCount { get; set; }

	public bool IsActiveVillain { get; set; } = true;

	public int? ActivationOrder { get; set; }

	public List<string> ActiveKeywords { get; set; } = new List<string>();

	public string? AltArtCaption { get; set; }
}
