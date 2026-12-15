using System;

namespace MarvelChampions.Web.Client.Services;

public class DeckRating
{
	public string DeckId { get; set; } = "";

	public string UserId { get; set; } = "";

	public int Rating { get; set; }

	public DateTime RatedAt { get; set; }
}
