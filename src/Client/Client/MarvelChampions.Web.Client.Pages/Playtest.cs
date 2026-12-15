using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[Authorize(Roles = "Admin")]
[Route("/playtest")]
public class Playtest : ComponentBase, IDisposable
{
	private class Entry
	{
		public string Id { get; set; } = "";

		public string Name { get; set; } = "";
	}

	private class ValidateDeckRequest
	{
		public long? DeckId { get; set; }
	}

	private class DeckValidationResponse
	{
		public bool IsValid { get; set; }

		public string? Error { get; set; }

		public string? HeroName { get; set; }

		public string? Aspect { get; set; }

		public string? Aspect2 { get; set; }

		public string? DeckName { get; set; }
	}

	private sealed class Seat
	{
		public string Input { get; set; } = "";

		public long? DeckId { get; set; }

		public DeckValidationResponse? Validation { get; set; }

		public bool IsValidating { get; set; }

		public string? PreconId { get; set; }

		public bool IsReady
		{
			get
			{
				DeckValidationResponse? validation = Validation;
				if (validation == null || !validation.IsValid || !DeckId.HasValue)
				{
					return !string.IsNullOrEmpty(PreconId);
				}
				return true;
			}
		}
	}

	private class SavedPlaytestSetup
	{
		public long? DeckId { get; set; }

		public string? PreconId { get; set; }

		public string? Villain { get; set; }

		public string? Standard { get; set; }

		public string? Expert { get; set; }

		public List<string>? Modules { get; set; }

		public bool ShowNemesisSets { get; set; }

		public string? MainSchemeStage1 { get; set; }

		public string? MainSchemeStage2 { get; set; }

		public List<SavedSeat>? ExtraSeats { get; set; }
	}

	private class SavedSeat
	{
		public long? DeckId { get; set; }

		public string? PreconId { get; set; }
	}

	private List<Entry> playtestVillains = new List<Entry>
	{
		new Entry
		{
			Id = "rage-of-ultron",
			Name = "Rage of Ultron"
		},
		new Entry
		{
			Id = "sabretooth-core-ii",
			Name = "Sabretooth (Core II)"
		},
		new Entry
		{
			Id = "taskmaster-core-ii",
			Name = "Taskmaster (Core II)"
		},
		new Entry
		{
			Id = "mysterio-core-ii",
			Name = "Mysterio (Core II)"
		},
		new Entry
		{
			Id = "galactus-the-devourer",
			Name = "Galactus the Devourer"
		}
	};

	private List<Entry> playtestModules = new List<Entry>
	{
		new Entry
		{
			Id = "standard-core-ii",
			Name = "Standard (Core II)"
		},
		new Entry
		{
			Id = "brotherhood-of-mutants",
			Name = "Brotherhood of Mutants"
		},
		new Entry
		{
			Id = "petty-crime",
			Name = "Petty Crime"
		},
		new Entry
		{
			Id = "hydra-core-ii",
			Name = "Hydra (Core II)"
		},
		new Entry
		{
			Id = "skrulls-core-ii",
			Name = "Skrulls (Core II)"
		},
		new Entry
		{
			Id = "city-in-crisis",
			Name = "City in Crisis"
		},
		new Entry
		{
			Id = "cops",
			Name = "Cops"
		},
		new Entry
		{
			Id = "cyber-ascendants",
			Name = "Cyber Ascendants"
		},
		new Entry
		{
			Id = "drive",
			Name = "Drive"
		},
		new Entry
		{
			Id = "the-owl",
			Name = "The Owl"
		},
		new Entry
		{
			Id = "gravity-well",
			Name = "Gravity Well"
		},
		new Entry
		{
			Id = "nemesis-black-widow-ii",
			Name = "Black Widow II Nemesis"
		},
		new Entry
		{
			Id = "nemesis-doctor-strange-ii",
			Name = "Doctor Strange II Nemesis"
		},
		new Entry
		{
			Id = "nemesis-jessica-jones",
			Name = "Jessica Jones Nemesis"
		},
		new Entry
		{
			Id = "nemesis-luke-cage",
			Name = "Luke Cage Nemesis"
		},
		new Entry
		{
			Id = "nemesis-beast",
			Name = "Beast Nemesis"
		},
		new Entry
		{
			Id = "nemesis-the-punisher",
			Name = "The Punisher Nemesis"
		},
		new Entry
		{
			Id = "nemesis-cloak",
			Name = "Cloak Nemesis"
		},
		new Entry
		{
			Id = "nemesis-dagger",
			Name = "Dagger Nemesis"
		},
		new Entry
		{
			Id = "nemesis-armored-spidey",
			Name = "Armored Spidey Nemesis"
		},
		new Entry
		{
			Id = "nemesis-doctor-druid",
			Name = "Doctor Druid Nemesis"
		},
		new Entry
		{
			Id = "nemesis-jack-of-hearts",
			Name = "Jack of Hearts Nemesis"
		},
		new Entry
		{
			Id = "nemesis-ultimate-wind-rider",
			Name = "Ultimate Wind Rider Nemesis"
		},
		new Entry
		{
			Id = "nemesis-hornet",
			Name = "Hornet Nemesis"
		},
		new Entry
		{
			Id = "nemesis-marvel-girl",
			Name = "Marvel Girl Nemesis"
		},
		new Entry
		{
			Id = "nemesis-mister-negative-martin-li",
			Name = "Mister Negative (Martin Li) Nemesis"
		},
		new Entry
		{
			Id = "nemesis-sunspot",
			Name = "Sunspot Nemesis"
		},
		new Entry
		{
			Id = "nemesis-ultimate-she-hulk",
			Name = "Ultimate She-Hulk Nemesis"
		},
		new Entry
		{
			Id = "nemesis-batman-beyond",
			Name = "Batman Beyond Nemesis"
		},
		new Entry
		{
			Id = "nemesis-shinobi-batman",
			Name = "Shinobi Batman Nemesis"
		},
		new Entry
		{
			Id = "nemesis-morbius",
			Name = "Morbius Nemesis"
		},
		new Entry
		{
			Id = "nemesis-howard-the-duck-hellcow",
			Name = "Howard the Duck Nemesis (Hellcow)"
		},
		new Entry
		{
			Id = "nemesis-batman-66-joker",
			Name = "Batman 66 Nemesis (Joker)"
		},
		new Entry
		{
			Id = "nemesis-batman-66-penguin",
			Name = "Batman 66 Nemesis (Penguin)"
		},
		new Entry
		{
			Id = "nemesis-batman-66-freeze",
			Name = "Batman 66 Nemesis (Mr. Freeze)"
		},
		new Entry
		{
			Id = "nemesis-batman-66-riddler",
			Name = "Batman 66 Nemesis (Riddler)"
		},
		new Entry
		{
			Id = "nemesis-batman-66-catwoman",
			Name = "Batman 66 Nemesis (Catwoman)"
		},
		new Entry
		{
			Id = "nemesis-batman-66-egghead",
			Name = "Batman 66 Nemesis (Egghead)"
		},
		new Entry
		{
			Id = "nemesis-ben-10",
			Name = "Ben 10 Nemesis"
		},
		new Entry
		{
			Id = "nemesis-skaar",
			Name = "Skaar Nemesis"
		},
		new Entry
		{
			Id = "nemesis-red-guardian",
			Name = "Red Guardian Nemesis"
		},
		new Entry
		{
			Id = "nemesis-ourokronii",
			Name = "Ouro Kronii Nemesis"
		},
		new Entry
		{
			Id = "nemesis-freddykrueger",
			Name = "Freddy Krueger Nemesis"
		},
		new Entry
		{
			Id = "nemesis-preacher",
			Name = "Preacher Nemesis"
		},
		new Entry
		{
			Id = "nemesis-ash-army-of-darkness",
			Name = "Ash Nemesis"
		},
		new Entry
		{
			Id = "nemesis-link-thor-reskin",
			Name = "Link (Thor Reskin) Nemesis"
		},
		new Entry
		{
			Id = "nemesis-shang-chi",
			Name = "Shang-Chi Nemesis"
		},
		new Entry
		{
			Id = "nemesis-scarlet-spider",
			Name = "Scarlet Spider Nemesis"
		},
		new Entry
		{
			Id = "nemesis-superman",
			Name = "Superman Nemesis"
		},
		new Entry
		{
			Id = "nemesis-michelangelo",
			Name = "Michelangelo Nemesis"
		},
		new Entry
		{
			Id = "nemesis-batman",
			Name = "Batman Nemesis"
		},
		new Entry
		{
			Id = "nemesis-red-robin",
			Name = "Red Robin Nemesis"
		},
		new Entry
		{
			Id = "nemesis-john-constantine-hellblazer",
			Name = "John Constantine (Hellblazer) Nemesis"
		},
		new Entry
		{
			Id = "nemesis-zatanna",
			Name = "Zatanna Nemesis"
		},
		new Entry
		{
			Id = "nemesis-donatello",
			Name = "Donatello Nemesis"
		},
		new Entry
		{
			Id = "nemesis-alopex",
			Name = "Alopex Nemesis"
		},
		new Entry
		{
			Id = "nemesis-slash",
			Name = "Slash Nemesis"
		},
		new Entry
		{
			Id = "nemesis-velocity",
			Name = "Velocity Nemesis"
		},
		new Entry
		{
			Id = "nemesis-mary-marvel",
			Name = "Mary Marvel Nemesis"
		},
		new Entry
		{
			Id = "nemesis-veemon",
			Name = "Veemon Nemesis"
		},
		new Entry
		{
			Id = "nemesis-spider-man-webs",
			Name = "Spider-Man (Webs) Nemesis"
		},
		new Entry
		{
			Id = "nemesis-amanda-waller",
			Name = "Amanda Waller Nemesis"
		},
		new Entry
		{
			Id = "nemesis-medieval-spawn",
			Name = "Medieval Spawn Nemesis"
		},
		new Entry
		{
			Id = "nemesis-rebecca",
			Name = "Rebecca Nemesis"
		},
		new Entry
		{
			Id = "nemesis-spawn",
			Name = "Spawn Nemesis"
		}
	};

