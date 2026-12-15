using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Game;
using MarvelChampions.Web.Client.Components.Home.V2;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/cycle/{Number:int}")]
[Route("/tutorial")]
[Route("/cycle1")]
[Route("/cycle2")]
[Route("/cycle3")]
[Route("/cycle4")]
[Route("/cycle5")]
[Route("/cycle6")]
[Route("/cycle7")]
[Route("/cycle8")]
[Route("/cycle9")]
[Route("/cycle10")]
[Route("/cycle11")]
[Route("/cycle12")]
public class CycleChallenges : ComponentBase
{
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

	private class PlayPresetChallengeRequest
	{
		public string Name { get; set; } = "";

		public string HeroId { get; set; } = "";

		public string VillainId { get; set; } = "";

		public List<string> ModuleIds { get; set; } = new List<string>();

		public string Difficulty { get; set; } = "Standard";

		public long? DeckId { get; set; }

		public string? Aspect { get; set; }

		public string? MainSchemeStage1 { get; set; }

		public string? MainSchemeStage2 { get; set; }

		public List<SeatSetup> ExtraSeats { get; set; } = new List<SeatSetup>();
	}

	private class PresetChallengeResponse
	{
		public string GameSessionId { get; set; } = "";
	}

	private class VillainGroup
	{
		public string Villain { get; set; } = "";

		public List<VTChallenge> Challenges { get; set; } = new List<VTChallenge>();

		public int BeatenCount { get; set; }

		public int TotalCount { get; set; }
	}

	private record Subsection(string Title, List<VillainGroup> Groups);

	private int ResolvedCycle = 1;

	private string CycleName = "";

	private string NextCycleName = "";

	private bool isLoading = true;

	private List<VTChallenge> cycleChallenges = new List<VTChallenge>();

	private HashSet<string> beatenSet = new HashSet<string>();

	private Dictionary<string, ChallengeProgress> bestByVt = new Dictionary<string, ChallengeProgress>();

	private Dictionary<string, List<ChallengeHeroProgress>> heroByVt = new Dictionary<string, List<ChallengeHeroProgress>>();

	private List<Subsection> subsections = new List<Subsection>();

	private int beatenCount;

	private int expertBeatenCount;

	private string activeFilter = "all";

	private string tierClass = "none";

	private string tierLabel = "TIER";

	private string tierName = "Newcomer";

	private string tierProgressLabel = "";

	private VTChallenge? playingChallenge;

	private string playDeckIdInput = "";

	private string playStandard = "Standard I";

	private string playExpert = "";

	private string? playError;

