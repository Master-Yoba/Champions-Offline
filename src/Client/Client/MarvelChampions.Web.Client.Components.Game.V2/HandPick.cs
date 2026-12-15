using System;
using System.Collections.Generic;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public sealed class HandPick
{
	public string? Source { get; init; }

	public string Prompt { get; init; } = "";

	public string? Hint { get; init; }

	public string? Tally { get; init; }

	public (int Paid, int Of)? Meter { get; init; }

	public List<ResourceCount>? Spent { get; init; }

	public int SpentBonus { get; init; }

	public string? Needs { get; init; }

	public bool NeedsMet { get; init; }

	public string ConfirmLabel { get; init; } = "Confirm";

	public bool CanConfirm { get; init; } = true;

	public EventCallback OnConfirm { get; init; }

	public string? CancelLabel { get; set; }

	public EventCallback OnCancel { get; set; }

	public string? CancelTitle { get; set; }

	public Func<CardDto, bool> Picked { get; init; } = (CardDto _) => false;

	public Func<CardDto, string?> Why { get; init; } = (CardDto _) => (string?)null;

	public Func<CardDto, int?> Worth { get; init; } = (CardDto _) => (int?)null;

	public Func<CardDto, bool> Boosted { get; init; } = (CardDto _) => false;

	public EventCallback<CardDto> Toggle { get; init; }

	public EventCallback<CardDto> OnBlocked { get; init; }

	public Guid? Subject { get; init; }

	public List<SpendableSource> Pool { get; init; } = new List<SpendableSource>();

	public EventCallback<SpendableSource> TogglePool { get; init; }

	public bool CanPick(CardDto c)
	{
		return Why(c) == null;
	}

	public bool Live(CardDto c)
	{
		if (Subject != c.UniqueId)
		{
			if (!CanPick(c))
			{
				return Picked(c);
			}
			return true;
		}
		return false;
	}

	public string Label(CardDto c)
	{
		int? num = Worth(c);
		string text;
		if (num.HasValue)
		{
			int valueOrDefault = num.GetValueOrDefault();
			text = $", pays {valueOrDefault}";
		}
		else
		{
			text = "";
		}
		string text2 = text;
		if (Picked(c))
		{
			return c.Name + text2 + ", picked";
		}
		string text3 = Why(c);
		if (text3 != null)
		{
			return c.Name + text2 + ", " + text3;
		}
		return c.Name + text2;
	}
}
