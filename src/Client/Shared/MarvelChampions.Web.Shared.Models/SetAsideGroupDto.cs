using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class SetAsideGroupDto
{
	public string Label { get; set; } = "";

	public bool IsSpoiler { get; set; }

	public List<CardDto> Cards { get; set; } = new List<CardDto>();
}
