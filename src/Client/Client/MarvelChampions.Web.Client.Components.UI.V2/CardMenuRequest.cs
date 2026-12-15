using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public sealed class CardMenuRequest
{
	public string? Art { get; set; }

	public string? Name { get; set; }

	public bool Wide { get; set; }

	public bool NoFlip { get; set; }

	public string? FlipArt { get; set; }

	public bool ThirdSide { get; set; }

	public string? Subtitle { get; set; }

	public string? OtherSideName { get; set; }

	public int? Thwart { get; set; }

	public int? Scheme { get; set; }

	public int? Attack { get; set; }

	public int? Health { get; set; }

	public int? MaxHealth { get; set; }

	public List<CardMenuAction> Actions { get; } = new List<CardMenuAction>();

	public List<CardMenuStatus> Statuses { get; } = new List<CardMenuStatus>();

	public double X { get; set; }

	public double Y { get; set; }
}
