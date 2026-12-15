using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game;

public class ResourcePool : ComponentBase
{
	[Parameter]
	public int Physical { get; set; }

	[Parameter]
	public int Mental { get; set; }

	[Parameter]
	public int Energy { get; set; }

	[Parameter]
	public int Wild { get; set; }

	[Parameter]
	public bool IsCompact { get; set; }

	private int Total => Physical + Mental + Energy + Wild;

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "resource-pool " + (IsCompact ? "compact" : "expanded"));
		if (!IsCompact)
		{
			__builder.AddMarkupContent(2, "<h4 class=\"resource-title\">Resources Available</h4>");
		}
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "resource-icons");
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "resource-item physical " + ((Physical > 0) ? "available" : "empty"));
		__builder.AddAttribute(7, "title", "Physical");
		__builder.AddMarkupContent(8, "<span class=\"resource-icon\">\ud83d\udcaa</span>\n            ");
		__builder.OpenElement(9, "span");
		__builder.AddAttribute(10, "class", "resource-count");
		__builder.AddContent(11, Physical);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(12, "\n        \n        ");
		__builder.OpenElement(13, "div");
		__builder.AddAttribute(14, "class", "resource-item mental " + ((Mental > 0) ? "available" : "empty"));
		__builder.AddAttribute(15, "title", "Mental");
		__builder.AddMarkupContent(16, "<span class=\"resource-icon\">\ud83e\udde0</span>\n            ");
		__builder.OpenElement(17, "span");
		__builder.AddAttribute(18, "class", "resource-count");
		__builder.AddContent(19, Mental);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(20, "\n        \n        ");
		__builder.OpenElement(21, "div");
		__builder.AddAttribute(22, "class", "resource-item energy " + ((Energy > 0) ? "available" : "empty"));
		__builder.AddAttribute(23, "title", "Energy");
		__builder.AddMarkupContent(24, "<span class=\"resource-icon\">⚡</span>\n            ");
		__builder.OpenElement(25, "span");
		__builder.AddAttribute(26, "class", "resource-count");
		__builder.AddContent(27, Energy);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(28, "\n        \n        ");
		__builder.OpenElement(29, "div");
		__builder.AddAttribute(30, "class", "resource-item wild " + ((Wild > 0) ? "available" : "empty"));
		__builder.AddAttribute(31, "title", "Wild");
		__builder.AddMarkupContent(32, "<span class=\"resource-icon\">\ud83c\udf1f</span>\n            ");
		__builder.OpenElement(33, "span");
		__builder.AddAttribute(34, "class", "resource-count");
		__builder.AddContent(35, Wild);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		if (!IsCompact && Total > 0)
		{
			__builder.OpenElement(36, "div");
			__builder.AddAttribute(37, "class", "resource-total");
			__builder.AddMarkupContent(38, "\n            Total: ");
			__builder.OpenElement(39, "span");
			__builder.AddAttribute(40, "class", "total-value");
			__builder.AddContent(41, Total);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(42, "\n\n");
		__builder.AddMarkupContent(43, "<style>\n    .resource-pool {\n        background: linear-gradient(135deg, #1a237e 0%, #283593 100%);\n        border: 2px solid #3949ab;\n        border-radius: 10px;\n        padding: 10px;\n        box-shadow: 0 4px 15px rgba(0, 0, 0, 0.3);\n        transition: all 0.3s ease;\n    }\n    \n    .resource-pool.compact {\n        display: inline-block;\n        padding: 5px 10px;\n        border-radius: 20px;\n    }\n    \n    .resource-title {\n        color: white;\n        font-size: 0.9rem;\n        text-transform: uppercase;\n        letter-spacing: 1px;\n        margin: 0 0 10px 0;\n        text-align: center;\n    }\n    \n    .resource-icons {\n        display: flex;\n        gap: 10px;\n        justify-content: center;\n        align-items: center;\n    }\n    \n    .resource-pool.compact .resource-icons {\n        gap: 5px;\n    }\n    \n    .resource-item {\n        position: relative;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        justify-content: center;\n        width: 50px;\n        height: 50px;\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 50%;\n        border: 2px solid transparent;\n        transition: all 0.3s ease;\n    }\n    \n    .resource-pool.compact .resource-item {\n        width: 35px;\n        height: 35px;\n    }\n    \n    .resource-item.available {\n        animation: glow 2s infinite;\n    }\n    \n    .resource-item.empty {\n        opacity: 0.4;\n    }\n    \n    /* Resource type specific colors */\n    .resource-item.physical.available {\n        border-color: #f44336;\n        background: radial-gradient(circle, rgba(244, 67, 54, 0.3), rgba(0, 0, 0, 0.3));\n    }\n    \n    .resource-item.mental.available {\n        border-color: #2196f3;\n        background: radial-gradient(circle, rgba(33, 150, 243, 0.3), rgba(0, 0, 0, 0.3));\n    }\n    \n    .resource-item.energy.available {\n        border-color: var(--color-warning);\n        background: radial-gradient(circle, rgba(255, 193, 7, 0.3), rgba(0, 0, 0, 0.3));\n    }\n    \n    .resource-item.wild.available {\n        border-color: #43a047;\n        background: radial-gradient(circle, rgba(67, 160, 71, 0.3), rgba(0, 0, 0, 0.3));\n    }\n    \n    .resource-icon {\n        font-size: 1.5rem;\n        filter: drop-shadow(0 0 3px rgba(0, 0, 0, 0.5));\n    }\n    \n    .resource-pool.compact .resource-icon {\n        font-size: 1.1rem;\n    }\n    \n    .resource-count {\n        position: absolute;\n        bottom: -2px;\n        right: -2px;\n        background: white;\n        color: #1a237e;\n        border-radius: 50%;\n        width: 18px;\n        height: 18px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-weight: bold;\n        font-size: 0.75rem;\n        border: 1px solid #1a237e;\n        box-shadow: 0 1px 3px rgba(0, 0, 0, 0.3);\n    }\n    \n    .resource-pool.compact .resource-count {\n        width: 15px;\n        height: 15px;\n        font-size: 0.65rem;\n    }\n    \n    .resource-total {\n        text-align: center;\n        margin-top: 10px;\n        color: white;\n        font-size: 0.9rem;\n        padding-top: 10px;\n        border-top: 1px solid rgba(255, 255, 255, 0.2);\n    }\n    \n    .total-value {\n        font-weight: bold;\n        font-size: 1.1rem;\n        color: var(--color-warning);\n    }\n    \n    @keyframes glow {\n        0%, 100% {\n            box-shadow: 0 0 5px currentColor;\n        }\n        50% {\n            box-shadow: 0 0 15px currentColor;\n        }\n    }\n    \n    /* Hover effects */\n    .resource-item.available:hover {\n        transform: scale(1.1);\n        box-shadow: 0 0 20px currentColor;\n    }\n    \n    @media (max-width: 768px) {\n        .resource-pool.expanded {\n            padding: 8px;\n        }\n        \n        .resource-item {\n            width: 40px;\n            height: 40px;\n        }\n        \n        .resource-icon {\n            font-size: 1.2rem;\n        }\n    }\n</style>");
	}
}
