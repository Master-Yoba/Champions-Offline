using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class RenameCampaignRunRequest
{
	[StringLength(100)]
	public string? Name { get; set; }
}
