using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorShopBuyRequest
{
	[Required]
	[StringLength(20)]
	public string CardId { get; set; } = string.Empty;
}
