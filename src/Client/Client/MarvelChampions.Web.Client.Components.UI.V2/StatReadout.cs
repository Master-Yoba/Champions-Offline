using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class StatReadout : ComponentBase
{
	[Parameter]
	[EditorRequired]
	public string Stat { get; set; } = "atk";

	[Parameter]
	public int Value { get; set; }

	[Parameter]
	public string? Class { get; set; }

	private string Label => Stat switch
	{
		"atk" => $"Attack {Value}",
		"thw" => $"Thwart {Value}",
		"def" => $"Defense {Value}",
		"sch" => $"Scheme {Value}",
		"rec" => $"Recovery {Value}",
		_ => $"{Stat} {Value}",
	};

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "stat stat--" + Stat + " " + Class);
		__builder.AddAttribute(2, "role", "img");
		__builder.AddAttribute(3, "aria-label", Label);
		__builder.OpenComponent<Glyph>(4);
		__builder.AddComponentParameter(5, "Name", RuntimeHelpers.TypeCheck(Stat));
		__builder.AddComponentParameter(6, "Size", RuntimeHelpers.TypeCheck(12));
		__builder.AddComponentParameter(7, "Class", "stat__icon");
		__builder.CloseComponent();
		__builder.AddMarkupContent(8, "\n    ");
		__builder.OpenElement(9, "span");
		__builder.AddAttribute(10, "class", "stat__n");
		__builder.AddContent(11, Value);
		__builder.CloseElement();
		__builder.CloseElement();
	}
}
