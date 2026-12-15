using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI;

public class Icon : ComponentBase
{
	[Parameter]
	public string Name { get; set; } = "";

	[Parameter]
	public int Size { get; set; } = 16;

	[Parameter]
	public string? CssClass { get; set; }

	[Parameter]
	public string? Label { get; set; }

	[Parameter]
	public string Fill { get; set; } = "none";

	private double StrokeWidth
	{
		get
		{
			if (Size > 14)
			{
				if (Size > 24)
				{
					return 1.75;
				}
				return 2.0;
			}
			return 2.25;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "svg");
		__builder.AddAttribute(1, "width", Size);
		__builder.AddAttribute(2, "height", Size);
		__builder.AddAttribute(3, "viewBox", "0 0 24 24");
		__builder.AddAttribute(4, "fill", Fill);
		__builder.AddAttribute(5, "stroke", "currentColor");
		__builder.AddAttribute(6, "stroke-width", StrokeWidth);
		__builder.AddAttribute(7, "stroke-linecap", "round");
		__builder.AddAttribute(8, "stroke-linejoin", "round");
		__builder.AddAttribute(9, "class", ("icon icon-" + Name + " " + CssClass).Trim());
		__builder.AddAttribute(10, "aria-hidden", string.IsNullOrEmpty(Label) ? "true" : "false");
		__builder.AddAttribute(11, "role", string.IsNullOrEmpty(Label) ? "presentation" : "img");
		__builder.AddAttribute(12, "aria-label", Label);
		switch (Name)
		{
		case "swords":
			__builder.AddMarkupContent(13, "<polyline points=\"14.5 17.5 3 6 3 3 6 3 17.5 14.5\"></polyline>\n            <line x1=\"13\" y1=\"19\" x2=\"19\" y2=\"13\"></line>\n            <line x1=\"16\" y1=\"16\" x2=\"20\" y2=\"20\"></line>\n            <line x1=\"19\" y1=\"21\" x2=\"21\" y2=\"19\"></line>\n            <polyline points=\"14.5 6.5 18 3 21 3 21 6 17.5 9.5\"></polyline>\n            <line x1=\"5\" y1=\"14\" x2=\"9\" y2=\"18\"></line>\n            <line x1=\"7\" y1=\"17\" x2=\"4\" y2=\"20\"></line>\n            <line x1=\"3\" y1=\"19\" x2=\"5\" y2=\"21\"></line>");
			break;
		case "crosshair":
			__builder.AddMarkupContent(14, "<circle cx=\"12\" cy=\"12\" r=\"10\"></circle>\n            <line x1=\"22\" y1=\"12\" x2=\"18\" y2=\"12\"></line>\n            <line x1=\"6\" y1=\"12\" x2=\"2\" y2=\"12\"></line>\n            <line x1=\"12\" y1=\"6\" x2=\"12\" y2=\"2\"></line>\n            <line x1=\"12\" y1=\"22\" x2=\"12\" y2=\"18\"></line>");
			break;
		case "target":
			__builder.AddMarkupContent(15, "<circle cx=\"12\" cy=\"12\" r=\"10\"></circle>\n            <circle cx=\"12\" cy=\"12\" r=\"6\"></circle>\n            <circle cx=\"12\" cy=\"12\" r=\"2\"></circle>");
			break;
		case "shield":
			__builder.AddMarkupContent(16, "<path d=\"M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z\"></path>");
			break;
		case "shield-check":
			__builder.AddMarkupContent(17, "<path d=\"M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z\"></path>\n            <path d=\"M9 12l2 2 4-4\"></path>");
			break;
		case "zap":
			__builder.AddMarkupContent(18, "<polygon points=\"13 2 3 14 12 14 11 22 21 10 12 10 13 2\"></polygon>");
			break;
		case "zap-off":
			__builder.AddMarkupContent(19, "<polyline points=\"12.41 6.75 13 2 10.57 4.92\"></polyline>\n            <polyline points=\"18.57 12.91 21 10 15.66 10\"></polyline>\n            <polyline points=\"8 8 3 14 12 14 11 22 16 16\"></polyline>\n            <line x1=\"1\" y1=\"1\" x2=\"23\" y2=\"23\"></line>");
			break;
		case "layers":
			__builder.AddMarkupContent(20, "<polygon points=\"12 2 2 7 12 12 22 7 12 2\"></polygon>\n            <polyline points=\"2 17 12 22 22 17\"></polyline>\n            <polyline points=\"2 12 12 17 22 12\"></polyline>");
			break;
		case "heart":
			__builder.AddMarkupContent(21, "<path d=\"M20.84 4.61a5.5 5.5 0 0 0-7.78 0L12 5.67l-1.06-1.06a5.5 5.5 0 0 0-7.78 7.78l1.06 1.06L12 21.23l7.78-7.78 1.06-1.06a5.5 5.5 0 0 0 0-7.78z\"></path>");
			break;
		case "search":
			__builder.AddMarkupContent(22, "<circle cx=\"11\" cy=\"11\" r=\"8\"></circle>\n            <line x1=\"21\" y1=\"21\" x2=\"16.65\" y2=\"16.65\"></line>");
			break;
		case "play":
			__builder.AddMarkupContent(23, "<polygon points=\"5 3 19 12 5 21 5 3\" fill=\"currentColor\" stroke=\"currentColor\"></polygon>");
			break;
		case "sparkles":
			__builder.AddMarkupContent(24, "<path d=\"M12 3l1.9 5.3L19 10l-5.1 1.7L12 17l-1.9-5.3L5 10l5.1-1.7L12 3z\"></path>\n            <path d=\"M19 17l.6 1.7L21 19l-1.4.7-.6 1.7-.6-1.7L17 19l1.4-.3z\"></path>");
			break;
		case "rotate-cw":
			__builder.AddMarkupContent(25, "<polyline points=\"23 4 23 10 17 10\"></polyline>\n            <path d=\"M20.49 15a9 9 0 1 1-2.12-9.36L23 10\"></path>");
			break;
		case "circle-help":
			__builder.AddMarkupContent(26, "<circle cx=\"12\" cy=\"12\" r=\"10\"></circle>\n            <path d=\"M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3\"></path>\n            <line x1=\"12\" y1=\"17\" x2=\"12.01\" y2=\"17\"></line>");
			break;
		case "moon":
			__builder.AddMarkupContent(27, "<path d=\"M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z\"></path>");
			break;
		case "pause":
			__builder.AddMarkupContent(28, "<rect x=\"6\" y=\"4\" width=\"4\" height=\"16\" rx=\"1\"></rect>\n            <rect x=\"14\" y=\"4\" width=\"4\" height=\"16\" rx=\"1\"></rect>");
			break;
		case "arrow-down":
			__builder.AddMarkupContent(29, "<line x1=\"12\" y1=\"5\" x2=\"12\" y2=\"19\"></line>\n            <polyline points=\"19 12 12 19 5 12\"></polyline>");
			break;
		case "arrow-up":
			__builder.AddMarkupContent(30, "<line x1=\"12\" y1=\"19\" x2=\"12\" y2=\"5\"></line>\n            <polyline points=\"5 12 12 5 19 12\"></polyline>");
			break;
		case "trending-down":
			__builder.AddMarkupContent(31, "<polyline points=\"23 18 13.5 8.5 8.5 13.5 1 6\"></polyline>\n            <polyline points=\"17 18 23 18 23 12\"></polyline>");
			break;
		case "trending-up":
			__builder.AddMarkupContent(32, "<polyline points=\"23 6 13.5 15.5 8.5 10.5 1 18\"></polyline>\n            <polyline points=\"17 6 23 6 23 12\"></polyline>");
			break;
		case "alert-triangle":
			__builder.AddMarkupContent(33, "<path d=\"M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z\"></path>\n            <line x1=\"12\" y1=\"9\" x2=\"12\" y2=\"13\"></line>\n            <line x1=\"12\" y1=\"17\" x2=\"12.01\" y2=\"17\"></line>");
			break;
		case "skull":
			__builder.AddMarkupContent(34, "<circle cx=\"9\" cy=\"12\" r=\"1\"></circle>\n            <circle cx=\"15\" cy=\"12\" r=\"1\"></circle>\n            <path d=\"M8 20v2h8v-2\"></path>\n            <path d=\"M12.5 17l-.5-1-.5 1h1z\"></path>\n            <path d=\"M16 20a2 2 0 0 0 1.56-3.25 8 8 0 1 0-11.12 0A2 2 0 0 0 8 20\"></path>");
			break;
		case "inbox":
			__builder.AddMarkupContent(35, "<polyline points=\"22 12 16 12 14 15 10 15 8 12 2 12\"></polyline>\n            <path d=\"M5.45 5.11L2 12v6a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-6l-3.45-6.89A2 2 0 0 0 16.76 4H7.24a2 2 0 0 0-1.79 1.11z\"></path>");
			break;
		case "mail":
			__builder.AddMarkupContent(36, "<path d=\"M4 4h16c1.1 0 2 .9 2 2v12c0 1.1-.9 2-2 2H4c-1.1 0-2-.9-2-2V6c0-1.1.9-2 2-2z\"></path>\n            <polyline points=\"22,6 12,13 2,6\"></polyline>");
			break;
		case "gauge":
			__builder.AddMarkupContent(37, "<path d=\"M12 14l4-4\"></path>\n            <path d=\"M3.34 19a10 10 0 1 1 17.32 0\"></path>");
			break;
		case "check":
			__builder.AddMarkupContent(38, "<polyline points=\"20 6 9 17 4 12\"></polyline>");
			break;
		case "x":
			__builder.AddMarkupContent(39, "<line x1=\"18\" y1=\"6\" x2=\"6\" y2=\"18\"></line>\n            <line x1=\"6\" y1=\"6\" x2=\"18\" y2=\"18\"></line>");
			break;
		case "plus":
			__builder.AddMarkupContent(40, "<line x1=\"12\" y1=\"5\" x2=\"12\" y2=\"19\"></line>\n            <line x1=\"5\" y1=\"12\" x2=\"19\" y2=\"12\"></line>");
			break;
		case "minus":
			__builder.AddMarkupContent(41, "<line x1=\"5\" y1=\"12\" x2=\"19\" y2=\"12\"></line>");
			break;
		case "chevron-up":
			__builder.AddMarkupContent(42, "<polyline points=\"18 15 12 9 6 15\"></polyline>");
			break;
		case "chevron-down":
			__builder.AddMarkupContent(43, "<polyline points=\"6 9 12 15 18 9\"></polyline>");
			break;
		case "more-horizontal":
			__builder.AddMarkupContent(44, "<circle cx=\"12\" cy=\"12\" r=\"1\"></circle>\n            <circle cx=\"19\" cy=\"12\" r=\"1\"></circle>\n            <circle cx=\"5\" cy=\"12\" r=\"1\"></circle>");
			break;
		case "undo-2":
			__builder.AddMarkupContent(45, "<path d=\"M9 14 4 9l5-5\"></path>\n            <path d=\"M4 9h10.5a5.5 5.5 0 0 1 5.5 5.5v0a5.5 5.5 0 0 1-5.5 5.5H11\"></path>");
			break;
		case "wrench":
			__builder.AddMarkupContent(46, "<path d=\"M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z\"></path>");
			break;
		case "skip-forward":
			__builder.AddMarkupContent(47, "<polygon points=\"5 4 15 12 5 20 5 4\"></polygon>\n            <line x1=\"19\" y1=\"5\" x2=\"19\" y2=\"19\"></line>");
			break;
		case "list":
			__builder.AddMarkupContent(48, "<line x1=\"8\" y1=\"6\" x2=\"21\" y2=\"6\"></line>\n            <line x1=\"8\" y1=\"12\" x2=\"21\" y2=\"12\"></line>\n            <line x1=\"8\" y1=\"18\" x2=\"21\" y2=\"18\"></line>\n            <line x1=\"3\" y1=\"6\" x2=\"3.01\" y2=\"6\"></line>\n            <line x1=\"3\" y1=\"12\" x2=\"3.01\" y2=\"12\"></line>\n            <line x1=\"3\" y1=\"18\" x2=\"3.01\" y2=\"18\"></line>");
			break;
		case "flag":
			__builder.AddMarkupContent(49, "<path d=\"M4 15s1-1 4-1 5 2 8 2 4-1 4-1V3s-1 1-4 1-5-2-8-2-4 1-4 1z\"></path>\n            <line x1=\"4\" y1=\"22\" x2=\"4\" y2=\"15\"></line>");
			break;
		case "book-open":
			__builder.AddMarkupContent(50, "<path d=\"M12 7v14\"></path>\n            <path d=\"M3 18a1 1 0 0 1-1-1V4a1 1 0 0 1 1-1h5a4 4 0 0 1 4 4 4 4 0 0 1 4-4h5a1 1 0 0 1 1 1v13a1 1 0 0 1-1 1h-6a3 3 0 0 0-3 3 3 3 0 0 0-3-3z\"></path>");
			break;
		case "flask-conical":
			__builder.AddMarkupContent(51, "<path d=\"M10 2v7.527a2 2 0 0 1-.211.896L4.72 20.55a1 1 0 0 0 .9 1.45h12.76a1 1 0 0 0 .9-1.45l-5.069-10.127A2 2 0 0 1 14 9.527V2\"></path>\n            <path d=\"M8.5 2h7\"></path>\n            <path d=\"M7 16h10\"></path>");
			break;
		case "star":
			__builder.AddMarkupContent(52, "<polygon points=\"12 2 15.09 8.26 22 9.27 17 14.14 18.18 21.02 12 17.77 5.82 21.02 7 14.14 2 9.27 8.91 8.26 12 2\"></polygon>");
			break;
		case "stars":
			__builder.AddMarkupContent(53, "<path d=\"M9 2.5 C9 7.375 10.625 9 15.5 9 C10.625 9 9 10.625 9 15.5 C9 10.625 7.375 9 2.5 9 C7.375 9 9 7.375 9 2.5 Z\"></path>\n            <path d=\"M17 12 C17 15 18 16 21 16 C18 16 17 17 17 20 C17 17 16 16 13 16 C16 16 17 15 17 12 Z\"></path>");
			break;
		case "spiral":
			__builder.AddMarkupContent(54, "<path d=\"M12 12 A2 2 0 0 1 12 8 A4.5 4.5 0 0 0 12 17 A7 7 0 0 1 12 3 A9.5 9.5 0 0 0 12 22\"></path>");
			break;
		default:
			__builder.AddMarkupContent(55, "<circle cx=\"12\" cy=\"12\" r=\"10\"></circle>\n            <line x1=\"12\" y1=\"8\" x2=\"12\" y2=\"12\"></line>\n            <line x1=\"12\" y1=\"16\" x2=\"12.01\" y2=\"16\"></line>");
			break;
		}
		__builder.CloseElement();
	}
}
