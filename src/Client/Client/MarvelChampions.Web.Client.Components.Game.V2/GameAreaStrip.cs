using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class GameAreaStrip : ComponentBase
{
	[Parameter]
	public List<GameAreaDto> Areas { get; set; } = new List<GameAreaDto>();

	[Parameter]
	public List<PlayerStateDto> Players { get; set; } = new List<PlayerStateDto>();

	[Parameter]
	public int? ViewedAreaId { get; set; }

	[Parameter]
	public EventCallback<string> OnView { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		foreach (GameAreaDto area in Areas.Where((GameAreaDto a) => a.Id != ViewedAreaId))
		{
			SchemeStateDto schemeStateDto = area.MainSchemes.FirstOrDefault();
			List<PlayerStateDto> list = Players.Where((PlayerStateDto p) => area.SeatNumbers.Contains(p.PlayerNumber)).ToList();
			PlayerStateDto first = list.FirstOrDefault();
			__builder.OpenElement(0, "button");
			__builder.AddAttribute(1, "type", "button");
			__builder.AddAttribute(2, "class", "area-chip");
			__builder.AddAttribute(3, "data-peek-through");
			__builder.AddAttribute(4, "disabled", first == null);
			__builder.AddAttribute(5, "title", "Show " + area.Label);
			__builder.AddAttribute(6, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				if (first != null)
				{
					OnView.InvokeAsync(first.PlayerId);
				}
			}));
			__builder.OpenElement(7, "span");
			__builder.AddAttribute(8, "class", "area-chip__label");
			__builder.AddContent(9, area.Label);
			__builder.CloseElement();
			VillainStateDto villain = area.Villain;
			if (villain != null)
			{
				__builder.OpenElement(10, "span");
				__builder.AddAttribute(11, "class", "area-chip__row");
				__builder.OpenElement(12, "span");
				__builder.AddAttribute(13, "class", "area-chip__name");
				__builder.AddContent(14, villain.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(15, "\n                ");
				__builder.OpenElement(16, "span");
				__builder.AddAttribute(17, "class", "t-num");
				if (villain.MaxHealth == int.MaxValue)
				{
					__builder.AddContent(18, "∞");
				}
				else
				{
					__builder.AddContent(19, villain.Health);
					__builder.OpenElement(20, "span");
					__builder.AddAttribute(21, "class", "t-num__of");
					__builder.AddContent(22, "/");
					__builder.AddContent(23, villain.MaxHealth);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (schemeStateDto != null)
			{
				__builder.OpenElement(24, "span");
				__builder.AddAttribute(25, "class", "area-chip__row");
				__builder.OpenElement(26, "span");
				__builder.AddAttribute(27, "class", "area-chip__name");
				__builder.AddContent(28, schemeStateDto.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(29, "\n                ");
				__builder.OpenElement(30, "span");
				__builder.AddAttribute(31, "class", "t-num");
				__builder.AddContent(32, schemeStateDto.Threat);
				__builder.OpenElement(33, "span");
				__builder.AddAttribute(34, "class", "t-num__of");
				__builder.AddContent(35, "/");
				__builder.AddContent(36, schemeStateDto.ThreatLimit?.ToString() ?? "-");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(37, "span");
			__builder.AddAttribute(38, "class", "t-tiny t-ink-3");
			__builder.AddContent(39, (list.Count == 0) ? "Nobody here yet" : string.Join(", ", list.Select((PlayerStateDto s) => s.HeroName)));
			__builder.CloseElement();
			__builder.CloseElement();
		}
	}
}
