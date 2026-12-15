using System;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class BoardStrip : ComponentBase
{
	[Parameter]
	public int Turn { get; set; }

	[Parameter]
	public string Phase { get; set; } = "";

	[Parameter]
	public string Acting { get; set; } = "";

	[Parameter]
	public int EncounterDeck { get; set; }

	[Parameter]
	public int EncounterDiscard { get; set; }

	[Parameter]
	public int Acceleration { get; set; }

	[Parameter]
	public string? Narration { get; set; }

	[Parameter]
	public RenderFragment? Pick { get; set; }

	private bool IsVillainPhase => Phase.Contains("Villain", StringComparison.OrdinalIgnoreCase);

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "strip");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "strip__turn");
		__builder.AddContent(4, "Turn ");
		__builder.AddContent(5, Turn);
		__builder.CloseElement();
		__builder.AddMarkupContent(6, "\n\n    ");
		__builder.OpenElement(7, "div");
		__builder.AddAttribute(8, "class", "strip__phase strip__phase--" + (IsVillainPhase ? "villain" : "player"));
		__builder.OpenComponent<Glyph>(9);
		__builder.AddComponentParameter(10, "Name", RuntimeHelpers.TypeCheck(IsVillainPhase ? "hazard" : "res-physical"));
		__builder.AddComponentParameter(11, "Size", RuntimeHelpers.TypeCheck(12));
		__builder.CloseComponent();
		__builder.AddMarkupContent(12, "\n        ");
		__builder.AddContent(13, Phase);
		__builder.CloseElement();
		__builder.AddMarkupContent(14, "\n\n    ");
		__builder.OpenElement(15, "div");
		__builder.AddAttribute(16, "class", "strip__you");
		__builder.AddContent(17, Acting);
		__builder.CloseElement();
		if (Pick != null)
		{
			__builder.OpenElement(18, "div");
			__builder.AddAttribute(19, "class", "strip__pick");
			__builder.AddAttribute(20, "role", "status");
			__builder.AddAttribute(21, "aria-live", "polite");
			__builder.AddContent(22, Pick);
			__builder.CloseElement();
		}
		else if (!string.IsNullOrEmpty(Narration))
		{
			__builder.OpenElement(23, "div");
			__builder.AddAttribute(24, "class", "strip__now");
			__builder.AddAttribute(25, "role", "status");
			__builder.AddAttribute(26, "aria-live", "polite");
			__builder.AddContent(27, Narration);
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(28, "<span class=\"strip__spacer\"></span>\n\n    ");
		__builder.OpenElement(29, "div");
		__builder.AddAttribute(30, "class", "strip__counts");
		if (Acceleration > 0)
		{
			__builder.OpenElement(31, "span");
			__builder.AddAttribute(32, "class", "strip__accel");
			__builder.AddContent(33, "Acceleration this phase");
			__builder.OpenElement(34, "b");
			__builder.AddContent(35, "+");
			__builder.AddContent(36, Acceleration);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}
}
