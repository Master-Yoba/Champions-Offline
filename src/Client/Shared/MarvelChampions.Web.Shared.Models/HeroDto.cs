using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class HeroDto
{
	public string HeroId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string AlterEgoName { get; set; } = string.Empty;

	public int HandSize { get; set; }

	public int Health { get; set; }

	public int Attack { get; set; }

	public int Thwart { get; set; }

	public int Defense { get; set; }

	public int Recovery { get; set; }

	public List<string> Keywords { get; set; } = new List<string>();

	public string Set { get; set; } = string.Empty;

	public string? ImageUrl { get; set; }

	public string? HeroImageUrl { get; set; }

	public string? AlterEgoImageUrl { get; set; }

	public List<CardDto> SignatureCards { get; set; } = new List<CardDto>();

	public bool Released { get; set; } = true;
}
