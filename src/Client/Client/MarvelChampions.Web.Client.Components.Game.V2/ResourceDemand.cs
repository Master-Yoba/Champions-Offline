using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public sealed class ResourceDemand
{
	private readonly List<string> _picked = new List<string>();

	public string Key { get; init; } = "";

	public ResourceRequirementsDto Requirements { get; set; } = new ResourceRequirementsDto();

	public List<CardChoiceOptionDto> Options { get; set; } = new List<CardChoiceOptionDto>();

	public IReadOnlyList<string> Picked => _picked;

	public int PickedValue
	{
		get
		{
			var (num, num2, num3, num4) = Counted();
			return num + num2 + num3 + num4;
		}
	}

	public bool Covered
	{
		get
		{
			ResourceRequirementsDto requirements = Requirements;
			var (num, num2, num3, num4) = Counted();
			foreach (CardDto item in (from id in _picked
				select Options.FirstOrDefault((CardChoiceOptionDto o) => o.ChoiceId == id)?.Card into c
				where c != null && c.ExtraResourcePotential > 0
				select c).DistinctBy((CardDto c) => c.UniqueId))
			{
				switch (item.ExtraResourceSymbol)
				{
				case "Physical":
					num2 += item.ExtraResourcePotential;
					break;
				case "Energy":
					num3 += item.ExtraResourcePotential;
					break;
				case "Mental":
					num += item.ExtraResourcePotential;
					break;
				}
			}
			int num5 = requirements.TypedShortfall(num, num2, num3);
			if (num4 - requirements.Wild < num5)
			{
				return false;
			}
			if (DistinctTypes() < requirements.MinDifferentTypes)
			{
				return false;
			}
			return num + num2 + num3 + num4 >= requirements.Total;
		}
	}

	public bool IsPicked(string choiceId)
	{
		return _picked.Contains(choiceId);
	}

	public void Toggle(string choiceId)
	{
		if (!_picked.Remove(choiceId) && Blocked(choiceId) == null)
		{
			_picked.Add(choiceId);
		}
	}

	public string? Blocked(string choiceId)
	{
		if (IsPicked(choiceId) || Requirements.Total <= 0 || !Covered)
		{
			return null;
		}
		return "the cost is already paid";
	}

	public void Clear()
	{
		_picked.Clear();
	}

	public void Sync(ResourceRequirementsDto requirements, List<CardChoiceOptionDto> options)
	{
		Requirements = requirements;
		Options = options;
		_picked.RemoveAll((string id) => options.All((CardChoiceOptionDto o) => o.ChoiceId != id));
	}

	public static (int Mental, int Physical, int Energy, int Wild) Worth(CardChoiceOptionDto? option, string id)
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		Dictionary<string, int> dictionary = option?.ResourceValues;
		if (dictionary != null && dictionary.Count > 0)
		{
			foreach (var (text2, num6) in dictionary)
			{
				switch (text2)
				{
				case "Mental":
					num += num6;
					break;
				case "Physical":
					num2 += num6;
					break;
				case "Energy":
					num3 += num6;
					break;
				case "Wild":
					num4 += num6;
					break;
				}
			}
			return (Mental: num, Physical: num2, Energy: num3, Wild: num4);
		}
		string text3;
		if (!id.Contains('_'))
		{
			text3 = id;
		}
		else
		{
			int num7 = id.LastIndexOf('_') + 1;
			text3 = id.Substring(num7, id.Length - num7);
		}
		string text4 = text3;
		int num8 = Math.Max(1, option?.Amount ?? 1);
		switch (text4)
		{
		case "Mental":
			num += num8;
			break;
		case "Physical":
			num2 += num8;
			break;
		case "Energy":
			num3 += num8;
			break;
		case "Wild":
			num4 += num8;
			break;
		}
		return (Mental: num, Physical: num2, Energy: num3, Wild: num4);
	}

	public int Total(CardChoiceOptionDto option)
	{
		var (num, num2, num3, num4) = Worth(option, option.ChoiceId);
		return num + num2 + num3 + num4;
	}

	public (int Mental, int Physical, int Energy, int Wild) Counted()
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		foreach (string id in _picked)
		{
			(int Mental, int Physical, int Energy, int Wild) tuple = Worth(Options.FirstOrDefault((CardChoiceOptionDto o) => o.ChoiceId == id), id);
			int item = tuple.Mental;
			int item2 = tuple.Physical;
			int item3 = tuple.Energy;
			int item4 = tuple.Wild;
			num += item;
			num2 += item2;
			num3 += item3;
			num4 += item4;
		}
		return (Mental: num, Physical: num2, Energy: num3, Wild: num4);
	}

	public int DistinctTypes()
	{
		var (num, num2, num3, num4) = Counted();
		return ((num > 0) ? 1 : 0) + ((num2 > 0) ? 1 : 0) + ((num3 > 0) ? 1 : 0) + num4;
	}

	public string Owed()
	{
		ResourceRequirementsDto requirements = Requirements;
		(int Mental, int Physical, int Energy, int Wild) tuple = Counted();
		int item = tuple.Mental;
		int item2 = tuple.Physical;
		int item3 = tuple.Energy;
		int item4 = tuple.Wild;
		List<string> owed = new List<string>();
		int spare = Math.Max(0, item4 - requirements.Wild);
		if (requirements.MentalPhysicalPooled)
		{
			Owe(requirements.Mental + requirements.Physical, item + item2, "mental or physical");
		}
		else
		{
			Owe(requirements.Mental, item, "mental");
			Owe(requirements.Physical, item2, "physical");
		}
		Owe(requirements.Energy, item3, "energy");
		int num = Math.Max(0, requirements.Total - (item + item2 + item3 + item4));
		if (num > 0 && owed.Count == 0)
		{
			owed.Add($"{num} more");
		}
		if (owed.Count != 0)
		{
			return "Still owed: " + string.Join(", ", owed) + ".";
		}
		if (!Covered)
		{
			return "Pick resources to pay.";
		}
		return "Enough to pay.";
		void Owe(int need, int have, string name)
		{
			int num2 = Math.Max(0, need - have);
			int num3 = Math.Min(num2, spare);
			spare -= num3;
			if (num2 - num3 > 0)
			{
				owed.Add($"{num2 - num3} {name}");
			}
		}
	}

	public string Answer()
	{
		return string.Join(",", _picked);
	}
}
