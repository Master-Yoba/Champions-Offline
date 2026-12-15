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

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class DebugSheet : ComponentBase
{
	public sealed record Cmd(string CommandType, string SourceDeck, int SourceIndex, int TargetPosition, string? CardName, bool Reveal, Guid? CardUniqueId = null);

	private sealed record Row(CardDto Card, int Index);

	private const string EncDeck = "EncounterDeck";

	private const string EncDisc = "EncounterDiscard";

	private const string PlrDeck = "PlayerDeck";

	private const string PlrDisc = "PlayerDiscard";

	private const string VillainDeckPrefix = "VillainDeck:";

	private const string SetActive = "SetActiveVillain";

	private const string BigAppleMoveTo = "BigAppleMoveTo";

	private const string BigAppleQuell = "BigAppleQuell";

	private const string BigAppleLead = "BigAppleLeadCounter";

	private const string BigAppleAdvance = "BigAppleAdvance";

	private static readonly (string Key, string Label)[] Tabs = new (string, string)[4]
	{
		("EncounterDeck", "Encounter"),
		("EncounterDiscard", "Enc. discard"),
		("PlayerDeck", "Player"),
		("PlayerDiscard", "Discard")
	};

	private static readonly (string Cmd, string Label)[] ScenarioActions = new (string, string)[6]
	{
		("PlayNextGift", "Next gift"),
		("AddAccelerationToken", "Acceleration token"),
		("AddCharmCounter", "Charm counter"),
		("AddGrowthCounter", "Growth counter"),
		("FlipEnchantment", "Flip enchantment"),
		("AdvanceStryfesGrasp", "Advance Stryfe's Grasp")
	};

	private static readonly string[] Types = new string[8] { "Minion", "Treachery", "Attachment", "Ally", "Event", "Support", "Upgrade", "Resource" };

	private string _tab = "EncounterDeck";

	private string _search = "";

	private string _type = "";

	private string _stone = "";

	private int _picked = -1;

	private string _pickedTab = "EncounterDeck";

	private bool _confirmReset;

	[Parameter]
	public bool Open { get; set; }

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Parameter]
	public GameStateSnapshot? GameState { get; set; }

	[Parameter]
	public PlayerStateDto? Me { get; set; }

	[Parameter]
	public EventCallback<Cmd> OnCommand { get; set; }

	[Parameter]
	public EventCallback OnReset { get; set; }

	private CityMapDto? City
	{
		get
		{
			CityMapDto cityMapDto = GameState?.CityMap;
			if (cityMapDto != null)
			{
				List<CityRowDto> rows = cityMapDto.Rows;
				if (rows != null && rows.Count > 0)
				{
					return cityMapDto;
				}
			}
			return null;
		}
	}

	private List<(string Cmd, string Label)> McdcModuleActions
	{
		get
		{
			List<(string, string)> list = new List<(string, string)>();
			if (Villains.Any((VillainStateDto v) => v.Name == "Punisher"))
			{
				list.Add(("FlipTargetLock", "Flip Target Lock"));
			}
			if (GameState?.SideSchemes?.FirstOrDefault((SchemeStateDto s) => s.Name == "SWAT") != null)
			{
				list.Add(("AddWantedCounter", "SWAT wanted counter"));
			}
			GameStateSnapshot? gameState = GameState;
			if (gameState != null && gameState.Environments?.Any((CardDto e) => e.Name == "Punisher's Hit List") == true)
			{
				list.Add(("AddHitCounter", "Hit List counter"));
			}
			return list;
		}
	}

	private IEnumerable<(string Key, string Label)> AllTabs => Tabs.Concat((GameState?.VillainEncounterDecks ?? new Dictionary<string, List<CardDto>>()).Keys.Select((string n) => ("VillainDeck:" + n, n: n)));

	private List<VillainStateDto> Villains
	{
		get
		{
			List<VillainStateDto> list = new List<VillainStateDto>();
			VillainStateDto villainStateDto = GameState?.Villain;
			if (villainStateDto != null)
			{
				list.Add(villainStateDto);
			}
			List<VillainStateDto> list2 = GameState?.AdditionalVillains;
			if (list2 != null)
			{
				list.AddRange(list2);
			}
			return list;
		}
	}

	private List<CardDto> Stones => GameState?.InfinityStoneDeck ?? new List<CardDto>();

	private CardDto? Selected
	{
		get
		{
			if (_picked < 0 || _picked >= Cards(_tab).Count)
			{
				return null;
			}
			return Cards(_tab)[_picked];
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<Sheet>(0);
		__builder.AddComponentParameter(1, "Open", RuntimeHelpers.TypeCheck(Open));
		__builder.AddComponentParameter(2, "Title", "Debug");
		__builder.AddComponentParameter(3, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnClose)));
		__builder.AddComponentParameter(4, "Class", "sheet--debug");
		__builder.AddAttribute(5, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(6, "<p class=\"t-small t-danger\">\n        These change a live game and cannot be undone.\n    </p>\n\n    ");
			renderTreeBuilder.OpenElement(7, "section");
			renderTreeBuilder.AddAttribute(8, "class", "dbg__group");
			renderTreeBuilder.AddMarkupContent(9, "<h3 class=\"t-label\">Scenario</h3>\n        ");
			renderTreeBuilder.OpenElement(10, "div");
			renderTreeBuilder.AddAttribute(11, "class", "dbg__acts");
			(string, string)[] scenarioActions = ScenarioActions;
			for (int i = 0; i < scenarioActions.Length; i++)
			{
				(string, string) tuple = scenarioActions[i];
				string item = tuple.Item1;
				string label = tuple.Item2;
				string c = item;
				renderTreeBuilder.OpenComponent<Button>(12);
				renderTreeBuilder.AddComponentParameter(13, "Size", "sm");
				renderTreeBuilder.AddComponentParameter(14, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Fire(c, null, 0, 0, reveal: true))));
				renderTreeBuilder.AddAttribute(15, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(16, label);
				}));
				renderTreeBuilder.CloseComponent();
			}
			renderTreeBuilder.CloseElement();
			if (Stones.Count > 0)
			{
				renderTreeBuilder.OpenElement(17, "div");
				renderTreeBuilder.AddAttribute(18, "class", "dbg__acts");
				renderTreeBuilder.OpenElement(19, "select");
				renderTreeBuilder.AddAttribute(20, "class", "field__input dbg__pick");
				renderTreeBuilder.AddAttribute(21, "value", BindConverter.FormatValue(_stone));
				renderTreeBuilder.AddAttribute(22, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					_stone = __value;
				}, _stone));
				renderTreeBuilder.SetUpdatesAttributeName("value");
				renderTreeBuilder.OpenElement(23, "option");
				renderTreeBuilder.AddAttribute(24, "value");
				renderTreeBuilder.AddContent(25, "Top stone");
				renderTreeBuilder.CloseElement();
				foreach (CardDto stone in Stones)
				{
					renderTreeBuilder.OpenElement(26, "option");
					renderTreeBuilder.AddAttribute(27, "value", stone.Name);
					renderTreeBuilder.AddContent(28, stone.Name);
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(29, "\n                ");
				renderTreeBuilder.OpenComponent<Button>(30);
				renderTreeBuilder.AddComponentParameter(31, "Size", "sm");
				renderTreeBuilder.AddComponentParameter(32, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)DiscardStone)));
				renderTreeBuilder.AddAttribute(33, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(34, "Discard stone");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
			if (Villains.Count > 1)
			{
				renderTreeBuilder.OpenElement(35, "section");
				renderTreeBuilder.AddAttribute(36, "class", "dbg__group");
				renderTreeBuilder.AddMarkupContent(37, "<h3 class=\"t-label\">Active villain</h3>\n            ");
				renderTreeBuilder.OpenElement(38, "div");
				renderTreeBuilder.AddAttribute(39, "class", "dbg__acts");
				foreach (VillainStateDto v in Villains)
				{
					string name = v.Name;
					renderTreeBuilder.OpenComponent<Button>(40);
					renderTreeBuilder.AddComponentParameter(41, "Size", "sm");
					renderTreeBuilder.AddComponentParameter(42, "Disabled", RuntimeHelpers.TypeCheck(v.IsActiveVillain));
					renderTreeBuilder.AddComponentParameter(43, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Fire("SetActiveVillain", name, 0, 0, reveal: true))));
					renderTreeBuilder.AddAttribute(44, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(45, v.Name);
						renderTreeBuilder2.AddContent(46, v.IsActiveVillain ? " (active)" : "");
					}));
					renderTreeBuilder.CloseComponent();
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			CityMapDto city = City;
			if (city != null)
			{
				renderTreeBuilder.OpenElement(47, "section");
				renderTreeBuilder.AddAttribute(48, "class", "dbg__group");
				renderTreeBuilder.AddMarkupContent(49, "<h3 class=\"t-label\">The Big Apple</h3>\n            ");
				renderTreeBuilder.AddMarkupContent(50, "<p class=\"t-small t-ink-3\">Move here: free, any distance. Enter/leave triggers still fire.</p>\n            ");
				renderTreeBuilder.OpenElement(51, "div");
				renderTreeBuilder.AddAttribute(52, "class", "dbg__acts");
				foreach (CityCellDto cell in from cityCellDto in city.Rows.SelectMany((CityRowDto cityRowDto) => cityRowDto.Cells)
					orderby cityCellDto.Number
					select cityCellDto)
				{
					string n = cell.Number.ToString();
					bool here = cell.Number == Me?.LocationNumber;
					renderTreeBuilder.OpenComponent<Button>(53);
					renderTreeBuilder.AddComponentParameter(54, "Size", "sm");
					renderTreeBuilder.AddComponentParameter(55, "Disabled", RuntimeHelpers.TypeCheck(here));
					renderTreeBuilder.AddComponentParameter(56, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Fire("BigAppleMoveTo", n, 0, 0, reveal: true))));
					renderTreeBuilder.AddAttribute(57, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(58, cell.Label);
						renderTreeBuilder2.AddContent(59, " ");
						renderTreeBuilder2.AddContent(60, cell.Card?.Name);
						renderTreeBuilder2.AddContent(61, here ? " (here)" : "");
					}));
					renderTreeBuilder.CloseComponent();
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(62, "\n            ");
				renderTreeBuilder.OpenElement(63, "div");
				renderTreeBuilder.AddAttribute(64, "class", "dbg__acts");
				foreach (CityRowDto row in city.Rows.Where((CityRowDto cityRowDto) => cityRowDto.Capo != null))
				{
					string capo = row.Capo.Name;
					renderTreeBuilder.OpenComponent<Button>(65);
					renderTreeBuilder.AddComponentParameter(66, "Size", "sm");
					renderTreeBuilder.AddComponentParameter(67, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Fire("BigAppleQuell", capo, 0, 0, reveal: true))));
					renderTreeBuilder.AddAttribute(68, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddMarkupContent(69, "\n                        Quell ");
						renderTreeBuilder2.AddContent(70, capo);
						renderTreeBuilder2.AddContent(71, " (");
						renderTreeBuilder2.AddContent(72, row.QuellCounters);
						renderTreeBuilder2.AddMarkupContent(73, ")\n                    ");
					}));
					renderTreeBuilder.CloseComponent();
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(74, "\n            ");
				renderTreeBuilder.OpenElement(75, "div");
				renderTreeBuilder.AddAttribute(76, "class", "dbg__acts");
				renderTreeBuilder.OpenComponent<Button>(77);
				renderTreeBuilder.AddComponentParameter(78, "Size", "sm");
				renderTreeBuilder.AddComponentParameter(79, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Fire("BigAppleLeadCounter", null, 0, 0, reveal: true))));
				renderTreeBuilder.AddAttribute(80, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(81, "Lead counter");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.AddMarkupContent(82, "\n                ");
				renderTreeBuilder.OpenComponent<Button>(83);
				renderTreeBuilder.AddComponentParameter(84, "Size", "sm");
				renderTreeBuilder.AddComponentParameter(85, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Fire("BigAppleAdvance", null, 0, 0, reveal: true))));
				renderTreeBuilder.AddAttribute(86, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddMarkupContent(87, "\n                    Advance stage (");
					renderTreeBuilder2.AddContent(88, city.LeadsCompleted);
					renderTreeBuilder2.AddContent(89, "/");
					renderTreeBuilder2.AddContent(90, city.LeadsNeeded);
					renderTreeBuilder2.AddMarkupContent(91, " leads)\n                ");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			if (McdcModuleActions.Count > 0)
			{
				renderTreeBuilder.OpenElement(92, "section");
				renderTreeBuilder.AddAttribute(93, "class", "dbg__group");
				renderTreeBuilder.AddMarkupContent(94, "<h3 class=\"t-label\">MC/DC</h3>\n            ");
				renderTreeBuilder.OpenElement(95, "div");
				renderTreeBuilder.AddAttribute(96, "class", "dbg__acts");
				foreach (var mcdcModuleAction in McdcModuleActions)
				{
					string item2 = mcdcModuleAction.Cmd;
					string label2 = mcdcModuleAction.Label;
					string c2 = item2;
					renderTreeBuilder.OpenComponent<Button>(97);
					renderTreeBuilder.AddComponentParameter(98, "Size", "sm");
					renderTreeBuilder.AddComponentParameter(99, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Fire(c2, null, 0, 0, reveal: true))));
					renderTreeBuilder.AddAttribute(100, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(101, label2);
					}));
					renderTreeBuilder.CloseComponent();
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.OpenElement(102, "section");
			renderTreeBuilder.AddAttribute(103, "class", "dbg__group");
			renderTreeBuilder.OpenElement(104, "div");
			renderTreeBuilder.AddAttribute(105, "class", "dbg__tabs");
			renderTreeBuilder.AddAttribute(106, "role", "tablist");
			foreach (var allTab in AllTabs)
			{
				(string Key, string Label) tab = allTab;
				renderTreeBuilder.OpenElement(107, "button");
				renderTreeBuilder.AddAttribute(108, "type", "button");
				renderTreeBuilder.AddAttribute(109, "role", "tab");
				renderTreeBuilder.AddAttribute(110, "class", "dbg__tab " + ((_tab == tab.Key) ? "is-on" : ""));
				renderTreeBuilder.AddAttribute(111, "aria-selected", _tab == tab.Key);
				renderTreeBuilder.AddAttribute(112, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Pick(tab.Key);
				}));
				renderTreeBuilder.AddContent(113, tab.Label);
				renderTreeBuilder.AddMarkupContent(114, "\n                    ");
				renderTreeBuilder.OpenElement(115, "span");
				renderTreeBuilder.AddAttribute(116, "class", "t-ink-3");
				renderTreeBuilder.AddContent(117, Cards(tab.Key).Count);
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(118, "\n\n        ");
			renderTreeBuilder.OpenElement(119, "div");
			renderTreeBuilder.AddAttribute(120, "class", "dbg__filter");
			renderTreeBuilder.OpenElement(121, "input");
			renderTreeBuilder.AddAttribute(122, "class", "field__input");
			renderTreeBuilder.AddAttribute(123, "type", "search");
			renderTreeBuilder.AddAttribute(124, "placeholder", "Search by name");
			renderTreeBuilder.AddAttribute(125, "value", _search);
			renderTreeBuilder.AddAttribute(126, "oninput", EventCallback.Factory.Create((object)this, (Action<ChangeEventArgs>)Typed));
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(127, "\n            ");
			renderTreeBuilder.OpenElement(128, "select");
			renderTreeBuilder.AddAttribute(129, "class", "field__input dbg__pick");
			renderTreeBuilder.AddAttribute(130, "value", BindConverter.FormatValue(_type));
			renderTreeBuilder.AddAttribute(131, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				_type = __value;
			}, _type));
			renderTreeBuilder.SetUpdatesAttributeName("value");
			renderTreeBuilder.OpenElement(132, "option");
			renderTreeBuilder.AddAttribute(133, "value");
			renderTreeBuilder.AddContent(134, "Any type");
			renderTreeBuilder.CloseElement();
			string[] types = Types;
			foreach (string text in types)
			{
				renderTreeBuilder.OpenElement(135, "option");
				renderTreeBuilder.AddAttribute(136, "value", text);
				renderTreeBuilder.AddContent(137, text);
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			List<Row> list = Filtered(_tab);
			if (list.Count == 0)
			{
				renderTreeBuilder.AddMarkupContent(138, "<p class=\"t-prose t-ink-3\">No cards match.</p>");
			}
			else
			{
				renderTreeBuilder.OpenElement(139, "div");
				renderTreeBuilder.AddAttribute(140, "class", "dbg__cards");
				foreach (Row item5 in list)
				{
					Row r = item5;
					renderTreeBuilder.OpenElement(141, "button");
					renderTreeBuilder.AddAttribute(142, "type", "button");
					renderTreeBuilder.AddAttribute(143, "class", "dbg__card " + ((_picked == r.Index && _pickedTab == _tab) ? "is-on" : ""));
					renderTreeBuilder.AddAttribute(144, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						Select(r.Index);
					}));
					if (!SortedByName(_tab))
					{
						renderTreeBuilder.OpenElement(145, "span");
						renderTreeBuilder.AddAttribute(146, "class", "dbg__pos t-tiny t-ink-3");
						renderTreeBuilder.AddContent(147, r.Index + 1);
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.OpenComponent<Card>(148);
					renderTreeBuilder.AddComponentParameter(149, "Art", RuntimeHelpers.TypeCheck(r.Card.ImageUrl));
					renderTreeBuilder.AddComponentParameter(150, "Name", RuntimeHelpers.TypeCheck(r.Card.Name));
					renderTreeBuilder.AddComponentParameter(151, "Size", "mini");
					renderTreeBuilder.AddComponentParameter(152, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(r.Card.Type)));
					renderTreeBuilder.AddComponentParameter(153, "ShowName", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(154, "AriaLabel", RuntimeHelpers.TypeCheck(r.Card.Name));
					renderTreeBuilder.CloseComponent();
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
			if (_picked >= 0 && _pickedTab == _tab && Selected != null)
			{
				renderTreeBuilder.OpenElement(155, "section");
				renderTreeBuilder.AddAttribute(156, "class", "dbg__group dbg__sel");
				renderTreeBuilder.OpenElement(157, "h3");
				renderTreeBuilder.AddAttribute(158, "class", "t-label");
				renderTreeBuilder.AddContent(159, Selected.Name);
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(160, "\n            ");
				renderTreeBuilder.OpenElement(161, "div");
				renderTreeBuilder.AddAttribute(162, "class", "dbg__acts");
				(string, string, bool)[] array = ActionsFor(_tab);
				for (int i = 0; i < array.Length; i++)
				{
					(string, string, bool) tuple2 = array[i];
					string item3 = tuple2.Item1;
					string label3 = tuple2.Item2;
					bool item4 = tuple2.Item3;
					string c3 = item3;
					bool rv = item4;
					renderTreeBuilder.OpenComponent<Button>(163);
					renderTreeBuilder.AddComponentParameter(164, "Size", "sm");
					renderTreeBuilder.AddComponentParameter(165, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Fire(c3, Selected?.Name, _picked, 1, rv))));
					renderTreeBuilder.AddAttribute(166, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(167, label3);
					}));
					renderTreeBuilder.CloseComponent();
				}
				renderTreeBuilder.OpenComponent<Button>(168);
				renderTreeBuilder.AddComponentParameter(169, "Size", "sm");
				renderTreeBuilder.AddComponentParameter(170, "Weight", "quiet");
				renderTreeBuilder.AddComponentParameter(171, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					_picked = -1;
				})));
				renderTreeBuilder.AddAttribute(172, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(173, "Cancel");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.OpenElement(174, "section");
			renderTreeBuilder.AddAttribute(175, "class", "dbg__group");
			renderTreeBuilder.AddMarkupContent(176, "<h3 class=\"t-label\">Danger</h3>");
			if (!_confirmReset)
			{
				renderTreeBuilder.OpenElement(177, "div");
				renderTreeBuilder.AddAttribute(178, "class", "dbg__acts");
				renderTreeBuilder.OpenComponent<Button>(179);
				renderTreeBuilder.AddComponentParameter(180, "Size", "sm");
				renderTreeBuilder.AddComponentParameter(181, "Weight", "danger");
				renderTreeBuilder.AddComponentParameter(182, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					_confirmReset = true;
				})));
				renderTreeBuilder.AddAttribute(183, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(184, "Reset game");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(185, "\n            ");
				renderTreeBuilder.AddMarkupContent(186, "<p class=\"t-small t-ink-3\">Starts this scenario over with the same heroes, villain and modules.</p>");
			}
			else
			{
				renderTreeBuilder.AddMarkupContent(187, "<p class=\"t-small t-danger\">Reset this game? Everything played so far is lost.</p>\n            ");
				renderTreeBuilder.OpenElement(188, "div");
				renderTreeBuilder.AddAttribute(189, "class", "dbg__acts");
				renderTreeBuilder.OpenComponent<Button>(190);
				renderTreeBuilder.AddComponentParameter(191, "Size", "sm");
				renderTreeBuilder.AddComponentParameter(192, "Weight", "danger");
				renderTreeBuilder.AddComponentParameter(193, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Reset)));
				renderTreeBuilder.AddAttribute(194, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(195, "Yes, reset");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.AddMarkupContent(196, "\n                ");
				renderTreeBuilder.OpenComponent<Button>(197);
				renderTreeBuilder.AddComponentParameter(198, "Size", "sm");
				renderTreeBuilder.AddComponentParameter(199, "Weight", "quiet");
				renderTreeBuilder.AddComponentParameter(200, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					_confirmReset = false;
				})));
				renderTreeBuilder.AddAttribute(201, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(202, "Keep playing");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
	}

	private List<CardDto> Cards(string tab)
	{
		switch (tab)
		{
		default:
			if (tab != null && tab.StartsWith("VillainDeck:", StringComparison.Ordinal))
			{
				return GameState?.VillainEncounterDecks.GetValueOrDefault(tab.Substring("VillainDeck:".Length)) ?? new List<CardDto>();
			}
			return new List<CardDto>();
		case "EncounterDeck":
			return GameState?.EncounterDeck ?? new List<CardDto>();
		case "EncounterDiscard":
			return GameState?.EncounterDiscard ?? new List<CardDto>();
		case "PlayerDeck":
			return Me?.Deck ?? new List<CardDto>();
		case "PlayerDiscard":
			return Me?.DiscardPile ?? new List<CardDto>();
		}
	}

	private List<Row> Filtered(string tab)
	{
		List<CardDto> list = Cards(tab);
		List<Row> list2 = new List<Row>();
		for (int i = 0; i < list.Count; i++)
		{
			CardDto cardDto = list[i];
			if ((string.IsNullOrEmpty(_search) || (cardDto.Name ?? "").Contains(_search, StringComparison.OrdinalIgnoreCase)) && (string.IsNullOrEmpty(_type) || string.Equals(cardDto.Type, _type, StringComparison.OrdinalIgnoreCase)))
			{
				list2.Add(new Row(cardDto, i));
			}
		}
		return list2;
	}

	private void Typed(ChangeEventArgs e)
	{
		_search = e.Value?.ToString() ?? string.Empty;
	}

	private Task DiscardStone()
	{
		return Fire("DiscardInfinityStone", _stone, 0, 0, reveal: true);
	}

	private void Pick(string tab)
	{
		_tab = tab;
		_picked = -1;
	}

	private static bool SortedByName(string tab)
	{
		if ((!(tab == "EncounterDeck") && !(tab == "PlayerDeck")) || 1 == 0)
		{
			return tab.StartsWith("VillainDeck:", StringComparison.Ordinal);
		}
		return true;
	}

	private void Select(int i)
	{
		_picked = i;
		_pickedTab = _tab;
	}

	private static (string Cmd, string Label, bool Reveal)[] ActionsFor(string tab)
	{
		switch (tab)
		{
		default:
			if (tab != null && tab.StartsWith("VillainDeck:", StringComparison.Ordinal))
			{
				return new (string, string, bool)[4]
				{
					("MoveToTop", "To top", true),
					("MoveToPosition", "To 2nd", true),
					("PutEncounterIntoPlay", "Into play", true),
					("PutEncounterIntoPlay", "Into play face down", false)
				};
			}
			return Array.Empty<(string, string, bool)>();
		case "EncounterDeck":
			return new (string, string, bool)[6]
			{
				("MoveToTop", "To top", true),
				("MoveToPosition", "To 2nd", true),
				("PutEncounterIntoPlay", "Into play", true),
				("PutEncounterIntoPlay", "Into play face down", false),
				("AddToBoostCards", "As boost", true),
				("AddToFacedownEncounters", "As facedown", true)
			};
		case "EncounterDiscard":
			return new (string, string, bool)[6]
			{
				("MoveFromDiscardToTop", "To top of deck", true),
				("MoveFromDiscardToPosition", "To 2nd", true),
				("PutEncounterDiscardIntoPlay", "Into play", true),
				("PutEncounterDiscardIntoPlay", "Into play face down", false),
				("AddToBoostCards", "As boost", true),
				("AddToFacedownEncounters", "As facedown", true)
			};
		case "PlayerDeck":
			return new (string, string, bool)[4]
			{
				("MovePlayerCardToTop", "To top", true),
				("DrawPlayerCard", "To hand", true),
				("PutPlayerCardIntoPlay", "Into play", true),
				("PutPlayerCardIntoPlay", "Into play face down", false)
			};
		case "PlayerDiscard":
			return new (string, string, bool)[4]
			{
				("MovePlayerDiscardToTop", "To top of deck", true),
				("ReturnPlayerDiscardToHand", "To hand", true),
				("PutPlayerDiscardIntoPlay", "Into play", true),
				("PutPlayerDiscardIntoPlay", "Into play face down", false)
			};
		}
	}

	private async Task Fire(string cmd, string? cardName, int index, int pos, bool reveal)
	{
		CardDto selected = Selected;
		Guid? cardUniqueId = ((selected != null && selected.UniqueId != Guid.Empty) ? new Guid?(selected.UniqueId) : ((Guid?)null));
		await OnCommand.InvokeAsync(new Cmd(cmd, _tab, index, pos, cardName, reveal, cardUniqueId));
		_picked = -1;
	}

	private async Task Reset()
	{
		_confirmReset = false;
		await OnReset.InvokeAsync();
	}
}
