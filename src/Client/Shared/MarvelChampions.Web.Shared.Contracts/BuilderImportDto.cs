using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class BuilderImportDto
{
	public DeckDraftDto? Draft { get; set; }

	public List<ImportSkippedCardDto> Skipped { get; set; } = new List<ImportSkippedCardDto>();

	public string SourceName { get; set; } = "";

	public string? Error { get; set; }
}
