using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public sealed class BoardTargeting
{
	public static readonly BoardTargeting None = new BoardTargeting();

	private readonly Dictionary<string, string> _answers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private List<string> _order = new List<string>();

	public string? Prompt { get; init; }

	public string? Hint { get; init; }

	public string? Chosen { get; init; }

	public Func<string, Task>? OnPick { get; init; }

	public bool CanCancel { get; init; } = true;

	public int Amount { get; init; }

	public string? Effect { get; init; }

	public int AssaultAmount { get; init; }

	public bool Active => _answers.Count > 0;

	public IReadOnlyList<string> Order => _order;

	public int? Resulting(int? current)
	{
		if (Amount > 0 && current.HasValue)
		{
			return Math.Max(0, current.Value - Amount);
		}
		return null;
	}

	public int? Resulting(int? current, bool tough)
	{
		if (!tough || !(Effect == "damage"))
		{
			return Resulting(current);
		}
		if (Amount > 0)
		{
			return current;
		}
		return null;
	}

	public int? ResultingThreat(int? current, bool assault, bool siege = false)
	{
		if (!siege)
		{
			if (!assault || AssaultAmount <= 0 || !current.HasValue)
			{
				return Resulting(current);
			}
			return Math.Max(0, current.Value - AssaultAmount);
		}
		return null;
	}

	public bool AbsorbedByTough(bool tough)
	{
		if (tough && Effect == "damage")
		{
			return Amount > 0;
		}
		return false;
	}

	public static BoardTargeting FromIds(IEnumerable<string> ids, string? prompt = null, string? hint = null, Func<string, Task>? onPick = null, bool canCancel = true, int amount = 0, string? effect = null, int assaultAmount = 0)
	{
		List<string> list = ids.Where((string i) => !string.IsNullOrEmpty(i)).Distinct().ToList();
		BoardTargeting boardTargeting = new BoardTargeting
		{
			Prompt = prompt,
			Hint = hint,
			OnPick = onPick,
			CanCancel = canCancel,
			Amount = amount,
			Effect = effect,
			AssaultAmount = assaultAmount
		};
		foreach (string item in list)
		{
			boardTargeting._answers[item] = item;
		}
		boardTargeting._order = list;
		return boardTargeting;
	}

	public static BoardTargeting FromMap(IEnumerable<(string BoardId, string Answer)> pairs, string? prompt = null, string? hint = null, Func<string, Task>? onPick = null, bool canCancel = true)
	{
		BoardTargeting boardTargeting = new BoardTargeting
		{
			Prompt = prompt,
			Hint = hint,
			OnPick = onPick,
			CanCancel = canCancel
		};
		List<string> list = new List<string>();
		foreach (var (text, text2) in pairs)
		{
			if (!string.IsNullOrEmpty(text) && !boardTargeting._answers.ContainsKey(text))
			{
				boardTargeting._answers[text] = text2;
				if (!list.Contains(text2))
				{
					list.Add(text2);
				}
			}
		}
		boardTargeting._order = list;
		return boardTargeting;
	}

	public bool IsTargetable(params string?[] candidates)
	{
		if (Active)
		{
			return candidates.Any((string c) => c != null && _answers.ContainsKey(c));
		}
		return false;
	}

	public bool IsChosen(params string?[] candidates)
	{
		if (Chosen != null)
		{
			return candidates.Any((string c) => c != null && _answers.TryGetValue(c, out string value) && value == Chosen);
		}
		return false;
	}

	public string? Resolve(params string?[] candidates)
	{
		foreach (string text in candidates)
		{
			if (text != null && _answers.TryGetValue(text, out string value))
			{
				return value;
			}
		}
		return null;
	}

	public Task Pick(params string?[] candidates)
	{
		string text = Resolve(candidates);
		if (text == null || OnPick == null)
		{
			return Task.CompletedTask;
		}
		return OnPick(text);
	}
}
