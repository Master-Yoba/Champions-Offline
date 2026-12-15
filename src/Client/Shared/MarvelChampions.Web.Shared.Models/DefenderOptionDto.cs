namespace MarvelChampions.Web.Shared.Models;

public class DefenderOptionDto
{
	public string Id { get; set; } = string.Empty;

	public string DefenderId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string DefenderName { get; set; } = string.Empty;

	public string Type { get; set; } = string.Empty;

	public string DefenderType { get; set; } = string.Empty;

	public int Health { get; set; }

	public int CurrentHealth { get; set; }

	public int MaxHealth { get; set; }

	public int Defense { get; set; }

	public int DefenseValue { get; set; }

	public bool CanDefend { get; set; }

	public string? CannotDefendReason { get; set; }

	public string? ImageUrl { get; set; }

	public bool HasTough { get; set; }

	public int ResultingDamage { get; set; }

	public int ResultingHealth { get; set; }

	public string? Consequence { get; set; }

	public bool IsRecommended { get; set; }

	public int OwnerPlayerNumber { get; set; }

	public string? OwnerName { get; set; }

	public bool IsOtherPlayer { get; set; }
}
