using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Models;

public class DeckValidationResult
{
	public bool IsValid { get; set; }

	public List<ValidationError> Errors { get; set; } = new List<ValidationError>();

	public List<ValidationWarning> Warnings { get; set; } = new List<ValidationWarning>();

	public DeckStatistics Statistics { get; set; } = new DeckStatistics();

	public bool HasErrors => Errors.Any();

	public bool HasWarnings => Warnings.Any();
}
