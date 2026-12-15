using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI;

public class KeywordStrip : ComponentBase
{
	[Parameter]
	public List<string>? Keywords { get; set; }

	[Parameter]
	public int MaxVisible { get; set; } = 5;

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Keywords != null && Keywords.Count > 0)
		{
			__builder.OpenElement(0, "span");
			__builder.AddAttribute(1, "class", "kw-strip");
			foreach (string item in Keywords.Take(MaxVisible))
			{
				__builder.OpenElement(2, "span");
				__builder.AddAttribute(3, "class", "kw-badge");
				__builder.AddAttribute(4, "title", Tooltip(item));
				__builder.AddContent(5, Glyph(item));
				__builder.CloseElement();
			}
			if (Keywords.Count > MaxVisible)
			{
				__builder.OpenElement(6, "span");
				__builder.AddAttribute(7, "class", "kw-badge kw-badge--more");
				__builder.AddAttribute(8, "title", string.Join(", ", Keywords.Skip(MaxVisible)));
				__builder.AddContent(9, "+");
				__builder.AddContent(10, Keywords.Count - MaxVisible);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(11, "<style>\n    .kw-strip {\n        display: inline-flex;\n        flex-wrap: wrap;\n        gap: 3px;\n        align-items: center;\n    }\n\n    .kw-badge {\n        display: inline-flex;\n        align-items: center;\n        justify-content: center;\n        padding: 1px 5px;\n        border-radius: 4px;\n        font-size: 0.575rem;\n        font-weight: var(--fw-bold);\n        letter-spacing: 0.06em;\n        line-height: 1.3;\n        color: rgba(255, 255, 255, 0.75);\n        background: rgba(0, 0, 0, 0.55);\n        border: 1px solid rgba(255, 255, 255, 0.22);\n        user-select: none;\n        cursor: help;\n        white-space: nowrap;\n    }\n\n    .kw-badge--more {\n        border-style: dashed;\n    }\n</style>");
	}

	private static string Glyph(string kw)
	{
		return kw.ToLower() switch
		{
			"guard" => "GRD",
			"overkill" => "OVK",
			"piercing" => "PRC",
			"ranged" => "RNG",
			"stalwart" => "STW",
			"steady" => "STY",
			"villainous" => "VIL",
			"patrol" => "PAT",
			"quickstrike" => "QCK",
			_ => (kw.Length > 3) ? kw.Substring(0, 3).ToUpper() : kw.ToUpper(),
		};
	}

	private static string Tooltip(string kw)
	{
		return kw.ToLower() switch
		{
			"guard" => "Guard: must be defeated before you can attack the villain",
			"overkill" => "Overkill: excess damage from its defeat of a defender carries over to your hero",
			"decimate" => "Decimate. Excess damage from the attack goes to the enemy with the fewest hit points, then the next, until none is left",
			"piercing" => "Piercing: its attacks discard tough status cards",
			"ranged" => "Ranged: its attacks are ranged",
			"stalwart" => "Stalwart: cannot be stunned or confused",
			"steady" => "Steady: needs two stunned/confused cards to be affected",
			"vulnerable" => "Vulnerable: discarded as soon as it is stunned or confused",
			"villainous" => "Villainous: is dealt a boost card when it activates",
			"patrol" => "Patrol: you cannot attack the villain while its scheme has threat",
			"quickstrike" => "Quickstrike: attacks immediately when it engages you",
			_ => kw,
		};
	}
}
