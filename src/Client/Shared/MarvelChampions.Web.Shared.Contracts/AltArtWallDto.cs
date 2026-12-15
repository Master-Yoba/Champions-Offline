using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class AltArtWallDto
{
	public bool IsOwn { get; set; }

	public string? OwnerName { get; set; }

	public List<AltArtSquareDto> Squares { get; set; } = new List<AltArtSquareDto>();

	public int UnlockedCount { get; set; }

	public int TotalCount { get; set; }

	public List<AltArtSquareDto> Unseen { get; set; } = new List<AltArtSquareDto>();

	public int PlayerBase { get; set; }
}
