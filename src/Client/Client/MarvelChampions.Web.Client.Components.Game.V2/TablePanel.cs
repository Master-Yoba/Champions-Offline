using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class TablePanel : ComponentBase
{
	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	[Parameter]
	public string Eyebrow { get; set; } = "";

	[Parameter]
	public string Title { get; set; } = "";

	[Parameter]
	public string? WhoArt { get; set; }

	[Parameter]
	public bool WhoWide { get; set; }

	[Parameter]
	public string? Sum { get; set; }

	[Parameter]
	public string? SumLabel { get; set; }

	[Parameter]
	public List<PanelCard> Cards { get; set; } = new List<PanelCard>();

	[Parameter]
	public List<string> Lines { get; set; } = new List<string>();

	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	[Parameter]
	public List<string>? Trail { get; set; }

	[Parameter]
	public int TrailAt { get; set; }

	[Parameter]
	public bool Playing { get; set; }

	[Parameter]
	public EventCallback OnSkip { get; set; }

	[Parameter]
	public bool Strip { get; set; }

	[Parameter]
	public string? Class { get; set; }

	[Parameter]
	public RenderFragment? SeeBoard { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Strip)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "tpanel tpanel--strip " + Class);
			__builder.AddAttribute(2, "role", "region");
			__builder.AddAttribute(3, "aria-label", string.IsNullOrEmpty(Title) ? Eyebrow : Title);
			if (!string.IsNullOrEmpty(WhoArt))
			{
				__builder.OpenElement(4, "span");
				__builder.AddAttribute(5, "class", "tpanel__who " + (WhoWide ? "is-wide" : ""));
				__builder.AddAttribute(6, "style", "background-image:url('" + WhoArt + "')");
				__builder.CloseElement();
			}
			__builder.OpenElement(7, "div");
			__builder.AddAttribute(8, "class", "tpanel__titles");
			if (!string.IsNullOrEmpty(Eyebrow))
			{
				__builder.OpenElement(9, "span");
				__builder.AddAttribute(10, "class", "tpanel__eyebrow");
				__builder.AddContent(11, Eyebrow);
				__builder.CloseElement();
			}
			if (!string.IsNullOrEmpty(Title))
			{
				__builder.OpenElement(12, "span");
				__builder.AddAttribute(13, "class", "tpanel__title");
				__builder.AddContent(14, Title);
				__builder.CloseElement();
			}
			foreach (string line in Lines)
			{
				__builder.OpenElement(15, "span");
				__builder.AddAttribute(16, "class", "tpanel__detail");
				__builder.AddContent(17, line);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (ChildContent != null)
			{
				__builder.OpenElement(18, "div");
				__builder.AddAttribute(19, "class", "tpanel__acts");
				__builder.AddContent(20, ChildContent);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			return;
		}
		__builder.OpenElement(21, "div");
		__builder.AddAttribute(22, "class", "tpanel " + (Playing ? "is-playing" : "") + " " + Class);
		__builder.AddAttribute(23, "role", "region");
		__builder.AddAttribute(24, "aria-label", string.IsNullOrEmpty(Title) ? Eyebrow : Title);
		__builder.AddAttribute(25, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ClickPanel));
		__builder.OpenElement(26, "div");
		__builder.AddAttribute(27, "class", "tpanel__head");
		if (!string.IsNullOrEmpty(WhoArt))
		{
			__builder.OpenElement(28, "span");
			__builder.AddAttribute(29, "class", "tpanel__who " + (WhoWide ? "is-wide" : ""));
			__builder.AddAttribute(30, "style", "background-image:url('" + WhoArt + "')");
			__builder.CloseElement();
		}
		__builder.OpenElement(31, "div");
		__builder.AddAttribute(32, "class", "tpanel__titles");
		if (!string.IsNullOrEmpty(Eyebrow))
		{
			__builder.OpenElement(33, "span");
			__builder.AddAttribute(34, "class", "tpanel__eyebrow");
			__builder.AddContent(35, Eyebrow);
			__builder.CloseElement();
		}
		if (!string.IsNullOrEmpty(Title))
		{
			__builder.OpenElement(36, "span");
			__builder.AddAttribute(37, "class", "tpanel__title");
			__builder.AddContent(38, Title);
			__builder.CloseElement();
		}
		if (Cards.Any((PanelCard panelCard) => panelCard.FaceUp && !string.IsNullOrEmpty(panelCard.Art)))
		{
			__builder.AddMarkupContent(39, "<span class=\"tpanel__hint\">Tap a card to read it</span>");
		}
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(Sum))
		{
			__builder.OpenElement(40, "span");
			__builder.AddAttribute(41, "class", "tpanel__sum");
			__builder.AddContent(42, Sum);
			__builder.OpenElement(43, "small");
			__builder.AddContent(44, SumLabel);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (Cards.Count > 0)
		{
			__builder.OpenElement(45, "div");
			__builder.AddAttribute(46, "class", "tpanel__cards");
			__builder.AddAttribute(47, "style", "--n:" + Cards.Count);
			foreach (PanelCard c in Cards)
			{
				__builder.OpenElement(48, "div");
				__builder.AddAttribute(49, "class", "tslot " + (c.Wide ? "is-wide" : "") + " " + (c.Now ? "is-now" : ""));
				__builder.SetKey(c.Key);
				if (!string.IsNullOrEmpty(c.Tag))
				{
					__builder.OpenElement(50, "span");
					__builder.AddAttribute(51, "class", "tslot__tag");
					__builder.AddContent(52, c.Tag);
					__builder.CloseElement();
				}
				__builder.OpenElement(53, "div");
				__builder.AddAttribute(54, "class", "tcard " + (c.FaceUp ? "is-up" : ""));
				__builder.OpenElement(55, "div");
				__builder.AddAttribute(56, "class", "tcard__inner");
				__builder.AddMarkupContent(57, "<div class=\"tcard__back card-back card-back--encounter\"></div>");
				if (c.FaceUp && !string.IsNullOrEmpty(c.Art))
				{
					__builder.OpenElement(58, "img");
					__builder.AddAttribute(59, "class", "tcard__face");
					__builder.AddAttribute(60, "src", c.Art);
					__builder.AddAttribute(61, "alt", c.Name);
					__builder.AddAttribute(62, "onload", c.Wide ? "mcUpright(this)" : null);
					__builder.AddAttribute(63, "data-peek");
					__builder.AddAttribute(64, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => Peek?.HoverAt(JS, e.ClientX, e.ClientY, c.Art, c.Name, c.Wide)));
					__builder.AddAttribute(65, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						Peek?.Clear();
					}));
					__builder.AddAttribute(66, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						Peek?.Pin(c.Art, c.Name, c.Wide);
					}));
					__builder.AddEventStopPropagationAttribute(67, "onclick", value: true);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				if (c.FaceUp)
				{
					int? icons = c.Icons;
					if (icons.HasValue)
					{
						int valueOrDefault = icons.GetValueOrDefault();
						__builder.OpenElement(68, "div");
						__builder.AddAttribute(69, "class", "tslot__icons");
						__builder.AddAttribute(70, "aria-label", $"{valueOrDefault} boost icon{((valueOrDefault == 1) ? "" : "s")}");
						if (valueOrDefault == 0)
						{
							__builder.AddMarkupContent(71, "<span class=\"tslot__noicon\">No boost icons</span>");
						}
						for (int num = 0; num < valueOrDefault; num++)
						{
							__builder.OpenElement(72, "i");
							__builder.AddAttribute(73, "class", (num < c.Lit) ? "is-lit" : "");
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
				}
				if (c.FaceUp && c.Ability != null)
				{
					__builder.OpenElement(74, "div");
					__builder.AddAttribute(75, "class", "tslot__ability " + ((c.AbilityState == "") ? "" : ("is-" + c.AbilityState)));
					if (string.IsNullOrEmpty(c.Ability))
					{
						__builder.AddMarkupContent(76, "<b>Boost ability</b>");
					}
					else
					{
						__builder.AddMarkupContent(77, "<b>Boost:</b>");
						__builder.AddContent(78, " " + c.Ability);
					}
					__builder.CloseElement();
				}
				if (!string.IsNullOrEmpty(c.Note))
				{
					__builder.OpenElement(79, "span");
					__builder.AddAttribute(80, "class", "tslot__note");
					__builder.AddContent(81, c.Note);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (Lines.Count > 0)
		{
			__builder.OpenElement(82, "div");
			__builder.AddAttribute(83, "class", "tpanel__lines");
			foreach (var (textContent, num2) in Lines.Select((string l, int i) => (l: l, i: i)))
			{
				__builder.OpenElement(84, "span");
				__builder.AddAttribute(85, "class", (num2 == 0) ? "tpanel__line" : "tpanel__detail");
				__builder.AddContent(86, textContent);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (Playing)
		{
			__builder.AddMarkupContent(87, "<div class=\"tpanel__skip\">Tap to skip</div>");
		}
		else if (ChildContent != null)
		{
			__builder.OpenElement(88, "div");
			__builder.AddAttribute(89, "class", "tpanel__ask");
			__builder.AddContent(90, ChildContent);
			__builder.CloseElement();
		}
		List<string> trail = Trail;
		if (trail != null && trail.Count > 0)
		{
			__builder.OpenElement(91, "div");
			__builder.AddAttribute(92, "class", "tpanel__trail");
			for (int num3 = 0; num3 < Trail.Count; num3++)
			{
				__builder.OpenElement(93, "span");
				RenderTreeBuilder renderTreeBuilder = __builder;
				string value;
				if (num3 < TrailAt)
				{
					value = "is-done";
				}
				else
				{
					value = ((num3 == TrailAt) ? "is-now" : "");
				}
				renderTreeBuilder.AddAttribute(94, "class", value);
				__builder.AddContent(95, Trail[num3]);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (SeeBoard != null)
		{
			__builder.OpenElement(96, "div");
			__builder.AddAttribute(97, "class", "tpanel__peek peek-hold");
			__builder.AddContent(98, SeeBoard);
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}

	private Task ClickPanel()
	{
		if (!Playing)
		{
			return Task.CompletedTask;
		}
		return OnSkip.InvokeAsync();
	}
}
