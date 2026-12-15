using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CardLibraryIndexDto
{
	public List<CardLibraryEntryDto> Heroes { get; set; } = new List<CardLibraryEntryDto>();

	public List<CardLibraryEntryDto> Villains { get; set; } = new List<CardLibraryEntryDto>();

	public List<CardLibraryEntryDto> Sets { get; set; } = new List<CardLibraryEntryDto>();
}
