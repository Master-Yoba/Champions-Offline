using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Models;

public class DeckDto
{
	public Guid Id { get; set; }

	public long? MarvelCdbId { get; set; }

	public string Name { get; set; } = "New Deck";

	public string? HeroId { get; set; }

	public HeroDto? Hero { get; set; }

	public List<string> Aspects { get; set; } = new List<string>();

	public Dictionary<string, int> Slots { get; set; } = new Dictionary<string, int>();

	public List<DeckCardDto> Cards { get; set; } = new List<DeckCardDto>();

	public string? Description { get; set; }

	public string? Author { get; set; }

	public DateTime CreatedDate { get; set; }

	public DateTime ModifiedDate { get; set; }

	public bool IsPublic { get; set; }

	public string? ShareCode { get; set; }

	public int TotalCards => Slots.Values.Sum();

	public int SignatureCardCount { get; set; }

	public int AspectCardCount => TotalCards - SignatureCardCount;
}
