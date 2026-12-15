using System.Collections.Generic;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class UndoControl : ComponentBase
{
	private bool _open;

	[Parameter]
	public bool CanUndo { get; set; }

	[Parameter]
	public string? Description { get; set; }

	[Parameter]
	public string? BlockedReason { get; set; }

	[Parameter]
	public List<UndoStepDto> History { get; set; } = new List<UndoStepDto>();

	[Parameter]
	public EventCallback<int> OnRewind { get; set; }

	private string? Title
	{
		get
		{
			if (!CanUndo)
			{
				return BlockedReason;
			}
			string description = Description;
			if (description == null || description.Length <= 0)
			{
				return "Undo the last action";
			}
			return "Undo " + description;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "span");
		__builder.AddAttribute(1, "class", "undo");
		__builder.OpenComponent<Button>(2);
		__builder.AddComponentParameter(3, "Icon", "undo");
		__builder.AddComponentParameter(4, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Rewind(1))));
		__builder.AddComponentParameter(5, "Disabled", RuntimeHelpers.TypeCheck(!CanUndo));
		__builder.AddComponentParameter(6, "Title", RuntimeHelpers.TypeCheck(Title));
		__builder.AddAttribute(7, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(8, "Undo");
		}));
		__builder.CloseComponent();
		if (CanUndo && History.Count > 1)
		{
			__builder.OpenElement(9, "button");
			__builder.AddAttribute(10, "type", "button");
			__builder.AddAttribute(11, "class", "undo__more");
			__builder.AddAttribute(12, "aria-haspopup", "menu");
			__builder.AddAttribute(13, "aria-expanded", _open ? "true" : "false");
			__builder.AddAttribute(14, "title", "Rewind several actions");
			__builder.AddAttribute(15, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				_open = !_open;
			}));
			__builder.AddMarkupContent(16, "<svg width=\"14\" height=\"14\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2.4\" aria-hidden=\"true\"><path d=\"M6 15l6-6 6 6\"></path></svg>");
			__builder.CloseElement();
		}
		if (_open)
		{
			__builder.OpenElement(17, "div");
			__builder.AddAttribute(18, "class", "undo__scrim");
			__builder.AddAttribute(19, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				_open = false;
			}));
			__builder.CloseElement();
			__builder.AddMarkupContent(20, "\n        ");
			__builder.OpenElement(21, "div");
			__builder.AddAttribute(22, "class", "undo__list");
			__builder.AddAttribute(23, "role", "menu");
			__builder.AddAttribute(24, "aria-label", "Rewind to before");
			__builder.AddMarkupContent(25, "<div class=\"undo__head t-small t-ink-3\">Rewind to before</div>");
			for (int num = 0; num < History.Count; num++)
			{
				UndoStepDto undoStepDto = History[num];
				int steps = num + 1;
				string blockedReason = undoStepDto.BlockedReason;
				if (blockedReason != null)
				{
					__builder.OpenElement(26, "div");
					__builder.AddAttribute(27, "class", "undo__item is-blocked");
					__builder.AddAttribute(28, "role", "menuitem");
					__builder.AddAttribute(29, "aria-disabled", "true");
					__builder.OpenElement(30, "span");
					__builder.AddAttribute(31, "class", "undo__what");
					__builder.AddContent(32, undoStepDto.Description);
					__builder.CloseElement();
					__builder.AddMarkupContent(33, "\n                        ");
					__builder.OpenElement(34, "span");
					__builder.AddAttribute(35, "class", "undo__why t-small");
					__builder.AddContent(36, blockedReason);
					__builder.CloseElement();
					__builder.CloseElement();
					continue;
				}
				__builder.OpenElement(37, "button");
				__builder.AddAttribute(38, "type", "button");
				__builder.AddAttribute(39, "role", "menuitem");
				__builder.AddAttribute(40, "class", "undo__item");
				__builder.AddAttribute(41, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Rewind(steps)));
				__builder.OpenElement(42, "span");
				__builder.AddAttribute(43, "class", "undo__what");
				__builder.AddContent(44, undoStepDto.Description);
				__builder.CloseElement();
				__builder.AddMarkupContent(45, "\n                        ");
				__builder.OpenElement(46, "span");
				__builder.AddAttribute(47, "class", "undo__count t-small t-ink-3");
				__builder.AddContent(48, (steps == 1) ? "1 action" : $"{steps} actions");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}

	private Task Rewind(int steps)
	{
		_open = false;
		return OnRewind.InvokeAsync(steps);
	}
}
