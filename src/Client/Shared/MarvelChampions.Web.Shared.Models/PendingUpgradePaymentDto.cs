namespace MarvelChampions.Web.Shared.Models;

public class PendingUpgradePaymentDto
{
	public string CardId { get; set; } = string.Empty;

	public string CardName { get; set; } = string.Empty;

	public string? TargetCardId { get; set; }

	public string? TargetCardName { get; set; }

	public int RequiredCost { get; set; }

	public int OriginalCost { get; set; }

	public string? ImageUrl { get; set; }
}
