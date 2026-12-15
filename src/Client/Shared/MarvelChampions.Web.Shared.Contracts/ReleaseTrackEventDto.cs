using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class ReleaseTrackEventDto
{
	public string? FromStage { get; set; }

	public string ToStage { get; set; } = "";

	public string? Note { get; set; }

	public string By { get; set; } = "";

	public DateTime At { get; set; }
}