	private List<Entry> playtestPrecons = new List<Entry>
	{
		new Entry
		{
			Id = "black-widow-ii-precon",
			Name = "Black Widow II"
		},
		new Entry
		{
			Id = "daredevil-precon",
			Name = "Daredevil"
		},
		new Entry
		{
			Id = "echo-precon",
			Name = "Echo"
		},
		new Entry
		{
			Id = "jessica-jones-precon",
			Name = "Jessica Jones"
		},
		new Entry
		{
			Id = "luke-cage-precon",
			Name = "Luke Cage"
		}
	};

	private string deckIdInput = "";

	private long? selectedDeckId;

	private DeckValidationResponse? deckValidation;

	private bool isValidating;

	private string? selectedPreconId;

	private readonly List<Seat> extraSeats = new List<Seat>();

	private string selectedVillain = "rage-of-ultron";

	private string selectedStandard = "IV";

	private string selectedExpert = "";

	private string? selectedMainSchemeStage1;

	private string? selectedMainSchemeStage2;

	private HashSet<string> selectedModules = new HashSet<string>();

	private string moduleFilter = "";

	private bool showNemesisSets;

	private bool isStarting;

	private string? startError;

	private const string SetupStorageKey = "playtestLastSetup";

	private Dictionary<string, string>? _nameById;

	private List<AdminSimulationDto> sims = new List<AdminSimulationDto>();

	private int? simSeed;

	private bool simStarting;

	private string? watching;

	private string? openLogId;

	private string? openLog;

	private Timer? simPoll;

	private int PlayerCount => extraSeats.Count + 1;

	private string selectedDifficulty => BuildDifficultyString(selectedStandard, selectedExpert);

	private bool CanStart
	{
		get
		{
			if (!string.IsNullOrEmpty(selectedVillain))
			{
				DeckValidationResponse? deckValidationResponse = deckValidation;
				if ((deckValidationResponse != null && deckValidationResponse.IsValid) || !string.IsNullOrEmpty(selectedPreconId))
				{
					return extraSeats.All((Seat s) => s.IsReady);
				}
			}
			return false;
		}
	}

	private Dictionary<string, string> ModuleNameById
	{
		get
		{
			if (_nameById == null)
			{
				_nameById = new Dictionary<string, string>();
				foreach (Entry playtestModule in playtestModules)
				{
					_nameById.TryAdd(playtestModule.Id, playtestModule.Name);
				}
				foreach (SimpleModule module in OfficialCatalog.Modules)
				{
					_nameById.TryAdd(module.Id, module.Name);
				}
			}
			return _nameById;
		}
	}

	private int OfficialTotal => OfficialCatalog.Modules.Count((SimpleModule m) => !m.IsNemesis);

	private int NemesisTotal => OfficialCatalog.Modules.Count((SimpleModule m) => m.IsNemesis);

