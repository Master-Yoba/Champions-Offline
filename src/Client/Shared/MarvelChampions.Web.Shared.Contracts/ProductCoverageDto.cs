using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class ProductCoverageDto
{
	public string Code { get; set; } = "";

	public string Name { get; set; } = "";

	public string Kind { get; set; } = "";

	public int Total { get; set; }

	public int InEngine { get; set; }

	public List<MissingCardDto> Missing { get; set; } = new List<MissingCardDto>();
}
