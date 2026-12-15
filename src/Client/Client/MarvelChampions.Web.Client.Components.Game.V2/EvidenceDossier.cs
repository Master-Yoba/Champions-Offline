using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class EvidenceDossier : ComponentBase
{
	[Parameter]
	public EvidenceDossierDto? Dossier { get; set; }

	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Dossier == null)
		{
			return;
		}
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "dossier");
		__builder.AddAttribute(2, "aria-label", "Evidence");
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "dossier__head");
		__builder.AddMarkupContent(5, "<span class=\"dossier__title t-label\">Evidence</span>\n            ");
		__builder.OpenElement(6, "span");
		__builder.AddAttribute(7, "class", "dossier__envelopes t-label");
		if (Dossier.ShieldRemaining > 0)
		{
			__builder.OpenElement(8, "span");
			__builder.AddContent(9, Dossier.ShieldRemaining);
			__builder.AddContent(10, " in S.H.I.E.L.D. envelope");
			__builder.CloseElement();
		}
		else
		{
			__builder.AddMarkupContent(11, "<span class=\"dossier__complete\">All evidence gathered</span>");
		}
		if (Dossier.AimSealed > 0)
		{
			__builder.OpenElement(12, "span");
			__builder.AddAttribute(13, "class", "dossier__sealed");
			__builder.AddContent(14, Dossier.AimSealed);
			__builder.AddContent(15, " sealed in A.I.M. envelope");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(Dossier.MoleName))
		{
			__builder.OpenElement(16, "div");
			__builder.AddAttribute(17, "class", "dossier__mole");
			__builder.AddContent(18, "The mole was ");
			__builder.AddContent(19, Dossier.MoleName);
			__builder.CloseElement();
		}
		__builder.OpenElement(20, "div");
		__builder.AddAttribute(21, "class", "dossier__grid");
		foreach (EvidenceRowDto row in Dossier.Rows)
		{
			List<EvidenceItemDto> list = row.Items.Where((EvidenceItemDto i) => !i.RuledOut).ToList();
			__builder.OpenElement(22, "div");
			__builder.AddAttribute(23, "class", "dossier__row");
			__builder.OpenElement(24, "div");
			__builder.AddAttribute(25, "class", "dossier__cat t-label");
			__builder.AddContent(26, row.Category);
			if (list.Count == 1)
			{
				__builder.AddMarkupContent(27, "<span class=\"dossier__solved\" title=\"Only one candidate left\">&#10003;</span>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(28, "\n                    ");
			__builder.OpenElement(29, "div");
			__builder.AddAttribute(30, "class", "dossier__items");
			foreach (EvidenceItemDto item in row.Items)
			{
				__builder.OpenElement(31, "span");
				__builder.AddAttribute(32, "class", "dossier__item " + (item.RuledOut ? "is-out" : ""));
				__builder.AddAttribute(33, "title", item.RuledOut ? (item.Name + " - ruled out") : (item.Name + " - still possible"));
				__builder.AddAttribute(34, "data-peek");
				__builder.AddAttribute(35, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => Peek?.HoverAt(JS, e.ClientX, e.ClientY, item.ImageUrl, item.Name, wide: false)));
				__builder.AddAttribute(36, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Peek?.Clear();
				}));
				__builder.AddAttribute(37, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => Peek?.BeginPress(item.ImageUrl, item.Name, wide: false, e.PointerType)));
				__builder.AddAttribute(38, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.AddAttribute(39, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.AddContent(40, item.Name);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}
}
