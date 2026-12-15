using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class HandSetupRequest
{
	[StringLength(100)]
	public string? Name { get; set; }

	public int StartChapter { get; set; }

	public int Seats { get; set; } = 1;

	public bool Expert { get; set; }

	public int? StandardTier { get; set; }

	public int? ExpertTier { get; set; }

	[MaxLength(200)]
	public Dictionary<string, List<string>>? Answers { get; set; }
}
