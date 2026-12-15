using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class StartLeagueRoundGameRequest
{
	public Guid RoundId { get; set; }

	public string HeroId { get; set; } = "";

	public string Aspect { get; set; } = "";

	public long? DeckId { get; set; }

	public List<SeatSetup> ExtraSeats { get; set; } = new List<SeatSetup>();
}
