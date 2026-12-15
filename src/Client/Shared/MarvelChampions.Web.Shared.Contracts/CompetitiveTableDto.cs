using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public class CompetitiveTableDto
{
	[Range(1, 2)]
	public int TeamSize { get; set; } = 1;

	public List<CompetitiveScenarioDto> Scenarios { get; set; } = new List<CompetitiveScenarioDto>();

	public CompetitiveScenarioDto ScenarioFor(int side)
	{
		CompetitiveScenarioDto competitiveScenarioDto = Scenarios.FirstOrDefault((CompetitiveScenarioDto x) => x.Side == side);
		if (competitiveScenarioDto == null)
		{
			competitiveScenarioDto = new CompetitiveScenarioDto
			{
				Side = side
			};
			Scenarios.Add(competitiveScenarioDto);
		}
		return competitiveScenarioDto;
	}
}
