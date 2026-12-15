using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class PendingAcknowledgmentDto
{
	public string AcknowledgmentId { get; set; } = string.Empty;

	public string AcknowledgmentType { get; set; } = string.Empty;

	public string? CardType { get; set; }

	public string Title { get; set; } = string.Empty;

	public string Message { get; set; } = string.Empty;

	public string? Details { get; set; }

	public string? ImageUrl { get; set; }

	public string? CardName { get; set; }

	public List<AcknowledgmentCardDto>? Cards { get; set; }
}
