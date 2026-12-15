using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CatalogHeroDto
{
	public string Name { get; set; } = "";

	public string AlterEgo { get; set; } = "";

	public HeroAvailability Availability { get; set; }

	public string ImageUrl { get; set; } = "";

	public List<CatalogCardDto> SignatureCards { get; set; } = new List<CatalogCardDto>();

	public List<CatalogCardDto> OptionalCards { get; set; } = new List<CatalogCardDto>();

	public List<IdentityFaceDto> Faces { get; set; } = new List<IdentityFaceDto>();

	public List<string> Products { get; set; } = new List<string>();
}