	private bool isStartingPlay;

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
		{ 11, "Fear No Evil" },
		{ 12, "Custom Content" }
	};

	private static readonly Dictionary<int, List<(string Title, string[] Villains)>> CanonicalSubsections = new Dictionary<int, List<(string, string[])>>
	{
		{
			1,
			new List<(string, string[])>
			{
				("Core Set", new string[3] { "Rhino", "Klaw", "Ultron" }),
				("The Green Goblin", new string[2] { "Risky Business", "Mutagen Formula" }),
				("The Wrecking Crew", new string[2] { "The Wrecking Crew", "Wrecking Crew" })
			}
		},
		{
			2,
			new List<(string, string[])>
			{
				("The Rise of Red Skull", new string[5] { "Crossbones", "Absorbing Man", "Taskmaster", "Zola", "Red Skull" }),
				("The Once and Future Kang", new string[1] { "Kang" })
			}
		},
		{
			3,
			new List<(string, string[])> { ("The Galaxy's Most Wanted", new string[5] { "Brotherhood of Badoon", "Infiltrate the Museum", "Escape the Museum", "Nebula", "Ronan the Accuser" }) }
		},
		{
			4,
			new List<(string, string[])> { ("The Mad Titan's Shadow", new string[5] { "Ebony Maw", "Tower Defense", "Thanos", "Hela", "Loki" }) }
		},
		{
			5,
			new List<(string, string[])>
			{
				("Sinister Motives", new string[5] { "Sandman", "Venom", "Mysterio", "The Sinister Six", "Venom Goblin" }),
				("The Hood", new string[1] { "The Hood" })
			}
		},
		{
			6,
			new List<(string, string[])>
			{
				("Mutant Genesis", new string[5] { "Sabretooth", "Project Wideawake", "Master Mold", "Mansion Attack", "Magneto" }),
				("MojoMania", new string[3] { "Magog", "Spiral", "Mojo" })
			}
		},
		{
			7,
			new List<(string, string[])> { ("NeXt Evolution", new string[5] { "Morlock Siege", "On the Run", "Juggernaut", "Mister Sinister", "Stryfe" }) }
		},
		{
			8,
			new List<(string, string[])> { ("Age of Apocalypse", new string[5] { "Unus", "Four Horsemen", "Apocalypse", "Dark Beast", "En Sabah Nur" }) }
		},
		{
			9,
			new List<(string, string[])>
			{
				("Agents of S.H.I.E.L.D.", new string[5] { "Black Widow", "Batroc", "M.O.D.O.K.", "Thunderbolts", "Baron Zemo" }),
				("Trickster Takeover", new string[2] { "Enchantress", "God of Lies" })
			}
		},
		{
			10,
			new List<(string, string[])>
			{
				("Registration", new string[2] { "Iron Man", "Captain Marvel" }),
				("Resistance", new string[2] { "Captain America", "Spider-Woman" }),
				("Synthezoid Smackdown", new string[2] { "She-Hulk", "Vision" })
			}
		},
		{
			11,
			new List<(string, string[])>
			{
				("Fear No Evil", new string[5] { "Bullseye", "Electro", "Hammerhead", "Purple Man", "Typhoid Mary" }),
				("Kingpin", new string[1] { "Kingpin" }),
				("Shadowland", new string[3] { "Shadows in the Night", "Shadow Labyrinth", "Heart of Shadow" })
			}
		},
		{
			12,
			new List<(string, string[])> { ("MC/DC 2026", new string[4] { "The Big Apple", "Punishment", "Hobgoblin", "Jigsaw" }) }
		}
	};

	private static readonly List<ChallengeHeroProgress> EmptyHeroClears = new List<ChallengeHeroProgress>();

	private const string DifficultyTitle = "Difficulty grade from the VillainTheory list. Higher is harder; +0 plays about like the recommended modular set.";

	private List<SeatSetup> playExtraSeats = new List<SeatSetup>();

	private int playFriends;

	private static readonly List<string> StandardOptions = new List<string> { "Standard I", "Standard II", "Standard III" };

	private static readonly List<string> ExpertOptions = new List<string> { "Expert I", "Expert II" };

	[Parameter]
	public int Number { get; set; }

	private bool ShowVtCredit => cycleChallenges.Any((VTChallenge c) => c.IsFromVillainTheory);

	private int PctBeaten
	{
		get
		{
			if (cycleChallenges.Count <= 0)
			{
				return 0;
			}
			return beatenCount * 100 / cycleChallenges.Count;
		}
	}

	private List<string> PlayDifficultyModules
	{
		get
		{
			List<string> list = new List<string>();
			List<string> list2 = list;
			string text = playStandard;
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
			if (!string.IsNullOrEmpty(playExpert))
			{
				list3.Add((playExpert == "Expert II") ? "Expert II" : "Expert");
			}
			return list3;
		}
	}

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private RecentDecksService Recents { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private CustomContentFilter Custom { get; set; }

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
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(2, CycleLabel(ResolvedCycle));
			renderTreeBuilder3.AddMarkupContent(3, " Challenges · Marvel Champions");
		}));
		__builder.CloseComponent();
		if (Ui.IsV2)
		{
			__builder.OpenElement(4, "div");
			__builder.AddAttribute(5, "class", "page");
			__builder.OpenElement(6, "div");
			__builder.AddAttribute(7, "class", "page__inner cyc");
			__builder.OpenElement(8, "a");
			__builder.AddAttribute(9, "class", "cyc__back t-label");
			__builder.AddAttribute(10, "href", "/cycles");
			__builder.OpenComponent<Glyph>(11);
			__builder.AddComponentParameter(12, "Name", "chevron-right");
			__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.AddComponentParameter(14, "Class", "cyc__backicon");
			__builder.CloseComponent();
			__builder.AddContent(15, " All cycles");
			__builder.CloseElement();
			__builder.AddMarkupContent(16, "\n\n    ");
			__builder.OpenElement(17, "header");
			__builder.AddAttribute(18, "class", "cyc__head");
			__builder.OpenElement(19, "div");
			__builder.OpenElement(20, "div");
			__builder.AddAttribute(21, "class", "page__eyebrow");
			__builder.AddContent(22, CycleLabel(ResolvedCycle));
			__builder.CloseElement();
			__builder.AddMarkupContent(23, "\n        ");
			__builder.OpenElement(24, "h1");
			__builder.AddAttribute(25, "class", "page__title");
			__builder.AddContent(26, CycleName);
			__builder.CloseElement();
			__builder.AddMarkupContent(27, "\n        ");
			__builder.OpenElement(28, "p");
			__builder.AddAttribute(29, "class", "t-small t-ink-3");
			__builder.AddContent(30, cycleChallenges.Count);
			__builder.AddContent(31, " challenges · bring any hero, any aspect");
			__builder.CloseElement();
			if (ShowVtCredit)
			{
				__builder.AddMarkupContent(32, "<p class=\"t-small t-ink-3\">\n            Challenge pool built from <a href=\"https://www.youtube.com/@VillainTheory\" target=\"_blank\" rel=\"noopener noreferrer\">VillainTheory</a>'s\n            <em>Every Villain's Best Modular Sets</em>.\n          </p>");
			}
			__builder.CloseElement();
			if (!isLoading && cycleChallenges.Count > 0)
			{
				__builder.OpenElement(33, "div");
				__builder.AddAttribute(34, "class", "cyc__score");
				__builder.OpenElement(35, "span");
				__builder.AddAttribute(36, "class", "t-num t-num--xl");
				__builder.AddContent(37, beatenCount);
				__builder.CloseElement();
				__builder.AddMarkupContent(38, "\n          ");
				__builder.OpenElement(39, "span");
				__builder.AddAttribute(40, "class", "t-label");
				__builder.AddMarkupContent(41, "\n            beaten of ");
				__builder.AddContent(42, cycleChallenges.Count);
				if (expertBeatenCount > 0)
				{
					__builder.AddMarkupContent(43, "<br>");
					__builder.AddContent(44, expertBeatenCount);
					__builder.AddContent(45, " on Expert");
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (isLoading)
			{
				__builder.AddMarkupContent(46, "<p class=\"t-prose t-ink-3\">Loading challenges…</p>");
			}
			else if (cycleChallenges.Count == 0)
			{
				__builder.AddMarkupContent(47, "<p class=\"t-prose t-ink-3\">No challenges defined for this cycle yet.</p>");
			}
			else
			{
				__builder.OpenElement(48, "div");
				__builder.AddAttribute(49, "class", "cyc__bar");
				__builder.OpenElement(50, "i");
				__builder.AddAttribute(51, "style", $"width:{PctBeaten}%");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(52, "div");
				__builder.AddAttribute(53, "class", "cyc__tier");
				__builder.OpenElement(54, "span");
				__builder.AddAttribute(55, "class", "cyc__tierbadge tier-" + tierClass);
				__builder.AddContent(56, tierLabel);
				__builder.CloseElement();
				__builder.AddMarkupContent(57, "\n        ");
				__builder.OpenElement(58, "span");
				__builder.AddAttribute(59, "class", "cyc__tiername");
				__builder.AddContent(60, tierName);
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(tierProgressLabel))
				{
					__builder.OpenElement(61, "span");
					__builder.AddAttribute(62, "class", "t-small t-ink-3");
					__builder.AddContent(63, tierProgressLabel);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.OpenElement(64, "div");
				__builder.AddAttribute(65, "class", "cyc__filters");
				__builder.AddAttribute(66, "role", "tablist");
				__builder.AddAttribute(67, "aria-label", "Show");
				(string, string)[] array = new (string, string)[3]
				{
					("all", "All"),
					("unbeaten", "Not yet beaten"),
					("beaten", "Beaten")
				};
				for (int num = 0; num < array.Length; num++)
				{
					(string, string) tuple = array[num];
					string item = tuple.Item1;
					string item2 = tuple.Item2;
					string k = item;
					__builder.OpenElement(68, "button");
					__builder.AddAttribute(69, "type", "button");
					__builder.AddAttribute(70, "role", "tab");
					__builder.AddAttribute(71, "aria-selected", activeFilter == k);
					__builder.AddAttribute(72, "class", "cyc__filter " + ((activeFilter == k) ? "is-on" : ""));
					__builder.AddAttribute(73, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						activeFilter = k;
					}));
					__builder.AddContent(74, item2);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (!subsections.SelectMany((Subsection s) => s.Groups).SelectMany((VillainGroup g) => FilterChallenges(g.Challenges)).Any())
				{
					__builder.OpenElement(75, "p");
					__builder.AddAttribute(76, "class", "t-prose t-ink-3");
					__builder.AddContent(77, (activeFilter == "beaten") ? "You haven't beaten anything here yet." : "You've beaten all of them.");
					__builder.CloseElement();
				}
				foreach (Subsection subsection in subsections)
				{
					List<VillainGroup> list = subsection.Groups.Where((VillainGroup g) => FilterChallenges(g.Challenges).Count > 0).ToList();
					if (list.Count == 0)
					{
						continue;
					}
					if (subsections.Count > 1 || !string.Equals(subsection.Title, CycleName, StringComparison.OrdinalIgnoreCase))
					{
						__builder.OpenElement(78, "h2");
						__builder.AddAttribute(79, "class", "cyc__sub t-label t-label--lg");
						__builder.AddContent(80, subsection.Title);
						__builder.CloseElement();
					}
					__builder.OpenElement(81, "div");
					__builder.AddAttribute(82, "class", "cyc__groups");
					foreach (VillainGroup item3 in list)
					{
						List<VTChallenge> source = FilterChallenges(item3.Challenges);
						bool flag = item3.BeatenCount == item3.TotalCount;
						__builder.OpenElement(83, "details");
						__builder.AddAttribute(84, "class", "vil");
						__builder.AddAttribute(85, "open", activeFilter == "unbeaten");
						__builder.OpenElement(86, "summary");
						__builder.AddAttribute(87, "class", "vil__sum");
						__builder.OpenComponent<Glyph>(88);
						__builder.AddComponentParameter(89, "Name", "chevron-right");
						__builder.AddComponentParameter(90, "Size", RuntimeHelpers.TypeCheck(14));
						__builder.AddComponentParameter(91, "Class", "vil__caret");
						__builder.CloseComponent();
						__builder.AddMarkupContent(92, "\n                ");
						__builder.OpenElement(93, "span");
						__builder.AddAttribute(94, "class", "vil__name");
						__builder.AddContent(95, DisplayVillainName(item3.Villain));
						__builder.CloseElement();
						__builder.AddMarkupContent(96, "\n                ");
						__builder.OpenElement(97, "span");
						__builder.AddAttribute(98, "class", "vil__bar");
						__builder.OpenElement(99, "i");
						__builder.AddAttribute(100, "style", $"width:{((item3.TotalCount > 0) ? (item3.BeatenCount * 100 / item3.TotalCount) : 0)}%");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(101, "\n                ");
						__builder.OpenElement(102, "span");
						__builder.AddAttribute(103, "class", "vil__count t-num " + (flag ? "is-complete" : ""));
						__builder.AddContent(104, item3.BeatenCount);
						__builder.OpenElement(105, "span");
						__builder.AddAttribute(106, "class", "t-num__of");
						__builder.AddContent(107, "/");
						__builder.AddContent(108, item3.TotalCount);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(109, "\n              ");
						__builder.OpenElement(110, "ul");
						__builder.AddAttribute(111, "class", "chal");
						foreach (VTChallenge item4 in source.OrderBy((VTChallenge c2) => (!IsDefaultModular(c2)) ? 1 : 0).ThenBy((VTChallenge vTChallenge) => vTChallenge.Difficulty).ThenBy((VTChallenge vTChallenge) => vTChallenge.Name))
						{
							VTChallenge c = item4;
							bool flag2 = beatenSet.Contains(c.Id);
							bool flag3 = IsMastered(c.Id);
							string text = (flag2 ? BestLabelFor(c.Id) : "");
							__builder.OpenElement(112, "li");
							__builder.OpenElement(113, "button");
							__builder.AddAttribute(114, "type", "button");
							RenderTreeBuilder renderTreeBuilder = __builder;
							string text2;
							if (flag3)
							{
								text2 = "is-mastered";
							}
							else
							{
								text2 = (flag2 ? "is-beaten" : "");
							}
							renderTreeBuilder.AddAttribute(115, "class", "chal__row " + text2);
							__builder.AddAttribute(116, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PlayChallenge(c)));
							__builder.OpenElement(117, "span");
							__builder.AddAttribute(118, "class", "chal__mark");
							__builder.AddAttribute(119, "title", MarkTitleFor(c.Id, flag3, flag2));
							__builder.AddAttribute(120, "aria-label", MarkTitleFor(c.Id, flag3, flag2));
							__builder.AddAttribute(121, "role", "img");
							if (flag3)
							{
								__builder.OpenComponent<Glyph>(122);
								__builder.AddComponentParameter(123, "Name", "victory");
								__builder.AddComponentParameter(124, "Size", RuntimeHelpers.TypeCheck(15));
								__builder.CloseComponent();
							}
							else if (flag2)
							{
								__builder.OpenComponent<Glyph>(125);
								__builder.AddComponentParameter(126, "Name", "check");
								__builder.AddComponentParameter(127, "Size", RuntimeHelpers.TypeCheck(15));
								__builder.CloseComponent();
							}
							__builder.CloseElement();
							__builder.AddMarkupContent(128, "\n                      ");
							__builder.OpenElement(129, "span");
							__builder.AddAttribute(130, "class", "chal__body");
							__builder.OpenElement(131, "span");
							__builder.AddAttribute(132, "class", "chal__name");
							__builder.AddContent(133, c.Name);
							__builder.CloseElement();
							__builder.AddMarkupContent(134, "\n                        ");
							__builder.OpenElement(135, "span");
							__builder.AddAttribute(136, "class", "chal__meta t-tiny t-ink-3");
							__builder.OpenElement(137, "span");
							__builder.AddAttribute(138, "title", "Difficulty grade from the VillainTheory list. Higher is harder; +0 plays about like the recommended modular set.");
							__builder.AddContent(139, FormatDifficulty(c.Difficulty));
							__builder.CloseElement();
							if (c.Modules.Any())
							{
								__builder.AddContent(140, " · ");
								__builder.AddContent(141, string.Join(", ", c.Modules));
							}
							__builder.CloseElement();
							__builder.CloseElement();
							if (!string.IsNullOrEmpty(text))
							{
								__builder.OpenElement(142, "span");
								__builder.AddAttribute(143, "class", "chal__best t-label");
								__builder.AddAttribute(144, "title", "Highest difficulty beaten");
								__builder.AddContent(145, text);
								__builder.CloseElement();
							}
							__builder.AddMarkupContent(146, "<span class=\"chal__go t-label\">Play</span>");
							__builder.CloseElement();
							List<ChallengeHeroProgress> list2 = HeroClearsFor(c.Id);
							if (list2.Count > 0)
							{
								__builder.OpenElement(147, "div");
								__builder.AddAttribute(148, "class", "chal__clears");
								__builder.AddAttribute(149, "aria-label", "Heroes that have beaten " + c.Name);
								(string, List<ChallengeHeroProgress>)[] array2 = new (string, List<ChallengeHeroProgress>)[2]
								{
									("Expert", list2.Where((ChallengeHeroProgress h) => h.BestExpert > 0).ToList()),
									("Standard", list2.Where((ChallengeHeroProgress h) => h.BestExpert == 0).ToList())
								};
								for (int num = 0; num < array2.Length; num++)
								{
									var (text3, list3) = array2[num];
									if (list3.Count <= 0)
									{
										continue;
									}
									__builder.OpenElement(150, "div");
									__builder.AddAttribute(151, "class", "chal__clearrow " + ((text3 == "Expert") ? "chal__clearrow--expert" : ""));
									__builder.OpenElement(152, "span");
									__builder.AddAttribute(153, "class", "chal__clearlabel t-label");
									__builder.AddContent(154, text3);
									__builder.CloseElement();
									__builder.AddMarkupContent(155, "\n                              ");
									__builder.OpenElement(156, "ul");
									__builder.AddAttribute(157, "class", "chal__faces");
									foreach (ChallengeHeroProgress item5 in list3)
									{
										string text4 = ClearLevels(item5);
										string text5 = string.Join(", ", item5.Aspects);
										__builder.OpenElement(158, "li");
										__builder.AddAttribute(159, "class", "chal__face");
										__builder.AddAttribute(160, "tabindex", "0");
										__builder.AddAttribute(161, "aria-label", item5.HeroName + ((text5.Length > 0) ? (" (" + text5 + ")") : "") + ": " + text4);
										__builder.OpenElement(162, "span");
										__builder.AddAttribute(163, "class", "chal__avatar");
										__builder.AddAttribute(164, "aria-hidden", "true");
										if (!string.IsNullOrEmpty(item5.ImageUrl))
										{
											__builder.OpenElement(165, "img");
											__builder.AddAttribute(166, "src", item5.ImageUrl);
											__builder.AddAttribute(167, "alt");
											__builder.AddAttribute(168, "loading", "lazy");
											__builder.CloseElement();
										}
										else
										{
											__builder.OpenElement(169, "span");
											__builder.AddAttribute(170, "class", "chal__initials");
											__builder.AddContent(171, Initials(item5.HeroName));
											__builder.CloseElement();
										}
										__builder.CloseElement();
										__builder.AddMarkupContent(172, "\n                                    ");
										__builder.OpenElement(173, "span");
										__builder.AddAttribute(174, "class", "chal__pop");
										__builder.AddAttribute(175, "role", "tooltip");
										if (!string.IsNullOrEmpty(item5.ImageUrl))
										{
											__builder.OpenElement(176, "img");
											__builder.AddAttribute(177, "class", "chal__popcard");
											__builder.AddAttribute(178, "src", item5.ImageUrl);
											__builder.AddAttribute(179, "alt");
											__builder.AddAttribute(180, "loading", "lazy");
											__builder.CloseElement();
										}
										__builder.OpenElement(181, "span");
										__builder.AddAttribute(182, "class", "chal__popname");
										__builder.AddContent(183, item5.HeroName);
										__builder.CloseElement();
										if (text5.Length > 0)
										{
											__builder.OpenElement(184, "span");
											__builder.AddAttribute(185, "class", "chal__poplevels");
											__builder.AddContent(186, text5);
											__builder.CloseElement();
										}
										__builder.OpenElement(187, "span");
										__builder.AddAttribute(188, "class", "chal__poplevels");
										__builder.AddContent(189, "Beaten on ");
										__builder.AddContent(190, text4);
										__builder.CloseElement();
										__builder.CloseElement();
										__builder.CloseElement();
									}
									__builder.CloseElement();
									__builder.CloseElement();
								}
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (!string.IsNullOrEmpty(NextCycleName))
				{
					__builder.OpenElement(191, "a");
					__builder.AddAttribute(192, "class", "cyc__next");
					__builder.AddAttribute(193, "href", $"/cycle/{ResolvedCycle + 1}");
					__builder.OpenElement(194, "span");
					__builder.AddMarkupContent(195, "<span class=\"page__eyebrow\">Next cycle</span>\n            ");
					__builder.OpenElement(196, "span");
					__builder.AddAttribute(197, "class", "cyc__nextname");
					__builder.AddContent(198, NextCycleName);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(199, "\n          ");
					__builder.OpenComponent<Glyph>(200);
					__builder.AddComponentParameter(201, "Name", "chevron-right");
					__builder.AddComponentParameter(202, "Size", RuntimeHelpers.TypeCheck(18));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenComponent<Sheet>(203);
			__builder.AddComponentParameter(204, "Open", RuntimeHelpers.TypeCheck(playingChallenge != null));
			__builder.AddComponentParameter(205, "Title", RuntimeHelpers.TypeCheck(playingChallenge?.Name ?? ""));
			__builder.AddComponentParameter(206, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CancelPlay)));
			__builder.AddAttribute(207, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
			{
				if (playingChallenge != null)
				{
					renderTreeBuilder3.OpenElement(208, "p");
					renderTreeBuilder3.AddAttribute(209, "class", "rotate__line");
					renderTreeBuilder3.OpenElement(210, "span");
					renderTreeBuilder3.AddAttribute(211, "class", "rotate__villain");
					renderTreeBuilder3.AddContent(212, playingChallenge.Villain);
					renderTreeBuilder3.CloseElement();
					if (playingChallenge.Modules.Any())
					{
						renderTreeBuilder3.OpenElement(213, "span");
						renderTreeBuilder3.AddAttribute(214, "class", "t-ink-3");
						renderTreeBuilder3.AddContent(215, " with ");
						renderTreeBuilder3.AddContent(216, string.Join(", ", playingChallenge.Modules));
						renderTreeBuilder3.CloseElement();
					}
					renderTreeBuilder3.CloseElement();
					if (!string.IsNullOrWhiteSpace(playingChallenge.Notes))
					{
						renderTreeBuilder3.OpenElement(217, "p");
						renderTreeBuilder3.AddAttribute(218, "class", "t-small t-ink-2");
						renderTreeBuilder3.AddAttribute(219, "style", "margin-top:var(--s-2)");
						renderTreeBuilder3.AddContent(220, playingChallenge.Notes);
						renderTreeBuilder3.CloseElement();
					}
					renderTreeBuilder3.OpenElement(221, "div");
					renderTreeBuilder3.AddAttribute(222, "style", "margin-block:var(--s-3)");
					renderTreeBuilder3.OpenComponent<EncounterDeckPreview>(223);
					renderTreeBuilder3.AddComponentParameter(224, "VillainId", RuntimeHelpers.TypeCheck(playingChallenge.VillainId));
					renderTreeBuilder3.AddComponentParameter(225, "Title", RuntimeHelpers.TypeCheck(playingChallenge.Name));
					renderTreeBuilder3.AddComponentParameter(226, "Modules", RuntimeHelpers.TypeCheck(PlayDifficultyModules.Concat(playingChallenge.ModuleIds).ToList()));
					renderTreeBuilder3.AddComponentParameter(227, "Expert", RuntimeHelpers.TypeCheck(!string.IsNullOrEmpty(playExpert)));
					renderTreeBuilder3.CloseComponent();
					renderTreeBuilder3.CloseElement();
					renderTreeBuilder3.AddMarkupContent(228, "\n    ");
					renderTreeBuilder3.OpenComponent<StartLine>(229);
					renderTreeBuilder3.AddComponentParameter(230, "Deck", RuntimeHelpers.TypeCheck(playDeckIdInput));
					renderTreeBuilder3.AddComponentParameter(231, "DeckChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
					{
						playDeckIdInput = v;
					})));
					renderTreeBuilder3.AddComponentParameter(232, "ExtraSeats", RuntimeHelpers.TypeCheck(playExtraSeats));
					renderTreeBuilder3.AddComponentParameter(233, "ExtraSeatsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (List<SeatSetup> v) =>
					{
						playExtraSeats = v;
					})));
					renderTreeBuilder3.AddComponentParameter(234, "Friends", RuntimeHelpers.TypeCheck(playFriends));
					renderTreeBuilder3.AddComponentParameter(235, "FriendsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (int v) =>
					{
						playFriends = v;
					})));
					renderTreeBuilder3.AddComponentParameter(236, "Standard", RuntimeHelpers.TypeCheck(playStandard));
					renderTreeBuilder3.AddComponentParameter(237, "StandardChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
					{
						playStandard = v;
					})));
					renderTreeBuilder3.AddComponentParameter(238, "Expert", RuntimeHelpers.TypeCheck(playExpert));
					renderTreeBuilder3.AddComponentParameter(239, "ExpertChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string v) =>
					{
						playExpert = v;
					})));
					renderTreeBuilder3.AddComponentParameter(240, "StandardOptions", RuntimeHelpers.TypeCheck(StandardOptions));
					renderTreeBuilder3.AddComponentParameter(241, "ExpertOptions", RuntimeHelpers.TypeCheck(ExpertOptions));
					renderTreeBuilder3.AddComponentParameter(242, "Busy", RuntimeHelpers.TypeCheck(isStartingPlay));
					renderTreeBuilder3.AddAttribute(243, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder4) =>
					{
						renderTreeBuilder4.OpenComponent<Button>(244);
						renderTreeBuilder4.AddComponentParameter(245, "Weight", "primary");
						renderTreeBuilder4.AddComponentParameter(246, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LaunchVtChallenge)));
						renderTreeBuilder4.AddComponentParameter(247, "Disabled", RuntimeHelpers.TypeCheck(isStartingPlay || string.IsNullOrWhiteSpace(playDeckIdInput)));
						renderTreeBuilder4.AddAttribute(248, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder5) =>
						{
							renderTreeBuilder5.AddContent(249, isStartingPlay ? "Starting…" : "Play it");
						}));
						renderTreeBuilder4.CloseComponent();
						renderTreeBuilder4.AddMarkupContent(250, "\n      ");
						renderTreeBuilder4.OpenComponent<Button>(251);
						renderTreeBuilder4.AddComponentParameter(252, "Weight", "quiet");
						renderTreeBuilder4.AddComponentParameter(253, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CancelPlay)));
						renderTreeBuilder4.AddComponentParameter(254, "Disabled", RuntimeHelpers.TypeCheck(isStartingPlay));
						renderTreeBuilder4.AddAttribute(255, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder5) =>
						{
							renderTreeBuilder5.AddContent(256, "Cancel");
						}));
						renderTreeBuilder4.CloseComponent();
					}));
					renderTreeBuilder3.CloseComponent();
					if (!string.IsNullOrEmpty(playError))
					{
						renderTreeBuilder3.OpenElement(257, "p");
						renderTreeBuilder3.AddAttribute(258, "class", "t-small t-danger");
						renderTreeBuilder3.AddContent(259, playError);
						renderTreeBuilder3.CloseElement();
					}
				}
			}));
			__builder.CloseComponent();
			return;
		}
		__builder.OpenElement(260, "div");
		__builder.AddAttribute(261, "class", "achievements-page");
		__builder.OpenElement(262, "nav");
		__builder.AddAttribute(263, "class", "top-nav");
		__builder.OpenElement(264, "button");
		__builder.AddAttribute(265, "class", "back-button");
		__builder.AddAttribute(266, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Navigation.NavigateTo("/test");
		}));
		__builder.AddMarkupContent(267, "<svg width=\"20\" height=\"20\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\"><path d=\"M19 12H5M12 19l-7-7 7-7\"></path></svg>\n            ");
		__builder.AddMarkupContent(268, "<span>Back</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(269, "\n        ");
		__builder.OpenElement(270, "span");
		__builder.AddAttribute(271, "class", "nav-title");
		__builder.AddContent(272, CycleLabel(ResolvedCycle));
		__builder.CloseElement();
		__builder.AddMarkupContent(273, "\n        <div class=\"nav-spacer\"></div>");
		__builder.CloseElement();
		__builder.AddMarkupContent(274, "\n\n    ");
		__builder.OpenElement(275, "div");
		__builder.AddAttribute(276, "class", "page-content");
		__builder.OpenElement(277, "header");
		__builder.AddAttribute(278, "class", "page-header");
		__builder.OpenElement(279, "div");
		__builder.AddAttribute(280, "class", "header-badge");
		__builder.AddContent(281, "CYCLE ");
		__builder.AddContent(282, ResolvedCycle);
		__builder.CloseElement();
		__builder.AddMarkupContent(283, "\n            ");
		__builder.OpenElement(284, "h1");
		__builder.AddContent(285, CycleName);
		__builder.CloseElement();
		__builder.AddMarkupContent(286, "\n            ");
		__builder.OpenElement(287, "p");
		__builder.AddAttribute(288, "class", "header-subtitle");
		__builder.AddContent(289, cycleChallenges.Count);
		__builder.AddMarkupContent(290, " challenges · bring any hero, any aspect");
		__builder.CloseElement();
		if (ShowVtCredit)
		{
			__builder.AddMarkupContent(291, "<p class=\"header-subtitle\">\n                Challenge pool built from <a href=\"https://www.youtube.com/@VillainTheory\" target=\"_blank\" rel=\"noopener noreferrer\">VillainTheory</a>'s\n                <em>Every Villain's Best Modular Sets</em>.\n              </p>");
		}
		__builder.CloseElement();
		if (isLoading)
		{
			__builder.AddMarkupContent(292, "<div class=\"loading\">Loading challenges…</div>");
		}
		else if (cycleChallenges.Count == 0)
		{
			__builder.AddMarkupContent(293, "<div class=\"loading\">No challenges defined for this cycle yet.</div>");
		}
		else
		{
			__builder.OpenElement(294, "section");
			__builder.AddAttribute(295, "class", "stats-grid");
			__builder.OpenElement(296, "div");
			__builder.AddAttribute(297, "class", "stat-card");
			__builder.OpenElement(298, "div");
			__builder.AddAttribute(299, "class", "stat-num");
			__builder.AddContent(300, beatenCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(301, "\n                    ");
			__builder.OpenElement(302, "div");
			__builder.AddAttribute(303, "class", "stat-label");
			__builder.AddContent(304, "of ");
			__builder.AddContent(305, cycleChallenges.Count);
			__builder.AddContent(306, " beaten");
			__builder.AddContent(307, (expertBeatenCount > 0) ? $" · {expertBeatenCount} on Expert" : "");
			__builder.CloseElement();
			__builder.AddMarkupContent(308, "\n                    ");
			__builder.OpenElement(309, "div");
			__builder.AddAttribute(310, "class", "stat-bar");
			__builder.OpenElement(311, "div");
			__builder.AddAttribute(312, "class", "stat-bar-fill");
			__builder.AddAttribute(313, "style", "width: " + PctBeaten + "%");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(314, "\n                ");
			__builder.OpenElement(315, "div");
			__builder.AddAttribute(316, "class", "stat-card tier-" + tierClass);
			__builder.OpenElement(317, "div");
			__builder.AddAttribute(318, "class", "stat-tier-badge");
			__builder.AddContent(319, tierLabel);
			__builder.CloseElement();
			__builder.AddMarkupContent(320, "\n                    ");
			__builder.OpenElement(321, "div");
			__builder.AddAttribute(322, "class", "stat-tier-name");
			__builder.AddContent(323, tierName);
			__builder.CloseElement();
			__builder.AddMarkupContent(324, "\n                    ");
			__builder.OpenElement(325, "div");
			__builder.AddAttribute(326, "class", "stat-label");
			__builder.AddContent(327, tierProgressLabel);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(328, "div");
			__builder.AddAttribute(329, "class", "filter-tabs");
			__builder.OpenElement(330, "button");
			__builder.AddAttribute(331, "class", "filter-tab " + ((activeFilter == "all") ? "active" : ""));
			__builder.AddAttribute(332, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				activeFilter = "all";
			}));
			__builder.AddMarkupContent(333, "\n                    All ");
			__builder.OpenElement(334, "span");
			__builder.AddAttribute(335, "class", "filter-count");
			__builder.AddContent(336, cycleChallenges.Count);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(337, "\n                ");
			__builder.OpenElement(338, "button");
			__builder.AddAttribute(339, "class", "filter-tab " + ((activeFilter == "beaten") ? "active" : ""));
			__builder.AddAttribute(340, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				activeFilter = "beaten";
			}));
			__builder.AddMarkupContent(341, "\n                    Beaten ");
			__builder.OpenElement(342, "span");
			__builder.AddAttribute(343, "class", "filter-count");
			__builder.AddContent(344, beatenCount);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(345, "\n                ");
			__builder.OpenElement(346, "button");
			__builder.AddAttribute(347, "class", "filter-tab " + ((activeFilter == "unbeaten") ? "active" : ""));
			__builder.AddAttribute(348, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				activeFilter = "unbeaten";
			}));
			__builder.AddMarkupContent(349, "\n                    Remaining ");
			__builder.OpenElement(350, "span");
			__builder.AddAttribute(351, "class", "filter-count");
			__builder.AddContent(352, cycleChallenges.Count - beatenCount);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			foreach (Subsection subsection2 in subsections)
			{
				if (subsection2.Groups.Count == 0)
				{
					continue;
				}
				__builder.OpenElement(353, "section");
				__builder.AddAttribute(354, "class", "villain-section");
				if (subsections.Count > 1 || !string.Equals(subsection2.Title, CycleName, StringComparison.OrdinalIgnoreCase))
				{
					__builder.OpenElement(355, "h2");
					__builder.AddAttribute(356, "class", "subsection-title");
					__builder.AddContent(357, subsection2.Title);
					__builder.CloseElement();
				}
				else
				{
					__builder.AddMarkupContent(358, "<h2 class=\"section-title\">By Villain</h2>");
				}
				__builder.OpenElement(359, "div");
				__builder.AddAttribute(360, "class", "villain-grid");
				foreach (VillainGroup group in subsection2.Groups)
				{
					List<VTChallenge> list4 = FilterChallenges(group.Challenges);
					if (list4.Count == 0)
					{
						continue;
					}
					__builder.OpenElement(361, "details");
					__builder.AddAttribute(362, "class", "villain-card");
					__builder.AddAttribute(363, "open", group.BeatenCount > 0 || activeFilter == "unbeaten");
					__builder.OpenElement(364, "summary");
					__builder.AddAttribute(365, "class", "villain-summary");
					__builder.OpenElement(366, "div");
					__builder.AddAttribute(367, "class", "villain-info");
					__builder.OpenElement(368, "span");
					__builder.AddAttribute(369, "class", "villain-name");
					__builder.AddContent(370, DisplayVillainName(group.Villain));
					__builder.CloseElement();
					__builder.AddMarkupContent(371, "\n                                        ");
					__builder.OpenElement(372, "span");
					__builder.AddAttribute(373, "class", "villain-count " + ((group.BeatenCount == group.TotalCount) ? "complete" : ""));
					__builder.AddContent(374, group.BeatenCount);
					__builder.AddContent(375, " / ");
					__builder.AddContent(376, group.TotalCount);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(377, "\n                                    ");
					__builder.OpenElement(378, "div");
					__builder.AddAttribute(379, "class", "villain-progress");
					__builder.OpenElement(380, "div");
					__builder.AddAttribute(381, "class", "villain-progress-fill");
					__builder.AddAttribute(382, "style", "width: " + ((group.TotalCount > 0) ? (group.BeatenCount * 100 / group.TotalCount) : 0) + "%");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(383, "\n                                ");
					__builder.OpenElement(384, "div");
					__builder.AddAttribute(385, "class", "challenge-list");
					foreach (VTChallenge ch in list4.OrderBy((VTChallenge c2) => (!IsDefaultModular(c2)) ? 1 : 0).ThenBy((VTChallenge vTChallenge) => vTChallenge.Difficulty).ThenBy((VTChallenge vTChallenge) => vTChallenge.Name))
					{
						bool flag4 = beatenSet.Contains(ch.Id);
						string text6 = (flag4 ? BestLabelFor(ch.Id) : "");
						bool flag5 = IsMastered(ch.Id);
						__builder.OpenElement(386, "div");
						__builder.AddAttribute(387, "class", "challenge-row " + (flag4 ? "beaten" : "") + " " + (flag5 ? "mastered" : ""));
						__builder.AddAttribute(388, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PlayChallenge(ch)));
						__builder.OpenElement(389, "div");
						__builder.AddAttribute(390, "class", "challenge-icon");
						__builder.AddAttribute(391, "title", MarkTitleFor(ch.Id, flag5, flag4));
						RenderTreeBuilder renderTreeBuilder2 = __builder;
						string textContent;
						if (flag5)
						{
							textContent = "★";
						}
						else
						{
							textContent = (flag4 ? "✓" : "○");
						}
						renderTreeBuilder2.AddContent(392, textContent);
						__builder.CloseElement();
						__builder.AddMarkupContent(393, "\n                                            ");
						__builder.OpenElement(394, "div");
						__builder.AddAttribute(395, "class", "challenge-info");
						__builder.OpenElement(396, "div");
						__builder.AddAttribute(397, "class", "challenge-name");
						__builder.AddContent(398, ch.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(399, "\n                                                ");
						__builder.OpenElement(400, "div");
						__builder.AddAttribute(401, "class", "challenge-meta");
						__builder.OpenElement(402, "span");
						__builder.AddAttribute(403, "class", "meta-tag difficulty");
						__builder.AddAttribute(404, "title", "Difficulty grade from the VillainTheory list. Higher is harder; +0 plays about like the recommended modular set.");
						__builder.AddContent(405, FormatDifficulty(ch.Difficulty));
						__builder.CloseElement();
						__builder.AddMarkupContent(406, "\n                                                    ");
						__builder.OpenElement(407, "span");
						__builder.AddAttribute(408, "class", "meta-modules");
						__builder.AddContent(409, string.Join(" + ", ch.Modules));
						__builder.CloseElement();
						__builder.CloseElement();
						List<ChallengeHeroProgress> list5 = HeroClearsFor(ch.Id);
						if (list5.Count > 0)
						{
							__builder.OpenElement(410, "div");
							__builder.AddAttribute(411, "class", "challenge-heroes");
							foreach (ChallengeHeroProgress item6 in list5)
							{
								__builder.OpenElement(412, "span");
								__builder.AddAttribute(413, "class", "challenge-hero");
								__builder.AddAttribute(414, "title", HeroChipTitle(item6));
								if (!string.IsNullOrEmpty(item6.ImageUrl))
								{
									__builder.OpenElement(415, "img");
									__builder.AddAttribute(416, "src", item6.ImageUrl);
									__builder.AddAttribute(417, "alt");
									__builder.AddAttribute(418, "loading", "lazy");
									__builder.CloseElement();
								}
								__builder.OpenElement(419, "span");
								__builder.AddContent(420, item6.HeroName);
								__builder.CloseElement();
								__builder.AddMarkupContent(421, "\n                                                                ");
								__builder.OpenElement(422, "span");
								__builder.AddAttribute(423, "class", "challenge-hero-best");
								__builder.AddContent(424, item6.BestLabel());
								__builder.CloseElement();
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						__builder.CloseElement();
						if (!string.IsNullOrEmpty(text6))
						{
							__builder.OpenElement(425, "span");
							__builder.AddAttribute(426, "class", "best-badge " + (flag5 ? "mastered" : ""));
							__builder.AddAttribute(427, "title", "Highest difficulty beaten");
							__builder.AddContent(428, text6);
							__builder.CloseElement();
						}
						__builder.AddMarkupContent(429, "<button class=\"challenge-play-btn\" title=\"Play this challenge\">&#9658;</button>");
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (!string.IsNullOrEmpty(NextCycleName))
			{
				__builder.OpenElement(430, "section");
				__builder.AddAttribute(431, "class", "next-cycle-card");
				__builder.AddAttribute(432, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Navigation.NavigateTo($"/cycle/{ResolvedCycle + 1}");
				}));
				__builder.OpenElement(433, "div");
				__builder.AddAttribute(434, "class", "ncc-text");
				__builder.OpenElement(435, "strong");
				__builder.AddContent(436, CycleLabel(ResolvedCycle + 1));
				__builder.AddMarkupContent(437, " →");
				__builder.CloseElement();
				__builder.AddMarkupContent(438, "\n                        ");
				__builder.OpenElement(439, "span");
				__builder.AddContent(440, NextCycleName);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(441, "\n                    ");
				__builder.AddMarkupContent(442, "<span class=\"ncc-arrow\">→</span>");
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		if (playingChallenge != null)
		{
			__builder.OpenElement(443, "div");
			__builder.AddAttribute(444, "class", "launch-modal-backdrop");
			__builder.AddAttribute(445, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelPlay));
			__builder.OpenElement(446, "div");
			__builder.AddAttribute(447, "class", "launch-modal");
			__builder.AddEventStopPropagationAttribute(448, "onclick", value: true);
			__builder.OpenElement(449, "button");
			__builder.AddAttribute(450, "class", "launch-modal-close");
			__builder.AddAttribute(451, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelPlay));
			__builder.AddAttribute(452, "aria-label", "Close");
			__builder.AddContent(453, "×");
			__builder.CloseElement();
			__builder.AddMarkupContent(454, "\n                ");
			__builder.OpenElement(455, "div");
			__builder.AddAttribute(456, "class", "launch-modal-header");
			__builder.AddMarkupContent(457, "<div class=\"launch-eyebrow\">Play this challenge</div>\n                    ");
			__builder.OpenElement(458, "h2");
			__builder.AddAttribute(459, "class", "launch-title");
			__builder.AddContent(460, playingChallenge.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(461, "\n                    ");
			__builder.OpenElement(462, "p");
			__builder.AddAttribute(463, "class", "launch-matchup");
			__builder.AddContent(464, playingChallenge.Villain);
			if (playingChallenge.Modules.Any())
			{
				__builder.AddMarkupContent(465, "<span> with </span>");
				for (int num2 = 0; num2 < playingChallenge.Modules.Count; num2++)
				{
					__builder.OpenElement(466, "span");
					__builder.AddAttribute(467, "class", "launch-module");
					__builder.AddContent(468, playingChallenge.Modules[num2]);
					__builder.CloseElement();
					__builder.AddContent(469, (num2 < playingChallenge.Modules.Count - 1) ? " + " : "");
				}
			}
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(playingChallenge.Notes))
			{
				__builder.OpenElement(470, "p");
				__builder.AddAttribute(471, "class", "launch-notes");
				__builder.AddContent(472, playingChallenge.Notes);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(473, "\n                ");
			__builder.OpenElement(474, "div");
			__builder.AddAttribute(475, "class", "launch-modal-body");
			__builder.OpenElement(476, "div");
			__builder.AddAttribute(477, "class", "launch-row");
			__builder.OpenElement(478, "input");
			__builder.AddAttribute(479, "type", "text");
			__builder.AddAttribute(480, "inputmode", "numeric");
			__builder.AddAttribute(481, "class", "launch-deck-input");
			__builder.AddAttribute(482, "placeholder", "MarvelCDB or MC4DB deck ID or URL");
			__builder.AddAttribute(483, "disabled", isStartingPlay);
			__builder.AddAttribute(484, "value", BindConverter.FormatValue(playDeckIdInput));
			__builder.AddAttribute(485, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				playDeckIdInput = __value;
			}, playDeckIdInput));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(486, "\n                        ");
			__builder.OpenElement(487, "label");
			__builder.AddAttribute(488, "class", "launch-diff-label");
			__builder.AddMarkupContent(489, "<span>Standard</span>\n                            ");
			__builder.OpenElement(490, "select");
			__builder.AddAttribute(491, "class", "launch-diff-select");
			__builder.AddAttribute(492, "disabled", isStartingPlay);
			__builder.AddAttribute(493, "value", BindConverter.FormatValue(playStandard));
			__builder.AddAttribute(494, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				playStandard = __value;
			}, playStandard));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(495, "option");
			__builder.AddAttribute(496, "value", "Standard I");
			__builder.AddContent(497, "I");
			__builder.CloseElement();
			__builder.AddMarkupContent(498, "\n                                ");
			__builder.OpenElement(499, "option");
			__builder.AddAttribute(500, "value", "Standard II");
			__builder.AddContent(501, "II");
			__builder.CloseElement();
			__builder.AddMarkupContent(502, "\n                                ");
			__builder.OpenElement(503, "option");
			__builder.AddAttribute(504, "value", "Standard III");
			__builder.AddContent(505, "III");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(506, "\n                        ");
			__builder.OpenElement(507, "label");
			__builder.AddAttribute(508, "class", "launch-diff-label");
			__builder.AddMarkupContent(509, "<span>Expert</span>\n                            ");
			__builder.OpenElement(510, "select");
			__builder.AddAttribute(511, "class", "launch-diff-select");
			__builder.AddAttribute(512, "disabled", isStartingPlay);
			__builder.AddAttribute(513, "value", BindConverter.FormatValue(playExpert));
			__builder.AddAttribute(514, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				playExpert = __value;
			}, playExpert));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(515, "option");
			__builder.AddAttribute(516, "value");
			__builder.AddContent(517, "None");
			__builder.CloseElement();
			__builder.AddMarkupContent(518, "\n                                ");
			__builder.OpenElement(519, "option");
			__builder.AddAttribute(520, "value", "Expert I");
			__builder.AddContent(521, "I");
			__builder.CloseElement();
			__builder.AddMarkupContent(522, "\n                                ");
			__builder.OpenElement(523, "option");
			__builder.AddAttribute(524, "value", "Expert II");
			__builder.AddContent(525, "II");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(playError))
			{
				__builder.OpenElement(526, "div");
				__builder.AddAttribute(527, "class", "launch-error");
				__builder.AddContent(528, playError);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(529, "\n                ");
			__builder.OpenElement(530, "div");
			__builder.AddAttribute(531, "class", "launch-modal-footer");
			__builder.OpenElement(532, "button");
			__builder.AddAttribute(533, "class", "btn-secondary");
			__builder.AddAttribute(534, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelPlay));
			__builder.AddAttribute(535, "disabled", isStartingPlay);
			__builder.AddContent(536, "Cancel");
			__builder.CloseElement();
			__builder.AddMarkupContent(537, "\n                    ");
			__builder.OpenElement(538, "button");
			__builder.AddAttribute(539, "class", "btn-primary");
			__builder.AddAttribute(540, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LaunchVtChallenge));
			__builder.AddAttribute(541, "disabled", isStartingPlay || string.IsNullOrWhiteSpace(playDeckIdInput));
			__builder.AddContent(542, isStartingPlay ? "Starting..." : "Start");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(543, "<style>\n    .achievements-page { min-height: 100vh; background: #000; color: #fff; font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', sans-serif; -webkit-font-smoothing: antialiased; }\n    .top-nav { position: sticky; top: 0; z-index: 100; display: flex; align-items: center; justify-content: space-between; padding: 1rem 1.5rem; background: rgba(0,0,0,0.8); backdrop-filter: saturate(180%) blur(20px); border-bottom: 1px solid rgba(255,255,255,0.08); }\n    .back-button { display: flex; align-items: center; gap: 0.5rem; background: transparent; border: none; color: #f5f5f7; font-size: 1rem; cursor: pointer; padding: 0.5rem; margin: -0.5rem; border-radius: 8px; }\n    .back-button:hover { background: rgba(255,255,255,0.08); }\n    .nav-title { font-size: 1rem; font-weight: 600; }\n    .nav-spacer { width: 80px; }\n    .page-content { max-width: 1100px; margin: 0 auto; padding: 2rem 1.5rem 4rem; }\n    .page-header { text-align: center; margin-bottom: 3rem; }\n    .header-badge { display: inline-block; font-size: 0.7rem; font-weight: 600; letter-spacing: 0.15em; color: #ffd60a; margin-bottom: 0.75rem; }\n    .page-header h1 { font-size: 2.5rem; font-weight: 700; letter-spacing: -0.02em; margin: 0 0 0.5rem; background: linear-gradient(180deg, #fff 0%, #a1a1a6 100%); -webkit-background-clip: text; -webkit-text-fill-color: transparent; background-clip: text; }\n    .header-subtitle { font-size: 1.05rem; color: #86868b; margin: 0; }\n    .loading { text-align: center; color: #86868b; padding: 4rem 0; }\n    .stats-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 1rem; margin-bottom: 2.5rem; }\n    .stat-card { background: rgba(255,255,255,0.03); border: 1px solid rgba(255,255,255,0.08); border-radius: 16px; padding: 1.5rem; }\n    .stat-num { font-size: 2.75rem; font-weight: 700; color: #fff; line-height: 1; }\n    .stat-label { font-size: 0.85rem; color: #86868b; margin-top: 0.5rem; }\n    .stat-bar { height: 6px; background: rgba(255,255,255,0.08); border-radius: 100px; margin-top: 0.75rem; overflow: hidden; }\n    .stat-bar-fill { height: 100%; background: linear-gradient(90deg, #38bdf8, #818cf8); transition: width 0.6s; }\n    .stat-tier-badge { display: inline-block; font-size: 0.65rem; font-weight: 700; letter-spacing: 0.12em; padding: 0.3rem 0.75rem; border-radius: 100px; margin-bottom: 0.6rem; }\n    .stat-tier-name { font-size: 1.5rem; font-weight: 700; color: #fff; line-height: 1; }\n    .stat-card.tier-bronze .stat-tier-badge { background: rgba(205, 127, 50, 0.2); color: #cd7f32; }\n    .stat-card.tier-silver .stat-tier-badge { background: rgba(192, 192, 192, 0.2); color: #c0c0c0; }\n    .stat-card.tier-gold .stat-tier-badge { background: rgba(255, 215, 0, 0.2); color: #ffd700; }\n    .stat-card.tier-legendary .stat-tier-badge { background: rgba(244, 114, 182, 0.25); color: #f472b6; }\n    .stat-card.tier-none .stat-tier-badge { background: rgba(142, 142, 147, 0.2); color: #8e8e93; }\n\n    .filter-tabs { display: flex; gap: 0.5rem; margin-bottom: 2rem; flex-wrap: wrap; }\n    .filter-tab { padding: 0.6rem 1.1rem; background: rgba(255,255,255,0.04); border: 1px solid rgba(255,255,255,0.08); border-radius: 100px; color: #86868b; font-size: 0.9rem; font-weight: 500; cursor: pointer; transition: all 0.2s; display: inline-flex; align-items: center; gap: 0.5rem; }\n    .filter-tab:hover { background: rgba(255,255,255,0.08); color: #f5f5f7; }\n    .filter-tab.active { background: rgba(255, 214, 10, 0.15); border-color: rgba(255, 214, 10, 0.4); color: #ffd60a; }\n    .filter-count { font-size: 0.75rem; opacity: 0.7; padding: 0.1rem 0.4rem; background: rgba(255,255,255,0.06); border-radius: 100px; }\n\n    .section-title { font-size: 1.25rem; font-weight: 600; color: #f5f5f7; margin: 0 0 1rem; }\n    .subsection-title { font-size: 1.05rem; font-weight: 700; color: #ffd60a; letter-spacing: 0.04em; margin: 0 0 0.75rem; padding: 0.4rem 0.75rem; background: rgba(255, 214, 10, 0.08); border-left: 3px solid rgba(255, 214, 10, 0.5); border-radius: 6px; }\n    .villain-section { margin-bottom: 2rem; }\n    .villain-section:last-of-type { margin-bottom: 3rem; }\n    .villain-grid { display: flex; flex-direction: column; gap: 0.5rem; }\n    .villain-card { background: rgba(255,255,255,0.03); border: 1px solid rgba(255,255,255,0.08); border-radius: 12px; overflow: hidden; }\n    .villain-card[open] { background: rgba(255,255,255,0.05); }\n    .villain-summary { padding: 1rem 1.25rem; cursor: pointer; user-select: none; list-style: none; }\n    .villain-summary::-webkit-details-marker { display: none; }\n    .villain-info { display: flex; justify-content: space-between; align-items: center; margin-bottom: 0.5rem; }\n    .villain-name { font-size: 1rem; font-weight: 600; color: #f5f5f7; }\n    .villain-count { font-size: 0.85rem; color: #86868b; padding: 0.2rem 0.6rem; background: rgba(255,255,255,0.05); border-radius: 100px; }\n    .villain-count.complete { background: rgba(52, 199, 89, 0.15); color: #34c759; }\n    .villain-progress { height: 4px; background: rgba(255,255,255,0.08); border-radius: 100px; overflow: hidden; }\n    .villain-progress-fill { height: 100%; background: linear-gradient(90deg, #facc15, #fb923c); transition: width 0.4s; }\n\n    .challenge-list { padding: 0 1.25rem 1rem; display: flex; flex-direction: column; gap: 0.4rem; }\n    .challenge-row { display: flex; align-items: center; gap: 0.85rem; padding: 0.6rem 0.75rem; background: rgba(0,0,0,0.25); border: 1px solid transparent; border-radius: 8px; cursor: pointer; transition: all 0.15s; }\n    .challenge-row:hover { background: rgba(255,255,255,0.06); border-color: rgba(255,255,255,0.12); }\n    .challenge-row.beaten { background: rgba(52, 199, 89, 0.08); border-color: rgba(52, 199, 89, 0.18); }\n    .challenge-icon { width: 22px; height: 22px; display: flex; align-items: center; justify-content: center; border-radius: 50%; background: rgba(255,255,255,0.08); color: #86868b; font-size: 0.85rem; font-weight: 700; flex-shrink: 0; }\n    .challenge-row.beaten .challenge-icon { background: #34c759; color: #fff; }\n    .challenge-info { flex: 1; min-width: 0; }\n    .challenge-name { font-size: 0.95rem; font-weight: 600; color: #f5f5f7; }\n    .challenge-meta { font-size: 0.75rem; color: #86868b; margin-top: 0.15rem; display: flex; gap: 0.5rem; align-items: center; flex-wrap: wrap; }\n    .meta-tag { padding: 0.1rem 0.45rem; border-radius: 4px; font-weight: 500; }\n    .meta-tag.difficulty { background: rgba(255, 159, 10, 0.12); color: #ffb347; }\n    .meta-modules { color: #86868b; }\n    .best-badge { flex-shrink: 0; font-size: 0.7rem; font-weight: 700; letter-spacing: 0.04em; padding: 0.25rem 0.55rem; border-radius: 100px; background: rgba(52, 199, 89, 0.15); color: #34c759; white-space: nowrap; }\n    .best-badge.mastered { background: rgba(255, 215, 0, 0.15); color: #ffd700; }\n    .challenge-heroes { display: flex; flex-wrap: wrap; gap: 4px; margin-top: 5px; }\n    .challenge-hero { display: inline-flex; align-items: center; gap: 4px; padding: 1px 6px 1px 1px; font-size: 0.72rem; color: rgba(255,255,255,0.75); background: rgba(255,255,255,0.05); border-radius: 999px; }\n    .challenge-hero img { width: 16px; height: 16px; border-radius: 50%; object-fit: cover; object-position: 50% 18%; }\n    .challenge-hero-best { color: rgba(255,255,255,0.5); }\n    .challenge-row.mastered { background: rgba(255, 215, 0, 0.06); border-color: rgba(255, 215, 0, 0.2); }\n    .challenge-row.mastered .challenge-icon { background: rgba(255, 215, 0, 0.9); color: #1a1a1a; }\n    .challenge-play-btn { background: rgba(56, 189, 248, 0.15); border: 1px solid rgba(56, 189, 248, 0.25); color: #38bdf8; width: 32px; height: 32px; border-radius: 8px; cursor: pointer; font-size: 0.8rem; flex-shrink: 0; }\n    .challenge-play-btn:hover { background: rgba(56, 189, 248, 0.25); transform: scale(1.05); }\n\n    .next-cycle-card { display: flex; align-items: center; justify-content: space-between; padding: 1.25rem 1.5rem; background: linear-gradient(135deg, rgba(56,189,248,0.12), rgba(129,140,248,0.06)); border: 1px solid rgba(56,189,248,0.3); border-radius: 14px; cursor: pointer; transition: transform 0.15s, border-color 0.2s; margin-top: 2rem; }\n    .next-cycle-card:hover { transform: translateY(-1px); border-color: rgba(56,189,248,0.55); }\n    .ncc-text { display: flex; flex-direction: column; gap: 0.15rem; }\n    .ncc-text strong { color: #fff; font-size: 1rem; }\n    .ncc-text span { color: #c1c1c6; font-size: 0.85rem; }\n    .ncc-arrow { color: #38bdf8; font-size: 1.5rem; font-weight: 700; }\n\n    .launch-modal-backdrop { position: fixed; inset: 0; background: rgba(0,0,0,0.7); backdrop-filter: blur(8px); display: flex; align-items: center; justify-content: center; z-index: 1000; padding: 1rem; }\n    .launch-modal { position: relative; width: 100%; max-width: 540px; background: linear-gradient(180deg, #1c1c1e 0%, #0a0a0a 100%); border: 1px solid rgba(255,255,255,0.12); border-radius: 20px; padding: 1.75rem 1.75rem 1.25rem; max-height: 90vh; overflow-y: auto; }\n    .launch-modal-close { position: absolute; top: 1rem; right: 1rem; width: 32px; height: 32px; border: none; background: rgba(255,255,255,0.08); color: #fff; border-radius: 50%; cursor: pointer; font-size: 1.4rem; line-height: 1; }\n    .launch-modal-close:hover { background: rgba(255,255,255,0.15); }\n    .launch-modal-header { padding-right: 2rem; margin-bottom: 1rem; }\n    .launch-eyebrow { font-size: 0.7rem; font-weight: 600; letter-spacing: 0.15em; color: #38bdf8; margin-bottom: 0.4rem; text-transform: uppercase; }\n    .launch-title { font-size: 1.5rem; font-weight: 700; margin: 0 0 0.4rem; color: #fff; }\n    .launch-matchup { color: #d1d1d6; margin: 0 0 0.4rem; font-size: 0.95rem; }\n    .launch-module { color: #ffd60a; font-weight: 500; }\n    .launch-notes { color: #86868b; font-size: 0.85rem; margin: 0.4rem 0 0; line-height: 1.4; }\n    .launch-modal-body { margin: 1rem 0; }\n    .launch-row { display: flex; gap: 0.6rem; align-items: center; flex-wrap: wrap; }\n    .launch-deck-input, .launch-diff-select { padding: 0.7rem 0.9rem; background: rgba(255,255,255,0.06); border: 1px solid rgba(255,255,255,0.15); border-radius: 10px; color: #fff; font-size: 0.95rem; font-family: inherit; }\n    .launch-deck-input { flex: 1 1 180px; min-width: 0; }\n    .launch-diff-label { display: inline-flex; align-items: center; gap: 0.4rem; color: rgba(255,255,255,0.75); font-size: 0.85rem; font-weight: 500; }\n    .launch-diff-label .launch-diff-select { padding: 0.55rem 0.7rem; }\n    .launch-deck-input:focus, .launch-diff-select:focus { outline: none; border-color: rgba(56,189,248,0.5); background: rgba(255,255,255,0.1); }\n    .launch-diff-select option { background: #1f2937; color: #fff; }\n    .launch-error { margin-top: 0.6rem; padding: 0.6rem 0.85rem; background: rgba(239,68,68,0.12); border: 1px solid rgba(239,68,68,0.3); border-radius: 8px; color: #fca5a5; font-size: 0.9rem; }\n    .launch-modal-footer { display: flex; gap: 0.75rem; justify-content: flex-end; margin-top: 1rem; }\n    .btn-primary { padding: 0.75rem 1.5rem; background: linear-gradient(135deg, #38bdf8, #818cf8); border: none; border-radius: 10px; color: #fff; font-size: 0.95rem; font-weight: 600; cursor: pointer; }\n    .btn-primary:hover:not(:disabled) { transform: translateY(-1px); box-shadow: 0 6px 20px rgba(56,189,248,0.25); }\n    .btn-primary:disabled { opacity: 0.5; cursor: not-allowed; }\n    .btn-secondary { padding: 0.75rem 1.25rem; background: rgba(255,255,255,0.08); border: none; border-radius: 10px; color: #fff; font-size: 0.95rem; cursor: pointer; }\n    .btn-secondary:hover:not(:disabled) { background: rgba(255,255,255,0.12); }\n    .btn-secondary:disabled { opacity: 0.5; cursor: not-allowed; }\n\n    @media (max-width: 600px) {\n        .launch-row { flex-direction: column; align-items: stretch; }\n        .launch-deck-input, .launch-diff-select { width: 100%; }\n        .page-content { padding: 1.5rem 1rem; }\n        .page-header h1 { font-size: 1.75rem; }\n        .stats-grid { grid-template-columns: 1fr 1fr; }\n    }\n</style>");
	}

	private static string CycleLabel(int n)
	{
		if (n < 12)
		{
			return $"Cycle {n}";
		}
		return "Custom";
	}

	protected override async Task OnParametersSetAsync()
	{
		string text = new Uri(Navigation.Uri).AbsolutePath.Trim('/');
		int result;
		if (Number > 0)
		{
			ResolvedCycle = Number;
		}
		else if (text.StartsWith("cycle") && int.TryParse(text.Substring("cycle".Length), out result))
		{
			ResolvedCycle = result;
		}
		if (ResolvedCycle < 1 || ResolvedCycle > 12)
		{
			ResolvedCycle = 1;
		}
		CycleName = (CycleNames.TryGetValue(ResolvedCycle, out string value) ? value : $"Cycle {ResolvedCycle}");
		NextCycleName = (CycleNames.TryGetValue(ResolvedCycle + 1, out string value2) ? value2 : "");
		await LoadAsync();
	}

	private async Task LoadAsync()
	{
		isLoading = true;
		try
		{
			VTChallengePool pool = await DailyService.GetPoolAsync();
			await Custom.LoadAsync();
			cycleChallenges = pool.Challenges.Where((VTChallenge c) => c.Cycle == ResolvedCycle && !Custom.HidesChallenge(c)).ToList();
			Dictionary<string, ChallengeProgress> progress = await ProgressService.GetAllProgressAsync();
			bestByVt = await DailyService.GetBestVtProgressAsync(progress);
			heroByVt = (await ProgressService.GetHeroProgressAsync()).Where((KeyValuePair<string, List<ChallengeHeroProgress>> kv) => kv.Key.StartsWith("vt-", StringComparison.Ordinal)).ToDictionary((KeyValuePair<string, List<ChallengeHeroProgress>> kv) => kv.Key.Substring(3), (KeyValuePair<string, List<ChallengeHeroProgress>> kv) => kv.Value, StringComparer.OrdinalIgnoreCase);
			beatenSet = new HashSet<string>((await DailyService.GetBeatenVtChallengesAsync(progress)).Where((string id) => cycleChallenges.Any((VTChallenge c) => c.Id == id)));
			beatenCount = beatenSet.Count;
			expertBeatenCount = cycleChallenges.Count((VTChallenge c) => bestByVt.TryGetValue(c.Id, out ChallengeProgress value) && value.BestExpert > 0);
			BuildSubsections();
			UpdateTier();
		}
		finally
		{
			isLoading = false;
		}
	}

	private void BuildSubsections()
	{
		Dictionary<string, VillainGroup> dictionary = (from c in cycleChallenges
			group c by c.Villain into g
			select new VillainGroup
			{
				Villain = g.Key,
				Challenges = g.ToList(),
				BeatenCount = g.Count((VTChallenge c) => beatenSet.Contains(c.Id)),
				TotalCount = g.Count()
			}).ToList().ToDictionary((VillainGroup g) => NormalizeVillain(g.Villain), (VillainGroup g) => g);
		List<Subsection> list = new List<Subsection>();
		if (CanonicalSubsections.TryGetValue(ResolvedCycle, out List<(string, string[])> value))
		{
			foreach (var item3 in value)
			{
				string item = item3.Item1;
				string[] item2 = item3.Item2;
				List<VillainGroup> list2 = new List<VillainGroup>();
				string[] array = item2;
				for (int num = 0; num < array.Length; num++)
				{
					string key = NormalizeVillain(array[num]);
					if (dictionary.TryGetValue(key, out var value2))
					{
						list2.Add(value2);
						dictionary.Remove(key);
					}
				}
				if (list2.Count > 0)
				{
					list.Add(new Subsection(item, list2));
				}
			}
		}
		if (dictionary.Count > 0)
		{
			List<VillainGroup> groups = (from g in dictionary.Values
				orderby g.BeatenCount descending, g.Villain
				select g).ToList();
			string title = ((list.Count == 0) ? CycleName : "Other");
			list.Add(new Subsection(title, groups));
		}
		subsections = list;
	}

	private static string NormalizeVillain(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return "";
		}
		string text = raw;
		int num = text.IndexOf('(');
		if (num > 0)
		{
			text = text.Substring(0, num);
		}
		return text.Trim().ToLowerInvariant();
	}

	private static bool IsDefaultModular(VTChallenge c)
	{
		return c.Id.StartsWith("default-modular-", StringComparison.OrdinalIgnoreCase);
	}

	private static string DisplayVillainName(string raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			return raw;
		}
		int num = raw.IndexOf('(');
		if (num <= 0)
		{
			return raw;
		}
		return raw.Substring(0, num).Trim();
	}

	private void UpdateTier()
	{
		ChallengeTier t = ChallengeTierHelper.From(beatenCount, cycleChallenges.Count);
		tierClass = ChallengeTierHelper.CssClass(t);
		tierName = ChallengeTierHelper.Name(t);
		int num = ChallengeTierHelper.ToNextTier(beatenCount, cycleChallenges.Count);
		tierProgressLabel = ((num > 0) ? $"{num} to next tier" : "Top tier reached");
	}

	private static string ClearLevels(ChallengeHeroProgress h)
	{
		List<string> list = new List<string>();
		if (h.BestExpert > 0)
		{
			list.Add("Expert " + ChallengeProgress.Roman(h.BestExpert));
		}
		if (h.BestStandard > 0)
		{
			list.Add("Standard " + ChallengeProgress.Roman(h.BestStandard));
		}
		if (list.Count <= 0)
		{
			return "beaten";
		}
		return string.Join(", ", list);
	}

	private static string HeroChipTitle(ChallengeHeroProgress h)
	{
		if (h.Aspects.Count <= 0)
		{
			return h.HeroName + ", " + h.BestLabel();
		}
		return $"{h.HeroName} ({string.Join(", ", h.Aspects)}), {h.BestLabel()}";
	}

	private static string Initials(string name)
	{
		return string.Concat(from w in name.Split(new char[2] { ' ', '-' }, StringSplitOptions.RemoveEmptyEntries).Take(2)
			select char.ToUpperInvariant(w[0]));
	}

	private string BestLabelFor(string vtId)
	{
		if (bestByVt.TryGetValue(vtId, out ChallengeProgress value))
		{
			string text = value.BestLabel();
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
		}
		if (!beatenSet.Contains(vtId))
		{
			return "";
		}
		return "Std I";
	}

	private List<ChallengeHeroProgress> HeroClearsFor(string vtId)
	{
		if (!heroByVt.TryGetValue(vtId, out List<ChallengeHeroProgress> value) || value == null)
		{
			return EmptyHeroClears;
		}
		return value;
	}

	private bool IsMastered(string vtId)
	{
		if (bestByVt.TryGetValue(vtId, out ChallengeProgress value))
		{
			return value.BestExpert > 0;
		}
		return false;
	}

	private string MarkTitleFor(string vtId, bool mastered, bool beaten)
	{
		if (mastered)
		{
			return "Beaten on Expert (" + BestLabelFor(vtId) + ")";
		}
		if (beaten)
		{
			return "Beaten (" + BestLabelFor(vtId) + ")";
		}
		return "Not beaten yet";
	}

	private List<VTChallenge> FilterChallenges(List<VTChallenge> list)
	{
		string text = activeFilter;
		if (!(text == "beaten"))
		{
			if (text == "unbeaten")
			{
				return list.Where((VTChallenge c) => !beatenSet.Contains(c.Id)).ToList();
			}
			return list;
		}
		return list.Where((VTChallenge c) => beatenSet.Contains(c.Id)).ToList();
	}

	private string FormatDifficulty(int diff)
	{
		if (diff > 0)
		{
			return $"+{diff}";
		}
		if (diff < 0)
		{
			return diff.ToString();
		}
		return "+0";
	}

	private async Task PlayChallenge(VTChallenge ch)
	{
		playingChallenge = ch;
		playDeckIdInput = "";
		(string, string) tuple = await DifficultyPrefs.GetAsync();
		string item = tuple.Item1;
		string item2 = tuple.Item2;
		playStandard = item;
		playExpert = item2 ?? "";
		playError = null;
		isStartingPlay = false;
	}

	private void CancelPlay()
	{
		if (!isStartingPlay)
		{
			playingChallenge = null;
			playError = null;
		}
	}

	private async Task LaunchVtChallenge()
	{
		if (playingChallenge == null || isStartingPlay)
		{
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(playDeckIdInput, out var deckId))
		{
			playError = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";
			return;
		}
		isStartingPlay = true;
		playError = null;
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
				playError = "Failed to validate deck";
				return;
			}
			DeckValidationResponse validation = await httpResponseMessage.Content.ReadFromJsonAsync<DeckValidationResponse>();
			if (validation == null || !validation.IsValid)
			{
				playError = validation?.Error ?? "Invalid deck";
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
			string text = playStandard;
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
			if (!string.IsNullOrEmpty(playExpert))
			{
				baseDifficulty = "Expert";
				list3.Add((playExpert == "Expert II") ? "Expert II" : "Expert");
			}
			if (playFriends > 0)
			{
				if (playExtraSeats.Count > 0)
				{
					playError = "An online table seats one hero per person for now: remove the extra hands or the friends.";
					return;
				}
				string ladderId = "vt-" + playingChallenge.Id;
				text = playStandard;
				int num = ((text == "Standard II") ? 2 : ((!(text == "Standard III")) ? 1 : 3));
				int ladderStandard = num;
				text = playExpert;
				num = ((text == "Expert I") ? 1 : ((text == "Expert II") ? 2 : 0));
				int ladderExpert = num;
				string tableId = await TableLauncher.OpenAsync(GameApi, "VT - " + playingChallenge.Villain, playingChallenge.VillainId, list3.Concat(playingChallenge.ModuleIds).ToList(), baseDifficulty, validation.HeroName ?? "", validation.Aspect, deckId, playingChallenge.MainSchemeStage1, playingChallenge.MainSchemeStage2, playFriends, null, endeavorExpert: false, 1, 0, null, ladderId, ladderStandard, ladderExpert);
				if (tableId == null)
				{
					playError = "Could not open the table.";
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
				Name = "VT - " + (validation.HeroName ?? "Hero") + " vs " + playingChallenge.Villain,
				HeroId = (validation.HeroName ?? ""),
				VillainId = playingChallenge.VillainId,
				ModuleIds = list3.Concat(playingChallenge.ModuleIds).ToList(),
				Difficulty = baseDifficulty,
				DeckId = deckId,
				Aspect = validation.Aspect,
				ExtraSeats = playExtraSeats,
				MainSchemeStage1 = playingChallenge.MainSchemeStage1,
				MainSchemeStage2 = playingChallenge.MainSchemeStage2
			};
			HttpResponseMessage httpResponseMessage2 = await Http.PostAsJsonAsync("api/challenge/play-preset", request);
			if (!httpResponseMessage2.IsSuccessStatusCode)
			{
				playError = "Failed to start: " + await httpResponseMessage2.Content.ReadAsStringAsync();
				return;
			}
			PresetChallengeResponse result = await httpResponseMessage2.Content.ReadFromJsonAsync<PresetChallengeResponse>();
			if (result == null || string.IsNullOrEmpty(result.GameSessionId))
			{
				playError = "Failed to create game";
				return;
			}
			text = playStandard;
			int num2 = ((text == "Standard II") ? 2 : ((!(text == "Standard III")) ? 1 : 3));
			int standardLevel = num2;
			text = playExpert;
			num2 = ((text == "Expert I") ? 1 : ((text == "Expert II") ? 2 : 0));
			int expertLevel = num2;
			await DifficultyPrefs.SaveAsync(playStandard, string.IsNullOrEmpty(playExpert) ? null : playExpert);
			try
			{
				await ProgressService.StartChallengeAsync("vt-" + playingChallenge.Id, baseDifficulty, result.GameSessionId, standardLevel, expertLevel);
			}
			catch
			{
			}
			await LastGameSetupStorage.SaveAsync(JS, result.GameSessionId, request, new LastGameSetupStorage.ChallengeContext
			{
				ChallengeId = "vt-" + playingChallenge.Id,
				Difficulty = baseDifficulty,
				StandardLevel = standardLevel,
				ExpertLevel = expertLevel
			});
			Navigation.NavigateTo("/game/" + result.GameSessionId);
		}
		catch (Exception ex)
		{
			playError = "Error: " + ex.Message;
		}
		finally
		{
			isStartingPlay = false;
			StateHasChanged();
		}
	}
}
