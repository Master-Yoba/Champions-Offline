using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class FloatNum : ComponentBase
{
	[CascadingParameter]
	public BoardDeltas? Deltas { get; set; }

	[Parameter]
	public string? Id { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "span");
		__builder.AddAttribute(1, "class", "beat-anchor");
		__builder.AddAttribute(2, "data-beat-id", Id);
		__builder.AddAttribute(3, "hidden");
		__builder.CloseElement();
		BoardDeltas.Delta delta = Deltas?.For(Id);
		if ((object)delta != null)
		{
			__builder.OpenElement(4, "span");
			__builder.AddAttribute(5, "class", "float-num float-num--" + delta.Kind);
			__builder.AddAttribute(6, "aria-hidden", "true");
			__builder.SetKey(delta.Seq);
			__builder.AddContent(7, (delta.Amount > 0) ? "+" : "−");
			__builder.AddContent(8, Math.Abs(delta.Amount));
			__builder.CloseElement();
		}
	}
}
