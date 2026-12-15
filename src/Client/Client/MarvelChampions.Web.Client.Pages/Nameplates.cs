using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Authorize]
[Route("/nameplates")]
public class Nameplates : ComponentBase
{
	private MyNameplatesDto? _data;

	private List<MyNameplatesService.WorkingGoal> _next = new List<MyNameplatesService.WorkingGoal>();

	private string? _error;

	private bool _picking;

	private string _tab = "hero";

	private static readonly int[] TallyTiers = new int[5] { 1, 2, 3, 4, 5 };

	private IEnumerable<(string Key, string Label, List<NameplateSubjectDto> Items)> Tabs
	{
		get
		{
			yield return (Key: "hero", Label: "Heroes", Items: _data.Heroes);
			yield return (Key: "villain", Label: "Villains", Items: _data.Villains);
			if (_data.Tables.Count > 0)
			{
				yield return (Key: "table", Label: "Table titles", Items: _data.Tables);
			}
		}
	}

	private NameplateDto? Worn
	{
		get
		{
			NameplateTitleDto nameplateTitleDto = _data?.Titles.FirstOrDefault((NameplateTitleDto t) => t.Id == _data.WornTitleId);
			if (nameplateTitleDto == null)
			{
				return null;
			}
			return new NameplateDto
			{
				Title = nameplateTitleDto.Title,
				Tier = nameplateTitleDto.Tier,
				Source = nameplateTitleDto.Source,
				Kind = nameplateTitleDto.Kind,
				HeldBy = nameplateTitleDto.HeldBy
			};
		}
	}

	private string BadgeNext
	{
		get
		{
			if (_data != null)
			{
				int num = NameplateTiers.NextBadgeAt(_data.BadgeCount);
				if (num > 0)
				{
					return $" (you: {_data.BadgeCount}; {NameplateTiers.Name(NameplateTiers.BadgeTier(num)).ToLowerInvariant()} at {num})";
				}
				return $" (you: {_data.BadgeCount}, the top band)";
			}
			return "";
		}
	}

