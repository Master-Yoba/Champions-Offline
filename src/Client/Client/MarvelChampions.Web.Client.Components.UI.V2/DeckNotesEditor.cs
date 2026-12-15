using System.Collections.Generic;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class DeckNotesEditor : ComponentBase
{
	private ElementReference _box;

	[Parameter]
	public string Notes { get; set; } = "";

	[Parameter]
	public bool Saving { get; set; }

	[Parameter]
	public EventCallback<string> OnSave { get; set; }

	[Parameter]
	public EventCallback OnCancel { get; set; }

	private string Draft { get; set; } = "";

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "notesedit");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "notesedit__bar");
		__builder.AddAttribute(4, "role", "toolbar");
		__builder.AddAttribute(5, "aria-label", "Format the notes");
		__builder.OpenElement(6, "button");
		__builder.AddAttribute(7, "type", "button");
		__builder.AddAttribute(8, "title", "Bold");
		__builder.AddAttribute(9, "aria-label", "Bold");
		__builder.AddAttribute(10, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Mark("**")));
		__builder.AddMarkupContent(11, "<b>B</b>");
		__builder.CloseElement();
		__builder.AddMarkupContent(12, "\n        ");
		__builder.OpenElement(13, "button");
		__builder.AddAttribute(14, "type", "button");
		__builder.AddAttribute(15, "title", "Italic");
		__builder.AddAttribute(16, "aria-label", "Italic");
		__builder.AddAttribute(17, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Mark("*")));
		__builder.AddMarkupContent(18, "<i>I</i>");
		__builder.CloseElement();
		__builder.AddMarkupContent(19, "\n        ");
		__builder.OpenElement(20, "button");
		__builder.AddAttribute(21, "type", "button");
		__builder.AddAttribute(22, "title", "Underline");
		__builder.AddAttribute(23, "aria-label", "Underline");
		__builder.AddAttribute(24, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Mark("__")));
		__builder.AddMarkupContent(25, "<u>U</u>");
		__builder.CloseElement();
		__builder.AddMarkupContent(26, "\n        ");
		__builder.OpenElement(27, "button");
		__builder.AddAttribute(28, "type", "button");
		__builder.AddAttribute(29, "title", "Heading");
		__builder.AddAttribute(30, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Prefix("# ")));
		__builder.AddContent(31, "Heading");
		__builder.CloseElement();
		__builder.AddMarkupContent(32, "\n        ");
		__builder.OpenElement(33, "button");
		__builder.AddAttribute(34, "type", "button");
		__builder.AddAttribute(35, "title", "Bullet list");
		__builder.AddAttribute(36, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Prefix("- ")));
		__builder.AddContent(37, "List");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(38, "\n    ");
		__builder.AddMarkupContent(39, "<label class=\"notesedit__sr\" for=\"sd-notes\">Notes on how this deck plays</label>\n    ");
		__builder.OpenElement(40, "textarea");
		__builder.AddAttribute(41, "id", "sd-notes");
		__builder.AddAttribute(42, "class", "notesedit__text");
		__builder.AddAttribute(43, "rows", "12");
		__builder.AddAttribute(44, "maxlength", 5000);
		__builder.AddAttribute(45, "placeholder", "What to mulligan for, which villains it handles, what to swap in for a harder scenario.");
		__builder.AddAttribute(46, "value", BindConverter.FormatValue(Draft));
		__builder.AddAttribute(47, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			Draft = __value;
		}, Draft));
		__builder.SetUpdatesAttributeName("value");
		__builder.AddElementReferenceCapture(48, (ElementReference __value) =>
		{
			_box = __value;
		});
		__builder.CloseElement();
		__builder.AddMarkupContent(49, "\n    ");
		__builder.AddMarkupContent(50, "<p class=\"notesedit__help\">**bold**, *italic*, __underline__. Start a line with # for a heading or - for a bullet.</p>");
		List<DeckNotes.Block> list = DeckNotes.Parse(Draft);
		if (list != null && list.Count > 0)
		{
			__builder.OpenElement(51, "div");
			__builder.AddAttribute(52, "class", "notesedit__preview");
			__builder.AddMarkupContent(53, "<h3 class=\"notesedit__label\">How it will look</h3>\n            ");
			__builder.OpenComponent<DeckNotesView>(54);
			__builder.AddComponentParameter(55, "Text", RuntimeHelpers.TypeCheck(Draft));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.OpenElement(56, "div");
		__builder.AddAttribute(57, "class", "notesedit__acts");
		__builder.OpenElement(58, "span");
		__builder.AddAttribute(59, "class", "t-tiny t-ink-3");
		__builder.AddContent(60, Draft.Length.ToString("N0"));
		__builder.AddContent(61, " / ");
		__builder.AddContent(62, 5000.ToString("N0"));
		__builder.CloseElement();
		__builder.AddMarkupContent(63, "\n        ");
		__builder.OpenComponent<Button>(64);
		__builder.AddComponentParameter(65, "Weight", "quiet");
		__builder.AddComponentParameter(66, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnCancel)));
		__builder.AddAttribute(67, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(68, "Cancel");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(69, "\n        ");
		__builder.OpenComponent<Button>(70);
		__builder.AddComponentParameter(71, "Weight", "primary");
		__builder.AddComponentParameter(72, "Disabled", RuntimeHelpers.TypeCheck(Saving));
		__builder.AddComponentParameter(73, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnSave.InvokeAsync(Draft))));
		__builder.AddAttribute(74, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(75, Saving ? "Saving…" : "Save notes");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override void OnInitialized()
	{
		Draft = Notes ?? "";
	}

	private Task Mark(string mark)
	{
		return Edit("mcUi.wrapSelection", mark);
	}

	private Task Prefix(string prefix)
	{
		return Edit("mcUi.prefixLines", prefix);
	}

	private async Task Edit(string function, string mark)
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(JS, function, new object[2] { _box, mark });
			if (text != null)
			{
				Draft = text;
			}
		}
		catch
		{
		}
	}
}
