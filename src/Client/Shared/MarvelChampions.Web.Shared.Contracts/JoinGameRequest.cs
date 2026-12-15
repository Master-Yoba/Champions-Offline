using System;
using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class JoinGameRequest
{
	[StringLength(100, ErrorMessage = "Hero ID cannot exceed 100 characters")]
	public string? HeroId { get; set; }

	public Guid? DeckId { get; set; }

	public long? MarvelCdbDeckId { get; set; }
}
