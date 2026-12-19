using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components;
using MarvelChampions.Web.Client.Components.Game;
using MarvelChampions.Web.Client.Components.Home.V2;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/")]
[Route("/test")]
public class Play : ComponentBase, IDisposable
{
	private sealed class ExtraSeat
	{
		public string Input { get; set; } = "";

		public long? DeckId { get; set; }

		public DeckValidationResponse? Validation { get; set; }

		public bool IsValidating { get; set; }

		public CancellationTokenSource? Pending { get; set; }

		public bool IsReady
		{
			get
			{
				DeckValidationResponse? validation = Validation;
				if (validation != null && validation.IsValid)
				{
					return DeckId.HasValue;
				}
				return false;
			}
		}
	}

	private enum CustomMode
	{
		Solo,
		MultiHanded,
		Online
	}

	private sealed class SavedScenario
	{
		public string Name { get; set; } = "";

		public string Villain { get; set; } = "";

		public List<string>? Modules { get; set; }

		public string? Standard { get; set; }

		public string? Expert { get; set; }

		public int? League { get; set; }
	}

	private sealed class TableByCode
	{
		public string? GameId { get; set; }

		public string? Status { get; set; }
	}

	private class PlayPresetChallengeRequest
	{
		public string Name { get; set; } = "";

		public string HeroId { get; set; } = "";

		public string VillainId { get; set; } = "";

		public List<string> ModuleIds { get; set; } = new List<string>();

		public string Difficulty { get; set; } = "Standard";

		public long? DeckId { get; set; }

		public Dictionary<string, int>? DeckSlots { get; set; }

		public string? Aspect { get; set; }

		public string? MainSchemeStage1 { get; set; }

		public string? MainSchemeStage2 { get; set; }

		public List<SeatSetup> ExtraSeats { get; set; } = new List<SeatSetup>();

		public string? OneShotId { get; set; }

		public string? OneShotScenarioId { get; set; }
	}

	private class PresetChallengeResponse
	{
		public string GameSessionId { get; set; } = "";
	}

	private class ValidateDeckRequest
	{
		public long? DeckId { get; set; }

		public string? ExpectedHeroId { get; set; }

		public string? ExpectedAspect { get; set; }

		public int? MaxCardId { get; set; }
	}

	private class DeckValidationResponse
	{
		public bool IsValid { get; set; }

		public string? Error { get; set; }

		public string? DeckName { get; set; }

		public string? HeroName { get; set; }

		public string? Aspect { get; set; }

		public string? Aspect2 { get; set; }

		public List<string> Errors { get; set; } = new List<string>();

		public List<string> Warnings { get; set; } = new List<string>();
	}

	private bool? firstGameShown;

	private Dictionary<string, ChallengeProgress> progress = new Dictionary<string, ChallengeProgress>();

	private Dictionary<int, (int Won, int Total)> cycleStats = new Dictionary<int, (int, int)>();

	private static readonly Dictionary<int, string> CycleNames = new Dictionary<int, string>
	{
		{ 1, "Core Set" },
		{ 2, "The Rise of Red Skull" },
		{ 3, "The Galaxy's Most Wanted" },
		{ 4, "The Mad Titan's Shadow" },
		{ 5, "Sinister Motives" },
		{ 6, "Mutant Genesis" },
		{ 7, "NeXt Evolution" },
		{ 8, "The Age of Apocalypse" },
		{ 9, "Agents of S.H.I.E.L.D." },
		{ 10, "Civil War" },
		{ 11, "Fear No Evil" }
	};

	private int totalChallengesWon;

	private bool showCustomSetup;

	private bool isAdmin;

	private bool showVillainModal;

	private bool showModulesModal;

	private string marvelCdbDeckId = "";

	private long? selectedMarvelCdbDeckId;

	private Dictionary<string, int>? customDeckSlots;

	private List<ResumableGameDto> resumableGames = new List<ResumableGameDto>();

	private DeckValidationResponse? deckValidation;

	private bool isValidating;

	private readonly List<ExtraSeat> extraSeats = new List<ExtraSeat>();

	private int customFirstPlayer = 1;

	private CustomMode customMode;

	private CancellationTokenSource? _mainDeckTyping;

	private string? selectedVillain;

	private List<string> selectedModules = new List<string>();

	private string villainSearchTerm = "";

	private string moduleSearchTerm = "";

	private bool showNemesisSets;

	private string? selectedMainSchemeStage1;

	private string? selectedMainSchemeStage2;

	private const string RandomSchemePick = "random";

	private string selectedStandardDifficulty = "Standard I";

	private string? selectedExpertDifficulty;

	private bool isStartingGame;

	private string? startGameError;

	private static readonly TimeZoneInfo SiteTimeZone = ResolveSiteTimeZone();

	private VTChallenge? todaysChallenge;

	private bool dailyCompletedToday;

	private bool dailyReplayMode;

	private bool isStartingDaily;

	private string dailyDeckIdInput = "";

	private string dailyStandard = "Standard I";

	private string dailyExpert = "";

	private string? dailyError;

	private DateOnly activeDailyDate = SiteToday();

	private VTChallenge? weeklyChallenge;

	private bool weeklyCompletedThisWeek;

	private bool weeklyReplayMode;

	private bool isStartingWeekly;

	private string weeklyDeckIdInput = "";

	private string weeklyStandard = "Standard I";

	private string weeklyExpert = "";

	private string? weeklyError;

	private DateOnly activeWeeklyStart = DailyChallengeService.WeekStartFor(SiteToday());

	private bool dailyChallengeContext;

	private string? dailyChallengeIdForRun;

	private DateOnly? dailyChallengeDateForRun;

	private bool pendingDeckQueryImport;

	private string? pendingQueryVillain;

	private List<string>? pendingQueryModules;

	private bool scrollToBuild;

	private OneShot? oneShot;

	private List<VTChallenge> oneShotScenarios = new List<VTChallenge>();

	private string oneShotScenarioId = "";

	private bool oneShotDone;

	private bool isStartingOneShot;

	private string? oneShotError;

	private List<string>? oneShotCustomModules;

	private bool showOneShotModules;

	private bool scrollToOneShot;

	private string oneShotModuleSearch = "";

	private bool justCopied;

	private bool justCopiedWeekly;

	private bool justCopiedOneShot;

	private const string SavedScenariosKey = "mc-saved-scenarios";

	private const int MaxSavedScenarios = 30;

	private const int SavedScenarioNameMax = 40;

	private static readonly JsonSerializerOptions SavedScenarioJson = new JsonSerializerOptions(JsonSerializerDefaults.Web)
	{
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
	};

	private List<SavedScenario> savedScenarios = new List<SavedScenario>();

	private string savedScenarioName = "";

	private string? savedScenarioNote;

	private string sharedDeckIdInput = "";

	private Dictionary<string, int>? sharedDeckSlots;

	private Dictionary<string, int>? launchDeckSlots;

	private string sharedStandard = "Standard I";

	private string sharedExpert = "";

	private List<SeatSetup> sharedExtraSeats = new List<SeatSetup>();

	private int sharedFriends;

	private string? sharedSeatsBlocking;

	private string randomDeckIdInput = "";

	private string randomStandard = "Standard I";

	private string randomExpert = "";

	private bool isStartingRandom;

	private string? randomError;

	private SimpleVillain? rolledVillain;

	private List<string> rolledRequestModuleIds = new List<string>();

	private List<string> rolledModuleNames = new List<string>();

	private string? rolledStage1;

	private string? rolledStage2;

	private RandomizerConfigDto randomizerConfig = new RandomizerConfigDto();

	private static readonly Dictionary<string, int> RandomModuleCountOverrides = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { { "hood", 7 } };

	private int leagueLevel = 2;

	private const string StandardSkrull = "Standard Skrull";

	private const string ExpertSkrull = "Expert Skrull";

