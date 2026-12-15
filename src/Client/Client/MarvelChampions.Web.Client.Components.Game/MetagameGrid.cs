using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game;

public class MetagameGrid : ComponentBase
{
	private static readonly string[] Rows = new string[3] { "Energy", "Mental", "Physical" };

	[Parameter]
	public CardDto Card { get; set; }

	private bool IsBlackout => Card?.Name == "Blackout";

	private bool IsTicTacToe => Card?.Name == "Tic-Tac-Toe";

	private int Cols
	{
		get
		{
			if (!IsBlackout)
			{
				return 3;
			}
			return 2;
		}
	}

	private string ContainerStyle => "position:absolute; left:50%; bottom:4px; transform:translateX(-50%);background:rgba(0,0,0,0.78); border:1px solid rgba(255,255,255,0.25); border-radius:6px;padding:3px 4px; display:flex; flex-direction:column; gap:3px; pointer-events:none; z-index:6;";

	private string TokenStyle => "width:7px; height:7px; border-radius:50%; background:rgba(0,0,0,0.6); display:block;";

	private string ProgressLabel
	{
		get
		{
			if (IsBlackout)
			{
				int value = ((IEnumerable<string>)Rows).Sum((Func<string, int>)TokenCount);
				return $"{value}/6";
			}
			int num = Rows.Sum((string r) => Enumerable.Range(1, 3).Count((int c) => TokenCount($"{r}-{c}") > 0));
			if (num != 1)
			{
				return $"{num} dmg";
			}
			return "1 dmg";
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (!IsBlackout && !IsTicTacToe)
		{
			return;
		}
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "metagame-grid");
		__builder.AddAttribute(2, "style", ContainerStyle);
		string[] rows = Rows;
		foreach (string text in rows)
		{
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "style", "display:flex; gap:3px; justify-content:center;");
			for (int j = 1; j <= Cols; j++)
			{
				bool flag = SlotFilled(text, j);
				__builder.OpenElement(5, "div");
				__builder.AddAttribute(6, "title", text);
				__builder.AddAttribute(7, "style", CellStyle(text, flag));
				if (flag)
				{
					__builder.OpenElement(8, "span");
					__builder.AddAttribute(9, "style", TokenStyle);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.OpenElement(10, "div");
		__builder.AddAttribute(11, "style", "font-size:8px; line-height:1; text-align:center; color:#eee; margin-top:1px; letter-spacing:.5px;");
		__builder.AddContent(12, ProgressLabel);
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private int TokenCount(string type)
	{
		return (Card?.Tokens?.FirstOrDefault((TokenDto t) => t.Type == type)?.Count).GetValueOrDefault();
	}

	private bool SlotFilled(string row, int col)
	{
		if (IsBlackout)
		{
			return col <= TokenCount(row);
		}
		return TokenCount($"{row}-{col}") > 0;
	}

	private string ResourceColor(string row)
	{
		return row switch
		{
			"Energy" => "#f0c419",
			"Mental" => "#4a90d9",
			"Physical" => "#e74c3c",
			_ => "#888888",
		};
	}

	private string CellStyle(string row, bool filled)
	{
		string text = ResourceColor(row);
		string value = (filled ? text : "rgba(255,255,255,0.08)");
		return $"width:14px; height:14px; border-radius:3px; border:1px solid {text}; background:{value};" + "display:flex; align-items:center; justify-content:center; box-sizing:border-box;";
	}
}
