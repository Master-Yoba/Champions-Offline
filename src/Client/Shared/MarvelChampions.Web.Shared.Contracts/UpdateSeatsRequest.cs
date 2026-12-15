using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class UpdateSeatsRequest
{
	[Range(1, 4)]
	public int MaxPlayers { get; set; }
}
