using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class PickerSheet : ComponentBase
{
	public sealed record Item(string Id, string Name, string? Note = null, bool Disabled = false, int Tier = 0);

	public sealed record Group(string Label, List<Item> Items, string? Note = null);

	[Parameter]
	public bool Open { get; set; }

	[Parameter]
	public string Title { get; set; } = "";

	[Parameter]
	public string SearchHint { get; set; } = "Type to narrow the list";

	[Parameter]
	public List<Group> Groups { get; set; } = new List<Group>();

	[Parameter]
	public IReadOnlyCollection<string> Selected { get; set; } = Array.Empty<string>();

	[Parameter]
	public string Search { get; set; } = "";

	[Parameter]
	public EventCallback<string> SearchChanged { get; set; }

	[Parameter]
	public string? ToggleLabel { get; set; }

	[Parameter]
	public bool Toggle { get; set; }

	[Parameter]
	public EventCallback<bool> ToggleChanged { get; set; }

	[Parameter]
	public bool CustomToggle { get; set; }

	[Parameter]
	public EventCallback CustomChanged { get; set; }

	[Parameter]
	public string? Counter { get; set; }

	[Parameter]
	public EventCallback<string> OnPick { get; set; }

	[Parameter]
	public EventCallback OnClose { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<Sheet>(0);
		__builder.AddComponentParameter(1, "Open", RuntimeHelpers.TypeCheck(Open));
		__builder.AddComponentParameter(2, "Title", RuntimeHelpers.TypeCheck(Title));
		__builder.AddComponentParameter(3, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnClose)));
		__builder.AddComponentParameter(4, "Class", "sheet--picker");
		__builder.AddAttribute(5, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenElement(6, "div");
			renderTreeBuilder.AddAttribute(7, "class", "picker__controls");
			renderTreeBuilder.OpenElement(8, "label");
			renderTreeBuilder.AddAttribute(9, "class", "field picker__search");
			renderTreeBuilder.AddMarkupContent(10, "<span class=\"t-label\">Search</span>\n            ");
			renderTreeBuilder.OpenElement(11, "input");
			renderTreeBuilder.AddAttribute(12, "class", "field__input");
			renderTreeBuilder.AddAttribute(13, "type", "search");
			renderTreeBuilder.AddAttribute(14, "placeholder", SearchHint);
			renderTreeBuilder.AddAttribute(15, "value", Search);
			renderTreeBuilder.AddAttribute(16, "oninput", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)SearchTyped));
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			if (ToggleLabel != null)
			{
				renderTreeBuilder.OpenElement(17, "label");
				renderTreeBuilder.AddAttribute(18, "class", "picker__toggle");
				renderTreeBuilder.OpenElement(19, "input");
				renderTreeBuilder.AddAttribute(20, "type", "checkbox");
				renderTreeBuilder.AddAttribute(21, "checked", Toggle);
				renderTreeBuilder.AddAttribute(22, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)ToggleFlipped));
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(23, "\n                ");
				renderTreeBuilder.OpenElement(24, "span");
				renderTreeBuilder.AddAttribute(25, "class", "t-small");
				renderTreeBuilder.AddContent(26, ToggleLabel);
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			if (Counter != null)
			{
				renderTreeBuilder.OpenElement(27, "span");
				renderTreeBuilder.AddAttribute(28, "class", "picker__count t-label");
				renderTreeBuilder.AddContent(29, Counter);
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
			if (Groups.All((Group g) => g.Items.Count == 0))
			{
				renderTreeBuilder.AddMarkupContent(30, "<p class=\"t-prose t-ink-3\">No matches.</p>");
			}
			foreach (Group item in Groups.Where((Group g) => g.Items.Count > 0))
			{
				renderTreeBuilder.OpenElement(31, "section");
				renderTreeBuilder.AddAttribute(32, "class", "picker__group");
				if (!string.IsNullOrEmpty(item.Label) || !string.IsNullOrEmpty(item.Note))
				{
					renderTreeBuilder.OpenElement(33, "h3");
					renderTreeBuilder.AddAttribute(34, "class", "t-label");
					renderTreeBuilder.AddContent(35, item.Label);
					if (!string.IsNullOrEmpty(item.Note))
					{
						renderTreeBuilder.OpenElement(36, "span");
						renderTreeBuilder.AddAttribute(37, "class", "t-ink-3");
						renderTreeBuilder.AddContent(38, item.Note);
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.OpenElement(39, "div");
				renderTreeBuilder.AddAttribute(40, "class", "picker__items");
				foreach (Item item2 in item.Items)
				{
					string id = item2.Id;
					renderTreeBuilder.OpenElement(41, "button");
					renderTreeBuilder.AddAttribute(42, "type", "button");
					renderTreeBuilder.AddAttribute(43, "class", "picker__item " + (Selected.Contains(item2.Id) ? "is-picked" : ""));
					renderTreeBuilder.AddAttribute(44, "disabled", item2.Disabled);
					renderTreeBuilder.AddAttribute(45, "title", item2.Note);
					renderTreeBuilder.AddAttribute(46, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnPick.InvokeAsync(id)));
					renderTreeBuilder.OpenElement(47, "span");
					renderTreeBuilder.AddAttribute(48, "class", "picker__name");
					if (item2.Tier > 0)
					{
						renderTreeBuilder.OpenComponent<HeroRing>(49);
						renderTreeBuilder.AddComponentParameter(50, "Tier", RuntimeHelpers.TypeCheck(item2.Tier));
						renderTreeBuilder.AddComponentParameter(51, "Text", RuntimeHelpers.TypeCheck(NameplateTiers.Name(item2.Tier) + ": your nameplate tier here"));
						renderTreeBuilder.AddComponentParameter(52, "Class", "picker__tier");
						renderTreeBuilder.CloseComponent();
					}
					renderTreeBuilder.AddContent(53, item2.Name);
					renderTreeBuilder.CloseElement();
					if (!string.IsNullOrEmpty(item2.Note))
					{
						renderTreeBuilder.OpenElement(54, "span");
						renderTreeBuilder.AddAttribute(55, "class", "picker__note t-tiny t-ink-3");
						renderTreeBuilder.AddContent(56, item2.Note);
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			if (CustomToggle)
			{
				renderTreeBuilder.OpenComponent<CustomContentToggle>(57);
				renderTreeBuilder.AddComponentParameter(58, "Class", "picker__custom");
				renderTreeBuilder.AddComponentParameter(59, "OnChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, CustomChanged)));
				renderTreeBuilder.CloseComponent();
			}
		}));
		__builder.CloseComponent();
	}

	private Task SearchTyped(ChangeEventArgs e)
	{
		return SearchChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty);
	}

	private Task ToggleFlipped(ChangeEventArgs e)
	{
		EventCallback<bool> toggleChanged = ToggleChanged;
		object value = e.Value;
		bool flag = default;
		int num;
		if (value is bool)
		{
			flag = (bool)value;
			num = 1;
		}
		else
		{
			num = 0;
		}
		return toggleChanged.InvokeAsync((byte)((uint)num & (flag ? 1u : 0u)) != 0);
	}
}
