using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class PlayChallengeRequest
{
	public List<SeatSetup> ExtraSeats { get; set; } = new List<SeatSetup>();
}
