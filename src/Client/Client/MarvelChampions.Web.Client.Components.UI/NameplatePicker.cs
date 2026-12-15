using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.UI;

public class NameplatePicker : ComponentBase
{
	private string _worn = "";

	private bool _hidden;

	private NameplateDynamic _dynamic;

	private bool _saving;

	private string? _error;

	private string _filter = "";

	private MyNameplatesDto? _seen;

	private static readonly (NameplateDynamic Mode, string Label)[] DynamicChoices = new (NameplateDynamic, string)[3]
	{
		(NameplateDynamic.Hero, "Show my title for the hero I'm playing"),
		(NameplateDynamic.Villain, "Show my title for the villain I'm facing"),
		(NameplateDynamic.Off, "Always show the title I picked")
	};

	[Parameter]
	[EditorRequired]
	public MyNameplatesDto Data { get; set; } = new MyNameplatesDto();

	[Parameter]
	public EventCallback<(string Worn, bool Hidden)> OnChanged { get; set; }

	private List<NameplateTitleDto> Shown => Data.Titles.Where((NameplateTitleDto t) => string.IsNullOrWhiteSpace(_filter) || t.Title.Contains(_filter, StringComparison.OrdinalIgnoreCase) || t.Source.Contains(_filter, StringComparison.OrdinalIgnoreCase)).OrderBy((NameplateTitleDto t) => t.Source, StringComparer.CurrentCultureIgnoreCase).ToList();

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "nppick");
		if (Data.Titles.Count == 0)
		{
			__builder.AddMarkupContent(2, "<p class=\"nppick__muted\">No titles yet. Win a game to earn your first.</p>");
		}
		else
		{
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "nppick__bar");
			if (Data.Titles.Count > 12)
			{
				__builder.OpenElement(5, "input");
				__builder.AddAttribute(6, "class", "field__input nppick__filter");
				__builder.AddAttribute(7, "type", "search");
				__builder.AddAttribute(8, "placeholder", "Filter by title, hero or villain");
				__builder.AddAttribute(9, "aria-label", "Filter titles");
				__builder.AddAttribute(10, "value", _filter);
				__builder.AddAttribute(11, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					_filter = e.Value?.ToString() ?? string.Empty;
				}));
				__builder.CloseElement();
			}
			__builder.OpenElement(12, "button");
			__builder.AddAttribute(13, "type", "button");
			__builder.AddAttribute(14, "class", "nppick__chip nppick__chip--none " + (string.IsNullOrEmpty(_worn) ? "is-worn" : ""));
			__builder.AddAttribute(15, "aria-pressed", string.IsNullOrEmpty(_worn));
			__builder.AddAttribute(16, "disabled", _saving);
			__builder.AddAttribute(17, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SaveAsync(string.Empty, _hidden)));
			__builder.AddMarkupContent(18, "<span class=\"nppick__title\">Wear no title</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(19, "\n            ");
			__builder.OpenElement(20, "span");
			__builder.AddAttribute(21, "class", "nppick__status");
			__builder.AddAttribute(22, "role", "status");
			__builder.AddAttribute(23, "aria-live", "polite");
			if (!string.IsNullOrEmpty(_error))
			{
				__builder.OpenElement(24, "span");
				__builder.AddAttribute(25, "class", "nppick__error");
				__builder.AddContent(26, _error);
				__builder.CloseElement();
			}
			else if (_saving)
			{
				__builder.AddMarkupContent(27, "<span class=\"nppick__muted\">Saving…</span>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(28, "div");
			__builder.AddAttribute(29, "class", "nppick__scroll");
			__builder.AddAttribute(30, "role", "radiogroup");
			__builder.AddAttribute(31, "aria-label", "Title you wear");
			foreach (IGrouping<int, NameplateTitleDto> item3 in from t in Shown
				group t by t.Tier into g
				orderby g.Key descending
				select g)
			{
				__builder.OpenElement(32, "h4");
				__builder.AddAttribute(33, "class", "nppick__group np-tier--" + NameplateTiers.Css(item3.Key));
				__builder.AddContent(34, NameplateTiers.Name(item3.Key));
				__builder.AddContent(35, " ");
				__builder.OpenElement(36, "span");
				__builder.AddAttribute(37, "class", "nppick__count");
				__builder.AddContent(38, item3.Count());
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(39, "\n                ");
				__builder.OpenElement(40, "div");
				__builder.AddAttribute(41, "class", "nppick__chips");
				foreach (NameplateTitleDto item4 in item3)
				{
					NameplateTitleDto title = item4;
					bool flag = title.Id == _worn;
					__builder.OpenElement(42, "button");
					__builder.AddAttribute(43, "type", "button");
					__builder.AddAttribute(44, "role", "radio");
					__builder.AddAttribute(45, "aria-checked", flag);
					__builder.AddAttribute(46, "class", "nppick__chip np-tier--" + NameplateTiers.Css(title.Tier) + " " + (flag ? "is-worn" : ""));
					__builder.AddAttribute(47, "title", NameplateTiers.Name(title.Tier) + ", earned " + NameplateTiers.Against(title.Kind, title.Source) + ((title.HeldBy > 0.0) ? (". Held by " + NameplateTiers.Share(title.HeldBy) + " of players.") : ""));
					__builder.AddAttribute(48, "disabled", _saving);
					__builder.AddAttribute(49, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SaveAsync(title.Id, _hidden)));
					__builder.OpenElement(50, "span");
					__builder.AddAttribute(51, "class", "nppick__title");
					__builder.AddContent(52, title.Title);
					__builder.CloseElement();
					__builder.AddMarkupContent(53, "\n                            ");
					__builder.OpenElement(54, "span");
					__builder.AddAttribute(55, "class", "nppick__source");
					__builder.AddContent(56, (title.Kind == "hero") ? "with" : "vs");
					__builder.AddContent(57, " ");
					__builder.AddContent(58, title.Source);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (Shown.Count == 0)
			{
				__builder.OpenElement(59, "p");
				__builder.AddAttribute(60, "class", "nppick__muted");
				__builder.AddContent(61, "No title matches \"");
				__builder.AddContent(62, _filter);
				__builder.AddContent(63, "\".");
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.OpenElement(64, "fieldset");
		__builder.AddAttribute(65, "class", "nppick__dynamic");
		__builder.AddAttribute(66, "disabled", _saving);
		__builder.AddMarkupContent(67, "<legend class=\"nppick__legend\">In a game</legend>");
		(NameplateDynamic, string)[] dynamicChoices = DynamicChoices;
		for (int num = 0; num < dynamicChoices.Length; num++)
		{
			(NameplateDynamic, string) tuple = dynamicChoices[num];
			NameplateDynamic item = tuple.Item1;
			string item2 = tuple.Item2;
			NameplateDynamic choice = item;
			__builder.OpenElement(68, "label");
			__builder.AddAttribute(69, "class", "set__row");
			__builder.OpenElement(70, "input");
			__builder.AddAttribute(71, "type", "radio");
			__builder.AddAttribute(72, "name", "nppick-dynamic");
			__builder.AddAttribute(73, "checked", _dynamic == choice);
			__builder.AddAttribute(74, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () => SaveAsync(_worn, _hidden, choice)));
			__builder.CloseElement();
			__builder.AddMarkupContent(75, "\n                ");
			__builder.OpenElement(76, "span");
			__builder.AddAttribute(77, "class", "set__name");
			__builder.AddContent(78, item2);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(79, "<p class=\"nppick__muted\">Shows your highest title with that hero or against that villain. If you have none there yet, the title you picked shows.</p>");
		__builder.CloseElement();
		__builder.AddMarkupContent(80, "\n\n    ");
		__builder.OpenElement(81, "label");
		__builder.AddAttribute(82, "class", "set__row nppick__hide");
		__builder.OpenElement(83, "input");
		__builder.AddAttribute(84, "type", "checkbox");
		__builder.AddAttribute(85, "checked", _hidden);
		__builder.AddAttribute(86, "disabled", _saving);
		__builder.AddAttribute(87, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
		{
			string worn = _worn;
			object value = e.Value;
			return SaveAsync(worn, value is bool && (bool)value);
		}));
		__builder.CloseElement();
		__builder.AddMarkupContent(88, "\n        ");
		__builder.AddMarkupContent(89, "<span class=\"set__name\">\n            Hide my title and hero rings\n            <span class=\"nppick__muted\">Nobody else sees them.</span></span>");
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override void OnParametersSet()
	{
		if (_seen != Data)
		{
			_seen = Data;
			_worn = Data.WornTitleId ?? "";
			_hidden = Data.Hidden;
			_dynamic = Data.Dynamic;
		}
	}

	private async Task SaveAsync(string worn, bool hidden)
	{
		await SaveAsync(worn, hidden, _dynamic);
	}

	private async Task SaveAsync(string worn, bool hidden, NameplateDynamic dynamicMode)
	{
		string worn2 = _worn;
		bool hidden2 = _hidden;
		NameplateDynamic dynamic = _dynamic;
		NameplateDynamic prevDynamic = dynamic;
		bool prevHidden = hidden2;
		string prevWorn = worn2;
		_worn = worn;
		_hidden = hidden;
		_dynamic = dynamicMode;
		_saving = true;
		_error = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PutAsJsonAsync("api/nameplates/me", new UpdateNameplateRequest
			{
				WornTitleId = (string.IsNullOrEmpty(worn) ? null : worn),
				Hidden = hidden,
				Dynamic = dynamicMode
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				Data.WornTitleId = (string.IsNullOrEmpty(worn) ? null : worn);
				Data.Hidden = hidden;
				Data.Dynamic = dynamicMode;
				await OnChanged.InvokeAsync((worn, hidden));
				return;
			}
			string text = await httpResponseMessage.Content.ReadAsStringAsync();
			NameplatePicker nameplatePicker = this;
			string error;
			if (text != null)
			{
				int length = text.Length;
				if (length > 0)
				{
					error = text.Trim('"');
					goto IL_028b;
				}
			}
			error = "Couldn't save your nameplate.";
			goto IL_028b;
			IL_028b:
			nameplatePicker._error = error;
			worn2 = prevWorn;
			hidden2 = prevHidden;
			dynamic = prevDynamic;
			_worn = worn2;
			_hidden = hidden2;
			_dynamic = dynamic;
		}
		catch
		{
			_error = "Couldn't save your nameplate.";
			worn2 = prevWorn;
			hidden2 = prevHidden;
			dynamic = prevDynamic;
			_worn = worn2;
			_hidden = hidden2;
			_dynamic = dynamic;
		}
		finally
		{
			_saving = false;
		}
	}
}
