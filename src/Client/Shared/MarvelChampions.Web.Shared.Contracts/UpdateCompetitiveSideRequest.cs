using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class UpdateCompetitiveSideRequest
{
	[Range(1, 2)]
	public int Side { get; set; }
}
