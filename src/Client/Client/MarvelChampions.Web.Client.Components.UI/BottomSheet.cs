using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.UI;

public class BottomSheet : ComponentBase
{
	[Parameter]
	public bool IsOpen { get; set; }

	[Parameter]
	public EventCallback<bool> IsOpenChanged { get; set; }

	[Parameter]
	public string Snap { get; set; } = "half";

	[Parameter]
	public EventCallback<string> SnapChanged { get; set; }

	[Parameter]
	public string? Title { get; set; }

	[Parameter]
	public bool Dismissible { get; set; } = true;

	[Parameter]
	public bool DismissOnBackdrop { get; set; } = true;

	[Parameter]
	public string? CssClass { get; set; }

	[Parameter]
	public RenderFragment? HeaderContent { get; set; }

	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	[Parameter]
	public RenderFragment? FooterContent { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (IsOpen)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "bottom-sheet-backdrop " + ((Snap == "full") ? "visible" : ""));
			__builder.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)HandleBackdropClick));
			__builder.AddAttribute(3, "aria-hidden", "true");
			__builder.CloseElement();
			__builder.AddMarkupContent(4, "\n    ");
			__builder.OpenElement(5, "aside");
			__builder.AddAttribute(6, "class", "bottom-sheet snap-" + Snap + " " + CssClass);
			__builder.AddAttribute(7, "role", "dialog");
			__builder.AddAttribute(8, "aria-modal", "true");
			__builder.AddAttribute(9, "aria-label", Title);
			__builder.OpenElement(10, "div");
			__builder.AddAttribute(11, "class", "bottom-sheet__grip-zone");
			__builder.AddAttribute(12, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)CycleSnap));
			__builder.AddAttribute(13, "title", "Drag or tap to resize");
			__builder.AddMarkupContent(14, "<div class=\"bottom-sheet__grip\" aria-hidden=\"true\"></div>");
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(Title) || HeaderContent != null)
			{
				__builder.OpenElement(15, "header");
				__builder.AddAttribute(16, "class", "bottom-sheet__header");
				if (!string.IsNullOrEmpty(Title))
				{
					__builder.OpenElement(17, "h3");
					__builder.AddAttribute(18, "class", "bottom-sheet__title");
					__builder.AddContent(19, Title);
					__builder.CloseElement();
				}
				if (HeaderContent != null)
				{
					__builder.AddContent(20, HeaderContent);
				}
				if (Dismissible)
				{
					__builder.OpenElement(21, "button");
					__builder.AddAttribute(22, "type", "button");
					__builder.AddAttribute(23, "class", "bottom-sheet__close");
					__builder.AddAttribute(24, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
					__builder.AddAttribute(25, "aria-label", "Close");
					__builder.OpenComponent<Icon>(26);
					__builder.AddComponentParameter(27, "Name", "x");
					__builder.AddComponentParameter(28, "Size", RuntimeHelpers.TypeCheck(18));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.OpenElement(29, "div");
			__builder.AddAttribute(30, "class", "bottom-sheet__body");
			__builder.AddContent(31, ChildContent);
			__builder.CloseElement();
			if (FooterContent != null)
			{
				__builder.OpenElement(32, "footer");
				__builder.AddAttribute(33, "class", "bottom-sheet__footer");
				__builder.AddContent(34, FooterContent);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(35, "<style>\n    .bottom-sheet-backdrop {\n        position: fixed;\n        inset: 0;\n        background: rgba(0, 0, 0, 0.55);\n        z-index: 1199;\n        opacity: 0;\n        pointer-events: none;\n        transition: opacity var(--dur-base) var(--ease-out);\n    }\n\n    .bottom-sheet-backdrop.visible {\n        opacity: 1;\n        pointer-events: auto;\n    }\n\n    .bottom-sheet {\n        position: fixed;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        z-index: 1200;\n        background: var(--surface-raised);\n        color: var(--text-primary);\n        border-top-left-radius: 16px;\n        border-top-right-radius: 16px;\n        box-shadow: var(--elev-sheet);\n        display: flex;\n        flex-direction: column;\n        overflow: hidden;\n        padding-bottom: var(--safe-bottom, 0px);\n        transform: translateY(0);\n        transition: max-height var(--dur-slow) var(--ease-out),\n                    transform var(--dur-slow) var(--ease-out);\n        animation: bottom-sheet-in var(--dur-slow) var(--ease-out);\n        font-family: var(--font-system);\n    }\n\n    .bottom-sheet.snap-peek { max-height: 120px; }\n    .bottom-sheet.snap-half { max-height: 55vh; }\n    .bottom-sheet.snap-full { max-height: 92vh; }\n\n    @keyframes bottom-sheet-in {\n        from { transform: translateY(100%); }\n        to   { transform: translateY(0); }\n    }\n\n    .bottom-sheet__grip-zone {\n        flex-shrink: 0;\n        padding: 8px 0 4px;\n        cursor: pointer;\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        min-height: 22px;\n        touch-action: pan-y;\n    }\n\n    .bottom-sheet__grip {\n        width: 44px;\n        height: 4px;\n        border-radius: 2px;\n        background: rgba(255, 255, 255, 0.22);\n    }\n\n    .bottom-sheet__header {\n        flex-shrink: 0;\n        display: flex;\n        align-items: center;\n        gap: 12px;\n        padding: 6px 16px 12px;\n        border-bottom: var(--hairline);\n        position: relative;\n    }\n\n    .bottom-sheet__title {\n        flex: 1;\n        margin: 0;\n        font-size: var(--fs-17);\n        font-weight: var(--fw-semibold);\n        color: var(--text-primary);\n        letter-spacing: -0.01em;\n    }\n\n    .bottom-sheet__close {\n        flex-shrink: 0;\n        width: 32px;\n        height: 32px;\n        border: none;\n        background: transparent;\n        color: var(--text-secondary);\n        border-radius: var(--radius-sm);\n        display: inline-flex;\n        align-items: center;\n        justify-content: center;\n        cursor: pointer;\n        transition: background var(--dur-fast) var(--ease-out),\n                    color var(--dur-fast) var(--ease-out);\n    }\n\n    .bottom-sheet__close:hover {\n        background: var(--surface-hover);\n        color: var(--text-primary);\n    }\n\n    .bottom-sheet__body {\n        flex: 1;\n        overflow-y: auto;\n        -webkit-overflow-scrolling: touch;\n        padding: 12px 16px;\n    }\n\n    .bottom-sheet__footer {\n        flex-shrink: 0;\n        padding: 12px 16px calc(12px + var(--safe-bottom, 0px));\n        border-top: var(--hairline);\n        background: var(--surface-raised);\n        display: flex;\n        gap: 8px;\n        align-items: center;\n        justify-content: flex-end;\n    }\n</style>");
	}

	private async Task Close()
	{
		if (IsOpenChanged.HasDelegate)
		{
			await IsOpenChanged.InvokeAsync(arg: false);
		}
	}

	private async Task HandleBackdropClick()
	{
		if (DismissOnBackdrop && Dismissible)
		{
			await Close();
		}
	}

	private async Task CycleSnap()
	{
		string arg = (Snap = Snap switch
		{
			"peek" => "half",
			"half" => "full",
			"full" => "peek",
			_ => "half",
		});
		if (SnapChanged.HasDelegate)
		{
			await SnapChanged.InvokeAsync(arg);
		}
	}
}
