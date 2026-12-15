using System;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Wall;

public class WallTile : ComponentBase
{
	private int _side;

	[Parameter]
	[EditorRequired]
	public AltArtSquareDto Square { get; set; } = new AltArtSquareDto();

	[Parameter]
	public bool CanToggle { get; set; }

	[Parameter]
	public EventCallback<bool> OnToggle { get; set; }

	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	private bool CanFlip
	{
		get
		{
			if (Square.Unlocked)
			{
				return Square.AltArtSides.Count > 1;
			}
			return false;
		}
	}

	private string? Art
	{
		get
		{
			if (!CanFlip)
			{
				if (!Square.Unlocked || string.IsNullOrEmpty(Square.AltArtUrl))
				{
					return Square.BaseArtUrl;
				}
				return Square.AltArtUrl;
			}
			return Square.AltArtSides[_side % Square.AltArtSides.Count];
		}
	}

	private string? Peekable
	{
		get
		{
			if (!Square.Hidden || Square.Unlocked)
			{
				return Art;
			}
			return null;
		}
	}

	private string Title
	{
		get
		{
			string text;
			if (!Square.Hidden || Square.Unlocked)
			{
				text = Square.Why;
				if (text == null)
				{
					text = Square.Condition;
					if (text == null)
					{
						return "";
					}
				}
			}
			else
			{
				text = "Hidden";
			}
			return text;
		}
	}

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "wtile " + (Square.Unlocked ? "is-earned" : "is-locked"));
		__builder.AddAttribute(2, "title", Title);
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "wtile__art");
		__builder.AddAttribute(5, "data-peek");
		__builder.AddAttribute(6, "oncontextmenu", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)Flip));
		__builder.AddEventPreventDefaultAttribute(7, "oncontextmenu", CanFlip);
		__builder.AddAttribute(8, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => Peek?.HoverAt(JS, e.ClientX, e.ClientY, Peekable, Square.Name, wide: false)));
		__builder.AddAttribute(9, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Peek?.Clear();
		}));
		__builder.AddAttribute(10, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => Peek?.BeginPress(Peekable, Square.Name, wide: false, e.PointerType)));
		__builder.AddAttribute(11, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
		{
			Peek?.EndPress();
		}));
		__builder.AddAttribute(12, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
		{
			Peek?.EndPress();
		}));
		if (Square.Hidden && !Square.Unlocked)
		{
			__builder.AddMarkupContent(13, "<div class=\"wtile__secret\">?</div>");
		}
		else if (!string.IsNullOrEmpty(Art))
		{
			__builder.OpenElement(14, "img");
			__builder.AddAttribute(15, "src", Art);
			__builder.AddAttribute(16, "alt");
			__builder.AddAttribute(17, "loading", "lazy");
			__builder.CloseElement();
		}
		else
		{
			__builder.AddMarkupContent(18, "<div class=\"wtile__secret\">·</div>");
		}
		if (Square.Unlocked && string.IsNullOrEmpty(Square.AltArtUrl))
		{
			__builder.AddMarkupContent(19, "<span class=\"wtile__soon t-tiny\">art coming</span>");
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(20, "\n    ");
		__builder.OpenElement(21, "div");
		__builder.AddAttribute(22, "class", "wtile__body");
		__builder.OpenElement(23, "div");
		__builder.AddAttribute(24, "class", "wtile__name");
		__builder.AddContent(25, Square.Name);
		__builder.CloseElement();
		__builder.AddMarkupContent(26, "\n        ");
		__builder.OpenElement(27, "div");
		__builder.AddAttribute(28, "class", "wtile__cond t-small");
		__builder.AddContent(29, Square.Condition ?? "A hidden condition. Earn it to read it.");
		__builder.CloseElement();
		__builder.AddMarkupContent(30, "\n        ");
		__builder.OpenElement(31, "div");
		__builder.AddAttribute(32, "class", "wtile__meta");
		__builder.OpenElement(33, "span");
		__builder.AddAttribute(34, "class", "t-tiny t-ink-3");
		__builder.AddAttribute(35, "title", "Share of players holding this square");
		__builder.AddContent(36, Square.RarityPercent.ToString("0.#"));
		__builder.AddContent(37, "%");
		__builder.CloseElement();
		if (CanFlip)
		{
			__builder.OpenElement(38, "button");
			__builder.AddAttribute(39, "type", "button");
			__builder.AddAttribute(40, "class", "wtile__flip t-tiny");
			__builder.AddAttribute(41, "title", "Show the other side (or right-click the art)");
			__builder.AddAttribute(42, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)Flip));
			__builder.AddContent(43, "Flip");
			__builder.CloseElement();
		}
		if (Square.Unlocked && CanToggle)
		{
			__builder.OpenElement(44, "label");
			__builder.AddAttribute(45, "class", "wtile__switch t-tiny");
			__builder.AddAttribute(46, "title", "Show the alternate art on your cards");
			__builder.OpenElement(47, "input");
			__builder.AddAttribute(48, "type", "checkbox");
			__builder.AddAttribute(49, "checked", Square.Enabled);
			__builder.AddAttribute(50, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) => OnToggle.InvokeAsync((bool)e.Value)));
			__builder.CloseElement();
			__builder.AddMarkupContent(51, "\n                    ");
			__builder.OpenElement(52, "span");
			__builder.AddContent(53, Square.Enabled ? "On" : "Off");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private void Flip()
	{
		if (CanFlip)
		{
			_side = (_side + 1) % Square.AltArtSides.Count;
		}
	}
}
