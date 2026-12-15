using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class PrivateScenarioAccessDto
{
	public List<string> Hidden { get; set; } = new List<string>();

	public List<string> Visible { get; set; } = new List<string>();
}
