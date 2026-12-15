using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class StatusMarker : ComponentBase
{
	[Parameter]
	[EditorRequired]
	public string Type { get; set; } = "tough";

	[Parameter]
	public int Count { get; set; } = 1;

	[Parameter]
	public bool Active { get; set; } = true;

	[Parameter]
	public bool Large { get; set; }

	[Parameter]
	public bool Named { get; set; }

	[Parameter]
	public bool AlwaysCount { get; set; }

	[Parameter]
	public string? Class { get; set; }

	private string Name => Type switch
	{
		"stunned" => "Stunned",
		"confused" => "Confused",
		"tough" => "Tough",
		"weakened" => "Weakened",
		"empowered" => "Empowered",
		"cloaked" => "Cloaked",
		"dazed" => "Dazed",
		"guard" => "Guard",
		"retaliate" => "Retaliate",
		_ => Type,
	};

	private string Label
	{
		get
		{
			string text = ((Count > 1) ? $" {Count}" : "");
			string text2 = (Active ? "" : " (not in effect)");
			string text3 = Explain(Type, Count, Active);
			return Name + text + text2 + ((text3 == null) ? "" : (". " + text3));
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "span");
		__builder.AddAttribute(1, "class", "marker marker--" + Type + " " + (Active ? "" : "marker--inactive") + " " + (Large ? "marker--lg" : "") + " " + (Named ? "marker--named" : "") + " " + Class);
		__builder.AddAttribute(2, "title", Label);
		__builder.AddAttribute(3, "role", "img");
		__builder.AddAttribute(4, "aria-label", Label);
		__builder.OpenComponent<Glyph>(5);
		__builder.AddComponentParameter(6, "Name", RuntimeHelpers.TypeCheck(Type));
		__builder.AddComponentParameter(7, "Size", RuntimeHelpers.TypeCheck(Large ? 16 : 12));
		__builder.CloseComponent();
		if (Named)
		{
			__builder.OpenElement(8, "span");
			__builder.AddAttribute(9, "class", "marker__name");
			__builder.AddContent(10, Name);
			__builder.CloseElement();
		}
		if (Count > 1 || AlwaysCount)
		{
			__builder.OpenElement(11, "span");
			__builder.AddAttribute(12, "class", "marker__n");
			__builder.AddContent(13, Count);
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}

	public static string? Explain(string type, int count = 1, bool active = true)
	{
		return type switch
		{
			"tough" => (count > 1) ? $"Each time this character would take damage, 1 tough is discarded instead and none of the damage is dealt. {count} left." : "The next time this character would take damage, the tough card is discarded instead and none of the damage is dealt.",
			"stunned" => active ? "Its next attack doesn't happen. The stun card is discarded instead." : "This character is steady, so it takes a second stun card to stun it.",
			"confused" => active ? "Its next thwart or scheme doesn't happen. The confuse card is discarded instead." : "This character is steady, so it takes a second confuse card to confuse it.",
			"retaliate" => "When this character is attacked, it deals " + ((count > 0) ? count.ToString() : "its retaliate number in") + " damage to the attacker.",
			"cloaked" => (count > 1) ? $"Its next basic power or activation gets +{2 * count} and the cards are discarded. If it would take damage first, each one prevents 2 and is discarded until the damage is gone." : "Its next basic power or activation gets +2, or 2 of the next damage to it is prevented, whichever comes first. Then the cloaked card is discarded.",
			"dazed" => "Its next basic power or activation gets -2, or the next damage it takes is increased by 2, whichever comes first. Then the dazed card is discarded. With a cloaked card the two cancel out.",
			"guard" => "While this minion is engaged with you, you can't attack the villain.",
			_ => null,
		};
	}
}