	[Inject]
	private ReplayService ReplayService { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Admin · Playtest");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/test");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Play");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n        ");
		__builder.OpenElement(17, "header");
		__builder.AddAttribute(18, "class", "cyc__head pt-head");
		__builder.AddMarkupContent(19, "<div><div class=\"page__eyebrow\">Admin</div>\n            <h1 class=\"page__title\">Playtest</h1>\n            <p class=\"page__sub\">Unreleased / in-development content. Not visible to players.</p></div>\n          ");
		__builder.OpenComponent<Button>(20);
		__builder.AddComponentParameter(21, "Href", "/playtest/stats");
		__builder.AddAttribute(22, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(23, "View stats");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(24, "\n\n        ");
		__builder.OpenElement(25, "section");
		__builder.AddAttribute(26, "class", "pt-card");
		__builder.OpenElement(27, "div");
		__builder.AddAttribute(28, "class", "pt-group");
		__builder.AddMarkupContent(29, "<label>Deck</label>");
		DeckValidationResponse? deckValidationResponse = deckValidation;
		if (deckValidationResponse != null && deckValidationResponse.IsValid)
		{
			__builder.OpenElement(30, "div");
			__builder.AddAttribute(31, "class", "pt-pill");
			__builder.OpenElement(32, "span");
			__builder.AddAttribute(33, "class", "pt-pill__name");
			__builder.AddContent(34, deckValidation.HeroName);
			__builder.CloseElement();
			__builder.AddMarkupContent(35, "\n                        ");
			__builder.OpenElement(36, "span");
			__builder.AddAttribute(37, "class", "pt-pill__aspect");
			__builder.AddContent(38, deckValidation.Aspect);
			__builder.AddContent(39, string.IsNullOrEmpty(deckValidation.Aspect2) ? "" : ("/" + deckValidation.Aspect2));
			__builder.CloseElement();
			__builder.AddMarkupContent(40, "\n                        ");
			__builder.OpenElement(41, "span");
			__builder.AddAttribute(42, "class", "pt-pill__deck");
			__builder.AddContent(43, deckValidation.DeckName);
			__builder.CloseElement();
			__builder.AddMarkupContent(44, "\n                        ");
			__builder.OpenElement(45, "button");
			__builder.AddAttribute(46, "type", "button");
			__builder.AddAttribute(47, "class", "btn btn--quiet btn--sm pt-pill__change");
			__builder.AddAttribute(48, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				deckValidation = null;
				selectedDeckId = null;
			}));
			__builder.AddContent(49, "Change");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(50, "div");
			__builder.AddAttribute(51, "class", "pt-row");
			__builder.OpenElement(52, "input");
			__builder.AddAttribute(53, "type", "text");
			DeckValidationResponse? deckValidationResponse2 = deckValidation;
			__builder.AddAttribute(54, "class", "field__input " + ((deckValidationResponse2 != null && !deckValidationResponse2.IsValid) ? "is-invalid" : ""));
			__builder.AddAttribute(55, "placeholder", "MarvelCDB or MC4DB deck ID or URL, or leave blank to use a precon");
			__builder.AddAttribute(56, "onkeyup", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)HandleDeckKey));
			__builder.AddAttribute(57, "value", BindConverter.FormatValue(deckIdInput));
			__builder.AddAttribute(58, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				deckIdInput = __value;
			}, deckIdInput));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(59, "\n                        ");
			__builder.OpenElement(60, "button");
			__builder.AddAttribute(61, "type", "button");
			__builder.AddAttribute(62, "class", "btn");
			__builder.AddAttribute(63, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ValidateDeck));
			__builder.AddAttribute(64, "disabled", isValidating || string.IsNullOrWhiteSpace(deckIdInput));
			__builder.AddContent(65, isValidating ? "..." : "Import");
			__builder.CloseElement();
			__builder.CloseElement();
			if (deckValidation != null && !deckValidation.IsValid)
			{
				__builder.OpenElement(66, "div");
				__builder.AddAttribute(67, "class", "pt-error t-small t-danger");
				__builder.AddContent(68, deckValidation.Error ?? "Deck failed validation");
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(69, "\n\n            ");
		__builder.OpenElement(70, "div");
		__builder.AddAttribute(71, "class", "pt-group");
		__builder.OpenElement(72, "label");
		DeckValidationResponse? deckValidationResponse3 = deckValidation;
		__builder.AddAttribute(73, "class", (deckValidationResponse3 != null && deckValidationResponse3.IsValid) ? "pt-muted" : "");
		__builder.AddContent(74, "Precon ");
		DeckValidationResponse? deckValidationResponse4 = deckValidation;
		__builder.AddContent(75, (deckValidationResponse4 != null && deckValidationResponse4.IsValid) ? "(ignored — deck imported)" : "(used if no deck imported)");
		__builder.CloseElement();
		__builder.AddMarkupContent(76, "\n                ");
		__builder.OpenElement(77, "select");
		__builder.AddAttribute(78, "class", "field__input");
		__builder.AddAttribute(79, "value", BindConverter.FormatValue(selectedPreconId));
		__builder.AddAttribute(80, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			selectedPreconId = __value;
		}, selectedPreconId));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(81, "option");
		__builder.AddAttribute(82, "value");
		__builder.AddMarkupContent(83, "— none —");
		__builder.CloseElement();
		foreach (Entry playtestPrecon in playtestPrecons)
		{
			__builder.OpenElement(84, "option");
			__builder.AddAttribute(85, "value", playtestPrecon.Id);
			__builder.AddContent(86, playtestPrecon.Name);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(87, "\n\n            ");
		__builder.OpenElement(88, "div");
		__builder.AddAttribute(89, "class", "pt-group");
		__builder.AddMarkupContent(90, "<label>Heroes</label>\n                ");
		__builder.OpenElement(91, "div");
		__builder.AddAttribute(92, "class", "pt-count");
		for (int num = 1; num <= 4; num++)
		{
			int count = num;
			__builder.OpenElement(93, "button");
			__builder.AddAttribute(94, "type", "button");
			__builder.AddAttribute(95, "class", "cyc__filter pt-count__btn " + ((PlayerCount == count) ? "is-on" : ""));
			__builder.AddAttribute(96, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetPlayerCount(count);
			}));
			__builder.AddContent(97, count);
			__builder.CloseElement();
		}
		__builder.OpenElement(98, "span");
		__builder.AddAttribute(99, "class", "pt-count__hint");
		__builder.AddContent(100, (PlayerCount == 1) ? "Solo." : $"You play all {PlayerCount} hands. The scenario scales to {PlayerCount} players.");
		__builder.CloseElement();
		__builder.CloseElement();
		for (int num2 = 0; num2 < extraSeats.Count; num2++)
		{
			Seat seat = extraSeats[num2];
			int num3 = num2 + 2;
			__builder.OpenElement(101, "div");
			__builder.AddAttribute(102, "class", "pt-seat");
			__builder.OpenElement(103, "div");
			__builder.AddAttribute(104, "class", "t-label pt-seat__label");
			__builder.AddContent(105, "Hero ");
			__builder.AddContent(106, num3);
			__builder.CloseElement();
			DeckValidationResponse? validation = seat.Validation;
			if (validation != null && validation.IsValid)
			{
				__builder.OpenElement(107, "div");
				__builder.AddAttribute(108, "class", "pt-pill");
				__builder.OpenElement(109, "span");
				__builder.AddAttribute(110, "class", "pt-pill__name");
				__builder.AddContent(111, seat.Validation.HeroName);
				__builder.CloseElement();
				__builder.AddMarkupContent(112, "\n                                ");
				__builder.OpenElement(113, "span");
				__builder.AddAttribute(114, "class", "pt-pill__aspect");
				__builder.AddContent(115, seat.Validation.Aspect);
				__builder.AddContent(116, string.IsNullOrEmpty(seat.Validation.Aspect2) ? "" : ("/" + seat.Validation.Aspect2));
				__builder.CloseElement();
				__builder.AddMarkupContent(117, "\n                                ");
				__builder.OpenElement(118, "span");
				__builder.AddAttribute(119, "class", "pt-pill__deck");
				__builder.AddContent(120, seat.Validation.DeckName);
				__builder.CloseElement();
				__builder.AddMarkupContent(121, "\n                                ");
				__builder.OpenElement(122, "button");
				__builder.AddAttribute(123, "type", "button");
				__builder.AddAttribute(124, "class", "btn btn--quiet btn--sm pt-pill__change");
				__builder.AddAttribute(125, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ClearSeatDeck(seat);
				}));
				__builder.AddContent(126, "Change");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(127, "div");
				__builder.AddAttribute(128, "class", "pt-row");
				__builder.OpenElement(129, "input");
				__builder.AddAttribute(130, "type", "text");
				DeckValidationResponse? validation2 = seat.Validation;
				__builder.AddAttribute(131, "class", "field__input " + ((validation2 != null && !validation2.IsValid) ? "is-invalid" : ""));
				__builder.AddAttribute(132, "placeholder", "Deck ID or URL, or pick a precon");
				__builder.AddAttribute(133, "value", seat.Input);
				__builder.AddAttribute(134, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					seat.Input = e.Value?.ToString() ?? string.Empty;
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(135, "\n                                ");
				__builder.OpenElement(136, "button");
				__builder.AddAttribute(137, "type", "button");
				__builder.AddAttribute(138, "class", "btn");
				__builder.AddAttribute(139, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ValidateSeatDeck(seat)));
				__builder.AddAttribute(140, "disabled", seat.IsValidating || string.IsNullOrWhiteSpace(seat.Input));
				__builder.AddContent(141, seat.IsValidating ? "..." : "Import");
				__builder.CloseElement();
				__builder.CloseElement();
				if (seat.Validation != null && !seat.Validation.IsValid)
				{
					__builder.OpenElement(142, "div");
					__builder.AddAttribute(143, "class", "pt-error t-small t-danger");
					__builder.AddContent(144, seat.Validation.Error ?? "Deck failed validation");
					__builder.CloseElement();
				}
				__builder.OpenElement(145, "select");
				__builder.AddAttribute(146, "class", "field__input");
				__builder.AddAttribute(147, "value", seat.PreconId);
				__builder.AddAttribute(148, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					seat.PreconId = e.Value?.ToString();
				}));
				__builder.OpenElement(149, "option");
				__builder.AddAttribute(150, "value");
				__builder.AddMarkupContent(151, "— no precon —");
				__builder.CloseElement();
				foreach (Entry playtestPrecon2 in playtestPrecons)
				{
					__builder.OpenElement(152, "option");
					__builder.AddAttribute(153, "value", playtestPrecon2.Id);
					__builder.AddContent(154, playtestPrecon2.Name);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(155, "\n\n            ");
		__builder.OpenElement(156, "div");
		__builder.AddAttribute(157, "class", "pt-group");
		__builder.AddMarkupContent(158, "<label>Villain</label>\n                ");
		__builder.OpenElement(159, "select");
		__builder.AddAttribute(160, "class", "field__input");
		__builder.AddAttribute(161, "value", selectedVillain);
		__builder.AddAttribute(162, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
		{
			HandleVillainChanged(e.Value?.ToString());
		}));
		__builder.OpenElement(163, "optgroup");
		__builder.AddAttribute(164, "label", "Playtest (unreleased)");
		foreach (Entry playtestVillain in playtestVillains)
		{
			__builder.OpenElement(165, "option");
			__builder.AddAttribute(166, "value", playtestVillain.Id);
			__builder.AddContent(167, playtestVillain.Name);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(168, "\n                    ");
		__builder.OpenElement(169, "optgroup");
		__builder.AddAttribute(170, "label", "Official scenarios");
		foreach (SimpleVillain villain in OfficialCatalog.Villains)
		{
			__builder.OpenElement(171, "option");
			__builder.AddAttribute(172, "value", villain.Id);
			__builder.AddContent(173, villain.Name);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		SimpleVillain simpleVillain = OfficialCatalog.Villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
		if ((simpleVillain != null && simpleVillain.MainSchemeStage1Options?.Any() == true) || (simpleVillain != null && simpleVillain.MainSchemeStage2Options?.Any() == true))
		{
			__builder.OpenElement(174, "div");
			__builder.AddAttribute(175, "class", "pt-group");
			__builder.AddMarkupContent(176, "<label>Stage 1 Main Scheme</label>");
			if (simpleVillain.MainSchemeStage1Options.Count == 1)
			{
				__builder.OpenElement(177, "div");
				__builder.AddAttribute(178, "class", "pt-pill");
				__builder.OpenElement(179, "span");
				__builder.AddAttribute(180, "class", "pt-pill__name");
				__builder.AddContent(181, simpleVillain.MainSchemeStage1Options[0]);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(182, "select");
				__builder.AddAttribute(183, "class", "field__input");
				__builder.AddAttribute(184, "value", BindConverter.FormatValue(selectedMainSchemeStage1));
				__builder.AddAttribute(185, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					selectedMainSchemeStage1 = __value;
				}, selectedMainSchemeStage1));
				__builder.SetUpdatesAttributeName("value");
				__builder.OpenElement(186, "option");
				__builder.AddAttribute(187, "value");
				__builder.AddContent(188, "-- Select --");
				__builder.CloseElement();
				foreach (string mainSchemeStage1Option in simpleVillain.MainSchemeStage1Options)
				{
					__builder.OpenElement(189, "option");
					__builder.AddAttribute(190, "value", mainSchemeStage1Option);
					__builder.AddContent(191, mainSchemeStage1Option);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (simpleVillain != null && simpleVillain.MainSchemeStage2Options?.Any() == true)
			{
				__builder.OpenElement(192, "div");
				__builder.AddAttribute(193, "class", "pt-group");
				__builder.AddMarkupContent(194, "<label>Stage 2 Main Scheme</label>");
				if (simpleVillain.MainSchemeStage2Options.Count == 1)
				{
					__builder.OpenElement(195, "div");
					__builder.AddAttribute(196, "class", "pt-pill");
					__builder.OpenElement(197, "span");
					__builder.AddAttribute(198, "class", "pt-pill__name");
					__builder.AddContent(199, simpleVillain.MainSchemeStage2Options[0]);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(200, "select");
					__builder.AddAttribute(201, "class", "field__input");
					__builder.AddAttribute(202, "value", BindConverter.FormatValue(selectedMainSchemeStage2));
					__builder.AddAttribute(203, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
					{
						selectedMainSchemeStage2 = __value;
					}, selectedMainSchemeStage2));
					__builder.SetUpdatesAttributeName("value");
					foreach (string mainSchemeStage2Option in simpleVillain.MainSchemeStage2Options)
					{
						__builder.OpenElement(204, "option");
						__builder.AddAttribute(205, "value", mainSchemeStage2Option);
						__builder.AddContent(206, mainSchemeStage2Option);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
		}
		__builder.OpenElement(207, "div");
		__builder.AddAttribute(208, "class", "pt-row");
		__builder.OpenElement(209, "div");
		__builder.AddAttribute(210, "class", "pt-group pt-group--half");
		__builder.OpenElement(211, "label");
		__builder.AddContent(212, "Standard level ");
		__builder.AddContent(213, (selectedExpert == "IV") ? "(ignored — Expert IV replaces Standard)" : "");
		__builder.CloseElement();
		__builder.AddMarkupContent(214, "\n                    ");
		__builder.OpenElement(215, "select");
		__builder.AddAttribute(216, "class", "field__input");
		__builder.AddAttribute(217, "disabled", selectedExpert == "IV");
		__builder.AddAttribute(218, "value", BindConverter.FormatValue(selectedStandard));
		__builder.AddAttribute(219, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			selectedStandard = __value;
		}, selectedStandard));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(220, "option");
		__builder.AddAttribute(221, "value", "I");
		__builder.AddContent(222, "Standard I");
		__builder.CloseElement();
		__builder.AddMarkupContent(223, "\n                        ");
		__builder.OpenElement(224, "option");
		__builder.AddAttribute(225, "value", "II");
		__builder.AddContent(226, "Standard II");
		__builder.CloseElement();
		__builder.AddMarkupContent(227, "\n                        ");
		__builder.OpenElement(228, "option");
		__builder.AddAttribute(229, "value", "III");
		__builder.AddContent(230, "Standard III");
		__builder.CloseElement();
		__builder.AddMarkupContent(231, "\n                        ");
		__builder.OpenElement(232, "option");
		__builder.AddAttribute(233, "value", "IV");
		__builder.AddContent(234, "Standard IV");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(235, "\n\n                ");
		__builder.OpenElement(236, "div");
		__builder.AddAttribute(237, "class", "pt-group pt-group--half");
		__builder.AddMarkupContent(238, "<label>Expert level (optional)</label>\n                    ");
		__builder.OpenElement(239, "select");
		__builder.AddAttribute(240, "class", "field__input");
		__builder.AddAttribute(241, "value", BindConverter.FormatValue(selectedExpert));
		__builder.AddAttribute(242, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			selectedExpert = __value;
		}, selectedExpert));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(243, "option");
		__builder.AddAttribute(244, "value");
		__builder.AddContent(245, "None");
		__builder.CloseElement();
		__builder.AddMarkupContent(246, "\n                        ");
		__builder.OpenElement(247, "option");
		__builder.AddAttribute(248, "value", "I");
		__builder.AddContent(249, "Expert I");
		__builder.CloseElement();
		__builder.AddMarkupContent(250, "\n                        ");
		__builder.OpenElement(251, "option");
		__builder.AddAttribute(252, "value", "II");
		__builder.AddContent(253, "Expert II");
		__builder.CloseElement();
		__builder.AddMarkupContent(254, "\n                        ");
		__builder.OpenElement(255, "option");
		__builder.AddAttribute(256, "value", "IV");
		__builder.AddContent(257, "Expert IV");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(258, "\n\n            ");
		__builder.OpenElement(259, "div");
		__builder.AddAttribute(260, "class", "pt-group");
		List<Entry> list = FilteredPlaytestModules().ToList();
		List<SimpleModule> list2 = FilteredOfficialModulars().ToList();
		List<SimpleModule> list3 = FilteredOfficialNemesisSets().ToList();
		bool flag = !string.IsNullOrWhiteSpace(moduleFilter);
		bool flag2 = (showNemesisSets | flag) && list3.Count > 0;
		bool flag3 = (list.Count > 0 || list2.Count > 0) | flag2;
		List<(string, string)> list4 = (from id in selectedModules
			select (Id: id, Name: GetModuleName(id)) into t
			orderby t.Name
			select t).ToList();
		Entry suggestion = GetSuggestedNemesis();
		__builder.OpenElement(261, "div");
		__builder.AddAttribute(262, "class", "pt-mods-head");
		__builder.AddMarkupContent(263, "<label>Modules</label>");
		if (selectedModules.Count > 0)
		{
			__builder.OpenElement(264, "span");
			__builder.AddAttribute(265, "class", "pill");
			__builder.AddContent(266, selectedModules.Count);
			__builder.AddContent(267, " selected");
			__builder.CloseElement();
			__builder.AddMarkupContent(268, "\n                        ");
			__builder.OpenElement(269, "button");
			__builder.AddAttribute(270, "type", "button");
			__builder.AddAttribute(271, "class", "btn btn--quiet btn--sm pt-clear");
			__builder.AddAttribute(272, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ClearOptionalModules));
			__builder.AddContent(273, "Clear optional");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(274, "\n\n                ");
		__builder.OpenElement(275, "div");
		__builder.AddAttribute(276, "class", "pt-tray");
		if (list4.Count == 0)
		{
			__builder.AddMarkupContent(277, "<span class=\"pt-empty\">No modules selected — the scenario runs with just its required sets.</span>");
		}
		else
		{
			foreach (var s in list4)
			{
				if (IsModuleRequired(s.Item1))
				{
					__builder.OpenElement(278, "span");
					__builder.AddAttribute(279, "class", "pt-chip is-required");
					__builder.AddAttribute(280, "title", s.Item2 + " is part of this scenario and cannot be removed");
					__builder.OpenElement(281, "span");
					__builder.AddContent(282, s.Item2);
					__builder.CloseElement();
					__builder.AddMarkupContent(283, "\n                                    ");
					__builder.AddMarkupContent(284, "<span class=\"pt-chip__tag\">required</span>");
					__builder.CloseElement();
					continue;
				}
				__builder.OpenElement(285, "button");
				__builder.AddAttribute(286, "type", "button");
				__builder.AddAttribute(287, "class", "pt-chip");
				__builder.AddAttribute(288, "title", "Remove " + s.Item2);
				__builder.AddAttribute(289, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					RemoveModule(s.Item1);
				}));
				__builder.OpenElement(290, "span");
				__builder.AddContent(291, s.Item2);
				__builder.CloseElement();
				if (IsNemesisId(s.Item1))
				{
					__builder.AddMarkupContent(292, "<span class=\"pt-chip__tag\">nemesis</span>");
				}
				__builder.AddMarkupContent(293, "<span class=\"pt-chip__x\" aria-hidden=\"true\">×</span>");
				__builder.CloseElement();
			}
		}
		if (suggestion != null && !selectedModules.Contains(suggestion.Id))
		{
			__builder.OpenElement(294, "button");
			__builder.AddAttribute(295, "type", "button");
			__builder.AddAttribute(296, "class", "pt-suggest");
			__builder.AddAttribute(297, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				selectedModules.Add(suggestion.Id);
			}));
			__builder.AddContent(298, "+ Add ");
			__builder.AddContent(299, suggestion.Name);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(300, "\n\n                ");
		__builder.OpenElement(301, "div");
		__builder.AddAttribute(302, "class", "pt-panel");
		__builder.OpenElement(303, "div");
		__builder.AddAttribute(304, "class", "pt-mod-controls");
		__builder.OpenElement(305, "input");
		__builder.AddAttribute(306, "type", "search");
		__builder.AddAttribute(307, "class", "field__input");
		__builder.AddAttribute(308, "aria-label", "Search modules");
		__builder.AddAttribute(309, "placeholder", "Search modules and nemesis sets...");
		__builder.AddAttribute(310, "onkeyup", EventCallback.Factory.Create((object)this, (Action<KeyboardEventArgs>)HandleFilterKey));
		__builder.AddAttribute(311, "value", BindConverter.FormatValue(moduleFilter));
		__builder.AddAttribute(312, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			moduleFilter = __value;
		}, moduleFilter));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.AddMarkupContent(313, "\n                        ");
		__builder.OpenElement(314, "label");
		__builder.AddAttribute(315, "class", "pt-toggle");
		__builder.OpenElement(316, "input");
		__builder.AddAttribute(317, "type", "checkbox");
		__builder.AddAttribute(318, "checked", BindConverter.FormatValue(showNemesisSets));
		__builder.AddAttribute(319, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
		{
			showNemesisSets = __value;
		}, showNemesisSets));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(320, "\n                            ");
		__builder.OpenElement(321, "span");
		__builder.AddContent(322, "Browse nemesis sets (");
		__builder.AddContent(323, NemesisTotal);
		__builder.AddContent(324, ")");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(325, "\n\n                    ");
		__builder.OpenElement(326, "div");
		__builder.AddAttribute(327, "class", "pt-scroll");
		if (!flag3)
		{
			__builder.OpenElement(328, "div");
			__builder.AddAttribute(329, "class", "pt-empty");
			__builder.AddContent(330, "No matches for \"");
			__builder.AddContent(331, moduleFilter);
			__builder.AddContent(332, "\".");
			__builder.CloseElement();
		}
		if (list.Count > 0)
		{
			__builder.OpenElement(333, "div");
			__builder.AddAttribute(334, "class", "t-label pt-group-label");
			__builder.AddMarkupContent(335, "Playtest (unreleased) · ");
			__builder.AddContent(336, GroupCount(list.Count, playtestModules.Count, flag));
			__builder.CloseElement();
			__builder.AddMarkupContent(337, "\n                            ");
			__builder.OpenElement(338, "div");
			__builder.AddAttribute(339, "class", "pt-mods");
			foreach (Entry m in list)
			{
				__builder.OpenElement(340, "label");
				__builder.AddAttribute(341, "class", "pt-mod " + (selectedModules.Contains(m.Id) ? "is-on" : "") + " " + (IsModuleRequired(m.Id) ? "is-required" : ""));
				__builder.AddAttribute(342, "title", IsModuleRequired(m.Id) ? (m.Name + " is part of this scenario and cannot be removed") : m.Name);
				__builder.OpenElement(343, "input");
				__builder.AddAttribute(344, "type", "checkbox");
				__builder.AddAttribute(345, "checked", selectedModules.Contains(m.Id));
				__builder.AddAttribute(346, "disabled", IsModuleRequired(m.Id));
				__builder.AddAttribute(347, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					ToggleModule(m.Id, (bool)e.Value);
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(348, "\n                                        ");
				__builder.OpenElement(349, "span");
				__builder.AddContent(350, m.Name);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (list2.Count > 0)
		{
			__builder.OpenElement(351, "div");
			__builder.AddAttribute(352, "class", "t-label pt-group-label");
			__builder.AddMarkupContent(353, "Official modulars · ");
			__builder.AddContent(354, GroupCount(list2.Count, OfficialTotal, flag));
			__builder.CloseElement();
			__builder.AddMarkupContent(355, "\n                            ");
			__builder.OpenElement(356, "div");
			__builder.AddAttribute(357, "class", "pt-mods");
			foreach (SimpleModule m2 in list2)
			{
				__builder.OpenElement(358, "label");
				__builder.AddAttribute(359, "class", "pt-mod " + (selectedModules.Contains(m2.Id) ? "is-on" : "") + " " + (IsModuleRequired(m2.Id) ? "is-required" : ""));
				__builder.AddAttribute(360, "title", IsModuleRequired(m2.Id) ? (m2.Name + " is part of this scenario and cannot be removed") : m2.Name);
				__builder.OpenElement(361, "input");
				__builder.AddAttribute(362, "type", "checkbox");
				__builder.AddAttribute(363, "checked", selectedModules.Contains(m2.Id));
				__builder.AddAttribute(364, "disabled", IsModuleRequired(m2.Id));
				__builder.AddAttribute(365, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					ToggleModule(m2.Id, (bool)e.Value);
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(366, "\n                                        ");
				__builder.OpenElement(367, "span");
				__builder.AddContent(368, m2.Name);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (flag2)
		{
			__builder.OpenElement(369, "div");
			__builder.AddAttribute(370, "class", "t-label pt-group-label");
			__builder.AddMarkupContent(371, "Nemesis sets · ");
			__builder.AddContent(372, GroupCount(list3.Count, NemesisTotal, flag));
			__builder.CloseElement();
			__builder.AddMarkupContent(373, "\n                            ");
			__builder.OpenElement(374, "div");
			__builder.AddAttribute(375, "class", "pt-mods");
			foreach (SimpleModule m3 in list3)
			{
				__builder.OpenElement(376, "label");
				__builder.AddAttribute(377, "class", "pt-mod " + (selectedModules.Contains(m3.Id) ? "is-on" : "") + " " + (IsModuleRequired(m3.Id) ? "is-required" : ""));
				__builder.AddAttribute(378, "title", IsModuleRequired(m3.Id) ? (m3.Name + " is part of this scenario and cannot be removed") : m3.Name);
				__builder.OpenElement(379, "input");
				__builder.AddAttribute(380, "type", "checkbox");
				__builder.AddAttribute(381, "checked", selectedModules.Contains(m3.Id));
				__builder.AddAttribute(382, "disabled", IsModuleRequired(m3.Id));
				__builder.AddAttribute(383, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					ToggleModule(m3.Id, (bool)e.Value);
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(384, "\n                                        ");
				__builder.OpenElement(385, "span");
				__builder.AddContent(386, m3.Name);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(startError))
		{
			__builder.OpenElement(387, "div");
			__builder.AddAttribute(388, "class", "pt-error t-small t-danger");
			__builder.AddContent(389, startError);
			__builder.CloseElement();
		}
		__builder.OpenElement(390, "div");
		__builder.AddAttribute(391, "class", "pt-summary");
		__builder.AddContent(392, VillainDisplayName());
		__builder.AddMarkupContent(393, " · ");
		__builder.AddContent(394, selectedDifficulty);
		__builder.AddMarkupContent(395, " · ");
		__builder.AddContent(396, PlayerCount);
		__builder.AddContent(397, " ");
		__builder.AddContent(398, (PlayerCount == 1) ? "hero" : "heroes");
		__builder.AddMarkupContent(399, " · ");
		__builder.AddContent(400, selectedModules.Count);
		__builder.AddContent(401, " ");
		__builder.AddContent(402, (selectedModules.Count == 1) ? "module" : "modules");
		__builder.CloseElement();
		__builder.AddMarkupContent(403, "\n            ");
		__builder.OpenElement(404, "div");
		__builder.AddAttribute(405, "class", "pt-actions");
		__builder.OpenElement(406, "label");
		__builder.AddAttribute(407, "class", "pt-seed");
		__builder.AddAttribute(408, "title", "The same seed plays the same game. Leave it blank for a new one.");
		__builder.AddMarkupContent(409, "<span class=\"t-label\">Seed</span>\n                    ");
		__builder.OpenElement(410, "input");
		__builder.AddAttribute(411, "class", "field__input");
		__builder.AddAttribute(412, "type", "number");
		__builder.AddAttribute(413, "min", "1");
		__builder.AddAttribute(414, "placeholder", "Random");
		__builder.AddAttribute(415, "value", BindConverter.FormatValue(simSeed, CultureInfo.InvariantCulture));
		__builder.AddAttribute(416, "onchange", EventCallback.Factory.CreateBinder(this, (int? __value) =>
		{
			simSeed = __value;
		}, simSeed, CultureInfo.InvariantCulture));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(417, "\n                ");
		__builder.OpenElement(418, "button");
		__builder.AddAttribute(419, "type", "button");
		__builder.AddAttribute(420, "class", "btn");
		__builder.AddAttribute(421, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)StartSimulation));
		__builder.AddAttribute(422, "disabled", !CanStart || PlayerCount > 1 || simStarting);
		__builder.AddAttribute(423, "title", (PlayerCount > 1) ? "The AI plays one hero" : "The AI plays this game, then you can watch it");
		__builder.AddContent(424, simStarting ? "Starting..." : "Simulate");
		__builder.CloseElement();
		__builder.AddMarkupContent(425, "\n                ");
		__builder.OpenElement(426, "button");
		__builder.AddAttribute(427, "type", "button");
		__builder.AddAttribute(428, "class", "btn btn--primary");
		__builder.AddAttribute(429, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)StartPlaytest));
		__builder.AddAttribute(430, "disabled", !CanStart || isStarting);
		__builder.AddContent(431, isStarting ? "Starting..." : "Start Playtest Game");
		__builder.CloseElement();
		__builder.CloseElement();
		if (sims.Count > 0)
		{
			__builder.OpenElement(432, "div");
			__builder.AddAttribute(433, "class", "pt-sims");
			__builder.AddMarkupContent(434, "<h2 class=\"t-label\">Simulated games</h2>");
			foreach (AdminSimulationDto sim in sims)
			{
				AdminSimulationDto s2 = sim;
				__builder.OpenElement(435, "div");
				__builder.AddAttribute(436, "class", "pt-sim is-" + s2.Status);
				__builder.OpenElement(437, "div");
				__builder.AddAttribute(438, "class", "pt-sim__what");
				__builder.OpenElement(439, "span");
				__builder.AddAttribute(440, "class", "pt-sim__title");
				__builder.AddContent(441, s2.Title);
				__builder.CloseElement();
				__builder.AddMarkupContent(442, "\n                                ");
				__builder.OpenElement(443, "span");
				__builder.AddAttribute(444, "class", "t-small t-ink-3");
				__builder.AddContent(445, "Seed ");
				__builder.AddContent(446, s2.Seed);
				__builder.AddMarkupContent(447, " · ");
				__builder.AddContent(448, s2.StartedAt.ToLocalTime().ToString("MMM d, h:mm tt"));
				__builder.CloseElement();
				__builder.AddMarkupContent(449, "\n                                ");
				__builder.OpenElement(450, "span");
				__builder.AddAttribute(451, "class", "t-small " + ((s2.Status == "failed") ? "t-danger" : "t-ink-2"));
				string status = s2.Status;
				string textContent;
				if (status == "running")
				{
					textContent = "Playing. " + s2.Progress;
				}
				else
				{
					textContent = ((!(status == "failed")) ? s2.Result : s2.Error);
				}
				__builder.AddContent(452, textContent);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(453, "\n                            ");
				__builder.OpenElement(454, "div");
				__builder.AddAttribute(455, "class", "pt-sim__acts");
				if (s2.HasReplay)
				{
					__builder.OpenElement(456, "button");
					__builder.AddAttribute(457, "type", "button");
					__builder.AddAttribute(458, "class", "btn btn--primary btn--sm");
					__builder.AddAttribute(459, "disabled", watching == s2.Id);
					__builder.AddAttribute(460, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => WatchSimulation(s2)));
					__builder.AddContent(461, (watching == s2.Id) ? "Loading..." : "Watch");
					__builder.CloseElement();
				}
				if (s2.Status != "running")
				{
					__builder.OpenElement(462, "button");
					__builder.AddAttribute(463, "type", "button");
					__builder.AddAttribute(464, "class", "btn btn--quiet btn--sm");
					__builder.AddAttribute(465, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleSimLog(s2)));
					__builder.AddContent(466, (openLogId == s2.Id) ? "Hide log" : "Log");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (openLogId == s2.Id)
				{
					__builder.OpenElement(467, "pre");
					__builder.AddAttribute(468, "class", "pt-sim__log");
					__builder.AddContent(469, openLog ?? "Loading...");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(470, "<p class=\"pt-hint\">\n                Server requires the <code>Admin</code> role for <code>/api/game/playtest</code>; the page itself is also role-gated.\n                Playtest entries (unreleased scenarios / modules / precons) live in <code>playtestVillains</code> / <code>playtestModules</code> / <code>playtestPrecons</code> below.\n                Official scenarios, modulars, and nemesis sets are pulled from <code>OfficialCatalog</code> shared with <code>/test</code>.\n            </p>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private async Task LoadPreconsAsync()
	{
		try
		{
			List<PreconOptionDto> list = await Http.GetFromJsonAsync<List<PreconOptionDto>>("api/game/precons");
			if (list != null && list.Count > 0)
			{
				playtestPrecons = list.Select((PreconOptionDto p) => new Entry
				{
					Id = p.Id,
					Name = p.HeroName
				}).ToList();
			}
		}
		catch (Exception)
		{
		}
	}

	private void SetPlayerCount(int count)
	{
		count = Math.Clamp(count, 1, 4);
		while (extraSeats.Count > count - 1)
		{
			extraSeats.RemoveAt(extraSeats.Count - 1);
		}
		while (extraSeats.Count < count - 1)
		{
			extraSeats.Add(new Seat());
		}
	}

	private static string BuildDifficultyString(string standard, string expert)
	{
		string text = ((standard == "I") ? "Standard" : ("Standard " + standard));
		if (string.IsNullOrEmpty(expert))
		{
			return text;
		}
		if (expert == "IV")
		{
			return "Expert IV";
		}
		if (standard == "I" && expert == "I")
		{
			return "Expert";
		}
		return text + " Expert " + expert;
	}

	private bool MatchesFilter(string name)
	{
		if (!string.IsNullOrWhiteSpace(moduleFilter))
		{
			return name.Contains(moduleFilter, StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	private IEnumerable<Entry> FilteredPlaytestModules()
	{
		return playtestModules.Where((Entry m) => MatchesFilter(m.Name));
	}

	private IEnumerable<SimpleModule> FilteredOfficialModulars()
	{
		return from m in OfficialCatalog.Modules
			where !m.IsNemesis && MatchesFilter(m.Name)
			orderby m.Name
			select m;
	}

	private IEnumerable<SimpleModule> FilteredOfficialNemesisSets()
	{
		return from m in OfficialCatalog.Modules
			where m.IsNemesis && MatchesFilter(m.Name)
			orderby m.Name
			select m;
	}

	private List<string> RequiredModuleIds()
	{
		SimpleVillain simpleVillain = OfficialCatalog.Villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
		if (simpleVillain == null)
		{
			return new List<string>();
		}
		return (simpleVillain.DefaultModules ?? new List<string>()).Concat(simpleVillain.SetAsideModules ?? new List<string>()).Distinct().ToList();
	}

	private bool IsModuleRequired(string id)
	{
		return RequiredModuleIds().Contains(id);
	}

	private void ApplyVillainModules()
	{
		SimpleVillain simpleVillain = OfficialCatalog.Villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
		if (simpleVillain == null)
		{
			return;
		}
		foreach (string item in RequiredModuleIds())
		{
			selectedModules.Add(item);
		}
		foreach (string item2 in simpleVillain.PreselectedModules ?? new List<string>())
		{
			selectedModules.Add(item2);
		}
	}

	private void ToggleModule(string id, bool on)
	{
		if (on)
		{
			selectedModules.Add(id);
		}
		else if (!IsModuleRequired(id))
		{
			selectedModules.Remove(id);
		}
	}

	private void RemoveModule(string id)
	{
		if (!IsModuleRequired(id))
		{
			selectedModules.Remove(id);
		}
	}

	private void ClearOptionalModules()
	{
		List<string> required = RequiredModuleIds();
		selectedModules.RemoveWhere((string id) => !required.Contains(id));
	}

	private void HandleVillainChanged(string? villainId)
	{
		if (!string.IsNullOrEmpty(villainId))
		{
			selectedVillain = villainId;
			selectedModules.Clear();
			ApplyVillainModules();
			SimpleVillain simpleVillain = OfficialCatalog.Villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
			if (simpleVillain != null && simpleVillain.MainSchemeStage1Options?.Any() == true)
			{
				selectedMainSchemeStage1 = simpleVillain.MainSchemeStage1Options.FirstOrDefault();
			}
			else
			{
				selectedMainSchemeStage1 = null;
			}
			if (simpleVillain != null && simpleVillain.MainSchemeStage2Options?.Any() == true)
			{
				selectedMainSchemeStage2 = simpleVillain.MainSchemeStage2Options.FirstOrDefault();
			}
			else
			{
				selectedMainSchemeStage2 = null;
			}
		}
	}

	protected override async Task OnInitializedAsync()
	{
		LoadSimulations().ContinueWith((Task _) => InvokeAsync((Action)StateHasChanged));
		await LoadPreconsAsync();
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "playtestLastSetup" });
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			SavedPlaytestSetup saved = JsonSerializer.Deserialize<SavedPlaytestSetup>(text);
			if (saved == null)
			{
				return;
			}
			if (!string.IsNullOrEmpty(saved.PreconId) && playtestPrecons.Any((Entry p) => p.Id == saved.PreconId))
			{
				selectedPreconId = saved.PreconId;
			}
			if (!string.IsNullOrEmpty(saved.Villain) && (playtestVillains.Any((Entry v) => v.Id == saved.Villain) || OfficialCatalog.Villains.Any((SimpleVillain v) => v.Id == saved.Villain)))
			{
				selectedVillain = saved.Villain;
			}
			bool flag;
			switch (saved.Standard)
			{
			case "I":
			case "II":
			case "III":
			case "IV":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				selectedStandard = saved.Standard;
			}
			string expert = saved.Expert;
			if (expert == null || expert.Length != 0)
			{
				switch (expert)
				{
				case "I":
				case "II":
				case "IV":
					break;
				default:
					goto IL_02c3;
				}
			}
			flag = true;
			goto IL_02c6;
			IL_02c6:
			if (flag)
			{
				selectedExpert = saved.Expert;
			}
			showNemesisSets = saved.ShowNemesisSets;
			if (saved.Modules != null)
			{
				foreach (string item in saved.Modules.Where((string id) => ModuleNameById.ContainsKey(id)))
				{
					selectedModules.Add(item);
				}
			}
			foreach (string item2 in RequiredModuleIds())
			{
				selectedModules.Add(item2);
			}
			SimpleVillain? simpleVillain = OfficialCatalog.Villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
			if (simpleVillain != null && simpleVillain.MainSchemeStage1Options?.Contains(saved.MainSchemeStage1) == true)
			{
				selectedMainSchemeStage1 = saved.MainSchemeStage1;
			}
			if (simpleVillain != null && simpleVillain.MainSchemeStage2Options?.Contains(saved.MainSchemeStage2) == true)
			{
				selectedMainSchemeStage2 = saved.MainSchemeStage2;
			}
			if (saved.DeckId.HasValue)
			{
				deckIdInput = saved.DeckId.Value.ToString();
				await ValidateDeck();
			}
			foreach (SavedSeat savedSeat in (saved.ExtraSeats ?? new List<SavedSeat>()).Take(3))
			{
				Seat seat = new Seat();
				if (!string.IsNullOrEmpty(savedSeat.PreconId) && playtestPrecons.Any((Entry p) => p.Id == savedSeat.PreconId))
				{
					seat.PreconId = savedSeat.PreconId;
				}
				extraSeats.Add(seat);
				if (savedSeat.DeckId.HasValue)
				{
					seat.Input = savedSeat.DeckId.Value.ToString();
					await ValidateSeatDeck(seat);
				}
			}
			return;
			IL_02c3:
			flag = false;
			goto IL_02c6;
		}
		catch
		{
		}
	}

	private async Task SaveSetup()
	{
		try
		{
			SavedPlaytestSetup value = new SavedPlaytestSetup
			{
				DeckId = selectedDeckId,
				PreconId = (string.IsNullOrEmpty(selectedPreconId) ? null : selectedPreconId),
				Villain = selectedVillain,
				Standard = selectedStandard,
				Expert = selectedExpert,
				Modules = selectedModules.ToList(),
				ShowNemesisSets = showNemesisSets,
				ExtraSeats = extraSeats.Select((Seat s) => new SavedSeat
				{
					DeckId = s.DeckId,
					PreconId = s.PreconId
				}).ToList(),
				MainSchemeStage1 = (string.IsNullOrEmpty(selectedMainSchemeStage1) ? null : selectedMainSchemeStage1),
				MainSchemeStage2 = (string.IsNullOrEmpty(selectedMainSchemeStage2) ? null : selectedMainSchemeStage2)
			};
			await JS.InvokeVoidAsync("localStorage.setItem", "playtestLastSetup", JsonSerializer.Serialize(value));
		}
		catch
		{
		}
	}

	private string GetModuleName(string id)
	{
		if (!ModuleNameById.TryGetValue(id, out string value))
		{
			return id;
		}
		return value;
	}

	private static bool IsNemesisId(string id)
	{
		return id.StartsWith("nemesis-", StringComparison.OrdinalIgnoreCase);
	}

	private static string GroupCount(int shown, int total, bool filterActive)
	{
		if (filterActive)
		{
			return $"{shown} of {total}";
		}
		return $"{total}";
	}

	private string VillainDisplayName()
	{
		return playtestVillains.FirstOrDefault((Entry v) => v.Id == selectedVillain)?.Name ?? OfficialCatalog.Villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain)?.Name ?? selectedVillain;
	}

	private Entry? GetSuggestedNemesis()
	{
		DeckValidationResponse? deckValidationResponse = deckValidation;
		string heroName = ((deckValidationResponse != null && deckValidationResponse.IsValid) ? deckValidation.HeroName : PreconHeroName());
		if (string.IsNullOrWhiteSpace(heroName))
		{
			return null;
		}
		SimpleModule simpleModule = OfficialCatalog.Modules.FirstOrDefault((SimpleModule m) => m.IsNemesis && m.Name.StartsWith(heroName, StringComparison.OrdinalIgnoreCase));
		if (simpleModule != null)
		{
			return new Entry
			{
				Id = simpleModule.Id,
				Name = simpleModule.Name
			};
		}
		return playtestModules.FirstOrDefault((Entry m) => IsNemesisId(m.Id) && m.Name.StartsWith(heroName, StringComparison.OrdinalIgnoreCase));
	}

	private string? PreconHeroName()
	{
		if (string.IsNullOrEmpty(selectedPreconId))
		{
			return null;
		}
		string text = playtestPrecons.FirstOrDefault((Entry p) => p.Id == selectedPreconId)?.Name;
		if (text == null)
		{
			return null;
		}
		int num = text.IndexOf(" (");
		if (num <= 0)
		{
			return text;
		}
		return text.Substring(0, num);
	}

	private void HandleFilterKey(KeyboardEventArgs e)
	{
		if (e.Key == "Escape")
		{
			moduleFilter = "";
		}
		else
		{
			if (e.Key != "Enter")
			{
				return;
			}
			List<string> list = VisibleModuleIds();
			if (list.Count == 1)
			{
				string text = list[0];
				if (!selectedModules.Add(text))
				{
					RemoveModule(text);
				}
				moduleFilter = "";
			}
		}
	}

	private List<string> VisibleModuleIds()
	{
		List<string> list = new List<string>();
		list.AddRange(from m in FilteredPlaytestModules()
			select m.Id);
		list.AddRange(from m in FilteredOfficialModulars()
			select m.Id);
		if (showNemesisSets || !string.IsNullOrWhiteSpace(moduleFilter))
		{
			list.AddRange(from m in FilteredOfficialNemesisSets()
				select m.Id);
		}
		return list;
	}

	private async Task HandleDeckKey(KeyboardEventArgs e)
	{
		if (e.Key == "Enter")
		{
			await ValidateDeck();
		}
	}

	private async Task ValidateDeck()
	{
		if (string.IsNullOrWhiteSpace(deckIdInput))
		{
			deckValidation = null;
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(deckIdInput, out var deckId))
		{
			deckValidation = new DeckValidationResponse
			{
				IsValid = false,
				Error = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...)."
			};
			return;
		}
		isValidating = true;
		StateHasChanged();
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", new ValidateDeckRequest
			{
				DeckId = deckId
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				deckValidation = await httpResponseMessage.Content.ReadFromJsonAsync<DeckValidationResponse>();
				if (deckValidation?.IsValid ?? false)
				{
					selectedDeckId = deckId;
					deckIdInput = "";
				}
			}
			else
			{
				deckValidation = new DeckValidationResponse
				{
					IsValid = false,
					Error = "Failed to validate deck"
				};
			}
		}
		catch (Exception ex)
		{
			deckValidation = new DeckValidationResponse
			{
				IsValid = false,
				Error = "Error: " + ex.Message
			};
		}
		finally
		{
			isValidating = false;
			StateHasChanged();
		}
	}

	private async Task ValidateSeatDeck(Seat seat)
	{
		if (string.IsNullOrWhiteSpace(seat.Input))
		{
			seat.Validation = null;
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(seat.Input, out var deckId))
		{
			seat.Validation = new DeckValidationResponse
			{
				IsValid = false,
				Error = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...)."
			};
			return;
		}
		seat.IsValidating = true;
		StateHasChanged();
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", new ValidateDeckRequest
			{
				DeckId = deckId
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				seat.Validation = await httpResponseMessage.Content.ReadFromJsonAsync<DeckValidationResponse>();
				if (seat.Validation?.IsValid ?? false)
				{
					seat.DeckId = deckId;
					seat.Input = "";
				}
			}
			else
			{
				seat.Validation = new DeckValidationResponse
				{
					IsValid = false,
					Error = "Deck failed validation"
				};
			}
		}
		catch (Exception ex)
		{
			seat.Validation = new DeckValidationResponse
			{
				IsValid = false,
				Error = "Error: " + ex.Message
			};
		}
		finally
		{
			seat.IsValidating = false;
			StateHasChanged();
		}
	}

	private string PreconHeroName(string? preconId)
	{
		string text;
		if (!string.IsNullOrEmpty(preconId))
		{
			text = playtestPrecons.FirstOrDefault((Entry p) => p.Id == preconId)?.Name;
			if (text == null)
			{
				return "";
			}
		}
		else
		{
			text = "";
		}
		return text;
	}

	private void ClearSeatDeck(Seat seat)
	{
		seat.Validation = null;
		seat.DeckId = null;
		seat.Input = "";
	}

	private async Task LoadSimulations()
	{
		try
		{
			sims = (await Http.GetFromJsonAsync<List<AdminSimulationDto>>("api/admin/simulations")) ?? new List<AdminSimulationDto>();
			if (sims.Any((AdminSimulationDto s) => s.Status == "running"))
			{
				if (simPoll != null)
				{
					return;
				}
				simPoll = new Timer((object? _) =>
				{
					InvokeAsync(async () =>
					{
						await LoadSimulations();
						StateHasChanged();
					});
				}, null, 2000, 2000);
			}
			else
			{
				simPoll?.Dispose();
				simPoll = null;
			}
		}
		catch
		{
		}
	}

	private async Task StartSimulation()
	{
		if (!CanStart || PlayerCount > 1 || simStarting)
		{
			return;
		}
		simStarting = true;
		startError = null;
		try
		{
			string value = ((deckValidation?.IsValid ?? false) ? deckValidation.HeroName : PreconHeroName(selectedPreconId));
			AdminSimulationRequest value2 = new AdminSimulationRequest
			{
				PreconId = ((deckValidation?.IsValid ?? false) ? null : selectedPreconId),
				MarvelCdbDeckId = ((deckValidation?.IsValid ?? false) ? selectedDeckId : ((long?)null)),
				VillainId = selectedVillain,
				Difficulty = selectedDifficulty,
				Modules = selectedModules.ToList(),
				MainSchemeStage1 = selectedMainSchemeStage1,
				MainSchemeStage2 = selectedMainSchemeStage2,
				Seed = simSeed,
				Title = $"{value} vs {VillainDisplayName()}, {selectedDifficulty}"
			};
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/admin/simulations", value2);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				startError = await httpResponseMessage.Content.ReadAsStringAsync();
			}
			await SaveSetup();
			await LoadSimulations();
		}
		catch (Exception ex)
		{
			startError = "Error: " + ex.Message;
		}
		finally
		{
			simStarting = false;
			StateHasChanged();
		}
	}

	private async Task WatchSimulation(AdminSimulationDto sim)
	{
		watching = sim.Id;
		try
		{
			using MemoryStream stream = new MemoryStream(await Http.GetByteArrayAsync("api/admin/simulations/" + sim.Id + "/replay"));
			if (await ReplayService.LoadReplayFromFile(stream))
			{
				Navigation.NavigateTo("/replay-viewer");
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Could not open that replay: " + ex.Message);
		}
		finally
		{
			watching = null;
		}
	}

	private async Task ToggleSimLog(AdminSimulationDto sim)
	{
		if (openLogId == sim.Id)
		{
			openLogId = null;
			openLog = null;
			return;
		}
		openLogId = sim.Id;
		openLog = null;
		try
		{
			openLog = await Http.GetStringAsync("api/admin/simulations/" + sim.Id + "/log");
		}
		catch (Exception ex)
		{
			openLog = "Could not load the log: " + ex.Message;
		}
	}

	public void Dispose()
	{
		simPoll?.Dispose();
	}

	private async Task StartPlaytest()
	{
		if (!CanStart || isStarting)
		{
			return;
		}
		isStarting = true;
		startError = null;
		StateHasChanged();
		try
		{
			CreatePlaytestRequest request = new CreatePlaytestRequest
			{
				HeroId = (deckValidation?.HeroName ?? PreconHeroName(selectedPreconId)),
				VillainId = selectedVillain,
				Aspect = (deckValidation?.Aspect ?? "aggression"),
				Difficulty = selectedDifficulty,
				MarvelCdbDeckId = selectedDeckId,
				Modules = selectedModules.ToList(),
				PreconId = (((deckValidation?.IsValid ?? false) || string.IsNullOrEmpty(selectedPreconId)) ? null : selectedPreconId),
				MainSchemeStage1 = selectedMainSchemeStage1,
				MainSchemeStage2 = selectedMainSchemeStage2,
				ExtraSeats = extraSeats.Select((Seat s) => new PlaytestSeat
				{
					HeroId = (s.Validation?.HeroName ?? PreconHeroName(s.PreconId)),
					Aspect = (s.Validation?.Aspect ?? "aggression"),
					MarvelCdbDeckId = s.DeckId,
					PreconId = (s.DeckId.HasValue ? null : s.PreconId)
				}).ToList()
			};
			GameStateSnapshot state = await GameApi.CreatePlaytestGameAsync(request);
			if (state != null && !string.IsNullOrEmpty(state.GameId))
			{
				await SaveSetup();
				await LastGameSetupStorage.SaveAsync(JS, state.GameId, request, null, "api/game/playtest");
				Navigation.NavigateTo("/game/" + state.GameId);
			}
			else
			{
				startError = "Failed to create playtest game (server returned no game id).";
			}
		}
		catch (Exception ex)
		{
			startError = "Error: " + ex.Message;
		}
		finally
		{
			isStarting = false;
			StateHasChanged();
		}
	}
}
