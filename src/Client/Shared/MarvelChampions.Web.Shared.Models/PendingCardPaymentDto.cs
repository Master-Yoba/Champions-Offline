using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class PendingCardPaymentDto
{
	public string CardUniqueId { get; set; } = string.Empty;

	public string CardId { get; set; } = string.Empty;

	public string CardName { get; set; } = string.Empty;

	public int OriginalCost { get; set; }

	public int CurrentCost { get; set; }

	public string? TargetCardId { get; set; }

	public string? ImageUrl { get; set; }

	public bool VariableCost { get; set; }

	public bool CanOverpay { get; set; }

	public bool EarthArmed { get; set; }

	public List<string> Requirement { get; set; } = new List<string>();

	public bool Alliance { get; set; }

	public List<string>? AllianceCardIds { get; set; }

	public int PayerPlayerNumber { get; set; }

	public int Contributed { get; set; }

	public List<AllianceSeatDto> AllianceSeats { get; set; } = new List<AllianceSeatDto>();
}