	[Inject]
	private CustomContentFilter Custom { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
		{
			renderTreeBuilder2.AddMarkupContent(2, "Nameplates · Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc nppage");
		if (Ui.IsV2)
		{
			__builder.OpenElement(8, "a");
			__builder.AddAttribute(9, "class", "cyc__back t-label");
			__builder.AddAttribute(10, "href", "/");
			__builder.OpenComponent<Glyph>(11);
			__builder.AddComponentParameter(12, "Name", "chevron-right");
			__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.AddComponentParameter(14, "Class", "cyc__backicon");
			__builder.CloseComponent();
			__builder.AddContent(15, " Play");
			__builder.CloseElement();
		}
		if (_data == null)
		{
			__builder.AddMarkupContent(16, "<h1 class=\"page__title\">Nameplates</h1>\n      ");
			__builder.OpenElement(17, "p");
			__builder.AddAttribute(18, "class", "t-prose t-ink-3");
			__builder.AddContent(19, _error ?? "Loading…");
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(20, "header");
			__builder.AddAttribute(21, "class", "nphead");
			__builder.OpenElement(22, "div");
			__builder.AddAttribute(23, "class", "nphead__main");
			__builder.AddMarkupContent(24, "<div class=\"page__eyebrow\">Your nameplate</div>\n          ");
			__builder.OpenElement(25, "div");
			__builder.AddAttribute(26, "class", "nphead__plate");
			NameplateDto worn = Worn;
			if (worn != null)
			{
				__builder.OpenElement(27, "span");
				__builder.AddAttribute(28, "class", "nphead__title np-tier--" + NameplateTiers.Css(worn.Tier));
				__builder.AddAttribute(29, "title", worn.Describe());
				__builder.AddContent(30, worn.Title);
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(31, "<span class=\"nphead__title nphead__title--none\">No title worn</span>");
			}
			if (_data.BadgeCount > 0)
			{
				__builder.OpenComponent<NameplateTitle>(32);
				__builder.AddComponentParameter(33, "Title", RuntimeHelpers.TypeCheck(new NameplateDto
				{
					BadgeCount = _data.BadgeCount
				}));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(34, "\n          ");
			__builder.OpenElement(35, "div");
			__builder.AddAttribute(36, "class", "nphead__sub");
			NameplateDto worn2 = Worn;
			if (worn2 != null)
			{
				__builder.OpenElement(37, "span");
				__builder.AddContent(38, NameplateTiers.Name(worn2.Tier));
				__builder.AddContent(39, " title, earned ");
				__builder.AddContent(40, NameplateTiers.Against(worn2.Kind, worn2.Source));
				__builder.CloseElement();
			}
			if (_data.Hidden)
			{
				__builder.AddMarkupContent(41, "<span class=\"nphead__hidden\">Hidden from others</span>");
			}
			__builder.OpenElement(42, "button");
			__builder.AddAttribute(43, "type", "button");
			__builder.AddAttribute(44, "class", "nphead__change");
			__builder.AddAttribute(45, "aria-expanded", _picking);
			__builder.AddAttribute(46, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				_picking = !_picking;
			}));
			RenderTreeBuilder renderTreeBuilder = __builder;
			string textContent;
			if (_picking)
			{
				textContent = "Done";
			}
			else
			{
				textContent = ((_data.Titles.Count == 0) ? "Title settings" : "Change title");
			}
			renderTreeBuilder.AddContent(47, textContent);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(48, "\n\n        ");
			__builder.OpenElement(49, "dl");
			__builder.AddAttribute(50, "class", "nptally");
			int[] tallyTiers = TallyTiers;
			foreach (int tier in tallyTiers)
			{
				__builder.OpenElement(51, "div");
				__builder.AddAttribute(52, "class", "nptally__cell np-tier--" + NameplateTiers.Css(tier));
				__builder.OpenElement(53, "dt");
				__builder.AddContent(54, NameplateTiers.Name(tier));
				__builder.CloseElement();
				__builder.AddMarkupContent(55, "\n              ");
				__builder.OpenElement(56, "dd");
				__builder.AddContent(57, _data.Titles.Count((NameplateTitleDto t) => t.Tier == tier));
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(58, "div");
			__builder.AddAttribute(59, "class", "nptally__cell nptally__cell--total");
			__builder.AddMarkupContent(60, "<dt>Titles</dt>\n            ");
			__builder.OpenElement(61, "dd");
			__builder.AddContent(62, _data.Titles.Count);
			__builder.OpenElement(63, "span");
			__builder.AddAttribute(64, "class", "nptally__of");
			__builder.AddContent(65, "/");
			__builder.AddContent(66, _data.Available);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (_picking)
			{
				__builder.OpenElement(67, "section");
				__builder.AddAttribute(68, "class", "nppanel");
				__builder.AddAttribute(69, "aria-label", "Choose the title you wear");
				__builder.OpenComponent<NameplatePicker>(70);
				__builder.AddComponentParameter(71, "Data", RuntimeHelpers.TypeCheck(_data));
				__builder.AddComponentParameter(72, "OnChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<(string, bool)>)PickerChanged)));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			__builder.OpenElement(73, "p");
			__builder.AddAttribute(74, "class", "nprules");
			__builder.AddMarkupContent(75, "<b>Bronze</b> win with a hero or against a villain · ");
			__builder.AddMarkupContent(76, "<b>Silver</b> win on Expert ·\n        ");
			__builder.AddMarkupContent(77, "<b>Gold</b> Expert win with a feat · ");
			__builder.AddMarkupContent(78, "<b>Mythic</b> Expert win with a harder feat ·\n        ");
			__builder.AddMarkupContent(79, "<b>Team</b> beat a villain on Expert with two or more heroes ·\n        ");
			__builder.AddMarkupContent(80, "<b>EXP badge</b> different villains beaten on Expert");
			__builder.AddContent(81, BadgeNext);
			__builder.CloseElement();
			__builder.OpenElement(82, "section");
			__builder.AddAttribute(83, "class", "npwork");
			__builder.AddMarkupContent(84, "<h2 class=\"npsec\">Working towards</h2>");
			if (_data.Titles.Count == 0)
			{
				__builder.AddMarkupContent(85, "<p class=\"nppick__muted\">Win any game for your first titles: one for the hero, one for the villain.</p>");
			}
			else if (_next.Count == 0)
			{
				__builder.AddMarkupContent(86, "<p class=\"nppick__muted\">Nothing left ahead with the heroes and villains you've played. Try a new one.</p>");
			}
			else
			{
				__builder.OpenElement(87, "div");
				__builder.AddAttribute(88, "class", "npwork__cards");
				foreach (MyNameplatesService.WorkingGoal item4 in _next)
				{
					__builder.OpenElement(89, "article");
					__builder.AddAttribute(90, "class", "npcard np-tier--" + NameplateTiers.Css(item4.Goal.Tier));
					__builder.OpenElement(91, "div");
					__builder.AddAttribute(92, "class", "npcard__who");
					__builder.AddContent(93, item4.Subject.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(94, "\n                ");
					__builder.OpenElement(95, "div");
					__builder.AddAttribute(96, "class", "npcard__title");
					__builder.AddContent(97, item4.Goal.Title);
					__builder.CloseElement();
					__builder.AddMarkupContent(98, "\n                ");
					__builder.OpenElement(99, "div");
					__builder.AddAttribute(100, "class", "npcard__tier");
					__builder.AddContent(101, NameplateTiers.Name(item4.Goal.Tier));
					__builder.CloseElement();
					__builder.AddMarkupContent(102, "\n                ");
					__builder.OpenElement(103, "p");
					__builder.AddAttribute(104, "class", "npcard__how");
					__builder.AddContent(105, Capital(item4.Goal.Condition));
					__builder.CloseElement();
					if (!item4.Goal.Open)
					{
						__builder.AddMarkupContent(106, "<span class=\"npnext__later\">Opens later; wins now still count</span>");
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.OpenElement(107, "section");
			__builder.AddAttribute(108, "class", "npcoll");
			__builder.OpenElement(109, "div");
			__builder.AddAttribute(110, "class", "nptabs");
			__builder.AddAttribute(111, "role", "tablist");
			__builder.AddAttribute(112, "aria-label", "Collection");
			foreach (var tab in Tabs)
			{
				string item = tab.Key;
				string item2 = tab.Label;
				List<NameplateSubjectDto> item3 = tab.Items;
				string k = item;
				__builder.OpenElement(113, "button");
				__builder.AddAttribute(114, "type", "button");
				__builder.AddAttribute(115, "role", "tab");
				__builder.AddAttribute(116, "aria-selected", _tab == k);
				__builder.AddAttribute(117, "class", "nptabs__tab " + ((_tab == k) ? "is-on" : ""));
				__builder.AddAttribute(118, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					_tab = k;
				}));
				__builder.AddContent(119, item2);
				__builder.AddContent(120, " ");
				__builder.OpenElement(121, "span");
				__builder.AddAttribute(122, "class", "nptabs__count");
				__builder.AddContent(123, item3.Count((NameplateSubjectDto i) => i.Tier > 0));
				__builder.AddContent(124, "/");
				__builder.AddContent(125, item3.Count);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			foreach (var (key, value, value2) in Tabs.Where(((string Key, string Label, List<NameplateSubjectDto> Items) t) => t.Key == _tab))
			{
				__builder.OpenComponent<NameplateGrid>(126);
				__builder.AddComponentParameter(127, "Heading", RuntimeHelpers.TypeCheck(value));
				__builder.AddComponentParameter(128, "Items", RuntimeHelpers.TypeCheck(value2));
				__builder.AddComponentParameter(129, "HideHeading", RuntimeHelpers.TypeCheck(value: true));
				__builder.SetKey(key);
				__builder.CloseComponent();
			}
			if (_tab == "table")
			{
				__builder.AddMarkupContent(130, "<p class=\"nppick__muted\">Playing several heroes yourself counts as a table.</p>");
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static string Capital(string s)
	{
		if (!string.IsNullOrEmpty(s))
		{
			return char.ToUpperInvariant(s[0]) + s.Substring(1, s.Length - 1);
		}
		return s;
	}

	private void PickerChanged((string Worn, bool Hidden) change)
	{
		StateHasChanged();
	}

	protected override async Task OnInitializedAsync()
	{
		_ = 1;
		try
		{
			_data = await Http.GetFromJsonAsync<MyNameplatesDto>("api/nameplates/me");
			if (_data != null)
			{
				await Custom.LoadAsync();
				_data.Heroes.RemoveAll((NameplateSubjectDto h) => h.Tier == 0 && Custom.HidesHero(h.Name));
				_next = MyNameplatesService.WorkingTowards(_data, 9);
			}
		}
		catch
		{
			_error = "Couldn't load your nameplates. Try again in a moment.";
		}
	}
}
