namespace MarvelChampions.Web.Shared.Contracts;

public class AISuggestionDto
{
	public string ActionType { get; set; } = string.Empty;

	public string? SourceCardId { get; set; }

	public string? SourceCardName { get; set; }

	public string? TargetCardId { get; set; }

	public string? TargetCardName { get; set; }

	public string Description { get; set; } = string.Empty;

	public double ConfidenceScore { get; set; }

	public string? Reasoning { get; set; }

	public ExpectedOutcomeDto? ExpectedOutcome { get; set; }
}
