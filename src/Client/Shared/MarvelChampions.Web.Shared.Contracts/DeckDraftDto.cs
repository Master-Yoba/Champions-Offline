using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text.Json.Serialization;

namespace MarvelChampions.Web.Shared.Contracts;

public class DeckDraftDto
{
	[StringLength(100)]
	public string HeroName { get; set; } = "";

	[StringLength(20)]
	public string Aspect { get; set; } = "";

	public List<string> Aspects { get; set; } = new List<string>();

	[JsonIgnore]
	public List<string> ChosenAspects
	{
		get
		{
			if (Aspects.Count <= 0)
			{
				if (!string.IsNullOrWhiteSpace(Aspect))
				{
					return new List<string> { Aspect };
				}
				return new List<string>();
			}
			return Aspects.Where((string a) => !string.IsNullOrWhiteSpace(a)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		}
	}

	[StringLength(120)]
	public string Name { get; set; } = "";

	public Dictionary<string, int> Slots { get; set; } = new Dictionary<string, int>();

	public Dictionary<string, int> DraftSlots { get; set; } = new Dictionary<string, int>();

	public GameEnvironment Environment { get; set; }

	public List<string> LimitedProducts { get; set; } = new List<string>();
}
