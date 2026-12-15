using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorRecruitRequest
{
	[Required]
	[StringLength(100)]
	public string Hero { get; set; } = string.Empty;
}
