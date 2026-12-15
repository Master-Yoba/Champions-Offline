using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class Card : ComponentBase
{
	private ElementReference _obj;

	[Parameter]
	public string? Art { get; set; }

	[Parameter]
	public string? Name { get; set; }

	[Parameter]
	public string Size { get; set; } = "board";

	[Parameter]
	public bool Wide { get; set; }

	[Parameter]
	public bool ShowName { get; set; }

	[Parameter]
	public string? NameNote { get; set; }

	[Parameter]
	public bool Exhausted { get; set; }

	[Parameter]
	public bool Dimmed { get; set; }

	[Parameter]
	public bool Targetable { get; set; }

	[Parameter]
	public bool Targeted { get; set; }

	[Parameter]
	public bool Actionable { get; set; }

	[Parameter]
	public bool Confused { get; set; }

	[Parameter]
	public bool Stunned { get; set; }

	[Parameter]
	public bool Tough { get; set; }

	[Parameter]
	public bool Grabbable { get; set; }

	[Parameter]
	public string? AriaLabel { get; set; }

	[Parameter]
	public RenderFragment? Markers { get; set; }

	[Parameter]
	public RenderFragment? Badge { get; set; }

	[Parameter]
	public RenderFragment? Foot { get; set; }

	[Parameter]
	public EventCallback OnClick { get; set; }

	[Parameter]
	public EventCallback<bool> OnHover { get; set; }

	[Parameter]
	public bool TapToZoom { get; set; }

	[Parameter]
	public string? Class { get; set; }

	[Parameter]
	public bool NoFlip { get; set; }

	[Parameter]
	public string? FlipArt { get; set; }

	[Parameter]
	public bool ThirdSide { get; set; }

	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	[Parameter]
	public bool Menu { get; set; }

	[Parameter]
	public Action<CardMenuRequest>? MenuFill { get; set; }

	[CascadingParameter]
	public CardMenuHost? MenuHost { get; set; }

	private bool MenuOn
	{
		get
		{
			if (Menu && MenuHost != null)
			{
				return !string.IsNullOrEmpty(Art);
			}
			return false;
		}
	}

	private bool Interactive => OnClick.HasDelegate;

	private bool Peekable
	{
		get
		{
			if (Peek != null)
			{
				return !string.IsNullOrEmpty(Art);
			}
			return false;
		}
	}

	private bool Zoomable
	{
		get
		{
			if (!Interactive)
			{
				return Peekable;
			}
			return false;
		}
	}

	private bool IsWide
	{
		get
		{
			if (!Wide)
			{
				return Size == "wide";
			}
			return true;
		}
	}

	private string Label => AriaLabel ?? Name ?? "Card";

	private string InspectHint
	{
		get
		{
			if (!Zoomable)
			{
				if (!MenuOn)
				{
					if (!Peekable)
					{
						return "";
					}
					if (!Peek.CanFlip)
					{
						return "Hover or hold to see it big";
					}
					return "Hover or hold to see it big; right-click for its other side";
				}
				return "Hover or hold to see it big; right-click for its menu";
			}
			return "Tap to see it big";
		}
	}

	private string StateCss => string.Join(' ', new string[9]
	{
		Grabbable ? "card-obj--grabbable" : "",
		Exhausted ? "card-obj--exhausted" : "",
		Dimmed ? "card-obj--dim" : "",
		Targetable ? "card-obj--targetable" : "",
		Targeted ? "card-obj--target" : "",
		(Actionable && !Targetable) ? "card-obj--actionable" : "",
		Confused ? "card-obj--confused" : "",
		Stunned ? "card-obj--stunned" : "",
		Tough ? "card-obj--tough" : ""
	}.Where((string s) => !string.IsNullOrEmpty(s)));

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "card card--" + Size + " " + (Wide ? "card--wide" : "") + " " + Class);
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "card-obj card__art " + StateCss + " " + (Zoomable ? "card__art--zoom" : ""));
		__builder.AddAttribute(4, "role", (Interactive || Zoomable) ? "button" : "img");
		__builder.AddAttribute(5, "tabindex", "-1");
		__builder.AddAttribute(6, "aria-label", Label);
		__builder.AddAttribute(7, "title", InspectHint);
		__builder.AddAttribute(8, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Clicked));
		__builder.AddAttribute(9, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Enter));
		__builder.AddAttribute(10, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Leave));
		__builder.AddAttribute(11, "onpointerdown", EventCallback.Factory.Create((object)this, (Func<PointerEventArgs, Task>)PressStart));
		__builder.AddAttribute(12, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>((object)this, (Action)PressEnd));
		__builder.AddAttribute(13, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>((object)this, (Action)PressEnd));
		__builder.AddAttribute(14, "oncontextmenu", EventCallback.Factory.Create((object)this, (Func<MouseEventArgs, Task>)Context));
		__builder.AddEventPreventDefaultAttribute(15, "oncontextmenu", Peekable || MenuOn);
		__builder.AddElementReferenceCapture(16, (ElementReference __value) =>
		{
			_obj = __value;
		});
		if (!string.IsNullOrEmpty(Art))
		{
			__builder.OpenElement(17, "img");
			__builder.AddAttribute(18, "class", "card__img");
			__builder.AddAttribute(19, "src", Art);
			__builder.AddAttribute(20, "alt");
			__builder.AddAttribute(21, "loading", "lazy");
			__builder.AddAttribute(22, "onload", Wide ? "mcUpright(this)" : null);
			__builder.CloseElement();
		}
		if (Markers != null)
		{
			__builder.OpenElement(23, "span");
			__builder.AddAttribute(24, "class", "card__markers");
			__builder.AddContent(25, Markers);
			__builder.CloseElement();
		}
		if (Badge != null)
		{
			__builder.OpenElement(26, "span");
			__builder.AddAttribute(27, "class", "card__badge");
			__builder.AddContent(28, Badge);
			__builder.CloseElement();
		}
		__builder.AddContent(29, Foot);
		if (ShowName && !string.IsNullOrEmpty(Name))
		{
			__builder.OpenElement(30, "span");
			__builder.AddAttribute(31, "class", "card__name");
			__builder.AddAttribute(32, "translate", "no");
			__builder.AddContent(33, Name);
			if (!string.IsNullOrEmpty(NameNote))
			{
				__builder.OpenElement(34, "span");
				__builder.AddAttribute(35, "class", "card__name-note");
				__builder.AddContent(36, NameNote);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private async Task Context(MouseEventArgs e)
	{
		if (MenuOn)
		{
			CardMenuRequest cardMenuRequest = new CardMenuRequest
			{
				Art = Art,
				Name = Name,
				Wide = IsWide,
				NoFlip = NoFlip,
				FlipArt = FlipArt,
				ThirdSide = ThirdSide,
				X = e.ClientX,
				Y = e.ClientY
			};
			MenuFill?.Invoke(cardMenuRequest);
			Peek?.Clear();
			if (await MenuHost.TryOpen(JS, cardMenuRequest))
			{
				return;
			}
		}
		ShowOtherSide();
	}

	private Task Clicked()
	{
		if (Interactive)
		{
			return OnClick.InvokeAsync();
		}
		if (Zoomable)
		{
			Peek.SetFace(Art, NoFlip, FlipArt, ThirdSide);
			Peek.Pin(Art, Name, IsWide);
		}
		return Task.CompletedTask;
	}

	private async Task Enter()
	{
		if (OnHover.HasDelegate)
		{
			await OnHover.InvokeAsync(arg: true);
		}
		if (Peekable)
		{
			Peek.SetFace(Art, NoFlip, FlipArt, ThirdSide);
			await Peek.HoverElement(JS, _obj, Art, Name, IsWide);
		}
	}

	private void ShowOtherSide()
	{
		if (Peekable)
		{
			Peek.SetFace(Art, NoFlip, FlipArt, ThirdSide);
			if (Peek.CanFlip)
			{
				Peek.Pin(Art, Name, IsWide);
				Peek.Flip();
			}
		}
	}

	private async Task Leave()
	{
		Peek?.Clear();
		if (OnHover.HasDelegate)
		{
			await OnHover.InvokeAsync(arg: false);
		}
	}

	private Task PressStart(PointerEventArgs e)
	{
		if (!Peekable)
		{
			return Task.CompletedTask;
		}
		Peek.SetFace(Art, NoFlip, FlipArt, ThirdSide);
		return Peek.BeginPress(Art, Name, IsWide, e.PointerType);
	}

	private void PressEnd()
	{
		Peek?.EndPress();
	}
}
