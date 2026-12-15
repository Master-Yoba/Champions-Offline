using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class PaymentSelection
{
	public List<CardDto> Cards { get; set; } = new List<CardDto>();

	public List<ResourceAbilityDto> ResourceAbilities { get; set; } = new List<ResourceAbilityDto>();
}
