using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignChoiceRequest
{
	[Required]
	[StringLength(100)]
	public string Key { get; set; } = string.Empty;

	[Range(0, 4)]
	public int Seat { get; set; }

	[StringLength(200)]
	public string? Value { get; set; }
}
