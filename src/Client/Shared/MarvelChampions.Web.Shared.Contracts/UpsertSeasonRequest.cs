using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class UpsertSeasonRequest
{
	public Guid? Id { get; set; }

	public string Name { get; set; } = "";

	public string Description { get; set; } = "";

	public DateTime StartDate { get; set; }

	public DateTime EndDate { get; set; }

	public bool IsActive { get; set; }

	public string DeckPoolRule { get; set; } = "any";
}
