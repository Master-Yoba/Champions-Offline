using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public class SeatSetup
{
	[StringLength(100)]
	public string HeroId { get; set; } = string.Empty;

	[StringLength(50)]
	public string? Aspect { get; set; }

	public long? DeckId { get; set; }

	public int FirstPlayerSeat { get; set; } = 1;

	public static int FirstPlayerOf(IEnumerable<SeatSetup>? seats)
	{
		return seats?.FirstOrDefault()?.FirstPlayerSeat ?? 1;
	}
}
