namespace MarvelChampions.Web.Shared.Models;

public class IndirectDamageTargetDto
{
	public string TargetId { get; set; } = string.Empty;

	public string TargetName { get; set; } = string.Empty;

	public int CurrentHealth { get; set; }

	public int MaxHealth { get; set; }

	public int MaxAssignable { get; set; }

	public int AssignedDamage { get; set; }

	public bool HasTough { get; set; }

	public bool IsIdentity { get; set; }

	public string? ImageUrl { get; set; }
}
