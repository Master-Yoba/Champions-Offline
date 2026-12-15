using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class ChangelogSectionDto
{
	public string Title { get; set; } = "";

	public List<string> Items { get; set; } = new List<string>();
}
