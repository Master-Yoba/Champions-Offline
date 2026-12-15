using System;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class Peek : ComponentBase, IDisposable
{
	private ElementReference _pinned;

	private bool _wasPinned;

	[Parameter]
	[EditorRequired]
	public CardPeek State { get; set; } = new CardPeek();

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (!State.Visible)
		{
			return;
		}
		if (State.Pinned)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "peek peek--pinned");
			__builder.AddAttribute(2, "role", "dialog");
			__builder.AddAttribute(3, "aria-label", State.Name ?? "Card");
			__builder.AddAttribute(4, "tabindex", "-1");
			__builder.AddAttribute(5, "onkeydown", EventCallback.Factory.Create((object)this, (Action<KeyboardEventArgs>)OnKey));
			__builder.AddEventStopPropagationAttribute(6, "onkeydown", value: true);
			__builder.AddAttribute(7, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				State.Unpin();
			}));
			__builder.AddElementReferenceCapture(8, (ElementReference __value) =>
			{
				_pinned = __value;
			});
			__builder.OpenElement(9, "figure");
			__builder.AddAttribute(10, "class", "peek__card " + (State.Wide ? "peek__card--wide" : ""));
			__builder.OpenElement(11, "img");
			__builder.AddAttribute(12, "src", State.Art);
			__builder.AddAttribute(13, "alt", State.Name);
			__builder.AddAttribute(14, "onload", State.Wide ? "mcUpright(this)" : null);
			__builder.CloseElement();
			__builder.CloseElement();
			if (State.CanFlip)
			{
				__builder.OpenElement(15, "div");
				__builder.AddAttribute(16, "class", "peek__sides");
				__builder.AddEventStopPropagationAttribute(17, "onclick", value: true);
				foreach (char side2 in State.Sides)
				{
					char side = side2;
					__builder.OpenElement(18, "button");
					__builder.AddAttribute(19, "type", "button");
					__builder.AddAttribute(20, "class", "peek__side " + ((State.Showing == side) ? "is-on" : ""));
					__builder.AddAttribute(21, "aria-pressed", State.Showing == side);
					__builder.AddAttribute(22, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						State.ShowSide(side);
					}));
					__builder.AddContent(23, State.FaceName(side) ?? char.ToUpperInvariant(side).ToString());
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.AddMarkupContent(24, "<span class=\"peek__dismiss t-label\">Tap anywhere to close</span>");
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(25, "div");
			__builder.AddAttribute(26, "class", "peek peek--hover " + (State.UseRightSlot ? "peek--left" : "") + " " + (State.Wide ? "peek--wide" : ""));
			__builder.AddAttribute(27, "aria-hidden", "true");
			__builder.OpenElement(28, "figure");
			__builder.AddAttribute(29, "class", "peek__card m-peek " + (State.Wide ? "peek__card--wide" : ""));
			__builder.OpenElement(30, "img");
			__builder.AddAttribute(31, "src", State.Art);
			__builder.AddAttribute(32, "alt");
			__builder.AddAttribute(33, "onload", State.Wide ? "mcUpright(this)" : null);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
	}

	protected override void OnInitialized()
	{
		State.Changed += OnChanged;
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		bool pinned = State.Visible && State.Pinned;
		if (pinned && !_wasPinned)
		{
			try
			{
				await _pinned.FocusAsync(preventScroll: true);
			}
			catch
			{
			}
		}
		_wasPinned = pinned;
	}

	private void OnKey(KeyboardEventArgs e)
	{
		if (e.Key == "Escape")
		{
			State.Unpin();
		}
	}

	private void OnChanged()
	{
		InvokeAsync((Action)StateHasChanged);
	}

	private static string Px(double v)
	{
		return v.ToString("0.#", CultureInfo.InvariantCulture) + "px";
	}

	public void Dispose()
	{
		State.Changed -= OnChanged;
	}
}
