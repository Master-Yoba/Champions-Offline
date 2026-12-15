using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.UI;

public class NameplateGrid : ComponentBase
{
	private NameplateSubjectDto? _selected;

	private ElementReference _detail;

	private bool _scroll;

	[Parameter]
	public string Heading { get; set; } = "";

	[Parameter]
	public List<NameplateSubjectDto> Items { get; set; } = new List<NameplateSubjectDto>();

	[Parameter]
	public bool HideHeading { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Items.Count <= 0)
		{
			return;
		}
		int num = Items.Count((NameplateSubjectDto nameplateSubjectDto) => nameplateSubjectDto.Tier > 0);
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "npgrid");
		if (!HideHeading)
		{
			__builder.OpenElement(2, "h2");
			__builder.AddAttribute(3, "class", "npgrid__head");
			__builder.OpenElement(4, "span");
			__builder.AddContent(5, Heading);
			__builder.CloseElement();
			__builder.AddMarkupContent(6, "\n                ");
			__builder.OpenElement(7, "span");
			__builder.AddAttribute(8, "class", "npgrid__count");
			__builder.AddContent(9, num);
			__builder.AddContent(10, " of ");
			__builder.AddContent(11, Items.Count);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(12, "div");
		__builder.AddAttribute(13, "class", "npgrid__tiles");
		foreach (NameplateSubjectDto item in Items)
		{
			NameplateSubjectDto i = item;
			bool flag = _selected == i;
			__builder.OpenElement(14, "button");
			__builder.AddAttribute(15, "type", "button");
			__builder.AddAttribute(16, "class", "npgrid__tile " + ((i.Tier > 0) ? ("np-tier--" + NameplateTiers.Css(i.Tier) + " is-earned") : "") + " " + (flag ? "is-selected" : ""));
			__builder.AddAttribute(17, "aria-expanded", flag);
			__builder.AddAttribute(18, "title", (i.Tier > 0) ? (NameplateTiers.Name(i.Tier) + ": " + i.Title) : i.Name);
			__builder.AddAttribute(19, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				Toggle(i);
			}));
			__builder.OpenElement(20, "span");
			__builder.AddAttribute(21, "class", "npgrid__name");
			__builder.AddContent(22, i.Name);
			__builder.CloseElement();
			if (i.Kind != "table")
			{
				__builder.OpenElement(23, "span");
				__builder.AddAttribute(24, "class", "npgrid__pips");
				__builder.AddAttribute(25, "aria-hidden", "true");
				for (int num2 = 1; num2 <= 4; num2++)
				{
					__builder.OpenElement(26, "span");
					__builder.AddAttribute(27, "class", "npgrid__pip " + ((i.Tier >= num2) ? ("is-held np-tier--" + NameplateTiers.Css(num2)) : ""));
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			else if (i.Tier > 0)
			{
				__builder.AddMarkupContent(28, "<span class=\"npgrid__tier\">Team</span>");
			}
			__builder.CloseElement();
			if (!flag)
			{
				continue;
			}
			__builder.OpenElement(29, "div");
			__builder.AddAttribute(30, "class", "npgrid__detail");
			__builder.AddAttribute(31, "role", "region");
			__builder.AddAttribute(32, "aria-label", i.Name + " nameplate");
			__builder.AddElementReferenceCapture(33, (ElementReference __value) =>
			{
				_detail = __value;
			});
			__builder.OpenElement(34, "div");
			__builder.AddAttribute(35, "class", "npgrid__detailhead");
			__builder.OpenElement(36, "b");
			__builder.AddAttribute(37, "class", "npgrid__detailname");
			__builder.AddContent(38, i.Name);
			__builder.CloseElement();
			if (i.Tier > 0)
			{
				__builder.OpenElement(39, "span");
				__builder.AddAttribute(40, "class", "np-title np-tier--" + NameplateTiers.Css(i.Tier));
				__builder.AddContent(41, i.Title);
				__builder.CloseElement();
				if (i.HeldBy > 0.0)
				{
					__builder.OpenElement(42, "span");
					__builder.AddAttribute(43, "class", "npgrid__muted");
					__builder.AddContent(44, "held by ");
					__builder.AddContent(45, NameplateTiers.Share(i.HeldBy));
					__builder.AddContent(46, " of players");
					__builder.CloseElement();
				}
			}
			else
			{
				__builder.AddMarkupContent(47, "<span class=\"npgrid__muted\">no title yet</span>");
			}
			__builder.OpenElement(48, "button");
			__builder.AddAttribute(49, "type", "button");
			__builder.AddAttribute(50, "class", "npgrid__close");
			__builder.AddAttribute(51, "aria-label", "Close");
			__builder.AddAttribute(52, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				_selected = null;
			}));
			__builder.AddMarkupContent(53, "×");
			__builder.CloseElement();
			__builder.CloseElement();
			if (i.Earned.Count > 0)
			{
				__builder.OpenElement(54, "ul");
				__builder.AddAttribute(55, "class", "npgrid__goals npgrid__goals--earned");
				foreach (NameplateGoalDto item2 in i.Earned)
				{
					__builder.OpenElement(56, "li");
					__builder.OpenElement(57, "span");
					__builder.AddAttribute(58, "class", "np-title np-tier--" + NameplateTiers.Css(item2.Tier));
					__builder.AddMarkupContent(59, "✓ ");
					__builder.AddContent(60, NameplateTiers.Name(item2.Tier));
					__builder.AddContent(61, ": ");
					__builder.AddContent(62, item2.Title);
					__builder.CloseElement();
					__builder.AddMarkupContent(63, "\n                                        ");
					__builder.OpenElement(64, "span");
					__builder.AddAttribute(65, "class", "npgrid__muted");
					__builder.AddContent(66, item2.Condition);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (i.Goals.Count > 0)
			{
				__builder.OpenElement(67, "ul");
				__builder.AddAttribute(68, "class", "npgrid__goals");
				foreach (NameplateGoalDto goal in i.Goals)
				{
					__builder.OpenElement(69, "li");
					__builder.OpenElement(70, "span");
					__builder.AddAttribute(71, "class", "np-title np-tier--" + NameplateTiers.Css(goal.Tier));
					__builder.AddContent(72, NameplateTiers.Name(goal.Tier));
					__builder.AddContent(73, ": ");
					__builder.AddContent(74, goal.Title);
					__builder.CloseElement();
					__builder.AddMarkupContent(75, "\n                                        ");
					__builder.OpenElement(76, "span");
					__builder.AddAttribute(77, "class", "npgrid__muted");
					__builder.AddContent(78, goal.Condition);
					__builder.AddContent(79, goal.Open ? "" : ". Opens later; wins that meet it from now on still count.");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			else if (i.Tier > 0 && i.Earned.Count == 0)
			{
				__builder.AddMarkupContent(80, "<div class=\"npgrid__muted\">Every tier held.</div>");
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private void Toggle(NameplateSubjectDto item)
	{
		_selected = ((_selected == item) ? null : item);
		_scroll = _selected != null;
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (!_scroll)
		{
			return;
		}
		_scroll = false;
		try
		{
			await JS.InvokeVoidAsync("mcScrollNearest", _detail);
		}
		catch
		{
		}
	}
}
