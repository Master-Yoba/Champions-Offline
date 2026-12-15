using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Authorize(Roles = "Admin")]
[Route("/admin/rules")]
public class Rules : ComponentBase
{
	private const string Here = "/admin/rules";

	private RulesCoverageDto? data;

	private bool failed;

	private string query = "";

	private string status = "all";

	private string productKind = "All";

	private bool showAllGaps;

	private readonly HashSet<string> open = new HashSet<string>();

	private List<RuleEntryDto> ruleItems = new List<RuleEntryDto>();

	private List<RuleEntryDto> rulingItems = new List<RuleEntryDto>();

	private int completeProducts;

	private static readonly (string Key, string Label)[] Filters = new (string, string)[5]
	{
		("all", "All"),
		("done", "In the app"),
		("partial", "Partly"),
		("todo", "Not yet"),
		("na", "Not needed")
	};

	private static readonly string[] ProductKinds = new string[6] { "All", "Core Set", "Expansion", "Hero pack", "Scenario pack", "Incomplete" };

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Rules coverage · Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner rules");
		__builder.OpenElement(8, "header");
		__builder.AddAttribute(9, "class", "page__head");
		__builder.OpenElement(10, "div");
		__builder.AddAttribute(11, "class", "page__eyebrow");
		__builder.AddContent(12, "Rules Reference ");
		string text = data?.RulesVersion;
		__builder.AddContent(13, (text != null && text.Length > 0) ? ("v" + text) : "");
		__builder.CloseElement();
		__builder.AddMarkupContent(14, "\n      ");
		__builder.AddMarkupContent(15, "<h1 class=\"page__title\">Are we rules complete?</h1>");
		if (data != null)
		{
			__builder.OpenElement(16, "p");
			__builder.AddAttribute(17, "class", "page__sub");
			__builder.AddContent(18, Verdict());
			__builder.CloseElement();
			__builder.AddMarkupContent(19, "\n        ");
			__builder.OpenElement(20, "p");
			__builder.AddAttribute(21, "class", "t-small t-ink-3 rules__audited");
			__builder.AddMarkupContent(22, "\n          Every entry of the official Rules Reference, its FAQ and its errata, checked against the engine.\n");
			if (data.AuditedOn > DateTime.MinValue)
			{
				__builder.OpenElement(23, "span");
				__builder.AddContent(24, "Last audited ");
				__builder.AddContent(25, data.AuditedOn.ToString("d MMMM yyyy"));
				__builder.AddContent(26, ".");
				__builder.CloseElement();
			}
			__builder.AddMarkupContent(27, "          Card and product numbers are measured live.\n        ");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (data == null)
		{
			__builder.OpenElement(28, "p");
			__builder.AddAttribute(29, "class", "t-prose t-ink-3");
			__builder.AddContent(30, failed ? "The rules coverage couldn't be loaded. Try again in a moment." : "Loading…");
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(31, "section");
			__builder.AddAttribute(32, "class", "rules__meters");
			__builder.AddAttribute(33, "aria-label", "Coverage");
			__builder.AddContent(34, Meter("Rules Reference", "Setup, the round and every glossary entry", ruleItems, "rules"));
			__builder.AddMarkupContent(35, "\n        ");
			__builder.AddContent(36, Meter("Rulings", "Official FAQ answers and errata", rulingItems, "rulings"));
			__builder.AddMarkupContent(37, "\n        ");
			__builder.OpenElement(38, "a");
			__builder.AddAttribute(39, "class", "rules__meter");
			__builder.AddAttribute(40, "href", "/admin/rules#cards");
			__builder.AddMarkupContent(41, "<span class=\"t-label\">Cards</span>\n          ");
			__builder.OpenElement(42, "span");
			__builder.AddAttribute(43, "class", "rules__pct t-num");
			__builder.AddContent(44, Pct(data.CardsInEngine, data.CardsTotal));
			__builder.AddContent(45, "%");
			__builder.CloseElement();
			__builder.AddMarkupContent(46, "\n          ");
			__builder.OpenElement(47, "span");
			__builder.AddAttribute(48, "class", "rules__bar");
			__builder.AddAttribute(49, "aria-hidden", "true");
			__builder.OpenElement(50, "span");
			__builder.AddAttribute(51, "class", "rules__bar-done");
			__builder.AddAttribute(52, "style", "width:" + Width(data.CardsInEngine, data.CardsTotal));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(53, "\n          ");
			__builder.OpenElement(54, "span");
			__builder.AddAttribute(55, "class", "t-small t-ink-2");
			__builder.AddContent(56, data.CardsInEngine.ToString("N0"));
			__builder.AddContent(57, " of ");
			__builder.AddContent(58, data.CardsTotal.ToString("N0"));
			__builder.AddContent(59, " official cards in the engine");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(60, "\n        ");
			__builder.OpenElement(61, "a");
			__builder.AddAttribute(62, "class", "rules__meter");
			__builder.AddAttribute(63, "href", "/admin/rules#products");
			__builder.AddMarkupContent(64, "<span class=\"t-label\">Products</span>\n          ");
			__builder.OpenElement(65, "span");
			__builder.AddAttribute(66, "class", "rules__pct t-num");
			__builder.AddContent(67, Pct(completeProducts, data.Products.Count));
			__builder.AddContent(68, "%");
			__builder.CloseElement();
			__builder.AddMarkupContent(69, "\n          ");
			__builder.OpenElement(70, "span");
			__builder.AddAttribute(71, "class", "rules__bar");
			__builder.AddAttribute(72, "aria-hidden", "true");
			__builder.OpenElement(73, "span");
			__builder.AddAttribute(74, "class", "rules__bar-done");
			__builder.AddAttribute(75, "style", "width:" + Width(completeProducts, data.Products.Count));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(76, "\n          ");
			__builder.OpenElement(77, "span");
			__builder.AddAttribute(78, "class", "t-small t-ink-2");
			__builder.AddContent(79, completeProducts);
			__builder.AddContent(80, " of ");
			__builder.AddContent(81, data.Products.Count);
			__builder.AddContent(82, " products with every card in the engine");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(83, "nav");
			__builder.AddAttribute(84, "class", "rules__jump t-small");
			__builder.AddAttribute(85, "aria-label", "On this page");
			__builder.OpenElement(86, "a");
			__builder.AddAttribute(87, "href", "/admin/rules#gaps");
			__builder.AddContent(88, "Known gaps");
			__builder.CloseElement();
			__builder.AddMarkupContent(89, "\n        ");
			__builder.OpenElement(90, "a");
			__builder.AddAttribute(91, "href", "/admin/rules#rules");
			__builder.AddContent(92, "Rules Reference");
			__builder.CloseElement();
			__builder.AddMarkupContent(93, "\n        ");
			__builder.OpenElement(94, "a");
			__builder.AddAttribute(95, "href", "/admin/rules#rulings");
			__builder.AddContent(96, "Rulings");
			__builder.CloseElement();
			__builder.AddMarkupContent(97, "\n        ");
			__builder.OpenElement(98, "a");
			__builder.AddAttribute(99, "href", "/admin/rules#products");
			__builder.AddContent(100, "Products");
			__builder.CloseElement();
			__builder.AddMarkupContent(101, "\n        ");
			__builder.OpenElement(102, "a");
			__builder.AddAttribute(103, "href", "/admin/rules#about");
			__builder.AddContent(104, "How this works");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(105, "div");
			__builder.AddAttribute(106, "class", "rules__filters");
			__builder.OpenElement(107, "label");
			__builder.AddAttribute(108, "class", "field rules__search");
			__builder.AddMarkupContent(109, "<span class=\"t-label\">Find a rule, card or keyword</span>\n          ");
			__builder.OpenElement(110, "input");
			__builder.AddAttribute(111, "class", "field__input");
			__builder.AddAttribute(112, "type", "search");
			__builder.AddAttribute(113, "placeholder", "Guard, overkill, Webbed Up…");
			__builder.AddAttribute(114, "value", BindConverter.FormatValue(query));
			__builder.AddAttribute(115, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				query = __value;
			}, query));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(116, "\n        ");
			__builder.OpenElement(117, "div");
			__builder.AddAttribute(118, "class", "rules__chips");
			__builder.AddAttribute(119, "role", "group");
			__builder.AddAttribute(120, "aria-label", "Show");
			(string, string)[] filters = Filters;
			for (int num = 0; num < filters.Length; num++)
			{
				var (key, textContent) = filters[num];
				__builder.OpenElement(121, "button");
				__builder.AddAttribute(122, "type", "button");
				__builder.AddAttribute(123, "class", "rules__chip " + ((status == key) ? "is-on" : ""));
				__builder.AddAttribute(124, "aria-pressed", (status == key) ? "true" : "false");
				__builder.AddAttribute(125, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					status = key;
				}));
				__builder.AddContent(126, textContent);
				__builder.AddContent(127, " ");
				__builder.OpenElement(128, "span");
				__builder.AddAttribute(129, "class", "t-ink-3");
				__builder.AddContent(130, CountFor(key));
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(131, "section");
			__builder.AddAttribute(132, "class", "rules__section");
			__builder.AddAttribute(133, "id", "gaps");
			__builder.AddMarkupContent(134, "<h2 class=\"t-h2\">Known gaps</h2>");
			List<RuleEntryDto> list = Visible(ruleItems.Concat(rulingItems)).Where((RuleEntryDto ruleEntryDto) =>
			{
				string text2 = ruleEntryDto.Status;
				return (text2 == "partial" || text2 == "todo") ? true : false;
			}).ToList();
			if (list.Count == 0)
			{
				__builder.OpenElement(135, "p");
				__builder.AddAttribute(136, "class", "t-prose t-ink-2");
				__builder.AddContent(137, (string.IsNullOrWhiteSpace(query) && status == "all") ? "None known." : "Nothing matches.");
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(138, "<p class=\"t-prose t-ink-2\">Everything the audit found that the app doesn't do yet, or only partly does.</p>\n          ");
				__builder.OpenElement(139, "ul");
				__builder.AddAttribute(140, "class", "rules__gaps");
				foreach (RuleEntryDto e in list.Take(showAllGaps ? list.Count : 12))
				{
					__builder.OpenElement(141, "li");
					__builder.OpenElement(142, "a");
					__builder.AddAttribute(143, "href", "/admin/rules#" + Anchor(e));
					__builder.AddAttribute(144, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						open.Add(e.Id);
					}));
					__builder.AddContent(145, Heading(e));
					__builder.CloseElement();
					__builder.AddMarkupContent(146, "\n                ");
					__builder.OpenElement(147, "span");
					__builder.AddAttribute(148, "class", "rules__badge rules__badge--" + e.Status);
					__builder.AddContent(149, StatusLabel(e.Status));
					__builder.CloseElement();
					foreach (string gap in e.Gaps)
					{
						__builder.OpenElement(150, "div");
						__builder.AddAttribute(151, "class", "t-small t-ink-2");
						__builder.AddContent(152, gap);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (list.Count > 12)
				{
					__builder.OpenElement(153, "button");
					__builder.AddAttribute(154, "type", "button");
					__builder.AddAttribute(155, "class", "btn btn--quiet btn--sm");
					__builder.AddAttribute(156, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						showAllGaps = !showAllGaps;
					}));
					__builder.AddContent(157, showAllGaps ? "Show fewer" : $"Show all {list.Count}");
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.OpenElement(158, "section");
			__builder.AddAttribute(159, "class", "rules__section");
			__builder.AddAttribute(160, "id", "rules");
			__builder.AddMarkupContent(161, "<h2 class=\"t-h2\">Rules Reference</h2>\n        ");
			__builder.OpenElement(162, "p");
			__builder.AddAttribute(163, "class", "t-prose t-ink-2");
			__builder.AddMarkupContent(164, "\n          In book order. Each entry says what the rule does in our words, then what the app does about it.\n          Page numbers are for Rules Reference v");
			__builder.AddContent(165, data.RulesVersion);
			__builder.AddMarkupContent(166, ".\n        ");
			__builder.CloseElement();
			List<RuleEntryDto> list2 = Visible(data.Framework).ToList();
			if (list2.Count > 0)
			{
				__builder.AddMarkupContent(167, "<h3 class=\"t-label rules__group\">Setup and the round</h3>\n          ");
				__builder.OpenElement(168, "div");
				__builder.AddAttribute(169, "class", "rules__list");
				foreach (RuleEntryDto item in list2)
				{
					__builder.AddContent(170, Entry(item));
				}
				__builder.CloseElement();
			}
			List<RuleEntryDto> list3 = Visible(data.Glossary).ToList();
			if (list3.Count > 0)
			{
				__builder.AddMarkupContent(171, "<h3 class=\"t-label rules__group\">Glossary</h3>");
				foreach (IGrouping<string, RuleEntryDto> item2 in from ruleEntryDto in list3
					group ruleEntryDto by Letter(ruleEntryDto.Title))
				{
					__builder.OpenElement(172, "div");
					__builder.AddAttribute(173, "class", "rules__letter t-label t-ink-3");
					__builder.AddAttribute(174, "aria-hidden", "true");
					__builder.AddContent(175, item2.Key);
					__builder.CloseElement();
					__builder.AddMarkupContent(176, "\n            ");
					__builder.OpenElement(177, "div");
					__builder.AddAttribute(178, "class", "rules__list");
					foreach (RuleEntryDto item3 in item2)
					{
						__builder.AddContent(179, Entry(item3));
					}
					__builder.CloseElement();
				}
			}
			if (list2.Count == 0 && list3.Count == 0)
			{
				__builder.AddMarkupContent(180, "<p class=\"t-prose t-ink-3\">No rules match.</p>");
			}
			__builder.CloseElement();
			__builder.OpenElement(181, "section");
			__builder.AddAttribute(182, "class", "rules__section");
			__builder.AddAttribute(183, "id", "rulings");
			__builder.AddMarkupContent(184, "<h2 class=\"t-h2\">Rulings</h2>\n        ");
			__builder.AddMarkupContent(185, "<p class=\"t-prose t-ink-2\">The official FAQ and errata from the back of the Rules Reference, grouped by product.</p>");
			List<RuleEntryDto> list4 = Visible(data.Rulings).ToList();
			if (list4.Count == 0)
			{
				__builder.AddMarkupContent(186, "<p class=\"t-prose t-ink-3\">No rulings match.</p>");
			}
			foreach (IGrouping<string, RuleEntryDto> item4 in list4.GroupBy((RuleEntryDto ruleEntryDto) =>
			{
				string kind = ruleEntryDto.Kind;
				if (kind == "errata")
				{
					return "Errata";
				}
				return (kind == "environment") ? "Environments" : "FAQ";
			}))
			{
				__builder.OpenElement(187, "h3");
				__builder.AddAttribute(188, "class", "t-label rules__group");
				__builder.AddContent(189, item4.Key);
				__builder.CloseElement();
				foreach (IGrouping<string, RuleEntryDto> item5 in from ruleEntryDto in item4
					group ruleEntryDto by ruleEntryDto.Product ?? "General")
				{
					__builder.OpenElement(190, "div");
					__builder.AddAttribute(191, "class", "rules__letter t-label t-ink-3");
					__builder.AddContent(192, item5.Key);
					__builder.CloseElement();
					__builder.AddMarkupContent(193, "\n            ");
					__builder.OpenElement(194, "div");
					__builder.AddAttribute(195, "class", "rules__list");
					foreach (RuleEntryDto item6 in item5)
					{
						__builder.AddContent(196, Entry(item6));
					}
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.OpenElement(197, "section");
			__builder.AddAttribute(198, "class", "rules__section");
			__builder.AddAttribute(199, "id", "products");
			__builder.AddMarkupContent(200, "<h2 class=\"t-h2\" id=\"cards\">Products</h2>\n        ");
			__builder.AddMarkupContent(201, "<p class=\"t-prose t-ink-2\">\n          Every official product, and how many of its cards the engine has. A card counts once, at its first printing.\n          Open a product to see what's still missing.\n        </p>\n        ");
			__builder.OpenElement(202, "div");
			__builder.AddAttribute(203, "class", "rules__chips");
			__builder.AddAttribute(204, "role", "group");
			__builder.AddAttribute(205, "aria-label", "Product type");
			string[] productKinds = ProductKinds;
			foreach (string k in productKinds)
			{
				__builder.OpenElement(206, "button");
				__builder.AddAttribute(207, "type", "button");
				__builder.AddAttribute(208, "class", "rules__chip " + ((productKind == k) ? "is-on" : ""));
				__builder.AddAttribute(209, "aria-pressed", (productKind == k) ? "true" : "false");
				__builder.AddAttribute(210, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					productKind = k;
				}));
				__builder.AddContent(211, k);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(212, "\n        ");
			__builder.OpenElement(213, "div");
			__builder.AddAttribute(214, "class", "rules__products");
			foreach (ProductCoverageDto p in Products())
			{
				__builder.OpenElement(215, "details");
				__builder.AddAttribute(216, "class", "rules__product");
				__builder.OpenElement(217, "summary");
				__builder.OpenElement(218, "span");
				__builder.AddAttribute(219, "class", "rules__product-name");
				__builder.AddContent(220, p.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(221, "\n                ");
				__builder.OpenElement(222, "span");
				__builder.AddAttribute(223, "class", "t-tiny t-ink-3");
				__builder.AddContent(224, p.Kind);
				__builder.CloseElement();
				__builder.AddMarkupContent(225, "\n                ");
				__builder.OpenElement(226, "span");
				__builder.AddAttribute(227, "class", "rules__bar rules__bar--inline");
				__builder.AddAttribute(228, "aria-hidden", "true");
				__builder.OpenElement(229, "span");
				__builder.AddAttribute(230, "class", "rules__bar-done");
				__builder.AddAttribute(231, "style", "width:" + Width(p.InEngine, p.Total));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(232, "\n                ");
				__builder.OpenElement(233, "span");
				__builder.AddAttribute(234, "class", "t-small t-num " + ((p.InEngine == p.Total) ? "t-ok" : "t-ink-2"));
				__builder.AddContent(235, p.InEngine);
				__builder.AddContent(236, " / ");
				__builder.AddContent(237, p.Total);
				__builder.CloseElement();
				__builder.CloseElement();
				if (p.Missing.Count == 0)
				{
					__builder.AddMarkupContent(238, "<p class=\"t-small t-ok\">Every card is in the engine.</p>");
				}
				else
				{
					foreach (IGrouping<string, MissingCardDto> item7 in from c in p.Missing
						group c by (!string.IsNullOrEmpty(c.Set)) ? c.Set : p.Name)
					{
						__builder.OpenElement(239, "div");
						__builder.AddAttribute(240, "class", "rules__missing");
						__builder.OpenElement(241, "span");
						__builder.AddAttribute(242, "class", "t-label t-ink-3");
						__builder.AddContent(243, item7.Key);
						__builder.CloseElement();
						__builder.AddMarkupContent(244, "\n                    ");
						__builder.OpenElement(245, "span");
						__builder.AddAttribute(246, "class", "t-small t-ink-2");
						__builder.AddContent(247, string.Join(", ", item7.Select((MissingCardDto c) => c.Name + " (" + TypeLabel(c.Type) + ")")));
						__builder.CloseElement();
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(248, "section");
			__builder.AddAttribute(249, "class", "rules__section");
			__builder.AddAttribute(250, "id", "about");
			__builder.AddMarkupContent(251, "<h2 class=\"t-h2\">How this works</h2>\n        ");
			__builder.OpenElement(252, "dl");
			__builder.AddAttribute(253, "class", "rules__legend");
			__builder.OpenElement(254, "dt");
			__builder.OpenElement(255, "span");
			__builder.AddAttribute(256, "class", "rules__badge rules__badge--done");
			__builder.AddContent(257, StatusLabel("done"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(258, "\n          ");
			__builder.AddMarkupContent(259, "<dd>The audit found where the engine enforces the rule in real games, and every part of it that matters at the table is covered.</dd>\n          ");
			__builder.OpenElement(260, "dt");
			__builder.OpenElement(261, "span");
			__builder.AddAttribute(262, "class", "rules__badge rules__badge--partial");
			__builder.AddContent(263, StatusLabel("partial"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(264, "\n          ");
			__builder.AddMarkupContent(265, "<dd>The common case works, but the audit found a specific situation that doesn't. The entry says which.</dd>\n          ");
			__builder.OpenElement(266, "dt");
			__builder.OpenElement(267, "span");
			__builder.AddAttribute(268, "class", "rules__badge rules__badge--todo");
			__builder.AddContent(269, StatusLabel("todo"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(270, "\n          ");
			__builder.AddMarkupContent(271, "<dd>Not supported yet.</dd>\n          ");
			__builder.OpenElement(272, "dt");
			__builder.OpenElement(273, "span");
			__builder.AddAttribute(274, "class", "rules__badge rules__badge--na");
			__builder.AddContent(275, StatusLabel("na"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(276, "\n          ");
			__builder.AddMarkupContent(277, "<dd>Nothing to enforce in an app, like table talk or running out of tokens. Not counted in the percentages.</dd>");
			__builder.CloseElement();
			__builder.AddMarkupContent(278, "\n        ");
			__builder.AddMarkupContent(279, "<p class=\"t-prose t-ink-2\">\n          Statuses come from reading the engine's code against each entry of the Rules Reference, not from automated tests,\n          so treat them as a careful reading rather than a guarantee. A rule only counts when it holds in the games you play here.\n          When a rule is fixed or a new pack lands, the audit is redone and this page changes with it.\n        </p>\n        ");
			__builder.AddMarkupContent(280, "<p class=\"t-prose t-ink-2\">\n          Card numbers come from the engine itself: a card is \"in the engine\" when the app has an implementation for it.\n          That doesn't promise every interaction is perfect; that's what the rules above and your reports are for.\n        </p>\n        ");
			__builder.AddMarkupContent(281, "<p class=\"t-small t-ink-3\">\n          Rule titles and page numbers follow Fantasy Flight Games' Marvel Champions Rules Reference. Summaries are our own words;\n          the Rules Reference is the authority.\n        </p>");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			data = await Http.GetFromJsonAsync<RulesCoverageDto>("api/admin/rules");
			if (data == null)
			{
				failed = true;
				return;
			}
			ruleItems = data.Framework.Concat(data.Glossary).ToList();
			rulingItems = data.Rulings;
			completeProducts = data.Products.Count((ProductCoverageDto p) => p.Total > 0 && p.InEngine == p.Total);
		}
		catch
		{
			failed = true;
		}
	}

	private string Verdict()
	{
		List<RuleEntryDto> list = (from e in ruleItems.Concat(rulingItems)
			where e.Status != "na"
			select e).ToList();
		if (list.Count == 0)
		{
			return "The audit hasn't been published yet.";
		}
		int value = list.Count((RuleEntryDto e) => e.Status == "done");
		int num = list.Count((RuleEntryDto e) => e.Status == "partial");
		int num2 = list.Count((RuleEntryDto e) => e.Status == "todo");
		if (num == 0 && num2 == 0)
		{
			return $"Yes. All {list.Count} rules and rulings are in the app.";
		}
		List<string> list2 = new List<string>();
		if (num > 0)
		{
			list2.Add($"{num} partly");
		}
		if (num2 > 0)
		{
			list2.Add($"{num2} not yet");
		}
		return $"Not yet. {value} of {list.Count} rules and rulings are fully in the app; {string.Join(" and ", list2)}.";
	}

	private RenderFragment Meter(string label, string sub, List<RuleEntryDto> items, string section)
	{
		return (RenderTreeBuilder __builder) =>
		{
			List<RuleEntryDto> list = items.Where((RuleEntryDto e) => e.Status != "na").ToList();
			int num = list.Count((RuleEntryDto e) => e.Status == "done");
			int num2 = list.Count((RuleEntryDto e) => e.Status == "partial");
			int num3 = list.Count - num - num2;
			__builder.OpenElement(282, "a");
			__builder.AddAttribute(283, "class", "rules__meter");
			__builder.AddAttribute(284, "href", "/admin/rules#" + section);
			__builder.AddAttribute(285, "title", sub);
			__builder.OpenElement(286, "span");
			__builder.AddAttribute(287, "class", "t-label");
			__builder.AddContent(288, label);
			__builder.CloseElement();
			__builder.AddMarkupContent(289, "\n          ");
			__builder.OpenElement(290, "span");
			__builder.AddAttribute(291, "class", "rules__pct t-num");
			__builder.AddContent(292, Pct(num, list.Count));
			__builder.AddContent(293, "%");
			__builder.CloseElement();
			__builder.AddMarkupContent(294, "\n          ");
			__builder.OpenElement(295, "span");
			__builder.AddAttribute(296, "class", "rules__bar");
			__builder.AddAttribute(297, "aria-hidden", "true");
			__builder.OpenElement(298, "span");
			__builder.AddAttribute(299, "class", "rules__bar-done");
			__builder.AddAttribute(300, "style", "width:" + Width(num, list.Count));
			__builder.CloseElement();
			__builder.AddMarkupContent(301, "\n            ");
			__builder.OpenElement(302, "span");
			__builder.AddAttribute(303, "class", "rules__bar-partial");
			__builder.AddAttribute(304, "style", "width:" + Width(num2, list.Count));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(305, "\n          ");
			__builder.OpenElement(306, "span");
			__builder.AddAttribute(307, "class", "t-small t-ink-2");
			__builder.AddContent(308, num);
			__builder.AddContent(309, " of ");
			__builder.AddContent(310, list.Count);
			__builder.AddContent(311, " in the app");
			__builder.AddContent(312, (num2 > 0) ? $", {num2} partly" : "");
			__builder.AddContent(313, (num3 > 0) ? $", {num3} not yet" : "");
			__builder.CloseElement();
			__builder.CloseElement();
		};
	}

	private RenderFragment Entry(RuleEntryDto e)
	{
		return (RenderTreeBuilder __builder) =>
		{
			__builder.OpenElement(314, "details");
			__builder.AddAttribute(315, "class", "rules__entry rules__entry--" + e.Status);
			__builder.AddAttribute(316, "id", Anchor(e));
			__builder.AddAttribute(317, "open", open.Contains(e.Id));
			__builder.OpenElement(318, "summary");
			__builder.OpenElement(319, "span");
			__builder.AddAttribute(320, "class", "rules__entry-title");
			__builder.AddContent(321, Heading(e));
			__builder.CloseElement();
			__builder.AddMarkupContent(322, "\n            ");
			__builder.OpenElement(323, "span");
			__builder.AddAttribute(324, "class", "rules__badge rules__badge--" + e.Status);
			__builder.AddContent(325, StatusLabel(e.Status));
			__builder.CloseElement();
			__builder.AddMarkupContent(326, "\n            ");
			__builder.OpenElement(327, "span");
			__builder.AddAttribute(328, "class", "t-tiny t-ink-3 rules__page");
			__builder.AddContent(329, "p. ");
			__builder.AddContent(330, e.Page);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(331, "\n          ");
			__builder.OpenElement(332, "div");
			__builder.AddAttribute(333, "class", "rules__body");
			if (!string.IsNullOrEmpty(e.Question))
			{
				__builder.OpenElement(334, "p");
				__builder.AddAttribute(335, "class", "t-small");
				__builder.AddMarkupContent(336, "<span class=\"t-label t-ink-3\">Q</span> ");
				__builder.AddContent(337, e.Question);
				__builder.CloseElement();
				__builder.AddMarkupContent(338, "\n              ");
				__builder.OpenElement(339, "p");
				__builder.AddAttribute(340, "class", "t-small");
				__builder.AddMarkupContent(341, "<span class=\"t-label t-ink-3\">A</span> ");
				__builder.AddContent(342, e.Answer);
				__builder.CloseElement();
			}
			if (!string.IsNullOrEmpty(e.Summary))
			{
				__builder.OpenElement(343, "p");
				__builder.AddAttribute(344, "class", "t-small t-ink-2");
				__builder.AddContent(345, e.Summary);
				__builder.CloseElement();
			}
			if (!string.IsNullOrEmpty(e.Handling))
			{
				__builder.OpenElement(346, "p");
				__builder.AddAttribute(347, "class", "t-small");
				__builder.AddMarkupContent(348, "<span class=\"t-label t-ink-3\">In the app</span> ");
				__builder.AddContent(349, e.Handling);
				__builder.CloseElement();
			}
			if (!string.IsNullOrEmpty(e.NaReason))
			{
				__builder.OpenElement(350, "p");
				__builder.AddAttribute(351, "class", "t-small t-ink-3");
				__builder.AddContent(352, e.NaReason);
				__builder.CloseElement();
			}
			if (e.Gaps.Count > 0)
			{
				__builder.OpenElement(353, "ul");
				__builder.AddAttribute(354, "class", "rules__gaplist");
				foreach (string gap in e.Gaps)
				{
					__builder.OpenElement(355, "li");
					__builder.AddAttribute(356, "class", "t-small");
					__builder.AddContent(357, gap);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (e.Refs.Count > 0)
			{
				__builder.OpenElement(358, "div");
				__builder.AddAttribute(359, "class", "rules__refs t-tiny t-mono t-ink-3");
				__builder.AddContent(360, string.Join(" · ", e.Refs));
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		};
	}

	private IEnumerable<RuleEntryDto> Visible(IEnumerable<RuleEntryDto> entries)
	{
		string q = query.Trim();
		foreach (RuleEntryDto entry in entries)
		{
			if ((!(status != "all") || !(entry.Status != status)) && (q.Length <= 0 || Matches(entry, q)))
			{
				yield return entry;
			}
		}
	}

	private static bool Matches(RuleEntryDto e, string q)
	{
		return new string[7] { e.Title, e.Card, e.Product, e.Summary, e.Question, e.Answer, e.Handling }.Concat(e.Gaps).Any((string s) => s?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false);
	}

	private int CountFor(string key)
	{
		string q = query.Trim();
		return ruleItems.Concat(rulingItems).Count((RuleEntryDto e) => (key == "all" || e.Status == key) && (q.Length == 0 || Matches(e, q)));
	}

	private IEnumerable<ProductCoverageDto> Products()
	{
		return data.Products.Where((ProductCoverageDto p) =>
		{
			string text = productKind;
			if (text == "All")
			{
				return true;
			}
			return (text == "Incomplete") ? (p.InEngine < p.Total) : (p.Kind == productKind);
		});
	}

	private static string Heading(RuleEntryDto e)
	{
		string text;
		if (!(e.Kind == "rule"))
		{
			text = e.Card;
			if (text == null)
			{
				return e.Title;
			}
		}
		else
		{
			text = e.Title;
		}
		return text;
	}

	private static string Anchor(RuleEntryDto e)
	{
		return ((e.Kind == "rule") ? "rule-" : "ruling-") + e.Id;
	}

	private static string Letter(string title)
	{
		char c = title.TrimStart(new char[2] { '“', '"' }).FirstOrDefault();
		if (!char.IsLetter(c))
		{
			return "#";
		}
		return char.ToUpperInvariant(c).ToString();
	}

	private static string StatusLabel(string s)
	{
		return s switch
		{
			"done" => "In the app",
			"partial" => "Partly",
			"na" => "Not needed",
			_ => "Not yet",
		};
	}

	private static string TypeLabel(string type)
	{
		return type.Replace('_', ' ');
	}

	private static int Pct(int n, int of)
	{
		if (of != 0)
		{
			return (int)Math.Floor(100.0 * (double)n / (double)of);
		}
		return 0;
	}

	private static string Width(int n, int of)
	{
		if (of != 0)
		{
			return (100.0 * (double)n / (double)of).ToString("0.##", CultureInfo.InvariantCulture) + "%";
		}
		return "0%";
	}
}
