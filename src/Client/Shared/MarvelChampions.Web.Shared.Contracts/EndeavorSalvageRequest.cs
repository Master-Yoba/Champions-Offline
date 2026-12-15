using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorSalvageRequest
{
	[StringLength(4)]
	public string? Pool { get; set; }
}
