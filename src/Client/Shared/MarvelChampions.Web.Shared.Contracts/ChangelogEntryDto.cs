using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class ChangelogEntryDto
{
	public string Version { get; set; } = "";

	public DateTime Date { get; set; }

	public string Summary { get; set; } = "";

	public List<ChangelogSectionDto> Sections { get; set; } = new List<ChangelogSectionDto>();
}
