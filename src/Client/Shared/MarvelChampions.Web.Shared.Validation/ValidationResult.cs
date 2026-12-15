using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Validation;

public class ValidationResult
{
	public bool IsValid { get; set; } = true;

	public List<ValidationError> Errors { get; set; } = new List<ValidationError>();

	public List<ValidationWarning> Warnings { get; set; } = new List<ValidationWarning>();

	public void AddError(string code, string message, string? cardId = null)
	{
		IsValid = false;
		Errors.Add(new ValidationError
		{
			Code = code,
			Message = message,
			CardId = cardId,
			Severity = ValidationSeverity.Error
		});
	}

	public void AddWarning(string code, string message, string? suggestion = null)
	{
		Warnings.Add(new ValidationWarning
		{
			Code = code,
			Message = message,
			Suggestion = suggestion
		});
	}
}
