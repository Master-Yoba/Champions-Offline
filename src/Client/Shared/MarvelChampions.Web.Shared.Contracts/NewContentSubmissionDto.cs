using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class NewContentSubmissionDto
{
	public string DriveUrl { get; set; } = "";

	public string CreatorName { get; set; } = "";

	public string DiscordHandle { get; set; } = "";

	public List<ContentSubmissionItemDto> Items { get; set; } = new List<ContentSubmissionItemDto>();
}
