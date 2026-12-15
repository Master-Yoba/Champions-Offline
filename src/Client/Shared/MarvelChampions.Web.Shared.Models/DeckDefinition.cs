using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Models;

public class DeckDefinition
{
	public long? Id { get; set; }

	public string Name { get; set; } = "New Deck";

	public string IdentityCardId { get; set; } = "";

	public string Aspect { get; set; } = "";

	public Dictionary<string, int> CardQuantities { get; set; } = new Dictionary<string, int>();

	public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

	public DateTime ModifiedDate { get; set; } = DateTime.UtcNow;

	public string? Description { get; set; }

	public long? MarvelCdbId { get; set; }

	public string? UserId { get; set; }

	public bool IsPublic { get; set; }

	public DeckValidationResult? ValidationStatus { get; set; }

	public int TotalCards => CardQuantities.Sum((KeyValuePair<string, int> kvp) => kvp.Value);

	public bool IsValid => ValidationStatus?.IsValid ?? false;
}
