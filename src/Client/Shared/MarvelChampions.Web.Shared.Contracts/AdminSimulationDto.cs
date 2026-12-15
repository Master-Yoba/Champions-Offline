using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class AdminSimulationDto
{
	public string Id { get; set; } = "";

	public string Title { get; set; } = "";

	public int Seed { get; set; }

	public string Status { get; set; } = "";

	public string? Progress { get; set; }

	public string? Result { get; set; }

	public string? Error { get; set; }

	public DateTime StartedAt { get; set; }

	public DateTime? FinishedAt { get; set; }

	public bool HasReplay { get; set; }
}
