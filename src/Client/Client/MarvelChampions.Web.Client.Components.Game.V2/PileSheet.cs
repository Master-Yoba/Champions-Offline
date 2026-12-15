using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class PileSheet : ComponentBase
{
	public sealed record Group(string Label, List<CardDto> Cards, bool Hidden = false, bool? TopFirst = null);

	private const string ViewKey = "mc-pile-view";

	private const int PhoneMax = 899;

	private static readonly string[] TypeOrder = new string[5] { "Ally", "Event", "Support", "Upgrade", "Resource" };

	private string _query = "";

	private string? _type;

	private string _view = "grid";

	private List<Group>? _openFor;

	private string? _titleFor;

	[Parameter]
	public string Title { get; set; } = "";

	[Parameter]
	public List<Group> Groups { get; set; } = new List<Group>();

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Parameter]
	public IReadOnlyDictionary<string, AvailableActionDto>? Actions { get; set; }

	[Parameter]
	public EventCallback<AvailableActionDto> OnUse { get; set; }

	private bool Filtering
	{
		get
		{
			if (_type == null)
			{
				return !string.IsNullOrWhiteSpace(_query);
			}
			return true;
		}
	}

	private IEnumerable<CardDto> VisibleCards => Groups.Where((Group g) => !g.Hidden).SelectMany((Group g) => g.Cards);

	private int VisibleCount => VisibleCards.Count();

	private int MatchCount => VisibleCards.Count((CardDto c) => Matches(c) && (_type == null || TypeOf(c) == _type));

	private List<string> Types
	{
		get
		{
			List<string> list = (from t in VisibleCards.Select(TypeOf)
				where t.Length > 0
				select t).Distinct().ToList();
			return TypeOrder.Where(list.Contains).Concat(from t in list
				where !Enumerable.Contains(TypeOrder, t)
				orderby t
				select t).ToList();
		}
	}

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<Sheet>(0);
		__builder.AddComponentParameter(1, "Open", RuntimeHelpers.TypeCheck(Groups.Count > 0));
		__builder.AddComponentParameter(2, "Title", RuntimeHelpers.TypeCheck(Title));
		__builder.AddComponentParameter(3, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnClose)));
		__builder.AddComponentParameter(4, "Class", "sheet--pile");
		__builder.AddAttribute(5, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			if (Groups.All((Group g) => g.Cards.Count == 0))
			{
				renderTreeBuilder.AddMarkupContent(6, "<p class=\"t-prose\">This pile is empty.</p>");
				return;
			}
			if (VisibleCount > 1)
			{
				renderTreeBuilder.OpenElement(7, "div");
				renderTreeBuilder.AddAttribute(8, "class", "pilebar");
				renderTreeBuilder.OpenElement(9, "div");
				renderTreeBuilder.AddAttribute(10, "class", "pilebar__row");
				renderTreeBuilder.OpenElement(11, "label");
				renderTreeBuilder.AddAttribute(12, "class", "pilebar__search");
				renderTreeBuilder.OpenComponent<Glyph>(13);
				renderTreeBuilder.AddComponentParameter(14, "Name", "search");
				renderTreeBuilder.AddComponentParameter(15, "Size", RuntimeHelpers.TypeCheck(16));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.AddMarkupContent(16, "\n                        ");
				renderTreeBuilder.AddMarkupContent(17, "<span class=\"u-sr\">Search this pile</span>\n                        ");
				renderTreeBuilder.OpenElement(18, "input");
				renderTreeBuilder.AddAttribute(19, "type", "search");
				renderTreeBuilder.AddAttribute(20, "placeholder", "Search name or trait");
				renderTreeBuilder.AddAttribute(21, "value", _query);
				renderTreeBuilder.AddAttribute(22, "oninput", EventCallback.Factory.Create((object)this, (Action<ChangeEventArgs>)Typed));
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(23, "\n                    ");
				renderTreeBuilder.OpenElement(24, "div");
				renderTreeBuilder.AddAttribute(25, "class", "pilebar__view");
				renderTreeBuilder.AddAttribute(26, "role", "group");
				renderTreeBuilder.AddAttribute(27, "aria-label", "View");
				renderTreeBuilder.OpenElement(28, "button");
				renderTreeBuilder.AddAttribute(29, "type", "button");
				renderTreeBuilder.AddAttribute(30, "class", "pilebar__seg " + ((_view == "grid") ? "is-on" : ""));
				renderTreeBuilder.AddAttribute(31, "aria-pressed", (_view == "grid") ? "true" : "false");
				renderTreeBuilder.AddAttribute(32, "aria-label", "Grid view");
				renderTreeBuilder.AddAttribute(33, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Pick("grid")));
				renderTreeBuilder.OpenComponent<Glyph>(34);
				renderTreeBuilder.AddComponentParameter(35, "Name", "grid");
				renderTreeBuilder.AddComponentParameter(36, "Size", RuntimeHelpers.TypeCheck(16));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.AddMarkupContent(37, "\n                            ");
				renderTreeBuilder.AddMarkupContent(38, "<span class=\"pilebar__segtext\">Grid</span>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(39, "\n                        ");
				renderTreeBuilder.OpenElement(40, "button");
				renderTreeBuilder.AddAttribute(41, "type", "button");
				renderTreeBuilder.AddAttribute(42, "class", "pilebar__seg " + ((_view == "list") ? "is-on" : ""));
				renderTreeBuilder.AddAttribute(43, "aria-pressed", (_view == "list") ? "true" : "false");
				renderTreeBuilder.AddAttribute(44, "aria-label", "List view");
				renderTreeBuilder.AddAttribute(45, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Pick("list")));
				renderTreeBuilder.OpenComponent<Glyph>(46);
				renderTreeBuilder.AddComponentParameter(47, "Name", "list");
				renderTreeBuilder.AddComponentParameter(48, "Size", RuntimeHelpers.TypeCheck(16));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.AddMarkupContent(49, "\n                            ");
				renderTreeBuilder.AddMarkupContent(50, "<span class=\"pilebar__segtext\">List</span>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				if (Types.Count > 1)
				{
					renderTreeBuilder.OpenElement(51, "div");
					renderTreeBuilder.AddAttribute(52, "class", "pilebar__chips");
					renderTreeBuilder.AddAttribute(53, "role", "group");
					renderTreeBuilder.AddAttribute(54, "aria-label", "Card type");
					renderTreeBuilder.OpenElement(55, "button");
					renderTreeBuilder.AddAttribute(56, "type", "button");
					renderTreeBuilder.AddAttribute(57, "class", "pilebar__chip " + ((_type == null) ? "is-on" : ""));
					renderTreeBuilder.AddAttribute(58, "aria-pressed", (_type == null) ? "true" : "false");
					renderTreeBuilder.AddAttribute(59, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_type = null;
					}));
					renderTreeBuilder.AddMarkupContent(60, "\n                            All ");
					renderTreeBuilder.OpenElement(61, "span");
					renderTreeBuilder.AddAttribute(62, "class", "pilebar__n");
					renderTreeBuilder.AddContent(63, CountFor(null));
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
					foreach (string t in Types)
					{
						renderTreeBuilder.OpenElement(64, "button");
						renderTreeBuilder.AddAttribute(65, "type", "button");
						renderTreeBuilder.AddAttribute(66, "class", "pilebar__chip " + ((_type == t) ? "is-on" : ""));
						renderTreeBuilder.AddAttribute(67, "aria-pressed", (_type == t) ? "true" : "false");
						renderTreeBuilder.AddAttribute(68, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							_type = t;
						}));
						renderTreeBuilder.AddContent(69, t);
						renderTreeBuilder.AddContent(70, " ");
						renderTreeBuilder.OpenElement(71, "span");
						renderTreeBuilder.AddAttribute(72, "class", "pilebar__n");
						renderTreeBuilder.AddContent(73, CountFor(t));
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
			}
			if (Filtering && MatchCount == 0)
			{
				renderTreeBuilder.OpenElement(74, "div");
				renderTreeBuilder.AddAttribute(75, "class", "pile__none");
				renderTreeBuilder.AddMarkupContent(76, "<p class=\"t-prose\">No cards in this pile match.</p>\n                ");
				renderTreeBuilder.OpenComponent<Button>(77);
				renderTreeBuilder.AddComponentParameter(78, "Weight", "quiet");
				renderTreeBuilder.AddComponentParameter(79, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)Clear)));
				renderTreeBuilder.AddAttribute(80, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(81, "Clear search and filter");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
			}
			foreach (Group item3 in Groups.Where((Group g) => g.Cards.Count > 0))
			{
				List<(CardDto, int?)> list = (item3.Hidden ? null : Shown(item3));
				if (list == null || list.Count != 0)
				{
					renderTreeBuilder.OpenElement(82, "section");
					renderTreeBuilder.AddAttribute(83, "class", "pile");
					if (Groups.Count > 1 || !string.IsNullOrEmpty(item3.Label))
					{
						renderTreeBuilder.OpenElement(84, "h3");
						renderTreeBuilder.AddAttribute(85, "class", "t-label");
						renderTreeBuilder.AddContent(86, item3.Label);
						renderTreeBuilder.AddMarkupContent(87, "\n                        ");
						renderTreeBuilder.OpenElement(88, "span");
						renderTreeBuilder.AddAttribute(89, "class", "t-ink-3");
						renderTreeBuilder.AddContent(90, (list == null || !Filtering) ? item3.Cards.Count.ToString() : $"{list.Count} of {item3.Cards.Count}");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
					}
					else if (item3.TopFirst.HasValue)
					{
						renderTreeBuilder.OpenElement(91, "h3");
						renderTreeBuilder.AddAttribute(92, "class", "t-label");
						renderTreeBuilder.AddContent(93, item3.Cards.Count);
						renderTreeBuilder.AddContent(94, " ");
						renderTreeBuilder.AddContent(95, (item3.Cards.Count == 1) ? "card" : "cards");
						renderTreeBuilder.CloseElement();
					}
					if (list == null)
					{
						renderTreeBuilder.OpenElement(96, "div");
						renderTreeBuilder.AddAttribute(97, "class", "pile__cards");
						for (int num = 0; num < item3.Cards.Count; num++)
						{
							renderTreeBuilder.OpenComponent<CardBack>(98);
							renderTreeBuilder.AddComponentParameter(99, "Size", "mini");
							renderTreeBuilder.CloseComponent();
						}
						renderTreeBuilder.CloseElement();
					}
					else if (_view == "list")
					{
						renderTreeBuilder.OpenElement(100, "ul");
						renderTreeBuilder.AddAttribute(101, "class", "pile__list");
						foreach (var item4 in list)
						{
							CardDto item = item4.Item1;
							int? item2 = item4.Item2;
							renderTreeBuilder.OpenElement(102, "li");
							renderTreeBuilder.AddAttribute(103, "class", "pile__row");
							renderTreeBuilder.OpenElement(104, "span");
							renderTreeBuilder.AddAttribute(105, "class", "pile__pos " + ((item2 == 1) ? "pile__pos--top" : ""));
							renderTreeBuilder.AddContent(106, PosText(item2));
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(107, "\n                                ");
							renderTreeBuilder.OpenElement(108, "span");
							renderTreeBuilder.AddAttribute(109, "class", "pile__name");
							renderTreeBuilder.OpenElement(110, "span");
							renderTreeBuilder.AddAttribute(111, "class", "pile__title");
							renderTreeBuilder.AddContent(112, item.Name);
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(113, "\n                                    ");
							renderTreeBuilder.OpenElement(114, "span");
							renderTreeBuilder.AddAttribute(115, "class", "pile__meta");
							renderTreeBuilder.AddContent(116, Meta(item));
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(117, "\n                                ");
							renderTreeBuilder.OpenElement(118, "span");
							renderTreeBuilder.AddAttribute(119, "class", "pile__type");
							renderTreeBuilder.AddContent(120, TypeOf(item));
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(121, "\n                                ");
							renderTreeBuilder.OpenElement(122, "span");
							renderTreeBuilder.AddAttribute(123, "class", "pile__cost");
							renderTreeBuilder.AddContent(124, item.Cost?.ToString() ?? "–");
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(125, "\n                                ");
							renderTreeBuilder.OpenElement(126, "span");
							renderTreeBuilder.AddAttribute(127, "class", "pile__res");
							foreach (string item5 in Symbols(item))
							{
								renderTreeBuilder.OpenElement(128, "span");
								renderTreeBuilder.AddAttribute(129, "class", "pile__sym");
								renderTreeBuilder.AddAttribute(130, "style", "color:var(--res-" + item5 + ")");
								renderTreeBuilder.OpenComponent<Glyph>(131);
								renderTreeBuilder.AddComponentParameter(132, "Name", RuntimeHelpers.TypeCheck("res-" + item5));
								renderTreeBuilder.AddComponentParameter(133, "Size", RuntimeHelpers.TypeCheck(14));
								renderTreeBuilder.AddComponentParameter(134, "Title", RuntimeHelpers.TypeCheck(item5 + " resource"));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(135, "\n                                ");
							renderTreeBuilder.OpenElement(136, "span");
							renderTreeBuilder.AddAttribute(137, "class", "pile__set");
							renderTreeBuilder.AddContent(138, item.Set);
							renderTreeBuilder.CloseElement();
							AvailableActionDto rowAct = ActionFor(item);
							if (rowAct != null)
							{
								renderTreeBuilder.OpenComponent<Button>(139);
								renderTreeBuilder.AddComponentParameter(140, "Weight", "quiet");
								renderTreeBuilder.AddComponentParameter(141, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Use(rowAct))));
								renderTreeBuilder.AddAttribute(142, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
								{
									renderTreeBuilder2.AddContent(143, "Use");
								}));
								renderTreeBuilder.CloseComponent();
							}
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
					else
					{
						renderTreeBuilder.OpenElement(144, "div");
						renderTreeBuilder.AddAttribute(145, "class", "pile__cards");
						foreach (var (cardDto, num2) in list)
						{
							if (num2.HasValue)
							{
								int valueOrDefault = num2.GetValueOrDefault();
								renderTreeBuilder.OpenElement(146, "div");
								renderTreeBuilder.AddAttribute(147, "class", "pile__slot");
								renderTreeBuilder.OpenElement(148, "span");
								renderTreeBuilder.AddAttribute(149, "class", "pile__pos " + ((valueOrDefault == 1) ? "pile__pos--top" : ""));
								renderTreeBuilder.AddContent(150, (valueOrDefault == 1) ? "#1 top" : $"#{valueOrDefault}");
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.AddMarkupContent(151, "\n                                    ");
								renderTreeBuilder.OpenComponent<Card>(152);
								renderTreeBuilder.AddComponentParameter(153, "Art", RuntimeHelpers.TypeCheck(cardDto.ImageUrl));
								renderTreeBuilder.AddComponentParameter(154, "Name", RuntimeHelpers.TypeCheck(cardDto.Name));
								renderTreeBuilder.AddComponentParameter(155, "Size", "mini");
								renderTreeBuilder.AddComponentParameter(156, "ShowName", RuntimeHelpers.TypeCheck(value: true));
								renderTreeBuilder.AddComponentParameter(157, "AriaLabel", RuntimeHelpers.TypeCheck((valueOrDefault == 1) ? (cardDto.Name + ", top card") : $"{cardDto.Name}, card {valueOrDefault} from the top"));
								renderTreeBuilder.AddComponentParameter(158, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(cardDto.Type)));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.CloseElement();
							}
							else
							{
								AvailableActionDto act = ActionFor(cardDto);
								if (act != null)
								{
									renderTreeBuilder.OpenElement(159, "div");
									renderTreeBuilder.AddAttribute(160, "class", "pile__slot");
									renderTreeBuilder.OpenComponent<Card>(161);
									renderTreeBuilder.AddComponentParameter(162, "Art", RuntimeHelpers.TypeCheck(cardDto.ImageUrl));
									renderTreeBuilder.AddComponentParameter(163, "Name", RuntimeHelpers.TypeCheck(cardDto.Name));
									renderTreeBuilder.AddComponentParameter(164, "Size", "mini");
									renderTreeBuilder.AddComponentParameter(165, "ShowName", RuntimeHelpers.TypeCheck(value: true));
									renderTreeBuilder.AddComponentParameter(166, "AriaLabel", RuntimeHelpers.TypeCheck(cardDto.Name));
									renderTreeBuilder.AddComponentParameter(167, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(cardDto.Type)));
									renderTreeBuilder.CloseComponent();
									renderTreeBuilder.AddMarkupContent(168, "\n                                    ");
									renderTreeBuilder.OpenComponent<Button>(169);
									renderTreeBuilder.AddComponentParameter(170, "Weight", "quiet");
									renderTreeBuilder.AddComponentParameter(171, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Use(act))));
									renderTreeBuilder.AddAttribute(172, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
									{
										renderTreeBuilder2.AddContent(173, "Use");
									}));
									renderTreeBuilder.CloseComponent();
									renderTreeBuilder.CloseElement();
								}
								else
								{
									renderTreeBuilder.OpenComponent<Card>(174);
									renderTreeBuilder.AddComponentParameter(175, "Art", RuntimeHelpers.TypeCheck(cardDto.ImageUrl));
									renderTreeBuilder.AddComponentParameter(176, "Name", RuntimeHelpers.TypeCheck(cardDto.Name));
									renderTreeBuilder.AddComponentParameter(177, "Size", "mini");
									renderTreeBuilder.AddComponentParameter(178, "ShowName", RuntimeHelpers.TypeCheck(value: true));
									renderTreeBuilder.AddComponentParameter(179, "AriaLabel", RuntimeHelpers.TypeCheck(cardDto.Name));
									renderTreeBuilder.AddComponentParameter(180, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(cardDto.Type)));
									renderTreeBuilder.CloseComponent();
								}
							}
						}
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
				}
			}
		}));
		__builder.CloseComponent();
	}

	private AvailableActionDto? ActionFor(CardDto c)
	{
		if (Actions == null || !Actions.TryGetValue(c.UniqueId.ToString(), out AvailableActionDto value))
		{
			return null;
		}
		return value;
	}

	private async Task Use(AvailableActionDto action)
	{
		await OnClose.InvokeAsync();
		await OnUse.InvokeAsync(action);
	}

	protected override async Task OnParametersSetAsync()
	{
		if (Groups.Count == 0)
		{
			_openFor = null;
		}
		else
		{
			if (Groups == _openFor && Title == _titleFor)
			{
				return;
			}
			bool num = _openFor != null && Title == _titleFor;
			_openFor = Groups;
			_titleFor = Title;
			if (!num)
			{
				_query = "";
				_type = null;
				string text = await StoredView();
				if (text == null)
				{
					text = await DefaultView();
				}
				_view = text;
			}
		}
	}

	private async Task<string?> StoredView()
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-pile-view" });
			bool flag = ((text == "grid" || text == "list") ? true : false);
			return flag ? text : null;
		}
		catch
		{
			return null;
		}
	}

	private async Task<string> DefaultView()
	{
		try
		{
			double num = await JSRuntimeExtensions.InvokeAsync<double>(JS, "mcUi.viewportWidth", Array.Empty<object>());
			return (num > 0.0 && num <= 899.0) ? "list" : "grid";
		}
		catch
		{
			return "grid";
		}
	}

	private async Task Pick(string view)
	{
		_view = view;
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "mc-pile-view", view);
		}
		catch
		{
		}
	}

	private void Typed(ChangeEventArgs e)
	{
		_query = e.Value?.ToString() ?? "";
	}

	private void Clear()
	{
		_query = "";
		_type = null;
	}

	private int CountFor(string? type)
	{
		return VisibleCards.Count((CardDto c) => Matches(c) && (type == null || TypeOf(c) == type));
	}

	private List<(CardDto Card, int? Pos)> Shown(Group g)
	{
		List<(CardDto, int?)> list = new List<(CardDto, int?)>();
		for (int i = 0; i < g.Cards.Count; i++)
		{
			CardDto cardDto = g.Cards[i];
			if (Matches(cardDto) && (_type == null || !(TypeOf(cardDto) != _type)))
			{
				bool? topFirst = g.TopFirst;
				int? item = ((!topFirst.HasValue) ? ((int?)null) : new int?((topFirst == true) ? (i + 1) : (g.Cards.Count - i)));
				list.Add((cardDto, item));
			}
		}
		return list;
	}

	private bool Matches(CardDto c)
	{
		string q = _query.Trim();
		if (q.Length == 0)
		{
			return true;
		}
		if (!c.Name.Contains(q, StringComparison.OrdinalIgnoreCase))
		{
			string? text = c.Text;
			if ((text == null || !text.Contains(q, StringComparison.OrdinalIgnoreCase)) && !c.Traits.Any((string t) => t.Contains(q, StringComparison.OrdinalIgnoreCase)))
			{
				return c.Keywords.Any((string k) => k.Contains(q, StringComparison.OrdinalIgnoreCase));
			}
		}
		return true;
	}

	private static string TypeOf(CardDto c)
	{
		string text = ((!string.IsNullOrEmpty(c.Type)) ? c.Type : (c.CardType ?? ""));
		if (!(text == "SideScheme"))
		{
			if (text == "MainScheme")
			{
				return "Main scheme";
			}
			return text;
		}
		return "Side scheme";
	}

	private static string PosText(int? pos)
	{
		if (pos.HasValue)
		{
			if (pos != 1)
			{
				return $"#{pos}";
			}
			return "#1 top";
		}
		return "";
	}

	private static string Meta(CardDto c)
	{
		List<string> list = new List<string>();
		string text = TypeOf(c);
		if (text.Length > 0)
		{
			list.Add(text);
		}
		if (c.Cost.HasValue)
		{
			list.Add($"cost {c.Cost}");
		}
		if (!string.IsNullOrEmpty(c.Set))
		{
			list.Add(c.Set);
		}
		return string.Join(" · ", list);
	}

	private static IEnumerable<string> Symbols(CardDto c)
	{
		return (from r in c.Resources ?? new List<CardResourceDto>()
			where r.Amount > 0
			select (Sym: r.Symbol?.ToLowerInvariant(), Amount: r.Amount)).Where(((string Sym, int Amount) r) =>
		{
			switch (r.Sym)
			{
			case "physical":
			case "mental":
			case "energy":
			case "wild":
				return true;
			default:
				return false;
			}
		}).SelectMany(((string Sym, int Amount) r) => Enumerable.Repeat(r.Sym, r.Amount));
	}
}
