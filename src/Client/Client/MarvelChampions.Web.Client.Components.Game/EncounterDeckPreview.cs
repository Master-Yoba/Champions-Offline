using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Library;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Sections;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class EncounterDeckPreview : ComponentBase
{
	private enum State
	{
		Idle,
		Loading,
		Ready,
		Missing
	}

	private sealed record TypeInfo(string Key, string Label, string Color);

	private State state;

	private EncounterPreviewDto? preview;

	private string? loadedKey;

	private bool open;

	private string? filter;

	private List<CardViewer.ViewerCard> viewerCards = new List<CardViewer.ViewerCard>();

	private int viewIndex = -1;

	private const int MaxBoost = 3;

	private static readonly TypeInfo[] Types = new TypeInfo[6]
	{
		new TypeInfo("Treachery", "Treacheries", "var(--encdeck-treachery)"),
		new TypeInfo("Attachment", "Attachments", "var(--encdeck-attachment)"),
		new TypeInfo("Minion", "Minions", "var(--encdeck-minion)"),
		new TypeInfo("SideScheme", "Side schemes", "var(--encdeck-scheme)"),
		new TypeInfo("Environment", "Environments", "var(--encdeck-environment)"),
		new TypeInfo("Other", "Other", "var(--encdeck-other)")
	};

	[Parameter]
	public string? VillainId { get; set; }

	[Parameter]
	public List<string>? Modules { get; set; }

	[Parameter]
	public bool Expert { get; set; }

	[Parameter]
	public string? Title { get; set; }

	[Parameter]
	public string? Class { get; set; }

	private IEnumerable<EncounterPreviewCardDto> DeckCards => preview?.Sets.SelectMany((EncounterPreviewSetDto s) => s.Cards) ?? Enumerable.Empty<EncounterPreviewCardDto>();

	private IEnumerable<EncounterPreviewCardDto> AllCards => DeckCards.Concat(preview?.InPlay ?? new List<EncounterPreviewCardDto>());

	private IEnumerable<string> SetNames => preview?.Sets.Select((EncounterPreviewSetDto s) => s.Name) ?? Enumerable.Empty<string>();

	private string Key => $"{VillainId}|{string.Join(",", Modules ?? new List<string>())}|{Expert}";

	private string BoostLine
	{
		get
		{
			int num = DeckCards.Sum((EncounterPreviewCardDto c) => c.Count);
			int num2 = DeckCards.Sum((EncounterPreviewCardDto c) => c.BoostIcons * c.Count);
			int value = DeckCards.Where((EncounterPreviewCardDto c) => c.BoostIcons >= 2).Sum((EncounterPreviewCardDto c) => c.Count);
			int num3 = DeckCards.Where((EncounterPreviewCardDto c) => c.BoostStar).Sum((EncounterPreviewCardDto c) => c.Count);
			string text = $"{num2} icons in all, {((num == 0) ? 0.0 : ((double)num2 / (double)num)):0.0} a card. {value} cards add 2 or more.";
			if (num3 <= 0)
			{
				return text;
			}
			return $"{text} {num3} have a boost ability.";
		}
	}

	private string MinionLine
	{
		get
		{
			List<EncounterPreviewCardDto> source = DeckCards.Where((EncounterPreviewCardDto c) => TypeKey(c.Type) == "Minion").ToList();
			int num = source.Sum((EncounterPreviewCardDto c) => c.Count);
			if (num == 0)
			{
				return "0";
			}
			return $"{num} · {source.Sum((EncounterPreviewCardDto c) => c.Health.GetValueOrDefault() * c.Count)} HP · {source.Sum((EncounterPreviewCardDto c) => c.Attack.GetValueOrDefault() * c.Count)} ATK";
		}
	}

	private string KeywordLine
	{
		get
		{
			IEnumerable<string> values = from x in AllCards.SelectMany((EncounterPreviewCardDto c) => c.Keywords.Select((string k) => (k: k, Count: c.Count)))
				group x by x.k into g
				select $"{g.Key} ×{g.Sum(((string k, int Count) x) => x.Count)}";
			return string.Join(" · ", values);
		}
	}

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (string.IsNullOrWhiteSpace(VillainId))
		{
			return;
		}
		__builder.OpenElement(0, "button");
		__builder.AddAttribute(1, "type", "button");
		__builder.AddAttribute(2, "class", "encdeck-btn " + Class);
		__builder.AddAttribute(3, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)OpenAsync));
		__builder.AddAttribute(4, "disabled", state == State.Missing);
		__builder.AddAttribute(5, "title", (state == State.Missing) ? "No preview for this combination" : "See every card in the encounter deck");
		__builder.OpenComponent<Glyph>(6);
		__builder.AddComponentParameter(7, "Name", "deck");
		__builder.AddComponentParameter(8, "Size", RuntimeHelpers.TypeCheck(16));
		__builder.CloseComponent();
		__builder.AddMarkupContent(9, "\n        ");
		__builder.AddMarkupContent(10, "<span>Encounter deck</span>");
		if (preview != null)
		{
			__builder.AddMarkupContent(11, "<span class=\"encdeck-btn__dot\" aria-hidden=\"true\">·</span>\n            ");
			__builder.OpenElement(12, "b");
			__builder.AddContent(13, preview.DeckCount);
			__builder.AddContent(14, " cards");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (!open && viewIndex < 0)
		{
			return;
		}
		__builder.OpenComponent<SectionContent>(15);
		__builder.AddComponentParameter(16, "SectionName", RuntimeHelpers.TypeCheck("page-overlays"));
		__builder.AddAttribute(17, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenComponent<Sheet>(18);
			renderTreeBuilder.AddComponentParameter(19, "Open", RuntimeHelpers.TypeCheck(open));
			renderTreeBuilder.AddComponentParameter(20, "Title", RuntimeHelpers.TypeCheck("Encounter deck · " + (Title ?? preview?.VillainName)));
			renderTreeBuilder.AddComponentParameter(21, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
			{
				open = false;
			})));
			renderTreeBuilder.AddComponentParameter(22, "Class", "encdeck-sheet");
			renderTreeBuilder.AddAttribute(23, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				if (preview == null)
				{
					renderTreeBuilder2.OpenElement(24, "p");
					renderTreeBuilder2.AddAttribute(25, "class", "t-small t-ink-3");
					renderTreeBuilder2.AddContent(26, (state == State.Missing) ? "No preview for this combination." : "Building the deck...");
					renderTreeBuilder2.CloseElement();
				}
				else
				{
					renderTreeBuilder2.OpenElement(27, "div");
					renderTreeBuilder2.AddAttribute(28, "class", "encdeck");
					renderTreeBuilder2.OpenElement(29, "header");
					renderTreeBuilder2.AddAttribute(30, "class", "encdeck__head");
					renderTreeBuilder2.OpenElement(31, "div");
					renderTreeBuilder2.AddAttribute(32, "class", "encdeck__sets");
					renderTreeBuilder2.AddContent(33, string.Join(" · ", SetNames));
					renderTreeBuilder2.AddContent(34, preview.Expert ? " · Expert" : "");
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.AddMarkupContent(35, "\n                        ");
					renderTreeBuilder2.OpenElement(36, "div");
					renderTreeBuilder2.AddAttribute(37, "class", "encdeck__total");
					renderTreeBuilder2.OpenElement(38, "span");
					renderTreeBuilder2.AddAttribute(39, "class", "encdeck__n");
					renderTreeBuilder2.AddContent(40, preview.DeckCount);
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.AddMarkupContent(41, "\n                            ");
					renderTreeBuilder2.OpenElement(42, "span");
					renderTreeBuilder2.AddAttribute(43, "class", "t-small t-ink-3");
					renderTreeBuilder2.AddContent(44, "cards in the deck");
					renderTreeBuilder2.AddContent(45, (preview.InPlay.Count > 0) ? $", {preview.InPlay.Count} more start in play" : "");
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.CloseElement();
					if (!string.IsNullOrEmpty(preview.Note))
					{
						renderTreeBuilder2.OpenElement(46, "p");
						renderTreeBuilder2.AddAttribute(47, "class", "encdeck__note");
						renderTreeBuilder2.AddContent(48, preview.Note);
						renderTreeBuilder2.CloseElement();
					}
					renderTreeBuilder2.OpenElement(49, "div");
					renderTreeBuilder2.AddAttribute(50, "class", "encdeck__summary");
					renderTreeBuilder2.OpenElement(51, "section");
					renderTreeBuilder2.AddAttribute(52, "class", "encdeck__tile");
					renderTreeBuilder2.AddMarkupContent(53, "<h4>What it's made of</h4>\n                            ");
					renderTreeBuilder2.OpenElement(54, "div");
					renderTreeBuilder2.AddAttribute(55, "class", "encdeck__stack");
					TypeInfo[] types = Types;
					foreach (TypeInfo typeInfo in types)
					{
						int num = Count(typeInfo.Key);
						if (num > 0)
						{
							renderTreeBuilder2.OpenElement(56, "i");
							renderTreeBuilder2.AddAttribute(57, "style", "flex-grow:" + num + "; background:" + typeInfo.Color);
							renderTreeBuilder2.AddAttribute(58, "title", $"{typeInfo.Label}: {num}");
							renderTreeBuilder2.CloseElement();
						}
					}
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.AddMarkupContent(59, "\n                            ");
					renderTreeBuilder2.OpenElement(60, "dl");
					renderTreeBuilder2.AddAttribute(61, "class", "encdeck__legend");
					types = Types;
					foreach (TypeInfo typeInfo2 in types)
					{
						int num2 = Count(typeInfo2.Key);
						if (num2 != 0)
						{
							renderTreeBuilder2.OpenElement(62, "div");
							renderTreeBuilder2.OpenElement(63, "dt");
							renderTreeBuilder2.OpenElement(64, "i");
							renderTreeBuilder2.AddAttribute(65, "style", "background:" + typeInfo2.Color);
							renderTreeBuilder2.CloseElement();
							renderTreeBuilder2.AddContent(66, typeInfo2.Label);
							renderTreeBuilder2.CloseElement();
							renderTreeBuilder2.OpenElement(67, "dd");
							renderTreeBuilder2.AddContent(68, num2);
							renderTreeBuilder2.CloseElement();
							renderTreeBuilder2.CloseElement();
						}
					}
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.AddMarkupContent(69, "\n                        ");
					renderTreeBuilder2.OpenElement(70, "section");
					renderTreeBuilder2.AddAttribute(71, "class", "encdeck__tile");
					renderTreeBuilder2.AddMarkupContent(72, "<h4>Boost icons per card</h4>\n                            ");
					renderTreeBuilder2.OpenElement(73, "div");
					renderTreeBuilder2.AddAttribute(74, "class", "encdeck__hist");
					int j;
					for (j = 0; j <= 3; j++)
					{
						int num3 = DeckCards.Where((EncounterPreviewCardDto c) => Math.Min(c.BoostIcons, 3) == j).Sum((EncounterPreviewCardDto c) => c.Count);
						renderTreeBuilder2.OpenElement(75, "div");
						renderTreeBuilder2.AddAttribute(76, "class", "encdeck__col");
						renderTreeBuilder2.OpenElement(77, "span");
						renderTreeBuilder2.AddAttribute(78, "class", "encdeck__colN");
						renderTreeBuilder2.AddContent(79, num3);
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.AddMarkupContent(80, "\n                                        ");
						renderTreeBuilder2.OpenElement(81, "span");
						renderTreeBuilder2.AddAttribute(82, "class", "encdeck__bar");
						renderTreeBuilder2.AddAttribute(83, "style", "height:" + BarHeight(num3) + "px");
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.AddMarkupContent(84, "\n                                        ");
						renderTreeBuilder2.OpenElement(85, "span");
						renderTreeBuilder2.AddAttribute(86, "class", "encdeck__colK");
						renderTreeBuilder2.AddContent(87, (j == 3) ? $"{j}+" : j.ToString());
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.CloseElement();
					}
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.AddMarkupContent(88, "\n                            ");
					renderTreeBuilder2.OpenElement(89, "p");
					renderTreeBuilder2.AddAttribute(90, "class", "t-small t-ink-2");
					renderTreeBuilder2.AddContent(91, BoostLine);
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.AddMarkupContent(92, "\n                        ");
					renderTreeBuilder2.OpenElement(93, "section");
					renderTreeBuilder2.AddAttribute(94, "class", "encdeck__tile");
					renderTreeBuilder2.AddMarkupContent(95, "<h4>Pressure</h4>\n                            ");
					renderTreeBuilder2.OpenElement(96, "dl");
					renderTreeBuilder2.AddAttribute(97, "class", "encdeck__facts");
					renderTreeBuilder2.OpenElement(98, "div");
					renderTreeBuilder2.AddMarkupContent(99, "<dt>Acceleration icons</dt>");
					renderTreeBuilder2.OpenElement(100, "dd");
					renderTreeBuilder2.AddContent(101, AllCards.Sum((EncounterPreviewCardDto c) => c.Acceleration * c.Count));
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.AddMarkupContent(102, "\n                                ");
					renderTreeBuilder2.OpenElement(103, "div");
					renderTreeBuilder2.AddMarkupContent(104, "<dt>Hazard icons</dt>");
					renderTreeBuilder2.OpenElement(105, "dd");
					renderTreeBuilder2.AddContent(106, AllCards.Sum((EncounterPreviewCardDto c) => c.Hazard * c.Count));
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.AddMarkupContent(107, "\n                                ");
					renderTreeBuilder2.OpenElement(108, "div");
					renderTreeBuilder2.AddMarkupContent(109, "<dt>Crisis icons</dt>");
					renderTreeBuilder2.OpenElement(110, "dd");
					renderTreeBuilder2.AddContent(111, AllCards.Sum((EncounterPreviewCardDto c) => c.Crisis * c.Count));
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.AddMarkupContent(112, "\n                                ");
					renderTreeBuilder2.OpenElement(113, "div");
					renderTreeBuilder2.AddMarkupContent(114, "<dt>Minions</dt>");
					renderTreeBuilder2.OpenElement(115, "dd");
					renderTreeBuilder2.AddContent(116, MinionLine);
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.AddMarkupContent(117, "\n                                ");
					renderTreeBuilder2.OpenElement(118, "div");
					renderTreeBuilder2.AddMarkupContent(119, "<dt>Surge cards</dt>");
					renderTreeBuilder2.OpenElement(120, "dd");
					renderTreeBuilder2.AddContent(121, DeckCards.Where((EncounterPreviewCardDto c) => c.Surge).Sum((EncounterPreviewCardDto c) => c.Count));
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.CloseElement();
					if (KeywordLine.Length > 0)
					{
						renderTreeBuilder2.OpenElement(122, "p");
						renderTreeBuilder2.AddAttribute(123, "class", "t-small t-ink-2");
						renderTreeBuilder2.AddContent(124, KeywordLine);
						renderTreeBuilder2.CloseElement();
					}
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.AddMarkupContent(125, "\n\n                    ");
					renderTreeBuilder2.OpenElement(126, "div");
					renderTreeBuilder2.AddAttribute(127, "class", "encdeck__stages");
					if (preview.Villains.Count > 0)
					{
						renderTreeBuilder2.OpenElement(128, "section");
						renderTreeBuilder2.AddMarkupContent(129, "<h4>Villain</h4>\n                                ");
						renderTreeBuilder2.OpenElement(130, "div");
						renderTreeBuilder2.AddAttribute(131, "class", "encdeck__row");
						foreach (EncounterPreviewCardDto villain in preview.Villains)
						{
							renderTreeBuilder2.AddContent(132, Thumb(villain, null));
						}
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.CloseElement();
					}
					if (preview.MainSchemes.Count > 0)
					{
						renderTreeBuilder2.OpenElement(133, "section");
						renderTreeBuilder2.AddMarkupContent(134, "<h4>Main scheme</h4>\n                                ");
						renderTreeBuilder2.OpenElement(135, "div");
						renderTreeBuilder2.AddAttribute(136, "class", "encdeck__row");
						foreach (EncounterPreviewCardDto mainScheme in preview.MainSchemes)
						{
							renderTreeBuilder2.AddContent(137, Thumb(mainScheme, null));
						}
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.CloseElement();
					}
					if (preview.InPlay.Count > 0)
					{
						renderTreeBuilder2.OpenElement(138, "section");
						renderTreeBuilder2.AddMarkupContent(139, "<h4>Starts in play</h4>\n                                ");
						renderTreeBuilder2.OpenElement(140, "div");
						renderTreeBuilder2.AddAttribute(141, "class", "encdeck__row");
						foreach (EncounterPreviewCardDto item in preview.InPlay)
						{
							renderTreeBuilder2.AddContent(142, Thumb(item, item.Where));
						}
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.CloseElement();
					}
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.AddMarkupContent(143, "\n\n                    ");
					renderTreeBuilder2.OpenElement(144, "div");
					renderTreeBuilder2.AddAttribute(145, "class", "encdeck__filters");
					renderTreeBuilder2.AddAttribute(146, "role", "group");
					renderTreeBuilder2.AddAttribute(147, "aria-label", "Card type");
					renderTreeBuilder2.OpenElement(148, "button");
					renderTreeBuilder2.AddAttribute(149, "type", "button");
					renderTreeBuilder2.AddAttribute(150, "aria-pressed", filter == null);
					renderTreeBuilder2.AddAttribute(151, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						filter = null;
					}));
					renderTreeBuilder2.AddContent(152, "All ");
					renderTreeBuilder2.OpenElement(153, "b");
					renderTreeBuilder2.AddContent(154, preview.DeckCount);
					renderTreeBuilder2.CloseElement();
					renderTreeBuilder2.CloseElement();
					types = Types;
					foreach (TypeInfo typeInfo3 in types)
					{
						int num4 = Count(typeInfo3.Key);
						if (num4 != 0)
						{
							string key = typeInfo3.Key;
							renderTreeBuilder2.OpenElement(155, "button");
							renderTreeBuilder2.AddAttribute(156, "type", "button");
							renderTreeBuilder2.AddAttribute(157, "aria-pressed", filter == key);
							renderTreeBuilder2.AddAttribute(158, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								filter = key;
							}));
							renderTreeBuilder2.OpenElement(159, "i");
							renderTreeBuilder2.AddAttribute(160, "style", "background:" + typeInfo3.Color);
							renderTreeBuilder2.CloseElement();
							renderTreeBuilder2.AddContent(161, typeInfo3.Label);
							renderTreeBuilder2.AddContent(162, " ");
							renderTreeBuilder2.OpenElement(163, "b");
							renderTreeBuilder2.AddContent(164, num4);
							renderTreeBuilder2.CloseElement();
							renderTreeBuilder2.CloseElement();
						}
					}
					renderTreeBuilder2.CloseElement();
					foreach (EncounterPreviewSetDto set in preview.Sets)
					{
						List<EncounterPreviewCardDto> list = set.Cards.Where((EncounterPreviewCardDto c) => filter == null || TypeKey(c.Type) == filter).ToList();
						if (list.Count != 0)
						{
							renderTreeBuilder2.OpenElement(165, "section");
							renderTreeBuilder2.AddAttribute(166, "class", "encdeck__set");
							renderTreeBuilder2.OpenElement(167, "header");
							renderTreeBuilder2.OpenElement(168, "h5");
							renderTreeBuilder2.AddContent(169, set.Name);
							renderTreeBuilder2.CloseElement();
							renderTreeBuilder2.AddMarkupContent(170, "\n                                ");
							renderTreeBuilder2.OpenElement(171, "span");
							renderTreeBuilder2.AddAttribute(172, "class", "t-small t-ink-2");
							renderTreeBuilder2.AddContent(173, set.Cards.Sum((EncounterPreviewCardDto c) => c.Count));
							renderTreeBuilder2.AddContent(174, " cards");
							renderTreeBuilder2.CloseElement();
							renderTreeBuilder2.AddMarkupContent(175, "\n                                ");
							renderTreeBuilder2.OpenElement(176, "span");
							renderTreeBuilder2.AddAttribute(177, "class", "t-label");
							renderTreeBuilder2.AddContent(178, KindLabel(set.Kind));
							renderTreeBuilder2.CloseElement();
							if (set.ModuleId != null)
							{
								renderTreeBuilder2.OpenElement(179, "a");
								renderTreeBuilder2.AddAttribute(180, "class", "encdeck__lib");
								renderTreeBuilder2.AddAttribute(181, "href", "/cards?set=" + Uri.EscapeDataString(set.ModuleId));
								renderTreeBuilder2.AddAttribute(182, "target", "_blank");
								renderTreeBuilder2.AddContent(183, "In the card library");
								renderTreeBuilder2.CloseElement();
							}
							renderTreeBuilder2.CloseElement();
							renderTreeBuilder2.AddMarkupContent(184, "\n                            ");
							renderTreeBuilder2.OpenElement(185, "div");
							renderTreeBuilder2.AddAttribute(186, "class", "encdeck__grid");
							foreach (EncounterPreviewCardDto item2 in list)
							{
								renderTreeBuilder2.AddContent(187, Card(item2));
							}
							renderTreeBuilder2.CloseElement();
							renderTreeBuilder2.CloseElement();
						}
					}
					if (preview.SetAside.Count > 0 && filter == null)
					{
						renderTreeBuilder2.OpenElement(188, "section");
						renderTreeBuilder2.AddAttribute(189, "class", "encdeck__set");
						renderTreeBuilder2.AddMarkupContent(190, "<header><h5>Set aside</h5>\n                                <span class=\"t-small t-ink-2\">may join the game later</span></header>\n                            ");
						renderTreeBuilder2.OpenElement(191, "div");
						renderTreeBuilder2.AddAttribute(192, "class", "encdeck__grid");
						foreach (EncounterPreviewCardDto item3 in preview.SetAside)
						{
							renderTreeBuilder2.AddContent(193, Card(item3));
						}
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.CloseElement();
					}
					renderTreeBuilder2.AddMarkupContent(194, "<p class=\"t-small t-ink-3\">Your hero's obligation and nemesis set are added at setup too.</p>");
					renderTreeBuilder2.CloseElement();
				}
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(195, "\n\n        ");
			renderTreeBuilder.OpenComponent<CardViewer>(196);
			renderTreeBuilder.AddComponentParameter(197, "Cards", RuntimeHelpers.TypeCheck(viewerCards));
			renderTreeBuilder.AddComponentParameter(198, "Index", RuntimeHelpers.TypeCheck(viewIndex));
			renderTreeBuilder.AddComponentParameter(199, "IndexChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (int i) =>
			{
				viewIndex = i;
			})));
			renderTreeBuilder.CloseComponent();
		}));
		__builder.CloseComponent();
	}

	private static string TypeKey(string type)
	{
		string t = (type ?? "").Replace(" ", "");
		if (!Types.Any((TypeInfo x) => x.Key.Equals(t, StringComparison.OrdinalIgnoreCase)))
		{
			return "Other";
		}
		return Types.First((TypeInfo x) => x.Key.Equals(t, StringComparison.OrdinalIgnoreCase)).Key;
	}

	private int Count(string key)
	{
		return DeckCards.Where((EncounterPreviewCardDto c) => TypeKey(c.Type) == key).Sum((EncounterPreviewCardDto c) => c.Count);
	}

	protected override async Task OnParametersSetAsync()
	{
		if (!string.IsNullOrWhiteSpace(VillainId) && !(Key == loadedKey))
		{
			loadedKey = Key;
			await LoadAsync();
		}
	}

	private async Task LoadAsync()
	{
		string key = loadedKey;
		state = State.Loading;
		preview = null;
		try
		{
			string requestUri = $"api/library/encounter?villain={Uri.EscapeDataString(VillainId)}&modules={Uri.EscapeDataString(string.Join(",", Modules ?? new List<string>()))}&expert={(Expert ? "true" : "false")}";
			EncounterPreviewDto encounterPreviewDto = await Http.GetFromJsonAsync<EncounterPreviewDto>(requestUri);
			if (!(key != loadedKey))
			{
				preview = encounterPreviewDto;
				state = ((encounterPreviewDto == null) ? State.Missing : State.Ready);
			}
		}
		catch
		{
			if (key == loadedKey)
			{
				state = State.Missing;
			}
		}
	}

	private async Task OpenAsync()
	{
		filter = null;
		open = true;
		if (preview == null && state != State.Loading)
		{
			await LoadAsync();
		}
	}

	private int BarHeight(int n)
	{
		int num = (from i in Enumerable.Range(0, 4)
			select DeckCards.Where((EncounterPreviewCardDto c) => Math.Min(c.BoostIcons, 3) == i).Sum((EncounterPreviewCardDto c) => c.Count)).DefaultIfEmpty(1).Max();
		if (num != 0)
		{
			return Math.Max(2, (int)Math.Round(48.0 * (double)n / (double)num));
		}
		return 2;
	}

	private static string KindLabel(string kind)
	{
		if (!(kind == "Difficulty"))
		{
			if (kind == "Modular")
			{
				return "Modular set";
			}
			return "Scenario";
		}
		return "Difficulty set";
	}

	private void View(EncounterPreviewCardDto card, string? where)
	{
		viewerCards = new List<CardViewer.ViewerCard>
		{
			new CardViewer.ViewerCard(card.Name, card.Type, where ?? card.Set, card.ImageUrl, card.Count)
		};
		viewIndex = 0;
	}

	private RenderFragment Thumb(EncounterPreviewCardDto c, string? where)
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(200, "figure");
			__builder2.AddAttribute(201, "class", "encdeck__thumb " + (c.Wide ? "is-wide" : ""));
			__builder2.OpenElement(202, "button");
			__builder2.AddAttribute(203, "type", "button");
			__builder2.AddAttribute(204, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				View(c, where);
			}));
			__builder2.AddAttribute(205, "aria-label", "View " + c.Name);
			__builder2.OpenElement(206, "img");
			__builder2.AddAttribute(207, "src", c.ImageUrl);
			__builder2.AddAttribute(208, "alt");
			__builder2.AddAttribute(209, "loading", "lazy");
			__builder2.CloseElement();
			__builder2.CloseElement();
			__builder2.AddMarkupContent(210, "\n        ");
			__builder2.OpenElement(211, "figcaption");
			__builder2.AddContent(212, where ?? c.Name);
			__builder2.CloseElement();
			__builder2.CloseElement();
		};
	}

	private RenderFragment Card(EncounterPreviewCardDto c)
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(213, "button");
			__builder2.AddAttribute(214, "type", "button");
			__builder2.AddAttribute(215, "class", "encdeck__card " + (c.Wide ? "is-wide" : ""));
			__builder2.AddAttribute(216, "style", "--c:" + Types.First((TypeInfo t) => t.Key == TypeKey(c.Type)).Color);
			__builder2.AddAttribute(217, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				View(c, null);
			}));
			__builder2.AddAttribute(218, "aria-label", $"{c.Name}, {c.Type}, {c.Count} {((c.Count == 1) ? "copy" : "copies")}");
			__builder2.OpenElement(219, "span");
			__builder2.AddAttribute(220, "class", "encdeck__art");
			__builder2.OpenElement(221, "img");
			__builder2.AddAttribute(222, "src", c.ImageUrl);
			__builder2.AddAttribute(223, "alt");
			__builder2.AddAttribute(224, "loading", "lazy");
			__builder2.CloseElement();
			__builder2.AddMarkupContent(225, "\n            ");
			__builder2.OpenElement(226, "span");
			__builder2.AddAttribute(227, "class", "encdeck__count");
			__builder2.AddMarkupContent(228, "×");
			__builder2.AddContent(229, c.Count);
			__builder2.CloseElement();
			__builder2.AddMarkupContent(230, "\n            <span class=\"encdeck__type\"></span>");
			__builder2.CloseElement();
			__builder2.AddMarkupContent(231, "\n        ");
			__builder2.OpenElement(232, "span");
			__builder2.AddAttribute(233, "class", "encdeck__name");
			__builder2.AddContent(234, c.Name);
			__builder2.CloseElement();
			__builder2.AddMarkupContent(235, "\n        ");
			__builder2.OpenElement(236, "span");
			__builder2.AddAttribute(237, "class", "encdeck__meta");
			if (c.BoostIcons > 0)
			{
				__builder2.OpenElement(238, "span");
				__builder2.AddAttribute(239, "class", "encdeck__pips");
				__builder2.AddAttribute(240, "title", $"{c.BoostIcons} boost icon{((c.BoostIcons == 1) ? "" : "s")}");
				for (int num = 0; num < c.BoostIcons; num++)
				{
					__builder2.AddMarkupContent(241, "<i></i>");
				}
				__builder2.CloseElement();
			}
			else
			{
				__builder2.AddMarkupContent(242, "<span>no boost</span>");
			}
			if (c.BoostStar)
			{
				__builder2.AddMarkupContent(243, "<span title=\"Boost ability\">★</span>");
			}
			if (c.Health.HasValue)
			{
				__builder2.OpenElement(244, "span");
				__builder2.AddContent(245, c.Health);
				__builder2.AddContent(246, " HP");
				__builder2.CloseElement();
			}
			if (c.Surge)
			{
				__builder2.AddMarkupContent(247, "<span>Surge</span>");
			}
			__builder2.CloseElement();
			__builder2.CloseElement();
		};
	}
}
