using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Library;

public class CardViewer : ComponentBase
{
	public sealed record ViewerCard(string Name, string Type, string Section, string? ImageUrl, int Quantity);

	private ElementReference _root;

	private int _side;

	private int _shownIndex = -1;

	private double? _touchX;

	[Parameter]
	public List<ViewerCard> Cards { get; set; } = new List<ViewerCard>();

	[Parameter]
	public int Index { get; set; } = -1;

	[Parameter]
	public EventCallback<int> IndexChanged { get; set; }

	private ViewerCard? Current
	{
		get
		{
			if (Index < 0 || Index >= Cards.Count)
			{
				return null;
			}
			return Cards[Index];
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		ViewerCard current = Current;
		if ((object)current == null)
		{
			return;
		}
		List<(char, string)> list = (IsIdentityFace(current) ? new List<(char, string)> { ('\0', current.ImageUrl ?? "") } : CardArtSides.Of(current.ImageUrl));
		int num = Math.Min(_side, list.Count - 1);
		string item = list[num].Item2;
		bool flag = CardShape.IsWide(current.Type);
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "clv");
		__builder.AddAttribute(2, "role", "dialog");
		__builder.AddAttribute(3, "aria-modal", "true");
		__builder.AddAttribute(4, "aria-label", current.Name);
		__builder.AddAttribute(5, "tabindex", "-1");
		__builder.AddAttribute(6, "onkeydown", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)OnKey));
		__builder.AddAttribute(7, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
		__builder.AddAttribute(8, "ontouchstart", EventCallback.Factory.Create((object)this, (Action<TouchEventArgs>)TouchStart));
		__builder.AddAttribute(9, "ontouchend", EventCallback.Factory.Create((object)this, (Func<TouchEventArgs, Task>)TouchEnd));
		__builder.AddElementReferenceCapture(10, (ElementReference __value) =>
		{
			_root = __value;
		});
		__builder.OpenElement(11, "div");
		__builder.AddAttribute(12, "class", "clv__stage");
		__builder.OpenElement(13, "button");
		__builder.AddAttribute(14, "type", "button");
		__builder.AddAttribute(15, "class", "clv__nav clv__nav--prev");
		__builder.AddAttribute(16, "aria-label", "Previous card");
		__builder.AddAttribute(17, "disabled", Index <= 0);
		__builder.AddAttribute(18, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Prev));
		__builder.AddEventStopPropagationAttribute(19, "onclick", value: true);
		__builder.OpenComponent<Glyph>(20);
		__builder.AddComponentParameter(21, "Name", "chevron-right");
		__builder.AddComponentParameter(22, "Size", RuntimeHelpers.TypeCheck(24));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(23, "\n\n            ");
		__builder.OpenElement(24, "figure");
		__builder.AddAttribute(25, "class", "clv__figure " + (flag ? "is-wide" : ""));
		__builder.AddEventStopPropagationAttribute(26, "onclick", value: true);
		if (!string.IsNullOrEmpty(item))
		{
			__builder.OpenElement(27, "img");
			__builder.AddAttribute(28, "class", "clv__img");
			__builder.AddAttribute(29, "src", item);
			__builder.AddAttribute(30, "alt", current.Name);
			__builder.AddAttribute(31, "onload", flag ? "mcUpright(this)" : null);
			__builder.SetKey(item);
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(32, "div");
			__builder.AddAttribute(33, "class", "clv__noart");
			__builder.AddContent(34, current.Name);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(35, "\n\n            ");
		__builder.OpenElement(36, "button");
		__builder.AddAttribute(37, "type", "button");
		__builder.AddAttribute(38, "class", "clv__nav clv__nav--next");
		__builder.AddAttribute(39, "aria-label", "Next card");
		__builder.AddAttribute(40, "disabled", Index >= Cards.Count - 1);
		__builder.AddAttribute(41, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Next));
		__builder.AddEventStopPropagationAttribute(42, "onclick", value: true);
		__builder.OpenComponent<Glyph>(43);
		__builder.AddComponentParameter(44, "Name", "chevron-right");
		__builder.AddComponentParameter(45, "Size", RuntimeHelpers.TypeCheck(24));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(46, "\n\n        ");
		__builder.OpenElement(47, "div");
		__builder.AddAttribute(48, "class", "clv__bar");
		__builder.AddEventStopPropagationAttribute(49, "onclick", value: true);
		__builder.OpenElement(50, "div");
		__builder.AddAttribute(51, "class", "clv__caption");
		__builder.OpenElement(52, "div");
		__builder.AddAttribute(53, "class", "clv__name");
		__builder.AddContent(54, current.Name);
		__builder.CloseElement();
		__builder.AddMarkupContent(55, "\n                ");
		__builder.OpenElement(56, "div");
		__builder.AddAttribute(57, "class", "clv__meta");
		__builder.AddContent(58, current.Section);
		if (!string.IsNullOrEmpty(current.Type) && current.Type != current.Section)
		{
			__builder.OpenElement(59, "span");
			__builder.AddMarkupContent(60, " · ");
			__builder.AddContent(61, TypeLabel(current.Type));
			__builder.CloseElement();
		}
		if (current.Quantity > 1)
		{
			__builder.OpenElement(62, "span");
			__builder.AddAttribute(63, "class", "clv__qty");
			__builder.AddContent(64, "×");
			__builder.AddContent(65, current.Quantity);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(66, "\n            ");
		__builder.OpenElement(67, "div");
		__builder.AddAttribute(68, "class", "clv__acts");
		if (list.Count > 1)
		{
			__builder.OpenElement(69, "div");
			__builder.AddAttribute(70, "class", "clv__sides");
			__builder.AddAttribute(71, "role", "group");
			__builder.AddAttribute(72, "aria-label", "Sides");
			for (int num2 = 0; num2 < list.Count; num2++)
			{
				int n = num2;
				__builder.OpenElement(73, "button");
				__builder.AddAttribute(74, "type", "button");
				__builder.AddAttribute(75, "class", "clv__side " + ((n == num) ? "is-on" : ""));
				__builder.AddAttribute(76, "aria-pressed", (n == num) ? "true" : "false");
				__builder.AddAttribute(77, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					_side = n;
				}));
				__builder.AddContent(78, CardArtSides.Label(list[n].Item1));
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.OpenElement(79, "span");
		__builder.AddAttribute(80, "class", "clv__pos t-num");
		__builder.AddContent(81, Index + 1);
		__builder.AddContent(82, " ");
		__builder.OpenElement(83, "span");
		__builder.AddAttribute(84, "class", "t-ink-3");
		__builder.AddContent(85, "/ ");
		__builder.AddContent(86, Cards.Count);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(87, "\n                ");
		__builder.OpenElement(88, "button");
		__builder.AddAttribute(89, "type", "button");
		__builder.AddAttribute(90, "class", "clv__close");
		__builder.AddAttribute(91, "aria-label", "Close");
		__builder.AddAttribute(92, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
		__builder.OpenComponent<Glyph>(93);
		__builder.AddComponentParameter(94, "Name", "close");
		__builder.AddComponentParameter(95, "Size", RuntimeHelpers.TypeCheck(20));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		int[] array = new int[2]
		{
			Index - 1,
			Index + 1
		};
		foreach (int num4 in array)
		{
			if (num4 >= 0 && num4 < Cards.Count && !string.IsNullOrEmpty(Cards[num4].ImageUrl))
			{
				__builder.OpenElement(96, "img");
				__builder.AddAttribute(97, "class", "clv__preload");
				__builder.AddAttribute(98, "src", Cards[num4].ImageUrl);
				__builder.AddAttribute(99, "alt");
				__builder.AddAttribute(100, "aria-hidden", "true");
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
	}

	protected override void OnParametersSet()
	{
		if (Index != _shownIndex)
		{
			_side = 0;
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if ((object)Current != null && _shownIndex == -1)
		{
			try
			{
				await _root.FocusAsync();
			}
			catch
			{
			}
		}
		_shownIndex = Index;
	}

	private Task Go(int index)
	{
		return IndexChanged.InvokeAsync(index);
	}

	private Task Prev()
	{
		if (Index <= 0)
		{
			return Task.CompletedTask;
		}
		return Go(Index - 1);
	}

	private Task Next()
	{
		if (Index >= Cards.Count - 1)
		{
			return Task.CompletedTask;
		}
		return Go(Index + 1);
	}

	private Task Close()
	{
		_shownIndex = -1;
		return Go(-1);
	}

	private async Task OnKey(KeyboardEventArgs e)
	{
		switch (e.Key)
		{
		case "ArrowLeft":
			await Prev();
			break;
		case "ArrowRight":
			await Next();
			break;
		case "Escape":
			await Close();
			break;
		case "f":
		case "F":
			if ((object)Current != null && !IsIdentityFace(Current))
			{
				int count = CardArtSides.Of(Current.ImageUrl).Count;
				if (count > 1)
				{
					_side = (_side + 1) % count;
				}
			}
			break;
		}
	}

	private void TouchStart(TouchEventArgs e)
	{
		_touchX = ((e.ChangedTouches.Length != 0) ? new double?(e.ChangedTouches[0].ClientX) : ((double?)null));
	}

	private async Task TouchEnd(TouchEventArgs e)
	{
		double? touchX = _touchX;
		if (!touchX.HasValue)
		{
			return;
		}
		double valueOrDefault = touchX.GetValueOrDefault();
		if (e.ChangedTouches.Length != 0)
		{
			double num = e.ChangedTouches[0].ClientX - valueOrDefault;
			_touchX = null;
			if (num > 50.0)
			{
				await Prev();
			}
			else if (num < -50.0)
			{
				await Next();
			}
		}
	}

	private static bool IsIdentityFace(ViewerCard card)
	{
		string type = card.Type;
		if (type == "Hero" || type == "Alter-Ego")
		{
			return true;
		}
		return false;
	}

	private static string TypeLabel(string type)
	{
		if (type != null)
		{
			int length = type.Length;
			if (length <= 9)
			{
				if (length != 4)
				{
					if (length == 9 && type == "Alter-Ego")
					{
						return "Alter-ego";
					}
				}
				else
				{
					char c = type[0];
					if (c != 'M')
					{
						if (c == 'S' && type == "Side")
						{
							goto IL_00d6;
						}
					}
					else if (type == "Main")
					{
						goto IL_00ce;
					}
				}
			}
			else if (length != 10)
			{
				if (length != 16)
				{
					if (length == 18 && type == "Player Side Scheme")
					{
						goto IL_00de;
					}
				}
				else if (type == "PlayerSideScheme")
				{
					goto IL_00de;
				}
			}
			else
			{
				char c = type[0];
				if (c != 'M')
				{
					if (c == 'S' && type == "SideScheme")
					{
						goto IL_00d6;
					}
				}
				else if (type == "MainScheme")
				{
					goto IL_00ce;
				}
			}
		}
		return type;
		IL_00d6:
		return "Side scheme";
		IL_00ce:
		return "Main scheme";
		IL_00de:
		return "Player side scheme";
	}
}