	private static readonly HashSet<string> SkrullScenarioIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "skrull-empire", "super-skrull", "paibok", "skrull-pantheon", "secret-invasion" };

	private readonly HashSet<string> customStartEnvironments = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private int customHeroic;

	private int customEscalation;

	private int customSkirmish;

	private int customUnseen;

	private bool customTeamUpSwap = true;

	private bool customSideSetsOnly;

	private bool customDoomMode;

	private int onlineSeats = 2;

	private List<OpenTableDto> openTables = new List<OpenTableDto>();

	private Timer? openTablesTimer;

	private List<PublicGameDto> publicGames = new List<PublicGameDto>();

	private bool listMyGames;

	private const string HomeHiddenKey = "mc-home-hidden";

	private bool customizeOpen;

	private HashSet<string> hiddenHome = new HashSet<string>();

	private static readonly (string Id, string Label)[] HomeSections = new (string, string)[13]
	{
		("watch-live", "Watch live"),
		("endeavor", "Endeavor"),
		("ladder", "Challenge ladder"),
		("wall", "The Wall"),
		("nameplates", "Nameplates"),
		("season", "Competitive season"),
		("civil-war", "Civil War"),
		("campaigns", "Campaigns"),
		("decks", "Your decks"),
		("learn", "Learn to play"),
		("rotating", "Daily, weekly and random scenarios"),
		("one-shot", "FFG weekly one-shot"),
		("join-code", "Join by table code")
	};

	private bool tableNotices = true;

	private string tableCode = "";

	private string? tableCodeError;

	private bool joiningByCode;

	private List<SeatSetup> dailyExtraSeats = new List<SeatSetup>();

	private List<SeatSetup> weeklyExtraSeats = new List<SeatSetup>();

	private List<SeatSetup> randomExtraSeats = new List<SeatSetup>();

	private int dailyFriends;

	private int weeklyFriends;

	private int randomFriends;

	private List<SimpleVillain> villains = OfficialCatalog.Villains;

	private List<SimpleModule> availableModules = OfficialCatalog.Modules;

	private HashSet<string> visiblePrivateScenarios = new HashSet<string>();

	private int TotalAvailable => cycleStats.Values.Sum(((int Won, int Total) v) => v.Total);

	private SimpleVillain? CurrentVillain => villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);

	private IEnumerable<string> SelectedModuleNames => selectedModules.Select((string id) => availableModules.FirstOrDefault((SimpleModule m) => m.Id == id)?.Name ?? id);

	private string ModuleChoiceHint
	{
		get
		{
			SimpleVillain currentVillain = CurrentVillain;
			if (currentVillain == null)
			{
				return "Choose a villain first.";
			}
			if (currentVillain.ExactModularCount <= 0)
			{
				int num = currentVillain.RequiredModuleChoices(PlayerCount);
				List<string> pool = currentVillain.ModuleChoicePool ?? new List<string>();
				int value = selectedModules.Count((string m) => pool.Contains(m));
				return $"{currentVillain.Name} asks you to choose {num} set{((num == 1) ? "" : "s")} from its pool. You have {value}.";
			}
			return $"{currentVillain.Name} sets aside exactly {currentVillain.ExactModularCount} modular sets. You have {ChosenModularCount}.";
		}
	}

	private List<PickerSheet.Group> VillainGroups
	{
		get
		{
			List<SimpleVillain> source = GetFilteredVillains().OrderBy((SimpleVillain v) => v.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
			return new List<PickerSheet.Group>
			{
				new PickerSheet.Group("", source.Where((SimpleVillain v) => !IsCustomVillain(v)).Select(Item).ToList()),
				new PickerSheet.Group("Custom", source.Where(IsCustomVillain).Select(CustomItem).ToList(), "fan-made")
			};
			PickerSheet.Item CustomItem(SimpleVillain v)
			{
				return Item(v)with
				{
					Note = CreatorCatalog.By(CreatorCatalog.VillainCreator(v.Id))
				};
			}
			PickerSheet.Item Item(SimpleVillain v)
			{
				return new PickerSheet.Item(v.Id, v.Name, null, Disabled: false, Plates.Villain(v.Id)?.Tier ?? 0);
			}
		}
	}

	private List<PickerSheet.Group> ModuleGroups
	{
		get
		{
			SimpleVillain currentVillain = CurrentVillain;
			List<SimpleModule> filteredModules = GetFilteredModules();
			List<string> required = (currentVillain?.DefaultModules ?? new List<string>()).Concat(currentVillain?.SetAsideModules ?? new List<string>()).ToList();
			List<string> pool = currentVillain?.ModuleChoicePool ?? new List<string>();
			int num = currentVillain?.RequiredModuleChoices(PlayerCount) ?? 0;
			List<SimpleModule> list = filteredModules.Where((SimpleModule m) => required.Contains(m.Id)).ToList();
			List<SimpleModule> choice = ((num > 0) ? filteredModules.Where((SimpleModule m) => pool.Contains(m.Id) && !required.Contains(m.Id)).ToList() : new List<SimpleModule>());
			List<SimpleModule> source = filteredModules.Where((SimpleModule m) => !required.Contains(m.Id) && choice.All((SimpleModule c) => c.Id != m.Id)).ToList();
			List<PickerSheet.Group> list2 = new List<PickerSheet.Group>();
			if (list.Count > 0)
			{
				list2.Add(new PickerSheet.Group("Always included", list.Select((SimpleModule m) => new PickerSheet.Item(m.Id, m.Name, "required", Disabled: true)).ToList(), (currentVillain == null) ? null : ("for " + currentVillain.Name)));
			}
			if (choice.Count > 0)
			{
				list2.Add(new PickerSheet.Group("Choose from these", choice.Select((SimpleModule m) => new PickerSheet.Item(m.Id, m.Name)).ToList(), $"pick {num}"));
			}
			List<SimpleModule> list3 = source.Where((SimpleModule m) => !IsCustomModule(m)).ToList();
			List<SimpleModule> list4 = source.Where(IsCustomModule).ToList();
			if (list3.Count > 0)
			{
				list2.Add(new PickerSheet.Group("Any other set", list3.Select((SimpleModule m) => new PickerSheet.Item(m.Id, m.Name)).ToList()));
			}
			if (list4.Count > 0)
			{
				list2.Add(new PickerSheet.Group("Custom sets", list4.Select(CustomSetItem).ToList(), "fan-made"));
			}
			return list2;
		}
	}

	private string WeekLabel
	{
		get
		{
			DateTime value = activeWeeklyStart.ToDateTime(TimeOnly.MinValue);
			DateTime value2 = value.AddDays(6.0);
			if (value.Month == value2.Month)
			{
				return $"{value:MMM d}–{value2.Day}";
			}
			return $"{value:MMM d} – {value2:MMM d}";
		}
	}

	private int PlayerCount
	{
		get
		{
			if (customMode != CustomMode.Online)
			{
				return extraSeats.Count + 1;
			}
			return onlineSeats;
		}
	}

	private string CustomModeHint => customMode switch
	{
		CustomMode.MultiHanded => "You play every hero on this screen.",
		CustomMode.Online => "You get a table code; each friend joins and plays their own hero.",
		_ => "One hero: yours.",
	};

	private string? CustomStartBlocker
	{
		get
		{
			DeckValidationResponse? deckValidationResponse = deckValidation;
			if (deckValidationResponse != null && deckValidationResponse.IsValid && selectedMarvelCdbDeckId.HasValue)
			{
				if (!string.IsNullOrEmpty(selectedVillain))
				{
					int num = extraSeats.FindIndex((ExtraSeat x) => !x.IsReady);
					if (num < 0)
					{
						if (ModuleChoiceRequirementMet)
						{
							return null;
						}
						return "Choose the villain's modular sets to start.";
					}
					return $"Hero {num + 2} needs a deck.";
				}
				return "Choose a villain to start.";
			}
			return "Choose your deck to start.";
		}
	}

	private string? LaunchStage1 => RollSchemePick(selectedMainSchemeStage1, CurrentVillain?.MainSchemeStage1Options);

	private string? LaunchStage2 => RollSchemePick(selectedMainSchemeStage2, CurrentVillain?.MainSchemeStage2Options);

	private int ChosenModularCount => selectedModules.Count((string m) =>
	{
		SimpleModule? simpleModule = OfficialCatalog.Modules.FirstOrDefault((SimpleModule x) => x.Id == m);
		return simpleModule == null || !simpleModule.IsNemesis;
	});

	private bool ModuleChoiceRequirementMet
	{
		get
		{
			SimpleVillain villain = villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
			if (villain == null)
			{
				return true;
			}
			if (villain.ExactModularCount > 0)
			{
				return ChosenModularCount == villain.ExactModularCount;
			}
			if (!villain.HasModuleChoice)
			{
				return true;
			}
			return selectedModules.Count((string m) => villain.ModuleChoicePool.Contains(m)) >= villain.RequiredModuleChoices(PlayerCount);
		}
	}

	private bool CanStartCustom
	{
		get
		{
			DeckValidationResponse? deckValidationResponse = deckValidation;
			if (deckValidationResponse != null && deckValidationResponse.IsValid && selectedMarvelCdbDeckId.HasValue && !string.IsNullOrEmpty(selectedVillain) && ModuleChoiceRequirementMet)
			{
				return extraSeats.All((ExtraSeat s) => s.IsReady);
			}
			return false;
		}
	}

	private VTChallenge? OneShotPickedScenario
	{
		get
		{
			VTChallenge vTChallenge = oneShotScenarios.FirstOrDefault((VTChallenge s) => s.Id == oneShotScenarioId);
			if (vTChallenge == null)
			{
				if (oneShotScenarios.Count != 1)
				{
					return null;
				}
				vTChallenge = oneShotScenarios[0];
			}
			return vTChallenge;
		}
	}

	private List<string> OneShotModuleIds
	{
		get
		{
			if (oneShot != null)
			{
				VTChallenge oneShotPickedScenario = OneShotPickedScenario;
				if (oneShotPickedScenario != null)
				{
					return OneShotScenarios.Complete(oneShot, oneShotPickedScenario, oneShotCustomModules ?? new List<string>(), (sharedFriends > 0) ? (sharedFriends + 1) : (1 + sharedExtraSeats.Count));
				}
			}
			List<string> list = (oneShotCustomModules ?? new List<string>()).ToList();
			foreach (string item in oneShot?.RequiredModuleIds ?? new List<string>())
			{
				if (!list.Contains(item, StringComparer.OrdinalIgnoreCase))
				{
					if (list.Count >= 7)
					{
						list.RemoveAt(list.Count - 1);
					}
					list.Add(item);
				}
			}
			return list;
		}
	}

	private List<PickerSheet.Group> OneShotModuleGroups
	{
		get
		{
			List<SimpleModule> source = (from m in (from m in availableModules
					where showNemesisSets || !m.IsNemesis
					where string.IsNullOrWhiteSpace(oneShotModuleSearch) || m.Name.Contains(oneShotModuleSearch, StringComparison.OrdinalIgnoreCase)
					select m).Where(IsModuleOfferable)
				where !Custom.HidesModule(m)
				orderby m.Name
				select m).ToList();
			List<string> recommended = OneShotPickedScenario?.ModuleIds ?? new List<string>();
			List<PickerSheet.Group> list = new List<PickerSheet.Group>();
			List<SimpleModule> list2 = source.Where((SimpleModule m) => recommended.Contains(m.Id)).ToList();
			if (list2.Count > 0)
			{
				list.Add(new PickerSheet.Group("Recommended", list2.Select((SimpleModule m) => new PickerSheet.Item(m.Id, m.Name)).ToList(), "for " + (OneShotPickedScenario.MainSchemeStage1 ?? OneShotPickedScenario.Name)));
			}
			List<SimpleModule> source2 = source.Where((SimpleModule m) => !recommended.Contains(m.Id)).ToList();
			List<SimpleModule> list3 = source2.Where((SimpleModule m) => !IsCustomModule(m)).ToList();
			List<SimpleModule> list4 = source2.Where(IsCustomModule).ToList();
			if (list3.Count > 0)
			{
				list.Add(new PickerSheet.Group("Any other set", list3.Select((SimpleModule m) => new PickerSheet.Item(m.Id, m.Name)).ToList()));
			}
			if (list4.Count > 0)
			{
				list.Add(new PickerSheet.Group("Custom sets", list4.Select(CustomSetItem).ToList(), "fan-made"));
			}
			return list;
		}
	}

	private bool CanSaveScenario
	{
		get
		{
			if (selectedVillain != null)
			{
				return !string.IsNullOrWhiteSpace(savedScenarioName);
			}
			return false;
		}
	}

	private bool AnyQuickStartBusy
	{
		get
		{
			if (!isStartingDaily && !isStartingWeekly && !isStartingRandom)
			{
				return isStartingOneShot;
			}
			return true;
		}
	}

	private string? SharedStartBlockedReason
	{
		get
		{
			if (!AnyQuickStartBusy)
			{
				if (!string.IsNullOrWhiteSpace(sharedDeckIdInput))
				{
					return sharedSeatsBlocking;
				}
				return "Choose your deck above first.";
			}
			return "A game is starting.";
		}
	}

	private bool SharedStartBlocked => SharedStartBlockedReason != null;

	private List<string> EnabledStandardOptions
	{
		get
		{
			List<string> list = new string[3] { "Standard I", "Standard II", "Standard III" }.Where((string d) => !randomizerConfig.DisabledDifficulties.Contains(d)).ToList();
			if (list == null || list.Count <= 0)
			{
				return new List<string> { "Standard I" };
			}
			return list;
		}
	}

	private List<string> EnabledExpertOptions => new string[2] { "Expert I", "Expert II" }.Where((string d) => !randomizerConfig.DisabledDifficulties.Contains(d)).ToList();

	private static HashSet<string> RandomExcludedVillains => OfficialCatalog.PlaytestVillainIds;

	private static HashSet<string> RandomExcludedModules => OfficialCatalog.PlaytestModuleIds;

	private List<string> ChallengeDifficultyModules
	{
		get
		{
			List<string> list = new List<string>();
			List<string> list2 = list;
			string text = dailyStandard;
			string item;
			if (text == "Standard II")
			{
				item = "Standard II";
			}
			else
			{
				item = ((!(text == "Standard III")) ? "Standard" : "Standard III");
			}
			list2.Add(item);
			List<string> list3 = list;
			if (!string.IsNullOrEmpty(dailyExpert))
			{
				list3.Add((dailyExpert == "Expert II") ? "Expert II" : "Expert");
			}
			return list3;
		}
	}

	private bool IsLeagueScenario => ModokLeagueS6Levels.IsScenario(selectedVillain);

	private bool IsSkrullScenario
	{
		get
		{
			if (selectedVillain != null)
			{
				return SkrullScenarioIds.Contains(selectedVillain);
			}
			return false;
		}
	}

	private bool UsesSkrullSets
	{
		get
		{
			if (!(selectedStandardDifficulty == "Standard Skrull"))
			{
				return selectedExpertDifficulty == "Expert Skrull";
			}
			return true;
		}
	}

	private bool IsDoctorDoom => string.Equals(CurrentVillain?.Id, "doctor-doom", StringComparison.OrdinalIgnoreCase);

	[Inject]
	private CustomContentFilter Custom { get; set; }

	[Inject]
	private MyNameplatesService Plates { get; set; }

	[Inject]
	private RecentDecksService Recents { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private LabsService Labs { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private DailyChallengeService DailyService { get; set; }

	[Inject]
	private DifficultyPreferenceService DifficultyPrefs { get; set; }

	[Inject]
	private ChallengeProgressService ProgressService { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "Play - Marvel Champions");
		}));
		__builder.CloseComponent();
		if (Ui.IsV2)
		{
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "page");
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "page__inner front");
			__builder.OpenElement(7, "header");
			__builder.AddAttribute(8, "class", "front__head");
			__builder.OpenElement(9, "div");
			__builder.AddMarkupContent(10, "<div class=\"page__eyebrow\">Marvel Champions · Offline Edition</div>\n        ");
			__builder.AddMarkupContent(11, "<h1 class=\"page__title\">Play</h1>\n        ");
			__builder.OpenComponent<LiveGames>(12);
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.AddMarkupContent(13, "\n      ");
			__builder.OpenElement(14, "nav");
			__builder.AddAttribute(15, "class", "front__records");
			__builder.AddAttribute(16, "aria-label", "Your records");
			__builder.AddMarkupContent(17, "<a href=\"/decks\">Deck builder</a>\n        ");
			__builder.AddMarkupContent(18, "<a href=\"/achievements\">Trophy case</a>\n        ");
			__builder.AddMarkupContent(19, "<a href=\"/history\">History</a>\n        ");
			__builder.AddMarkupContent(20, "<a href=\"/replays\">Replays</a>\n        ");
			__builder.AddMarkupContent(21, "<a href=\"/creators\">Creators</a>\n        ");
			__builder.AddMarkupContent(22, "<a href=\"/changelog\">What's new</a>\n        ");
			__builder.OpenElement(23, "a");
			__builder.AddAttribute(24, "href", "");
			__builder.AddAttribute(25, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				customizeOpen = !customizeOpen;
			}));
			__builder.AddEventPreventDefaultAttribute(26, "onclick", value: true);
			__builder.AddContent(27, "Customize");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (customizeOpen)
			{
				__builder.OpenElement(28, "section");
				__builder.AddAttribute(29, "class", "front__customize");
				__builder.AddAttribute(30, "aria-labelledby", "customize-title");
				__builder.AddMarkupContent(31, "<h2 id=\"customize-title\" class=\"t-label t-label--lg\">Show on this page</h2>\n        ");
				__builder.OpenElement(32, "div");
				__builder.AddAttribute(33, "class", "front__customize-list");
				(string, string)[] homeSections = HomeSections;
				for (int num = 0; num < homeSections.Length; num++)
				{
					(string, string) tuple = homeSections[num];
					string item = tuple.Item1;
					string item2 = tuple.Item2;
					string sectionId = item;
					__builder.OpenElement(34, "label");
					__builder.AddAttribute(35, "class", "t-small");
					__builder.OpenElement(36, "input");
					__builder.AddAttribute(37, "type", "checkbox");
					__builder.AddAttribute(38, "checked", HomeShown(sectionId));
					__builder.AddAttribute(39, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () => ToggleHomeSection(sectionId)));
					__builder.CloseElement();
					__builder.AddMarkupContent(40, "\n              ");
					__builder.AddContent(41, item2);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(42, "\n        ");
				__builder.OpenElement(43, "label");
				__builder.AddAttribute(44, "class", "t-small t-ink-3");
				__builder.OpenElement(45, "input");
				__builder.AddAttribute(46, "type", "checkbox");
				__builder.AddAttribute(47, "checked", listMyGames);
				__builder.AddAttribute(48, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)ToggleListMyGames));
				__builder.CloseElement();
				__builder.AddMarkupContent(49, "\n          List my games for others to watch\n        ");
				__builder.CloseElement();
				__builder.AddMarkupContent(50, "\n        ");
				__builder.OpenElement(51, "p");
				__builder.OpenComponent<Button>(52);
				__builder.AddComponentParameter(53, "Weight", "quiet");
				__builder.AddComponentParameter(54, "Size", "sm");
				__builder.AddComponentParameter(55, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					customizeOpen = false;
				})));
				__builder.AddAttribute(56, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(57, "Done");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenComponent<NoticeCard>(58);
			__builder.CloseComponent();
			__builder.AddMarkupContent(59, "\n    ");
			__builder.OpenComponent<FirstGameModal>(60);
			__builder.AddComponentParameter(61, "OnDecided", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool v) =>
			{
				firstGameShown = v;
			})));
			__builder.CloseComponent();
			__builder.AddMarkupContent(62, "\n    ");
			__builder.OpenComponent<ReleaseModal>(63);
			__builder.AddComponentParameter(64, "Suppressed", RuntimeHelpers.TypeCheck(firstGameShown != false));
			__builder.CloseComponent();
			__builder.AddMarkupContent(65, "\n    ");
			__builder.OpenComponent<ResolvedFeedbackBanner>(66);
			__builder.CloseComponent();
			__builder.AddMarkupContent(67, "\n    ");
			__builder.OpenComponent<WhatsNewCard>(68);
			__builder.CloseComponent();
			__builder.AddMarkupContent(69, "\n\n    ");
			__builder.OpenComponent<ResumeStrip>(70);
			__builder.AddComponentParameter(71, "Games", RuntimeHelpers.TypeCheck(resumableGames));
			__builder.AddComponentParameter(72, "OnResume", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)ResumeGame)));
			__builder.AddComponentParameter(73, "OnForget", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)DiscardResumable)));
			__builder.CloseComponent();
			if (openTables.Count > 0)
			{
				__builder.OpenElement(74, "section");
				__builder.AddAttribute(75, "class", "open-tables");
				__builder.AddAttribute(76, "aria-labelledby", "open-tables-title");
				__builder.OpenElement(77, "header");
				__builder.AddAttribute(78, "class", "open-tables__head");
				__builder.OpenElement(79, "h2");
				__builder.AddAttribute(80, "id", "open-tables-title");
				__builder.AddAttribute(81, "class", "open-tables__title");
				__builder.AddMarkupContent(82, "<span class=\"open-tables__live\" aria-hidden=\"true\"></span>\n            ");
				__builder.AddContent(83, (openTables.Count == 1) ? "A table is looking for players" : $"{openTables.Count} tables are looking for players");
				__builder.CloseElement();
				__builder.AddMarkupContent(84, "\n          ");
				__builder.AddMarkupContent(85, "<p class=\"open-tables__lead t-small t-ink-3\">\n            Online co-op, right now: take a seat, bring your own hero and deck, and play the scenario together.\n          </p>\n          ");
				__builder.OpenElement(86, "label");
				__builder.AddAttribute(87, "class", "open-tables__notify t-small t-ink-3");
				__builder.OpenElement(88, "input");
				__builder.AddAttribute(89, "type", "checkbox");
				__builder.AddAttribute(90, "checked", tableNotices);
				__builder.AddAttribute(91, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)ToggleTableNotices));
				__builder.CloseElement();
				__builder.AddMarkupContent(92, "\n            Show new tables on other pages\n          ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(93, "\n        ");
				__builder.OpenElement(94, "ul");
				__builder.AddAttribute(95, "class", "open-tables__list");
				foreach (OpenTableDto openTable in openTables)
				{
					OpenTableDto table = openTable;
					int num2 = Math.Max(0, table.MaxPlayers - table.Seated);
					string textContent = string.Join(" · ", from x in new string[1] { table.Difficulty }.Concat(table.Modules.Select((string m) => GameModeTokens.Describe(m) ?? m))
						where !string.IsNullOrWhiteSpace(x)
						select x);
					__builder.OpenElement(96, "li");
					__builder.AddAttribute(97, "class", "open-table");
					__builder.OpenElement(98, "div");
					__builder.AddAttribute(99, "class", "open-table__matchup");
					__builder.OpenElement(100, "span");
					__builder.AddAttribute(101, "class", "open-table__villain");
					__builder.AddContent(102, table.VillainName);
					__builder.CloseElement();
					if (table.Heroes.Count > 0)
					{
						__builder.AddMarkupContent(103, "<span class=\"open-table__with\">with</span>\n                  ");
						__builder.OpenElement(104, "span");
						__builder.AddAttribute(105, "class", "open-table__heroes");
						__builder.AddContent(106, string.Join(", ", table.Heroes));
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(107, "\n              ");
					__builder.OpenElement(108, "div");
					__builder.AddAttribute(109, "class", "open-table__host t-small t-ink-2");
					__builder.OpenElement(110, "span");
					__builder.AddContent(111, "Hosted by ");
					__builder.OpenElement(112, "b");
					__builder.AddContent(113, table.HostDisplayName);
					__builder.CloseElement();
					__builder.CloseElement();
					if (table.HostTitle != null)
					{
						__builder.OpenComponent<NameplateTitle>(114);
						__builder.AddComponentParameter(115, "Title", RuntimeHelpers.TypeCheck(table.HostTitle));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(116, "\n              ");
					__builder.OpenElement(117, "div");
					__builder.AddAttribute(118, "class", "open-table__meta t-small t-ink-3");
					__builder.AddContent(119, textContent);
					__builder.AddContent(120, " · ");
					__builder.AddContent(121, LfgWants.Label(table.Wants));
					__builder.AddContent(122, " · posted ");
					__builder.AddContent(123, Ago(table.PostedAt));
					__builder.CloseElement();
					__builder.AddMarkupContent(124, "\n              ");
					__builder.OpenElement(125, "div");
					__builder.AddAttribute(126, "class", "open-table__acts");
					__builder.OpenElement(127, "span");
					__builder.AddAttribute(128, "class", "open-table__seats t-small t-ink-3");
					__builder.AddContent(129, num2);
					__builder.AddContent(130, " ");
					__builder.AddContent(131, (num2 == 1) ? "seat" : "seats");
					__builder.AddContent(132, " open");
					__builder.CloseElement();
					__builder.AddMarkupContent(133, "\n                ");
					__builder.OpenComponent<Button>(134);
					__builder.AddComponentParameter(135, "Weight", "primary");
					__builder.AddComponentParameter(136, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						JoinTable(table.Id);
					})));
					__builder.AddAttribute(137, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(138, "Join table");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (publicGames.Count > 0 && HomeShown("watch-live"))
			{
				__builder.OpenElement(139, "section");
				__builder.AddAttribute(140, "class", "open-tables watch-live");
				__builder.AddAttribute(141, "aria-labelledby", "watch-live-title");
				__builder.OpenElement(142, "header");
				__builder.AddAttribute(143, "class", "open-tables__head");
				__builder.OpenElement(144, "h2");
				__builder.AddAttribute(145, "id", "watch-live-title");
				__builder.AddAttribute(146, "class", "open-tables__title");
				if (publicGames.Count > 0)
				{
					__builder.AddMarkupContent(147, "<span class=\"open-tables__live\" aria-hidden=\"true\"></span>");
				}
				__builder.AddContent(148, publicGames.Count switch
				{
					0 => "Watch live",
					1 => "Watch live: 1 game",
					_ => $"Watch live: {publicGames.Count} games",
				});
				__builder.CloseElement();
				__builder.AddMarkupContent(149, "\n        ");
				__builder.AddMarkupContent(150, "<p class=\"open-tables__lead t-small t-ink-3\">\n          Games players have opened to viewers. Watch the whole table, hands included.\n          List your own under Customize.\n        </p>");
				__builder.CloseElement();
				if (publicGames.Count > 0)
				{
					__builder.OpenElement(151, "ul");
					__builder.AddAttribute(152, "class", "open-tables__list");
					foreach (PublicGameDto publicGame in publicGames)
					{
						PublicGameDto game = publicGame;
						__builder.OpenElement(153, "li");
						__builder.AddAttribute(154, "class", "open-table");
						__builder.OpenElement(155, "div");
						__builder.AddAttribute(156, "class", "open-table__matchup");
						__builder.OpenElement(157, "span");
						__builder.AddAttribute(158, "class", "open-table__villain");
						__builder.AddContent(159, string.IsNullOrEmpty(game.VillainName) ? "Setting up" : game.VillainName);
						__builder.CloseElement();
						if (game.Heroes.Count > 0)
						{
							__builder.AddMarkupContent(160, "<span class=\"open-table__with\">vs</span>\n                  ");
							__builder.OpenElement(161, "span");
							__builder.AddAttribute(162, "class", "open-table__heroes");
							__builder.AddContent(163, string.Join(", ", game.Heroes));
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.AddMarkupContent(164, "\n              ");
						__builder.OpenElement(165, "div");
						__builder.AddAttribute(166, "class", "open-table__meta t-small t-ink-3");
						if (game.Players.Count > 0)
						{
							__builder.OpenElement(167, "span");
							__builder.AddAttribute(168, "class", "t-ink-2");
							__builder.AddContent(169, string.Join(", ", game.Players));
							__builder.CloseElement();
							__builder.AddContent(170, " · ");
						}
						__builder.AddContent(171, game.Difficulty);
						__builder.AddContent(172, " · ");
						__builder.AddContent(173, game.Mode);
						__builder.AddContent(174, " · turn ");
						__builder.AddContent(175, game.Turn);
						__builder.AddContent(176, " · active ");
						__builder.AddContent(177, Ago(game.LastActivityAt));
						__builder.CloseElement();
						__builder.AddMarkupContent(178, "\n              ");
						__builder.OpenElement(179, "div");
						__builder.AddAttribute(180, "class", "open-table__acts");
						__builder.OpenElement(181, "span");
						__builder.AddAttribute(182, "class", "open-table__seats t-small t-ink-3");
						__builder.AddContent(183, game.Watchers);
						__builder.AddContent(184, " watching");
						__builder.CloseElement();
						__builder.AddMarkupContent(185, "\n                ");
						__builder.OpenComponent<Button>(186);
						__builder.AddComponentParameter(187, "Weight", "primary");
						__builder.AddComponentParameter(188, "Icon", "eye");
						__builder.AddComponentParameter(189, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							WatchGame(game.GameId);
						})));
						__builder.AddAttribute(190, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(191, "Watch");
						}));
						__builder.CloseComponent();
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.OpenComponent<Journeys>(192);
			__builder.AddComponentParameter(193, "CycleStats", RuntimeHelpers.TypeCheck(cycleStats));
			__builder.AddComponentParameter(194, "ShowEndeavor", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(195, "ShowLeagues", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(196, "ShowCampaigns", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(197, "Hidden", RuntimeHelpers.TypeCheck(hiddenHome));
			__builder.CloseComponent();
			__builder.AddMarkupContent(198, "\n\n    ");
			__builder.AddMarkupContent(199, "<header class=\"front__sechead\"><h2 class=\"front__sectitle\">Play something new</h2>\n      <p class=\"t-small t-ink-3\">One game, start to finish</p></header>\n\n    ");
			__builder.OpenElement(200, "section");
			__builder.AddAttribute(201, "class", "newdeck");
			__builder.AddAttribute(202, "aria-label", "Your deck for these games");
			__builder.AddMarkupContent(203, "<div class=\"t-label newdeck__label\">Your deck</div>\n      ");
			__builder.OpenComponent<StartLine>(204);
			__builder.AddComponentParameter(205, "InputId", "shared-deck");
			__builder.AddComponentParameter(206, "Deck", RuntimeHelpers.TypeCheck(sharedDeckIdInput));
			__builder.AddComponentParameter(207, "DeckChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
			{
				sharedDeckIdInput = v;
			})));
			__builder.AddComponentParameter(208, "DeckSlots", RuntimeHelpers.TypeCheck(sharedDeckSlots));
			__builder.AddComponentParameter(209, "DeckSlotsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (Dictionary<string, int> v) =>
			{
				sharedDeckSlots = v;
			})));
			__builder.AddComponentParameter(210, "ExtraSeats", RuntimeHelpers.TypeCheck(sharedExtraSeats));
			__builder.AddComponentParameter(211, "ExtraSeatsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (List<SeatSetup> v) =>
			{
				sharedExtraSeats = v;
			})));
			__builder.AddComponentParameter(212, "Friends", RuntimeHelpers.TypeCheck(sharedFriends));
			__builder.AddComponentParameter(213, "FriendsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (int v) =>
			{
				sharedFriends = v;
			})));
			__builder.AddComponentParameter(214, "Standard", RuntimeHelpers.TypeCheck(sharedStandard));
			__builder.AddComponentParameter(215, "StandardChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
			{
				sharedStandard = v;
			})));
			__builder.AddComponentParameter(216, "Expert", RuntimeHelpers.TypeCheck(sharedExpert));
			__builder.AddComponentParameter(217, "ExpertChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
			{
				sharedExpert = v;
			})));
			__builder.AddComponentParameter(218, "StandardOptions", RuntimeHelpers.TypeCheck(EnabledStandardOptions));
			__builder.AddComponentParameter(219, "ExpertOptions", RuntimeHelpers.TypeCheck(EnabledExpertOptions));
			__builder.AddComponentParameter(220, "OnDifficultyChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)PersistSharedDifficulty)));
			__builder.AddComponentParameter(221, "BlockingChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string why) =>
			{
				sharedSeatsBlocking = why;
			})));
			__builder.AddComponentParameter(222, "Busy", RuntimeHelpers.TypeCheck(AnyQuickStartBusy));
			__builder.CloseComponent();
			__builder.CloseElement();
			if (HomeShown("rotating"))
			{
				__builder.OpenElement(223, "div");
				__builder.AddAttribute(224, "class", "front__rotating");
				__builder.OpenComponent<RotatingCard>(225);
				__builder.AddComponentParameter(226, "Period", "Today");
				__builder.AddComponentParameter(227, "StepNoun", "day");
				__builder.AddComponentParameter(228, "WhenLabel", RuntimeHelpers.TypeCheck(activeDailyDate.ToDateTime(TimeOnly.MinValue).ToString("dddd, MMM d")));
				__builder.AddComponentParameter(229, "Challenge", RuntimeHelpers.TypeCheck(todaysChallenge));
				__builder.AddComponentParameter(230, "Done", RuntimeHelpers.TypeCheck(dailyCompletedToday));
				__builder.AddComponentParameter(231, "Replaying", RuntimeHelpers.TypeCheck(dailyReplayMode));
				__builder.AddComponentParameter(232, "Busy", RuntimeHelpers.TypeCheck(isStartingDaily));
				__builder.AddComponentParameter(233, "Copied", RuntimeHelpers.TypeCheck(justCopied));
				__builder.AddComponentParameter(234, "Error", RuntimeHelpers.TypeCheck(dailyError));
				__builder.AddComponentParameter(235, "CanStep", RuntimeHelpers.TypeCheck(isAdmin));
				__builder.AddComponentParameter(236, "IsCurrent", RuntimeHelpers.TypeCheck(activeDailyDate == SiteToday()));
				__builder.AddComponentParameter(237, "OnStep", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<int, Task>)ShiftDailyDateAsync)));
				__builder.AddComponentParameter(238, "StartBlocked", RuntimeHelpers.TypeCheck(SharedStartBlocked));
				__builder.AddComponentParameter(239, "StartBlockedReason", RuntimeHelpers.TypeCheck(SharedStartBlockedReason));
				__builder.AddComponentParameter(240, "OnStart", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LaunchDailyShared)));
				__builder.AddComponentParameter(241, "OnReplay", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					dailyReplayMode = true;
				})));
				__builder.AddComponentParameter(242, "OnShare", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ShareDailyChallenge)));
				__builder.AddComponentParameter(243, "DifficultyModules", RuntimeHelpers.TypeCheck(ChallengeDifficultyModules));
				__builder.AddComponentParameter(244, "Expert", RuntimeHelpers.TypeCheck(!string.IsNullOrEmpty(dailyExpert)));
				__builder.AddComponentParameter(245, "Art", RuntimeHelpers.TypeCheck(VillainArt.For(todaysChallenge?.VillainId)));
				__builder.AddComponentParameter(246, "Accent", "#C9A227");
				__builder.CloseComponent();
				__builder.AddMarkupContent(247, "\n\n      ");
				__builder.OpenComponent<RotatingCard>(248);
				__builder.AddComponentParameter(249, "Period", "This week");
				__builder.AddComponentParameter(250, "StepNoun", "week");
				__builder.AddComponentParameter(251, "WhenLabel", RuntimeHelpers.TypeCheck(WeekLabel));
				__builder.AddComponentParameter(252, "Challenge", RuntimeHelpers.TypeCheck(weeklyChallenge));
				__builder.AddComponentParameter(253, "Done", RuntimeHelpers.TypeCheck(weeklyCompletedThisWeek));
				__builder.AddComponentParameter(254, "Replaying", RuntimeHelpers.TypeCheck(weeklyReplayMode));
				__builder.AddComponentParameter(255, "Busy", RuntimeHelpers.TypeCheck(isStartingWeekly));
				__builder.AddComponentParameter(256, "Copied", RuntimeHelpers.TypeCheck(justCopiedWeekly));
				__builder.AddComponentParameter(257, "Error", RuntimeHelpers.TypeCheck(weeklyError));
				__builder.AddComponentParameter(258, "CanStep", RuntimeHelpers.TypeCheck(isAdmin));
				__builder.AddComponentParameter(259, "IsCurrent", RuntimeHelpers.TypeCheck(activeWeeklyStart == DailyChallengeService.WeekStartFor(SiteToday())));
				__builder.AddComponentParameter(260, "OnStep", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<int, Task>)ShiftWeeklyStartAsync)));
				__builder.AddComponentParameter(261, "StartBlocked", RuntimeHelpers.TypeCheck(SharedStartBlocked));
				__builder.AddComponentParameter(262, "StartBlockedReason", RuntimeHelpers.TypeCheck(SharedStartBlockedReason));
				__builder.AddComponentParameter(263, "OnStart", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LaunchWeeklyShared)));
				__builder.AddComponentParameter(264, "OnReplay", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					weeklyReplayMode = true;
				})));
				__builder.AddComponentParameter(265, "OnShare", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ShareWeeklyChallenge)));
				__builder.AddComponentParameter(266, "DifficultyModules", RuntimeHelpers.TypeCheck(ChallengeDifficultyModules));
				__builder.AddComponentParameter(267, "Expert", RuntimeHelpers.TypeCheck(!string.IsNullOrEmpty(dailyExpert)));
				__builder.AddComponentParameter(268, "Art", RuntimeHelpers.TypeCheck(VillainArt.For(weeklyChallenge?.VillainId)));
				__builder.AddComponentParameter(269, "Accent", "#5FB37E");
				__builder.CloseComponent();
				__builder.AddMarkupContent(270, "\n\n      ");
				__builder.OpenComponent<RandomScenario>(271);
				__builder.AddComponentParameter(272, "Villain", RuntimeHelpers.TypeCheck(rolledVillain));
				__builder.AddComponentParameter(273, "Modules", RuntimeHelpers.TypeCheck(rolledModuleNames));
				__builder.AddComponentParameter(274, "Stage1", RuntimeHelpers.TypeCheck(rolledStage1));
				__builder.AddComponentParameter(275, "Stage2", RuntimeHelpers.TypeCheck(rolledStage2));
				__builder.AddComponentParameter(276, "Busy", RuntimeHelpers.TypeCheck(isStartingRandom));
				__builder.AddComponentParameter(277, "Error", RuntimeHelpers.TypeCheck(randomError));
				__builder.AddComponentParameter(278, "StartBlocked", RuntimeHelpers.TypeCheck(SharedStartBlocked));
				__builder.AddComponentParameter(279, "StartBlockedReason", RuntimeHelpers.TypeCheck(SharedStartBlockedReason));
				__builder.AddComponentParameter(280, "OnRoll", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)RollScenario)));
				__builder.AddComponentParameter(281, "OnStart", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LaunchRandomShared)));
				__builder.AddComponentParameter(282, "Art", RuntimeHelpers.TypeCheck(VillainArt.For(rolledVillain?.Id)));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			if (oneShot != null && HomeShown("one-shot"))
			{
				__builder.OpenElement(283, "div");
				__builder.AddAttribute(284, "class", "front__rotating");
				__builder.AddAttribute(285, "id", "oneshot-card");
				__builder.OpenComponent<OneShotCard>(286);
				__builder.AddComponentParameter(287, "OneShot", RuntimeHelpers.TypeCheck(oneShot));
				__builder.AddComponentParameter(288, "Scenarios", RuntimeHelpers.TypeCheck(oneShotScenarios));
				__builder.AddComponentParameter(289, "ModuleIds", RuntimeHelpers.TypeCheck(OneShotModuleIds));
				__builder.AddComponentParameter(290, "ModuleNames", RuntimeHelpers.TypeCheck(OneShotModuleIds.Select(ModuleName).ToList()));
				__builder.AddComponentParameter(291, "ModulesCustom", RuntimeHelpers.TypeCheck(oneShotCustomModules != null));
				__builder.AddComponentParameter(292, "OnEditModules", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)OpenOneShotModules)));
				__builder.AddComponentParameter(293, "OnResetModules", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					oneShotCustomModules = null;
				})));
				__builder.AddComponentParameter(294, "Done", RuntimeHelpers.TypeCheck(oneShotDone));
				__builder.AddComponentParameter(295, "Busy", RuntimeHelpers.TypeCheck(isStartingOneShot));
				__builder.AddComponentParameter(296, "Error", RuntimeHelpers.TypeCheck(oneShotError));
				__builder.AddComponentParameter(297, "StartBlocked", RuntimeHelpers.TypeCheck(SharedStartBlocked));
				__builder.AddComponentParameter(298, "StartBlockedReason", RuntimeHelpers.TypeCheck(SharedStartBlockedReason));
				__builder.AddComponentParameter(299, "NeedsDeck", RuntimeHelpers.TypeCheck(!AnyQuickStartBusy && string.IsNullOrWhiteSpace(sharedDeckIdInput)));
				__builder.AddComponentParameter(300, "OnChooseDeck", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => JS.InvokeVoidAsync("scrollToAndFocus", "shared-deck").AsTask())));
				__builder.AddComponentParameter(301, "OnStart", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LaunchOneShot)));
				__builder.AddComponentParameter(302, "OnShare", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ShareOneShot)));
				__builder.AddComponentParameter(303, "Copied", RuntimeHelpers.TypeCheck(justCopiedOneShot));
				int num = SiteToday().DayNumber - oneShot.PostedOn.DayNumber;
				__builder.AddComponentParameter(304, "IsNew", RuntimeHelpers.TypeCheck(num >= 0 && num < 7));
				__builder.AddComponentParameter(305, "DifficultyModules", RuntimeHelpers.TypeCheck(ChallengeDifficultyModules));
				__builder.AddComponentParameter(306, "Expert", RuntimeHelpers.TypeCheck(!string.IsNullOrEmpty(dailyExpert)));
				__builder.AddComponentParameter(307, "Art", RuntimeHelpers.TypeCheck(VillainArt.For(oneShot.AnyScenario ? oneShot.ArtVillainId : oneShotScenarios.FirstOrDefault()?.VillainId)));
				__builder.AddComponentParameter(308, "ScenarioId", RuntimeHelpers.TypeCheck(oneShotScenarioId));
				__builder.AddComponentParameter(309, "ScenarioIdChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, RuntimeHelpers.CreateInferredEventCallback(this, (string __value) =>
				{
					oneShotScenarioId = __value;
				}, oneShotScenarioId))));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.OpenComponent<PickerSheet>(310);
				__builder.AddComponentParameter(311, "Open", RuntimeHelpers.TypeCheck(showOneShotModules));
				__builder.AddComponentParameter(312, "Title", "Modular sets");
				__builder.AddComponentParameter(313, "SearchHint", "Set name");
				__builder.AddComponentParameter(314, "Search", RuntimeHelpers.TypeCheck(oneShotModuleSearch));
				__builder.AddComponentParameter(315, "SearchChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
				{
					oneShotModuleSearch = v;
				})));
				__builder.AddComponentParameter(316, "ToggleLabel", "Show nemesis sets");
				__builder.AddComponentParameter(317, "Toggle", RuntimeHelpers.TypeCheck(showNemesisSets));
				__builder.AddComponentParameter(318, "ToggleChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool v) =>
				{
					showNemesisSets = v;
				})));
				__builder.AddComponentParameter(319, "Counter", RuntimeHelpers.TypeCheck($"{OneShotModuleIds.Count} of 7 chosen"));
				__builder.AddComponentParameter(320, "Groups", RuntimeHelpers.TypeCheck(OneShotModuleGroups));
				__builder.AddComponentParameter(321, "Selected", RuntimeHelpers.TypeCheck((IReadOnlyCollection<string>)OneShotModuleIds));
				__builder.AddComponentParameter(322, "OnPick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)ToggleOneShotModule)));
				__builder.AddComponentParameter(323, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					showOneShotModules = false;
				})));
				__builder.CloseComponent();
			}
			if (HomeShown("join-code"))
			{
				__builder.OpenElement(324, "form");
				__builder.AddAttribute(325, "class", "front__code");
				__builder.AddAttribute(326, "onsubmit", EventCallback.Factory.Create<EventArgs>((object)this, (Func<Task>)JoinByCode));
				__builder.OpenElement(327, "label");
				__builder.AddAttribute(328, "class", "field front__code-field");
				__builder.AddMarkupContent(329, "<span class=\"t-label\">Have a table or campaign code?</span>\n        ");
				__builder.OpenElement(330, "input");
				__builder.AddAttribute(331, "class", "field__input");
				__builder.AddAttribute(332, "type", "text");
				__builder.AddAttribute(333, "placeholder", "e.g. 3566W4");
				__builder.AddAttribute(334, "maxlength", "8");
				__builder.AddAttribute(335, "autocapitalize", "characters");
				__builder.AddAttribute(336, "autocomplete", "off");
				__builder.AddAttribute(337, "spellcheck", "false");
				__builder.AddAttribute(338, "value", tableCode);
				__builder.AddAttribute(339, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					tableCode = e.Value?.ToString() ?? string.Empty;
				}));
				__builder.AddAttribute(340, "disabled", joiningByCode);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(341, "\n      ");
				__builder.OpenComponent<Button>(342);
				__builder.AddComponentParameter(343, "Size", "sm");
				__builder.AddComponentParameter(344, "Type", "submit");
				__builder.AddComponentParameter(345, "Disabled", RuntimeHelpers.TypeCheck(joiningByCode || tableCode.Trim().Length < 4));
				__builder.AddAttribute(346, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(347, joiningByCode ? "Finding…" : "Join");
				}));
				__builder.CloseComponent();
				if (!string.IsNullOrEmpty(tableCodeError))
				{
					__builder.OpenElement(348, "span");
					__builder.AddAttribute(349, "class", "t-small t-danger");
					__builder.AddContent(350, tableCodeError);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.OpenElement(351, "section");
			__builder.AddAttribute(352, "class", "build");
			__builder.OpenElement(353, "header");
			__builder.AddAttribute(354, "class", "build__head");
			__builder.AddMarkupContent(355, "<div><div class=\"page__eyebrow\">Build your own</div>\n            <h2 class=\"build__title\">Custom scenario</h2>\n            <p class=\"t-small t-ink-2\">Any villain, any modular sets, any difficulty — solo, multi-handed, or online with friends.</p></div>");
			if (!showCustomSetup)
			{
				__builder.OpenComponent<Button>(356);
				__builder.AddComponentParameter(357, "Weight", "primary");
				__builder.AddComponentParameter(358, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					showCustomSetup = true;
				})));
				__builder.AddAttribute(359, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(360, "Build one");
				}));
				__builder.CloseComponent();
			}
			else
			{
				__builder.OpenComponent<Button>(361);
				__builder.AddComponentParameter(362, "Weight", "quiet");
				__builder.AddComponentParameter(363, "Icon", "close");
				__builder.AddComponentParameter(364, "Title", "Close the builder");
				__builder.AddComponentParameter(365, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					showCustomSetup = false;
				})));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			if (showCustomSetup)
			{
				__builder.OpenElement(366, "div");
				__builder.AddAttribute(367, "class", "build__body");
				__builder.OpenElement(368, "div");
				__builder.AddAttribute(369, "class", "build__row");
				__builder.AddMarkupContent(370, "<div class=\"t-label build__label\">Your deck</div>\n              ");
				__builder.OpenElement(371, "div");
				__builder.AddAttribute(372, "class", "build__field");
				DeckValidationResponse? deckValidationResponse = deckValidation;
				if (deckValidationResponse != null && deckValidationResponse.IsValid)
				{
					__builder.OpenElement(373, "div");
					__builder.AddAttribute(374, "class", "build__ok");
					__builder.OpenElement(375, "span");
					__builder.AddAttribute(376, "class", "build__deckname");
					__builder.AddContent(377, deckValidation.HeroName);
					__builder.CloseElement();
					__builder.AddMarkupContent(378, "\n                    ");
					__builder.OpenElement(379, "span");
					__builder.AddAttribute(380, "class", "t-small t-ink-3");
					__builder.AddContent(381, deckValidation.DeckName);
					__builder.AddContent(382, " ");
					__builder.AddContent(383, string.IsNullOrEmpty(deckValidation.Aspect) ? "" : ("· " + deckValidation.Aspect));
					__builder.CloseElement();
					__builder.AddMarkupContent(384, "\n                    ");
					__builder.OpenComponent<Button>(385);
					__builder.AddComponentParameter(386, "Size", "sm");
					__builder.AddComponentParameter(387, "Weight", "quiet");
					__builder.AddComponentParameter(388, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)ClearMainDeck)));
					__builder.AddAttribute(389, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(390, "Change");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
					__builder.AddMarkupContent(391, "\n                  ");
					__builder.OpenComponent<NameplateHint>(392);
					__builder.AddComponentParameter(393, "Subject", RuntimeHelpers.TypeCheck(Plates.Hero(deckValidation.HeroName)));
					__builder.AddComponentParameter(394, "Expert", RuntimeHelpers.TypeCheck(selectedExpertDifficulty != null));
					__builder.CloseComponent();
					if (deckValidation.Warnings.Count > 0)
					{
						__builder.OpenElement(395, "p");
						__builder.AddAttribute(396, "class", "t-small t-ink-2");
						__builder.AddContent(397, "Deck-building note: ");
						__builder.AddContent(398, string.Join(" ", deckValidation.Warnings));
						__builder.CloseElement();
					}
					if (customMode != CustomMode.MultiHanded)
					{
						__builder.OpenComponent<DraftSwap>(399);
						__builder.AddComponentParameter(400, "Deck", RuntimeHelpers.TypeCheck(selectedMarvelCdbDeckId?.ToString()));
						__builder.AddComponentParameter(401, "Slots", RuntimeHelpers.TypeCheck(customDeckSlots));
						__builder.AddComponentParameter(402, "SlotsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (Dictionary<string, int> v) =>
						{
							customDeckSlots = v;
						})));
						__builder.AddComponentParameter(403, "Disabled", RuntimeHelpers.TypeCheck(isStartingGame));
						__builder.CloseComponent();
					}
				}
				else
				{
					__builder.OpenElement(404, "div");
					__builder.AddAttribute(405, "class", "build__deckentry");
					__builder.OpenElement(406, "input");
					__builder.AddAttribute(407, "class", "field__input");
					__builder.AddAttribute(408, "type", "text");
					__builder.AddAttribute(409, "placeholder", "Deck ID or marvelcdb.com link");
					__builder.AddAttribute(410, "value", marvelCdbDeckId);
					__builder.AddAttribute(411, "oninput", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)MainDeckTyped));
					__builder.CloseElement();
					__builder.AddMarkupContent(412, "\n                    ");
					__builder.OpenComponent<BuiltDeckPicker>(413);
					__builder.AddComponentParameter(414, "Disabled", RuntimeHelpers.TypeCheck(isValidating));
					__builder.AddComponentParameter(415, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)MainPreconPicked)));
					__builder.CloseComponent();
					__builder.AddMarkupContent(416, "\n                    ");
					__builder.OpenComponent<PreconPicker>(417);
					__builder.AddComponentParameter(418, "Disabled", RuntimeHelpers.TypeCheck(isValidating));
					__builder.AddComponentParameter(419, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)MainPreconPicked)));
					__builder.CloseComponent();
					if (isValidating)
					{
						__builder.AddMarkupContent(420, "<span class=\"t-tiny t-ink-3\">Checking…</span>");
					}
					__builder.CloseElement();
					if (Recents.Decks.Count > 0)
					{
						__builder.OpenElement(421, "div");
						__builder.AddAttribute(422, "class", "build__recent");
						__builder.AddMarkupContent(423, "<span class=\"t-tiny t-ink-3\">Recent</span>");
						foreach (RecentDecksService.RecentDeck deck in Recents.Decks)
						{
							RecentDecksService.RecentDeck rd = deck;
							__builder.OpenComponent<Button>(424);
							__builder.AddComponentParameter(425, "Size", "sm");
							__builder.AddComponentParameter(426, "Weight", "quiet");
							__builder.AddComponentParameter(427, "Disabled", RuntimeHelpers.TypeCheck(isValidating));
							__builder.AddComponentParameter(428, "Title", RuntimeHelpers.TypeCheck(rd.Name));
							__builder.AddComponentParameter(429, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => UseRecentDeck(rd))));
							__builder.AddAttribute(430, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
							{
								renderTreeBuilder.AddContent(431, rd.Label);
							}));
							__builder.CloseComponent();
						}
						__builder.CloseElement();
					}
					DeckValidationResponse deckValidationResponse2 = deckValidation;
					if (deckValidationResponse2 != null && !deckValidationResponse2.IsValid)
					{
						__builder.OpenElement(432, "p");
						__builder.AddAttribute(433, "class", "t-small t-danger");
						__builder.AddContent(434, deckValidation.Error ?? string.Join(" ", deckValidation.Errors));
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(435, "\n\n            ");
				__builder.OpenElement(436, "div");
				__builder.AddAttribute(437, "class", "build__row");
				__builder.AddMarkupContent(438, "<div class=\"t-label build__label\">How you'll play</div>\n              ");
				__builder.OpenElement(439, "div");
				__builder.AddAttribute(440, "class", "build__field");
				__builder.OpenElement(441, "div");
				__builder.AddAttribute(442, "class", "playmode__opts");
				__builder.OpenElement(443, "label");
				__builder.AddAttribute(444, "class", "playmode__opt");
				__builder.OpenElement(445, "input");
				__builder.AddAttribute(446, "type", "radio");
				__builder.AddAttribute(447, "name", "custom-playmode");
				__builder.AddAttribute(448, "checked", customMode == CustomMode.Solo);
				__builder.AddAttribute(449, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () =>
				{
					SetCustomMode(CustomMode.Solo);
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(450, "\n                    ");
				__builder.AddMarkupContent(451, "<span>Solo</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(452, "\n                  ");
				__builder.OpenElement(453, "label");
				__builder.AddAttribute(454, "class", "playmode__opt");
				__builder.OpenElement(455, "input");
				__builder.AddAttribute(456, "type", "radio");
				__builder.AddAttribute(457, "name", "custom-playmode");
				__builder.AddAttribute(458, "checked", customMode == CustomMode.MultiHanded);
				__builder.AddAttribute(459, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () =>
				{
					SetCustomMode(CustomMode.MultiHanded);
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(460, "\n                    ");
				__builder.AddMarkupContent(461, "<span>Multi-handed</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(462, "\n                  ");
				__builder.OpenElement(463, "label");
				__builder.AddAttribute(464, "class", "playmode__opt");
				__builder.OpenElement(465, "input");
				__builder.AddAttribute(466, "type", "radio");
				__builder.AddAttribute(467, "name", "custom-playmode");
				__builder.AddAttribute(468, "checked", customMode == CustomMode.Online);
				__builder.AddAttribute(469, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () =>
				{
					SetCustomMode(CustomMode.Online);
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(470, "\n                    ");
				__builder.AddMarkupContent(471, "<span>Online</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(472, "\n                ");
				__builder.OpenElement(473, "span");
				__builder.AddAttribute(474, "class", "t-tiny t-ink-3");
				__builder.AddContent(475, CustomModeHint);
				__builder.CloseElement();
				if (customMode != CustomMode.Solo)
				{
					__builder.OpenElement(476, "div");
					__builder.AddAttribute(477, "class", "build__seats");
					__builder.AddMarkupContent(478, "<span class=\"t-small t-ink-3\">Heroes</span>");
					for (int num3 = 2; num3 <= 4; num3++)
					{
						int count = num3;
						__builder.OpenComponent<Button>(479);
						__builder.AddComponentParameter(480, "Size", "sm");
						__builder.AddComponentParameter(481, "Weight", RuntimeHelpers.TypeCheck((PlayerCount == count) ? "primary" : "normal"));
						__builder.AddComponentParameter(482, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							SetPlayerCount(count);
						})));
						__builder.AddAttribute(483, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(484, count);
						}));
						__builder.CloseComponent();
					}
					__builder.AddMarkupContent(485, "<span class=\"t-tiny t-ink-3\">Villain health, threat and encounter cards scale with the number of heroes.</span>");
					__builder.CloseElement();
				}
				foreach (ExtraSeat extraSeat in extraSeats)
				{
					ExtraSeat s = extraSeat;
					__builder.OpenElement(486, "div");
					__builder.AddAttribute(487, "class", "build__seat");
					__builder.OpenElement(488, "span");
					__builder.AddAttribute(489, "class", "t-label");
					__builder.AddContent(490, "Hero ");
					__builder.AddContent(491, extraSeats.IndexOf(s) + 2);
					__builder.CloseElement();
					if (s.IsReady)
					{
						__builder.OpenElement(492, "div");
						__builder.AddAttribute(493, "class", "build__ok");
						__builder.OpenElement(494, "span");
						__builder.AddAttribute(495, "class", "build__deckname");
						__builder.AddContent(496, s.Validation.HeroName);
						__builder.CloseElement();
						__builder.AddMarkupContent(497, "\n                        ");
						__builder.OpenElement(498, "span");
						__builder.AddAttribute(499, "class", "t-small t-ink-3");
						__builder.AddContent(500, s.Validation.DeckName);
						__builder.CloseElement();
						__builder.AddMarkupContent(501, "\n                        ");
						__builder.OpenComponent<Button>(502);
						__builder.AddComponentParameter(503, "Size", "sm");
						__builder.AddComponentParameter(504, "Weight", "quiet");
						__builder.AddComponentParameter(505, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							ClearExtraSeatDeck(s);
						})));
						__builder.AddAttribute(506, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(507, "Change");
						}));
						__builder.CloseComponent();
						__builder.CloseElement();
						if (s.Validation.Warnings.Count > 0)
						{
							__builder.OpenElement(508, "p");
							__builder.AddAttribute(509, "class", "t-small t-ink-2");
							__builder.AddContent(510, "Deck-building note: ");
							__builder.AddContent(511, string.Join(" ", s.Validation.Warnings));
							__builder.CloseElement();
						}
					}
					else
					{
						__builder.OpenElement(512, "div");
						__builder.AddAttribute(513, "class", "build__deckentry");
						__builder.OpenElement(514, "input");
						__builder.AddAttribute(515, "class", "field__input");
						__builder.AddAttribute(516, "type", "text");
						__builder.AddAttribute(517, "placeholder", "Deck ID or marvelcdb.com link");
						__builder.AddAttribute(518, "value", s.Input);
						__builder.AddAttribute(519, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) => ExtraSeatTyped(s, e)));
						__builder.CloseElement();
						__builder.AddMarkupContent(520, "\n                        ");
						__builder.OpenComponent<BuiltDeckPicker>(521);
						__builder.AddComponentParameter(522, "Size", "sm");
						__builder.AddComponentParameter(523, "Disabled", RuntimeHelpers.TypeCheck(s.IsValidating));
						__builder.AddComponentParameter(524, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string id) => SeatDeckPicked(s, id))));
						__builder.CloseComponent();
						__builder.AddMarkupContent(525, "\n                        ");
						__builder.OpenComponent<PreconPicker>(526);
						__builder.AddComponentParameter(527, "Size", "sm");
						__builder.AddComponentParameter(528, "Disabled", RuntimeHelpers.TypeCheck(s.IsValidating));
						__builder.AddComponentParameter(529, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string id) => SeatDeckPicked(s, id))));
						__builder.CloseComponent();
						if (s.IsValidating)
						{
							__builder.AddMarkupContent(530, "<span class=\"t-tiny t-ink-3\">Checking…</span>");
						}
						__builder.CloseElement();
						if (Recents.Decks.Count > 0)
						{
							__builder.OpenElement(531, "div");
							__builder.AddAttribute(532, "class", "build__recent");
							__builder.AddMarkupContent(533, "<span class=\"t-tiny t-ink-3\">Recent</span>");
							foreach (RecentDecksService.RecentDeck deck2 in Recents.Decks)
							{
								RecentDecksService.RecentDeck rd2 = deck2;
								__builder.OpenComponent<Button>(534);
								__builder.AddComponentParameter(535, "Size", "sm");
								__builder.AddComponentParameter(536, "Weight", "quiet");
								__builder.AddComponentParameter(537, "Disabled", RuntimeHelpers.TypeCheck(s.IsValidating));
								__builder.AddComponentParameter(538, "Title", RuntimeHelpers.TypeCheck(rd2.Name));
								__builder.AddComponentParameter(539, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => UseRecentDeckForSeat(s, rd2))));
								__builder.AddAttribute(540, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
								{
									renderTreeBuilder.AddContent(541, rd2.Label);
								}));
								__builder.CloseComponent();
							}
							__builder.CloseElement();
						}
						DeckValidationResponse deckValidationResponse2 = s.Validation;
						if (deckValidationResponse2 != null && !deckValidationResponse2.IsValid)
						{
							__builder.OpenElement(542, "p");
							__builder.AddAttribute(543, "class", "t-small t-danger");
							__builder.AddContent(544, s.Validation.Error ?? string.Join(" ", s.Validation.Errors));
							__builder.CloseElement();
						}
					}
					__builder.CloseElement();
				}
				if (customMode == CustomMode.MultiHanded && extraSeats.Count > 0)
				{
					__builder.OpenElement(545, "label");
					__builder.AddAttribute(546, "class", "field hands__first");
					__builder.AddMarkupContent(547, "<span class=\"t-label\">First player</span>\n                    ");
					__builder.OpenElement(548, "select");
					__builder.AddAttribute(549, "class", "field__input");
					__builder.AddAttribute(550, "value", customFirstPlayer);
					__builder.AddAttribute(551, "onchange", EventCallback.Factory.Create((object)this, (Action<ChangeEventArgs>)CustomFirstPlayerPicked));
					for (int num4 = 1; num4 <= extraSeats.Count + 1; num4++)
					{
						int num5 = num4;
						__builder.OpenElement(552, "option");
						__builder.AddAttribute(553, "value", num5);
						__builder.AddContent(554, CustomSeatLabel(num5));
						__builder.CloseElement();
					}
					__builder.OpenElement(555, "option");
					__builder.AddAttribute(556, "value", "0");
					__builder.AddContent(557, "Random");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(558, "\n\n            ");
				__builder.OpenElement(559, "div");
				__builder.AddAttribute(560, "class", "build__row");
				__builder.AddMarkupContent(561, "<div class=\"t-label build__label\">Saved setups</div>\n              ");
				__builder.OpenElement(562, "div");
				__builder.AddAttribute(563, "class", "build__field");
				if (savedScenarios.Count > 0)
				{
					__builder.OpenElement(564, "div");
					__builder.AddAttribute(565, "class", "build__recent");
					foreach (SavedScenario savedScenario in savedScenarios)
					{
						SavedScenario sv = savedScenario;
						__builder.OpenElement(566, "span");
						__builder.AddAttribute(567, "class", "build__saved");
						__builder.OpenComponent<Button>(568);
						__builder.AddComponentParameter(569, "Size", "sm");
						__builder.AddComponentParameter(570, "Weight", "standard");
						__builder.AddComponentParameter(571, "Title", RuntimeHelpers.TypeCheck(SavedScenarioSummary(sv)));
						__builder.AddComponentParameter(572, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => LoadSavedScenario(sv))));
						__builder.AddAttribute(573, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(574, sv.Name);
						}));
						__builder.CloseComponent();
						__builder.AddMarkupContent(575, "\n                        ");
						__builder.OpenComponent<Button>(576);
						__builder.AddComponentParameter(577, "Size", "sm");
						__builder.AddComponentParameter(578, "Weight", "quiet");
						__builder.AddComponentParameter(579, "Icon", "close");
						__builder.AddComponentParameter(580, "Title", RuntimeHelpers.TypeCheck("Delete " + sv.Name));
						__builder.AddComponentParameter(581, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => DeleteSavedScenario(sv))));
						__builder.CloseComponent();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.OpenElement(582, "form");
				__builder.AddAttribute(583, "class", "build__deckentry");
				__builder.AddAttribute(584, "onsubmit", EventCallback.Factory.Create<EventArgs>((object)this, (Func<Task>)SaveCurrentScenario));
				__builder.OpenElement(585, "input");
				__builder.AddAttribute(586, "class", "field__input");
				__builder.AddAttribute(587, "type", "text");
				__builder.AddAttribute(588, "maxlength", 40);
				__builder.AddAttribute(589, "placeholder", "Name this setup");
				__builder.AddAttribute(590, "autocomplete", "off");
				__builder.AddAttribute(591, "value", savedScenarioName);
				__builder.AddAttribute(592, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					savedScenarioName = e.Value?.ToString() ?? string.Empty;
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(593, "\n                  ");
				__builder.OpenComponent<Button>(594);
				__builder.AddComponentParameter(595, "Size", "sm");
				__builder.AddComponentParameter(596, "Type", "submit");
				__builder.AddComponentParameter(597, "Disabled", RuntimeHelpers.TypeCheck(!CanSaveScenario));
				__builder.AddComponentParameter(598, "Title", RuntimeHelpers.TypeCheck((selectedVillain == null) ? "Choose a villain first" : null));
				__builder.AddAttribute(599, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(600, "Save setup");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(savedScenarioNote))
				{
					__builder.OpenElement(601, "p");
					__builder.AddAttribute(602, "class", "t-small t-ink-2");
					__builder.AddContent(603, savedScenarioNote);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(604, "\n\n            ");
				__builder.OpenElement(605, "div");
				__builder.AddAttribute(606, "class", "build__row");
				__builder.AddMarkupContent(607, "<div class=\"t-label build__label\">Villain</div>\n              ");
				__builder.OpenElement(608, "div");
				__builder.AddAttribute(609, "class", "build__field");
				__builder.OpenElement(610, "div");
				__builder.AddAttribute(611, "class", "build__pick");
				__builder.OpenElement(612, "span");
				__builder.AddAttribute(613, "class", "build__picked");
				__builder.AddContent(614, CurrentVillain?.Name ?? "None chosen");
				__builder.CloseElement();
				__builder.AddMarkupContent(615, "\n                  ");
				__builder.OpenComponent<Button>(616);
				__builder.AddComponentParameter(617, "Size", "sm");
				__builder.AddComponentParameter(618, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					showVillainModal = true;
				})));
				__builder.AddAttribute(619, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(620, (selectedVillain == null) ? "Choose" : "Change");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.AddMarkupContent(621, "\n                ");
				__builder.OpenComponent<NameplateHint>(622);
				__builder.AddComponentParameter(623, "Subject", RuntimeHelpers.TypeCheck(Plates.Villain(selectedVillain)));
				__builder.AddComponentParameter(624, "Expert", RuntimeHelpers.TypeCheck(selectedExpertDifficulty != null));
				__builder.CloseComponent();
				SimpleVillain? currentVillain = CurrentVillain;
				if (currentVillain != null && currentVillain.MainSchemeStage1Options.Count > 1)
				{
					__builder.OpenElement(625, "label");
					__builder.AddAttribute(626, "class", "field");
					__builder.AddMarkupContent(627, "<span class=\"t-label\">Stage 1 main scheme</span>\n                    ");
					__builder.OpenElement(628, "select");
					__builder.AddAttribute(629, "class", "field__input");
					__builder.AddAttribute(630, "value", BindConverter.FormatValue(selectedMainSchemeStage1));
					__builder.AddAttribute(631, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
					{
						selectedMainSchemeStage1 = __value;
					}, selectedMainSchemeStage1));
					__builder.SetUpdatesAttributeName("value");
					foreach (string mainSchemeStage1Option in CurrentVillain.MainSchemeStage1Options)
					{
						__builder.OpenElement(632, "option");
						__builder.AddAttribute(633, "value", mainSchemeStage1Option);
						__builder.AddContent(634, mainSchemeStage1Option);
						__builder.CloseElement();
					}
					__builder.OpenElement(635, "option");
					__builder.AddAttribute(636, "value", "random");
					__builder.AddContent(637, "Random");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				SimpleVillain? currentVillain2 = CurrentVillain;
				if (currentVillain2 != null && currentVillain2.MainSchemeStage2Options.Count > 1)
				{
					__builder.OpenElement(638, "label");
					__builder.AddAttribute(639, "class", "field");
					__builder.AddMarkupContent(640, "<span class=\"t-label\">Stage 2 main scheme</span>\n                    ");
					__builder.OpenElement(641, "select");
					__builder.AddAttribute(642, "class", "field__input");
					__builder.AddAttribute(643, "value", BindConverter.FormatValue(selectedMainSchemeStage2));
					__builder.AddAttribute(644, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
					{
						selectedMainSchemeStage2 = __value;
					}, selectedMainSchemeStage2));
					__builder.SetUpdatesAttributeName("value");
					foreach (string mainSchemeStage2Option in CurrentVillain.MainSchemeStage2Options)
					{
						__builder.OpenElement(645, "option");
						__builder.AddAttribute(646, "value", mainSchemeStage2Option);
						__builder.AddContent(647, mainSchemeStage2Option);
						__builder.CloseElement();
					}
					__builder.OpenElement(648, "option");
					__builder.AddAttribute(649, "value", "random");
					__builder.AddContent(650, "Random, hidden until it flips");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				CivilWarCatalog.Leader leader = CivilWarCatalog.LeaderById(CurrentVillain?.Id);
				if (leader != null)
				{
					__builder.OpenElement(651, "label");
					__builder.AddAttribute(652, "class", "playmode__opt");
					__builder.OpenElement(653, "input");
					__builder.AddAttribute(654, "type", "checkbox");
					__builder.AddAttribute(655, "checked", customSideSetsOnly);
					__builder.AddAttribute(656, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
					{
						object value4 = e.Value;
						SetSideSetsOnly(value4 is bool && (bool)value4);
					}));
					__builder.CloseElement();
					__builder.AddMarkupContent(657, "\n                    ");
					__builder.OpenElement(658, "span");
					__builder.AddContent(659, "Only ");
					__builder.AddContent(660, CivilWarCatalog.SideName(leader.Side));
					__builder.AddContent(661, " modular sets");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(662, "\n                  ");
					__builder.OpenElement(663, "span");
					__builder.AddAttribute(664, "class", "t-tiny t-ink-3");
					__builder.AddContent(665, "The set list and any unseen sets come from ");
					__builder.AddContent(666, CivilWarCatalog.SideName(leader.Side));
					__builder.AddContent(667, " only.");
					__builder.CloseElement();
				}
				if (IsDoctorDoom && !string.IsNullOrEmpty(selectedExpertDifficulty))
				{
					__builder.OpenElement(668, "label");
					__builder.AddAttribute(669, "class", "playmode__opt");
					__builder.OpenElement(670, "input");
					__builder.AddAttribute(671, "type", "checkbox");
					__builder.AddAttribute(672, "checked", customDoomMode);
					__builder.AddAttribute(673, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
					{
						object value4 = e.Value;
						customDoomMode = value4 is bool && (bool)value4;
					}));
					__builder.CloseElement();
					__builder.AddMarkupContent(674, "\n                    ");
					__builder.AddMarkupContent(675, "<span>Doom Mode</span>");
					__builder.CloseElement();
					__builder.AddMarkupContent(676, "\n                  ");
					__builder.AddMarkupContent(677, "<span class=\"t-tiny t-ink-3\">Welcome Your Doom is revealed at setup, and you face Doctor Doom III and IV.</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(678, "\n\n            ");
				__builder.OpenElement(679, "div");
				__builder.AddAttribute(680, "class", "build__row");
				__builder.AddMarkupContent(681, "<div class=\"t-label build__label\">Modular sets</div>\n              ");
				__builder.OpenElement(682, "div");
				__builder.AddAttribute(683, "class", "build__field");
				__builder.OpenElement(684, "div");
				__builder.AddAttribute(685, "class", "build__pick");
				__builder.OpenElement(686, "span");
				__builder.AddAttribute(687, "class", "build__picked");
				__builder.AddContent(688, (selectedModules.Count == 0) ? "None chosen" : string.Join(", ", SelectedModuleNames));
				__builder.CloseElement();
				__builder.AddMarkupContent(689, "\n                  ");
				__builder.OpenComponent<Button>(690);
				__builder.AddComponentParameter(691, "Size", "sm");
				__builder.AddComponentParameter(692, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					showModulesModal = true;
				})));
				__builder.AddAttribute(693, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(694, (selectedModules.Count == 0) ? "Choose" : $"Change ({selectedModules.Count}/7)");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				if (!ModuleChoiceRequirementMet)
				{
					__builder.OpenElement(695, "p");
					__builder.AddAttribute(696, "class", "t-small t-ink-2");
					__builder.AddContent(697, ModuleChoiceHint);
					__builder.CloseElement();
				}
				if (!string.IsNullOrEmpty(selectedVillain))
				{
					__builder.OpenElement(698, "div");
					__builder.OpenComponent<EncounterDeckPreview>(699);
					__builder.AddComponentParameter(700, "VillainId", RuntimeHelpers.TypeCheck(selectedVillain));
					__builder.AddComponentParameter(701, "Modules", RuntimeHelpers.TypeCheck(GetDifficultyModules().Concat(selectedModules).ToList()));
					__builder.AddComponentParameter(702, "Expert", RuntimeHelpers.TypeCheck(IsLeagueScenario ? (leagueLevel >= 2) : (selectedExpertDifficulty != null)));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				if (IsLeagueScenario)
				{
					__builder.OpenElement(703, "div");
					__builder.AddAttribute(704, "class", "build__row");
					__builder.AddMarkupContent(705, "<div class=\"t-label build__label\">League level</div>\n                ");
					__builder.OpenElement(706, "div");
					__builder.AddAttribute(707, "class", "build__field");
					__builder.OpenElement(708, "div");
					__builder.AddAttribute(709, "class", "build__diff");
					for (int num6 = 1; num6 <= 6; num6++)
					{
						int lvl = num6;
						__builder.OpenComponent<Button>(710);
						__builder.AddComponentParameter(711, "Size", "sm");
						__builder.AddComponentParameter(712, "Weight", RuntimeHelpers.TypeCheck((leagueLevel == lvl) ? "primary" : "normal"));
						__builder.AddComponentParameter(713, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							leagueLevel = lvl;
						})));
						__builder.AddAttribute(714, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(715, ModokLeagueS6Levels.Stars(lvl));
						}));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(716, "\n                  ");
					__builder.OpenElement(717, "span");
					__builder.AddAttribute(718, "class", "t-tiny t-ink-3");
					__builder.AddContent(719, ModokLeagueS6Levels.Describe(selectedVillain, leagueLevel));
					__builder.AddContent(720, " The level sets the difficulty, so there is nothing else to pick.");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(721, "div");
					__builder.AddAttribute(722, "class", "build__row");
					__builder.AddMarkupContent(723, "<div class=\"t-label build__label\">Difficulty</div>\n              ");
					__builder.OpenElement(724, "div");
					__builder.AddAttribute(725, "class", "build__field");
					__builder.OpenElement(726, "div");
					__builder.AddAttribute(727, "class", "build__diff");
					__builder.AddMarkupContent(728, "<span class=\"t-small t-ink-3\">Standard</span>");
					foreach (string enabledStandardOption in EnabledStandardOptions)
					{
						string l = enabledStandardOption;
						__builder.OpenComponent<Button>(729);
						__builder.AddComponentParameter(730, "Size", "sm");
						__builder.AddComponentParameter(731, "Weight", RuntimeHelpers.TypeCheck((selectedStandardDifficulty == l) ? "primary" : "normal"));
						__builder.AddComponentParameter(732, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => SetStandardDifficulty(l))));
						__builder.AddAttribute(733, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(734, l.Replace("Standard ", ""));
						}));
						__builder.CloseComponent();
					}
					if (IsSkrullScenario)
					{
						__builder.OpenComponent<Button>(735);
						__builder.AddComponentParameter(736, "Size", "sm");
						__builder.AddComponentParameter(737, "Weight", RuntimeHelpers.TypeCheck((selectedStandardDifficulty == "Standard Skrull") ? "primary" : "normal"));
						__builder.AddComponentParameter(738, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => SetStandardDifficulty("Standard Skrull"))));
						__builder.AddAttribute(739, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(740, "Skrull");
						}));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(741, "\n                ");
					__builder.OpenElement(742, "div");
					__builder.AddAttribute(743, "class", "build__diff");
					__builder.AddMarkupContent(744, "<span class=\"t-small t-ink-3\">Expert</span>");
					foreach (string enabledExpertOption in EnabledExpertOptions)
					{
						string l2 = enabledExpertOption;
						__builder.OpenComponent<Button>(745);
						__builder.AddComponentParameter(746, "Size", "sm");
						__builder.AddComponentParameter(747, "Weight", RuntimeHelpers.TypeCheck((selectedExpertDifficulty == l2) ? "primary" : "normal"));
						__builder.AddComponentParameter(748, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ToggleExpert(l2))));
						__builder.AddAttribute(749, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(750, l2.Replace("Expert ", ""));
						}));
						__builder.CloseComponent();
					}
					if (IsSkrullScenario)
					{
						__builder.OpenComponent<Button>(751);
						__builder.AddComponentParameter(752, "Size", "sm");
						__builder.AddComponentParameter(753, "Weight", RuntimeHelpers.TypeCheck((selectedExpertDifficulty == "Expert Skrull") ? "primary" : "normal"));
						__builder.AddComponentParameter(754, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ToggleExpert("Expert Skrull"))));
						__builder.AddAttribute(755, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(756, "Skrull");
						}));
						__builder.CloseComponent();
					}
					__builder.AddMarkupContent(757, "<span class=\"t-tiny t-ink-3\">Press again to turn off</span>");
					__builder.CloseElement();
					if (UsesSkrullSets)
					{
						__builder.AddMarkupContent(758, "<span class=\"t-tiny t-ink-3\">Kajislav's Skrull sets. Games with them don't count for ladders or challenges.</span>");
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(759, "div");
				__builder.AddAttribute(760, "class", "build__row");
				__builder.AddMarkupContent(761, "<div class=\"t-label build__label\">Modes</div>\n              ");
				__builder.OpenElement(762, "div");
				__builder.AddAttribute(763, "class", "build__field");
				if (!IsLeagueScenario)
				{
					__builder.OpenElement(764, "div");
					__builder.AddAttribute(765, "class", "build__diff");
					__builder.AddMarkupContent(766, "<span class=\"t-small t-ink-3\">Heroic</span>");
					for (int num7 = 1; num7 <= 4; num7++)
					{
						int lvl2 = num7;
						__builder.OpenComponent<Button>(767);
						__builder.AddComponentParameter(768, "Size", "sm");
						__builder.AddComponentParameter(769, "Weight", RuntimeHelpers.TypeCheck((customHeroic == lvl2) ? "primary" : "normal"));
						__builder.AddComponentParameter(770, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							customHeroic = ((customHeroic != lvl2) ? lvl2 : 0);
						})));
						__builder.AddAttribute(771, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(772, lvl2);
						}));
						__builder.CloseComponent();
					}
					__builder.AddMarkupContent(773, "<span class=\"t-tiny t-ink-3\">Each villain phase deals that many extra encounter cards to each hero</span>");
					__builder.CloseElement();
					__builder.AddMarkupContent(774, "\n                ");
					__builder.OpenElement(775, "div");
					__builder.AddAttribute(776, "class", "build__diff");
					__builder.AddMarkupContent(777, "<span class=\"t-small t-ink-3\">Escalation</span>");
					int[] array = new int[4] { 2, 3, 4, 5 };
					foreach (int num8 in array)
					{
						int rounds = num8;
						__builder.OpenComponent<Button>(778);
						__builder.AddComponentParameter(779, "Size", "sm");
						__builder.AddComponentParameter(780, "Weight", RuntimeHelpers.TypeCheck((customEscalation == rounds) ? "primary" : "normal"));
						__builder.AddComponentParameter(781, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							customEscalation = ((customEscalation != rounds) ? rounds : 0);
						})));
						__builder.AddAttribute(782, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(783, rounds);
						}));
						__builder.CloseComponent();
					}
					__builder.OpenElement(784, "span");
					__builder.AddAttribute(785, "class", "t-tiny t-ink-3");
					__builder.AddContent(786, "The villain gains a heroic level every that many rounds, up to Heroic ");
					__builder.AddContent(787, 4);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(788, "\n                ");
					__builder.OpenElement(789, "div");
					__builder.AddAttribute(790, "class", "build__diff");
					__builder.AddMarkupContent(791, "<span class=\"t-small t-ink-3\">Skirmish</span>");
					for (int num9 = 1; num9 <= 3; num9++)
					{
						int stage = num9;
						__builder.OpenComponent<Button>(792);
						__builder.AddComponentParameter(793, "Size", "sm");
						__builder.AddComponentParameter(794, "Weight", RuntimeHelpers.TypeCheck((customSkirmish == stage) ? "primary" : "normal"));
						__builder.AddComponentParameter(795, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							customSkirmish = ((customSkirmish != stage) ? stage : 0);
						})));
						__builder.AddAttribute(796, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(797, GameModeTokens.Roman(stage));
						}));
						__builder.CloseComponent();
					}
					__builder.AddMarkupContent(798, "<span class=\"t-tiny t-ink-3\">A shorter game: only that villain stage, the others are removed</span>");
					__builder.CloseElement();
				}
				SimpleVillain? currentVillain3 = CurrentVillain;
				if (currentVillain3 == null || !currentVillain3.HasModuleChoice)
				{
					__builder.OpenElement(799, "div");
					__builder.AddAttribute(800, "class", "build__diff");
					__builder.AddMarkupContent(801, "<span class=\"t-small t-ink-3\">Unseen sets</span>");
					for (int num10 = 1; num10 <= 3; num10++)
					{
						int count2 = num10;
						__builder.OpenComponent<Button>(802);
						__builder.AddComponentParameter(803, "Size", "sm");
						__builder.AddComponentParameter(804, "Weight", RuntimeHelpers.TypeCheck((customUnseen == count2) ? "primary" : "normal"));
						__builder.AddComponentParameter(805, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							customUnseen = ((customUnseen != count2) ? count2 : 0);
						})));
						__builder.AddAttribute(806, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(807, "+");
							renderTreeBuilder.AddContent(808, count2);
						}));
						__builder.CloseComponent();
					}
					__builder.AddMarkupContent(809, "<span class=\"t-tiny t-ink-3\">Random modular sets shuffled in at setup, never named before their cards turn up</span>");
					__builder.CloseElement();
				}
				if (customMode != CustomMode.Solo)
				{
					__builder.OpenElement(810, "label");
					__builder.AddAttribute(811, "class", "playmode__opt");
					__builder.OpenElement(812, "input");
					__builder.AddAttribute(813, "type", "checkbox");
					__builder.AddAttribute(814, "checked", customTeamUpSwap);
					__builder.AddAttribute(815, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
					{
						object value4 = e.Value;
						customTeamUpSwap = value4 is bool && (bool)value4;
					}));
					__builder.CloseElement();
					__builder.AddMarkupContent(816, "\n                    ");
					__builder.AddMarkupContent(817, "<span>Team-Up swaps</span>");
					__builder.CloseElement();
					__builder.AddMarkupContent(818, "\n                  ");
					__builder.AddMarkupContent(819, "<span class=\"t-tiny t-ink-3\">An identity card that matches another hero at the table (the Wasp ally beside Wasp) is replaced by the Team-Up card naming both.</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(820, "\n\n            ");
				__builder.OpenElement(821, "details");
				__builder.AddAttribute(822, "class", "build__more");
				__builder.OpenElement(823, "summary");
				__builder.AddAttribute(824, "class", "t-small");
				__builder.AddMarkupContent(825, "\n                More setup options\n");
				if (customStartEnvironments.Count > 0)
				{
					__builder.OpenElement(826, "span");
					__builder.AddAttribute(827, "class", "t-tiny t-ink-3");
					__builder.AddMarkupContent(828, "· ");
					__builder.AddContent(829, customStartEnvironments.Count);
					__builder.AddContent(830, " starting environment");
					__builder.AddContent(831, (customStartEnvironments.Count == 1) ? "" : "s");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(832, "\n              ");
				__builder.OpenElement(833, "div");
				__builder.AddAttribute(834, "class", "build__row");
				__builder.AddMarkupContent(835, "<div class=\"t-label build__label\">Starts in play</div>\n                ");
				__builder.OpenElement(836, "div");
				__builder.AddAttribute(837, "class", "build__field");
				foreach (StartingEnvironmentOption option in StartingEnvironments.Options)
				{
					StartingEnvironmentOption o = option;
					__builder.OpenElement(838, "label");
					__builder.AddAttribute(839, "class", "playmode__opt build__envopt");
					__builder.OpenElement(840, "input");
					__builder.AddAttribute(841, "type", "checkbox");
					__builder.AddAttribute(842, "checked", customStartEnvironments.Contains(o.Id));
					__builder.AddAttribute(843, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
					{
						Play play = this;
						string id = o.Id;
						object value4 = e.Value;
						play.ToggleStartEnvironment(id, value4 is bool && (bool)value4);
					}));
					__builder.CloseElement();
					__builder.AddMarkupContent(844, "\n                      ");
					__builder.OpenElement(845, "span");
					__builder.AddContent(846, o.Name);
					__builder.AddContent(847, " ");
					__builder.OpenElement(848, "span");
					__builder.AddAttribute(849, "class", "t-tiny t-ink-3");
					__builder.AddContent(850, "(");
					__builder.AddContent(851, o.Set);
					__builder.AddContent(852, ")");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(853, "\n                    ");
					__builder.OpenElement(854, "span");
					__builder.AddAttribute(855, "class", "t-tiny t-ink-3 build__envtext");
					__builder.AddContent(856, o.Effect);
					__builder.CloseElement();
				}
				__builder.AddMarkupContent(857, "<span class=\"t-tiny t-ink-3\">In play from the start without its modular set. It gains Setup and Permanent and loses surge, so no other Setting can replace it.</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(858, "\n\n            ");
				__builder.OpenElement(859, "div");
				__builder.AddAttribute(860, "class", "build__go");
				__builder.OpenComponent<Button>(861);
				__builder.AddComponentParameter(862, "Weight", "primary");
				__builder.AddComponentParameter(863, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)StartCustomForMode)));
				__builder.AddComponentParameter(864, "Disabled", RuntimeHelpers.TypeCheck(!CanStartCustom || isStartingGame));
				__builder.AddAttribute(865, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					RenderTreeBuilder renderTreeBuilder = renderTreeBuilder2;
					string textContent3 = (isStartingGame ? "Starting…" : ((customMode == CustomMode.Online) ? "Open the table" : "Start this scenario"));
					renderTreeBuilder.AddContent(866, textContent3);
				}));
				__builder.CloseComponent();
				if (!isStartingGame)
				{
					string customStartBlocker = CustomStartBlocker;
					if (customStartBlocker != null)
					{
						__builder.OpenElement(867, "p");
						__builder.AddAttribute(868, "class", "t-small t-ink-3");
						__builder.AddContent(869, customStartBlocker);
						__builder.CloseElement();
					}
				}
				if (!string.IsNullOrEmpty(startGameError))
				{
					__builder.OpenElement(870, "p");
					__builder.AddAttribute(871, "class", "t-small t-danger");
					__builder.AddContent(872, startGameError);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.OpenComponent<PickerSheet>(873);
			__builder.AddComponentParameter(874, "Open", RuntimeHelpers.TypeCheck(showVillainModal));
			__builder.AddComponentParameter(875, "Title", "Choose a villain");
			__builder.AddComponentParameter(876, "SearchHint", "Villain name");
			__builder.AddComponentParameter(877, "Search", RuntimeHelpers.TypeCheck(villainSearchTerm));
			__builder.AddComponentParameter(878, "SearchChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
			{
				villainSearchTerm = v;
			})));
			__builder.AddComponentParameter(879, "CustomToggle", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(880, "CustomChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StateHasChanged)));
			__builder.AddComponentParameter(881, "Groups", RuntimeHelpers.TypeCheck(VillainGroups));
			__builder.AddComponentParameter(882, "Selected", RuntimeHelpers.TypeCheck((IReadOnlyCollection<string>)((selectedVillain == null) ? Array.Empty<string>() : new string[1] { selectedVillain })));
			__builder.AddComponentParameter(883, "OnPick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)PickVillain)));
			__builder.AddComponentParameter(884, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
			{
				showVillainModal = false;
			})));
			__builder.CloseComponent();
			__builder.OpenComponent<PickerSheet>(885);
			__builder.AddComponentParameter(886, "Open", RuntimeHelpers.TypeCheck(showModulesModal));
			__builder.AddComponentParameter(887, "Title", "Modular sets");
			__builder.AddComponentParameter(888, "SearchHint", "Set name");
			__builder.AddComponentParameter(889, "Search", RuntimeHelpers.TypeCheck(moduleSearchTerm));
			__builder.AddComponentParameter(890, "SearchChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
			{
				moduleSearchTerm = v;
			})));
			__builder.AddComponentParameter(891, "CustomToggle", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(892, "CustomChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StateHasChanged)));
			__builder.AddComponentParameter(893, "ToggleLabel", "Show nemesis sets");
			__builder.AddComponentParameter(894, "Toggle", RuntimeHelpers.TypeCheck(showNemesisSets));
			__builder.AddComponentParameter(895, "ToggleChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool v) =>
			{
				showNemesisSets = v;
			})));
			__builder.AddComponentParameter(896, "Counter", RuntimeHelpers.TypeCheck($"{selectedModules.Count} of 7 chosen"));
			__builder.AddComponentParameter(897, "Groups", RuntimeHelpers.TypeCheck(ModuleGroups));
			__builder.AddComponentParameter(898, "Selected", RuntimeHelpers.TypeCheck((IReadOnlyCollection<string>)selectedModules));
			__builder.AddComponentParameter(899, "OnPick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)ToggleModule)));
			__builder.AddComponentParameter(900, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
			{
				showModulesModal = false;
			})));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
			return;
		}
		__builder.OpenElement(901, "div");
		__builder.AddAttribute(902, "class", "play-page");
		__builder.OpenElement(903, "div");
		__builder.AddAttribute(904, "class", "page-content");
		__builder.OpenComponent<ResolvedFeedbackBanner>(905);
		__builder.CloseComponent();
		if (resumableGames.Count > 0)
		{
			__builder.OpenElement(906, "section");
			__builder.AddAttribute(907, "class", "resume-section");
			__builder.AddMarkupContent(908, "<h2 class=\"resume-title\">Pick up where you left off</h2>\n                ");
			__builder.OpenElement(909, "div");
			__builder.AddAttribute(910, "class", "resume-list");
			foreach (ResumableGameDto g in resumableGames)
			{
				__builder.OpenElement(911, "div");
				__builder.AddAttribute(912, "class", "resume-card");
				__builder.OpenElement(913, "div");
				__builder.AddAttribute(914, "class", "resume-main");
				__builder.OpenElement(915, "span");
				__builder.AddAttribute(916, "class", "resume-matchup");
				__builder.OpenElement(917, "strong");
				__builder.AddContent(918, g.HeroName);
				__builder.CloseElement();
				__builder.AddMarkupContent(919, "\n                                    ");
				__builder.AddMarkupContent(920, "<span class=\"resume-vs\">vs</span>\n                                    ");
				__builder.OpenElement(921, "strong");
				__builder.AddContent(922, g.VillainName);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(923, "\n                                ");
				__builder.OpenElement(924, "span");
				__builder.AddAttribute(925, "class", "resume-meta");
				__builder.AddMarkupContent(926, "\n                                    Turn ");
				__builder.AddContent(927, g.Turn);
				__builder.AddMarkupContent(928, " · ");
				__builder.AddContent(929, g.Difficulty);
				if (g.PlayerCount > 1)
				{
					__builder.AddMarkupContent(930, " · ");
					__builder.AddContent(931, g.PlayerCount);
					__builder.AddContent(932, " heroes");
				}
				__builder.AddMarkupContent(933, "                                    · saved ");
				__builder.AddContent(934, RelativeTime(g.SavedAt));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(935, "\n                            ");
				__builder.OpenElement(936, "div");
				__builder.AddAttribute(937, "class", "resume-actions");
				__builder.OpenElement(938, "button");
				__builder.AddAttribute(939, "class", "resume-btn");
				__builder.AddAttribute(940, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ResumeGame(g.GameId);
				}));
				__builder.AddContent(941, "Resume");
				__builder.CloseElement();
				__builder.AddMarkupContent(942, "\n                                ");
				__builder.OpenElement(943, "button");
				__builder.AddAttribute(944, "class", "resume-discard");
				__builder.AddAttribute(945, "title", "Forget this game");
				__builder.AddAttribute(946, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DiscardResumable(g.GameId)));
				__builder.AddContent(947, "×");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(948, "header");
		__builder.AddAttribute(949, "class", "page-header");
		__builder.AddMarkupContent(950, "<span class=\"brand-badge\">MARVEL CHAMPIONS</span>\n            ");
		__builder.AddMarkupContent(951, "<h1>Challenges</h1>\n            ");
		__builder.AddMarkupContent(952, "<p class=\"subtitle\">Test your skills against iconic villains</p>\n\n            ");
		__builder.OpenElement(953, "div");
		__builder.AddAttribute(954, "class", "header-actions");
		int num11 = cycleStats.Values.Sum(((int Won, int Total) v) => v.Total);
		int num12 = ((num11 > 0) ? (totalChallengesWon * 100 / num11) : 0);
		if (num11 > 0)
		{
			__builder.OpenElement(955, "div");
			__builder.AddAttribute(956, "class", "progress-pill");
			__builder.AddMarkupContent(957, "<span class=\"star-icon\">&#127942;</span>\n                        ");
			__builder.OpenElement(958, "span");
			__builder.AddAttribute(959, "class", "progress-text");
			__builder.AddContent(960, totalChallengesWon);
			__builder.AddContent(961, " of ");
			__builder.AddContent(962, num11);
			__builder.AddContent(963, " challenges beaten");
			__builder.CloseElement();
			__builder.AddMarkupContent(964, "\n                        ");
			__builder.OpenElement(965, "div");
			__builder.AddAttribute(966, "class", "progress-ring");
			__builder.OpenElement(967, "svg");
			__builder.AddAttribute(968, "viewBox", "0 0 36 36");
			__builder.AddMarkupContent(969, "<path class=\"ring-bg\" d=\"M18 2.0845 a 15.9155 15.9155 0 0 1 0 31.831 a 15.9155 15.9155 0 0 1 0 -31.831\"></path>\n                                ");
			__builder.OpenElement(970, "path");
			__builder.AddAttribute(971, "class", "ring-fill");
			__builder.AddAttribute(972, "stroke-dasharray", num12 + ", 100");
			__builder.AddAttribute(973, "d", "M18 2.0845 a 15.9155 15.9155 0 0 1 0 31.831 a 15.9155 15.9155 0 0 1 0 -31.831");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(974, "\n                            ");
			__builder.OpenElement(975, "span");
			__builder.AddAttribute(976, "class", "ring-percent");
			__builder.AddContent(977, num12);
			__builder.AddContent(978, "%");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(979, "button");
		__builder.AddAttribute(980, "class", "trophy-link");
		__builder.AddAttribute(981, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Navigation.NavigateTo("/leagues");
		}));
		__builder.AddMarkupContent(982, "<span class=\"trophy-icon\">&#127894;</span>\n                        ");
		__builder.AddMarkupContent(983, "<span>League</span>");
		__builder.CloseElement();
		__builder.OpenElement(984, "button");
		__builder.AddAttribute(985, "class", "trophy-link");
		__builder.AddAttribute(986, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Navigation.NavigateTo("/achievements");
		}));
		__builder.AddMarkupContent(987, "<span class=\"trophy-icon\">&#127942;</span>\n                    ");
		__builder.AddMarkupContent(988, "<span>Trophy Case</span>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(989, "\n\n        \n        ");
		__builder.AddMarkupContent(990, "<aside class=\"alpha-banner\"><span class=\"alpha-icon\">&#129514;</span>\n            <div class=\"alpha-text\"><strong>Alpha testers wanted.</strong>\n                All 11 cycles (Core Set through Fear No Evil) are playable, with curated villain challenges in every cycle. Profiles and Discord sign-in are live. Hit a bug or have feedback? DM <code class=\"alpha-handle\">@forsooth</code> on Discord.\n            </div></aside>");
		if (todaysChallenge != null)
		{
			__builder.OpenElement(991, "section");
			__builder.AddAttribute(992, "class", "daily-panel " + (dailyCompletedToday ? "completed" : ""));
			__builder.OpenElement(993, "div");
			__builder.AddAttribute(994, "class", "daily-header");
			__builder.OpenElement(995, "div");
			__builder.AddAttribute(996, "class", "daily-label");
			__builder.AddMarkupContent(997, "<span class=\"daily-icon\">&#128197;</span>\n                        ");
			__builder.OpenElement(998, "div");
			__builder.OpenElement(999, "span");
			__builder.AddAttribute(1000, "class", "daily-eyebrow");
			__builder.AddContent(1001, (activeDailyDate == SiteToday()) ? "Today's Challenge" : "Daily Challenge");
			__builder.CloseElement();
			__builder.AddMarkupContent(1002, "\n                            ");
			__builder.OpenElement(1003, "span");
			__builder.AddAttribute(1004, "class", "daily-date");
			__builder.AddContent(1005, activeDailyDate.ToDateTime(TimeOnly.MinValue).ToString("dddd, MMM d"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (isAdmin)
			{
				__builder.OpenElement(1006, "div");
				__builder.AddAttribute(1007, "class", "daily-admin-nav");
				__builder.AddAttribute(1008, "title", "Admin: browse other days' challenges");
				__builder.OpenElement(1009, "button");
				__builder.AddAttribute(1010, "class", "daily-nav-btn");
				__builder.AddAttribute(1011, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ShiftDailyDateAsync(-1)));
				__builder.AddAttribute(1012, "disabled", isStartingDaily);
				__builder.AddAttribute(1013, "aria-label", "Previous day");
				__builder.AddMarkupContent(1014, "&#9664;");
				__builder.CloseElement();
				if (activeDailyDate != SiteToday())
				{
					__builder.OpenElement(1015, "button");
					__builder.AddAttribute(1016, "class", "daily-nav-btn today");
					__builder.AddAttribute(1017, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ShiftDailyDateAsync(0)));
					__builder.AddAttribute(1018, "disabled", isStartingDaily);
					__builder.AddContent(1019, "Today");
					__builder.CloseElement();
				}
				__builder.OpenElement(1020, "button");
				__builder.AddAttribute(1021, "class", "daily-nav-btn");
				__builder.AddAttribute(1022, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ShiftDailyDateAsync(1)));
				__builder.AddAttribute(1023, "disabled", isStartingDaily);
				__builder.AddAttribute(1024, "aria-label", "Next day");
				__builder.AddMarkupContent(1025, "&#9654;");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(1026, "\n                ");
			__builder.OpenElement(1027, "div");
			__builder.AddAttribute(1028, "class", "daily-body");
			__builder.OpenElement(1029, "h2");
			__builder.AddAttribute(1030, "class", "daily-name");
			__builder.AddContent(1031, todaysChallenge.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(1032, "\n                    ");
			__builder.OpenElement(1033, "p");
			__builder.AddAttribute(1034, "class", "daily-matchup");
			__builder.AddContent(1035, todaysChallenge.Villain);
			if (todaysChallenge.Modules.Any())
			{
				__builder.AddMarkupContent(1036, "<span> with </span>");
				for (int num13 = 0; num13 < todaysChallenge.Modules.Count; num13++)
				{
					__builder.OpenElement(1037, "span");
					__builder.AddAttribute(1038, "class", "daily-module");
					__builder.AddContent(1039, todaysChallenge.Modules[num13]);
					__builder.CloseElement();
					__builder.AddContent(1040, (num13 < todaysChallenge.Modules.Count - 1) ? " + " : "");
				}
			}
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(todaysChallenge.Notes))
			{
				__builder.OpenElement(1041, "p");
				__builder.AddAttribute(1042, "class", "daily-notes");
				__builder.AddContent(1043, todaysChallenge.Notes);
				__builder.CloseElement();
			}
			__builder.OpenElement(1044, "div");
			__builder.AddAttribute(1045, "class", "daily-meta");
			__builder.OpenElement(1046, "span");
			__builder.AddAttribute(1047, "class", "daily-tag difficulty");
			__builder.AddContent(1048, FormatDifficulty(todaysChallenge.Difficulty));
			__builder.CloseElement();
			__builder.AddMarkupContent(1049, "\n                        ");
			__builder.OpenElement(1050, "span");
			__builder.AddAttribute(1051, "class", "daily-tag cycle");
			__builder.AddContent(1052, "Cycle ");
			__builder.AddContent(1053, todaysChallenge.Cycle);
			__builder.CloseElement();
			if (todaysChallenge.IsFromVillainTheory)
			{
				__builder.AddMarkupContent(1054, "<span class=\"daily-tag\">VillainTheory combination</span>");
			}
			foreach (string item3 in todaysChallenge.Themes.Take(3))
			{
				__builder.OpenElement(1055, "span");
				__builder.AddAttribute(1056, "class", "daily-tag theme");
				__builder.AddContent(1057, item3);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			if (dailyCompletedToday && !dailyReplayMode)
			{
				__builder.OpenElement(1058, "div");
				__builder.AddAttribute(1059, "class", "daily-actions");
				__builder.AddMarkupContent(1060, "<span class=\"daily-complete\">&#10003; Completed today</span>\n                        ");
				__builder.OpenElement(1061, "button");
				__builder.AddAttribute(1062, "class", "btn-daily ghost");
				__builder.AddAttribute(1063, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					dailyReplayMode = true;
				}));
				__builder.AddContent(1064, "Replay");
				__builder.CloseElement();
				__builder.AddMarkupContent(1065, "\n                        ");
				__builder.OpenElement(1066, "button");
				__builder.AddAttribute(1067, "class", "btn-daily ghost share");
				__builder.AddAttribute(1068, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ShareDailyChallenge));
				__builder.AddAttribute(1069, "title", "Copy a shareable link for this challenge");
				if (justCopied)
				{
					__builder.AddMarkupContent(1070, "<span>&#10003; Copied!</span>");
				}
				else
				{
					__builder.AddMarkupContent(1071, "<span>&#128279; Share</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(1072, "div");
				__builder.AddAttribute(1073, "class", "daily-launch");
				__builder.OpenElement(1074, "input");
				__builder.AddAttribute(1075, "type", "text");
				__builder.AddAttribute(1076, "class", "daily-deck-input");
				__builder.AddAttribute(1077, "placeholder", "Deck ID or URL");
				__builder.AddAttribute(1078, "disabled", isStartingDaily);
				__builder.AddAttribute(1079, "value", BindConverter.FormatValue(dailyDeckIdInput));
				__builder.AddAttribute(1080, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					dailyDeckIdInput = __value;
				}, dailyDeckIdInput));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.AddMarkupContent(1081, "\n                        ");
				__builder.OpenElement(1082, "label");
				__builder.AddAttribute(1083, "class", "daily-diff-label");
				__builder.AddMarkupContent(1084, "<span>Standard</span>\n                            ");
				__builder.OpenElement(1085, "select");
				__builder.AddAttribute(1086, "class", "daily-diff-select");
				__builder.AddAttribute(1087, "disabled", isStartingDaily);
				__builder.AddAttribute(1088, "value", BindConverter.FormatValue(dailyStandard));
				__builder.AddAttribute(1089, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
				{
					dailyStandard = __value;
					return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)PersistDailyDifficulty);
				}, dailyStandard), dailyStandard));
				__builder.SetUpdatesAttributeName("value");
				__builder.OpenElement(1090, "option");
				__builder.AddAttribute(1091, "value", "Standard I");
				__builder.AddContent(1092, "I");
				__builder.CloseElement();
				__builder.AddMarkupContent(1093, "\n                                ");
				__builder.OpenElement(1094, "option");
				__builder.AddAttribute(1095, "value", "Standard II");
				__builder.AddContent(1096, "II");
				__builder.CloseElement();
				__builder.AddMarkupContent(1097, "\n                                ");
				__builder.OpenElement(1098, "option");
				__builder.AddAttribute(1099, "value", "Standard III");
				__builder.AddContent(1100, "III");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1101, "\n                        ");
				__builder.OpenElement(1102, "label");
				__builder.AddAttribute(1103, "class", "daily-diff-label");
				__builder.AddMarkupContent(1104, "<span>Expert</span>\n                            ");
				__builder.OpenElement(1105, "select");
				__builder.AddAttribute(1106, "class", "daily-diff-select");
				__builder.AddAttribute(1107, "disabled", isStartingDaily);
				__builder.AddAttribute(1108, "value", BindConverter.FormatValue(dailyExpert));
				__builder.AddAttribute(1109, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
				{
					dailyExpert = __value;
					return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)PersistDailyDifficulty);
				}, dailyExpert), dailyExpert));
				__builder.SetUpdatesAttributeName("value");
				__builder.OpenElement(1110, "option");
				__builder.AddAttribute(1111, "value");
				__builder.AddContent(1112, "None");
				__builder.CloseElement();
				__builder.AddMarkupContent(1113, "\n                                ");
				__builder.OpenElement(1114, "option");
				__builder.AddAttribute(1115, "value", "Expert I");
				__builder.AddContent(1116, "I");
				__builder.CloseElement();
				__builder.AddMarkupContent(1117, "\n                                ");
				__builder.OpenElement(1118, "option");
				__builder.AddAttribute(1119, "value", "Expert II");
				__builder.AddContent(1120, "II");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1121, "\n                        ");
				__builder.OpenElement(1122, "button");
				__builder.AddAttribute(1123, "class", "btn-daily");
				__builder.AddAttribute(1124, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LaunchDailyChallenge));
				__builder.AddAttribute(1125, "disabled", isStartingDaily || string.IsNullOrWhiteSpace(dailyDeckIdInput));
				__builder.AddContent(1126, isStartingDaily ? "Starting..." : "Start");
				__builder.CloseElement();
				__builder.AddMarkupContent(1127, "\n                        ");
				__builder.OpenElement(1128, "button");
				__builder.AddAttribute(1129, "class", "btn-daily ghost share");
				__builder.AddAttribute(1130, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ShareDailyChallenge));
				__builder.AddAttribute(1131, "title", "Copy a shareable link for this challenge");
				if (justCopied)
				{
					__builder.AddMarkupContent(1132, "<span>&#10003; Copied!</span>");
				}
				else
				{
					__builder.AddMarkupContent(1133, "<span>&#128279; Share</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(dailyError))
				{
					__builder.OpenElement(1134, "div");
					__builder.AddAttribute(1135, "class", "daily-error");
					__builder.AddContent(1136, dailyError);
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
		}
		if (weeklyChallenge != null)
		{
			__builder.OpenElement(1137, "section");
			__builder.AddAttribute(1138, "class", "daily-panel weekly-panel " + (weeklyCompletedThisWeek ? "completed" : ""));
			__builder.OpenElement(1139, "div");
			__builder.AddAttribute(1140, "class", "daily-header");
			__builder.OpenElement(1141, "div");
			__builder.AddAttribute(1142, "class", "daily-label");
			__builder.AddMarkupContent(1143, "<span class=\"daily-icon\">&#128467;</span>\n                        ");
			__builder.OpenElement(1144, "div");
			__builder.OpenElement(1145, "span");
			__builder.AddAttribute(1146, "class", "daily-eyebrow");
			__builder.AddContent(1147, (activeWeeklyStart == DailyChallengeService.WeekStartFor(SiteToday())) ? "This Week's Challenge" : "Weekly Challenge");
			__builder.CloseElement();
			__builder.AddMarkupContent(1148, "\n                            ");
			__builder.OpenElement(1149, "span");
			__builder.AddAttribute(1150, "class", "daily-date");
			__builder.AddContent(1151, "Week of ");
			__builder.AddContent(1152, activeWeeklyStart.ToString("MMM d"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (isAdmin)
			{
				__builder.OpenElement(1153, "div");
				__builder.AddAttribute(1154, "class", "daily-admin-nav");
				__builder.AddAttribute(1155, "title", "Admin: browse other weeks' challenges");
				__builder.OpenElement(1156, "button");
				__builder.AddAttribute(1157, "class", "daily-nav-btn");
				__builder.AddAttribute(1158, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ShiftWeeklyStartAsync(-1)));
				__builder.AddAttribute(1159, "disabled", isStartingWeekly);
				__builder.AddAttribute(1160, "aria-label", "Previous week");
				__builder.AddMarkupContent(1161, "&#9664;");
				__builder.CloseElement();
				if (activeWeeklyStart != DailyChallengeService.WeekStartFor(SiteToday()))
				{
					__builder.OpenElement(1162, "button");
					__builder.AddAttribute(1163, "class", "daily-nav-btn today");
					__builder.AddAttribute(1164, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ShiftWeeklyStartAsync(0)));
					__builder.AddAttribute(1165, "disabled", isStartingWeekly);
					__builder.AddContent(1166, "This week");
					__builder.CloseElement();
				}
				__builder.OpenElement(1167, "button");
				__builder.AddAttribute(1168, "class", "daily-nav-btn");
				__builder.AddAttribute(1169, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ShiftWeeklyStartAsync(1)));
				__builder.AddAttribute(1170, "disabled", isStartingWeekly);
				__builder.AddAttribute(1171, "aria-label", "Next week");
				__builder.AddMarkupContent(1172, "&#9654;");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(1173, "\n                ");
			__builder.OpenElement(1174, "div");
			__builder.AddAttribute(1175, "class", "daily-body");
			__builder.OpenElement(1176, "h2");
			__builder.AddAttribute(1177, "class", "daily-name");
			__builder.AddContent(1178, weeklyChallenge.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(1179, "\n                    ");
			__builder.OpenElement(1180, "p");
			__builder.AddAttribute(1181, "class", "daily-matchup");
			__builder.AddContent(1182, weeklyChallenge.Villain);
			if (weeklyChallenge.Modules.Any())
			{
				__builder.AddMarkupContent(1183, "<span> with </span>");
				for (int num14 = 0; num14 < weeklyChallenge.Modules.Count; num14++)
				{
					__builder.OpenElement(1184, "span");
					__builder.AddAttribute(1185, "class", "daily-module");
					__builder.AddContent(1186, weeklyChallenge.Modules[num14]);
					__builder.CloseElement();
					__builder.AddContent(1187, (num14 < weeklyChallenge.Modules.Count - 1) ? " + " : "");
				}
			}
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(weeklyChallenge.Notes))
			{
				__builder.OpenElement(1188, "p");
				__builder.AddAttribute(1189, "class", "daily-notes");
				__builder.AddContent(1190, weeklyChallenge.Notes);
				__builder.CloseElement();
			}
			__builder.OpenElement(1191, "div");
			__builder.AddAttribute(1192, "class", "daily-meta");
			__builder.OpenElement(1193, "span");
			__builder.AddAttribute(1194, "class", "daily-tag difficulty");
			__builder.AddContent(1195, FormatDifficulty(weeklyChallenge.Difficulty));
			__builder.CloseElement();
			__builder.AddMarkupContent(1196, "\n                        ");
			__builder.OpenElement(1197, "span");
			__builder.AddAttribute(1198, "class", "daily-tag cycle");
			__builder.AddContent(1199, "Cycle ");
			__builder.AddContent(1200, weeklyChallenge.Cycle);
			__builder.CloseElement();
			if (weeklyChallenge.IsFromVillainTheory)
			{
				__builder.AddMarkupContent(1201, "<span class=\"daily-tag\">VillainTheory combination</span>");
			}
			foreach (string item4 in weeklyChallenge.Themes.Take(3))
			{
				__builder.OpenElement(1202, "span");
				__builder.AddAttribute(1203, "class", "daily-tag theme");
				__builder.AddContent(1204, item4);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			if (weeklyCompletedThisWeek && !weeklyReplayMode)
			{
				__builder.OpenElement(1205, "div");
				__builder.AddAttribute(1206, "class", "daily-actions");
				__builder.AddMarkupContent(1207, "<span class=\"daily-complete\">&#10003; Completed this week</span>\n                        ");
				__builder.OpenElement(1208, "button");
				__builder.AddAttribute(1209, "class", "btn-daily ghost");
				__builder.AddAttribute(1210, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					weeklyReplayMode = true;
				}));
				__builder.AddContent(1211, "Replay");
				__builder.CloseElement();
				__builder.AddMarkupContent(1212, "\n                        ");
				__builder.OpenElement(1213, "button");
				__builder.AddAttribute(1214, "class", "btn-daily ghost share");
				__builder.AddAttribute(1215, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ShareWeeklyChallenge));
				__builder.AddAttribute(1216, "title", "Copy a shareable post for this week's challenge");
				if (justCopiedWeekly)
				{
					__builder.AddMarkupContent(1217, "<span>&#10003; Copied!</span>");
				}
				else
				{
					__builder.AddMarkupContent(1218, "<span>&#128279; Share</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(1219, "div");
				__builder.AddAttribute(1220, "class", "daily-launch");
				__builder.OpenElement(1221, "input");
				__builder.AddAttribute(1222, "type", "text");
				__builder.AddAttribute(1223, "class", "daily-deck-input");
				__builder.AddAttribute(1224, "placeholder", "Deck ID or URL");
				__builder.AddAttribute(1225, "disabled", isStartingWeekly);
				__builder.AddAttribute(1226, "value", BindConverter.FormatValue(weeklyDeckIdInput));
				__builder.AddAttribute(1227, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					weeklyDeckIdInput = __value;
				}, weeklyDeckIdInput));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.AddMarkupContent(1228, "\n                        ");
				__builder.OpenElement(1229, "label");
				__builder.AddAttribute(1230, "class", "daily-diff-label");
				__builder.AddMarkupContent(1231, "<span>Standard</span>\n                            ");
				__builder.OpenElement(1232, "select");
				__builder.AddAttribute(1233, "class", "daily-diff-select");
				__builder.AddAttribute(1234, "disabled", isStartingWeekly);
				__builder.AddAttribute(1235, "value", BindConverter.FormatValue(weeklyStandard));
				__builder.AddAttribute(1236, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
				{
					weeklyStandard = __value;
					return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)PersistWeeklyDifficulty);
				}, weeklyStandard), weeklyStandard));
				__builder.SetUpdatesAttributeName("value");
				__builder.OpenElement(1237, "option");
				__builder.AddAttribute(1238, "value", "Standard I");
				__builder.AddContent(1239, "I");
				__builder.CloseElement();
				__builder.AddMarkupContent(1240, "\n                                ");
				__builder.OpenElement(1241, "option");
				__builder.AddAttribute(1242, "value", "Standard II");
				__builder.AddContent(1243, "II");
				__builder.CloseElement();
				__builder.AddMarkupContent(1244, "\n                                ");
				__builder.OpenElement(1245, "option");
				__builder.AddAttribute(1246, "value", "Standard III");
				__builder.AddContent(1247, "III");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1248, "\n                        ");
				__builder.OpenElement(1249, "label");
				__builder.AddAttribute(1250, "class", "daily-diff-label");
				__builder.AddMarkupContent(1251, "<span>Expert</span>\n                            ");
				__builder.OpenElement(1252, "select");
				__builder.AddAttribute(1253, "class", "daily-diff-select");
				__builder.AddAttribute(1254, "disabled", isStartingWeekly);
				__builder.AddAttribute(1255, "value", BindConverter.FormatValue(weeklyExpert));
				__builder.AddAttribute(1256, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
				{
					weeklyExpert = __value;
					return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)PersistWeeklyDifficulty);
				}, weeklyExpert), weeklyExpert));
				__builder.SetUpdatesAttributeName("value");
				__builder.OpenElement(1257, "option");
				__builder.AddAttribute(1258, "value");
				__builder.AddContent(1259, "None");
				__builder.CloseElement();
				__builder.AddMarkupContent(1260, "\n                                ");
				__builder.OpenElement(1261, "option");
				__builder.AddAttribute(1262, "value", "Expert I");
				__builder.AddContent(1263, "I");
				__builder.CloseElement();
				__builder.AddMarkupContent(1264, "\n                                ");
				__builder.OpenElement(1265, "option");
				__builder.AddAttribute(1266, "value", "Expert II");
				__builder.AddContent(1267, "II");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1268, "\n                        ");
				__builder.OpenElement(1269, "button");
				__builder.AddAttribute(1270, "class", "btn-daily");
				__builder.AddAttribute(1271, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LaunchWeeklyChallenge));
				__builder.AddAttribute(1272, "disabled", isStartingWeekly || string.IsNullOrWhiteSpace(weeklyDeckIdInput));
				__builder.AddContent(1273, isStartingWeekly ? "Starting..." : "Start");
				__builder.CloseElement();
				__builder.AddMarkupContent(1274, "\n                        ");
				__builder.OpenElement(1275, "button");
				__builder.AddAttribute(1276, "class", "btn-daily ghost share");
				__builder.AddAttribute(1277, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ShareWeeklyChallenge));
				__builder.AddAttribute(1278, "title", "Copy a shareable post for this week's challenge");
				if (justCopiedWeekly)
				{
					__builder.AddMarkupContent(1279, "<span>&#10003; Copied!</span>");
				}
				else
				{
					__builder.AddMarkupContent(1280, "<span>&#128279; Share</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(weeklyError))
				{
					__builder.OpenElement(1281, "div");
					__builder.AddAttribute(1282, "class", "daily-error");
					__builder.AddContent(1283, weeklyError);
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
		}
		__builder.OpenElement(1284, "section");
		__builder.AddAttribute(1285, "class", "daily-panel random-panel");
		__builder.AddMarkupContent(1286, "<div class=\"daily-header\"><div class=\"daily-label\"><span class=\"daily-icon\">&#127922;</span>\n                    <div><span class=\"daily-eyebrow\">Random Scenario</span>\n                        <span class=\"daily-date\">Any villain, surprise modules</span></div></div></div>\n            ");
		__builder.OpenElement(1287, "div");
		__builder.AddAttribute(1288, "class", "daily-body");
		if (rolledVillain == null)
		{
			__builder.AddMarkupContent(1289, "<p class=\"daily-matchup\">\n                        Roll a random villain at your difficulty. Required modular sets stay;\n                        the recommended ones are swapped for an equal number of random sets.\n                    </p>");
		}
		else
		{
			__builder.OpenElement(1290, "h2");
			__builder.AddAttribute(1291, "class", "daily-name");
			__builder.AddContent(1292, rolledVillain.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(1293, "\n                    ");
			__builder.OpenElement(1294, "p");
			__builder.AddAttribute(1295, "class", "daily-matchup");
			if (rolledModuleNames.Any())
			{
				__builder.AddMarkupContent(1296, "<span>with </span>");
				for (int num15 = 0; num15 < rolledModuleNames.Count; num15++)
				{
					__builder.OpenElement(1297, "span");
					__builder.AddAttribute(1298, "class", "daily-module");
					__builder.AddContent(1299, rolledModuleNames[num15]);
					__builder.CloseElement();
					__builder.AddContent(1300, (num15 < rolledModuleNames.Count - 1) ? " + " : "");
				}
			}
			else
			{
				__builder.AddMarkupContent(1301, "<span>no modular sets</span>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(1302, "\n                    ");
			__builder.OpenElement(1303, "div");
			__builder.AddAttribute(1304, "class", "daily-meta");
			__builder.OpenElement(1305, "span");
			__builder.AddAttribute(1306, "class", "daily-tag difficulty");
			__builder.AddContent(1307, randomStandard);
			__builder.AddContent(1308, string.IsNullOrEmpty(randomExpert) ? "" : (" + " + randomExpert));
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(rolledStage1))
			{
				__builder.OpenElement(1309, "span");
				__builder.AddAttribute(1310, "class", "daily-tag theme");
				__builder.AddContent(1311, rolledStage1);
				__builder.CloseElement();
			}
			if (!string.IsNullOrEmpty(rolledStage2))
			{
				__builder.OpenElement(1312, "span");
				__builder.AddAttribute(1313, "class", "daily-tag theme");
				__builder.AddContent(1314, rolledStage2);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(1315, "\n            ");
		__builder.OpenElement(1316, "div");
		__builder.AddAttribute(1317, "class", "daily-launch");
		__builder.OpenElement(1318, "input");
		__builder.AddAttribute(1319, "type", "text");
		__builder.AddAttribute(1320, "class", "daily-deck-input");
		__builder.AddAttribute(1321, "placeholder", "Deck ID or URL");
		__builder.AddAttribute(1322, "disabled", isStartingRandom);
		__builder.AddAttribute(1323, "value", BindConverter.FormatValue(randomDeckIdInput));
		__builder.AddAttribute(1324, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			randomDeckIdInput = __value;
		}, randomDeckIdInput));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.AddMarkupContent(1325, "\n                ");
		__builder.OpenElement(1326, "label");
		__builder.AddAttribute(1327, "class", "daily-diff-label");
		__builder.AddMarkupContent(1328, "<span>Standard</span>\n                    ");
		__builder.OpenElement(1329, "select");
		__builder.AddAttribute(1330, "class", "daily-diff-select");
		__builder.AddAttribute(1331, "disabled", isStartingRandom);
		__builder.AddAttribute(1332, "value", BindConverter.FormatValue(randomStandard));
		__builder.AddAttribute(1333, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
		{
			randomStandard = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)OnRandomDifficultyChanged);
		}, randomStandard), randomStandard));
		__builder.SetUpdatesAttributeName("value");
		foreach (string enabledStandardOption2 in EnabledStandardOptions)
		{
			__builder.OpenElement(1334, "option");
			__builder.AddAttribute(1335, "value", enabledStandardOption2);
			__builder.AddContent(1336, enabledStandardOption2.Replace("Standard ", ""));
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(1337, "\n                ");
		__builder.OpenElement(1338, "label");
		__builder.AddAttribute(1339, "class", "daily-diff-label");
		__builder.AddMarkupContent(1340, "<span>Expert</span>\n                    ");
		__builder.OpenElement(1341, "select");
		__builder.AddAttribute(1342, "class", "daily-diff-select");
		__builder.AddAttribute(1343, "disabled", isStartingRandom);
		__builder.AddAttribute(1344, "value", BindConverter.FormatValue(randomExpert));
		__builder.AddAttribute(1345, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
		{
			randomExpert = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)OnRandomDifficultyChanged);
		}, randomExpert), randomExpert));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(1346, "option");
		__builder.AddAttribute(1347, "value");
		__builder.AddContent(1348, "None");
		__builder.CloseElement();
		foreach (string enabledExpertOption2 in EnabledExpertOptions)
		{
			__builder.OpenElement(1349, "option");
			__builder.AddAttribute(1350, "value", enabledExpertOption2);
			__builder.AddContent(1351, enabledExpertOption2.Replace("Expert ", ""));
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		if (rolledVillain == null)
		{
			__builder.OpenElement(1352, "button");
			__builder.AddAttribute(1353, "class", "btn-daily");
			__builder.AddAttribute(1354, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)RollScenario));
			__builder.AddAttribute(1355, "disabled", isStartingRandom);
			__builder.AddContent(1356, "Roll");
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(1357, "button");
			__builder.AddAttribute(1358, "class", "btn-daily ghost");
			__builder.AddAttribute(1359, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)RollScenario));
			__builder.AddAttribute(1360, "disabled", isStartingRandom);
			__builder.AddContent(1361, "Re-roll");
			__builder.CloseElement();
			__builder.AddMarkupContent(1362, "\n                    ");
			__builder.OpenElement(1363, "button");
			__builder.AddAttribute(1364, "class", "btn-daily");
			__builder.AddAttribute(1365, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LaunchRandomScenario));
			__builder.AddAttribute(1366, "disabled", isStartingRandom || string.IsNullOrWhiteSpace(randomDeckIdInput));
			__builder.AddContent(1367, isStartingRandom ? "Starting..." : "Start");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(randomError))
		{
			__builder.OpenElement(1368, "div");
			__builder.AddAttribute(1369, "class", "daily-error");
			__builder.AddContent(1370, randomError);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(1371, "\n\n        \n        ");
		__builder.OpenElement(1372, "div");
		__builder.AddAttribute(1373, "class", "cycles-grid");
		for (int num16 = 1; num16 <= 11; num16++)
		{
			int num17 = num16;
			string textContent2 = (CycleNames.TryGetValue(num17, out string value) ? value : $"Cycle {num17}");
			int num18;
			if (cycleStats.TryGetValue(num17, out (int, int) value2))
			{
				(num18, _) = value2;
			}
			else
			{
				num18 = 0;
			}
			int num19 = num18;
			int num20 = (cycleStats.TryGetValue(num17, out (int, int) value3) ? value3.Item2 : 0);
			int num21 = ((num20 > 0) ? (num19 * 100 / num20) : 0);
			ChallengeTier t = ChallengeTierHelper.From(num19, num20);
			string cycleUrl = $"/cycle/{num17}";
			__builder.OpenElement(1374, "article");
			__builder.AddAttribute(1375, "class", "cycle-card");
			__builder.AddAttribute(1376, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				Navigation.NavigateTo(cycleUrl);
			}));
			__builder.OpenElement(1377, "div");
			__builder.AddAttribute(1378, "class", "card-glow cycle" + num17 + "-glow");
			__builder.CloseElement();
			__builder.AddMarkupContent(1379, "\n                    ");
			__builder.OpenElement(1380, "div");
			__builder.AddAttribute(1381, "class", "card-content");
			__builder.OpenElement(1382, "div");
			__builder.AddAttribute(1383, "class", "card-header");
			__builder.OpenElement(1384, "div");
			__builder.AddAttribute(1385, "class", "cycle-badge cycle" + num17);
			__builder.AddMarkupContent(1386, "<span class=\"badge-icon\">&#9733;</span>\n                                ");
			__builder.OpenElement(1387, "span");
			__builder.AddContent(1388, "Cycle ");
			__builder.AddContent(1389, num17);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(1390, "\n                            ");
			__builder.OpenElement(1391, "div");
			__builder.AddAttribute(1392, "class", "completion-indicator");
			if (num19 > 0)
			{
				__builder.OpenElement(1393, "span");
				__builder.AddAttribute(1394, "class", "tier-pill tier-" + ChallengeTierHelper.CssClass(t));
				__builder.AddContent(1395, ChallengeTierHelper.Name(t));
				__builder.CloseElement();
				__builder.AddMarkupContent(1396, "\n                                    ");
				__builder.OpenElement(1397, "span");
				__builder.AddContent(1398, num19);
				__builder.AddContent(1399, "/");
				__builder.AddContent(1400, num20);
				__builder.CloseElement();
			}
			else if (num20 > 0)
			{
				__builder.OpenElement(1401, "span");
				__builder.AddContent(1402, "0/");
				__builder.AddContent(1403, num20);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(1404, "\n\n                        ");
			__builder.OpenElement(1405, "h2");
			__builder.AddContent(1406, textContent2);
			__builder.CloseElement();
			__builder.AddMarkupContent(1407, "\n                        ");
			__builder.AddMarkupContent(1408, "<p class=\"card-description\">Curated villain challenges. Bring any hero, any aspect.</p>\n\n                        ");
			__builder.OpenElement(1409, "div");
			__builder.AddAttribute(1410, "class", "progress-bar");
			__builder.OpenElement(1411, "div");
			__builder.AddAttribute(1412, "class", "progress-fill");
			__builder.AddAttribute(1413, "style", "width: " + num21 + "%");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(1414, "\n\n                        ");
			__builder.AddMarkupContent(1415, "<div class=\"card-footer\"><span class=\"arrow-icon\">&rarr;</span></div>");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(1416, "article");
		__builder.AddAttribute(1417, "class", "cycle-card " + (showCustomSetup ? "active" : ""));
		__builder.AddAttribute(1418, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			showCustomSetup = !showCustomSetup;
		}));
		__builder.AddMarkupContent(1419, "<div class=\"card-glow custom-glow\"></div>\n                    ");
		__builder.OpenElement(1420, "div");
		__builder.AddAttribute(1421, "class", "card-content");
		__builder.AddMarkupContent(1422, "<div class=\"card-header\"><div class=\"cycle-badge custom\"><span class=\"badge-icon\">&#9881;</span>\n                                <span>Custom</span></div></div>\n\n                        ");
		__builder.AddMarkupContent(1423, "<h2>Custom Scenario</h2>\n                        ");
		__builder.AddMarkupContent(1424, "<p class=\"card-description\">\n                            Build your own matchup with any hero, villain, and modules.\n                        </p>\n\n                        ");
		__builder.AddMarkupContent(1425, "<div class=\"hero-tags\"><span>Any Hero</span>\n                            <span>Any Villain</span>\n                            <span>Any Modules</span></div>\n\n                        ");
		__builder.OpenElement(1426, "div");
		__builder.AddAttribute(1427, "class", "card-footer");
		if (showCustomSetup)
		{
			__builder.AddMarkupContent(1428, "<span class=\"arrow-icon\">&#8593;</span>");
		}
		else
		{
			__builder.AddMarkupContent(1429, "<span class=\"arrow-icon\">&rarr;</span>");
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.OpenElement(1431, "article");
		__builder.AddAttribute(1432, "class", "cycle-card");
		__builder.AddAttribute(1433, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Navigation.NavigateTo("/endeavor");
		}));
		__builder.AddMarkupContent(1434, "<div class=\"card-glow league-glow\"></div>\n                    ");
		__builder.AddMarkupContent(1435, "<div class=\"card-content\"><div class=\"card-header\"><div class=\"cycle-badge league\"><span class=\"badge-icon\">&#128737;</span>\n                                <span>Endeavor</span></div></div>\n\n                        <h2>Endeavor Campaign</h2>\n                        <p class=\"card-description\">\n                            An account-bound campaign: win missions to unlock villains, tougher scenarios, and new heroes.\n                        </p>\n\n                        <div class=\"hero-tags\"><span>Progression</span>\n                            <span>Unlocks</span>\n                            <span>Clearance Levels</span></div>\n\n                        <div class=\"card-footer\"><span class=\"arrow-icon\">&rarr;</span></div></div>");
		__builder.CloseElement();
		__builder.OpenElement(1436, "article");
		__builder.AddAttribute(1437, "class", "cycle-card");
		__builder.AddAttribute(1438, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Navigation.NavigateTo("/leagues");
		}));
		__builder.AddMarkupContent(1439, "<div class=\"card-glow league-glow\"></div>\n                    ");
		__builder.AddMarkupContent(1440, "<div class=\"card-content\"><div class=\"card-header\"><div class=\"cycle-badge league\"><span class=\"badge-icon\">&#127942;</span>\n                                <span>League</span></div></div>\n\n                        <h2>Competitive Season</h2>\n                        <p class=\"card-description\">\n                            Curated matchups, hero pool restrictions, modifiers, and a leaderboard. Best of 3 per round.\n                        </p>\n\n                        <div class=\"hero-tags\"><span>Auto-scored</span>\n                            <span>5 Rounds</span>\n                            <span>Leaderboard</span></div>\n\n                        <div class=\"card-footer\"><span class=\"arrow-icon\">&rarr;</span></div></div>");
		__builder.CloseElement();
		__builder.CloseElement();
		if (showCustomSetup)
		{
			__builder.OpenElement(1441, "section");
			__builder.AddAttribute(1442, "class", "custom-setup");
			__builder.OpenElement(1443, "div");
			__builder.AddAttribute(1444, "class", "setup-header");
			__builder.AddMarkupContent(1445, "<h2>Custom Scenario Setup</h2>\n                    ");
			__builder.OpenElement(1446, "button");
			__builder.AddAttribute(1447, "class", "close-setup");
			__builder.AddAttribute(1448, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				showCustomSetup = false;
			}));
			__builder.AddContent(1449, "×");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(1450, "\n\n                ");
			__builder.OpenElement(1451, "div");
			__builder.AddAttribute(1452, "class", "setup-grid");
			__builder.OpenElement(1453, "div");
			__builder.AddAttribute(1454, "class", "setup-group");
			__builder.AddMarkupContent(1455, "<label class=\"setup-label\">Deck</label>");
			DeckValidationResponse? deckValidationResponse3 = deckValidation;
			if (deckValidationResponse3 != null && deckValidationResponse3.IsValid)
			{
				__builder.OpenElement(1456, "div");
				__builder.AddAttribute(1457, "class", "selected-item-card");
				__builder.OpenElement(1458, "div");
				__builder.AddAttribute(1459, "class", "item-info");
				__builder.OpenElement(1460, "span");
				__builder.AddAttribute(1461, "class", "item-primary");
				__builder.AddContent(1462, deckValidation.HeroName);
				__builder.CloseElement();
				__builder.AddMarkupContent(1463, "\n                                    ");
				__builder.OpenElement(1464, "span");
				__builder.AddAttribute(1465, "class", "aspect-badge " + deckValidation.Aspect?.ToLower());
				__builder.AddContent(1466, deckValidation.Aspect);
				__builder.AddContent(1467, (!string.IsNullOrEmpty(deckValidation.Aspect2)) ? ("/" + deckValidation.Aspect2) : "");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1468, "\n                                ");
				__builder.OpenElement(1469, "span");
				__builder.AddAttribute(1470, "class", "item-secondary");
				__builder.AddContent(1471, deckValidation.DeckName);
				__builder.CloseElement();
				__builder.AddMarkupContent(1472, "\n                                ");
				__builder.OpenElement(1473, "button");
				__builder.AddAttribute(1474, "class", "change-btn");
				__builder.AddAttribute(1475, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					deckValidation = null;
					selectedMarvelCdbDeckId = null;
				}));
				__builder.AddContent(1476, "Change");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(1477, "div");
				__builder.AddAttribute(1478, "class", "import-row");
				__builder.OpenElement(1479, "input");
				__builder.AddAttribute(1480, "type", "text");
				DeckValidationResponse? deckValidationResponse4 = deckValidation;
				__builder.AddAttribute(1481, "class", "setup-input " + ((deckValidationResponse4 != null && !deckValidationResponse4.IsValid) ? "invalid" : ""));
				__builder.AddAttribute(1482, "placeholder", "MarvelCDB or MC4DB deck ID or URL");
				__builder.AddAttribute(1483, "onkeyup", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)HandleDeckKeyUp));
				__builder.AddAttribute(1484, "value", BindConverter.FormatValue(marvelCdbDeckId));
				__builder.AddAttribute(1485, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					marvelCdbDeckId = __value;
				}, marvelCdbDeckId));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.AddMarkupContent(1486, "\n                                ");
				__builder.OpenElement(1487, "button");
				__builder.AddAttribute(1488, "class", "setup-btn");
				__builder.AddAttribute(1489, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ValidateCustomDeck));
				__builder.AddAttribute(1490, "disabled", isValidating);
				__builder.AddContent(1491, isValidating ? "..." : "Import");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenComponent<BuiltDeckPicker>(1492);
				__builder.AddComponentParameter(1493, "Disabled", RuntimeHelpers.TypeCheck(isValidating));
				__builder.AddComponentParameter(1494, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)MainPreconPicked)));
				__builder.CloseComponent();
				__builder.AddMarkupContent(1495, "\n                            ");
				__builder.OpenComponent<PreconPicker>(1496);
				__builder.AddComponentParameter(1497, "Disabled", RuntimeHelpers.TypeCheck(isValidating));
				__builder.AddComponentParameter(1498, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)MainPreconPicked)));
				__builder.CloseComponent();
				if (deckValidation != null && !deckValidation.IsValid)
				{
					__builder.OpenElement(1499, "div");
					__builder.AddAttribute(1500, "class", "error-msg");
					__builder.AddContent(1501, deckValidation.Error ?? string.Join("; ", deckValidation.Errors));
					__builder.CloseElement();
				}
				if (Recents.Decks.Count > 0)
				{
					__builder.OpenElement(1502, "div");
					__builder.AddAttribute(1503, "class", "recent-decks");
					__builder.AddMarkupContent(1504, "<span class=\"recent-decks-label\">Recent:</span>");
					foreach (RecentDecksService.RecentDeck recent in Recents.Decks)
					{
						__builder.OpenElement(1505, "button");
						__builder.AddAttribute(1506, "class", "recent-deck-chip");
						__builder.AddAttribute(1507, "title", recent.Name);
						__builder.AddAttribute(1508, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => UseRecentDeck(recent)));
						__builder.AddAttribute(1509, "disabled", isValidating);
						__builder.OpenElement(1510, "span");
						__builder.AddAttribute(1511, "class", "recent-hero");
						__builder.AddContent(1512, recent.Hero);
						__builder.CloseElement();
						__builder.AddMarkupContent(1513, "\n                                            ");
						__builder.OpenElement(1514, "span");
						__builder.AddAttribute(1515, "class", "recent-aspect");
						__builder.AddContent(1516, recent.Aspect);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.AddMarkupContent(1517, "<p class=\"deck-hint\">Paste any deck link from MarvelCDB or MC4DB (the page URL works) — all 11 released cycles are supported.</p>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(1518, "\n\n                    \n                    ");
			__builder.OpenElement(1519, "div");
			__builder.AddAttribute(1520, "class", "setup-group");
			__builder.AddMarkupContent(1521, "<label class=\"setup-label\">Heroes</label>\n                        ");
			__builder.OpenElement(1522, "div");
			__builder.AddAttribute(1523, "class", "player-count-row");
			for (int num22 = 1; num22 <= 4; num22++)
			{
				int count3 = num22;
				__builder.OpenElement(1524, "button");
				__builder.AddAttribute(1525, "class", "player-count-btn " + ((PlayerCount == count3) ? "selected" : ""));
				__builder.AddAttribute(1526, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					SetPlayerCount(count3);
				}));
				__builder.AddContent(1527, count3);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(1528, "\n                        ");
			__builder.OpenElement(1529, "p");
			__builder.AddAttribute(1530, "class", "deck-hint");
			if (PlayerCount == 1)
			{
				__builder.AddMarkupContent(1531, "Solo. Add heroes to play a multi-handed game yourself — you control every hero.\n");
			}
			else
			{
				__builder.AddContent(1532, "You play all ");
				__builder.AddContent(1533, PlayerCount);
				__builder.AddContent(1534, " heroes. The villain's health, scheme thresholds and encounter cards per round all scale to ");
				__builder.AddContent(1535, PlayerCount);
				__builder.AddMarkupContent(1536, " players.\n");
			}
			__builder.CloseElement();
			for (int num23 = 0; num23 < extraSeats.Count; num23++)
			{
				ExtraSeat seat = extraSeats[num23];
				int num24 = num23 + 2;
				__builder.OpenElement(1537, "div");
				__builder.AddAttribute(1538, "class", "extra-seat");
				__builder.OpenElement(1539, "span");
				__builder.AddAttribute(1540, "class", "extra-seat-label");
				__builder.AddContent(1541, "Hero ");
				__builder.AddContent(1542, num24);
				__builder.CloseElement();
				if (seat.IsReady)
				{
					__builder.OpenElement(1543, "div");
					__builder.AddAttribute(1544, "class", "selected-item-card");
					__builder.OpenElement(1545, "div");
					__builder.AddAttribute(1546, "class", "item-info");
					__builder.OpenElement(1547, "span");
					__builder.AddAttribute(1548, "class", "item-primary");
					__builder.AddContent(1549, seat.Validation.HeroName);
					__builder.CloseElement();
					__builder.AddMarkupContent(1550, "\n                                            ");
					__builder.OpenElement(1551, "span");
					__builder.AddAttribute(1552, "class", "aspect-badge " + seat.Validation.Aspect?.ToLower());
					__builder.AddContent(1553, seat.Validation.Aspect);
					__builder.AddContent(1554, (!string.IsNullOrEmpty(seat.Validation.Aspect2)) ? ("/" + seat.Validation.Aspect2) : "");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(1555, "\n                                        ");
					__builder.OpenElement(1556, "span");
					__builder.AddAttribute(1557, "class", "item-secondary");
					__builder.AddContent(1558, seat.Validation.DeckName);
					__builder.CloseElement();
					__builder.AddMarkupContent(1559, "\n                                        ");
					__builder.OpenElement(1560, "button");
					__builder.AddAttribute(1561, "class", "change-btn");
					__builder.AddAttribute(1562, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						ClearExtraSeatDeck(seat);
					}));
					__builder.AddContent(1563, "Change");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(1564, "div");
					__builder.AddAttribute(1565, "class", "import-row");
					__builder.OpenElement(1566, "input");
					__builder.AddAttribute(1567, "type", "text");
					DeckValidationResponse? validation = seat.Validation;
					__builder.AddAttribute(1568, "class", "setup-input " + ((validation != null && !validation.IsValid) ? "invalid" : ""));
					__builder.AddAttribute(1569, "placeholder", "MarvelCDB or MC4DB deck ID or URL");
					__builder.AddAttribute(1570, "value", BindConverter.FormatValue(seat.Input));
					__builder.AddAttribute(1571, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
					{
						seat.Input = __value;
					}, seat.Input));
					__builder.SetUpdatesAttributeName("value");
					__builder.CloseElement();
					__builder.AddMarkupContent(1572, "\n                                        ");
					__builder.OpenElement(1573, "button");
					__builder.AddAttribute(1574, "class", "setup-btn");
					__builder.AddAttribute(1575, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ValidateExtraSeatDeck(seat)));
					__builder.AddAttribute(1576, "disabled", seat.IsValidating);
					__builder.AddContent(1577, seat.IsValidating ? "..." : "Import");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.OpenComponent<BuiltDeckPicker>(1578);
					__builder.AddComponentParameter(1579, "Size", "sm");
					__builder.AddComponentParameter(1580, "Disabled", RuntimeHelpers.TypeCheck(seat.IsValidating));
					__builder.AddComponentParameter(1581, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string id) => SeatDeckPicked(seat, id))));
					__builder.CloseComponent();
					__builder.AddMarkupContent(1582, "\n                                    ");
					__builder.OpenComponent<PreconPicker>(1583);
					__builder.AddComponentParameter(1584, "Size", "sm");
					__builder.AddComponentParameter(1585, "Disabled", RuntimeHelpers.TypeCheck(seat.IsValidating));
					__builder.AddComponentParameter(1586, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string id) => SeatDeckPicked(seat, id))));
					__builder.CloseComponent();
					if (seat.Validation != null && !seat.Validation.IsValid)
					{
						__builder.OpenElement(1587, "div");
						__builder.AddAttribute(1588, "class", "error-msg");
						__builder.AddContent(1589, seat.Validation.Error ?? string.Join("; ", seat.Validation.Errors));
						__builder.CloseElement();
					}
					if (Recents.Decks.Count > 0)
					{
						__builder.OpenElement(1590, "div");
						__builder.AddAttribute(1591, "class", "recent-decks");
						__builder.AddMarkupContent(1592, "<span class=\"recent-decks-label\">Recent:</span>");
						foreach (RecentDecksService.RecentDeck recent2 in Recents.Decks)
						{
							__builder.OpenElement(1593, "button");
							__builder.AddAttribute(1594, "class", "recent-deck-chip");
							__builder.AddAttribute(1595, "title", recent2.Name);
							__builder.AddAttribute(1596, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => UseRecentDeckForSeat(seat, recent2)));
							__builder.AddAttribute(1597, "disabled", seat.IsValidating);
							__builder.OpenElement(1598, "span");
							__builder.AddAttribute(1599, "class", "recent-hero");
							__builder.AddContent(1600, recent2.Hero);
							__builder.CloseElement();
							__builder.AddMarkupContent(1601, "\n                                                    ");
							__builder.OpenElement(1602, "span");
							__builder.AddAttribute(1603, "class", "recent-aspect");
							__builder.AddContent(1604, recent2.Aspect);
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
			}
			if (extraSeats.Count > 0)
			{
				__builder.OpenElement(1605, "div");
				__builder.AddAttribute(1606, "class", "extra-seat");
				__builder.AddMarkupContent(1607, "<span class=\"extra-seat-label\">First player</span>\n                                ");
				__builder.OpenElement(1608, "select");
				__builder.AddAttribute(1609, "class", "setup-input");
				__builder.AddAttribute(1610, "value", customFirstPlayer);
				__builder.AddAttribute(1611, "onchange", EventCallback.Factory.Create((object)this, (Action<ChangeEventArgs>)CustomFirstPlayerPicked));
				for (int num25 = 1; num25 <= extraSeats.Count + 1; num25++)
				{
					int num26 = num25;
					__builder.OpenElement(1612, "option");
					__builder.AddAttribute(1613, "value", num26);
					__builder.AddContent(1614, CustomSeatLabel(num26));
					__builder.CloseElement();
				}
				__builder.OpenElement(1615, "option");
				__builder.AddAttribute(1616, "value", "0");
				__builder.AddContent(1617, "Random");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(1618, "\n\n                    \n                    ");
			__builder.OpenElement(1619, "div");
			__builder.AddAttribute(1620, "class", "setup-group");
			__builder.AddMarkupContent(1621, "<label class=\"setup-label\">Saved setups</label>");
			if (savedScenarios.Count > 0)
			{
				__builder.OpenElement(1622, "div");
				__builder.AddAttribute(1623, "class", "recent-decks");
				foreach (SavedScenario savedScenario2 in savedScenarios)
				{
					SavedScenario sv2 = savedScenario2;
					__builder.OpenElement(1624, "span");
					__builder.AddAttribute(1625, "class", "saved-setup");
					__builder.OpenElement(1626, "button");
					__builder.AddAttribute(1627, "class", "recent-deck-chip");
					__builder.AddAttribute(1628, "title", SavedScenarioSummary(sv2));
					__builder.AddAttribute(1629, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => LoadSavedScenario(sv2)));
					__builder.OpenElement(1630, "span");
					__builder.AddAttribute(1631, "class", "recent-hero");
					__builder.AddContent(1632, sv2.Name);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(1633, "\n                                        ");
					__builder.OpenElement(1634, "button");
					__builder.AddAttribute(1635, "class", "recent-deck-chip");
					__builder.AddAttribute(1636, "title", "Delete " + sv2.Name);
					__builder.AddAttribute(1637, "aria-label", "Delete " + sv2.Name);
					__builder.AddAttribute(1638, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DeleteSavedScenario(sv2)));
					__builder.AddContent(1639, "×");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.OpenElement(1640, "form");
			__builder.AddAttribute(1641, "class", "import-row");
			__builder.AddAttribute(1642, "onsubmit", EventCallback.Factory.Create<EventArgs>((object)this, (Func<Task>)SaveCurrentScenario));
			__builder.OpenElement(1643, "input");
			__builder.AddAttribute(1644, "type", "text");
			__builder.AddAttribute(1645, "class", "setup-input");
			__builder.AddAttribute(1646, "maxlength", 40);
			__builder.AddAttribute(1647, "placeholder", "Name this setup");
			__builder.AddAttribute(1648, "autocomplete", "off");
			__builder.AddAttribute(1649, "value", savedScenarioName);
			__builder.AddAttribute(1650, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
			{
				savedScenarioName = e.Value?.ToString() ?? string.Empty;
			}));
			__builder.CloseElement();
			__builder.AddMarkupContent(1651, "\n                            ");
			__builder.OpenElement(1652, "button");
			__builder.AddAttribute(1653, "type", "submit");
			__builder.AddAttribute(1654, "class", "setup-btn");
			__builder.AddAttribute(1655, "disabled", !CanSaveScenario);
			__builder.AddAttribute(1656, "title", (selectedVillain == null) ? "Choose a villain first" : null);
			__builder.AddContent(1657, "Save setup");
			__builder.CloseElement();
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(savedScenarioNote))
			{
				__builder.OpenElement(1658, "p");
				__builder.AddAttribute(1659, "class", "deck-hint");
				__builder.AddContent(1660, savedScenarioNote);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(1661, "\n\n                    \n                    ");
			__builder.OpenElement(1662, "div");
			__builder.AddAttribute(1663, "class", "setup-group");
			__builder.AddMarkupContent(1664, "<label class=\"setup-label\">Villain</label>");
			if (string.IsNullOrEmpty(selectedVillain))
			{
				__builder.OpenElement(1665, "button");
				__builder.AddAttribute(1666, "class", "add-btn");
				__builder.AddAttribute(1667, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					showVillainModal = true;
				}));
				__builder.AddMarkupContent(1668, "<span>+</span> Add Villain\n                            ");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(1669, "div");
				__builder.AddAttribute(1670, "class", "selected-item-card");
				__builder.OpenElement(1671, "span");
				__builder.AddAttribute(1672, "class", "item-primary");
				__builder.AddContent(1673, villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain)?.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(1674, "\n                                ");
				__builder.OpenElement(1675, "button");
				__builder.AddAttribute(1676, "class", "change-btn");
				__builder.AddAttribute(1677, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					showVillainModal = true;
				}));
				__builder.AddContent(1678, "Change");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1679, "\n                            ");
				__builder.OpenComponent<NameplateHint>(1680);
				__builder.AddComponentParameter(1681, "Subject", RuntimeHelpers.TypeCheck(Plates.Villain(selectedVillain)));
				__builder.AddComponentParameter(1682, "Expert", RuntimeHelpers.TypeCheck(selectedExpertDifficulty != null));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			SimpleVillain simpleVillain = villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
			if ((simpleVillain != null && simpleVillain.MainSchemeStage1Options?.Any() == true) || (simpleVillain != null && simpleVillain.MainSchemeStage2Options?.Any() == true))
			{
				__builder.OpenElement(1683, "div");
				__builder.AddAttribute(1684, "class", "setup-group");
				__builder.AddMarkupContent(1685, "<label class=\"setup-label\">Stage 1 Main Scheme</label>");
				if (simpleVillain.MainSchemeStage1Options.Count == 1)
				{
					__builder.OpenElement(1686, "div");
					__builder.AddAttribute(1687, "class", "selected-item-card");
					__builder.OpenElement(1688, "span");
					__builder.AddAttribute(1689, "class", "item-primary");
					__builder.AddContent(1690, simpleVillain.MainSchemeStage1Options[0]);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(1691, "select");
					__builder.AddAttribute(1692, "class", "setup-input");
					__builder.AddAttribute(1693, "value", BindConverter.FormatValue(selectedMainSchemeStage1));
					__builder.AddAttribute(1694, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
					{
						selectedMainSchemeStage1 = __value;
					}, selectedMainSchemeStage1));
					__builder.SetUpdatesAttributeName("value");
					foreach (string mainSchemeStage1Option2 in simpleVillain.MainSchemeStage1Options)
					{
						__builder.OpenElement(1695, "option");
						__builder.AddAttribute(1696, "value", mainSchemeStage1Option2);
						__builder.AddContent(1697, mainSchemeStage1Option2);
						__builder.CloseElement();
					}
					__builder.OpenElement(1698, "option");
					__builder.AddAttribute(1699, "value", "random");
					__builder.AddContent(1700, "Random");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(1701, "\n                        ");
				__builder.OpenElement(1702, "div");
				__builder.AddAttribute(1703, "class", "setup-group");
				__builder.AddMarkupContent(1704, "<label class=\"setup-label\">Stage 2 Main Scheme</label>");
				if (simpleVillain.MainSchemeStage2Options.Count == 1)
				{
					__builder.OpenElement(1705, "div");
					__builder.AddAttribute(1706, "class", "selected-item-card");
					__builder.OpenElement(1707, "span");
					__builder.AddAttribute(1708, "class", "item-primary");
					__builder.AddContent(1709, simpleVillain.MainSchemeStage2Options[0]);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(1710, "select");
					__builder.AddAttribute(1711, "class", "setup-input");
					__builder.AddAttribute(1712, "value", BindConverter.FormatValue(selectedMainSchemeStage2));
					__builder.AddAttribute(1713, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
					{
						selectedMainSchemeStage2 = __value;
					}, selectedMainSchemeStage2));
					__builder.SetUpdatesAttributeName("value");
					foreach (string mainSchemeStage2Option2 in simpleVillain.MainSchemeStage2Options)
					{
						__builder.OpenElement(1714, "option");
						__builder.AddAttribute(1715, "value", mainSchemeStage2Option2);
						__builder.AddContent(1716, mainSchemeStage2Option2);
						__builder.CloseElement();
					}
					__builder.OpenElement(1717, "option");
					__builder.AddAttribute(1718, "value", "random");
					__builder.AddContent(1719, "Random, hidden until it flips");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.OpenElement(1720, "div");
			__builder.AddAttribute(1721, "class", "setup-group");
			__builder.AddMarkupContent(1722, "<label class=\"setup-label\">Modular Sets</label>");
			if (selectedModules.Count == 0)
			{
				__builder.OpenElement(1723, "button");
				__builder.AddAttribute(1724, "class", "add-btn");
				__builder.AddAttribute(1725, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					showModulesModal = true;
				}));
				__builder.AddMarkupContent(1726, "<span>+</span> Add Modules (0/7)\n                            ");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(1727, "div");
				__builder.AddAttribute(1728, "class", "selected-item-card");
				__builder.OpenElement(1729, "div");
				__builder.AddAttribute(1730, "class", "modules-chips");
				foreach (string moduleId in selectedModules)
				{
					SimpleModule simpleModule = availableModules.FirstOrDefault((SimpleModule m) => m.Id == moduleId);
					if (simpleModule != null)
					{
						__builder.OpenElement(1731, "span");
						__builder.AddAttribute(1732, "class", "module-chip");
						__builder.AddContent(1733, simpleModule.Name);
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(1734, "\n                                ");
				__builder.OpenElement(1735, "button");
				__builder.AddAttribute(1736, "class", "change-btn");
				__builder.AddAttribute(1737, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					showModulesModal = true;
				}));
				__builder.AddContent(1738, "Change (");
				__builder.AddContent(1739, selectedModules.Count);
				__builder.AddContent(1740, "/7)");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (IsLeagueScenario)
			{
				__builder.OpenElement(1741, "div");
				__builder.AddAttribute(1742, "class", "setup-group");
				__builder.AddMarkupContent(1743, "<label class=\"setup-label\">League level</label>\n                        ");
				__builder.OpenElement(1744, "div");
				__builder.AddAttribute(1745, "class", "difficulty-selection");
				__builder.OpenElement(1746, "div");
				__builder.AddAttribute(1747, "class", "difficulty-row");
				__builder.OpenElement(1748, "div");
				__builder.AddAttribute(1749, "class", "seg-control");
				for (int num27 = 1; num27 <= 6; num27++)
				{
					int lvl3 = num27;
					__builder.OpenElement(1750, "button");
					__builder.AddAttribute(1751, "class", "seg-btn " + ((leagueLevel == lvl3) ? "active" : ""));
					__builder.AddAttribute(1752, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						leagueLevel = lvl3;
					}));
					__builder.AddContent(1753, ModokLeagueS6Levels.Stars(lvl3));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1754, "\n                            ");
				__builder.OpenElement(1755, "div");
				__builder.AddAttribute(1756, "class", "diff-label");
				__builder.AddContent(1757, ModokLeagueS6Levels.Describe(selectedVillain, leagueLevel));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(1758, "div");
				__builder.AddAttribute(1759, "class", "setup-group");
				__builder.AddMarkupContent(1760, "<label class=\"setup-label\">Difficulty</label>\n                        ");
				__builder.OpenElement(1761, "div");
				__builder.AddAttribute(1762, "class", "difficulty-selection");
				__builder.OpenElement(1763, "div");
				__builder.AddAttribute(1764, "class", "difficulty-row");
				__builder.AddMarkupContent(1765, "<span class=\"diff-label\">Standard</span>\n                                ");
				__builder.OpenElement(1766, "div");
				__builder.AddAttribute(1767, "class", "seg-control");
				__builder.OpenElement(1768, "button");
				__builder.AddAttribute(1769, "class", "seg-btn " + ((selectedStandardDifficulty == "Standard I") ? "active" : ""));
				__builder.AddAttribute(1770, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetStandardDifficulty("Standard I")));
				__builder.AddContent(1771, "I");
				__builder.CloseElement();
				__builder.AddMarkupContent(1772, "\n                                    ");
				__builder.OpenElement(1773, "button");
				__builder.AddAttribute(1774, "class", "seg-btn " + ((selectedStandardDifficulty == "Standard II") ? "active" : ""));
				__builder.AddAttribute(1775, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetStandardDifficulty("Standard II")));
				__builder.AddContent(1776, "II");
				__builder.CloseElement();
				__builder.AddMarkupContent(1777, "\n                                    ");
				__builder.OpenElement(1778, "button");
				__builder.AddAttribute(1779, "class", "seg-btn " + ((selectedStandardDifficulty == "Standard III") ? "active" : ""));
				__builder.AddAttribute(1780, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetStandardDifficulty("Standard III")));
				__builder.AddContent(1781, "III");
				__builder.CloseElement();
				if (IsSkrullScenario)
				{
					__builder.OpenElement(1782, "button");
					__builder.AddAttribute(1783, "class", "seg-btn " + ((selectedStandardDifficulty == "Standard Skrull") ? "active" : ""));
					__builder.AddAttribute(1784, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetStandardDifficulty("Standard Skrull")));
					__builder.AddContent(1785, "Skrull");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1786, "\n                            ");
				__builder.OpenElement(1787, "div");
				__builder.AddAttribute(1788, "class", "difficulty-row");
				__builder.AddMarkupContent(1789, "<span class=\"diff-label\">Expert</span>\n                                ");
				__builder.OpenElement(1790, "div");
				__builder.AddAttribute(1791, "class", "seg-control");
				__builder.OpenElement(1792, "button");
				__builder.AddAttribute(1793, "class", "seg-btn " + ((selectedExpertDifficulty == "Expert I") ? "active" : ""));
				__builder.AddAttribute(1794, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleExpert("Expert I")));
				__builder.AddContent(1795, "I");
				__builder.CloseElement();
				__builder.AddMarkupContent(1796, "\n                                    ");
				__builder.OpenElement(1797, "button");
				__builder.AddAttribute(1798, "class", "seg-btn " + ((selectedExpertDifficulty == "Expert II") ? "active" : ""));
				__builder.AddAttribute(1799, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleExpert("Expert II")));
				__builder.AddContent(1800, "II");
				__builder.CloseElement();
				if (IsSkrullScenario)
				{
					__builder.OpenElement(1801, "button");
					__builder.AddAttribute(1802, "class", "seg-btn " + ((selectedExpertDifficulty == "Expert Skrull") ? "active" : ""));
					__builder.AddAttribute(1803, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleExpert("Expert Skrull")));
					__builder.AddContent(1804, "Skrull");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(1805, "\n\n                \n                ");
			__builder.OpenElement(1806, "div");
			__builder.AddAttribute(1807, "class", "start-row");
			__builder.OpenElement(1808, "button");
			__builder.AddAttribute(1809, "class", "start-game-btn");
			__builder.AddAttribute(1810, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)StartOnlineGame));
			__builder.AddAttribute(1811, "disabled", !CanStartCustom || isStartingGame);
			__builder.AddAttribute(1812, "style", "background:transparent;border:1px solid rgba(255,255,255,0.3)");
			__builder.AddMarkupContent(1813, "<span>Invite a friend</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(1814, "\n                    ");
			__builder.OpenElement(1815, "select");
			__builder.AddAttribute(1816, "class", "form-select d-inline-block w-auto ms-2");
			__builder.AddAttribute(1817, "value", BindConverter.FormatValue(onlineSeats));
			__builder.AddAttribute(1818, "onchange", EventCallback.Factory.CreateBinder(this, (int __value) =>
			{
				onlineSeats = __value;
			}, onlineSeats));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(1819, "option");
			__builder.AddAttribute(1820, "value", "2");
			__builder.AddContent(1821, "2 players");
			__builder.CloseElement();
			__builder.AddMarkupContent(1822, "\n                        ");
			__builder.OpenElement(1823, "option");
			__builder.AddAttribute(1824, "value", "3");
			__builder.AddContent(1825, "3 players");
			__builder.CloseElement();
			__builder.AddMarkupContent(1826, "\n                        ");
			__builder.OpenElement(1827, "option");
			__builder.AddAttribute(1828, "value", "4");
			__builder.AddContent(1829, "4 players");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(1830, "\n                    ");
			__builder.OpenElement(1831, "button");
			__builder.AddAttribute(1832, "class", "start-game-btn");
			__builder.AddAttribute(1833, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)StartCustomGame));
			__builder.AddAttribute(1834, "disabled", !CanStartCustom || isStartingGame);
			if (isStartingGame)
			{
				__builder.AddMarkupContent(1835, "<span>Starting...</span>");
			}
			else
			{
				__builder.AddMarkupContent(1836, "<span>Start Game</span>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(startGameError))
			{
				__builder.OpenElement(1837, "div");
				__builder.AddAttribute(1838, "class", "error-msg center");
				__builder.AddContent(1839, startGameError);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		if (showVillainModal)
		{
			__builder.OpenElement(1840, "div");
			__builder.AddAttribute(1841, "class", "modal-backdrop");
			__builder.AddAttribute(1842, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				showVillainModal = false;
			}));
			__builder.CloseElement();
			__builder.AddMarkupContent(1843, "\n    ");
			__builder.OpenElement(1844, "div");
			__builder.AddAttribute(1845, "class", "modal-panel");
			__builder.OpenElement(1846, "div");
			__builder.AddAttribute(1847, "class", "modal-header");
			__builder.AddMarkupContent(1848, "<h3>Select Villain</h3>\n            ");
			__builder.OpenElement(1849, "button");
			__builder.AddAttribute(1850, "class", "modal-close");
			__builder.AddAttribute(1851, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				showVillainModal = false;
			}));
			__builder.AddContent(1852, "×");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(1853, "\n        ");
			__builder.OpenElement(1854, "div");
			__builder.AddAttribute(1855, "class", "modal-body");
			__builder.OpenElement(1856, "input");
			__builder.AddAttribute(1857, "type", "text");
			__builder.AddAttribute(1858, "class", "modal-search");
			__builder.AddAttribute(1859, "placeholder", "Search villains...");
			__builder.AddAttribute(1860, "value", BindConverter.FormatValue(villainSearchTerm));
			__builder.AddAttribute(1861, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				villainSearchTerm = __value;
			}, villainSearchTerm));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(1862, "\n            ");
			__builder.OpenElement(1863, "div");
			__builder.AddAttribute(1864, "class", "modal-list");
			IOrderedEnumerable<SimpleVillain> orderedEnumerable = GetFilteredVillains().OrderBy((SimpleVillain v) => v.Name, StringComparer.CurrentCultureIgnoreCase);
			__builder.OpenElement(1865, "div");
			__builder.AddAttribute(1866, "class", "modal-category");
			foreach (SimpleVillain villain in orderedEnumerable)
			{
				__builder.OpenElement(1867, "button");
				__builder.AddAttribute(1868, "class", "modal-item " + ((selectedVillain == villain.Id) ? "selected" : ""));
				__builder.AddAttribute(1869, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					SelectVillain(villain.Id);
					showVillainModal = false;
				}));
				__builder.OpenElement(1870, "span");
				__builder.AddAttribute(1871, "class", "modal-item-name");
				NameplateSubjectDto nameplateSubjectDto = Plates.Villain(villain.Id);
				if (nameplateSubjectDto != null && nameplateSubjectDto.Tier > 0)
				{
					__builder.OpenComponent<HeroRing>(1872);
					__builder.AddComponentParameter(1873, "Tier", RuntimeHelpers.TypeCheck(nameplateSubjectDto.Tier));
					__builder.AddComponentParameter(1874, "Text", RuntimeHelpers.TypeCheck(NameplateTiers.Name(nameplateSubjectDto.Tier) + ": your nameplate tier here"));
					__builder.CloseComponent();
				}
				__builder.AddContent(1875, villain.Name);
				__builder.CloseElement();
				if (villain.DefaultModules.Any())
				{
					__builder.OpenElement(1876, "span");
					__builder.AddAttribute(1877, "class", "modal-item-detail");
					__builder.AddContent(1878, villain.DefaultModules.Count);
					__builder.AddContent(1879, " module");
					__builder.AddContent(1880, (villain.DefaultModules.Count > 1) ? "s" : "");
					__builder.AddContent(1881, " required");
					__builder.CloseElement();
				}
				if (villain.HasModuleChoice)
				{
					__builder.OpenElement(1882, "span");
					__builder.AddAttribute(1883, "class", "modal-item-detail");
					__builder.AddContent(1884, "Choose ");
					__builder.AddContent(1885, villain.RequiredModuleChoices(PlayerCount));
					__builder.AddContent(1886, " modular sets");
					__builder.CloseElement();
				}
				else if (villain.ExactModularCount > 0)
				{
					__builder.OpenElement(1887, "span");
					__builder.AddAttribute(1888, "class", "modal-item-detail");
					__builder.AddContent(1889, "Choose ");
					__builder.AddContent(1890, villain.ExactModularCount);
					__builder.AddContent(1891, " modular sets");
					__builder.CloseElement();
				}
				if (selectedVillain == villain.Id)
				{
					__builder.AddMarkupContent(1892, "<span class=\"item-check\">&#10003;</span>");
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (showModulesModal)
		{
			__builder.OpenElement(1893, "div");
			__builder.AddAttribute(1894, "class", "modal-backdrop");
			__builder.AddAttribute(1895, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				showModulesModal = false;
			}));
			__builder.CloseElement();
			__builder.AddMarkupContent(1896, "\n    ");
			__builder.OpenElement(1897, "div");
			__builder.AddAttribute(1898, "class", "modal-panel modal-wide");
			__builder.OpenElement(1899, "div");
			__builder.AddAttribute(1900, "class", "modal-header");
			__builder.AddMarkupContent(1901, "<h3>Modular Sets</h3>\n            ");
			__builder.OpenElement(1902, "span");
			__builder.AddAttribute(1903, "class", "modal-count");
			__builder.AddContent(1904, selectedModules.Count);
			__builder.AddContent(1905, " / 7");
			__builder.CloseElement();
			__builder.AddMarkupContent(1906, "\n            ");
			__builder.OpenElement(1907, "button");
			__builder.AddAttribute(1908, "class", "modal-close");
			__builder.AddAttribute(1909, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				showModulesModal = false;
			}));
			__builder.AddContent(1910, "×");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(1911, "\n        ");
			__builder.OpenElement(1912, "div");
			__builder.AddAttribute(1913, "class", "modal-body");
			__builder.OpenElement(1914, "input");
			__builder.AddAttribute(1915, "type", "text");
			__builder.AddAttribute(1916, "class", "modal-search");
			__builder.AddAttribute(1917, "placeholder", "Search modules...");
			__builder.AddAttribute(1918, "value", BindConverter.FormatValue(moduleSearchTerm));
			__builder.AddAttribute(1919, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				moduleSearchTerm = __value;
			}, moduleSearchTerm));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(1920, "\n            ");
			__builder.OpenElement(1921, "div");
			__builder.AddAttribute(1922, "class", "nemesis-toggle");
			__builder.OpenElement(1923, "label");
			__builder.AddAttribute(1924, "class", "toggle-label");
			__builder.OpenElement(1925, "input");
			__builder.AddAttribute(1926, "type", "checkbox");
			__builder.AddAttribute(1927, "checked", BindConverter.FormatValue(showNemesisSets));
			__builder.AddAttribute(1928, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
			{
				showNemesisSets = __value;
			}, showNemesisSets));
			__builder.SetUpdatesAttributeName("checked");
			__builder.CloseElement();
			__builder.AddMarkupContent(1929, "\n                    <span class=\"toggle-slider\"></span>\n                    ");
			__builder.AddMarkupContent(1930, "<span class=\"toggle-text\">Show Nemesis Sets</span>");
			__builder.CloseElement();
			__builder.CloseElement();
			if (selectedModules.Count >= 7)
			{
				__builder.AddMarkupContent(1931, "<div class=\"module-limit-msg\">Maximum 7 modules reached</div>");
			}
			__builder.OpenElement(1932, "div");
			__builder.AddAttribute(1933, "class", "modal-list");
			SimpleVillain simpleVillain2 = villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
			List<string> requiredModuleIds = (simpleVillain2?.DefaultModules ?? new List<string>()).Concat(simpleVillain2?.SetAsideModules ?? new List<string>()).ToList();
			List<SimpleModule> list = (from m in GetFilteredModules()
				where requiredModuleIds.Contains(m.Id)
				select m).ToList();
			List<string> choicePool = simpleVillain2?.ModuleChoicePool ?? new List<string>();
			int num28 = simpleVillain2?.RequiredModuleChoices(PlayerCount) ?? 0;
			List<SimpleModule> choiceModules = ((num28 > 0) ? (from m in GetFilteredModules()
				where choicePool.Contains(m.Id) && !requiredModuleIds.Contains(m.Id)
				select m).ToList() : new List<SimpleModule>());
			List<SimpleModule> list2 = (from m in GetFilteredModules()
				where !requiredModuleIds.Contains(m.Id) && choiceModules.All((SimpleModule c) => c.Id != m.Id)
				select m).ToList();
			int num29 = selectedModules.Count((string m) => choicePool.Contains(m));
			if (list.Any())
			{
				__builder.OpenElement(1934, "div");
				__builder.AddAttribute(1935, "class", "modal-category");
				__builder.OpenElement(1936, "div");
				__builder.AddAttribute(1937, "class", "category-label");
				__builder.AddContent(1938, "Required for ");
				__builder.AddContent(1939, simpleVillain2?.Name ?? "Villain");
				__builder.CloseElement();
				foreach (SimpleModule item5 in list)
				{
					bool flag = simpleVillain2 != null && simpleVillain2.SetAsideModules?.Contains(item5.Id) == true;
					__builder.OpenElement(1940, "div");
					__builder.AddAttribute(1941, "class", "modal-item selected required");
					__builder.OpenElement(1942, "span");
					__builder.AddAttribute(1943, "class", "modal-item-name");
					__builder.AddContent(1944, item5.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(1945, "\n                                ");
					__builder.OpenElement(1946, "span");
					__builder.AddAttribute(1947, "class", "required-badge");
					__builder.AddContent(1948, flag ? "Set Aside" : "Required");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (num28 > 0 && choiceModules.Any())
			{
				__builder.OpenElement(1949, "div");
				__builder.AddAttribute(1950, "class", "modal-category");
				__builder.OpenElement(1951, "div");
				__builder.AddAttribute(1952, "class", "category-label " + ((num29 < num28) ? "choice-incomplete" : ""));
				__builder.AddMarkupContent(1953, "\n                            Choose ");
				__builder.AddContent(1954, num28);
				__builder.AddContent(1955, " for ");
				__builder.AddContent(1956, simpleVillain2?.Name ?? "Villain");
				__builder.AddContent(1957, " (");
				__builder.AddContent(1958, num29);
				__builder.AddContent(1959, "/");
				__builder.AddContent(1960, num28);
				__builder.AddMarkupContent(1961, " selected)\n                        ");
				__builder.CloseElement();
				foreach (SimpleModule module in choiceModules)
				{
					bool flag2 = selectedModules.Contains(module.Id);
					bool flag3 = !flag2 && (selectedModules.Count >= 7 || num29 >= num28);
					__builder.OpenElement(1962, "button");
					__builder.AddAttribute(1963, "class", "modal-item " + (flag2 ? "selected" : "") + " " + (flag3 ? "disabled" : ""));
					__builder.AddAttribute(1964, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						ToggleModule(module.Id);
					}));
					__builder.AddAttribute(1965, "disabled", flag3);
					__builder.OpenElement(1966, "span");
					__builder.AddAttribute(1967, "class", "modal-item-name");
					__builder.AddContent(1968, module.Name);
					__builder.CloseElement();
					if (flag2)
					{
						__builder.AddMarkupContent(1969, "<span class=\"item-check\">&#10003;</span>");
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (list2.Any())
			{
				__builder.OpenElement(1970, "div");
				__builder.AddAttribute(1971, "class", "modal-category");
				__builder.AddMarkupContent(1972, "<div class=\"category-label\">Optional</div>");
				foreach (SimpleModule module2 in list2)
				{
					bool flag4 = selectedModules.Contains(module2.Id);
					bool flag5 = !flag4 && selectedModules.Count >= 7;
					__builder.OpenElement(1973, "button");
					__builder.AddAttribute(1974, "class", "modal-item " + (flag4 ? "selected" : "") + " " + (flag5 ? "disabled" : ""));
					__builder.AddAttribute(1975, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						ToggleModule(module2.Id);
					}));
					__builder.AddAttribute(1976, "disabled", flag5);
					__builder.OpenElement(1977, "span");
					__builder.AddAttribute(1978, "class", "modal-item-name");
					__builder.AddContent(1979, module2.Name);
					__builder.CloseElement();
					if (module2.IsNemesis)
					{
						__builder.AddMarkupContent(1980, "<span class=\"nemesis-badge\">Nemesis</span>");
					}
					if (flag4)
					{
						__builder.AddMarkupContent(1981, "<span class=\"item-check\">&#10003;</span>");
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(1982, "\n        ");
			__builder.OpenElement(1983, "div");
			__builder.AddAttribute(1984, "class", "modal-footer");
			__builder.OpenElement(1985, "button");
			__builder.AddAttribute(1986, "class", "footer-btn");
			__builder.AddAttribute(1987, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ClearNonDefaultModules));
			__builder.AddContent(1988, "Clear Optional");
			__builder.CloseElement();
			__builder.AddMarkupContent(1989, "\n            ");
			__builder.OpenElement(1990, "button");
			__builder.AddAttribute(1991, "class", "footer-btn primary");
			__builder.AddAttribute(1992, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				showModulesModal = false;
			}));
			__builder.AddContent(1993, "Done (");
			__builder.AddContent(1994, selectedModules.Count);
			__builder.AddContent(1995, ")");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(1996, "<style>\n    .play-page {\n        min-height: 100vh;\n        background: #000000;\n        color: #ffffff;\n        font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', 'Segoe UI', Roboto, sans-serif;\n        -webkit-font-smoothing: antialiased;\n        -moz-osx-font-smoothing: grayscale;\n    }\n\n    .category-label.choice-incomplete {\n        color: #f0b429;\n    }\n\n    .page-content {\n        max-width: 960px;\n        margin: 0 auto;\n        padding: 4rem 2rem;\n    }\n\n    /* Header */\n    .page-header {\n        text-align: center;\n        margin-bottom: 4rem;\n    }\n\n    .brand-badge {\n        display: inline-block;\n        font-size: 0.7rem;\n        font-weight: 600;\n        letter-spacing: 0.2em;\n        color: #86868b;\n        margin-bottom: 1rem;\n    }\n\n    .page-header h1 {\n        font-size: 3.5rem;\n        font-weight: 700;\n        letter-spacing: -0.02em;\n        margin: 0 0 0.5rem;\n        background: linear-gradient(180deg, #ffffff 0%, #a1a1a6 100%);\n        -webkit-background-clip: text;\n        -webkit-text-fill-color: transparent;\n        background-clip: text;\n    }\n\n    .page-header .subtitle {\n        font-size: 1.25rem;\n        color: #86868b;\n        margin: 0 0 2rem;\n        font-weight: 400;\n    }\n\n    /* Progress Pill */\n    .progress-pill {\n        display: inline-flex;\n        align-items: center;\n        gap: 0.75rem;\n        padding: 0.75rem 1.25rem;\n        background: rgba(255, 255, 255, 0.05);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 100px;\n    }\n\n    .star-icon {\n        color: #fbbf24;\n        font-size: 1.1rem;\n    }\n\n    .progress-text {\n        font-size: 0.9rem;\n        color: #f5f5f7;\n        font-weight: 500;\n    }\n\n    .progress-ring {\n        position: relative;\n        width: 36px;\n        height: 36px;\n    }\n\n    .progress-ring svg {\n        transform: rotate(-90deg);\n        width: 100%;\n        height: 100%;\n    }\n\n    .ring-bg {\n        fill: none;\n        stroke: rgba(255, 255, 255, 0.1);\n        stroke-width: 3;\n    }\n\n    .ring-fill {\n        fill: none;\n        stroke: #fbbf24;\n        stroke-width: 3;\n        stroke-linecap: round;\n        transition: stroke-dasharray 0.5s ease;\n    }\n\n    .ring-percent {\n        position: absolute;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%);\n        font-size: 0.55rem;\n        font-weight: 600;\n        color: #f5f5f7;\n    }\n\n    /* Cycles Grid */\n    .cycles-grid {\n        display: grid;\n        grid-template-columns: repeat(2, 1fr);\n        gap: 1.5rem;\n    }\n\n    /* Cycle Card */\n    .cycle-card {\n        position: relative;\n        background: rgba(255, 255, 255, 0.03);\n        backdrop-filter: blur(40px);\n        -webkit-backdrop-filter: blur(40px);\n        border: 1px solid rgba(255, 255, 255, 0.08);\n        border-radius: 24px;\n        overflow: hidden;\n        cursor: pointer;\n        transition: transform 0.4s cubic-bezier(0.25, 0.46, 0.45, 0.94),\n                    border-color 0.3s ease,\n                    box-shadow 0.4s ease;\n    }\n\n    .cycle-card:hover {\n        transform: scale(1.02) translateY(-4px);\n        border-color: rgba(255, 255, 255, 0.15);\n    }\n\n    .cycle-card:active {\n        transform: scale(0.99);\n    }\n\n    .cycle-card.active {\n        border-color: rgba(94, 209, 207, 0.4);\n        box-shadow: 0 0 30px rgba(94, 209, 207, 0.1);\n    }\n\n    .card-glow {\n        position: absolute;\n        top: -50%;\n        left: -50%;\n        width: 200%;\n        height: 200%;\n        opacity: 0;\n        transition: opacity 0.5s ease;\n        pointer-events: none;\n    }\n\n    .cycle1-glow {\n        background: radial-gradient(circle at center, rgba(59, 130, 246, 0.15) 0%, transparent 50%);\n    }\n\n    .cycle2-glow {\n        background: radial-gradient(circle at center, rgba(239, 68, 68, 0.15) 0%, transparent 50%);\n    }\n\n    .cycle3-glow {\n        background: radial-gradient(circle at center, rgba(191, 90, 242, 0.15) 0%, transparent 50%);\n    }\n\n    .cycle4-glow {\n        background: radial-gradient(circle at center, rgba(255, 159, 10, 0.15) 0%, transparent 50%);\n    }\n\n    .cycle5-glow {\n        background: radial-gradient(circle at center, rgba(255, 69, 58, 0.15) 0%, transparent 50%);\n    }\n\n    .cycle6-glow {\n        background: radial-gradient(circle at center, rgba(250, 204, 21, 0.15) 0%, transparent 50%);\n    }\n\n    .cycle7-glow {\n        background: radial-gradient(circle at center, rgba(34, 197, 94, 0.15) 0%, transparent 50%);\n    }\n\n    .cycle8-glow {\n        background: radial-gradient(circle at center, rgba(168, 85, 247, 0.15) 0%, transparent 50%);\n    }\n\n    .cycle9-glow {\n        background: radial-gradient(circle at center, rgba(56, 189, 248, 0.15) 0%, transparent 50%);\n    }\n\n    .cycle10-glow {\n        background: radial-gradient(circle at center, rgba(244, 114, 182, 0.15) 0%, transparent 50%);\n    }\n\n    .cycle11-glow {\n        background: radial-gradient(circle at center, rgba(139, 92, 246, 0.15) 0%, transparent 50%);\n    }\n\n    .custom-glow {\n        background: radial-gradient(circle at center, rgba(94, 209, 207, 0.15) 0%, transparent 50%);\n    }\n\n    .league-glow {\n        background: radial-gradient(circle at center, rgba(251, 191, 36, 0.15) 0%, transparent 50%);\n    }\n    .cycle-badge.league {\n        background: rgba(251, 191, 36, 0.18);\n        color: #fbbf24;\n    }\n\n    .cycle-card:hover .card-glow {\n        opacity: 1;\n    }\n\n    /* Alpha tester recruitment banner — small, warm, sits between header and daily panel. */\n    .alpha-banner {\n        display: flex;\n        align-items: center;\n        gap: 0.85rem;\n        padding: 0.85rem 1.25rem;\n        margin-bottom: 1.5rem;\n        background: linear-gradient(135deg, rgba(255, 159, 10, 0.12), rgba(255, 198, 99, 0.06));\n        border: 1px solid rgba(255, 159, 10, 0.28);\n        border-radius: 14px;\n    }\n    .alpha-icon {\n        font-size: 1.5rem;\n        flex-shrink: 0;\n    }\n    .alpha-text {\n        font-size: 0.92rem;\n        line-height: 1.45;\n        color: #d1d1d6;\n    }\n    .alpha-text strong {\n        color: #ffd60a;\n        font-weight: 600;\n        margin-right: 0.35rem;\n    }\n    .alpha-handle {\n        background: rgba(255, 255, 255, 0.08);\n        border: 1px solid rgba(255, 255, 255, 0.12);\n        padding: 0.1rem 0.45rem;\n        border-radius: 6px;\n        font-family: 'SF Mono', Menlo, Consolas, monospace;\n        font-size: 0.88rem;\n        color: #fff;\n        white-space: nowrap;\n        user-select: all;\n    }\n\n    /* \"Coming Soon\" treatment for disabled cards: dim, no hover lift, no cursor pointer. */\n    .cycle-card.coming-soon {\n        cursor: default;\n        opacity: 0.65;\n    }\n    .cycle-card.coming-soon:hover {\n        transform: none;\n        border-color: rgba(255, 255, 255, 0.08);\n        box-shadow: none;\n    }\n    .cycle-card.coming-soon:hover .card-glow {\n        opacity: 0;\n    }\n    .coming-soon-pill {\n        font-size: 0.7rem;\n        font-weight: 600;\n        letter-spacing: 0.08em;\n        text-transform: uppercase;\n        padding: 0.25rem 0.65rem;\n        border-radius: 999px;\n        background: rgba(255, 214, 10, 0.15);\n        color: #ffd60a;\n        border: 1px solid rgba(255, 214, 10, 0.3);\n    }\n\n    .card-content {\n        position: relative;\n        padding: 2rem;\n        z-index: 1;\n    }\n\n    .card-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 1.5rem;\n    }\n\n    .cycle-badge {\n        display: inline-flex;\n        align-items: center;\n        gap: 0.5rem;\n        padding: 0.4rem 0.8rem;\n        background: rgba(59, 130, 246, 0.15);\n        border: 1px solid rgba(59, 130, 246, 0.3);\n        border-radius: 100px;\n        font-size: 0.75rem;\n        font-weight: 600;\n        color: #60a5fa;\n    }\n\n    .cycle-badge.cycle2 {\n        background: rgba(239, 68, 68, 0.15);\n        border-color: rgba(239, 68, 68, 0.3);\n        color: #f87171;\n    }\n\n    .cycle-badge.cycle3 {\n        background: rgba(191, 90, 242, 0.15);\n        border-color: rgba(191, 90, 242, 0.3);\n        color: #bf5af2;\n    }\n\n    .cycle-badge.cycle4 {\n        background: rgba(255, 159, 10, 0.15);\n        border-color: rgba(255, 159, 10, 0.3);\n        color: #ff9f0a;\n    }\n\n    .cycle-badge.cycle5 {\n        background: rgba(255, 69, 58, 0.15);\n        border-color: rgba(255, 69, 58, 0.3);\n        color: #ff453a;\n    }\n\n    .cycle-badge.cycle6 {\n        background: rgba(250, 204, 21, 0.15);\n        border-color: rgba(250, 204, 21, 0.3);\n        color: #facc15;\n    }\n\n    .cycle-badge.cycle7 {\n        background: rgba(34, 197, 94, 0.15);\n        border-color: rgba(34, 197, 94, 0.3);\n        color: #4ade80;\n    }\n\n    .cycle-badge.cycle8 {\n        background: rgba(168, 85, 247, 0.15);\n        border-color: rgba(168, 85, 247, 0.3);\n        color: #c084fc;\n    }\n\n    .cycle-badge.cycle9 {\n        background: rgba(56, 189, 248, 0.15);\n        border-color: rgba(56, 189, 248, 0.3);\n        color: #38bdf8;\n    }\n\n    .cycle-badge.cycle10 {\n        background: rgba(244, 114, 182, 0.15);\n        border-color: rgba(244, 114, 182, 0.3);\n        color: #f472b6;\n    }\n\n    .cycle-badge.cycle11 {\n        background: rgba(139, 92, 246, 0.15);\n        border-color: rgba(139, 92, 246, 0.3);\n        color: #a78bfa;\n    }\n\n    .cycle-badge.custom {\n        background: rgba(94, 209, 207, 0.15);\n        border-color: rgba(94, 209, 207, 0.3);\n        color: #5ed1cf;\n    }\n\n    .badge-icon {\n        font-size: 0.9rem;\n    }\n\n    .completion-indicator {\n        display: flex;\n        align-items: center;\n        gap: 0.35rem;\n        font-size: 0.8rem;\n        color: #86868b;\n        font-weight: 500;\n    }\n\n    .check-icon {\n        color: #34d399;\n        font-size: 0.9rem;\n    }\n\n    .tier-pill {\n        font-size: 0.6rem;\n        font-weight: 700;\n        letter-spacing: 0.08em;\n        padding: 0.2rem 0.5rem;\n        border-radius: 100px;\n        text-transform: uppercase;\n    }\n    .tier-pill.tier-bronze    { background: rgba(205, 127,  50, 0.15); color: #d18a3a; }\n    .tier-pill.tier-silver    { background: rgba(192, 192, 192, 0.15); color: #d0d0d0; }\n    .tier-pill.tier-gold      { background: rgba(255, 215,   0, 0.15); color: #ffd700; }\n    .tier-pill.tier-legendary { background: rgba(244, 114, 182, 0.20); color: #f472b6; }\n    .tier-pill.tier-none      { background: rgba(142, 142, 147, 0.15); color: #aeaeb2; }\n\n    .cycle-card h2 {\n        font-size: 1.75rem;\n        font-weight: 600;\n        letter-spacing: -0.01em;\n        margin: 0 0 0.75rem;\n        color: #f5f5f7;\n    }\n\n    .card-description {\n        font-size: 0.95rem;\n        line-height: 1.5;\n        color: #86868b;\n        margin: 0 0 1.5rem;\n    }\n\n    /* Progress Bar */\n    .progress-bar {\n        height: 4px;\n        background: rgba(255, 255, 255, 0.08);\n        border-radius: 2px;\n        overflow: hidden;\n        margin-bottom: 1.5rem;\n    }\n\n    .progress-fill {\n        height: 100%;\n        background: linear-gradient(90deg, #3b82f6, #60a5fa);\n        border-radius: 2px;\n        transition: width 0.6s cubic-bezier(0.25, 0.46, 0.45, 0.94);\n    }\n\n    .progress-fill.cycle2 {\n        background: linear-gradient(90deg, #ef4444, #f87171);\n    }\n\n    .progress-fill.cycle3 {\n        background: linear-gradient(90deg, #bf5af2, #da8fff);\n    }\n\n    .progress-fill.cycle4 {\n        background: linear-gradient(90deg, #ff9f0a, #ffd60a);\n    }\n\n    .progress-fill.cycle5 {\n        background: linear-gradient(90deg, #ff453a, #ff6961);\n    }\n\n    .progress-fill.cycle6 {\n        background: linear-gradient(90deg, #facc15, #fde68a);\n    }\n\n    .progress-fill.cycle7 {\n        background: linear-gradient(90deg, #22c55e, #4ade80);\n    }\n\n    .progress-fill.cycle8 {\n        background: linear-gradient(90deg, #a855f7, #c084fc);\n    }\n\n    .progress-fill.cycle9 {\n        background: linear-gradient(90deg, #38bdf8, #7dd3fc);\n    }\n\n    .progress-fill.cycle10 {\n        background: linear-gradient(90deg, #f472b6, #fb7185);\n    }\n\n    .progress-fill.cycle11 {\n        background: linear-gradient(90deg, #a78bfa, #c4b5fd);\n    }\n\n    .header-actions {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        gap: 1rem;\n        flex-wrap: wrap;\n    }\n\n    .trophy-link {\n        display: inline-flex;\n        align-items: center;\n        gap: 0.5rem;\n        padding: 0.55rem 1.1rem;\n        background: rgba(255, 214, 10, 0.12);\n        border: 1px solid rgba(255, 214, 10, 0.3);\n        border-radius: 100px;\n        color: #ffd60a;\n        font-size: 0.85rem;\n        font-weight: 600;\n        cursor: pointer;\n        transition: all 0.2s;\n    }\n\n    .trophy-link:hover {\n        background: rgba(255, 214, 10, 0.18);\n        transform: translateY(-1px);\n    }\n\n    .trophy-icon {\n        font-size: 1rem;\n    }\n\n    /* Daily Challenge Panel */\n    .daily-panel {\n        background: linear-gradient(135deg, rgba(56, 189, 248, 0.1), rgba(168, 85, 247, 0.05));\n        border: 1px solid rgba(56, 189, 248, 0.25);\n        border-radius: 20px;\n        padding: 1.5rem;\n        margin-bottom: 2rem;\n        position: relative;\n        overflow: hidden;\n        animation: slide-in 0.4s ease-out;\n    }\n\n    .daily-panel::before {\n        content: \"\";\n        position: absolute;\n        top: -40px;\n        right: -40px;\n        width: 200px;\n        height: 200px;\n        background: radial-gradient(circle, rgba(56, 189, 248, 0.18) 0%, transparent 65%);\n        pointer-events: none;\n    }\n\n    /* Weekly variant: warmer accent so it reads as a sibling, not a duplicate. */\n    .daily-panel.weekly-panel {\n        background: linear-gradient(135deg, rgba(251, 146, 60, 0.1), rgba(244, 63, 94, 0.05));\n        border-color: rgba(251, 146, 60, 0.25);\n    }\n\n    .daily-panel.weekly-panel::before {\n        background: radial-gradient(circle, rgba(251, 146, 60, 0.18) 0%, transparent 65%);\n    }\n\n    .daily-panel.completed {\n        background: linear-gradient(135deg, rgba(52, 199, 89, 0.1), rgba(94, 209, 207, 0.05));\n        border-color: rgba(52, 199, 89, 0.3);\n    }\n\n    .daily-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 1rem;\n        position: relative;\n        z-index: 1;\n    }\n\n    .daily-label {\n        display: flex;\n        align-items: center;\n        gap: 0.75rem;\n    }\n\n    /* Admin-only prev/next navigation on the daily & weekly panels */\n    .daily-admin-nav {\n        display: flex;\n        align-items: center;\n        gap: 0.35rem;\n    }\n\n    .daily-nav-btn {\n        background: rgba(255, 255, 255, 0.06);\n        border: 1px solid rgba(255, 255, 255, 0.15);\n        color: #cbd5e1;\n        border-radius: 8px;\n        padding: 0.3rem 0.6rem;\n        font-size: 0.8rem;\n        line-height: 1;\n        cursor: pointer;\n        transition: background 0.15s, color 0.15s;\n    }\n\n    .daily-nav-btn:hover:not(:disabled) {\n        background: rgba(56, 189, 248, 0.15);\n        color: #38bdf8;\n    }\n\n    .daily-nav-btn:disabled {\n        opacity: 0.4;\n        cursor: default;\n    }\n\n    .daily-nav-btn.today {\n        font-weight: 600;\n        text-transform: uppercase;\n        font-size: 0.68rem;\n        letter-spacing: 0.08em;\n    }\n\n    .daily-icon {\n        font-size: 1.5rem;\n    }\n\n    .daily-eyebrow {\n        display: block;\n        font-size: 0.7rem;\n        font-weight: 600;\n        letter-spacing: 0.15em;\n        color: #38bdf8;\n        text-transform: uppercase;\n    }\n\n    .daily-date {\n        display: block;\n        font-size: 0.85rem;\n        color: #86868b;\n    }\n\n    .daily-body {\n        position: relative;\n        z-index: 1;\n        margin-bottom: 1.25rem;\n    }\n\n    .daily-name {\n        font-size: 1.5rem;\n        font-weight: 700;\n        margin: 0 0 0.5rem;\n        color: #fff;\n        background: linear-gradient(180deg, #fff 0%, #cbd5e1 100%);\n        -webkit-background-clip: text;\n        -webkit-text-fill-color: transparent;\n        background-clip: text;\n    }\n\n    .daily-matchup {\n        font-size: 0.95rem;\n        color: #cbd5e1;\n        margin: 0 0 0.5rem;\n    }\n\n    .daily-module {\n        font-weight: 600;\n        color: #38bdf8;\n    }\n\n    .daily-notes {\n        font-size: 0.85rem;\n        color: #86868b;\n        margin: 0 0 1rem;\n        line-height: 1.5;\n        font-style: italic;\n    }\n\n    .daily-meta {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 0.5rem;\n    }\n\n    .daily-tag {\n        font-size: 0.7rem;\n        padding: 0.25rem 0.6rem;\n        border-radius: 6px;\n        font-weight: 500;\n        background: rgba(255, 255, 255, 0.05);\n        border: 1px solid rgba(255, 255, 255, 0.08);\n        color: #cbd5e1;\n    }\n\n    .daily-tag.difficulty {\n        background: rgba(255, 159, 10, 0.12);\n        border-color: rgba(255, 159, 10, 0.25);\n        color: #ffb347;\n    }\n\n    .daily-tag.cycle {\n        background: rgba(56, 189, 248, 0.12);\n        border-color: rgba(56, 189, 248, 0.25);\n        color: #38bdf8;\n    }\n\n    .daily-actions {\n        display: flex;\n        gap: 0.75rem;\n        align-items: center;\n        position: relative;\n        z-index: 1;\n    }\n\n    .btn-daily {\n        flex: 1;\n        padding: 0.85rem 1.5rem;\n        background: linear-gradient(135deg, #38bdf8, #818cf8);\n        border: none;\n        border-radius: 12px;\n        color: #fff;\n        font-size: 1rem;\n        font-weight: 600;\n        cursor: pointer;\n        transition: transform 0.15s, box-shadow 0.15s;\n    }\n\n    .btn-daily:hover:not(:disabled) {\n        transform: translateY(-1px);\n        box-shadow: 0 8px 24px rgba(56, 189, 248, 0.25);\n    }\n\n    .btn-daily:disabled {\n        opacity: 0.5;\n        cursor: not-allowed;\n    }\n\n    .btn-daily.ghost {\n        flex: 0 1 auto;\n        background: rgba(255, 255, 255, 0.08);\n        color: #fff;\n    }\n\n    .btn-daily.ghost:hover:not(:disabled) {\n        background: rgba(255, 255, 255, 0.12);\n        box-shadow: none;\n    }\n\n    .btn-daily.ghost.share {\n        flex: 0 0 auto;\n        min-width: 110px;\n    }\n\n    .daily-complete {\n        flex: 1;\n        padding: 0.85rem 1.5rem;\n        background: rgba(52, 199, 89, 0.12);\n        color: #34c759;\n        border: 1px solid rgba(52, 199, 89, 0.3);\n        border-radius: 12px;\n        font-weight: 600;\n        text-align: center;\n    }\n\n    .daily-launch {\n        display: flex;\n        gap: 0.6rem;\n        align-items: center;\n        flex-wrap: wrap;\n        position: relative;\n        z-index: 1;\n    }\n\n    .daily-deck-input,\n    .daily-diff-select {\n        padding: 0.7rem 0.9rem;\n        background: rgba(255, 255, 255, 0.06);\n        border: 1px solid rgba(255, 255, 255, 0.15);\n        border-radius: 10px;\n        color: #fff;\n        font-size: 0.95rem;\n        font-family: inherit;\n    }\n\n    /* OS-rendered dropdown popup ignores the parent select's dark background, so\n       option items render white-on-white. Force readable colors here. */\n    .daily-diff-select option {\n        background: #1f2937;\n        color: #fff;\n    }\n\n    .daily-deck-input { flex: 1 1 180px; min-width: 0; }\n\n    .daily-diff-label {\n        display: inline-flex;\n        align-items: center;\n        gap: 0.4rem;\n        color: rgba(255, 255, 255, 0.75);\n        font-size: 0.85rem;\n        font-weight: 500;\n    }\n\n    .daily-diff-label .daily-diff-select { padding: 0.55rem 0.7rem; }\n\n    .daily-deck-input:focus,\n    .daily-diff-select:focus {\n        outline: none;\n        border-color: rgba(56, 189, 248, 0.5);\n        background: rgba(255, 255, 255, 0.1);\n    }\n\n    .daily-launch .btn-daily { flex: 0 0 auto; min-width: 100px; }\n    .daily-launch .btn-daily.ghost.share { flex: 0 0 auto; }\n\n    .daily-error {\n        margin-top: 0.6rem;\n        padding: 0.6rem 0.85rem;\n        background: rgba(239, 68, 68, 0.12);\n        border: 1px solid rgba(239, 68, 68, 0.3);\n        border-radius: 8px;\n        color: #fca5a5;\n        font-size: 0.9rem;\n    }\n\n    @media (max-width: 600px) {\n        .daily-actions { flex-direction: column; }\n        .btn-daily, .daily-complete, .btn-daily.ghost { width: 100%; }\n        .daily-header { flex-direction: column; align-items: flex-start; gap: 0.5rem; }\n        .daily-launch { flex-direction: column; align-items: stretch; }\n        .daily-launch .btn-daily { width: 100%; }\n        .daily-deck-input, .daily-diff-select { width: 100%; }\n    }\n\n    @keyframes slide-in {\n        from { opacity: 0; transform: translateY(-8px); }\n        to { opacity: 1; transform: translateY(0); }\n    }\n\n    /* Hero Tags */\n    .hero-tags {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 0.5rem;\n        margin-bottom: 1.5rem;\n    }\n\n    .hero-tags span {\n        padding: 0.35rem 0.75rem;\n        background: rgba(255, 255, 255, 0.05);\n        border: 1px solid rgba(255, 255, 255, 0.08);\n        border-radius: 8px;\n        font-size: 0.75rem;\n        color: #a1a1a6;\n        font-weight: 500;\n    }\n\n    /* Card Footer */\n    .card-footer {\n        display: flex;\n        justify-content: flex-end;\n    }\n\n    .arrow-icon {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        width: 36px;\n        height: 36px;\n        background: rgba(255, 255, 255, 0.08);\n        border-radius: 50%;\n        font-size: 1.1rem;\n        color: #86868b;\n        transition: all 0.3s ease;\n    }\n\n    .cycle-card:hover .arrow-icon {\n        background: rgba(255, 255, 255, 0.12);\n        color: #f5f5f7;\n        transform: translateX(4px);\n    }\n\n    /* ===== Custom Setup Panel ===== */\n    .custom-setup {\n        margin-top: 2rem;\n        background: rgba(255, 255, 255, 0.03);\n        border: 1px solid rgba(255, 255, 255, 0.08);\n        border-radius: 24px;\n        padding: 2rem;\n        animation: slideDown 0.3s ease-out;\n    }\n\n    @keyframes slideDown {\n        from {\n            opacity: 0;\n            transform: translateY(-12px);\n        }\n        to {\n            opacity: 1;\n            transform: none;\n        }\n    }\n\n    .setup-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 2rem;\n        padding-bottom: 1rem;\n        border-bottom: 1px solid rgba(255, 255, 255, 0.08);\n    }\n\n    .setup-header h2 {\n        font-size: 1.5rem;\n        font-weight: 600;\n        color: #f5f5f7;\n        margin: 0;\n    }\n\n    .close-setup {\n        background: none;\n        border: none;\n        color: #86868b;\n        font-size: 1.5rem;\n        cursor: pointer;\n        padding: 4px 8px;\n        border-radius: 8px;\n        transition: all 0.15s;\n    }\n\n    .close-setup:hover {\n        color: #f5f5f7;\n        background: rgba(255, 255, 255, 0.08);\n    }\n\n    .setup-grid {\n        display: grid;\n        grid-template-columns: 1fr 1fr;\n        gap: 1.5rem;\n        margin-bottom: 2rem;\n    }\n\n    .setup-group {\n        display: flex;\n        flex-direction: column;\n        gap: 0.75rem;\n    }\n\n    .setup-label {\n        font-size: 0.8rem;\n        font-weight: 600;\n        color: #86868b;\n        text-transform: uppercase;\n        letter-spacing: 0.08em;\n    }\n\n    .import-row {\n        display: flex;\n        gap: 8px;\n    }\n\n    /* Multi-handed solo: hero count + one deck slot per extra hero */\n    .player-count-row {\n        display: flex;\n        gap: 8px;\n    }\n\n    .player-count-btn {\n        flex: 1;\n        background: rgba(255, 255, 255, 0.06);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 10px;\n        padding: 10px 0;\n        color: #f5f5f7;\n        font-size: 0.95rem;\n        font-weight: 600;\n        font-family: inherit;\n        cursor: pointer;\n        transition: background 0.2s, border-color 0.2s;\n    }\n\n    .player-count-btn:hover {\n        background: rgba(255, 255, 255, 0.1);\n    }\n\n    .player-count-btn.selected {\n        background: rgba(94, 209, 207, 0.16);\n        border-color: rgba(94, 209, 207, 0.5);\n        color: #5ed1cf;\n    }\n\n    .extra-seat {\n        margin-top: 12px;\n        padding-top: 12px;\n        border-top: 1px solid rgba(255, 255, 255, 0.07);\n        display: flex;\n        flex-direction: column;\n        gap: 8px;\n    }\n\n    .extra-seat-label {\n        font-size: 0.72rem;\n        font-weight: 600;\n        color: #86868b;\n        text-transform: uppercase;\n        letter-spacing: 0.08em;\n    }\n\n    .setup-input {\n        flex: 1;\n        background: rgba(255, 255, 255, 0.06);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 10px;\n        padding: 10px 14px;\n        color: #f5f5f7;\n        font-size: 0.9rem;\n        font-family: inherit;\n        outline: none;\n        transition: border-color 0.2s;\n    }\n\n    .setup-input:focus {\n        border-color: rgba(94, 209, 207, 0.4);\n    }\n\n    .setup-input::placeholder {\n        color: rgba(255, 255, 255, 0.25);\n    }\n\n    .setup-btn {\n        background: rgba(255, 255, 255, 0.08);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 10px;\n        padding: 10px 18px;\n        color: #f5f5f7;\n        font-size: 0.9rem;\n        font-weight: 500;\n        cursor: pointer;\n        transition: all 0.15s;\n        white-space: nowrap;\n    }\n\n    .setup-btn:hover:not(:disabled) {\n        background: rgba(255, 255, 255, 0.12);\n    }\n\n    .setup-btn:disabled {\n        opacity: 0.4;\n        cursor: not-allowed;\n    }\n\n    .add-btn {\n        background: rgba(255, 255, 255, 0.06);\n        border: 1px dashed rgba(255, 255, 255, 0.15);\n        border-radius: 10px;\n        padding: 12px 18px;\n        color: #86868b;\n        font-size: 0.9rem;\n        font-weight: 500;\n        cursor: pointer;\n        transition: all 0.15s;\n        text-align: left;\n    }\n\n    .add-btn:hover {\n        background: rgba(255, 255, 255, 0.08);\n        border-color: rgba(255, 255, 255, 0.2);\n        color: #f5f5f7;\n    }\n\n    .add-btn span {\n        margin-right: 6px;\n    }\n\n    .selected-item-card {\n        background: rgba(255, 255, 255, 0.06);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 10px;\n        padding: 12px 16px;\n        display: flex;\n        flex-wrap: wrap;\n        align-items: center;\n        gap: 8px;\n    }\n\n    .item-info {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n    }\n\n    .item-primary {\n        color: #f5f5f7;\n        font-weight: 600;\n        font-size: 1rem;\n    }\n\n    .item-secondary {\n        color: #86868b;\n        font-size: 0.85rem;\n        flex: 1;\n    }\n\n    .aspect-badge {\n        padding: 2px 8px;\n        border-radius: 6px;\n        font-size: 0.7rem;\n        font-weight: 600;\n        text-transform: uppercase;\n        letter-spacing: 0.05em;\n    }\n\n    .aspect-badge.aggression {\n        background: rgba(239, 68, 68, 0.15);\n        color: #f87171;\n    }\n\n    .aspect-badge.justice {\n        background: rgba(251, 191, 36, 0.15);\n        color: #fbbf24;\n    }\n\n    .aspect-badge.leadership {\n        background: rgba(59, 130, 246, 0.15);\n        color: #60a5fa;\n    }\n\n    .aspect-badge.protection {\n        background: rgba(52, 199, 89, 0.15);\n        color: #34c759;\n    }\n\n    .change-btn {\n        background: rgba(255, 255, 255, 0.08);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 8px;\n        padding: 6px 12px;\n        color: #86868b;\n        font-size: 0.8rem;\n        cursor: pointer;\n        transition: all 0.15s;\n        margin-left: auto;\n    }\n\n    .change-btn:hover {\n        background: rgba(255, 255, 255, 0.12);\n        color: #f5f5f7;\n    }\n\n    .modules-chips {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 6px;\n        flex: 1;\n    }\n\n    .module-chip {\n        padding: 4px 10px;\n        background: rgba(255, 255, 255, 0.06);\n        border: 1px solid rgba(255, 255, 255, 0.08);\n        border-radius: 6px;\n        font-size: 0.75rem;\n        color: #a1a1a6;\n        font-weight: 500;\n    }\n\n    /* Difficulty */\n    .difficulty-selection {\n        display: flex;\n        flex-direction: column;\n        gap: 10px;\n    }\n\n    .difficulty-row {\n        display: flex;\n        align-items: center;\n        gap: 12px;\n    }\n\n    .diff-label {\n        font-size: 0.85rem;\n        color: #86868b;\n        min-width: 70px;\n    }\n\n    .seg-control {\n        display: flex;\n        background: rgba(255, 255, 255, 0.06);\n        border-radius: 8px;\n        padding: 2px;\n        border: 1px solid rgba(255, 255, 255, 0.08);\n    }\n\n    .seg-btn {\n        padding: 6px 16px;\n        border: none;\n        background: transparent;\n        color: #86868b;\n        font-size: 0.85rem;\n        font-weight: 500;\n        cursor: pointer;\n        border-radius: 6px;\n        transition: all 0.15s;\n    }\n\n    .seg-btn:hover {\n        color: #f5f5f7;\n    }\n\n    .seg-btn.active {\n        background: rgba(255, 255, 255, 0.12);\n        color: #f5f5f7;\n    }\n\n    /* Start Row */\n    .start-row {\n        display: flex;\n        justify-content: center;\n    }\n\n    .start-game-btn {\n        background: rgba(94, 209, 207, 0.15);\n        border: 1px solid rgba(94, 209, 207, 0.3);\n        border-radius: 12px;\n        padding: 14px 48px;\n        color: #5ed1cf;\n        font-size: 1.1rem;\n        font-weight: 600;\n        cursor: pointer;\n        transition: all 0.2s;\n    }\n\n    .start-game-btn:hover:not(:disabled) {\n        background: rgba(94, 209, 207, 0.25);\n        transform: translateY(-2px);\n    }\n\n    .start-game-btn:disabled {\n        opacity: 0.4;\n        cursor: not-allowed;\n    }\n\n    .error-msg {\n        color: #f87171;\n        font-size: 0.85rem;\n        margin-top: 6px;\n    }\n\n    .error-msg.center {\n        text-align: center;\n        margin-top: 12px;\n    }\n\n    .setup-input.invalid {\n        border-color: rgba(255, 69, 58, 0.4);\n    }\n\n    .deck-hint {\n        color: var(--text-quaternary, rgba(255, 255, 255, 0.3));\n        font-size: 0.78rem;\n        margin-top: 6px;\n        margin-bottom: 0;\n    }\n\n    .recent-decks {\n        display: flex;\n        flex-wrap: wrap;\n        align-items: center;\n        gap: 6px;\n        margin-top: 8px;\n    }\n\n    .recent-decks-label {\n        color: var(--text-tertiary, rgba(255, 255, 255, 0.45));\n        font-size: 0.78rem;\n    }\n\n    .recent-deck-chip {\n        display: inline-flex;\n        align-items: center;\n        gap: 6px;\n        padding: 3px 10px;\n        border-radius: 999px;\n        border: 1px solid rgba(255, 255, 255, 0.15);\n        background: rgba(255, 255, 255, 0.06);\n        color: var(--text-secondary, rgba(255, 255, 255, 0.7));\n        font-size: 0.78rem;\n        cursor: pointer;\n        transition: background 0.15s ease, border-color 0.15s ease;\n    }\n\n    .recent-deck-chip:hover:not(:disabled) {\n        background: rgba(255, 255, 255, 0.12);\n        border-color: rgba(255, 255, 255, 0.3);\n    }\n\n    .recent-deck-chip:disabled {\n        opacity: 0.5;\n        cursor: default;\n    }\n\n    .recent-deck-chip .recent-hero {\n        font-weight: 600;\n        color: var(--text-primary, rgba(255, 255, 255, 0.9));\n    }\n\n    .recent-deck-chip .recent-aspect {\n        opacity: 0.7;\n    }\n\n    .saved-setup {\n        display: inline-flex;\n        gap: 2px;\n        max-width: 100%;\n    }\n\n    /* ===== Modals ===== */\n    .modal-backdrop {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.6);\n        backdrop-filter: blur(12px);\n        -webkit-backdrop-filter: blur(12px);\n        z-index: 2000;\n    }\n\n    .modal-panel {\n        position: fixed;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%);\n        width: 420px;\n        max-width: 90vw;\n        max-height: 80vh;\n        background: rgba(30, 30, 32, 0.98);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 20px;\n        z-index: 2001;\n        display: flex;\n        flex-direction: column;\n        animation: modalIn 0.2s ease-out;\n    }\n\n    .modal-panel.modal-wide {\n        width: 520px;\n    }\n\n    @keyframes modalIn {\n        from {\n            opacity: 0;\n            transform: translate(-50%, -48%) scale(0.98);\n        }\n        to {\n            opacity: 1;\n            transform: translate(-50%, -50%) scale(1);\n        }\n    }\n\n    .modal-header {\n        display: flex;\n        align-items: center;\n        padding: 18px 20px;\n        border-bottom: 1px solid rgba(255, 255, 255, 0.08);\n        gap: 12px;\n    }\n\n    .modal-header h3 {\n        font-size: 1.1rem;\n        font-weight: 600;\n        color: #f5f5f7;\n        margin: 0;\n        flex: 1;\n    }\n\n    .modal-count {\n        font-size: 0.85rem;\n        color: #86868b;\n        font-weight: 500;\n    }\n\n    .modal-close {\n        background: none;\n        border: none;\n        color: #86868b;\n        font-size: 1.3rem;\n        cursor: pointer;\n        padding: 4px 8px;\n        border-radius: 6px;\n        transition: all 0.15s;\n    }\n\n    .modal-close:hover {\n        color: #f5f5f7;\n        background: rgba(255, 255, 255, 0.08);\n    }\n\n    .modal-body {\n        padding: 12px 16px;\n        overflow-y: auto;\n        flex: 1;\n    }\n\n    .modal-search {\n        width: 100%;\n        background: rgba(255, 255, 255, 0.06);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 10px;\n        padding: 10px 14px;\n        color: #f5f5f7;\n        font-size: 0.9rem;\n        font-family: inherit;\n        outline: none;\n        margin-bottom: 12px;\n        transition: border-color 0.2s;\n    }\n\n    .modal-search:focus {\n        border-color: rgba(94, 209, 207, 0.4);\n    }\n\n    .modal-search::placeholder {\n        color: rgba(255, 255, 255, 0.25);\n    }\n\n    .nemesis-toggle {\n        padding: 6px 0 10px;\n    }\n\n    .toggle-label {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n        cursor: pointer;\n        color: #86868b;\n        font-size: 0.85rem;\n    }\n\n    .toggle-label input[type=\"checkbox\"] {\n        accent-color: #5ed1cf;\n        width: 16px;\n        height: 16px;\n    }\n\n    .toggle-text {\n        user-select: none;\n    }\n\n    .module-limit-msg {\n        padding: 8px 14px;\n        background: rgba(255, 214, 10, 0.08);\n        border: 1px solid rgba(255, 214, 10, 0.15);\n        border-radius: 8px;\n        color: rgba(255, 214, 10, 0.8);\n        font-size: 0.82rem;\n        margin-bottom: 10px;\n        text-align: center;\n    }\n\n    .modal-list {\n        display: flex;\n        flex-direction: column;\n        gap: 2px;\n    }\n\n    .modal-category {\n        margin-bottom: 12px;\n    }\n\n    .category-label {\n        font-size: 0.72rem;\n        font-weight: 600;\n        color: #86868b;\n        text-transform: uppercase;\n        letter-spacing: 0.06em;\n        padding: 8px 14px 6px;\n    }\n\n    .modal-item {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n        padding: 11px 14px;\n        background: transparent;\n        border: 1px solid transparent;\n        border-radius: 10px;\n        color: rgba(255, 255, 255, 0.7);\n        font-size: 0.9rem;\n        cursor: pointer;\n        transition: all 0.15s;\n        text-align: left;\n        width: 100%;\n    }\n\n    .modal-item:hover:not(:disabled):not(.required) {\n        background: rgba(255, 255, 255, 0.06);\n        color: #f5f5f7;\n    }\n\n    .modal-item.selected {\n        background: rgba(94, 209, 207, 0.08);\n        border-color: rgba(94, 209, 207, 0.2);\n        color: #f5f5f7;\n    }\n\n    .modal-item.required {\n        background: rgba(94, 209, 207, 0.05);\n        border-color: rgba(94, 209, 207, 0.12);\n        color: rgba(255, 255, 255, 0.5);\n        cursor: default;\n    }\n\n    .modal-item.disabled {\n        opacity: 0.3;\n        cursor: not-allowed;\n    }\n\n    .modal-item-name {\n        flex: 1;\n    }\n\n    .modal-item-detail {\n        font-size: 0.75rem;\n        color: #86868b;\n    }\n\n    .required-badge {\n        font-size: 0.72rem;\n        padding: 2px 8px;\n        border-radius: 4px;\n        background: rgba(94, 209, 207, 0.1);\n        color: rgba(94, 209, 207, 0.7);\n        font-weight: 500;\n    }\n\n    .nemesis-badge {\n        font-size: 0.72rem;\n        padding: 2px 8px;\n        border-radius: 4px;\n        background: rgba(255, 255, 255, 0.06);\n        color: #86868b;\n        font-weight: 500;\n    }\n\n    .item-check {\n        color: #5ed1cf;\n        font-weight: 600;\n        font-size: 0.9rem;\n    }\n\n    .modal-footer {\n        display: flex;\n        justify-content: space-between;\n        padding: 14px 20px;\n        border-top: 1px solid rgba(255, 255, 255, 0.08);\n    }\n\n    .footer-btn {\n        padding: 8px 20px;\n        border-radius: 8px;\n        font-size: 0.9rem;\n        font-weight: 500;\n        cursor: pointer;\n        background: rgba(255, 255, 255, 0.06);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        color: #86868b;\n        transition: all 0.15s;\n    }\n\n    .footer-btn:hover {\n        background: rgba(255, 255, 255, 0.1);\n        color: #f5f5f7;\n    }\n\n    .footer-btn.primary {\n        background: rgba(94, 209, 207, 0.15);\n        border-color: rgba(94, 209, 207, 0.3);\n        color: #5ed1cf;\n    }\n\n    .footer-btn.primary:hover {\n        background: rgba(94, 209, 207, 0.25);\n    }\n\n    /* Responsive */\n    @media (max-width: 768px) {\n        .page-content {\n            padding: 2rem 1rem;\n        }\n\n        .page-header h1 {\n            font-size: 2.5rem;\n        }\n\n        .page-header .subtitle {\n            font-size: 1.1rem;\n        }\n\n        .cycles-grid {\n            grid-template-columns: 1fr;\n            gap: 1rem;\n        }\n\n        .card-content {\n            padding: 1.5rem;\n        }\n\n        .cycle-card h2 {\n            font-size: 1.5rem;\n        }\n\n        .progress-pill {\n            flex-wrap: wrap;\n            justify-content: center;\n            gap: 0.5rem;\n        }\n\n        .setup-grid {\n            grid-template-columns: 1fr;\n        }\n\n        .custom-setup {\n            padding: 1.5rem;\n        }\n    }\n\n    @media (max-width: 480px) {\n        .page-header h1 {\n            font-size: 2rem;\n        }\n\n        .hero-tags span {\n            font-size: 0.7rem;\n            padding: 0.3rem 0.6rem;\n        }\n    }\n\n    /* Resume after a restart */\n    .resume-section { margin: 0 0 1.25rem; }\n    .resume-title { font-size: 0.85rem; text-transform: uppercase; letter-spacing: 0.06em;\n        color: #9aa3b5; margin: 0 0 0.5rem; }\n    .resume-list { display: flex; flex-direction: column; gap: 0.5rem; }\n    .resume-card { display: flex; align-items: center; justify-content: space-between; gap: 1rem;\n        background: rgba(70, 100, 214, 0.10); border: 1px solid rgba(70, 100, 214, 0.35);\n        border-radius: 10px; padding: 0.7rem 1rem; }\n    .resume-main { display: flex; flex-direction: column; gap: 0.15rem; min-width: 0; }\n    .resume-matchup { font-size: 1rem; }\n    .resume-vs { color: #8891a5; margin: 0 0.3rem; font-weight: 400; }\n    .resume-meta { font-size: 0.8rem; color: #98a1b3; }\n    .resume-actions { display: flex; align-items: center; gap: 0.4rem; flex-shrink: 0; }\n    .resume-btn { background: #4664d6; color: #fff; border: none; border-radius: 6px;\n        padding: 0.45rem 1rem; cursor: pointer; font-weight: 600; }\n    .resume-btn:hover { background: #5573e6; }\n    .resume-discard { background: none; border: none; color: #8891a5; font-size: 1.2rem;\n        line-height: 1; padding: 0 0.35rem; cursor: pointer; }\n    .resume-discard:hover { color: #e88; }\n</style>");
	}

	private async Task MainDeckTyped(ChangeEventArgs e)
	{
		marvelCdbDeckId = e.Value?.ToString() ?? string.Empty;
		_mainDeckTyping?.Cancel();
		if (MarvelCdbDeckInput.TryExtractDeckId(marvelCdbDeckId, out var _))
		{
			CancellationTokenSource cancellationTokenSource = (_mainDeckTyping = new CancellationTokenSource());
			try
			{
				await Task.Delay(500, cancellationTokenSource.Token);
			}
			catch (OperationCanceledException)
			{
				return;
			}
			await ValidateCustomDeck();
		}
	}

	private async Task MainPreconPicked(string deckId)
	{
		marvelCdbDeckId = deckId;
		await ValidateCustomDeck();
	}

	private void ClearMainDeck()
	{
		deckValidation = null;
		selectedMarvelCdbDeckId = null;
	}

	private void PickVillain(string id)
	{
		SelectVillain(id);
		showVillainModal = false;
	}

	private async Task LoadResumableGamesAsync()
	{
		try
		{
			resumableGames = (await Http.GetFromJsonAsync<List<ResumableGameDto>>("api/game/resumable")) ?? new List<ResumableGameDto>();
		}
		catch
		{
			resumableGames = new List<ResumableGameDto>();
		}
	}

	private void ResumeGame(string gameId)
	{
		Navigation.NavigateTo("/game/" + gameId);
	}

	private async Task DiscardResumable(string gameId)
	{
		try
		{
			await Http.DeleteAsync("api/game/resumable/" + gameId);
			resumableGames.RemoveAll((ResumableGameDto g) => g.GameId == gameId);
		}
		catch
		{
			ToastService.ShowError("Couldn't forget that game.", "Resume");
		}
	}

	private static string RelativeTime(DateTime utc)
	{
		TimeSpan timeSpan = DateTime.UtcNow - utc;
		if (timeSpan.TotalSeconds < 0.0)
		{
			timeSpan = TimeSpan.Zero;
		}
		if (timeSpan.TotalMinutes < 1.0)
		{
			return "just now";
		}
		if (!(timeSpan.TotalMinutes < 60.0))
		{
			if (!(timeSpan.TotalHours < 24.0))
			{
				return $"{(int)timeSpan.TotalDays}d ago";
			}
			return $"{(int)timeSpan.TotalHours}h ago";
		}
		return $"{(int)timeSpan.TotalMinutes}m ago";
	}

	private void CustomFirstPlayerPicked(ChangeEventArgs e)
	{
		customFirstPlayer = ((!int.TryParse(e.Value?.ToString(), out var result)) ? 1 : result);
	}

	private string CustomSeatLabel(int seatNo)
	{
		string value = ((seatNo != 1) ? extraSeats.ElementAtOrDefault(seatNo - 2)?.Validation?.HeroName : deckValidation?.HeroName);
		if (string.IsNullOrEmpty(value))
		{
			return $"Hero {seatNo}";
		}
		return $"Hero {seatNo} · {value}";
	}

	private void SetCustomMode(CustomMode mode)
	{
		int playerCount = ((mode == CustomMode.Solo) ? 1 : Math.Max(2, (mode == CustomMode.Online) ? onlineSeats : (extraSeats.Count + 1)));
		customMode = mode;
		SetPlayerCount(playerCount);
	}

	private Task StartCustomForMode()
	{
		if (customMode != CustomMode.Online)
		{
			return StartCustomGame();
		}
		return StartOnlineGame();
	}

	private async Task ExtraSeatTyped(ExtraSeat seat, ChangeEventArgs e)
	{
		seat.Input = e.Value?.ToString() ?? string.Empty;
		seat.Pending?.Cancel();
		if (MarvelCdbDeckInput.TryExtractDeckId(seat.Input, out var _))
		{
			CancellationTokenSource cancellationTokenSource = (seat.Pending = new CancellationTokenSource());
			CancellationTokenSource cancellationTokenSource3 = cancellationTokenSource;
			try
			{
				await Task.Delay(500, cancellationTokenSource3.Token);
			}
			catch (OperationCanceledException)
			{
				return;
			}
			await ValidateExtraSeatDeck(seat);
		}
	}

	private void SetPlayerCount(int count)
	{
		count = Math.Clamp(count, 1, 4);
		int num = ((customMode != CustomMode.Online) ? (count - 1) : 0);
		if (customMode == CustomMode.Online)
		{
			onlineSeats = Math.Max(2, count);
		}
		while (extraSeats.Count > num)
		{
			extraSeats.RemoveAt(extraSeats.Count - 1);
		}
		while (extraSeats.Count < num)
		{
			extraSeats.Add(new ExtraSeat());
		}
		if (customFirstPlayer > extraSeats.Count + 1)
		{
			customFirstPlayer = 1;
		}
		SimpleVillain choiceVillain = villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
		SimpleVillain simpleVillain = choiceVillain;
		if (simpleVillain != null && simpleVillain.ModuleChoiceCountPerPlayer > 0)
		{
			int num2 = choiceVillain.RequiredModuleChoices(count);
			List<string> list = selectedModules.Where((string m) => choiceVillain.ModuleChoicePool.Contains(m)).ToList();
			for (int num3 = num2; num3 < list.Count; num3++)
			{
				selectedModules.Remove(list[num3]);
			}
		}
		SimpleVillain? simpleVillain2 = rolledVillain;
		if (simpleVillain2 != null && simpleVillain2.ModuleChoiceCountPerPlayer > 0)
		{
			int num4 = rolledVillain.RequiredModuleChoices(count);
			List<string> list2 = rolledRequestModuleIds.Where((string m) => rolledVillain.ModuleChoicePool.Contains(m)).ToList();
			for (int num5 = num4; num5 < list2.Count; num5++)
			{
				rolledRequestModuleIds.Remove(list2[num5]);
			}
			IEnumerable<string> collection = (from _ in rolledVillain.ModuleChoicePool
				where !rolledRequestModuleIds.Contains(_) && !randomizerConfig.DisabledModuleIds.Contains(_)
				orderby Random.Shared.Next()
				select _).Take(Math.Max(0, num4 - list2.Count));
			rolledRequestModuleIds.AddRange(collection);
			rolledModuleNames = (from id in rolledRequestModuleIds.Concat(rolledVillain.SetAsideModules ?? new List<string>())
				select availableModules.FirstOrDefault((SimpleModule m) => m.Id == id)?.Name ?? id).ToList();
		}
		StateHasChanged();
	}

	private async Task ValidateExtraSeatDeck(ExtraSeat seat)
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
					await Recents.RememberAsync(deckId, seat.Validation.HeroName, seat.Validation.Aspect, seat.Validation.Aspect2, seat.Validation.DeckName);
				}
			}
			else
			{
				seat.Validation = new DeckValidationResponse
				{
					IsValid = false,
					Error = "Failed to validate deck"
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

	private async Task SeatDeckPicked(ExtraSeat seat, string deckId)
	{
		seat.Input = deckId;
		await ValidateExtraSeatDeck(seat);
	}

	private async Task UseRecentDeckForSeat(ExtraSeat seat, RecentDecksService.RecentDeck recent)
	{
		seat.Input = recent.Id.ToString();
		await ValidateExtraSeatDeck(seat);
	}

	private void ClearExtraSeatDeck(ExtraSeat seat)
	{
		seat.Validation = null;
		seat.DeckId = null;
		seat.Input = "";
	}

	private static bool IsCustomModule(SimpleModule m)
	{
		return OfficialCatalog.IsCustomModule(m);
	}

	private static bool IsCustomVillain(SimpleVillain v)
	{
		return OfficialCatalog.IsCustomVillain(v);
	}

	private static string? RollSchemePick(string? pick, List<string>? options)
	{
		if (!(pick == "random") || options == null || options.Count <= 0)
		{
			return pick;
		}
		return options[Random.Shared.Next(options.Count)];
	}

	private static TimeZoneInfo ResolveSiteTimeZone()
	{
		try
		{
			return TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
		}
		catch
		{
			try
			{
				return TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
			}
			catch
			{
				return TimeZoneInfo.Utc;
			}
		}
	}

	private static DateOnly SiteToday()
	{
		return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, SiteTimeZone));
	}

	protected override async Task OnInitializedAsync()
	{
		Labs.Changed += StateHasChanged;
		Labs.LoadAsync();
		Custom.LoadAsync().ContinueWith((Task _) => InvokeAsync((Action)StateHasChanged));
		Plates.Invalidate();
		Plates.LoadAsync().ContinueWith((Task<MyNameplatesDto?> _) => InvokeAsync((Action)StateHasChanged));
		await LoadResumableGamesAsync();
		await LoadOpenTablesAsync();
		openTablesTimer = new Timer((object? _) =>
		{
			InvokeAsync(async () =>
			{
				await LoadOpenTablesAsync();
				StateHasChanged();
			});
		}, null, TimeSpan.FromSeconds(30L), TimeSpan.FromSeconds(30L));
		try
		{
			isAdmin = (await AuthState.GetAuthenticationStateAsync()).User?.IsInRole("Admin") ?? false;
			await HidePrivateScenariosAsync();
			await RestoreRememberedDifficultyAsync();
			await LoadRandomizerConfigAsync();
			progress = await ProgressService.GetAllProgressAsync();
			await Recents.LoadAsync();
			await LoadSavedScenariosAsync();
			await LoadCycleStatsAsync();
			ApplyQueryParams();
			await LoadDailyChallengeAsync();
			await LoadWeeklyChallengeAsync();
			await LoadOneShotAsync();
			await ApplyDeckQueryParamAsync();
			Navigation.LocationChanged += OnLocationChanged;
		}
		catch
		{
		}
	}

	private void OnLocationChanged(object? sender, LocationChangedEventArgs e)
	{
		string query = new Uri(e.Location).Query;
		if (query.Contains("deck=") || query.Contains("villain="))
		{
			InvokeAsync(async () =>
			{
				ApplyQueryParams();
				await ApplyDeckQueryParamAsync();
				StateHasChanged();
			});
		}
	}

	private async Task LoadCycleStatsAsync()
	{
		_ = 1;
		try
		{
			VTChallengePool pool = await DailyService.GetPoolAsync();
			HashSet<string> beaten = await DailyService.GetBeatenVtChallengesAsync(progress);
			cycleStats = (from c in pool.Challenges
				group c by c.Cycle into g
				where g.Key >= 1 && g.Key <= 11
				select g).ToDictionary((IGrouping<int, VTChallenge> g) => g.Key, (IGrouping<int, VTChallenge> g) => (Won: g.Count((VTChallenge c) => beaten.Contains(c.Id)), Total: g.Count()));
			totalChallengesWon = cycleStats.Values.Sum(((int Won, int Total) v) => v.Won);
		}
		catch
		{
		}
	}

	private async Task ApplyDeckQueryParamAsync()
	{
		ApplyScenarioQueryParam();
		if (pendingDeckQueryImport)
		{
			pendingDeckQueryImport = false;
			showCustomSetup = true;
			scrollToBuild = true;
			await ValidateCustomDeck();
		}
	}

	private void ApplyScenarioQueryParam()
	{
		string id = pendingQueryVillain;
		pendingQueryVillain = null;
		if (string.IsNullOrWhiteSpace(id) || !villains.Any((SimpleVillain v) => string.Equals(v.Id, id, StringComparison.OrdinalIgnoreCase)))
		{
			return;
		}
		SelectVillain(villains.First((SimpleVillain v) => string.Equals(v.Id, id, StringComparison.OrdinalIgnoreCase)).Id);
		List<string> list = pendingQueryModules;
		if (list != null && list.Count > 0)
		{
			ClearNonDefaultModules();
			foreach (string item in list.Where((string m) => availableModules.Any((SimpleModule a) => a.Id == m)))
			{
				if (!selectedModules.Contains(item) && selectedModules.Count < 7)
				{
					selectedModules.Add(item);
				}
			}
		}
		pendingQueryModules = null;
		showCustomSetup = true;
		scrollToBuild = true;
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (scrollToOneShot && oneShot != null)
		{
			scrollToOneShot = false;
			try
			{
				await JS.InvokeVoidAsync("scrollToElement", "oneshot-card");
			}
			catch
			{
			}
		}
		if (!scrollToBuild || !showCustomSetup)
		{
			return;
		}
		scrollToBuild = false;
		try
		{
			await JS.InvokeVoidAsync("eval", "document.querySelector('.build')?.scrollIntoView({behavior:'smooth',block:'start'})");
		}
		catch
		{
		}
	}

	private void ApplyQueryParams()
	{
		try
		{
			Dictionary<string, string> dictionary = ParseQueryString(new Uri(Navigation.Uri).Query);
			if (dictionary.TryGetValue("villain", out var value) && !string.IsNullOrWhiteSpace(value))
			{
				pendingQueryVillain = value.Trim();
				if (dictionary.TryGetValue("modules", out var value2) && !string.IsNullOrWhiteSpace(value2))
				{
					pendingQueryModules = value2.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
				}
			}
			if (dictionary.TryGetValue("daily", out var value3) && DateOnly.TryParse(value3, out var result))
			{
				activeDailyDate = result;
			}
			if (dictionary.TryGetValue("weekly", out var value4) && DateOnly.TryParse(value4, out var result2))
			{
				activeWeeklyStart = DailyChallengeService.WeekStartFor(result2);
			}
			if (dictionary.TryGetValue("deck", out var value5) && !string.IsNullOrWhiteSpace(value5))
			{
				marvelCdbDeckId = value5;
				pendingDeckQueryImport = true;
			}
		}
		catch
		{
		}
	}

	private static Dictionary<string, string> ParseQueryString(string query)
	{
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (string.IsNullOrEmpty(query))
		{
			return dictionary;
		}
		string[] array = (query.StartsWith("?") ? query.Substring(1) : query).Split('&', StringSplitOptions.RemoveEmptyEntries);
		foreach (string text in array)
		{
			int num = text.IndexOf('=');
			if (num > 0)
			{
				string key = Uri.UnescapeDataString(text.Substring(0, num));
				string value = Uri.UnescapeDataString(text.Substring(num + 1));
				dictionary[key] = value;
			}
		}
		return dictionary;
	}

	private async Task LoadDailyChallengeAsync()
	{
		_ = 1;
		try
		{
			todaysChallenge = await DailyService.GetTodaysChallengeAsync(activeDailyDate);
			if (todaysChallenge != null)
			{
				string dailyChallengeId = DailyService.GetDailyChallengeId(activeDailyDate);
				dailyCompletedToday = progress.TryGetValue(dailyChallengeId, out ChallengeProgress value) && value.WonStandard;
				await DailyService.RecordDailyAssignmentAsync(activeDailyDate, todaysChallenge.Id);
			}
		}
		catch
		{
		}
	}

	private async Task LaunchDailyChallenge()
	{
		if (todaysChallenge == null || isStartingDaily)
		{
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(dailyDeckIdInput, out var deckId))
		{
			dailyError = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";
			return;
		}
		isStartingDaily = true;
		dailyError = null;
		StateHasChanged();
		try
		{
			ValidateDeckRequest value = new ValidateDeckRequest
			{
				DeckId = deckId
			};
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", value);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				dailyError = "Failed to validate deck";
				return;
			}
			DeckValidationResponse validation = await httpResponseMessage.Content.ReadFromJsonAsync<DeckValidationResponse>();
			if (validation == null || !validation.IsValid)
			{
				dailyError = validation?.Error ?? "Invalid deck";
				return;
			}
			try
			{
				await Recents.RememberAsync(deckId, validation.HeroName, validation.Aspect, validation.Aspect2, validation.DeckName);
			}
			catch
			{
			}
			List<string> list = new List<string>();
			List<string> list2 = list;
			string text = dailyStandard;
			string item;
			if (text == "Standard II")
			{
				item = "Standard II";
			}
			else
			{
				item = ((!(text == "Standard III")) ? "Standard" : "Standard III");
			}
			list2.Add(item);
			List<string> difficultyModules = list;
			string baseDifficulty = "Standard";
			if (!string.IsNullOrEmpty(dailyExpert))
			{
				baseDifficulty = "Expert";
				difficultyModules.Add((dailyExpert == "Expert II") ? "Expert II" : "Expert");
			}
			await DailyService.RecordDailyAssignmentAsync(activeDailyDate, todaysChallenge.Id);
			int ladderExpertLevel;
			if (dailyFriends > 0)
			{
				if (dailyExtraSeats.Count > 0)
				{
					dailyError = "An online table seats one hero per person for now: remove the extra hands or the friends.";
					return;
				}
				string ladderId = DailyService.GetDailyChallengeId(activeDailyDate);
				text = dailyStandard;
				int num = ((text == "Standard II") ? 2 : ((!(text == "Standard III")) ? 1 : 3));
				int ladderStandard = num;
				text = dailyExpert;
				num = ((text == "Expert I") ? 1 : ((text == "Expert II") ? 2 : 0));
				int ladderExpert = num;
				IGameApiService gameApi = GameApi;
				string name = "Daily - " + todaysChallenge.Villain;
				string villainId = todaysChallenge.VillainId;
				List<string> modules = difficultyModules.Concat(todaysChallenge.ModuleIds).ToList();
				string difficulty = baseDifficulty;
				string? heroId = validation.HeroName ?? "";
				string? aspect = validation.Aspect;
				long? deckId2 = deckId;
				string? mainSchemeStage = todaysChallenge.MainSchemeStage1;
				string? mainSchemeStage2 = todaysChallenge.MainSchemeStage2;
				int friends = dailyFriends;
				item = ladderId;
				num = ladderStandard;
				ladderExpertLevel = ladderExpert;
				Dictionary<string, int> deckSlots = launchDeckSlots;
				string tableId = await TableLauncher.OpenAsync(gameApi, name, villainId, modules, difficulty, heroId, aspect, deckId2, mainSchemeStage, mainSchemeStage2, friends, null, endeavorExpert: false, 1, 0, null, item, num, ladderExpertLevel, deckSlots);
				if (tableId == null)
				{
					dailyError = "Could not open the table.";
					return;
				}
				try
				{
					await ProgressService.StartChallengeAsync(ladderId, baseDifficulty, tableId, ladderStandard, ladderExpert);
				}
				catch
				{
				}
				Navigation.NavigateTo("/game/" + tableId);
				return;
			}
			PlayPresetChallengeRequest request = new PlayPresetChallengeRequest
			{
				Name = "Daily - " + (validation.HeroName ?? "Hero") + " vs " + todaysChallenge.Villain,
				HeroId = (validation.HeroName ?? ""),
				VillainId = todaysChallenge.VillainId,
				ModuleIds = difficultyModules.Concat(todaysChallenge.ModuleIds).ToList(),
				Difficulty = baseDifficulty,
				DeckId = deckId,
				DeckSlots = launchDeckSlots,
				Aspect = validation.Aspect,
				ExtraSeats = dailyExtraSeats,
				MainSchemeStage1 = todaysChallenge.MainSchemeStage1,
				MainSchemeStage2 = todaysChallenge.MainSchemeStage2
			};
			HttpResponseMessage httpResponseMessage2 = await Http.PostAsJsonAsync("api/challenge/play-preset", request);
			if (!httpResponseMessage2.IsSuccessStatusCode)
			{
				dailyError = "Failed to start: " + await httpResponseMessage2.Content.ReadAsStringAsync();
				return;
			}
			PresetChallengeResponse result = await httpResponseMessage2.Content.ReadFromJsonAsync<PresetChallengeResponse>();
			if (result == null || string.IsNullOrEmpty(result.GameSessionId))
			{
				dailyError = "Failed to create game";
				return;
			}
			text = dailyStandard;
			ladderExpertLevel = ((text == "Standard II") ? 2 : ((!(text == "Standard III")) ? 1 : 3));
			int dailyStandardLevel = ladderExpertLevel;
			text = dailyExpert;
			ladderExpertLevel = ((text == "Expert I") ? 1 : ((text == "Expert II") ? 2 : 0));
			int dailyExpertLevel = ladderExpertLevel;
			try
			{
				await ProgressService.StartChallengeAsync(DailyService.GetDailyChallengeId(activeDailyDate), baseDifficulty, result.GameSessionId, dailyStandardLevel, dailyExpertLevel);
			}
			catch
			{
			}
			await LastGameSetupStorage.SaveAsync(JS, result.GameSessionId, request, new LastGameSetupStorage.ChallengeContext
			{
				ChallengeId = DailyService.GetDailyChallengeId(activeDailyDate),
				Difficulty = baseDifficulty,
				StandardLevel = dailyStandardLevel,
				ExpertLevel = dailyExpertLevel
			});
			Navigation.NavigateTo("/game/" + result.GameSessionId);
		}
		catch (Exception ex)
		{
			dailyError = "Error: " + ex.Message;
		}
		finally
		{
			isStartingDaily = false;
			StateHasChanged();
		}
	}

	private void ApplyDailySelection(string villainId, List<string> moduleIds)
	{
		SimpleVillain simpleVillain = villains.FirstOrDefault((SimpleVillain v) => v.Id == villainId);
		if (simpleVillain == null)
		{
			return;
		}
		selectedVillain = villainId;
		DropSkrullSetsIfNotSkrull();
		selectedModules.Clear();
		HashSet<string> hashSet = availableModules.Select((SimpleModule m) => m.Id).ToHashSet();
		foreach (string item in moduleIds.Where(hashSet.Contains).Take(7))
		{
			if (!selectedModules.Contains(item))
			{
				selectedModules.Add(item);
			}
		}
		selectedMainSchemeStage1 = simpleVillain.MainSchemeStage1Options?.FirstOrDefault();
		selectedMainSchemeStage2 = simpleVillain.MainSchemeStage2Options?.FirstOrDefault();
	}

	private async Task ShiftDailyDateAsync(int days)
	{
		activeDailyDate = ((days == 0) ? SiteToday() : activeDailyDate.AddDays(days));
		dailyError = null;
		dailyReplayMode = false;
		await LoadDailyChallengeAsync();
	}

	private async Task ShiftWeeklyStartAsync(int weeks)
	{
		activeWeeklyStart = ((weeks == 0) ? DailyChallengeService.WeekStartFor(SiteToday()) : activeWeeklyStart.AddDays(weeks * 7));
		weeklyError = null;
		weeklyReplayMode = false;
		await LoadWeeklyChallengeAsync();
	}

	private async Task LoadWeeklyChallengeAsync()
	{
		_ = 1;
		try
		{
			weeklyChallenge = await DailyService.GetWeeklyChallengeAsync(activeWeeklyStart);
			if (weeklyChallenge != null)
			{
				string weeklyChallengeId = DailyService.GetWeeklyChallengeId(activeWeeklyStart);
				weeklyCompletedThisWeek = progress.TryGetValue(weeklyChallengeId, out ChallengeProgress value) && value.WonStandard;
				await DailyService.RecordWeeklyAssignmentAsync(activeWeeklyStart, weeklyChallenge.Id);
			}
		}
		catch
		{
		}
	}

	private string ModuleName(string id)
	{
		return availableModules.FirstOrDefault((SimpleModule m) => m.Id == id)?.Name ?? oneShotScenarios.SelectMany((VTChallenge s) => s.ModuleIds.Zip(s.Modules)).FirstOrDefault(((string First, string Second) p) => p.First == id).Second ?? id;
	}

	private void OpenOneShotModules()
	{
		if (oneShotCustomModules == null)
		{
			oneShotCustomModules = OneShotModuleIds.ToList();
		}
		oneShotModuleSearch = "";
		showOneShotModules = true;
	}

	private void ToggleOneShotModule(string moduleId)
	{
		List<string> list = oneShotCustomModules ?? (oneShotCustomModules = OneShotModuleIds.ToList());
		if ((oneShot == null || !OneShotScenarios.RequiredModules(oneShot, OneShotPickedScenario).Contains(moduleId, StringComparer.OrdinalIgnoreCase)) && !list.Remove(moduleId) && list.Count < 7)
		{
			list.Add(moduleId);
		}
	}

	private static PickerSheet.Item CustomSetItem(SimpleModule m)
	{
		return new PickerSheet.Item(m.Id, m.Name, CreatorCatalog.By(CreatorCatalog.SetCreator(m.Id)));
	}

	private async Task LoadOneShotAsync()
	{
		try
		{
			Dictionary<string, string> dictionary = ParseQueryString(new Uri(Navigation.Uri).Query);
			oneShot = (dictionary.TryGetValue("oneshot", out var value) ? OneShotCatalog.Find(value) : null) ?? OneShotCatalog.All.FirstOrDefault();
			scrollToOneShot = !string.IsNullOrEmpty(value);
			if (oneShot != null)
			{
				VTChallengePool pool = await DailyService.GetPoolAsync();
				oneShotScenarios = OneShotScenarios.For(oneShot, pool);
				oneShotDone = progress.TryGetValue(oneShot.Id, out ChallengeProgress value2) && value2.WonStandard;
			}
		}
		catch
		{
		}
	}

	private VTChallenge RandomOneShotScenario()
	{
		OneShot? oneShot = this.oneShot;
		if (oneShot == null || !oneShot.AnyScenario)
		{
			return oneShotScenarios[Random.Shared.Next(oneShotScenarios.Count)];
		}
		List<IGrouping<string, VTChallenge>> list = (from s in oneShotScenarios
			group s by s.VillainId).ToList();
		List<VTChallenge> list2 = list[Random.Shared.Next(list.Count)].ToList();
		return list2[Random.Shared.Next(list2.Count)];
	}

	private async Task LaunchOneShot()
	{
		if (oneShot == null || isStartingOneShot || oneShotScenarios.Count == 0)
		{
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(sharedDeckIdInput, out var deckId))
		{
			oneShotError = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";
			return;
		}
		VTChallenge scenario = oneShotScenarios.FirstOrDefault((VTChallenge s) => s.Id == oneShotScenarioId) ?? RandomOneShotScenario();
		List<string> modularSets = oneShotCustomModules ?? scenario.ModuleIds;
		isStartingOneShot = true;
		oneShotError = null;
		StateHasChanged();
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", new ValidateDeckRequest
			{
				DeckId = deckId
			});
			DeckValidationResponse deckValidationResponse = ((!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<DeckValidationResponse>()));
			DeckValidationResponse validation = deckValidationResponse;
			if (validation == null || !validation.IsValid)
			{
				oneShotError = validation?.Error ?? "Could not check that deck.";
				return;
			}
			try
			{
				await Recents.RememberAsync(deckId, validation.HeroName, validation.Aspect, validation.Aspect2, validation.DeckName);
			}
			catch
			{
			}
			List<string> list = new List<string>();
			List<string> list2 = list;
			string text = sharedStandard;
			string item;
			if (text == "Standard II")
			{
				item = "Standard II";
			}
			else
			{
				item = ((!(text == "Standard III")) ? "Standard" : "Standard III");
			}
			list2.Add(item);
			List<string> list3 = list;
			string baseDifficulty = "Standard";
			if (!string.IsNullOrEmpty(sharedExpert))
			{
				baseDifficulty = "Expert";
				list3.Add((sharedExpert == "Expert II") ? "Expert II" : "Expert");
			}
			text = sharedStandard;
			int num = ((text == "Standard II") ? 2 : ((!(text == "Standard III")) ? 1 : 3));
			int standardLevel = num;
			text = sharedExpert;
			num = ((text == "Expert I") ? 1 : ((text == "Expert II") ? 2 : 0));
			int expertLevel = num;
			string text2 = ((oneShot.AnyScenario && scenario.MainSchemeStage1 == null) ? (oneShot.Name + " - " + scenario.Villain) : $"{oneShot.Name} - {scenario.Villain} in {scenario.MainSchemeStage1 ?? scenario.Name}");
			if (sharedFriends > 0)
			{
				if (sharedExtraSeats.Count > 0)
				{
					oneShotError = "An online table seats one hero per person for now: remove the extra hands or the friends.";
					return;
				}
				IGameApiService gameApi = GameApi;
				string villainId = scenario.VillainId;
				List<string> modules = list3.Concat(modularSets).ToList();
				string difficulty = baseDifficulty;
				string? heroId = validation.HeroName ?? "";
				string? aspect = validation.Aspect;
				long? deckId2 = deckId;
				string? mainSchemeStage = scenario.MainSchemeStage1;
				string? mainSchemeStage2 = scenario.MainSchemeStage2;
				int friends = sharedFriends;
				item = oneShot.Id;
				num = standardLevel;
				int ladderExpertLevel = expertLevel;
				Dictionary<string, int> deckSlots = sharedDeckSlots;
				string tableId = await TableLauncher.OpenAsync(gameApi, text2, villainId, modules, difficulty, heroId, aspect, deckId2, mainSchemeStage, mainSchemeStage2, friends, null, endeavorExpert: false, 1, 0, null, item, num, ladderExpertLevel, deckSlots);
				if (tableId == null)
				{
					oneShotError = "Could not open the table.";
					return;
				}
				try
				{
					await ProgressService.StartChallengeAsync(oneShot.Id, baseDifficulty, tableId, standardLevel, expertLevel);
				}
				catch
				{
				}
				Navigation.NavigateTo("/game/" + tableId);
				return;
			}
			PlayPresetChallengeRequest request = new PlayPresetChallengeRequest
			{
				Name = ((text2.Length > 100) ? text2.Substring(0, 100) : text2),
				HeroId = (validation.HeroName ?? ""),
				VillainId = scenario.VillainId,
				ModuleIds = list3.Concat(modularSets).ToList(),
				Difficulty = baseDifficulty,
				DeckId = deckId,
				DeckSlots = sharedDeckSlots,
				Aspect = validation.Aspect,
				ExtraSeats = sharedExtraSeats,
				MainSchemeStage1 = scenario.MainSchemeStage1,
				MainSchemeStage2 = scenario.MainSchemeStage2,
				OneShotId = oneShot.Id,
				OneShotScenarioId = scenario.Id
			};
			HttpResponseMessage httpResponseMessage2 = await Http.PostAsJsonAsync("api/challenge/play-preset", request);
			if (!httpResponseMessage2.IsSuccessStatusCode)
			{
				oneShotError = await httpResponseMessage2.Content.ReadAsStringAsync();
				return;
			}
			PresetChallengeResponse result = await httpResponseMessage2.Content.ReadFromJsonAsync<PresetChallengeResponse>();
			if (result == null || string.IsNullOrEmpty(result.GameSessionId))
			{
				oneShotError = "Failed to create game";
				return;
			}
			try
			{
				await ProgressService.StartChallengeAsync(oneShot.Id, baseDifficulty, result.GameSessionId, standardLevel, expertLevel);
			}
			catch
			{
			}
			await LastGameSetupStorage.SaveAsync(JS, result.GameSessionId, request, new LastGameSetupStorage.ChallengeContext
			{
				ChallengeId = oneShot.Id,
				Difficulty = baseDifficulty,
				StandardLevel = standardLevel,
				ExpertLevel = expertLevel
			});
			Navigation.NavigateTo("/game/" + result.GameSessionId);
		}
		catch (Exception ex)
		{
			oneShotError = "Error: " + ex.Message;
		}
		finally
		{
			isStartingOneShot = false;
			StateHasChanged();
		}
	}

	private async Task LaunchWeeklyChallenge()
	{
		if (weeklyChallenge == null || isStartingWeekly)
		{
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(weeklyDeckIdInput, out var deckId))
		{
			weeklyError = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";
			return;
		}
		isStartingWeekly = true;
		weeklyError = null;
		StateHasChanged();
		try
		{
			ValidateDeckRequest value = new ValidateDeckRequest
			{
				DeckId = deckId
			};
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", value);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				weeklyError = "Failed to validate deck";
				return;
			}
			DeckValidationResponse validation = await httpResponseMessage.Content.ReadFromJsonAsync<DeckValidationResponse>();
			if (validation == null || !validation.IsValid)
			{
				weeklyError = validation?.Error ?? "Invalid deck";
				return;
			}
			try
			{
				await Recents.RememberAsync(deckId, validation.HeroName, validation.Aspect, validation.Aspect2, validation.DeckName);
			}
			catch
			{
			}
			List<string> list = new List<string>();
			List<string> list2 = list;
			string text = weeklyStandard;
			string item;
			if (text == "Standard II")
			{
				item = "Standard II";
			}
			else
			{
				item = ((!(text == "Standard III")) ? "Standard" : "Standard III");
			}
			list2.Add(item);
			List<string> difficultyModules = list;
			string baseDifficulty = "Standard";
			if (!string.IsNullOrEmpty(weeklyExpert))
			{
				baseDifficulty = "Expert";
				difficultyModules.Add((weeklyExpert == "Expert II") ? "Expert II" : "Expert");
			}
			await DailyService.RecordWeeklyAssignmentAsync(activeWeeklyStart, weeklyChallenge.Id);
			int ladderExpertLevel;
			if (weeklyFriends > 0)
			{
				if (weeklyExtraSeats.Count > 0)
				{
					weeklyError = "An online table seats one hero per person for now: remove the extra hands or the friends.";
					return;
				}
				string ladderId = DailyService.GetWeeklyChallengeId(activeWeeklyStart);
				text = weeklyStandard;
				int num = ((text == "Standard II") ? 2 : ((!(text == "Standard III")) ? 1 : 3));
				int ladderStandard = num;
				text = weeklyExpert;
				num = ((text == "Expert I") ? 1 : ((text == "Expert II") ? 2 : 0));
				int ladderExpert = num;
				IGameApiService gameApi = GameApi;
				string name = "Weekly - " + weeklyChallenge.Villain;
				string villainId = weeklyChallenge.VillainId;
				List<string> modules = difficultyModules.Concat(weeklyChallenge.ModuleIds).ToList();
				string difficulty = baseDifficulty;
				string? heroId = validation.HeroName ?? "";
				string? aspect = validation.Aspect;
				long? deckId2 = deckId;
				string? mainSchemeStage = weeklyChallenge.MainSchemeStage1;
				string? mainSchemeStage2 = weeklyChallenge.MainSchemeStage2;
				int friends = weeklyFriends;
				item = ladderId;
				num = ladderStandard;
				ladderExpertLevel = ladderExpert;
				Dictionary<string, int> deckSlots = launchDeckSlots;
				string tableId = await TableLauncher.OpenAsync(gameApi, name, villainId, modules, difficulty, heroId, aspect, deckId2, mainSchemeStage, mainSchemeStage2, friends, null, endeavorExpert: false, 1, 0, null, item, num, ladderExpertLevel, deckSlots);
				if (tableId == null)
				{
					weeklyError = "Could not open the table.";
					return;
				}
				try
				{
					await ProgressService.StartChallengeAsync(ladderId, baseDifficulty, tableId, ladderStandard, ladderExpert);
				}
				catch
				{
				}
				Navigation.NavigateTo("/game/" + tableId);
				return;
			}
			PlayPresetChallengeRequest request = new PlayPresetChallengeRequest
			{
				Name = "Weekly - " + (validation.HeroName ?? "Hero") + " vs " + weeklyChallenge.Villain,
				HeroId = (validation.HeroName ?? ""),
				VillainId = weeklyChallenge.VillainId,
				ModuleIds = difficultyModules.Concat(weeklyChallenge.ModuleIds).ToList(),
				Difficulty = baseDifficulty,
				DeckId = deckId,
				DeckSlots = launchDeckSlots,
				Aspect = validation.Aspect,
				ExtraSeats = weeklyExtraSeats,
				MainSchemeStage1 = weeklyChallenge.MainSchemeStage1,
				MainSchemeStage2 = weeklyChallenge.MainSchemeStage2
			};
			HttpResponseMessage httpResponseMessage2 = await Http.PostAsJsonAsync("api/challenge/play-preset", request);
			if (!httpResponseMessage2.IsSuccessStatusCode)
			{
				weeklyError = "Failed to start: " + await httpResponseMessage2.Content.ReadAsStringAsync();
				return;
			}
			PresetChallengeResponse result = await httpResponseMessage2.Content.ReadFromJsonAsync<PresetChallengeResponse>();
			if (result == null || string.IsNullOrEmpty(result.GameSessionId))
			{
				weeklyError = "Failed to create game";
				return;
			}
			text = weeklyStandard;
			ladderExpertLevel = ((text == "Standard II") ? 2 : ((!(text == "Standard III")) ? 1 : 3));
			int weeklyStandardLevel = ladderExpertLevel;
			text = weeklyExpert;
			ladderExpertLevel = ((text == "Expert I") ? 1 : ((text == "Expert II") ? 2 : 0));
			int weeklyExpertLevel = ladderExpertLevel;
			try
			{
				await ProgressService.StartChallengeAsync(DailyService.GetWeeklyChallengeId(activeWeeklyStart), baseDifficulty, result.GameSessionId, weeklyStandardLevel, weeklyExpertLevel);
			}
			catch
			{
			}
			await LastGameSetupStorage.SaveAsync(JS, result.GameSessionId, request, new LastGameSetupStorage.ChallengeContext
			{
				ChallengeId = DailyService.GetWeeklyChallengeId(activeWeeklyStart),
				Difficulty = baseDifficulty,
				StandardLevel = weeklyStandardLevel,
				ExpertLevel = weeklyExpertLevel
			});
			Navigation.NavigateTo("/game/" + result.GameSessionId);
		}
		catch (Exception ex)
		{
			weeklyError = "Error: " + ex.Message;
		}
		finally
		{
			isStartingWeekly = false;
			StateHasChanged();
		}
	}

	private string FormatDifficulty(int diff)
	{
		if (diff > 0)
		{
			return $"+{diff} Harder";
		}
		if (diff < 0)
		{
			return $"{diff} Easier";
		}
		return "Default";
	}

	private async Task ShareDailyChallenge()
	{
		if (todaysChallenge == null)
		{
			return;
		}
		try
		{
			string relativeUri = $"/test?daily={activeDailyDate:yyyy-MM-dd}";
			string url = Navigation.ToAbsoluteUri(relativeUri).ToString();
			string text = ComposeChallengeShareText($"Today's Marvel Champions Challenge ({activeDailyDate:dddd, MMM d})", todaysChallenge, url);
			await CopyShareTextAsync(text);
			justCopied = true;
			StateHasChanged();
			await Task.Delay(1800);
			justCopied = false;
			StateHasChanged();
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Couldn't share: " + ex.Message);
		}
	}

	private async Task ShareOneShot()
	{
		if (oneShot == null)
		{
			return;
		}
		try
		{
			string text = Navigation.ToAbsoluteUri("/?oneshot=" + oneShot.Id).ToString();
			List<string> list = new List<string>
			{
				oneShotDone ? ("I beat " + oneShot.Name + ", FFG's weekly Marvel Champions one-shot.") : (oneShot.Name + ", FFG's weekly Marvel Champions one-shot."),
				""
			};
			list.AddRange(oneShot.Text);
			list.Add("");
			list.Add("Play it with the rules enforced: " + text);
			await CopyShareTextAsync(string.Join("\n", list));
			justCopiedOneShot = true;
			StateHasChanged();
			await Task.Delay(1800);
			justCopiedOneShot = false;
			StateHasChanged();
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Couldn't share: " + ex.Message);
		}
	}

	private async Task ShareWeeklyChallenge()
	{
		if (weeklyChallenge == null)
		{
			return;
		}
		try
		{
			string relativeUri = $"/test?weekly={activeWeeklyStart:yyyy-MM-dd}";
			string url = Navigation.ToAbsoluteUri(relativeUri).ToString();
			string text = ComposeChallengeShareText($"This Week's Marvel Champions Challenge (week of {activeWeeklyStart:MMM d})", weeklyChallenge, url);
			await CopyShareTextAsync(text);
			justCopiedWeekly = true;
			StateHasChanged();
			await Task.Delay(1800);
			justCopiedWeekly = false;
			StateHasChanged();
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Couldn't share: " + ex.Message);
		}
	}

	private static string ComposeChallengeShareText(string eyebrow, VTChallenge challenge, string url)
	{
		List<string> list = new List<string>();
		list.Add("\ud83c\udfaf " + eyebrow);
		list.Add("\"" + challenge.Name + "\"");
		list.Add("");
		string text = "⚔\ufe0f vs " + challenge.Villain;
		if (challenge.Modules.Any())
		{
			text = text + " with " + string.Join(" + ", challenge.Modules);
		}
		list.Add(text);
		List<string> list2 = new List<string>();
		int difficulty = challenge.Difficulty;
		if (difficulty != 0)
		{
			list2.Add((difficulty > 0) ? $"+{difficulty} difficulty" : $"{difficulty} difficulty");
		}
		else
		{
			list2.Add("Standard difficulty");
		}
		if (challenge.Cycle > 0)
		{
			list2.Add($"Cycle {challenge.Cycle}");
		}
		if (list2.Count > 0)
		{
			list.Add("\ud83d\udcca " + string.Join(" · ", list2));
		}
		if (!string.IsNullOrWhiteSpace(challenge.Notes))
		{
			list.Add("");
			list.Add(challenge.Notes.Trim());
		}
		list.Add("");
		list.Add("Bring any hero, any aspect. Try it: " + url);
		return string.Join("\n", list);
	}

	private async Task CopyShareTextAsync(string text)
	{
		try
		{
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", text);
		}
		catch
		{
			ToastService.ShowInfo(text, "Copy this:");
		}
	}

	private async Task HandleDeckKeyUp(KeyboardEventArgs e)
	{
		if (e.Key == "Enter")
		{
			await ValidateCustomDeck();
		}
	}

	private async Task ValidateCustomDeck()
	{
		if (string.IsNullOrWhiteSpace(marvelCdbDeckId))
		{
			deckValidation = null;
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(marvelCdbDeckId, out var deckId))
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
			ValidateDeckRequest value = new ValidateDeckRequest
			{
				DeckId = deckId
			};
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", value);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				deckValidation = await httpResponseMessage.Content.ReadFromJsonAsync<DeckValidationResponse>();
				if (deckValidation?.IsValid ?? false)
				{
					selectedMarvelCdbDeckId = deckId;
					marvelCdbDeckId = "";
					await Recents.RememberAsync(deckId, deckValidation.HeroName, deckValidation.Aspect, deckValidation.Aspect2, deckValidation.DeckName);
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

	private async Task UseRecentDeck(RecentDecksService.RecentDeck recent)
	{
		marvelCdbDeckId = recent.Id.ToString();
		await ValidateCustomDeck();
	}

	private void SelectVillain(string villainId)
	{
		selectedVillain = villainId;
		DropSkrullSetsIfNotSkrull();
		startGameError = null;
		SimpleVillain simpleVillain = villains.FirstOrDefault((SimpleVillain v) => v.Id == villainId);
		selectedModules.Clear();
		if (simpleVillain != null && simpleVillain.DefaultModules?.Any() == true)
		{
			foreach (string defaultModule in simpleVillain.DefaultModules)
			{
				selectedModules.Add(defaultModule);
			}
		}
		if (simpleVillain != null && simpleVillain.PreselectedModules?.Any() == true)
		{
			foreach (string preselectedModule in simpleVillain.PreselectedModules)
			{
				if (!selectedModules.Contains(preselectedModule))
				{
					selectedModules.Add(preselectedModule);
				}
			}
		}
		if (simpleVillain != null && simpleVillain.SetAsideModules?.Any() == true)
		{
			foreach (string setAsideModule in simpleVillain.SetAsideModules)
			{
				if (!selectedModules.Contains(setAsideModule))
				{
					selectedModules.Add(setAsideModule);
				}
			}
		}
		selectedMainSchemeStage1 = simpleVillain?.MainSchemeStage1Options?.FirstOrDefault();
		selectedMainSchemeStage2 = simpleVillain?.MainSchemeStage2Options?.FirstOrDefault();
	}

	private void ToggleModule(string moduleId)
	{
		SimpleVillain? simpleVillain = villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
		bool flag = simpleVillain != null && simpleVillain.DefaultModules?.Contains(moduleId) == true;
		bool flag2 = simpleVillain != null && simpleVillain.SetAsideModules?.Contains(moduleId) == true;
		if (selectedModules.Contains(moduleId))
		{
			if (!(flag | flag2))
			{
				selectedModules.Remove(moduleId);
			}
		}
		else if (selectedModules.Count < 7)
		{
			selectedModules.Add(moduleId);
		}
	}

	private void ClearNonDefaultModules()
	{
		SimpleVillain simpleVillain = villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
		List<string> defaults = simpleVillain?.DefaultModules ?? new List<string>();
		List<string> setAsides = simpleVillain?.SetAsideModules ?? new List<string>();
		selectedModules.RemoveAll((string m) => !defaults.Contains(m) && !setAsides.Contains(m));
	}

	private async Task LoadSavedScenariosAsync()
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-saved-scenarios" });
			savedScenarios = (string.IsNullOrEmpty(text) ? new List<SavedScenario>() : (JsonSerializer.Deserialize<List<SavedScenario>>(text, SavedScenarioJson) ?? new List<SavedScenario>()).Where((SavedScenario s) => s != null && !string.IsNullOrWhiteSpace(s.Name) && !string.IsNullOrWhiteSpace(s.Villain)).Take(30).ToList());
		}
		catch
		{
			savedScenarios = new List<SavedScenario>();
		}
	}

	private async Task StoreSavedScenariosAsync()
	{
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "mc-saved-scenarios", JsonSerializer.Serialize(savedScenarios, SavedScenarioJson));
		}
		catch
		{
			savedScenarioNote = "This browser blocked storage, so the change will be gone when you leave the page.";
		}
	}

	private async Task SaveCurrentScenario()
	{
		if (!CanSaveScenario)
		{
			return;
		}
		string name = savedScenarioName.Trim();
		if (name.Length > 40)
		{
			name = name.Substring(0, 40);
		}
		int num = savedScenarios.FindIndex((SavedScenario s) => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
		if (num < 0 && savedScenarios.Count >= 30)
		{
			savedScenarioNote = $"You have {30} saved setups, which is the limit. Delete one to save another.";
			return;
		}
		SimpleVillain currentVillain = CurrentVillain;
		HashSet<string> ownSets = (currentVillain?.DefaultModules ?? new List<string>()).Concat(currentVillain?.SetAsideModules ?? new List<string>()).ToHashSet();
		SavedScenario item = new SavedScenario
		{
			Name = name,
			Villain = selectedVillain,
			Modules = selectedModules.Where((string m) => !ownSets.Contains(m)).ToList(),
			Standard = (IsLeagueScenario ? null : selectedStandardDifficulty),
			Expert = (IsLeagueScenario ? null : selectedExpertDifficulty),
			League = (IsLeagueScenario ? new int?(leagueLevel) : ((int?)null))
		};
		if (num >= 0)
		{
			savedScenarios.RemoveAt(num);
		}
		savedScenarios.Insert(0, item);
		savedScenarioName = "";
		savedScenarioNote = ((num >= 0) ? ("Replaced " + name + ".") : null);
		await StoreSavedScenariosAsync();
	}

	private async Task DeleteSavedScenario(SavedScenario s)
	{
		savedScenarios.Remove(s);
		savedScenarioNote = null;
		await StoreSavedScenariosAsync();
	}

	private async Task LoadSavedScenario(SavedScenario s)
	{
		savedScenarioNote = null;
		SimpleVillain simpleVillain = villains.FirstOrDefault((SimpleVillain v) => v.Id == s.Villain);
		if (simpleVillain == null || !IsVillainOffered(simpleVillain))
		{
			savedScenarioNote = SavedVillainName(s.Villain) + " is not in the villain list any more, so " + s.Name + " was not loaded.";
			return;
		}
		SelectVillain(simpleVillain.Id);
		ClearNonDefaultModules();
		List<string> leftOut = new List<string>();
		foreach (string id in s.Modules ?? new List<string>())
		{
			if (!selectedModules.Contains(id))
			{
				SimpleModule simpleModule = availableModules.FirstOrDefault((SimpleModule a) => a.Id == id);
				if (simpleModule == null || !IsModuleOfferable(simpleModule) || Custom.HidesModule(simpleModule) || selectedModules.Count >= 7)
				{
					leftOut.Add(SavedModuleName(id));
				}
				else
				{
					selectedModules.Add(id);
				}
			}
		}
		if (selectedModules.Any((string text3) =>
		{
			SimpleModule simpleModule2 = availableModules.FirstOrDefault((SimpleModule m) => m.Id == text3);
			return simpleModule2 != null && !IsOnLeaderSide(simpleModule2);
		}))
		{
			customSideSetsOnly = false;
		}
		if (IsLeagueScenario)
		{
			int? league = s.League;
			if (league.HasValue)
			{
				int valueOrDefault = league.GetValueOrDefault();
				switch (valueOrDefault)
				{
				case 1:
				case 2:
				case 3:
				case 4:
				case 5:
				case 6:
					leagueLevel = valueOrDefault;
					break;
				}
			}
		}
		else
		{
			string standard = s.Standard;
			string text = ((standard != null && (EnabledStandardOptions.Contains(standard) || (standard == "Standard Skrull" && IsSkrullScenario))) ? standard : EnabledStandardOptions.First());
			string standard2 = s.Standard;
			if (standard2 != null && standard2 != text)
			{
				leftOut.Add(standard2);
			}
			string expert = s.Expert;
			string text2 = ((expert != null && (EnabledExpertOptions.Contains(expert) || (expert == "Expert Skrull" && IsSkrullScenario))) ? expert : null);
			string expert2 = s.Expert;
			if (expert2 != null && text2 == null)
			{
				leftOut.Add(expert2);
			}
			selectedStandardDifficulty = text;
			selectedExpertDifficulty = text2;
			await SaveRememberedDifficultyAsync(text, text2);
		}
		if (leftOut.Count > 0)
		{
			savedScenarioNote = ((leftOut.Count == 1) ? ("Loaded without " + leftOut[0] + ", which is no longer offered here.") : ("Loaded without " + string.Join(", ", leftOut) + ", which are no longer offered here."));
		}
	}

	private static string SavedVillainName(string id)
	{
		return OfficialCatalog.Villains.FirstOrDefault((SimpleVillain v) => v.Id == id)?.Name ?? id;
	}

	private static string SavedModuleName(string id)
	{
		return OfficialCatalog.Modules.FirstOrDefault((SimpleModule m) => m.Id == id)?.Name ?? id;
	}

	private static string SavedScenarioSummary(SavedScenario s)
	{
		List<string> list = new List<string> { SavedVillainName(s.Villain) };
		List<string> modules = s.Modules;
		if (modules != null && modules.Count > 0)
		{
			list.Add(string.Join(", ", s.Modules.Select(SavedModuleName)));
		}
		int? league = s.League;
		if (league.HasValue)
		{
			int valueOrDefault = league.GetValueOrDefault();
			list.Add($"League level {valueOrDefault}");
		}
		else if (s.Standard != null)
		{
			list.Add((s.Expert == null) ? s.Standard : (s.Standard + ", " + s.Expert));
		}
		return string.Join(" · ", list);
	}

	private List<SimpleVillain> GetFilteredVillains()
	{
		IEnumerable<SimpleVillain> source = villains.Where(IsVillainOffered);
		if (!string.IsNullOrWhiteSpace(villainSearchTerm))
		{
			source = source.Where((SimpleVillain v) => v.Name.Contains(villainSearchTerm, StringComparison.OrdinalIgnoreCase) || v.SearchAliases.Any((string a) => a.Contains(villainSearchTerm, StringComparison.OrdinalIgnoreCase)));
		}
		return source.ToList();
	}

	private bool IsVillainOffered(SimpleVillain v)
	{
		if (IsGrantedPrivate(v.Id, v.Name) || (!RandomExcludedVillains.Contains(v.Id) && !randomizerConfig.DisabledVillainIds.Contains(v.Id)))
		{
			return !Custom.HidesVillain(v);
		}
		return false;
	}

	private List<SimpleModule> GetFilteredModules()
	{
		IEnumerable<SimpleModule> source = availableModules.AsEnumerable();
		if (!showNemesisSets)
		{
			source = source.Where((SimpleModule m) => !m.IsNemesis);
		}
		if (!string.IsNullOrWhiteSpace(moduleSearchTerm))
		{
			source = source.Where((SimpleModule m) => m.Name.Contains(moduleSearchTerm, StringComparison.OrdinalIgnoreCase));
		}
		source = source.Where(IsModuleOfferable);
		source = source.Where(IsOnLeaderSide);
		source = source.Where((SimpleModule m) => !Custom.HidesModule(m));
		return source.OrderBy((SimpleModule m) => m.Name).ToList();
	}

	private bool IsOnLeaderSide(SimpleModule m)
	{
		if (!customSideSetsOnly || m.IsNemesis)
		{
			return true;
		}
		SimpleVillain currentVillain = CurrentVillain;
		CivilWarCatalog.Leader leader = CivilWarCatalog.LeaderById(currentVillain?.Id);
		if (leader == null)
		{
			return true;
		}
		List<string> defaultModules = currentVillain.DefaultModules;
		if (defaultModules == null || !defaultModules.Contains(m.Id))
		{
			List<string> setAsideModules = currentVillain.SetAsideModules;
			if (setAsideModules == null || !setAsideModules.Contains(m.Id))
			{
				return CivilWarCatalog.ModulesFor(leader.Side).Contains(m.Id);
			}
		}
		return true;
	}

	private void SetSideSetsOnly(bool on)
	{
		customSideSetsOnly = on;
		if (!on)
		{
			return;
		}
		selectedModules.RemoveAll((string id) =>
		{
			SimpleModule simpleModule = availableModules.FirstOrDefault((SimpleModule m) => m.Id == id);
			return simpleModule != null && !IsOnLeaderSide(simpleModule);
		});
	}

	private bool IsModuleOfferable(SimpleModule m)
	{
		SimpleVillain currentVillain = CurrentVillain;
		if (currentVillain != null)
		{
			List<string> defaultModules = currentVillain.DefaultModules;
			if (defaultModules == null || !defaultModules.Contains(m.Id))
			{
				List<string> setAsideModules = currentVillain.SetAsideModules;
				if (setAsideModules == null || !setAsideModules.Contains(m.Id))
				{
					List<string> moduleChoicePool = currentVillain.ModuleChoicePool;
					if (moduleChoicePool == null || !moduleChoicePool.Contains(m.Id))
					{
						goto IL_005a;
					}
				}
			}
			return true;
		}
		goto IL_005a;
		IL_005a:
		if (IsGrantedPrivate(m.Id, m.Name))
		{
			return true;
		}
		if (!RandomExcludedModules.Contains(m.Id))
		{
			return !randomizerConfig.DisabledModuleIds.Contains(m.Id);
		}
		return false;
	}

	private async Task RestoreRememberedDifficultyAsync()
	{
		try
		{
			var (text, text2) = await DifficultyPrefs.GetAsync();
			bool flag;
			switch (text)
			{
			case "Standard I":
			case "Standard II":
			case "Standard III":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				selectedStandardDifficulty = text;
				dailyStandard = text;
				weeklyStandard = text;
				randomStandard = text;
				sharedStandard = text;
			}
			if ((text2 == "Expert I" || text2 == "Expert II") ? true : false)
			{
				selectedExpertDifficulty = text2;
				dailyExpert = text2;
				weeklyExpert = text2;
				randomExpert = text2;
				sharedExpert = text2;
			}
		}
		catch
		{
		}
	}

	private async Task SaveRememberedDifficultyAsync(string standard, string? expert)
	{
		try
		{
			await DifficultyPrefs.SaveAsync(standard, expert);
		}
		catch
		{
		}
	}

	private Task PersistDailyDifficulty()
	{
		return SaveRememberedDifficultyAsync(dailyStandard, dailyExpert);
	}

	private Task PersistWeeklyDifficulty()
	{
		return SaveRememberedDifficultyAsync(weeklyStandard, weeklyExpert);
	}

	private Task PersistRandomDifficulty()
	{
		return SaveRememberedDifficultyAsync(randomStandard, randomExpert);
	}

	private Task PersistSharedDifficulty()
	{
		return SaveRememberedDifficultyAsync(sharedStandard, sharedExpert);
	}

	private Task LaunchDailyShared()
	{
		dailyDeckIdInput = sharedDeckIdInput;
		launchDeckSlots = sharedDeckSlots;
		dailyStandard = sharedStandard;
		dailyExpert = sharedExpert;
		dailyExtraSeats = sharedExtraSeats;
		dailyFriends = sharedFriends;
		return LaunchDailyChallenge();
	}

	private Task LaunchWeeklyShared()
	{
		weeklyDeckIdInput = sharedDeckIdInput;
		launchDeckSlots = sharedDeckSlots;
		weeklyStandard = sharedStandard;
		weeklyExpert = sharedExpert;
		weeklyExtraSeats = sharedExtraSeats;
		weeklyFriends = sharedFriends;
		return LaunchWeeklyChallenge();
	}

	private Task LaunchRandomShared()
	{
		randomDeckIdInput = sharedDeckIdInput;
		launchDeckSlots = sharedDeckSlots;
		randomStandard = sharedStandard;
		randomExpert = sharedExpert;
		randomExtraSeats = sharedExtraSeats;
		randomFriends = sharedFriends;
		return LaunchRandomScenario();
	}

	private async Task LoadRandomizerConfigAsync()
	{
		try
		{
			randomizerConfig = (await Http.GetFromJsonAsync<RandomizerConfigDto>("api/randomizer/config")) ?? new RandomizerConfigDto();
			if (!EnabledStandardOptions.Contains(randomStandard))
			{
				randomStandard = EnabledStandardOptions.First();
			}
			if (!string.IsNullOrEmpty(randomExpert) && !EnabledExpertOptions.Contains(randomExpert))
			{
				randomExpert = "";
			}
			if (!EnabledStandardOptions.Contains(sharedStandard))
			{
				sharedStandard = EnabledStandardOptions.First();
			}
			if (!string.IsNullOrEmpty(sharedExpert) && !EnabledExpertOptions.Contains(sharedExpert))
			{
				sharedExpert = "";
			}
			if (!EnabledStandardOptions.Contains(selectedStandardDifficulty))
			{
				selectedStandardDifficulty = EnabledStandardOptions.First();
			}
			if (!string.IsNullOrEmpty(selectedExpertDifficulty) && !EnabledExpertOptions.Contains(selectedExpertDifficulty))
			{
				selectedExpertDifficulty = null;
			}
		}
		catch
		{
		}
	}

	private Task OnRandomDifficultyChanged()
	{
		return PersistRandomDifficulty();
	}

	private void RollScenario()
	{
		randomError = null;
		List<SimpleVillain> list = villains.Where((SimpleVillain v) => !RandomExcludedVillains.Contains(v.Id) && !randomizerConfig.DisabledVillainIds.Contains(v.Id) && !Custom.HidesVillain(v)).ToList();
		if (list.Count == 0)
		{
			randomError = "No villains are enabled for the randomizer.";
			return;
		}
		SimpleVillain simpleVillain = list[Random.Shared.Next(list.Count)];
		List<string> first = simpleVillain.DefaultModules ?? new List<string>();
		List<string> second = new List<string>();
		if (simpleVillain.HasModuleChoice)
		{
			second = simpleVillain.ModuleChoicePool.Where(id => !randomizerConfig.DisabledModuleIds.Contains(id)).OrderBy((string _) => Random.Shared.Next()).Take(simpleVillain.RequiredModuleChoices(PlayerCount)).ToList();
		}
		int count;
		if (RandomModuleCountOverrides.TryGetValue(simpleVillain.Id, out var value))
		{
			count = value;
		}
		else if (simpleVillain.HasModuleChoice)
		{
			count = simpleVillain.PreselectedModules?.Count ?? 0;
		}
		else
		{
			count = ((simpleVillain.RecommendedRandomCount >= 0) ? simpleVillain.RecommendedRandomCount : Math.Max(1, simpleVillain.PreselectedModules?.Count ?? 0));
		}
		HashSet<string> taken = new HashSet<string>(first.Concat(simpleVillain.SetAsideModules ?? new List<string>()).Concat(second), StringComparer.OrdinalIgnoreCase);
		List<string> second2 = (from m in (from _ in availableModules
				where !_.IsNemesis && !taken.Contains(_.Id) && !RandomExcludedModules.Contains(_.Id) && !randomizerConfig.DisabledModuleIds.Contains(_.Id) && !Custom.HidesModule(_)
				orderby Random.Shared.Next()
				select _).Take(count)
			select m.Id).ToList();
		rolledVillain = simpleVillain;
		rolledRequestModuleIds = first.Concat(second).Concat(second2).ToList();
		rolledModuleNames = (from id in rolledRequestModuleIds.Concat(simpleVillain.SetAsideModules ?? new List<string>())
			select availableModules.FirstOrDefault((SimpleModule m) => m.Id == id)?.Name ?? id).ToList();
		rolledStage1 = ((simpleVillain.MainSchemeStage1Options.Count > 0) ? simpleVillain.MainSchemeStage1Options[Random.Shared.Next(simpleVillain.MainSchemeStage1Options.Count)] : null);
		rolledStage2 = ((simpleVillain.MainSchemeStage2Options.Count > 0) ? simpleVillain.MainSchemeStage2Options[Random.Shared.Next(simpleVillain.MainSchemeStage2Options.Count)] : null);
	}

	private async Task LaunchRandomScenario()
	{
		if (isStartingRandom || rolledVillain == null)
		{
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(randomDeckIdInput, out var deckId))
		{
			randomError = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";
			return;
		}
		isStartingRandom = true;
		randomError = null;
		StateHasChanged();
		try
		{
			ValidateDeckRequest value = new ValidateDeckRequest
			{
				DeckId = deckId
			};
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", value);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				randomError = "Failed to validate deck";
				return;
			}
			DeckValidationResponse validation = await httpResponseMessage.Content.ReadFromJsonAsync<DeckValidationResponse>();
			if (validation == null || !validation.IsValid)
			{
				randomError = validation?.Error ?? "Invalid deck";
				return;
			}
			try
			{
				await Recents.RememberAsync(deckId, validation.HeroName, validation.Aspect, validation.Aspect2, validation.DeckName);
			}
			catch
			{
			}
			SimpleVillain simpleVillain = rolledVillain;
			List<string> list = new List<string>();
			List<string> list2 = list;
			string text = randomStandard;
			string item;
			if (text == "Standard II")
			{
				item = "Standard II";
			}
			else
			{
				item = ((!(text == "Standard III")) ? "Standard" : "Standard III");
			}
			list2.Add(item);
			List<string> list3 = list;
			string text2 = "Standard";
			if (!string.IsNullOrEmpty(randomExpert))
			{
				text2 = "Expert";
				list3.Add((randomExpert == "Expert II") ? "Expert II" : "Expert");
			}
			if (randomExtraSeats.Count > 0 || randomFriends > 0)
			{
				list3.Add("team-up-swap");
			}
			if (randomFriends > 0)
			{
				if (randomExtraSeats.Count > 0)
				{
					randomError = "An online table seats one hero per person for now: remove the extra hands or the friends.";
					return;
				}
				IGameApiService gameApi = GameApi;
				string name = "Random - " + simpleVillain.Name;
				string id = simpleVillain.Id;
				List<string> modules = list3.Concat(rolledRequestModuleIds).ToList();
				string difficulty = text2;
				string? heroId = validation.HeroName ?? "";
				string? aspect = validation.Aspect;
				long? deckId2 = deckId;
				string? mainSchemeStage = rolledStage1;
				string? mainSchemeStage2 = rolledStage2;
				int friends = randomFriends;
				Dictionary<string, int> deckSlots = launchDeckSlots;
				string text3 = await TableLauncher.OpenAsync(gameApi, name, id, modules, difficulty, heroId, aspect, deckId2, mainSchemeStage, mainSchemeStage2, friends, null, endeavorExpert: false, 1, 0, null, null, 1, 0, deckSlots);
				if (text3 == null)
				{
					randomError = "Could not open the table.";
				}
				else
				{
					Navigation.NavigateTo("/game/" + text3);
				}
				return;
			}
			PlayPresetChallengeRequest request = new PlayPresetChallengeRequest
			{
				Name = "Random - " + (validation.HeroName ?? "Hero") + " vs " + simpleVillain.Name,
				HeroId = (validation.HeroName ?? ""),
				VillainId = simpleVillain.Id,
				ModuleIds = list3.Concat(rolledRequestModuleIds).ToList(),
				Difficulty = text2,
				DeckId = deckId,
				DeckSlots = launchDeckSlots,
				Aspect = validation.Aspect,
				ExtraSeats = randomExtraSeats,
				MainSchemeStage1 = rolledStage1,
				MainSchemeStage2 = rolledStage2
			};
			HttpResponseMessage httpResponseMessage2 = await Http.PostAsJsonAsync("api/challenge/play-preset", request);
			if (!httpResponseMessage2.IsSuccessStatusCode)
			{
				randomError = "Failed to start: " + await httpResponseMessage2.Content.ReadAsStringAsync();
				return;
			}
			PresetChallengeResponse result = await httpResponseMessage2.Content.ReadFromJsonAsync<PresetChallengeResponse>();
			if (result == null || string.IsNullOrEmpty(result.GameSessionId))
			{
				randomError = "Failed to create game";
				return;
			}
			await LastGameSetupStorage.SaveAsync(JS, result.GameSessionId, request);
			Navigation.NavigateTo("/game/" + result.GameSessionId);
		}
		catch (Exception ex)
		{
			randomError = "Error: " + ex.Message;
		}
		finally
		{
			isStartingRandom = false;
			StateHasChanged();
		}
	}

	private async Task SetStandardDifficulty(string difficulty)
	{
		selectedStandardDifficulty = difficulty;
		await SaveRememberedDifficultyAsync(selectedStandardDifficulty, selectedExpertDifficulty);
	}

	private async Task ToggleExpert(string difficulty)
	{
		selectedExpertDifficulty = ((selectedExpertDifficulty == difficulty) ? null : difficulty);
		await SaveRememberedDifficultyAsync(selectedStandardDifficulty, selectedExpertDifficulty);
	}

	private string GetBaseDifficulty()
	{
		if (IsLeagueScenario)
		{
			return ModokLeagueS6Levels.Difficulty(leagueLevel);
		}
		if (string.IsNullOrEmpty(selectedExpertDifficulty))
		{
			return "Standard";
		}
		return "Expert";
	}

	private List<string> GetDifficultyModules()
	{
		if (IsLeagueScenario)
		{
			List<string> list = ModokLeagueS6Levels.SetupModules(leagueLevel);
			AddSetupOptions(list);
			return list;
		}
		List<string> list2 = new List<string>();
		string text;
		switch (selectedStandardDifficulty)
		{
		case "Standard I":
			text = "Standard";
			break;
		case "Standard II":
			text = "Standard II";
			break;
		case "Standard III":
			text = "Standard III";
			break;
		case "Standard Skrull":
			if (IsSkrullScenario)
			{
				text = "Standard Skrull";
				break;
			}
			goto default;
		default:
			text = "Standard";
			break;
		}
		string item = text;
		list2.Add(item);
		if (!string.IsNullOrEmpty(selectedExpertDifficulty))
		{
			string text2;
			switch (selectedExpertDifficulty)
			{
			case "Expert I":
				text2 = "Expert";
				break;
			case "Expert II":
				text2 = "Expert II";
				break;
			case "Expert Skrull":
				if (IsSkrullScenario)
				{
					text2 = "Expert Skrull";
					break;
				}
				goto default;
			default:
				text2 = "Expert";
				break;
			}
			string item2 = text2;
			list2.Add(item2);
		}
		if (customHeroic > 0)
		{
			list2.Add(GameModeTokens.Heroic(customHeroic));
		}
		if (customEscalation > 0)
		{
			list2.Add(GameModeTokens.Escalation(customEscalation));
		}
		if (customSkirmish > 0)
		{
			list2.Add(GameModeTokens.Skirmish(customSkirmish));
		}
		AddSetupOptions(list2);
		return list2;
	}

	private void AddSetupOptions(List<string> modules)
	{
		if (customUnseen > 0)
		{
			SimpleVillain? currentVillain = CurrentVillain;
			if (currentVillain == null || !currentVillain.HasModuleChoice)
			{
				modules.Add(GameModeTokens.Unseen(customUnseen));
			}
		}
		if (customTeamUpSwap && customMode != CustomMode.Solo)
		{
			modules.Add("team-up-swap");
		}
		if (customSideSetsOnly && CivilWarCatalog.LeaderById(CurrentVillain?.Id) != null)
		{
			modules.Add("side-sets-only");
		}
		if (customDoomMode && IsDoctorDoom && !string.IsNullOrEmpty(selectedExpertDifficulty))
		{
			modules.Add("doom-mode");
		}
		foreach (StartingEnvironmentOption item in StartingEnvironments.Options.Where((StartingEnvironmentOption o) => customStartEnvironments.Contains(o.Id)))
		{
			modules.Add(GameModeTokens.StartEnvironment(item.Id));
		}
	}

	private void DropSkrullSetsIfNotSkrull()
	{
		if (!IsSkrullScenario)
		{
			if (selectedStandardDifficulty == "Standard Skrull")
			{
				selectedStandardDifficulty = EnabledStandardOptions.First();
			}
			if (selectedExpertDifficulty == "Expert Skrull")
			{
				selectedExpertDifficulty = null;
			}
		}
	}

	private void ToggleStartEnvironment(string id, bool on)
	{
		if (on)
		{
			customStartEnvironments.Add(id);
		}
		else
		{
			customStartEnvironments.Remove(id);
		}
	}

	private async Task StartMultiHandedGame(List<string> regularModules)
	{
		string gameId = Guid.NewGuid().ToString();
		List<LocalPlayerSetup> list = new List<LocalPlayerSetup>
		{
			new LocalPlayerSetup
			{
				PlayerId = "local_1",
				HeroId = (deckValidation?.HeroName ?? ""),
				Aspect = (deckValidation?.Aspect ?? "aggression"),
				MarvelCdbDeckId = selectedMarvelCdbDeckId
			}
		};
		list.AddRange(extraSeats.Select((ExtraSeat seat, int i) => new LocalPlayerSetup
		{
			PlayerId = $"local_{i + 2}",
			HeroId = (seat.Validation?.HeroName ?? ""),
			Aspect = (seat.Validation?.Aspect ?? "aggression"),
			MarvelCdbDeckId = seat.DeckId
		}));
		CreateLocalGameRequest request = new CreateLocalGameRequest
		{
			GameId = gameId,
			Players = list,
			VillainId = selectedVillain,
			Modules = GetDifficultyModules().Concat(regularModules).ToList(),
			Difficulty = GetBaseDifficulty(),
			MainSchemeStage1 = LaunchStage1,
			MainSchemeStage2 = LaunchStage2,
			FirstPlayerSeat = customFirstPlayer
		};
		if (await GameApi.CreateLocalMultiplayerGameAsync(request) == null)
		{
			startGameError = "Failed to create game.";
			return;
		}
		await LastGameSetupStorage.SaveAsync(JS, gameId, request, null, "api/game/local");
		Navigation.NavigateTo("/game/" + gameId);
	}

	private async Task LoadOpenTablesAsync()
	{
		try
		{
			tableNotices = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-table-notices" }) != "off";
		}
		catch
		{
		}
		try
		{
			listMyGames = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc.watch.listMyGames" }) == "on";
		}
		catch
		{
		}
		try
		{
			hiddenHome = ((await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-home-hidden" })) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
		}
		catch
		{
		}
		openTables = await GameApi.GetOpenTablesAsync();
		publicGames = await GameApi.GetPublicGamesAsync();
	}

	private bool HomeShown(string id)
	{
		return !hiddenHome.Contains(id);
	}

	private async Task ToggleHomeSection(string id)
	{
		if (!hiddenHome.Remove(id))
		{
			hiddenHome.Add(id);
		}
		hiddenHome = new HashSet<string>(hiddenHome);
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "mc-home-hidden", string.Join(",", hiddenHome));
		}
		catch
		{
		}
	}

	private async Task ToggleListMyGames(ChangeEventArgs e)
	{
		Play play = this;
		object value = e.Value;
		play.listMyGames = value is bool && (bool)value;
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "mc.watch.listMyGames", listMyGames ? "on" : "off");
		}
		catch
		{
		}
	}

	private void WatchGame(string id)
	{
		Navigation.NavigateTo("/game/" + id + "?spectate=true");
	}

	private void JoinTable(string id)
	{
		Navigation.NavigateTo("/game/" + id);
	}

	private async Task ToggleTableNotices(ChangeEventArgs e)
	{
		Play play = this;
		object value = e.Value;
		play.tableNotices = value is bool && (bool)value;
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "mc-table-notices", tableNotices ? "on" : "off");
		}
		catch
		{
		}
		OpenTableNotice.NotifySettingChanged();
	}

	private static string Ago(DateTime utc)
	{
		int num = (int)Math.Max(0.0, (DateTime.UtcNow - utc).TotalMinutes);
		if (num >= 1)
		{
			if (num < 60)
			{
				return $"{num} min ago";
			}
			return $"{num / 60} h ago";
		}
		return "just now";
	}

	public void Dispose()
	{
		openTablesTimer?.Dispose();
		Navigation.LocationChanged -= OnLocationChanged;
	}

	private async Task JoinByCode()
	{
		string code = tableCode.Trim().ToUpperInvariant().Replace("-", "");
		if (code.Length < 4 || joiningByCode)
		{
			return;
		}
		joiningByCode = true;
		tableCodeError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.GetAsync("api/game/code/" + Uri.EscapeDataString(code));
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				TableByCode tableByCode = await httpResponseMessage.Content.ReadFromJsonAsync<TableByCode>();
				if (!string.IsNullOrEmpty(tableByCode?.GameId))
				{
					Navigation.NavigateTo("/game/" + tableByCode.GameId);
					return;
				}
			}
			HttpResponseMessage httpResponseMessage2 = await Http.GetAsync("api/campaigns/invites/" + Uri.EscapeDataString(code));
			if (httpResponseMessage2.IsSuccessStatusCode)
			{
				Navigation.NavigateTo("/campaigns/join/" + Uri.EscapeDataString(code));
			}
			else
			{
				tableCodeError = ((httpResponseMessage2.StatusCode == HttpStatusCode.Unauthorized) ? "No open table has that code. If it's a campaign code, sign in and try again." : "No open table or campaign has that code. Check it with the host.");
			}
		}
		catch (Exception ex)
		{
			tableCodeError = ex.Message;
		}
		finally
		{
			joiningByCode = false;
		}
	}

	private async Task StartOnlineGame()
	{
		if (!ModuleChoiceRequirementMet || !CanStartCustom)
		{
			return;
		}
		isStartingGame = true;
		startGameError = null;
		StateHasChanged();
		try
		{
			SimpleVillain simpleVillain = villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
			List<string> setAsideModules = simpleVillain?.SetAsideModules ?? new List<string>();
			List<string> second = selectedModules.Where((string m) => !setAsideModules.Contains(m)).ToList();
			bool flag = (simpleVillain != null && simpleVillain.MainSchemeStage1Options?.Any() == true) || (simpleVillain != null && simpleVillain.MainSchemeStage2Options?.Any() == true);
			CreateGameRequest openedTable = null;
			IGameApiService gameApi = GameApi;
			string name = (deckValidation?.HeroName ?? "Hero") + " vs " + (simpleVillain?.Name ?? selectedVillain);
			string? villainId = selectedVillain;
			List<string> modules = GetDifficultyModules().Concat(second).ToList();
			string baseDifficulty = GetBaseDifficulty();
			string? heroId = deckValidation?.HeroName ?? "";
			string? aspect = deckValidation?.Aspect;
			long? deckId = selectedMarvelCdbDeckId;
			string? mainSchemeStage = (flag ? LaunchStage1 : null);
			string? mainSchemeStage2 = (flag ? LaunchStage2 : null);
			int friends = onlineSeats - 1;
			Dictionary<string, int> deckSlots = customDeckSlots;
			string tableId = await TableLauncher.OpenAsync(gameApi, name, villainId, modules, baseDifficulty, heroId, aspect, deckId, mainSchemeStage, mainSchemeStage2, friends, null, endeavorExpert: false, 1, 0, null, null, 1, 0, deckSlots, (CreateGameRequest r) =>
			{
				openedTable = r;
			});
			if (string.IsNullOrEmpty(tableId))
			{
				startGameError = "Could not open an online table.";
				return;
			}
			if (openedTable != null)
			{
				await LastGameSetupStorage.SaveAsync(JS, tableId, openedTable, null, "api/game");
			}
			Navigation.NavigateTo("/game/" + tableId);
		}
		catch (Exception ex)
		{
			startGameError = "Could not open an online table: " + ex.Message;
		}
		finally
		{
			isStartingGame = false;
			StateHasChanged();
		}
	}

	private async Task StartCustomGame()
	{
		if (!ModuleChoiceRequirementMet)
		{
			SimpleVillain simpleVillain = villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
			startGameError = ((simpleVillain != null && simpleVillain.ExactModularCount > 0) ? $"{simpleVillain.Name} requires exactly {simpleVillain.ExactModularCount} modular sets (you have {ChosenModularCount}). Open Modular Sets to pick them." : $"{simpleVillain?.Name} requires choosing {simpleVillain?.RequiredModuleChoices(PlayerCount)} modular sets at {PlayerCount} player(s). Open Modular Sets to pick them.");
			StateHasChanged();
		}
		else
		{
			if (!CanStartCustom)
			{
				return;
			}
			isStartingGame = true;
			startGameError = null;
			StateHasChanged();
			try
			{
				SimpleVillain simpleVillain2 = villains.FirstOrDefault((SimpleVillain v) => v.Id == selectedVillain);
				List<string> setAsideModules = simpleVillain2?.SetAsideModules ?? new List<string>();
				List<string> list = selectedModules.Where((string m) => !setAsideModules.Contains(m)).ToList();
				bool flag = (simpleVillain2 != null && simpleVillain2.MainSchemeStage1Options?.Any() == true) || (simpleVillain2 != null && simpleVillain2.MainSchemeStage2Options?.Any() == true);
				if (extraSeats.Count > 0)
				{
					await StartMultiHandedGame(list);
					return;
				}
				PlayPresetChallengeRequest request = new PlayPresetChallengeRequest
				{
					Name = "Custom - " + (deckValidation?.HeroName ?? "Hero") + " vs " + (simpleVillain2?.Name ?? selectedVillain),
					HeroId = (deckValidation?.HeroName ?? ""),
					VillainId = selectedVillain,
					ModuleIds = GetDifficultyModules().Concat(list).ToList(),
					Difficulty = GetBaseDifficulty(),
					DeckId = selectedMarvelCdbDeckId,
					DeckSlots = customDeckSlots,
					Aspect = deckValidation?.Aspect,
					MainSchemeStage1 = (flag ? LaunchStage1 : null),
					MainSchemeStage2 = (flag ? LaunchStage2 : null)
				};
				HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/play-preset", request);
				if (httpResponseMessage.IsSuccessStatusCode)
				{
					PresetChallengeResponse result = await httpResponseMessage.Content.ReadFromJsonAsync<PresetChallengeResponse>();
					if (result != null && !string.IsNullOrEmpty(result.GameSessionId))
					{
						LastGameSetupStorage.ChallengeContext challenge = null;
						if (dailyChallengeContext && dailyChallengeIdForRun != null && dailyChallengeDateForRun.HasValue && !UsesSkrullSets)
						{
							string text = selectedStandardDifficulty;
							int num = ((text == "Standard II") ? 2 : ((!(text == "Standard III")) ? 1 : 3));
							int standardLevel = num;
							text = selectedExpertDifficulty;
							num = ((text == "Expert I") ? 1 : ((text == "Expert II") ? 2 : 0));
							int expertLevel = num;
							try
							{
								await ProgressService.StartChallengeAsync(dailyChallengeIdForRun, GetBaseDifficulty(), $"daily-{dailyChallengeDateForRun.Value:yyyy-MM-dd}", standardLevel, expertLevel);
							}
							catch
							{
							}
							challenge = new LastGameSetupStorage.ChallengeContext
							{
								ChallengeId = dailyChallengeIdForRun,
								Difficulty = GetBaseDifficulty(),
								StandardLevel = standardLevel,
								ExpertLevel = expertLevel
							};
						}
						await LastGameSetupStorage.SaveAsync(JS, result.GameSessionId, request, challenge);
						Navigation.NavigateTo("/game/" + result.GameSessionId);
					}
					else
					{
						startGameError = "Failed to create game.";
					}
				}
				else
				{
					startGameError = "Failed to create game: " + await httpResponseMessage.Content.ReadAsStringAsync();
				}
			}
			catch (Exception ex)
			{
				startGameError = "Error: " + ex.Message;
			}
			finally
			{
				isStartingGame = false;
				StateHasChanged();
			}
		}
	}

	private async Task HidePrivateScenariosAsync()
	{
		try
		{
			PrivateScenarioAccessDto privateScenarioAccessDto = await Http.GetFromJsonAsync<PrivateScenarioAccessDto>("api/cards/private-scenarios");
			if (privateScenarioAccessDto == null)
			{
				return;
			}
			visiblePrivateScenarios = new HashSet<string>(privateScenarioAccessDto.Visible);
			if (privateScenarioAccessDto.Hidden.Count != 0)
			{
				HashSet<string> set = new HashSet<string>(privateScenarioAccessDto.Hidden);
				villains = OfficialCatalog.Villains.Where((SimpleVillain v) => !set.Contains(ScenarioKey(v.Id)) && !set.Contains(ScenarioKey(v.Name))).ToList();
				availableModules = OfficialCatalog.Modules.Where((SimpleModule m) => !set.Contains(ScenarioKey(m.Id)) && !set.Contains(ScenarioKey(m.Name))).ToList();
			}
		}
		catch
		{
		}
	}

	private static string ScenarioKey(string? s)
	{
		return new string((s ?? "").Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
	}

	private bool IsGrantedPrivate(string? id, string? name)
	{
		if (visiblePrivateScenarios.Count > 0)
		{
			if (!visiblePrivateScenarios.Contains(ScenarioKey(id)))
			{
				return visiblePrivateScenarios.Contains(ScenarioKey(name));
			}
			return true;
		}
		return false;
	}
}
