using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class MinionStateDto
{
	public Guid UniqueId { get; set; }

	public string MinionId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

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

	public bool Dazed { get; set; }

	public int Retaliate { get; set; }

	public int Threat { get; set; }

	public string? EngagedWithPlayerId { get; set; }

	public List<string> Keywords { get; set; } = new List<string>();

	public List<string> ActiveKeywords { get; set; } = new List<string>();

	public string? ImageUrl { get; set; }

	public List<CardDto> Attachments { get; set; } = new List<CardDto>();

	public int BoostCardCount { get; set; }

	public int AccelerationTokens { get; set; }

	public List<TokenDto> Tokens { get; set; } = new List<TokenDto>();

	public bool HasActionAbility { get; set; }

	public string? ZoneLabel { get; set; }
}
