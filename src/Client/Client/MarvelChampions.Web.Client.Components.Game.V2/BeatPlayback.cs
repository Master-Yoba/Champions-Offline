using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public sealed class BeatPlayback
{
	public bool Active { get; set; }

	public string Eyebrow { get; set; } = "";

	public string Title { get; set; } = "";

	public string? WhoArt { get; set; }

	public string Caption { get; set; } = "";

	public List<PanelCard> Cards { get; set; } = new List<PanelCard>();

	public Action? Skip { get; set; }
}
