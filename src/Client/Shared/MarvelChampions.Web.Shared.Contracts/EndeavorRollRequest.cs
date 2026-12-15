using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorRollRequest
{
	[StringLength(100)]
	public string? VillainId { get; set; }
}
