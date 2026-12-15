using System;

namespace MarvelChampions.Web.Client.Services;

public class Friend
{
	public string Id { get; set; } = "";

	public string Username { get; set; } = "";

	public string? AvatarUrl { get; set; }

	public DateTime FriendsSince { get; set; }

	public int GamesPlayedTogether { get; set; }

	public string? CurrentGameId { get; set; }

	public string? FavoriteHero { get; set; }

	public int Rating { get; set; }
}
