using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public sealed class BoardDeltas
{
	public sealed record Delta(int Amount, string Kind, int Seq, DateTime At);

	private static readonly TimeSpan Life = TimeSpan.FromSeconds(2.5);

	private readonly Dictionary<string, Delta> _byId = new Dictionary<string, Delta>();

	private int _seq;

	public bool Hold { get; set; }

	public Delta? For(string? id)
	{
		if (id == null || !_byId.TryGetValue(id, out Delta value))
		{
			return null;
		}
		if (!Hold && !(DateTime.UtcNow - value.At <= Life))
		{
			return null;
		}
		return value;
	}

	public void Set(string id, int amount, string kind)
	{
		if (amount != 0)
		{
			_byId[id] = new Delta(amount, kind, ++_seq, DateTime.UtcNow);
		}
	}

	public void Prune()
	{
		if (Hold)
		{
			return;
		}
		DateTime now = DateTime.UtcNow;
		foreach (string item in (from kv in _byId
			where now - kv.Value.At > Life
			select kv.Key).ToList())
		{
			_byId.Remove(item);
		}
	}
}
