using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class Counter : ComponentBase
{
	[Parameter]
	public int Value { get; set; }

	[Parameter]
	public int Max { get; set; }

	[Parameter]
	public string Kind { get; set; } = "villain";

	[Parameter]
	public string Size { get; set; } = "lg";

	[Parameter]
	public bool Ticks { get; set; } = true;

	[Parameter]
	public string? Class { get; set; }

	private bool Unbounded => Max == int.MaxValue;

	private string Label
	{
		get
		{
			string kind = Kind;
			if (!(kind == "threat"))
			{
				if (kind == "hero")
				{
					return $"{Value} of {Max} health";
				}
				return Unbounded ? "Health, no maximum" : $"{Value} of {Max} health";
			}
			return Unbounded ? $"{Value} threat, no limit" : $"{Value} of {Max} threat";
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "counter counter--" + Kind + " " + Class);
		__builder.AddAttribute(2, "role", "img");
		__builder.AddAttribute(3, "aria-label", Label);
		__builder.OpenElement(4, "span");
		__builder.AddAttribute(5, "class", "counter__n t-num--" + Size);
		if (Unbounded && Kind == "threat")
		{
			__builder.AddContent(6, Value);
			__builder.AddMarkupContent(7, "<span class=\"counter__of\">/&infin;</span>");
		}
		else if (Unbounded)
		{
			__builder.AddMarkupContent(8, "<span aria-hidden=\"true\">&infin;</span>");
		}
		else
		{
			__builder.AddContent(9, Value);
			__builder.OpenElement(10, "span");
			__builder.AddAttribute(11, "class", "counter__of");
			__builder.AddContent(12, "/");
			__builder.AddContent(13, Max);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (Ticks && !Unbounded)
		{
			int max = Max;
			if (max > 0 && max <= 40)
			{
				__builder.OpenElement(14, "span");
				__builder.AddAttribute(15, "class", "ticks " + ((Kind == "hero") ? "ticks--hero" : ""));
				__builder.AddAttribute(16, "aria-hidden", "true");
				for (int i = 0; i < Max; i++)
				{
					__builder.OpenElement(17, "i");
					__builder.AddAttribute(18, "class", (i < Value) ? "" : "is-gone");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
	}
}
