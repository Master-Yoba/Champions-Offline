using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI;

public class TokenBadge : ComponentBase
{
	[Parameter]
	public string? Icon { get; set; }

	[Parameter]
	public int? Count { get; set; }

	[Parameter]
	public string? Label { get; set; }

	[Parameter]
	public string? Tooltip { get; set; }

	[Parameter]
	public bool ShowPlus { get; set; }

	[Parameter]
	public string Variant { get; set; } = "generic";

	private string FormattedCount
	{
		get
		{
			string text;
			if (!ShowPlus || !Count.HasValue || Count.Value <= 0)
			{
				text = Count?.ToString();
				if (text == null)
				{
					return "";
				}
			}
			else
			{
				text = $"+{Count.Value}";
			}
			return text;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "span");
		__builder.AddAttribute(1, "class", "token-badge token-badge--" + Variant);
		__builder.AddAttribute(2, "title", Tooltip);
		if (!string.IsNullOrEmpty(Icon))
		{
			__builder.OpenComponent<Icon>(3);
			__builder.AddComponentParameter(4, "Name", RuntimeHelpers.TypeCheck(Icon));
			__builder.AddComponentParameter(5, "Size", RuntimeHelpers.TypeCheck(13));
			__builder.CloseComponent();
		}
		if (Count.HasValue)
		{
			__builder.OpenElement(6, "span");
			__builder.AddAttribute(7, "class", "token-badge__count");
			__builder.AddContent(8, FormattedCount);
			__builder.CloseElement();
		}
		if (!string.IsNullOrEmpty(Label))
		{
			__builder.OpenElement(9, "span");
			__builder.AddAttribute(10, "class", "token-badge__label");
			__builder.AddContent(11, Label);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(12, "\n\n\n");
		__builder.AddMarkupContent(13, "<style>\n    .token-badge {\n        display: inline-flex;\n        align-items: center;\n        gap: 4px;\n        padding: 3px 8px;\n        border-radius: var(--radius-pill);\n        font-size: var(--fs-12);\n        font-weight: var(--fw-semibold);\n        line-height: 1;\n        white-space: nowrap;\n        background: rgba(0, 0, 0, 0.55);\n        backdrop-filter: blur(6px);\n        -webkit-backdrop-filter: blur(6px);\n        color: var(--text-primary);\n        box-shadow: var(--elev-1);\n        user-select: none;\n    }\n\n    .token-badge__count {\n        font-variant-numeric: tabular-nums;\n    }\n\n    .token-badge__label {\n        font-size: 0.6875rem;\n        text-transform: uppercase;\n        letter-spacing: 0.04em;\n        color: var(--text-secondary);\n    }\n\n    /* Variant tints — colored icon + matching outer ring on dark chip. */\n    .token-badge--damage       { color: var(--color-danger);   box-shadow: var(--elev-1), 0 0 0 1px var(--color-danger-border); }\n    .token-badge--threat       { color: var(--threat);         box-shadow: var(--elev-1), 0 0 0 1px var(--color-purple-border); }\n    .token-badge--acceleration { color: var(--acceleration);   box-shadow: var(--elev-1), 0 0 0 1px var(--color-warning-border); }\n    .token-badge--boost        { color: var(--color-info);     box-shadow: var(--elev-1), 0 0 0 1px var(--color-info-border); }\n    .token-badge--info         { color: var(--color-info);     box-shadow: var(--elev-1), 0 0 0 1px var(--color-info-border); }\n    .token-badge--warning      { color: var(--color-warning);  box-shadow: var(--elev-1), 0 0 0 1px var(--color-warning-border); }\n    .token-badge--success      { color: var(--color-success);  box-shadow: var(--elev-1), 0 0 0 1px var(--color-success-border); }\n    .token-badge--danger       { color: var(--color-danger);   box-shadow: var(--elev-1), 0 0 0 1px var(--color-danger-border); }\n    .token-badge--generic      { color: var(--text-primary);   box-shadow: var(--elev-1); }\n</style>");
	}
}
