using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class NameplateSubjectDto
{
	public string Kind { get; set; } = "";

	public string Key { get; set; } = "";

	public string Name { get; set; } = "";

	public int Tier { get; set; }

	public string? Title { get; set; }

	public double HeldBy { get; set; }

	public string? Next { get; set; }

	public string? NextOnExpert { get; set; }

	public List<NameplateGoalDto> Goals { get; set; } = new List<NameplateGoalDto>();

	public List<NameplateGoalDto> Earned { get; set; } = new List<NameplateGoalDto>();
}
