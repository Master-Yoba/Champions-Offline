using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class UserCollection
{
	public string UserId { get; set; } = "";

	public Dictionary<string, int> OwnedQuantities { get; set; } = new Dictionary<string, int>();

	public List<string> WishlistCardIds { get; set; } = new List<string>();

	public DateTime LastUpdated { get; set; }
}
