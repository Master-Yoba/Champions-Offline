using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class AdminDeckRowDto
{
	public Guid Id { get; set; }

	public string Name { get; set; } = "";

	public string HeroName { get; set; } = "";

	public string Aspects { get; set; } = "";

	public string OwnerId { get; set; } = "";

	public string OwnerName { get; set; } = "";

	public bool IsPublic { get; set; }

	public DateTime ModifiedAt { get; set; }
}
