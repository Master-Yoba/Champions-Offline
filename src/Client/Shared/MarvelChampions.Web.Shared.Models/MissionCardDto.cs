using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class MissionCardDto
{
	public Guid UniqueId { get; set; }

	public string Name { get; set; } = "";

	public string CardId { get; set; } = "";

	public string ImageUrl { get; set; } = "";

	public int Health { get; set; }

	public int MaxHealth { get; set; }

	public int Attack { get; set; }

	public int Thwart { get; set; }

	public List<string> Icons { get; set; } = new List<string>();

	public int OwnerSeat { get; set; }

	public string? OwnerHero { get; set; }

	public bool IsOverseer { get; set; }

	public bool CannotTakeDamage { get; set; }

	public string? Ability { get; set; }

	public List<string> Attachments { get; set; } = new List<string>();

	public int FacedownCount { get; set; }

	public bool Tough { get; set; }
}
