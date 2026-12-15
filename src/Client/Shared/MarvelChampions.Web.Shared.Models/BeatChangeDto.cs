using System;

namespace MarvelChampions.Web.Shared.Models;

public class BeatChangeDto
{
	public Guid CardId { get; set; }

	public string Kind { get; set; } = "";

	public int Delta { get; set; }
}
