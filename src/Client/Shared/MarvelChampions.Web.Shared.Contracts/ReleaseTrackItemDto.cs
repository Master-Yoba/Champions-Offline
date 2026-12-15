using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class ReleaseTrackItemDto
{
	public string Name { get; set; } = "";

	public string Kind { get; set; } = "";

	public string Designer { get; set; } = "";

	public bool DesignerLinked { get; set; }

	public string? DesignerAccount { get; set; }

	public string Stage { get; set; } = "Built";

	public DateTime StageSince { get; set; }

	public string? Note { get; set; }

	public List<ReleaseTrackEventDto> History { get; set; } = new List<ReleaseTrackEventDto>();
}
