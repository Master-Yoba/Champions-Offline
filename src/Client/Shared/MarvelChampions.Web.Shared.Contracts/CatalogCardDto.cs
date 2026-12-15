using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MarvelChampions.Web.Shared.Contracts;

public class CatalogCardDto
{
	public string Id { get; set; } = "";

	public List<string> AllIds { get; set; } = new List<string>();

	public string Name { get; set; } = "";

	public string Type { get; set; } = "";

	public string Aspect { get; set; } = "";

	public string PrintedAspect { get; set; } = "";

	public int Cost { get; set; }

	public bool IsUnique { get; set; }

	public int MaxPerDeck { get; set; } = 3;

	[JsonIgnore]
	public int CopyLimit => Math.Min(IsUnique ? 1 : 3, Math.Max(1, MaxPerDeck));

	public bool IsPermanent { get; set; }

	public bool IsStarting { get; set; }

	public List<string> Traits { get; set; } = new List<string>();

	public string Text { get; set; } = "";

	public List<string> Resources { get; set; } = new List<string>();

	public List<string> EventTypes { get; set; } = new List<string>();

	public int Cycle { get; set; }

	public string CycleName { get; set; } = "";

	public string ImageUrl { get; set; } = "";

	public int SignatureQuantity { get; set; }

	public string? ReplacesId { get; set; }

	public bool ExpertOnly { get; set; }

	public string? CampaignBox { get; set; }

	[JsonIgnore]
	public bool IsCampaignOnly => CampaignBox != null;

	public bool IsUnreleased { get; set; }

	public bool IsCustom { get; set; }

	public string? Creator { get; set; }

	public string? CustomPack { get; set; }

	public string? CustomGate { get; set; }

	public List<string> TeamUpCharacters { get; set; } = new List<string>();

	public List<string> Products { get; set; } = new List<string>();
}
