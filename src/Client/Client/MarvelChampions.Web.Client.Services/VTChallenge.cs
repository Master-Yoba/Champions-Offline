using System;
using System.Collections.Generic;
using System.Globalization;

namespace MarvelChampions.Web.Client.Services;

public class VTChallenge
{
	public const int CustomContentCycle = 12;

	public string Id { get; set; } = "";

	public string Name { get; set; } = "";

	public string VillainId { get; set; } = "";

	public string Villain { get; set; } = "";

	public List<string> ModuleIds { get; set; } = new List<string>();

	public List<string> Modules { get; set; } = new List<string>();

	public int Difficulty { get; set; }

	public int Cycle { get; set; }

	public List<string> Themes { get; set; } = new List<string>();

	public string Notes { get; set; } = "";

	public string? AvailableFrom { get; set; }

	public bool IsFromVillainTheory
	{
		get
		{
			if (Cycle >= 1)
			{
				return Cycle <= 10;
			}
			return false;
		}
	}

	public bool IsCustomContent => Cycle >= 12;

	public List<string> MainSchemes { get; set; } = new List<string>();

	public string? MainSchemeStage1
	{
		get
		{
			if (MainSchemes.Count <= 0)
			{
				return null;
			}
			return MainSchemes[0];
		}
	}

	public string? MainSchemeStage2
	{
		get
		{
			if (MainSchemes.Count <= 1)
			{
				return null;
			}
			return MainSchemes[1];
		}
	}

	public bool IsAvailableOn(DateOnly date)
	{
		if (!string.IsNullOrEmpty(AvailableFrom))
		{
			if (DateOnly.TryParse(AvailableFrom, CultureInfo.InvariantCulture, out var result))
			{
				return date >= result;
			}
			return false;
		}
		return true;
	}
}
