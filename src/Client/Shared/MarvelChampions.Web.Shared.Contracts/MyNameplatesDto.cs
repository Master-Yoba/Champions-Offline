using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class MyNameplatesDto
{
	public string? WornTitleId { get; set; }

	public int BadgeCount { get; set; }

	public bool Hidden { get; set; }

	public NameplateDynamic Dynamic { get; set; }

	public List<NameplateTitleDto> Titles { get; set; } = new List<NameplateTitleDto>();

	public List<NameplateSubjectDto> Villains { get; set; } = new List<NameplateSubjectDto>();

	public List<NameplateSubjectDto> Heroes { get; set; } = new List<NameplateSubjectDto>();

	public List<NameplateSubjectDto> Tables { get; set; } = new List<NameplateSubjectDto>();

	public int Available { get; set; }
}
