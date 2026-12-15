using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public sealed class HandPayment
{
	private readonly List<Guid> _cards = new List<Guid>();

	private readonly HashSet<string> _abilities = new HashSet<string>();

	public string Key { get; init; } = "";

	public List<CardDto> Hand { get; private set; } = new List<CardDto>();

	public List<ResourceAbilityDto> Abilities { get; private set; } = new List<ResourceAbilityDto>();

	public CardDto? Target { get; private set; }

	public int Need { get; set; }

	public bool VariableCost { get; set; }

	public bool CanOverpay { get; set; }

	public List<string> Requirement { get; set; } = new List<string>();

	public bool IsCardCost { get; init; } = true;

	public bool EarthArmed { get; set; }

	private int EarthBonus
	{
		get
		{
			if (!EarthArmed)
			{
				return 0;
			}
			foreach (string key in _abilities)
			{
				ResourceAbilityDto resourceAbilityDto = Abilities.FirstOrDefault((ResourceAbilityDto a) => a.Key == key && a.Available && !a.OverpayOnly);
				if (resourceAbilityDto != null)
				{
					return (resourceAbilityDto.ResourceType == "Wild") ? 1 : 0;
				}
			}
			return (PickedCards.FirstOrDefault()?.Resources?.FirstOrDefault()?.Symbol == "Wild") ? 1 : 0;
		}
	}

	public bool AnyPicked
	{
		get
		{
			if (_cards.Count <= 0)
			{
				return _abilities.Count > 0;
			}
			return true;
		}
	}

	public int BasePaid => Hand.Where((CardDto c) => _cards.Contains(c.UniqueId)).Sum((Func<CardDto, int>)Value) + EarthBonus + Abilities.Where((ResourceAbilityDto a) => a.Available && !a.OverpayOnly && _abilities.Contains(a.Key)).Sum((Func<ResourceAbilityDto, int>)Value);

	public int Paid => BasePaid + Abilities.Where((ResourceAbilityDto a) => a.OverpayOnly && CanUse(a) && _abilities.Contains(a.Key)).Sum((Func<ResourceAbilityDto, int>)Value);

	private bool OptionalDoubling => Target?.DoublingIsOptional ?? false;

	private int FaceValuePaid => Hand.Where((CardDto c) => _cards.Contains(c.UniqueId)).Sum((CardDto c) => ResourceValue.Of(c, Target, ignoreDoubling: true)) + Abilities.Where((ResourceAbilityDto a) => a.Available && _abilities.Contains(a.Key)).Sum((ResourceAbilityDto a) => ResourceValue.Of(a, Target, ignoreDoubling: true));

	private bool DoublingCommitted
	{
		get
		{
			if (OptionalDoubling && Paid >= Need)
			{
				return FaceValuePaid < Need;
			}
			return false;
		}
	}

	public bool CostMet
	{
		get
		{
			if ((!IsCardCost || (!VariableCost && !CanOverpay)) && Paid >= Need && (!OptionalDoubling || FaceValuePaid >= Need))
			{
				return RequirementMet;
			}
			return false;
		}
	}

	public bool RequirementMet
	{
		get
		{
			if (Requirement.Count == 0)
			{
				return true;
			}
			List<(string, int)> source = (from r in Hand.Where((CardDto c) => _cards.Contains(c.UniqueId)).SelectMany((CardDto c) => c.Resources)
				select (Symbol: r.Symbol, Amount: r.Amount)).Concat(Abilities.Where((ResourceAbilityDto a) => (a.Available || a.OverpayOnly) && _abilities.Contains(a.Key)).SelectMany((ResourceAbilityDto a) => (a.ExtraResources ?? new List<CardResourceDto>()).Select((CardResourceDto e) => (Symbol: e.Symbol, Amount: e.Amount)).Prepend((a.ResourceType, a.Amount)))).ToList();
			int num = source.Where(((string Symbol, int Amount) r) => r.Symbol == "Wild").Sum(((string Symbol, int Amount) r) => Math.Max(1, r.Amount));
			foreach (IGrouping<string, string> group in from r in Requirement
				group r by r)
			{
				int num2 = source.Where(((string Symbol, int Amount) r) => r.Symbol == group.Key).Sum(((string Symbol, int Amount) r) => Math.Max(1, r.Amount));
				int num3 = group.Count() - num2;
				if (num3 > 0)
				{
					if (num < num3)
					{
						return false;
					}
					num -= num3;
				}
			}
			return true;
		}
	}

	public int PotentialExtra => Hand.Where((CardDto c) => _cards.Contains(c.UniqueId)).Sum((CardDto c) => c.ExtraResourcePotential);

	public bool Ready => Paid + PotentialExtra >= Need;

	public List<ResourceCount> PaidByType => ResourceTally.Of(Hand.Where((CardDto c) => _cards.Contains(c.UniqueId)), Abilities.Where((ResourceAbilityDto a) => _abilities.Contains(a.Key) && (a.Available || a.OverpayOnly)));

	public int PaidBonus => Math.Max(0, Paid - PaidByType.Sum((ResourceCount r) => r.Amount));

	public string? RequirementNote
	{
		get
		{
			if (Requirement.Count != 0)
			{
				return "Needs " + ResourceTally.Words(Requirement) + (RequirementMet ? " · met" : "");
			}
			return null;
		}
	}

	public string Tally => $"{Paid} of {Need} paid" + (CostMet ? ". The rest of your hand is held back" : "") + (DoublingCommitted ? ". This exhausts Void Coating and uses Power Cosmic" : "");

	public IEnumerable<CardDto> PickedCards => from id in _cards
		select Hand.FirstOrDefault((CardDto c) => c.UniqueId == id) into c
		where c != null
		select c;

	public List<string> PickedAbilityIds => _abilities.ToList();

	public void Sync(List<CardDto> hand, List<ResourceAbilityDto> abilities, CardDto? target)
	{
		Hand = hand;
		Abilities = abilities;
		Target = target;
	}

	public void Sync(List<CardDto> hand, List<ResourceAbilityDto> abilities, CardDto? target, PendingCardPaymentDto payment)
	{
		Sync(hand, abilities, target);
		Need = Math.Max(0, payment.CurrentCost - payment.Contributed);
		VariableCost = payment.VariableCost;
		CanOverpay = payment.CanOverpay;
		Requirement = payment.Requirement ?? new List<string>();
		EarthArmed = payment.EarthArmed;
	}

	public bool IsPicked(Guid id)
	{
		return _cards.Contains(id);
	}

	public bool IsPicked(ResourceAbilityDto a)
	{
		return _abilities.Contains(a.Key);
	}

	public void Toggle(Guid id)
	{
		if (!_cards.Remove(id))
		{
			_cards.Add(id);
		}
		else if (IsOrgSupport(id) && !_cards.Any(IsOrgSupport))
		{
			_abilities.RemoveWhere(IsOrgSupportGrant);
		}
	}

	public void Toggle(ResourceAbilityDto ability)
	{
		string key = ability.Key;
		if (_abilities.Remove(key))
		{
			if (IsReserveOrgSupport(ability) && !_cards.Any(IsOrgSupport))
			{
				_abilities.RemoveWhere(IsOrgSupportGrant);
			}
			return;
		}
		if (!string.IsNullOrEmpty(ability.ExclusiveGroup))
		{
			foreach (ResourceAbilityDto item in Abilities.Where((ResourceAbilityDto a) => a.ExclusiveGroup == ability.ExclusiveGroup && a.Key != key))
			{
				_abilities.Remove(item.Key);
			}
		}
		if (IsOrgSupportGrant(key) && _abilities.Count(IsOrgSupportGrant) >= 3)
		{
			return;
		}
		_abilities.Add(key);
		if (IsOrgSupportGrant(key) && !_cards.Any(IsOrgSupport))
		{
			CardDto cardDto = Hand.FirstOrDefault((CardDto c) => IsOrgSupport(c.UniqueId));
			if (cardDto != null)
			{
				_cards.Add(cardDto.UniqueId);
				return;
			}
		}
		if (IsOrgSupportGrant(key) && !_cards.Any(IsOrgSupport))
		{
			ResourceAbilityDto resourceAbilityDto = Abilities.FirstOrDefault(IsReserveOrgSupport);
			if (resourceAbilityDto != null)
			{
				_abilities.Add(resourceAbilityDto.Key);
			}
		}
	}

	private static bool IsReserveOrgSupport(ResourceAbilityDto a)
	{
		return string.Equals(a.SourceCardName, "Resource Reserve: Organizational Support", StringComparison.OrdinalIgnoreCase);
	}

	private static bool IsOrgSupportGrant(string key)
	{
		return key.StartsWith("orgsupport_", StringComparison.OrdinalIgnoreCase);
	}

	private bool IsOrgSupport(Guid id)
	{
		CardDto cardDto = Hand.FirstOrDefault((CardDto c) => c.UniqueId == id);
		if (cardDto != null && !cardDto.IsPhantom)
		{
			Guid uniqueId = cardDto.UniqueId;
			Guid? guid = Target?.UniqueId;
			if (uniqueId != guid)
			{
				return string.Equals(cardDto.Name, "Organizational Support", StringComparison.OrdinalIgnoreCase);
			}
		}
		return false;
	}

	public void Clear()
	{
		_cards.Clear();
		_abilities.Clear();
	}

	public int Value(CardDto c)
	{
		return ResourceValue.Of(c, Target);
	}

	public int Value(ResourceAbilityDto a)
	{
		return ResourceValue.Of(a, Target);
	}

	public bool IsBoosted(CardDto c)
	{
		return ResourceValue.IsBoosted(c, Target);
	}

	public bool IsBoosted(ResourceAbilityDto a)
	{
		return Value(a) > a.Amount + (a.ExtraResources ?? new List<CardResourceDto>()).Sum((CardResourceDto e) => e.Amount);
	}

	public bool CanUse(ResourceAbilityDto a)
	{
		if (a.Available && FitsTarget(a) && (!a.OverpayOnly || (IsCardCost && CanOverpay && BasePaid >= Need)))
		{
			if (!a.OverpayOnly && !IsPicked(a))
			{
				return !CostMet;
			}
			return true;
		}
		return false;
	}

	private bool FitsTarget(ResourceAbilityDto a)
	{
		if (Target != null)
		{
			if (string.IsNullOrEmpty(a.RequiredCardType) || string.Equals(Target.Type, a.RequiredCardType, StringComparison.OrdinalIgnoreCase))
			{
				if (!string.IsNullOrEmpty(a.RequiredKeyword))
				{
					List<string> keywords = Target.Keywords;
					if (keywords == null || !keywords.Contains(a.RequiredKeyword, StringComparer.OrdinalIgnoreCase))
					{
						goto IL_007a;
					}
				}
				if (a.RequiresIdentitySpecific)
				{
					return string.IsNullOrEmpty(Target.Aspect);
				}
				return true;
			}
			goto IL_007a;
		}
		return true;
		IL_007a:
		return false;
	}

	public string? Why(CardDto c)
	{
		if (_cards.Contains(c.UniqueId))
		{
			return null;
		}
		Guid uniqueId = c.UniqueId;
		Guid? guid = Target?.UniqueId;
		if (uniqueId == guid)
		{
			return "this is the card you are paying for";
		}
		if (c.IsPhantom)
		{
			return "in your discard pile, not your hand";
		}
		if (Value(c) == 0)
		{
			return "no resource icons";
		}
		if (CostMet)
		{
			return "the cost is already paid";
		}
		return null;
	}

	public bool CanPick(CardDto c)
	{
		return Why(c) == null;
	}

	public List<string> Answer()
	{
		return (from id in _cards
			select Hand.FirstOrDefault((CardDto c) => c.UniqueId == id) into c
			where c != null
			select c.UniqueId.ToString()).Concat(_abilities).ToList();
	}

	public static string Detail(ResourceAbilityDto a)
	{
		string text = $"{a.Amount} {a.ResourceType.ToLowerInvariant()}";
		if (!string.IsNullOrEmpty(a.ExtraResourceType))
		{
			text = text + " + 1 " + a.ExtraResourceType.ToLowerInvariant();
		}
		foreach (CardResourceDto item2 in a.ExtraResources ?? new List<CardResourceDto>())
		{
			text += $" + {item2.Amount} {item2.Symbol.ToLowerInvariant()}";
		}
		List<string> list = new List<string> { text };
		int? usesRemaining = a.UsesRemaining;
		if (usesRemaining.HasValue)
		{
			int valueOrDefault = usesRemaining.GetValueOrDefault();
			list.Add($"{valueOrDefault} left");
		}
		if (a.OverpayOnly)
		{
			list.Add("overpay only");
		}
		if (!string.IsNullOrEmpty(a.Restriction))
		{
			list.Add(a.Restriction);
		}
		if (!a.Available || a.IsExhausted)
		{
			List<string> list2 = list;
			string item;
			if (string.IsNullOrEmpty(a.UnavailableReason))
			{
				item = (a.IsExhausted ? "exhausted" : "not available");
			}
			else
			{
				item = a.UnavailableReason;
			}
			list2.Add(item);
		}
		if (list.Count != 1)
		{
			return text + ": " + string.Join(", ", list.Skip(1));
		}
		return text;
	}
}
