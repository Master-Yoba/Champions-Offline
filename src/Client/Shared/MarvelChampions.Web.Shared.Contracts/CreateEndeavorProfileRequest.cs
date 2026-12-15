using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class CreateEndeavorProfileRequest
{
	[Required]
	[StringLength(100)]
	public string StarterHero { get; set; } = string.Empty;

	[Range(0, 2)]
	public int StartingBand { get; set; }

	[StringLength(100)]
	public string? SecondHero { get; set; }

	public bool AllowCustomHeroes { get; set; }
}
