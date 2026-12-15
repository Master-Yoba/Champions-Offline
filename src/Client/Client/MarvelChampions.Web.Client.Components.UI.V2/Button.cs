using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class Button : ComponentBase
{
	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	[Parameter]
	public string Weight { get; set; } = "standard";

	[Parameter]
	public string Size { get; set; } = "md";

	[Parameter]
	public string? Icon { get; set; }

	[Parameter]
	public string? Title { get; set; }

	[Parameter]
	public string? Href { get; set; }

	[Parameter]
	public string Type { get; set; } = "button";

	[Parameter]
	public bool Disabled { get; set; }

	[Parameter]
	public bool Block { get; set; }

	[Parameter]
	public string? Class { get; set; }

	[Parameter]
	public EventCallback OnClick { get; set; }

	[Parameter(CaptureUnmatchedValues = true)]
	public Dictionary<string, object>? Extra { get; set; }

	private bool IconOnly
	{
		get
		{
			if (ChildContent == null)
			{
				return !string.IsNullOrEmpty(Icon);
			}
			return false;
		}
	}

	private string? AriaLabel
	{
		get
		{
			if (!IconOnly)
			{
				return null;
			}
			return Title;
		}
	}

	private string Css
	{
		get
		{
			string text = Weight switch
			{
				"primary" => "btn--primary",
				"quiet" => "btn--quiet",
				"danger" => "btn--danger",
				_ => "",
			};
			string size = Size;
			string text2;
			if (size == "sm")
			{
				text2 = "btn--sm";
			}
			else
			{
				text2 = ((!(size == "lg")) ? "" : "btn--lg");
			}
			return string.Join(' ', new string[6]
			{
				"btn",
				text,
				text2,
				IconOnly ? "btn--icon" : "",
				Block ? "btn--block" : "",
				Class ?? ""
			}.Where((string s) => !string.IsNullOrEmpty(s)));
		}
	}

	private RenderFragment Inner => (RenderTreeBuilder builder) =>
	{
		int num = 0;
		if (!string.IsNullOrEmpty(Icon))
		{
			builder.OpenComponent<Glyph>(num++);
			builder.AddAttribute(num++, "Name", Icon);
			builder.AddAttribute(num++, "Size", (Size == "lg") ? 20 : 16);
			builder.CloseComponent();
		}
		if (ChildContent != null)
		{
			builder.AddContent(num++, ChildContent);
		}
	};

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (!string.IsNullOrEmpty(Href))
		{
			__builder.OpenElement(0, "a");
			__builder.AddAttribute(1, "href", Href);
			__builder.AddAttribute(2, "class", Css);
			__builder.AddAttribute(3, "aria-label", AriaLabel);
			__builder.AddAttribute(4, "title", Title);
			__builder.AddMultipleAttributes(5, RuntimeHelpers.TypeCheck((IEnumerable<KeyValuePair<string, object>>)Extra));
			__builder.AddContent(6, Inner);
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(7, "button");
			__builder.AddAttribute(8, "type", Type);
			__builder.AddAttribute(9, "class", Css);
			__builder.AddAttribute(10, "disabled", Disabled);
			__builder.AddAttribute(11, "aria-label", AriaLabel);
			__builder.AddAttribute(12, "title", Title);
			__builder.AddAttribute(13, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, OnClick));
			__builder.AddMultipleAttributes(14, RuntimeHelpers.TypeCheck((IEnumerable<KeyValuePair<string, object>>)Extra));
			__builder.AddContent(15, Inner);
			__builder.CloseElement();
		}
	}
}
