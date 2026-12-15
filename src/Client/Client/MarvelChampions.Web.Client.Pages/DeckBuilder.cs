using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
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
using Microsoft.JSInterop;
using __Blazor.MarvelChampions.Web.Client.Pages.DeckBuilder;

namespace MarvelChampions.Web.Client.Pages;

[Authorize]
[Route("/decks")]
[Route("/decks/new")]
[Route("/decks/edit/{DeckId:guid?}")]
public class DeckBuilder : ComponentBase, IDisposable
{
	private enum View
	{
		List,
		PickHero,
		Build
	}

	private enum DeckSort
	{
		Edited,
		Created,
		Hero,
		Name
	}

	private record DeckEntry(CatalogCardDto Card, int Quantity, bool IsSignature);

	private CampaignSeatDto? campaignSeat;

	private string? campaignTitle;

	private string? campaignSeatError;

	private View view;

	private DeckCatalogDto catalog = new DeckCatalogDto();

	private List<SavedDraftDto> savedDecks = new List<SavedDraftDto>();

	private Guid? deleteArmed;

	private DeckDraftDto draft = new DeckDraftDto();

	private Guid? editingId;

	private DeckLegalityDto? legality;

	private bool loadingDecks = true;

	private bool saving;

	private bool endeavorMode;

	private bool endeavorNoCampaign;

	private bool deckOpen;

	private bool kitOpen;

	private string heroSearch = "";

	private string search = "";

	private string typeFilter = "All";

	private string aspectFilter = "All";

	private const string AllAspectsFilter = "All";

	private const string BasicAspect = "Basic";

	private int costFilter = -1;

	private CatalogCardDto? hover;

	private bool hoverInDeck;

	private CatalogHeroDto? heroHover;

	private bool heroCardOpen;

	private int heroFaceIndex;

	private int minSize = 40;

	private int signatureCounted;

	private int catalogCardCount;

	private CancellationTokenSource? validateCts;

	private static readonly string[] AllAspects = new string[5] { "Aggression", "Justice", "Leadership", "Protection", "Pool" };

	private static readonly string[] CustomAspects = new string[2] { "Determination", "Venomized" };

	private static readonly string[] TypeFilters = new string[7] { "All", "Ally", "Event", "Player Side Scheme", "Support", "Upgrade", "Resource" };

	private static readonly int[] CostFilters = new int[7] { -1, 0, 1, 2, 3, 4, 5 };

	private static readonly string[] ResourceOrder = new string[4] { "Physical", "Mental", "Energy", "Wild" };

	private static readonly string[] CurveBuckets = new string[8] { "0", "1", "2", "3", "4", "5", "6", "7+" };

	private GameEnvironment environment;

	private List<string> limitedProducts = new List<string>();

	private const string EnvironmentKey = "deckbuilder.environment";

	private bool showCustomCards;

	private const string CustomCardsKey = "deckbuilder.customCards";

	private static readonly (DeckSort Key, string Label)[] DeckSorts = new (DeckSort, string)[4]
	{
		(DeckSort.Edited, "Last edited"),
		(DeckSort.Created, "Newest"),
		(DeckSort.Hero, "Hero A–Z"),
		(DeckSort.Name, "Deck name A–Z")
	};

	private DeckSort deckSort;

	private string? deckAspect;

	private List<BuilderPreconDto> heroPrecons = new List<BuilderPreconDto>();

	private bool importOpen;

	private bool importing;

	private string importInput = "";

	private string? importError;

	private List<ImportSkippedCardDto>? importSkipped;

	private string importSource = "";

	private readonly Dictionary<string, (Dictionary<string, int> Slots, Dictionary<string, int> Draft)> _aspectStash = new Dictionary<string, (Dictionary<string, int>, Dictionary<string, int>)>();

	private DeckDraftDto? _aspectStashDeck;

	private Dictionary<string, CatalogCardDto> cardsById = new Dictionary<string, CatalogCardDto>();

	private readonly CardPeek _peek = new CardPeek();

	private bool addToDraft;

	private Guid? copyingId;

	private const string AllPacksFilter = "";

	private const string OfficialPackFilter = "\u0001official";

	private const string UnnamedCustomPack = "Other custom";

	private string packFilter = "";

	private bool heroFavoritesOnly;

	private bool heroEditing;

	private List<CatalogCardDto> pool = new List<CatalogCardDto>();

	private List<CatalogCardDto> visible = new List<CatalogCardDto>();

	private string filterKey = "";

	private const string KitGroup = "Identity kit";

	[Parameter]
	public Guid? DeckId { get; set; }

	[SupplyParameterFromQuery(Name = "hero")]
	public string? HeroQuery { get; set; }

	[SupplyParameterFromQuery(Name = "endeavor")]
	public string? EndeavorQuery { get; set; }

	[SupplyParameterFromQuery(Name = "returnUrl")]
	public string? ReturnUrl { get; set; }

	[SupplyParameterFromQuery(Name = "campaignRun")]
	public int? CampaignRunQuery { get; set; }

	[SupplyParameterFromQuery(Name = "campaignSeat")]
	public int? CampaignSeatQuery { get; set; }

	private string? SafeReturnUrl
	{
		get
		{
			string returnUrl = ReturnUrl;
			if (returnUrl == null || returnUrl.Length <= 0 || !returnUrl.StartsWith('/') || returnUrl.StartsWith("//") || returnUrl.Contains('\\'))
			{
				return null;
			}
			return returnUrl;
		}
	}

	private string? PeekArt
	{
		get
		{
			string text = heroHover?.ImageUrl;
			if (text == null)
			{
				CatalogCardDto? catalogCardDto = hover;
				if (catalogCardDto == null)
				{
					return null;
				}
				text = catalogCardDto.ImageUrl;
			}
			return text;
		}
	}

	private string? PeekName
	{
		get
		{
			string text = heroHover?.Name;
			if (text == null)
			{
				CatalogCardDto? catalogCardDto = hover;
				if (catalogCardDto == null)
				{
					return null;
				}
				text = catalogCardDto.Name;
			}
			return text;
		}
	}

	private List<IdentityFaceDto> HeroFaces
	{
		get
		{
			List<IdentityFaceDto> list = SelectedHero?.Faces;
			if (list == null || list.Count <= 0)
			{
				if (!string.IsNullOrEmpty(SelectedHero?.ImageUrl))
				{
					return new List<IdentityFaceDto>
					{
						new IdentityFaceDto
						{
							Name = SelectedHero.Name,
							ImageUrl = SelectedHero.ImageUrl,
							Kind = "Hero"
						}
					};
				}
				return new List<IdentityFaceDto>();
			}
			return list;
		}
	}

	private IdentityFaceDto? HeroCardFace
	{
		get
		{
			if (heroFaceIndex >= HeroFaces.Count)
			{
				return HeroFaces.FirstOrDefault();
			}
			return HeroFaces[heroFaceIndex];
		}
	}

	private IEnumerable<string> PickableAspects => AllAspects.Concat(CustomAspects.Where((string aspect) => IsChosenAspect(aspect) || (showCustomCards && Custom.ShowCustom && !endeavorMode && catalog.Cards.Any((CatalogCardDto c) => c.IsCustom && c.Aspect == aspect))));

	private CatalogHeroDto? SelectedHero => catalog.Heroes.FirstOrDefault((CatalogHeroDto h) => h.Name == draft.HeroName);

	private int CustomCardsOffered
	{
		get
		{
			if (Custom.ShowCustom && !endeavorMode)
			{
				return catalog.Cards.Count((CatalogCardDto c) => c.IsCustom && HeroDeckRules.IsEligible(draft.HeroName, EffectiveAspects, c) && ShinobiPaths.Offered(c, draft.Slots.Keys) && DeckCardMatching.TeamUpAllows(c, SelectedHero));
			}
			return 0;
		}
	}

	private HashSet<string>? AllowedProducts => GameEnvironments.AllowedProducts(environment, limitedProducts);

	private RenderFragment EnvironmentPicker => (RenderTreeBuilder __builder2) =>
	{
		__builder2.OpenElement(855, "label");
		__builder2.AddAttribute(856, "class", "db__envpick");
		__builder2.AddAttribute(857, "title", "Game environment: which products this deck is built from");
		__builder2.AddMarkupContent(858, "<span class=\"t-tiny t-ink-3\">Environment</span>\n        ");
		__builder2.OpenElement(859, "select");
		__builder2.AddAttribute(860, "class", "field__input");
		__builder2.AddAttribute(861, "value", environment);
		__builder2.AddAttribute(862, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)EnvironmentPicked));
		__builder2.OpenElement(863, "option");
		__builder2.AddAttribute(864, "value", GameEnvironment.Legacy);
		__builder2.AddContent(865, "Legacy (every product)");
		__builder2.CloseElement();
		__builder2.AddMarkupContent(866, "\n          ");
		__builder2.OpenElement(867, "option");
		__builder2.AddAttribute(868, "value", GameEnvironment.Current);
		__builder2.AddContent(869, "Current");
		__builder2.CloseElement();
		__builder2.AddMarkupContent(870, "\n          ");
		__builder2.OpenElement(871, "option");
		__builder2.AddAttribute(872, "value", GameEnvironment.Limited);
		__builder2.AddContent(873, "Limited");
		__builder2.CloseElement();
		__builder2.CloseElement();
		__builder2.CloseElement();
	};

	private RenderFragment EnvironmentRules => (RenderTreeBuilder __builder2) =>
	{
		if (environment == GameEnvironment.Current)
		{
			__builder2.OpenElement(874, "div");
			__builder2.AddAttribute(875, "class", "db__rule");
			__builder2.AddMarkupContent(876, "<span class=\"db__rulename t-label\">Current Environment</span>\n          ");
			__builder2.OpenElement(877, "span");
			__builder2.AddAttribute(878, "class", "db__ruletext");
			__builder2.AddMarkupContent(879, "The core set and the most recent products:\n            ");
			__builder2.AddContent(880, string.Join(", ", from gameProduct in GameEnvironments.Products
				where gameProduct.InCurrent && gameProduct.Kind != ProductKind.Core
				select gameProduct.Name));
			__builder2.AddMarkupContent(881, ".\n            The hero list and card pool show only these.");
			__builder2.CloseElement();
			__builder2.CloseElement();
		}
		else if (environment == GameEnvironment.Limited)
		{
			__builder2.OpenElement(882, "div");
			__builder2.AddAttribute(883, "class", "db__rule db__env");
			__builder2.AddMarkupContent(884, "<span class=\"db__rulename t-label\">Limited Environment</span>\n          ");
			__builder2.OpenElement(885, "span");
			__builder2.AddAttribute(886, "class", "db__ruletext");
			__builder2.AddContent(887, "The core set, plus up to ");
			__builder2.AddContent(888, 3);
			__builder2.AddMarkupContent(889, " campaign or scenario\n            expansions and up to ");
			__builder2.AddContent(890, 4);
			__builder2.AddContent(891, " hero packs. Products from one release wave are a good place to start.");
			__builder2.CloseElement();
			__builder2.AddMarkupContent(892, "\n          ");
			__builder2.OpenElement(893, "div");
			__builder2.AddAttribute(894, "class", "db__envgroup");
			__builder2.OpenElement(895, "span");
			__builder2.AddAttribute(896, "class", "t-tiny t-ink-3");
			__builder2.AddContent(897, "Expansions ");
			__builder2.AddContent(898, LimitedCount(ProductKind.Expansion));
			__builder2.AddContent(899, "/");
			__builder2.AddContent(900, 3);
			__builder2.CloseElement();
			__builder2.AddMarkupContent(901, "\n            ");
			__builder2.OpenElement(902, "div");
			__builder2.AddAttribute(903, "class", "db__chips");
			foreach (GameProduct item in GameEnvironments.Products.Where((GameProduct gameProduct) => gameProduct.Kind == ProductKind.Expansion))
			{
				GameProduct p = item;
				__builder2.OpenElement(904, "button");
				__builder2.AddAttribute(905, "class", "db__filter " + (limitedProducts.Contains(p.Code) ? "is-on" : ""));
				__builder2.AddAttribute(906, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleLimitedProduct(p)));
				__builder2.SetKey(p.Code);
				__builder2.AddContent(907, p.Name);
				__builder2.CloseElement();
			}
			__builder2.CloseElement();
			__builder2.CloseElement();
			__builder2.AddMarkupContent(908, "\n          ");
			__builder2.OpenElement(909, "div");
			__builder2.AddAttribute(910, "class", "db__envgroup");
			__builder2.OpenElement(911, "span");
			__builder2.AddAttribute(912, "class", "t-tiny t-ink-3");
			__builder2.AddContent(913, "Hero packs ");
			__builder2.AddContent(914, LimitedCount(ProductKind.HeroPack));
			__builder2.AddContent(915, "/");
			__builder2.AddContent(916, 4);
			__builder2.CloseElement();
			__builder2.AddMarkupContent(917, "\n            ");
			__builder2.OpenElement(918, "div");
			__builder2.AddAttribute(919, "class", "db__chips");
			foreach (GameProduct item2 in GameEnvironments.Products.Where((GameProduct gameProduct) => gameProduct.Kind == ProductKind.HeroPack))
			{
				GameProduct p2 = item2;
				__builder2.OpenElement(920, "button");
				__builder2.AddAttribute(921, "class", "db__filter " + (limitedProducts.Contains(p2.Code) ? "is-on" : ""));
				__builder2.AddAttribute(922, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleLimitedProduct(p2)));
				__builder2.SetKey(p2.Code);
				__builder2.AddContent(923, p2.Name);
				__builder2.CloseElement();
			}
			__builder2.CloseElement();
			__builder2.CloseElement();
			__builder2.CloseElement();
		}
	};

	private List<string> CampaignProblems
	{
		get
		{
			List<string> list = new List<string>();
			if (campaignSeat == null)
			{
				return list;
			}
			List<string> list2 = (from c in draft.Slots.Keys.Select(Find)
				where c != null && IsCampaignBanned(c)
				select c.Name).Distinct().ToList();
			if (list2.Count > 0)
			{
				list.Add($"{string.Join(", ", list2)} {((list2.Count == 1) ? "is" : "are")} removed for the rest of this campaign. Take {((list2.Count == 1) ? "it" : "them")} out, or the launch will.");
			}
			if (!campaignSeat.Overlay.DeckLocked)
			{
				return list;
			}
			Dictionary<string, int> expected = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			foreach (CampaignCardRefDto locked in campaignSeat.Overlay.LockedCards)
			{
				CatalogCardDto catalogCardDto = FindByAnyId(locked.Code) ?? catalog.Cards.FirstOrDefault((CatalogCardDto c) => string.Equals(c.Name, locked.Name, StringComparison.OrdinalIgnoreCase));
				if (catalogCardDto != null && !IsCampaignBanned(catalogCardDto))
				{
					expected[catalogCardDto.Id] = expected.GetValueOrDefault(catalogCardDto.Id) + 1;
				}
			}
			List<string> list3 = (from kv in expected
				where draft.Slots.GetValueOrDefault(kv.Key) < kv.Value
				select CopiesLabel(kv.Key, kv.Value - draft.Slots.GetValueOrDefault(kv.Key))).ToList();
			List<string> list4 = (from kv in CustomSlots
				where kv.Value > expected.GetValueOrDefault(kv.Key)
				select CopiesLabel(kv.Key, kv.Value - expected.GetValueOrDefault(kv.Key))).ToList();
			if (list3.Count > 0 || list4.Count > 0)
			{
				list.Add("Expert campaign: your aspect and basic cards are fixed from the first scenario." + ((list3.Count > 0) ? (" Missing: " + string.Join(", ", list3) + ".") : "") + ((list4.Count > 0) ? (" Not in the locked deck: " + string.Join(", ", list4) + ".") : ""));
			}
			return list;
		}
	}

	private List<SavedDraftDto> VisibleDecks
	{
		get
		{
			if (!endeavorMode || endeavorNoCampaign)
			{
				return savedDecks;
			}
			return savedDecks.Where(FitsEndeavorLibrary).ToList();
		}
	}

	private int HiddenDeckCount => savedDecks.Count - VisibleDecks.Count;

	private List<string> DeckAspectOptions => (from a in VisibleDecks.SelectMany(DeckAspects)
		where !string.IsNullOrWhiteSpace(a)
		select a).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy((string a) => a, StringComparer.OrdinalIgnoreCase).ToList();

	private List<SavedDraftDto> ArrangedDecks
	{
		get
		{
			IEnumerable<SavedDraftDto> source = VisibleDecks;
			if (deckAspect != null && DeckAspectOptions.Contains(deckAspect, StringComparer.OrdinalIgnoreCase))
			{
				source = source.Where((SavedDraftDto d) => DeckAspects(d).Contains(deckAspect, StringComparer.OrdinalIgnoreCase));
			}
			return (deckSort switch
			{
				DeckSort.Created => (IEnumerable<SavedDraftDto>)source.OrderByDescending((SavedDraftDto d) => d.CreatedAt),
				DeckSort.Hero => source.OrderBy((SavedDraftDto d) => d.HeroName, StringComparer.OrdinalIgnoreCase).ThenBy((SavedDraftDto d) => d.Name, StringComparer.OrdinalIgnoreCase),
				DeckSort.Name => source.OrderBy((SavedDraftDto d) => d.Name, StringComparer.OrdinalIgnoreCase),
				_ => source.OrderByDescending((SavedDraftDto d) => d.ModifiedAt),
			}).ToList();
		}
	}

	private HeroDeckRule? HeroRule => HeroDeckRules.For(draft.HeroName);

	private int AspectsWanted
	{
		get
		{
			HeroDeckRule? heroRule = HeroRule;
			if (heroRule == null || !heroRule.AllAspects)
			{
				return HeroRule?.AspectCount ?? 1;
			}
			return 0;
		}
	}

	private int AspectsChosen => draft.ChosenAspects.Count;

	private List<string> EffectiveAspects => HeroDeckRules.EffectiveAspects(draft.HeroName, draft.ChosenAspects, draft.Slots.Keys).ToList();

	private int DraftCopies => draft.DraftSlots.Values.Sum();

	private List<CatalogCardDto> DraftEntries => (from kv in draft.DraftSlots
		where kv.Value > 0
		select Find(kv.Key) into c
		where c != null
		select (c)).OrderBy((CatalogCardDto c) => c.Name, StringComparer.OrdinalIgnoreCase).ToList();

	private string[] AspectFilters
	{
		get
		{
			List<string> list = new List<string> { "All" };
			list.AddRange(EffectiveAspects);
			list.Add("Basic");
			if (pool.Any((CatalogCardDto c) => c.Aspect == "Shinobi"))
			{
				list.Add("Shinobi");
			}
			return list.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		}
	}

	private List<string> CustomPacks => pool.Where((CatalogCardDto c) => c.IsCustom).Select(PackOf).Distinct()
		.OrderBy((string p) => p, StringComparer.OrdinalIgnoreCase)
		.ToList();

	private IEnumerable<string> PackFilters => new string[2] { "", "\u0001official" }.Concat(CustomPacks);

	private IEnumerable<CatalogHeroDto> FilteredHeroes
	{
		get
		{
			if (!heroEditing || endeavorMode)
			{
				return from h in OfferedHeroes
					where HeroMatches(h) && (endeavorMode || !Picks.IsHidden(h.Name))
					orderby Picks.IsFavorite(h.Name) descending
					select h;
			}
			return OfferedHeroes.Where(HeroMatches);
		}
	}

	private IEnumerable<CatalogHeroDto> OfferedHeroes => catalog.Heroes.Where((CatalogHeroDto h) => GameEnvironments.Allows(AllowedProducts, h.Products) && (Custom.ShowCustom || h.Availability != HeroAvailability.Custom));

	private int PoolCount => pool.Count;

	private List<CatalogCardDto> VisibleCards => visible;

	private List<IGrouping<string, DeckEntry>> DeckGroups
	{
		get
		{
			List<DeckEntry> list = new List<DeckEntry>();
			foreach (CatalogCardDto item in HeroKitOptions.Kit(SelectedHero, draft.Slots))
			{
				list.Add(new DeckEntry(item, Math.Max(1, item.SignatureQuantity), IsSignature: true));
			}
			foreach (var (cardId, quantity) in CustomSlots)
			{
				CatalogCardDto catalogCardDto = Find(cardId);
				if (catalogCardDto != null)
				{
					list.Add(new DeckEntry(catalogCardDto, quantity, IsSignature: false));
				}
			}
			return (from g in list.OrderBy((DeckEntry e) => e.Card.Name, StringComparer.OrdinalIgnoreCase).GroupBy((DeckEntry e) =>
				{
					string result = ((!e.IsSignature) ? ((!string.IsNullOrEmpty(e.Card.Type)) ? e.Card.Type : "Other") : "Identity kit");
					return result;
				})
				orderby (!(g.Key == "Identity kit")) ? 1 : 0, TypeOrder(g.Key)
				select g).ToList();
		}
	}

	private List<(string Type, int Count)> TypeMix => (from kv in draft.Slots
		select (Card: Find(kv.Key), Copies: kv.Value) into x
		where x.Card != null
		group x by (!string.IsNullOrEmpty(x.Card.Type)) ? x.Card.Type : "Other" into g
		orderby TypeOrder(g.Key)
		select (Key: g.Key, g.Sum(((CatalogCardDto Card, int Copies) x) => x.Copies))).ToList();

	private Dictionary<string, int> CustomSlots => HeroKitOptions.CustomSlots(SelectedHero, draft.Slots);

	private int SlotCopies => CustomSlots.Values.Sum();

	private int PermanentCopies => (from c in HeroKitOptions.Kit(SelectedHero, draft.Slots)
		where c.IsPermanent
		select c).Sum((CatalogCardDto c) => Math.Max(1, c.SignatureQuantity)) + CustomSlots.Sum((KeyValuePair<string, int> kv) =>
	{
		CatalogCardDto? catalogCardDto = Find(kv.Key);
		return (catalogCardDto != null && catalogCardDto.IsPermanent) ? kv.Value : 0;
	});

	private int CountedCards => signatureCounted + CustomSlots.Sum((KeyValuePair<string, int> kv) =>
	{
		CatalogCardDto? catalogCardDto = Find(kv.Key);
		return (catalogCardDto == null || !catalogCardDto.IsPermanent) ? kv.Value : 0;
	});

	private string MeterClass
	{
		get
		{
			if (CountedCards <= (legality?.MaxDeckSize ?? 50))
			{
				if (CountedCards < minSize)
				{
					return "is-under";
				}
				return "is-ok";
			}
			return "is-over";
		}
	}

	[Inject]
	private HeroPicks Picks { get; set; }

	[Inject]
	private CustomContentFilter Custom { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private IToastService Toast { get; set; }

	[Inject]
	private IDeckBuilderApiService Builder { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
		{
			renderTreeBuilder2.AddMarkupContent(2, "Deck builder — Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner db");
		if (view == View.List)
		{
			__builder.OpenElement(8, "div");
			__builder.AddAttribute(9, "class", "page__head");
			__builder.AddMarkupContent(10, "<div class=\"page__eyebrow\">Decks</div>\n        ");
			__builder.AddMarkupContent(11, "<h1 class=\"page__title\">Your decks</h1>\n        ");
			__builder.OpenElement(12, "p");
			__builder.AddAttribute(13, "class", "page__sub");
			__builder.AddContent(14, "Built from the ");
			__builder.AddContent(15, catalogCardCount);
			__builder.AddContent(16, " cards available in Offline Edition.");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(17, "div");
			__builder.AddAttribute(18, "class", "row row--3");
			__builder.AddAttribute(19, "style", "margin-bottom: var(--s-2);");
			__builder.OpenComponent<Button>(20);
			__builder.AddComponentParameter(21, "Weight", "primary");
			__builder.AddComponentParameter(22, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StartNew)));
			__builder.AddAttribute(23, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(24, "New deck");
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(25, "\n        ");
			__builder.OpenComponent<Button>(26);
			__builder.AddComponentParameter(27, "Weight", "quiet");
			__builder.AddComponentParameter(28, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)ToggleImport)));
			__builder.AddAttribute(29, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(30, "Import a deck");
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(31, "\n        ");
			__builder.OpenElement(32, "button");
			__builder.AddAttribute(33, "class", "db__toggle " + (endeavorMode ? "is-on" : ""));
			__builder.AddAttribute(34, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ToggleEndeavor));
			__builder.AddContent(35, endeavorMode ? "Building for Endeavor" : "Build for Endeavor");
			__builder.CloseElement();
			__builder.CloseElement();
			if (importOpen)
			{
				__builder.OpenElement(36, "form");
				__builder.AddAttribute(37, "class", "db__import");
				__builder.AddAttribute(38, "onsubmit", EventCallback.Factory.Create<EventArgs>((object)this, (Func<Task>)ImportDeck));
				__builder.AddEventPreventDefaultAttribute(39, "onsubmit", value: true);
				__builder.OpenElement(40, "textarea");
				__builder.AddAttribute(41, "class", "field__input db__import-input");
				__builder.AddAttribute(42, "rows", "3");
				__builder.AddAttribute(43, "aria-label", "Deck to import");
				__builder.AddAttribute(44, "placeholder", "Paste a MarvelCDB or MC4DB deck link, a deck ID, or a card list (3x Drop Kick, one per line)");
				__builder.AddAttribute(45, "disabled", importing);
				__builder.AddAttribute(46, "value", BindConverter.FormatValue(importInput));
				__builder.AddAttribute(47, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					importInput = __value;
				}, importInput));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.AddMarkupContent(48, "\n          ");
				__builder.OpenComponent<Button>(49);
				__builder.AddComponentParameter(50, "Weight", "primary");
				__builder.AddComponentParameter(51, "Type", "submit");
				__builder.AddComponentParameter(52, "Disabled", RuntimeHelpers.TypeCheck(importing || string.IsNullOrWhiteSpace(importInput)));
				__builder.AddAttribute(53, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(54, importing ? "Importing…" : "Import");
				}));
				__builder.CloseComponent();
				__builder.AddMarkupContent(55, "\n          ");
				__builder.OpenComponent<Button>(56);
				__builder.AddComponentParameter(57, "Weight", "quiet");
				__builder.AddComponentParameter(58, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)ToggleImport)));
				__builder.AddAttribute(59, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(60, "Cancel");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				if (importError != null)
				{
					__builder.OpenElement(61, "p");
					__builder.AddAttribute(62, "class", "db__import-error t-small");
					__builder.AddContent(63, importError);
					__builder.CloseElement();
				}
			}
			__builder.OpenElement(64, "p");
			__builder.AddAttribute(65, "class", "db__mode-note t-small t-ink-3");
			if (!endeavorMode)
			{
				__builder.AddMarkupContent(66, "Building from every card available in Offline Edition. Turn this on to use only what\n          your Endeavor campaign has unlocked, so the deck passes the mission launch check.");
			}
			else if (endeavorNoCampaign)
			{
				__builder.AddMarkupContent(67, "You have no Endeavor campaign yet, so nothing is unlocked.\n          ");
				__builder.AddMarkupContent(68, "<a href=\"/endeavor\">Start one</a>, or turn this off to build from every card.");
			}
			else
			{
				__builder.AddContent(69, "Using your Endeavor campaign: ");
				__builder.OpenElement(70, "b");
				__builder.AddContent(71, catalogCardCount);
				__builder.AddContent(72, " cards");
				__builder.CloseElement();
				__builder.AddMarkupContent(73, " and\n          ");
				__builder.OpenElement(74, "b");
				__builder.AddContent(75, catalog.Heroes.Count);
				__builder.AddContent(76, " ");
				__builder.AddContent(77, (catalog.Heroes.Count == 1) ? "hero" : "heroes");
				__builder.CloseElement();
				__builder.AddMarkupContent(78, " unlocked.\n          Heroes you have not recruited are not offered, and your deck list below shows only\n          the decks a mission would accept.");
			}
			__builder.CloseElement();
			if (loadingDecks)
			{
				__builder.AddMarkupContent(79, "<p class=\"t-small t-ink-3\">Loading…</p>");
			}
			else if (VisibleDecks.Count == 0 && savedDecks.Count > 0)
			{
				__builder.OpenElement(80, "div");
				__builder.AddAttribute(81, "class", "db__empty");
				__builder.OpenElement(82, "p");
				__builder.AddContent(83, "None of your ");
				__builder.AddContent(84, savedDecks.Count);
				__builder.AddContent(85, " decks are in your Endeavor library yet.");
				__builder.CloseElement();
				__builder.AddMarkupContent(86, "\n          ");
				__builder.AddMarkupContent(87, "<p class=\"t-small t-ink-3\">They need a recruited hero and unlocked cards. Turn\n          Endeavor off above to see them all.</p>");
				__builder.CloseElement();
			}
			else if (savedDecks.Count == 0)
			{
				__builder.AddMarkupContent(88, "<div class=\"db__empty\"><p>No decks yet.</p>\n          <p class=\"t-small t-ink-3\">Pick a hero and an aspect, and the card pool opens up.</p></div>");
			}
			else
			{
				if (HiddenDeckCount > 0)
				{
					__builder.OpenElement(89, "p");
					__builder.AddAttribute(90, "class", "t-small t-ink-3");
					__builder.AddContent(91, "Showing the ");
					__builder.AddContent(92, VisibleDecks.Count);
					__builder.AddMarkupContent(93, " your Endeavor campaign can\n          field. ");
					__builder.AddContent(94, HiddenDeckCount);
					__builder.AddContent(95, " ");
					__builder.AddContent(96, (HiddenDeckCount == 1) ? "deck is" : "decks are");
					__builder.AddMarkupContent(97, " hidden -\n          turn Endeavor off above to see ");
					__builder.AddContent(98, (HiddenDeckCount == 1) ? "it" : "them");
					__builder.AddContent(99, ".");
					__builder.CloseElement();
				}
				if (VisibleDecks.Count > 3)
				{
					__builder.OpenElement(100, "div");
					__builder.AddAttribute(101, "class", "db__decktools");
					if (VisibleDecks.Count > 3)
					{
						__builder.OpenElement(102, "div");
						__builder.AddAttribute(103, "class", "db__chips");
						__builder.AddAttribute(104, "role", "group");
						__builder.AddAttribute(105, "aria-label", "Sort decks");
						(DeckSort, string)[] deckSorts = DeckSorts;
						for (int num = 0; num < deckSorts.Length; num++)
						{
							(DeckSort Key, string Label) sort = deckSorts[num];
							__builder.OpenElement(106, "button");
							__builder.AddAttribute(107, "class", "db__filter " + ((deckSort == sort.Key) ? "is-on" : ""));
							__builder.AddAttribute(108, "aria-pressed", deckSort == sort.Key);
							__builder.AddAttribute(109, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PickDeckSort(sort.Key)));
							__builder.SetKey(sort.Key);
							__builder.AddContent(110, sort.Label);
							__builder.CloseElement();
						}
						__builder.CloseElement();
						if (DeckAspectOptions.Count > 1)
						{
							__builder.OpenElement(111, "div");
							__builder.AddAttribute(112, "class", "db__chips");
							__builder.AddAttribute(113, "role", "group");
							__builder.AddAttribute(114, "aria-label", "Filter decks by aspect");
							__builder.OpenElement(115, "button");
							__builder.AddAttribute(116, "class", "db__filter " + ((deckAspect == null) ? "is-on" : ""));
							__builder.AddAttribute(117, "aria-pressed", deckAspect == null);
							__builder.AddAttribute(118, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								deckAspect = null;
							}));
							__builder.AddContent(119, "All aspects");
							__builder.CloseElement();
							foreach (string aspect in DeckAspectOptions)
							{
								__builder.OpenElement(120, "button");
								__builder.AddAttribute(121, "class", "db__filter " + ((deckAspect == aspect) ? "is-on" : ""));
								__builder.AddAttribute(122, "aria-pressed", deckAspect == aspect);
								__builder.AddAttribute(123, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									deckAspect = aspect;
								}));
								__builder.SetKey(aspect);
								__builder.OpenElement(124, "i");
								__builder.AddAttribute(125, "class", "db__dot " + AspectClass(aspect));
								__builder.CloseElement();
								__builder.AddContent(126, aspect);
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
					}
					__builder.CloseElement();
				}
				__builder.OpenElement(127, "div");
				__builder.AddAttribute(128, "class", "db__decks");
				foreach (SavedDraftDto deck in ArrangedDecks)
				{
					__builder.OpenElement(129, "div");
					__builder.AddAttribute(130, "class", "db__deckslot");
					__builder.SetKey(deck.Id);
					__builder.OpenElement(131, "button");
					__builder.AddAttribute(132, "class", "db__deckcard");
					__builder.AddAttribute(133, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OpenSaved(deck)));
					if (!string.IsNullOrEmpty(deck.HeroImageUrl))
					{
						__builder.OpenElement(134, "img");
						__builder.AddAttribute(135, "class", "db__deckcard-art");
						__builder.AddAttribute(136, "src", deck.HeroImageUrl);
						__builder.AddAttribute(137, "alt");
						__builder.AddAttribute(138, "loading", "lazy");
						__builder.CloseElement();
					}
					__builder.OpenElement(139, "span");
					__builder.AddAttribute(140, "class", "db__deckcard-body");
					__builder.OpenElement(141, "span");
					__builder.AddAttribute(142, "class", "db__deckcard-name");
					__builder.AddContent(143, deck.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(144, "\n                  ");
					__builder.OpenElement(145, "span");
					__builder.AddAttribute(146, "class", "db__deckcard-meta");
					__builder.AddContent(147, deck.HeroName);
					__builder.AddMarkupContent(148, "\n                    ");
					__builder.OpenElement(149, "i");
					__builder.AddAttribute(150, "class", "db__dot " + AspectClass(deck.Aspect));
					__builder.CloseElement();
					__builder.AddContent(151, deck.Aspect);
					__builder.CloseElement();
					__builder.AddMarkupContent(152, "\n                  ");
					__builder.OpenElement(153, "span");
					__builder.AddAttribute(154, "class", "db__deckcard-count " + (deck.IsLegal ? "is-ok" : "is-warn"));
					__builder.AddContent(155, deck.CountedCards);
					__builder.AddContent(156, " cards");
					__builder.AddContent(157, deck.IsLegal ? "" : ", incomplete");
					int num2 = deck.DraftSlots.Values.Sum();
					__builder.AddContent(158, (num2 > 0) ? $" · {num2} draft {((num2 == 1) ? "card" : "cards")}" : "");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(159, "\n              ");
					__builder.OpenElement(160, "div");
					__builder.AddAttribute(161, "class", "db__deckacts");
					__builder.OpenElement(162, "button");
					__builder.AddAttribute(163, "class", "db__deckact");
					__builder.AddAttribute(164, "title", "Open the page for " + deck.Name + ": share it, list it, see its record");
					__builder.AddAttribute(165, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						OpenPage(deck);
					}));
					__builder.AddMarkupContent(166, "\n                  Deck page\n                ");
					__builder.CloseElement();
					if (deck.IsPublic)
					{
						__builder.OpenElement(167, "button");
						__builder.AddAttribute(168, "class", "db__deckact is-on");
						__builder.AddAttribute(169, "title", "Copy the link to " + deck.Name);
						__builder.AddAttribute(170, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => CopyShareLink(deck)));
						__builder.AddContent(171, "Copy link");
						__builder.CloseElement();
					}
					__builder.OpenElement(172, "button");
					__builder.AddAttribute(173, "class", "db__deckact");
					__builder.AddAttribute(174, "title", "Make a copy of " + deck.Name);
					__builder.AddAttribute(175, "disabled", copyingId.HasValue);
					__builder.AddAttribute(176, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => CopyDeck(deck)));
					__builder.AddContent(177, (copyingId == deck.Id) ? "Duplicating…" : "Duplicate");
					__builder.CloseElement();
					__builder.AddMarkupContent(178, "\n                <span class=\"db__deckspacer\"></span>\n                ");
					__builder.OpenElement(179, "button");
					__builder.AddAttribute(180, "class", "db__deckact db__deckact--del " + ((deleteArmed == deck.Id) ? "is-armed" : ""));
					__builder.AddAttribute(181, "title", (deleteArmed == deck.Id) ? ("Delete " + deck.Name + "? Press again") : ("Delete " + deck.Name));
					__builder.AddAttribute(182, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DeleteDeck(deck)));
					__builder.AddContent(183, (deleteArmed == deck.Id) ? "Delete?" : "Delete");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
		}
		else if (view == View.PickHero)
		{
			__builder.OpenElement(184, "div");
			__builder.AddAttribute(185, "class", "page__head");
			__builder.AddMarkupContent(186, "<div class=\"page__eyebrow\">New deck</div>\n        ");
			__builder.AddMarkupContent(187, "<h1 class=\"page__title\">Choose a hero</h1>\n        ");
			__builder.AddMarkupContent(188, "<p class=\"page__sub\">Their identity kit comes with them — you build the other 25.</p>");
			if (endeavorMode && !endeavorNoCampaign)
			{
				__builder.OpenElement(189, "p");
				__builder.AddAttribute(190, "class", "page__sub t-ink-3");
				__builder.AddContent(191, "Only the ");
				__builder.AddContent(192, catalog.Heroes.Count);
				__builder.AddMarkupContent(193, "\n          ");
				__builder.AddContent(194, (catalog.Heroes.Count == 1) ? "hero" : "heroes");
				__builder.AddMarkupContent(195, " your Endeavor campaign has recruited.\n          Turn Endeavor off to build with any hero.");
				__builder.CloseElement();
			}
			if (environment != GameEnvironment.Legacy)
			{
				__builder.OpenElement(196, "p");
				__builder.AddAttribute(197, "class", "page__sub t-ink-3");
				__builder.AddContent(198, "Heroes from the ");
				__builder.AddContent(199, GameEnvironments.Label(environment));
				__builder.AddMarkupContent(200, " Environment.\n          Choose Legacy to see every hero.");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.OpenElement(201, "div");
			__builder.AddAttribute(202, "class", "row row--3");
			__builder.AddAttribute(203, "style", "margin-bottom: var(--s-2);");
			__builder.AddContent(204, EnvironmentPicker);
			__builder.CloseElement();
			__builder.AddContent(205, EnvironmentRules);
			__builder.OpenElement(206, "input");
			__builder.AddAttribute(207, "class", "field__input db__search");
			__builder.AddAttribute(208, "placeholder", "Search heroes");
			__builder.AddAttribute(209, "value", BindConverter.FormatValue(heroSearch));
			__builder.AddAttribute(210, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				heroSearch = __value;
			}, heroSearch));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.OpenElement(211, "div");
			__builder.AddAttribute(212, "class", "row row--3 db__herotools");
			if (!endeavorMode)
			{
				__builder.OpenComponent<HeroPickBar>(213);
				__builder.AddComponentParameter(214, "ChipClass", "db__toggle");
				__builder.AddComponentParameter(215, "HiddenCount", RuntimeHelpers.TypeCheck(Picks.CountHidden(OfferedHeroes.Select((CatalogHeroDto h) => h.Name))));
				__builder.AddComponentParameter(216, "OnChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StateHasChanged)));
				__builder.AddComponentParameter(217, "FavoritesOnly", RuntimeHelpers.TypeCheck(heroFavoritesOnly));
				__builder.AddComponentParameter(218, "FavoritesOnlyChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, RuntimeHelpers.CreateInferredEventCallback(this, (bool __value) =>
				{
					heroFavoritesOnly = __value;
				}, heroFavoritesOnly))));
				__builder.AddComponentParameter(219, "Editing", RuntimeHelpers.TypeCheck(heroEditing));
				__builder.AddComponentParameter(220, "EditingChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, RuntimeHelpers.CreateInferredEventCallback(this, (bool __value) =>
				{
					heroEditing = __value;
				}, heroEditing))));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			if (!FilteredHeroes.Any())
			{
				__builder.OpenElement(221, "p");
				__builder.AddAttribute(222, "class", "t-small t-ink-3");
				RenderTreeBuilder renderTreeBuilder = __builder;
				string textContent;
				if (heroFavoritesOnly && !OfferedHeroes.Any((CatalogHeroDto h) => Picks.IsFavorite(h.Name)))
				{
					textContent = "No favorites yet. Press Edit list to pick some.";
				}
				else
				{
					textContent = (OfferedHeroes.Any(HeroMatches) ? "Only heroes you hid match that. Edit list shows them." : "No hero matches that.");
				}
				renderTreeBuilder.AddContent(223, textContent);
				__builder.CloseElement();
			}
			__builder.OpenElement(224, "div");
			__builder.AddAttribute(225, "class", "db__heroes");
			foreach (CatalogHeroDto item in FilteredHeroes.Where((CatalogHeroDto h) => h.Availability != HeroAvailability.Custom))
			{
				__builder.AddContent(226, HeroTile(item));
			}
			__builder.CloseElement();
			if (FilteredHeroes.Any((CatalogHeroDto h) => h.Availability == HeroAvailability.Custom))
			{
				__builder.AddMarkupContent(227, "<h3 class=\"t-label db__heroes-head\">Custom heroes <span class=\"t-ink-3\">fan-made</span></h3>\n        ");
				__builder.OpenElement(228, "div");
				__builder.AddAttribute(229, "class", "db__heroes");
				foreach (CatalogHeroDto item2 in FilteredHeroes.Where((CatalogHeroDto h) => h.Availability == HeroAvailability.Custom))
				{
					__builder.AddContent(230, HeroTile(item2));
				}
				__builder.CloseElement();
			}
			if (catalog.Heroes.Any((CatalogHeroDto h) => h.Availability == HeroAvailability.Custom))
			{
				__builder.OpenComponent<CustomContentToggle>(231);
				__builder.AddComponentParameter(232, "Class", "db__custom-foot");
				__builder.AddComponentParameter(233, "OnChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StateHasChanged)));
				__builder.CloseComponent();
			}
			__builder.OpenComponent<Button>(234);
			__builder.AddComponentParameter(235, "Weight", "quiet");
			__builder.AddComponentParameter(236, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)BackToList)));
			__builder.AddAttribute(237, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(238, "Cancel");
			}));
			__builder.CloseComponent();
		}
		else
		{
			__builder.OpenElement(239, "input");
			__builder.AddAttribute(240, "class", "field__input db__deckname");
			__builder.AddAttribute(241, "placeholder", "Deck name");
			__builder.AddAttribute(242, "aria-label", "Deck name");
			__builder.AddAttribute(243, "value", BindConverter.FormatValue(draft.Name));
			__builder.AddAttribute(244, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				draft.Name = __value;
			}, draft.Name));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.OpenElement(245, "div");
			__builder.AddAttribute(246, "class", "db__bar");
			__builder.OpenElement(247, "button");
			__builder.AddAttribute(248, "class", "db__chip");
			__builder.AddAttribute(249, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ChangeHero));
			if (!string.IsNullOrEmpty(SelectedHero?.ImageUrl))
			{
				__builder.OpenElement(250, "img");
				__builder.AddAttribute(251, "src", SelectedHero.ImageUrl);
				__builder.AddAttribute(252, "alt");
				__builder.CloseElement();
			}
			__builder.OpenElement(253, "span");
			__builder.AddContent(254, draft.HeroName);
			__builder.CloseElement();
			__builder.CloseElement();
			if (HeroFaces.Count > 0)
			{
				__builder.OpenElement(255, "button");
				__builder.AddAttribute(256, "class", "db__chip db__chip--view");
				__builder.AddAttribute(257, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)OpenHeroCard));
				__builder.AddAttribute(258, "title", "Look at " + draft.HeroName + "'s card" + ((HeroFaces.Count > 1) ? ", both sides" : ""));
				__builder.AddMarkupContent(259, "\n            View card\n          ");
				__builder.CloseElement();
			}
			__builder.OpenElement(260, "div");
			__builder.AddAttribute(261, "class", "db__aspects");
			HeroDeckRule? heroRule = HeroRule;
			if (heroRule != null && heroRule.AllAspects)
			{
				string[] standard = DeckRuleAspects.Standard;
				foreach (string text in standard)
				{
					__builder.OpenElement(262, "span");
					__builder.AddAttribute(263, "class", "db__aspect " + AspectClass(text) + " is-on is-fixed");
					__builder.SetKey(text);
					__builder.AddContent(264, text);
					__builder.CloseElement();
				}
			}
			else
			{
				foreach (string aspect2 in PickableAspects)
				{
					__builder.OpenElement(265, "button");
					__builder.AddAttribute(266, "class", "db__aspect " + AspectClass(aspect2) + " " + (IsChosenAspect(aspect2) ? "is-on" : ""));
					__builder.AddAttribute(267, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleAspect(aspect2)));
					__builder.SetKey(aspect2);
					__builder.AddContent(268, aspect2);
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(269, "\n\n        <span class=\"row__spacer\"></span>\n\n        ");
			__builder.OpenElement(270, "button");
			__builder.AddAttribute(271, "class", "db__toggle " + (endeavorMode ? "is-on" : ""));
			__builder.AddAttribute(272, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ToggleEndeavor));
			__builder.AddAttribute(273, "title", endeavorMode ? "Building from your Endeavor campaign's unlocked cards and heroes" : "Limit the pool to what your Endeavor campaign has unlocked");
			__builder.AddContent(274, endeavorMode ? "Building for Endeavor" : "Build for Endeavor");
			__builder.CloseElement();
			__builder.AddMarkupContent(275, "\n\n        ");
			__builder.AddContent(276, EnvironmentPicker);
			__builder.AddMarkupContent(277, "\n\n        ");
			__builder.OpenElement(278, "span");
			__builder.AddAttribute(279, "class", "db__headcount " + MeterClass);
			__builder.AddAttribute(280, "title", "Cards counting toward deck size");
			__builder.OpenElement(281, "strong");
			__builder.AddContent(282, CountedCards);
			__builder.CloseElement();
			__builder.AddContent(283, " / ");
			__builder.AddContent(284, minSize);
			__builder.CloseElement();
			__builder.AddMarkupContent(285, "\n        ");
			__builder.OpenComponent<Button>(286);
			__builder.AddComponentParameter(287, "Weight", "quiet");
			__builder.AddComponentParameter(288, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)BackToList)));
			__builder.AddAttribute(289, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(290, "Close");
			}));
			__builder.CloseComponent();
			if (SafeReturnUrl == null)
			{
				__builder.OpenComponent<Button>(291);
				__builder.AddComponentParameter(292, "Weight", "quiet");
				__builder.AddComponentParameter(293, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)SaveAndOpenPage)));
				__builder.AddComponentParameter(294, "Disabled", RuntimeHelpers.TypeCheck(saving));
				__builder.AddAttribute(295, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(296, "Save and open deck page");
				}));
				__builder.CloseComponent();
			}
			__builder.OpenComponent<Button>(297);
			__builder.AddComponentParameter(298, "Weight", "primary");
			__builder.AddComponentParameter(299, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Save)));
			__builder.AddComponentParameter(300, "Disabled", RuntimeHelpers.TypeCheck(saving));
			__builder.AddAttribute(301, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
			{
				RenderTreeBuilder renderTreeBuilder2 = renderTreeBuilder3;
				string textContent3 = (saving ? "Saving…" : ((SafeReturnUrl == null) ? "Save" : "Save & go back"));
				renderTreeBuilder2.AddContent(302, textContent3);
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
			List<ImportSkippedCardDto> list = importSkipped;
			if (list != null && list.Count > 0)
			{
				__builder.OpenElement(303, "div");
				__builder.AddAttribute(304, "class", "db__import-note");
				__builder.OpenElement(305, "div");
				__builder.AddAttribute(306, "class", "db__import-note-head");
				__builder.OpenElement(307, "span");
				__builder.AddContent(308, list.Sum((ImportSkippedCardDto c) => c.Copies));
				__builder.AddContent(309, " ");
				__builder.AddContent(310, (list.Sum((ImportSkippedCardDto c) => c.Copies) == 1) ? "card" : "cards");
				__builder.AddContent(311, " from ");
				__builder.AddContent(312, importSource);
				__builder.AddContent(313, " didn't come across:");
				__builder.CloseElement();
				__builder.AddMarkupContent(314, "\n            ");
				__builder.OpenElement(315, "button");
				__builder.AddAttribute(316, "class", "db__deckact");
				__builder.AddAttribute(317, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					importSkipped = null;
				}));
				__builder.AddContent(318, "Dismiss");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(319, "\n          ");
				__builder.OpenElement(320, "ul");
				__builder.AddAttribute(321, "class", "db__import-list");
				foreach (ImportSkippedCardDto item3 in list)
				{
					__builder.OpenElement(322, "li");
					__builder.SetKey(item3.Code);
					if (string.IsNullOrEmpty(item3.Url))
					{
						__builder.OpenElement(323, "span");
						__builder.AddContent(324, string.IsNullOrEmpty(item3.Name) ? ("Card " + item3.Code) : item3.Name);
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(325, "a");
						__builder.AddAttribute(326, "href", item3.Url);
						__builder.AddAttribute(327, "target", "_blank");
						__builder.AddAttribute(328, "rel", "noopener");
						__builder.AddContent(329, string.IsNullOrEmpty(item3.Name) ? ("Card " + item3.Code) : item3.Name);
						__builder.CloseElement();
					}
					__builder.AddMarkupContent(330, "                ×");
					__builder.AddContent(331, item3.Copies);
					__builder.AddContent(332, " ");
					__builder.OpenElement(333, "span");
					__builder.AddAttribute(334, "class", "t-ink-3");
					__builder.AddMarkupContent(335, "— ");
					__builder.AddContent(336, item3.Reason);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (endeavorMode && !endeavorNoCampaign && SelectedHero == null && !string.IsNullOrEmpty(draft.HeroName))
			{
				__builder.OpenElement(337, "div");
				__builder.AddAttribute(338, "class", "db__problems");
				__builder.OpenElement(339, "div");
				__builder.AddAttribute(340, "class", "db__problem");
				__builder.AddContent(341, draft.HeroName);
				__builder.AddMarkupContent(342, " isn't recruited in your Endeavor campaign, so this deck can't be\n            played on a mission. Recruit them on the Endeavor page, or turn Endeavor off to\n            keep building.\n          ");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			HeroDeckRule heroRule2 = HeroRule;
			if (heroRule2 != null)
			{
				__builder.OpenElement(343, "div");
				__builder.AddAttribute(344, "class", "db__rule");
				__builder.OpenElement(345, "span");
				__builder.AddAttribute(346, "class", "db__rulename t-label");
				__builder.AddContent(347, heroRule2.AbilityName);
				__builder.CloseElement();
				__builder.AddMarkupContent(348, "\n          ");
				__builder.OpenElement(349, "span");
				__builder.AddAttribute(350, "class", "db__ruletext");
				__builder.AddContent(351, heroRule2.Text);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.AddContent(352, EnvironmentRules);
			if (campaignSeatError != null)
			{
				__builder.OpenElement(353, "div");
				__builder.AddAttribute(354, "class", "db__campaign");
				__builder.OpenElement(355, "span");
				__builder.AddAttribute(356, "class", "db__campaign-note");
				__builder.AddContent(357, campaignSeatError);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				CampaignSeatDto campaignSeatDto = campaignSeat;
				if (campaignSeatDto != null)
				{
					__builder.OpenElement(358, "section");
					__builder.AddAttribute(359, "class", "db__campaign");
					__builder.AddAttribute(360, "aria-label", "Campaign deck changes");
					__builder.OpenElement(361, "div");
					__builder.AddAttribute(362, "class", "db__campaign-head");
					__builder.AddMarkupContent(363, "<span class=\"t-label\">Campaign deck</span>\n            ");
					__builder.OpenElement(364, "span");
					__builder.AddAttribute(365, "class", "db__campaign-who");
					__builder.AddContent(366, campaignTitle);
					__builder.AddMarkupContent(367, " · Player ");
					__builder.AddContent(368, campaignSeatDto.SeatNumber);
					__builder.AddContent(369, string.IsNullOrEmpty(campaignSeatDto.HeroName) ? "" : (" (" + campaignSeatDto.HeroName + ")"));
					__builder.CloseElement();
					__builder.CloseElement();
					if (campaignSeatDto.Overlay.Added.Count > 0)
					{
						__builder.OpenElement(370, "div");
						__builder.AddAttribute(371, "class", "db__campaign-part");
						__builder.AddMarkupContent(372, "<span class=\"db__campaign-label\">In your deck for this campaign, not counted toward deck size</span>\n              ");
						__builder.OpenElement(373, "ul");
						__builder.AddAttribute(374, "class", "db__campaign-cards");
						foreach (IGrouping<string, CampaignCardRefDto> item4 in from a in campaignSeatDto.Overlay.Added
							group a by a.Name)
						{
							__builder.OpenElement(375, "li");
							__builder.SetKey(item4.Key);
							__builder.AddContent(376, item4.Key);
							__builder.AddContent(377, (item4.Count() > 1) ? $" ×{item4.Count()}" : "");
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
					if (campaignSeatDto.Overlay.Banned.Count > 0)
					{
						__builder.OpenElement(378, "div");
						__builder.AddAttribute(379, "class", "db__campaign-part");
						__builder.AddMarkupContent(380, "<span class=\"db__campaign-label\">Removed for the rest of this campaign, so not in the card pool</span>\n              ");
						__builder.OpenElement(381, "ul");
						__builder.AddAttribute(382, "class", "db__campaign-cards is-banned");
						foreach (string item5 in campaignSeatDto.Overlay.Banned.Distinct(StringComparer.OrdinalIgnoreCase))
						{
							__builder.OpenElement(383, "li");
							__builder.SetKey(item5);
							__builder.AddContent(384, BannedLabel(item5));
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
					if (campaignSeatDto.Overlay.DeckLocked)
					{
						__builder.OpenElement(385, "p");
						__builder.AddAttribute(386, "class", "db__campaign-note");
						__builder.AddMarkupContent(387, "Expert campaign: this seat's aspect and basic cards are locked to the\n            ");
						__builder.AddContent(388, campaignSeatDto.Overlay.LockedCards.Count);
						__builder.AddContent(389, " it first launched with. The deck has to match them to launch.");
						__builder.CloseElement();
					}
					if (campaignSeatDto.Overlay.Added.Count == 0 && campaignSeatDto.Overlay.Banned.Count == 0 && !campaignSeatDto.Overlay.DeckLocked)
					{
						__builder.AddMarkupContent(390, "<p class=\"db__campaign-note\">The campaign hasn't changed this deck yet.</p>");
					}
					__builder.CloseElement();
				}
			}
			Guid? guid = editingId;
			if (!guid.HasValue && !endeavorMode && draft.Slots.Count == 0 && heroPrecons.Count > 0)
			{
				__builder.OpenElement(391, "div");
				__builder.AddAttribute(392, "class", "db__precon");
				__builder.OpenElement(393, "span");
				__builder.AddContent(394, "Start from ");
				__builder.AddContent(395, draft.HeroName);
				__builder.AddContent(396, "'s precon and change it from there.");
				__builder.CloseElement();
				foreach (BuilderPreconDto precon in heroPrecons)
				{
					__builder.OpenComponent<Button>(397);
					__builder.AddComponentParameter(398, "Weight", "quiet");
					__builder.AddComponentParameter(399, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => StartFromPrecon(precon))));
					__builder.AddAttribute(400, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(401, PreconLabel(precon));
					}));
					__builder.CloseComponent();
				}
				__builder.CloseElement();
			}
			if (AspectsChosen < AspectsWanted)
			{
				__builder.OpenElement(402, "div");
				__builder.AddAttribute(403, "class", "db__empty");
				__builder.OpenElement(404, "p");
				__builder.AddContent(405, (AspectsWanted == 1) ? "Choose an aspect to open the card pool." : $"Choose {AspectsWanted} aspects to open the card pool. {AspectsChosen} so far.");
				__builder.CloseElement();
				__builder.AddMarkupContent(406, "\n          ");
				__builder.OpenElement(407, "p");
				__builder.AddAttribute(408, "class", "t-small t-ink-3");
				__builder.AddMarkupContent(409, "\n            You customize with those cards plus basic cards");
				OffAspectAllowance offAspectAllowance = HeroRule?.OffAspect;
				__builder.AddContent(410, (offAspectAllowance != null) ? (", and " + offAspectAllowance.Description + " from any aspect.") : ".");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(411, "div");
				__builder.AddAttribute(412, "class", "db__body");
				__builder.OpenElement(413, "div");
				__builder.AddAttribute(414, "class", "db__browser");
				__builder.OpenElement(415, "div");
				__builder.AddAttribute(416, "class", "db__filters");
				__builder.OpenElement(417, "input");
				__builder.AddAttribute(418, "class", "field__input");
				__builder.AddAttribute(419, "placeholder", "Search " + PoolCount + " cards by name, trait or text");
				__builder.AddAttribute(420, "value", search);
				__builder.AddAttribute(421, "oninput", EventCallback.Factory.Create((object)this, (Action<ChangeEventArgs>)OnSearch));
				__builder.CloseElement();
				__builder.AddMarkupContent(422, "\n              ");
				__builder.OpenElement(423, "div");
				__builder.AddAttribute(424, "class", "db__chips");
				__builder.AddAttribute(425, "role", "group");
				__builder.AddAttribute(426, "aria-label", "Add cards to");
				__builder.OpenElement(427, "button");
				__builder.AddAttribute(428, "class", "db__filter db__target " + (addToDraft ? "" : "is-on"));
				__builder.AddAttribute(429, "aria-pressed", !addToDraft);
				__builder.AddAttribute(430, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					addToDraft = false;
				}));
				__builder.AddContent(431, "Add to deck");
				__builder.CloseElement();
				__builder.AddMarkupContent(432, "\n                ");
				__builder.OpenElement(433, "button");
				__builder.AddAttribute(434, "class", "db__filter db__target " + (addToDraft ? "is-on" : ""));
				__builder.AddAttribute(435, "aria-pressed", addToDraft);
				__builder.AddAttribute(436, "title", "Cards kept with this deck but not in it. Swap them in when you set up a game.");
				__builder.AddAttribute(437, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					addToDraft = true;
				}));
				__builder.AddContent(438, "Add to draft cards (");
				__builder.AddContent(439, DraftCopies);
				__builder.AddContent(440, "/");
				__builder.AddContent(441, 15);
				__builder.AddContent(442, ")");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(443, "\n              ");
				__builder.OpenElement(444, "div");
				__builder.AddAttribute(445, "class", "db__chips");
				string[] standard = AspectFilters;
				foreach (string source in standard)
				{
					__builder.OpenElement(446, "button");
					__builder.AddAttribute(447, "class", "db__filter " + ((aspectFilter == source) ? "is-on" : ""));
					__builder.AddAttribute(448, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						SetAspectFilter(source);
					}));
					__builder.SetKey(source);
					__builder.AddContent(449, source);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(450, "\n              ");
				__builder.OpenElement(451, "div");
				__builder.AddAttribute(452, "class", "db__chips");
				standard = TypeFilters;
				foreach (string type in standard)
				{
					__builder.OpenElement(453, "button");
					__builder.AddAttribute(454, "class", "db__filter " + ((typeFilter == type) ? "is-on" : ""));
					__builder.AddAttribute(455, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						SetType(type);
					}));
					__builder.SetKey(type);
					__builder.AddContent(456, TypeLabel(type));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(457, "\n              ");
				__builder.OpenElement(458, "div");
				__builder.AddAttribute(459, "class", "db__chips");
				int[] costFilters = CostFilters;
				for (int num = 0; num < costFilters.Length; num++)
				{
					int cost = costFilters[num];
					__builder.OpenElement(460, "button");
					__builder.AddAttribute(461, "class", "db__filter db__filter--cost " + ((costFilter == cost) ? "is-on" : ""));
					__builder.AddAttribute(462, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						SetCost(cost);
					}));
					__builder.SetKey(cost);
					__builder.AddContent(463, (cost < 0) ? "Any cost" : cost.ToString());
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (CustomCardsOffered > 0)
				{
					__builder.OpenElement(464, "div");
					__builder.AddAttribute(465, "class", "db__chips");
					__builder.OpenElement(466, "button");
					__builder.AddAttribute(467, "class", "db__filter " + (showCustomCards ? "is-on" : ""));
					__builder.AddAttribute(468, "aria-pressed", showCustomCards);
					__builder.AddAttribute(469, "title", "Fan-made aspect and basic cards. They aren't official cards, so they're left out until you turn them on.");
					__builder.AddAttribute(470, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ToggleCustomCards));
					__builder.AddContent(471, showCustomCards ? "Custom cards shown" : "Show custom cards");
					__builder.AddContent(472, " (");
					__builder.AddContent(473, CustomCardsOffered);
					__builder.AddContent(474, ")");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (CustomPacks.Count > 0)
				{
					__builder.OpenElement(475, "div");
					__builder.AddAttribute(476, "class", "db__chips");
					__builder.AddAttribute(477, "role", "group");
					__builder.AddAttribute(478, "aria-label", "Pack");
					foreach (string pack in PackFilters)
					{
						__builder.OpenElement(479, "button");
						__builder.AddAttribute(480, "class", "db__filter " + ((packFilter == pack) ? "is-on" : ""));
						__builder.AddAttribute(481, "aria-pressed", packFilter == pack);
						__builder.AddAttribute(482, "title", (PackLabel(pack) == pack) ? null : pack);
						__builder.AddAttribute(483, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SetPack(pack);
						}));
						__builder.SetKey(pack);
						__builder.AddContent(484, PackLabel(pack));
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (VisibleCards.Count == 0)
				{
					__builder.AddMarkupContent(485, "<p class=\"t-small t-ink-3\" style=\"padding: var(--s-4);\">No cards match.</p>");
				}
				else
				{
					__builder.OpenElement(486, "div");
					__builder.AddAttribute(487, "class", "db__list");
					TypeInference.CreateVirtualize_0(__builder, 488, 489, VisibleCards, 490, 38f, 491, 8, 492, (CatalogCardDto catalogCardDto3) => (RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.OpenElement(493, "div");
						renderTreeBuilder2.AddAttribute(494, "class", "db__row " + ((BrowserCopies(catalogCardDto3) > 0) ? "is-in" : ""));
						renderTreeBuilder2.AddAttribute(495, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => TapAddHere(catalogCardDto3)));
						renderTreeBuilder2.AddAttribute(496, "onmouseover", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							hover = catalogCardDto3;
						}));
						renderTreeBuilder2.AddAttribute(497, "onmouseout", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							hover = null;
						}));
						renderTreeBuilder2.AddAttribute(498, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => Press(catalogCardDto3, e)));
						renderTreeBuilder2.AddAttribute(499, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
						{
							_peek.EndPress();
						}));
						renderTreeBuilder2.AddAttribute(500, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
						{
							_peek.EndPress();
						}));
						renderTreeBuilder2.AddEventPreventDefaultAttribute(501, "oncontextmenu", value: true);
						renderTreeBuilder2.OpenElement(502, "span");
						renderTreeBuilder2.AddAttribute(503, "class", "db__cost");
						renderTreeBuilder2.AddContent(504, catalogCardDto3.Cost);
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.AddMarkupContent(505, "\n                    ");
						renderTreeBuilder2.OpenElement(506, "span");
						renderTreeBuilder2.AddAttribute(507, "class", "db__name");
						renderTreeBuilder2.AddContent(508, catalogCardDto3.Name);
						if (catalogCardDto3.IsUnique)
						{
							renderTreeBuilder2.AddMarkupContent(509, "<i class=\"db__uniq\" title=\"Unique\">&#9670;</i>");
						}
						else if (catalogCardDto3.MaxPerDeck < 3)
						{
							renderTreeBuilder2.OpenElement(510, "i");
							renderTreeBuilder2.AddAttribute(511, "class", "db__max");
							renderTreeBuilder2.AddAttribute(512, "title", $"Max {catalogCardDto3.MaxPerDeck} per deck");
							renderTreeBuilder2.AddContent(513, "max ");
							renderTreeBuilder2.AddContent(514, catalogCardDto3.MaxPerDeck);
							renderTreeBuilder2.CloseElement();
						}
						if (catalogCardDto3.IsCustom)
						{
							renderTreeBuilder2.OpenElement(515, "i");
							renderTreeBuilder2.AddAttribute(516, "class", "db__max db__custom");
							renderTreeBuilder2.AddAttribute(517, "title", CustomTitle(catalogCardDto3));
							renderTreeBuilder2.AddContent(518, "custom");
							renderTreeBuilder2.CloseElement();
						}
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.AddMarkupContent(519, "\n                    ");
						renderTreeBuilder2.OpenElement(520, "span");
						renderTreeBuilder2.AddAttribute(521, "class", "db__pips");
						foreach (string resource in catalogCardDto3.Resources)
						{
							renderTreeBuilder2.OpenElement(522, "i");
							renderTreeBuilder2.AddAttribute(523, "class", "db__pip glyph " + ResClass(resource));
							renderTreeBuilder2.AddAttribute(524, "title", resource);
							renderTreeBuilder2.AddAttribute(525, "aria-hidden", "true");
							renderTreeBuilder2.CloseElement();
						}
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.AddMarkupContent(526, "\n                    ");
						renderTreeBuilder2.OpenElement(527, "span");
						renderTreeBuilder2.AddAttribute(528, "class", "db__type");
						renderTreeBuilder2.AddContent(529, catalogCardDto3.Type);
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.AddMarkupContent(530, "\n                    ");
						renderTreeBuilder2.OpenElement(531, "span");
						renderTreeBuilder2.AddAttribute(532, "class", "db__qty");
						renderTreeBuilder2.OpenElement(533, "button");
						renderTreeBuilder2.AddAttribute(534, "class", "db__step");
						renderTreeBuilder2.AddAttribute(535, "title", "Remove one");
						renderTreeBuilder2.AddAttribute(536, "disabled", BrowserCopies(catalogCardDto3) == 0);
						renderTreeBuilder2.AddAttribute(537, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => TapRemoveHere(catalogCardDto3)));
						renderTreeBuilder2.AddEventStopPropagationAttribute(538, "onclick", value: true);
						renderTreeBuilder2.AddContent(539, "−");
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.AddMarkupContent(540, "\n                      ");
						renderTreeBuilder2.OpenElement(541, "span");
						renderTreeBuilder2.AddAttribute(542, "class", "db__n " + ((BrowserCopies(catalogCardDto3) == 0) ? "is-none" : ""));
						renderTreeBuilder2.AddContent(543, BrowserCopies(catalogCardDto3));
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.AddMarkupContent(544, "\n                      ");
						renderTreeBuilder2.OpenElement(545, "button");
						renderTreeBuilder2.AddAttribute(546, "class", "db__step");
						renderTreeBuilder2.AddAttribute(547, "title", "Add one");
						renderTreeBuilder2.AddAttribute(548, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => TapAddHere(catalogCardDto3)));
						renderTreeBuilder2.AddEventStopPropagationAttribute(549, "onclick", value: true);
						renderTreeBuilder2.AddContent(550, "+");
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.CloseElement();
					});
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(551, "\n\n          ");
				__builder.OpenElement(552, "aside");
				__builder.AddAttribute(553, "class", "db__deck " + (deckOpen ? "is-open" : ""));
				__builder.AddAttribute(554, "aria-label", "Deck");
				if (deckOpen)
				{
					__builder.OpenElement(555, "div");
					__builder.AddAttribute(556, "class", "db__ov-head");
					__builder.OpenElement(557, "span");
					__builder.AddAttribute(558, "class", "db__ov-count " + MeterClass);
					__builder.OpenElement(559, "strong");
					__builder.AddContent(560, CountedCards);
					__builder.CloseElement();
					__builder.AddContent(561, " of ");
					__builder.AddContent(562, minSize);
					__builder.AddContent(563, "-");
					__builder.AddContent(564, legality?.MaxDeckSize ?? 50);
					__builder.AddMarkupContent(565, " cards\n                ");
					__builder.CloseElement();
					__builder.AddMarkupContent(566, "\n                ");
					__builder.OpenElement(567, "button");
					__builder.AddAttribute(568, "type", "button");
					__builder.AddAttribute(569, "class", "db__ov-close");
					__builder.AddAttribute(570, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseDeckSheet));
					__builder.AddContent(571, "Back to cards");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(572, "div");
				__builder.AddAttribute(573, "class", "db__meter");
				__builder.OpenElement(574, "div");
				__builder.AddAttribute(575, "class", "db__meter-n " + MeterClass);
				__builder.OpenElement(576, "strong");
				__builder.AddContent(577, CountedCards);
				__builder.CloseElement();
				__builder.OpenElement(578, "span");
				__builder.AddContent(579, "/ ");
				__builder.AddContent(580, minSize);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(581, "\n              ");
				__builder.OpenElement(582, "div");
				__builder.AddAttribute(583, "class", "db__meter-bar");
				__builder.OpenElement(584, "i");
				__builder.AddAttribute(585, "style", "width: " + Math.Min(100, CountedCards * 100 / Math.Max(1, minSize)) + "%");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(586, "\n              ");
				__builder.OpenElement(587, "div");
				__builder.AddAttribute(588, "class", "db__meter-sub");
				__builder.AddContent(589, signatureCounted);
				__builder.AddContent(590, " identity + ");
				__builder.AddContent(591, SlotCopies);
				__builder.AddContent(592, " chosen");
				__builder.AddContent(593, (PermanentCopies > 0) ? $" · {PermanentCopies} permanent (uncounted)" : "");
				__builder.CloseElement();
				__builder.CloseElement();
				if ((legality != null && legality.Problems.Count > 0) || CampaignProblems.Count > 0)
				{
					__builder.OpenElement(594, "div");
					__builder.AddAttribute(595, "class", "db__problems");
					foreach (DeckProblemDto item6 in legality?.Problems ?? new List<DeckProblemDto>())
					{
						__builder.OpenElement(596, "div");
						__builder.AddAttribute(597, "class", "db__problem");
						__builder.SetKey(item6.Code + item6.Message);
						__builder.AddContent(598, item6.Message);
						__builder.CloseElement();
					}
					foreach (string campaignProblem in CampaignProblems)
					{
						__builder.OpenElement(599, "div");
						__builder.AddAttribute(600, "class", "db__problem");
						__builder.SetKey(campaignProblem);
						__builder.AddContent(601, campaignProblem);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				else
				{
					DeckLegalityDto deckLegalityDto = legality;
					if (deckLegalityDto != null && deckLegalityDto.IsLegal)
					{
						__builder.AddMarkupContent(602, "<div class=\"db__legal\">Legal deck</div>");
					}
				}
				if (deckOpen && TypeMix.Count > 0)
				{
					__builder.OpenElement(603, "div");
					__builder.AddAttribute(604, "class", "db__ov-mix");
					foreach (var (text2, num3) in TypeMix)
					{
						__builder.OpenElement(605, "span");
						__builder.SetKey(text2);
						__builder.AddContent(606, TypeLabel(text2));
						__builder.AddContent(607, " ");
						__builder.OpenElement(608, "strong");
						__builder.AddContent(609, num3);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.OpenElement(610, "div");
				__builder.AddAttribute(611, "class", "db__deck-list");
				foreach (IGrouping<string, DeckEntry> deckGroup in DeckGroups)
				{
					bool flag = deckGroup.Key == "Identity kit";
					__builder.OpenElement(612, "div");
					__builder.AddAttribute(613, "class", "db__group");
					__builder.SetKey(deckGroup.Key);
					if (deckOpen & flag)
					{
						__builder.OpenElement(614, "button");
						__builder.AddAttribute(615, "type", "button");
						__builder.AddAttribute(616, "class", "db__group-head db__kit-toggle");
						__builder.AddAttribute(617, "aria-expanded", kitOpen);
						__builder.AddAttribute(618, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							kitOpen = !kitOpen;
						}));
						__builder.OpenElement(619, "span");
						__builder.AddContent(620, deckGroup.Key);
						__builder.AddContent(621, " ");
						__builder.AddMarkupContent(622, "<span class=\"db__kit-note\">fixed, always in the deck</span>");
						__builder.CloseElement();
						__builder.AddMarkupContent(623, "\n                      ");
						__builder.OpenElement(624, "span");
						__builder.AddAttribute(625, "class", "t-ink-3");
						__builder.AddContent(626, deckGroup.Sum((DeckEntry deckEntry) => deckEntry.Quantity));
						__builder.AddMarkupContent(627, " · ");
						__builder.AddContent(628, kitOpen ? "Hide" : "Show");
						__builder.CloseElement();
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(629, "div");
						__builder.AddAttribute(630, "class", "db__group-head");
						__builder.OpenElement(631, "span");
						__builder.AddContent(632, deckGroup.Key);
						__builder.CloseElement();
						__builder.AddMarkupContent(633, "\n                      ");
						__builder.OpenElement(634, "span");
						__builder.AddAttribute(635, "class", "t-ink-3");
						__builder.AddContent(636, deckGroup.Sum((DeckEntry deckEntry) => deckEntry.Quantity));
						__builder.CloseElement();
						__builder.CloseElement();
					}
					IEnumerable<DeckEntry> enumerable2;
					if (!(deckOpen & flag) || kitOpen)
					{
						IEnumerable<DeckEntry> enumerable = deckGroup;
						enumerable2 = enumerable;
					}
					else
					{
						enumerable2 = Enumerable.Empty<DeckEntry>();
					}
					foreach (DeckEntry entry in enumerable2)
					{
						__builder.OpenElement(637, "div");
						__builder.AddAttribute(638, "class", "db__drow " + (entry.IsSignature ? "is-sig" : ""));
						__builder.AddAttribute(639, "onmouseover", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							hover = entry.Card;
							hoverInDeck = true;
						}));
						__builder.AddAttribute(640, "onmouseout", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							hover = null;
							hoverInDeck = false;
						}));
						__builder.AddAttribute(641, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => Press(entry.Card, e)));
						__builder.AddAttribute(642, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
						{
							_peek.EndPress();
						}));
						__builder.AddAttribute(643, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
						{
							_peek.EndPress();
						}));
						__builder.AddEventPreventDefaultAttribute(644, "oncontextmenu", value: true);
						__builder.SetKey(entry.Card.Id);
						__builder.OpenElement(645, "span");
						__builder.AddAttribute(646, "class", "db__cost");
						__builder.AddContent(647, entry.Card.Cost);
						__builder.CloseElement();
						if (deckOpen)
						{
							__builder.OpenElement(648, "button");
							__builder.AddAttribute(649, "type", "button");
							__builder.AddAttribute(650, "class", "db__name db__ovname");
							__builder.AddAttribute(651, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								PinCard(entry.Card);
							}));
							__builder.AddAttribute(652, "title", "Show " + entry.Card.Name);
							__builder.OpenElement(653, "span");
							__builder.AddAttribute(654, "class", "db__ovtitle");
							__builder.AddContent(655, entry.Card.Name);
							__builder.CloseElement();
							if (entry.Card.IsCustom)
							{
								__builder.OpenElement(656, "i");
								__builder.AddAttribute(657, "class", "db__max db__custom");
								__builder.AddAttribute(658, "title", CustomTitle(entry.Card));
								__builder.AddContent(659, "custom");
								__builder.CloseElement();
							}
							if (!entry.IsSignature)
							{
								__builder.OpenElement(660, "span");
								__builder.AddAttribute(661, "class", "db__ovasp");
								__builder.OpenElement(662, "i");
								__builder.AddAttribute(663, "class", "db__dot " + AspectClass(entry.Card.Aspect));
								__builder.CloseElement();
								__builder.AddContent(664, entry.Card.Aspect);
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(665, "span");
							__builder.AddAttribute(666, "class", "db__name");
							__builder.AddContent(667, entry.Card.Name);
							if (entry.Card.IsCustom)
							{
								__builder.OpenElement(668, "i");
								__builder.AddAttribute(669, "class", "db__max db__custom");
								__builder.AddAttribute(670, "title", CustomTitle(entry.Card));
								__builder.AddContent(671, "custom");
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						if (entry.IsSignature)
						{
							__builder.AddMarkupContent(672, "<span class=\"db__sigmark\" title=\"Identity kit, always included\">kit</span>\n                        ");
							__builder.OpenElement(673, "span");
							__builder.AddAttribute(674, "class", "db__n");
							__builder.AddContent(675, entry.Quantity);
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(676, "span");
							__builder.AddAttribute(677, "class", "db__qty");
							__builder.OpenElement(678, "button");
							__builder.AddAttribute(679, "class", "db__step");
							__builder.AddAttribute(680, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => TapRemove(entry.Card)));
							__builder.AddAttribute(681, "title", "Remove one");
							__builder.AddContent(682, "−");
							__builder.CloseElement();
							__builder.AddMarkupContent(683, "\n                          ");
							__builder.OpenElement(684, "span");
							__builder.AddAttribute(685, "class", "db__n");
							__builder.AddContent(686, entry.Quantity);
							__builder.CloseElement();
							__builder.AddMarkupContent(687, "\n                          ");
							__builder.OpenElement(688, "button");
							__builder.AddAttribute(689, "class", "db__step");
							__builder.AddAttribute(690, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => TapAdd(entry.Card)));
							__builder.AddAttribute(691, "title", "Add one");
							__builder.AddContent(692, "+");
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				CatalogHeroDto optHero = SelectedHero;
				if (optHero != null)
				{
					List<CatalogCardDto> list2 = OfferedOptions(optHero);
					if (list2 != null && list2.Count > 0)
					{
						__builder.OpenElement(693, "div");
						__builder.AddAttribute(694, "class", "db__draft db__options");
						__builder.AddAttribute(695, "aria-label", "Optional cards");
						__builder.AddMarkupContent(696, "<div class=\"db__group-head\"><span>Optional cards</span></div>");
						foreach (IGrouping<string, CatalogCardDto> slot in from o in list2
							where o.ReplacesId != null
							group o by o.ReplacesId)
						{
							CatalogCardDto catalogCardDto = optHero.SignatureCards.FirstOrDefault((CatalogCardDto c) => c.Id == slot.Key);
							CatalogCardDto catalogCardDto2 = HeroKitOptions.ChosenFor(optHero, draft.Slots, slot.Key);
							__builder.OpenElement(697, "p");
							__builder.AddAttribute(698, "class", "db__draft-note");
							__builder.AddContent(699, "In place of ");
							__builder.AddContent(700, catalogCardDto?.Name ?? "a kit card");
							__builder.AddContent(701, ":");
							__builder.CloseElement();
							__builder.AddMarkupContent(702, "\n                  ");
							__builder.OpenElement(703, "div");
							__builder.AddAttribute(704, "class", "db__chips db__opt-chips");
							__builder.AddAttribute(705, "role", "group");
							__builder.AddAttribute(706, "aria-label", "Card in place of " + catalogCardDto?.Name);
							__builder.SetKey(slot.Key);
							__builder.OpenElement(707, "button");
							__builder.AddAttribute(708, "class", "db__filter " + ((catalogCardDto2 == null) ? "is-on" : ""));
							__builder.AddAttribute(709, "aria-pressed", catalogCardDto2 == null);
							__builder.AddAttribute(710, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ChooseOption(optHero, slot.Key, null)));
							__builder.AddContent(711, catalogCardDto?.Name ?? "Printed card");
							__builder.CloseElement();
							foreach (CatalogCardDto option in slot)
							{
								__builder.OpenElement(712, "button");
								__builder.AddAttribute(713, "class", "db__filter " + ((catalogCardDto2?.Id == option.Id) ? "is-on" : ""));
								__builder.AddAttribute(714, "aria-pressed", catalogCardDto2?.Id == option.Id);
								__builder.AddAttribute(715, "onmouseover", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									hover = option;
									hoverInDeck = true;
								}));
								__builder.AddAttribute(716, "onmouseout", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									hover = null;
									hoverInDeck = false;
								}));
								__builder.AddAttribute(717, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ChooseOption(optHero, slot.Key, option.Id)));
								__builder.SetKey(option.Id);
								__builder.AddContent(718, option.Name);
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						foreach (CatalogCardDto option2 in list2.Where((CatalogCardDto o) => o.ReplacesId == null))
						{
							bool on = draft.Slots.GetValueOrDefault(option2.Id) > 0;
							int num4 = Math.Max(1, option2.SignatureQuantity);
							string textContent2 = ((optHero.OptionalCards.Count((CatalogCardDto o) => o.Name == option2.Name) > 1 && option2.Resources.Count > 0) ? $" ({option2.Resources.Count} {option2.Resources[0].ToLowerInvariant()})" : "");
							__builder.OpenElement(719, "div");
							__builder.AddAttribute(720, "class", "db__chips db__opt-chips");
							__builder.SetKey(option2.Id);
							__builder.OpenElement(721, "button");
							__builder.AddAttribute(722, "class", "db__filter " + (on ? "is-on" : ""));
							__builder.AddAttribute(723, "aria-pressed", on);
							__builder.AddAttribute(724, "onmouseover", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								hover = option2;
								hoverInDeck = true;
							}));
							__builder.AddAttribute(725, "onmouseout", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								hover = null;
								hoverInDeck = false;
							}));
							__builder.AddAttribute(726, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleAddOn(optHero, option2.Id, !on)));
							__builder.AddContent(727, on ? "In the deck" : "Add");
							__builder.AddContent(728, ": ");
							__builder.AddContent(729, option2.Name);
							__builder.AddContent(730, textContent2);
							__builder.AddContent(731, (num4 > 1) ? $" x{num4}" : "");
							__builder.CloseElement();
							if (option2.ExpertOnly)
							{
								__builder.AddMarkupContent(732, "<span class=\"db__draft-note\">Expert only. Taken out of the deck in a Standard game.</span>");
							}
							if (option2.IsCustom)
							{
								__builder.OpenElement(733, "span");
								__builder.AddAttribute(734, "class", "db__draft-note");
								__builder.AddContent(735, CustomTitle(option2));
								__builder.AddContent(736, ". It starts in play and doesn't count toward deck size. Games with it stay out of win rates and can't be league runs.");
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
				}
				__builder.OpenElement(737, "div");
				__builder.AddAttribute(738, "class", "db__draft");
				__builder.AddAttribute(739, "aria-label", "Draft cards");
				__builder.OpenElement(740, "div");
				__builder.AddAttribute(741, "class", "db__group-head");
				__builder.AddMarkupContent(742, "<span>Draft cards</span>\n                ");
				__builder.OpenElement(743, "span");
				__builder.AddAttribute(744, "class", "t-ink-3");
				__builder.AddContent(745, DraftCopies);
				__builder.AddContent(746, " / ");
				__builder.AddContent(747, 15);
				__builder.CloseElement();
				__builder.CloseElement();
				if (DraftEntries.Count == 0)
				{
					__builder.OpenElement(748, "p");
					__builder.AddAttribute(749, "class", "db__draft-note");
					__builder.AddContent(750, "Up to ");
					__builder.AddContent(751, 15);
					__builder.AddMarkupContent(752, " cards kept with this deck but not in it.\n                When you set up a game you can swap them with deck cards for that game only, and the saved deck\n                stays as it is. Pick \"Add to draft cards\" above the card list to add some.");
					__builder.CloseElement();
				}
				else
				{
					__builder.AddMarkupContent(753, "<p class=\"db__draft-note\">Not in the deck and not counted. Swap them in when you set up a game.</p>");
					foreach (CatalogCardDto card in DraftEntries)
					{
						__builder.OpenElement(754, "div");
						__builder.AddAttribute(755, "class", "db__drow");
						__builder.AddAttribute(756, "onmouseover", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							hover = card;
							hoverInDeck = true;
						}));
						__builder.AddAttribute(757, "onmouseout", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							hover = null;
							hoverInDeck = false;
						}));
						__builder.AddAttribute(758, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => Press(card, e)));
						__builder.AddAttribute(759, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
						{
							_peek.EndPress();
						}));
						__builder.AddAttribute(760, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
						{
							_peek.EndPress();
						}));
						__builder.AddEventPreventDefaultAttribute(761, "oncontextmenu", value: true);
						__builder.SetKey(card.Id);
						__builder.OpenElement(762, "span");
						__builder.AddAttribute(763, "class", "db__cost");
						__builder.AddContent(764, card.Cost);
						__builder.CloseElement();
						__builder.AddMarkupContent(765, "\n                    ");
						__builder.OpenElement(766, "span");
						__builder.AddAttribute(767, "class", "db__name");
						__builder.AddContent(768, card.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(769, "\n                    ");
						__builder.OpenElement(770, "span");
						__builder.AddAttribute(771, "class", "db__qty");
						__builder.OpenElement(772, "button");
						__builder.AddAttribute(773, "class", "db__step");
						__builder.AddAttribute(774, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							TapRemoveDraft(card);
						}));
						__builder.AddAttribute(775, "title", "Remove one");
						__builder.AddContent(776, "−");
						__builder.CloseElement();
						__builder.AddMarkupContent(777, "\n                      ");
						__builder.OpenElement(778, "span");
						__builder.AddAttribute(779, "class", "db__n");
						__builder.AddContent(780, DraftCopiesOf(card));
						__builder.CloseElement();
						__builder.AddMarkupContent(781, "\n                      ");
						__builder.OpenElement(782, "button");
						__builder.AddAttribute(783, "class", "db__step");
						__builder.AddAttribute(784, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							TapAddDraft(card);
						}));
						__builder.AddAttribute(785, "title", "Add one");
						__builder.AddContent(786, "+");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				if (legality != null && legality.CostCurve.Count > 0)
				{
					__builder.OpenElement(787, "div");
					__builder.AddAttribute(788, "class", "db__stats");
					__builder.OpenElement(789, "div");
					__builder.AddAttribute(790, "class", "db__stat-head");
					__builder.AddMarkupContent(791, "Curve · avg ");
					__builder.AddContent(792, legality.AverageCost.ToString("0.0"));
					__builder.CloseElement();
					__builder.AddMarkupContent(793, "\n                ");
					__builder.OpenElement(794, "div");
					__builder.AddAttribute(795, "class", "db__curve");
					standard = CurveBuckets;
					foreach (string text3 in standard)
					{
						__builder.OpenElement(796, "div");
						__builder.AddAttribute(797, "class", "db__curvecol");
						__builder.SetKey(text3);
						__builder.OpenElement(798, "i");
						__builder.AddAttribute(799, "style", "height: " + CurveHeight(text3) + "%");
						__builder.CloseElement();
						__builder.AddMarkupContent(800, "\n                      ");
						__builder.OpenElement(801, "span");
						__builder.AddContent(802, text3);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(803, "\n                ");
					__builder.OpenElement(804, "div");
					__builder.AddAttribute(805, "class", "db__res");
					standard = ResourceOrder;
					foreach (string text4 in standard)
					{
						__builder.OpenElement(806, "span");
						__builder.AddAttribute(807, "class", "db__resitem");
						__builder.OpenElement(808, "i");
						__builder.AddAttribute(809, "class", "db__pip glyph " + ResClass(text4));
						__builder.AddAttribute(810, "aria-hidden", "true");
						__builder.CloseElement();
						__builder.AddMarkupContent(811, "\n                      ");
						__builder.AddContent(812, legality.ResourceCounts.GetValueOrDefault(text4));
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(813, "button");
				__builder.AddAttribute(814, "class", "db__mobilebar");
				__builder.AddAttribute(815, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					deckOpen = true;
				}));
				__builder.OpenElement(816, "span");
				__builder.AddAttribute(817, "class", MeterClass);
				__builder.OpenElement(818, "strong");
				__builder.AddContent(819, CountedCards);
				__builder.CloseElement();
				__builder.AddContent(820, " / ");
				__builder.AddContent(821, minSize);
				__builder.CloseElement();
				__builder.AddMarkupContent(822, "\n          ");
				__builder.AddMarkupContent(823, "<span>View deck</span>");
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(PeekArt))
		{
			__builder.OpenElement(824, "div");
			__builder.AddAttribute(825, "class", "db__peek " + (hoverInDeck ? "db__peek--left" : ""));
			__builder.OpenElement(826, "img");
			__builder.AddAttribute(827, "src", PeekArt);
			__builder.AddAttribute(828, "alt", PeekName);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenComponent<Peek>(829);
		__builder.AddComponentParameter(830, "State", RuntimeHelpers.TypeCheck(_peek));
		__builder.CloseComponent();
		__builder.AddMarkupContent(831, "\n\n");
		__builder.OpenComponent<Sheet>(832);
		__builder.AddComponentParameter(833, "Open", RuntimeHelpers.TypeCheck(heroCardOpen));
		__builder.AddComponentParameter(834, "Title", RuntimeHelpers.TypeCheck((HeroCardFace == null) ? draft.HeroName : FaceName(HeroCardFace)));
		__builder.AddComponentParameter(835, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)CloseHeroCard)));
		__builder.AddComponentParameter(836, "Class", "db__cardsheet");
		__builder.AddAttribute(837, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
		{
			if (HeroCardFace != null)
			{
				renderTreeBuilder2.OpenElement(838, "img");
				renderTreeBuilder2.AddAttribute(839, "class", "db__cardsheet-art");
				renderTreeBuilder2.AddAttribute(840, "src", HeroCardFace.ImageUrl);
				renderTreeBuilder2.AddAttribute(841, "alt", HeroCardFace.Name);
				renderTreeBuilder2.CloseElement();
				if (HeroFaces.Count > 1)
				{
					renderTreeBuilder2.OpenElement(842, "div");
					renderTreeBuilder2.AddAttribute(843, "class", "db__faces");
					foreach (var item7 in HeroFaces.Select((IdentityFaceDto f, int item) => (f: f, i: item)))
					{
						var (identityFaceDto, i) = item7;
						renderTreeBuilder2.OpenElement(844, "button");
						renderTreeBuilder2.AddAttribute(845, "type", "button");
						renderTreeBuilder2.AddAttribute(846, "class", "db__face " + ((i == heroFaceIndex) ? "is-on" : ""));
						renderTreeBuilder2.AddAttribute(847, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							heroFaceIndex = i;
						}));
						renderTreeBuilder2.SetKey(identityFaceDto.ImageUrl);
						renderTreeBuilder2.AddContent(848, FaceName(identityFaceDto));
						renderTreeBuilder2.AddMarkupContent(849, "\n            ");
						renderTreeBuilder2.OpenElement(850, "span");
						renderTreeBuilder2.AddAttribute(851, "class", "db__face-kind");
						renderTreeBuilder2.AddContent(852, identityFaceDto.Kind);
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.CloseElement();
					}
					renderTreeBuilder2.CloseElement();
				}
			}
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(853, "\n\n\n");
		__builder.AddMarkupContent(854, "<style>\n    /* ----------------------------------------------------------------------\n       Deck builder. Every colour, space and size here is a v2 token — the one\n       exception is the browser/deck split width, which is a layout decision\n       rather than a design one.\n\n       Mobile is a first-class layout, not a squeeze: below 900px the deck panel\n       becomes a full-height sheet behind a sticky bar, because a 40-card deck\n       list and a 400-card browser cannot share a phone screen.\n       ---------------------------------------------------------------------- */\n\n    .db { max-width: 1400px; }\n\n    /* What the Endeavor toggle is doing, under the row it belongs to. Replaces a\n       count badge that stated a number without saying what it counted. */\n    .db__mode-note { margin: 0 0 var(--s-5); max-width: 70ch; }\n    .db__mode-note b { color: var(--ink-2); font-weight: var(--wt-label); }\n\n    .db__import {\n        display: flex; flex-wrap: wrap; align-items: center; gap: var(--s-2);\n        margin: 0 0 var(--s-2);\n    }\n    .db__import-input { flex: 1 1 22rem; min-width: 0; resize: vertical; font: inherit; }\n    .db__import-error { color: var(--danger-ink); margin: 0 0 var(--s-3); max-width: 70ch; }\n\n    /* Cards an import could not bring across: a notice, not an error - the deck still opens. */\n    .db__import-note {\n        border-left: 2px solid var(--crisis); background: var(--g-2);\n        padding: var(--s-2) var(--s-4); margin: 0 0 var(--s-3);\n        font-size: var(--fs-small); color: var(--ink-2);\n    }\n    .db__import-note-head { display: flex; align-items: center; gap: var(--s-3); justify-content: space-between; }\n    .db__import-list { margin: var(--s-1) 0 0; padding-left: var(--s-4); }\n    .db__import-list a { color: var(--ink-1); }\n\n    .db__empty {\n        border: 1px dashed var(--line-2); padding: var(--s-6);\n        text-align: center; color: var(--ink-2);\n    }\n    .db__empty p { margin: 0 0 var(--s-2); }\n\n    /* The identity's own deck-building line. Set apart from the deck's problems below it:\n       this is not something the player has got wrong, it is the rule they are building\n       under, and it stays on screen for the whole session. */\n    .db__rule {\n        display: flex; flex-wrap: wrap; align-items: baseline; gap: var(--s-2) var(--s-3);\n        padding: var(--s-3) var(--s-4);\n        border-left: 2px solid var(--hero);\n        background: var(--g-2);\n        margin-bottom: var(--s-3);\n    }\n    .db__rulename { color: var(--hero-ink); flex: none; }\n    .db__ruletext { color: var(--ink-2); font-size: var(--fs-small); min-width: 0; }\n\n    /* A campaign seat's changes to this deck. Same family as the rule strip above - context the\n       player builds under, not a problem - but in the accent colour so it reads as the campaign's. */\n    .db__campaign {\n        display: flex; flex-direction: column; gap: var(--s-2);\n        padding: var(--s-3) var(--s-4);\n        border-left: 2px solid var(--accent);\n        background: var(--g-2);\n        margin-bottom: var(--s-3);\n    }\n    .db__campaign-head { display: flex; flex-wrap: wrap; align-items: baseline; gap: var(--s-1) var(--s-3); }\n    .db__campaign-head .t-label { color: var(--accent-ink); }\n    .db__campaign-who { color: var(--ink-2); font-size: var(--fs-small); min-width: 0; overflow-wrap: anywhere; }\n    .db__campaign-part { display: flex; flex-direction: column; gap: var(--s-1); }\n    .db__campaign-label { color: var(--ink-3); font-size: var(--fs-tiny); }\n    .db__campaign-cards {\n        display: flex; flex-wrap: wrap; gap: var(--s-1);\n        list-style: none; margin: 0; padding: 0;\n    }\n    .db__campaign-cards li {\n        font-size: var(--fs-small); color: var(--ink-1);\n        border: 1px solid var(--line-2); background: var(--surface-raised);\n        padding: 2px var(--s-2);\n    }\n    .db__campaign-cards.is-banned li { color: var(--ink-3); text-decoration: line-through; }\n    .db__campaign-note { margin: 0; color: var(--ink-2); font-size: var(--fs-small); }\n\n    /* ---------------------------------------------------------- saved decks */\n    .db__decktools { display: flex; flex-wrap: wrap; gap: var(--s-2) var(--s-4); margin-bottom: var(--s-3); }\n    .db__decktools .db__filter { display: inline-flex; align-items: center; gap: 6px; min-height: 32px; }\n    .db__decks {\n        display: grid; gap: var(--s-3);\n        grid-template-columns: repeat(auto-fill, minmax(260px, 1fr));\n    }\n    .db__deckcard {\n        display: flex; gap: var(--s-3); align-items: stretch; text-align: left;\n        background: var(--surface-raised); border: 1px solid var(--line-1);\n        padding: 0; color: inherit; cursor: pointer; overflow: hidden;\n        font: inherit;\n    }\n    .db__deckcard:hover { border-color: var(--line-3); }\n    /* Card on top, actions in a strip beneath it. They used to float over the card and\n       landed on the deck name, which is the one thing the card is for. */\n    .db__deckslot {\n        display: flex; flex-direction: column;\n        background: var(--surface-raised); border: 1px solid var(--line-1);\n    }\n    .db__deckslot:hover { border-color: var(--line-3); }\n    .db__deckslot .db__deckcard { border: 0; background: transparent; flex: 1; min-width: 0; }\n\n    .db__deckacts {\n        display: flex; align-items: center; gap: var(--s-1);\n        padding: 4px 6px; border-top: 1px solid var(--line-1);\n    }\n    .db__deckspacer { flex: 1; }\n    /* Quiet by default: these sit under every deck, and a row of boxed buttons on each one\n       would out-shout the decks themselves. */\n    .db__deckact {\n        background: transparent; border: 1px solid transparent; color: var(--ink-3);\n        font: inherit; font-size: var(--fs-tiny); line-height: 1; cursor: pointer;\n        padding: 4px 6px; min-height: 24px;\n    }\n    .db__deckact:hover { color: var(--ink-1); border-color: var(--line-2); }\n    .db__deckact.is-on { color: var(--ok-ink); }\n    .db__deckact--del:hover { color: var(--danger-ink); border-color: var(--danger); }\n    .db__deckact--del.is-armed { color: var(--danger-ink); border-color: var(--danger); }\n    .db__deckcard-art { width: 64px; object-fit: cover; flex: none; }\n    .db__deckcard-body {\n        display: flex; flex-direction: column; gap: 3px;\n        padding: var(--s-3); min-width: 0;\n    }\n    .db__deckcard-name {\n        color: var(--ink-1); font-weight: var(--wt-label);\n        overflow: hidden; text-overflow: ellipsis; white-space: nowrap;\n    }\n    .db__deckcard-meta {\n        font-size: var(--fs-small); color: var(--ink-3);\n        display: flex; align-items: center; gap: 5px;\n    }\n    .db__deckcard-count { font-size: var(--fs-tiny); }\n    .db__deckcard-count.is-ok { color: var(--ok-ink); }\n    .db__deckcard-count.is-warn { color: var(--ink-3); }\n\n    .db__dot { width: 7px; height: 7px; border-radius: var(--r-token); display: inline-block; }\n\n    /* ------------------------------------------------------------- heroes */\n    .db__search { max-width: 320px; margin-bottom: var(--s-4); }\n    .db__heroes {\n        display: grid; gap: var(--s-3); margin-bottom: var(--s-5);\n        grid-template-columns: repeat(auto-fill, minmax(116px, 1fr));\n    }\n    .db__hero {\n        position: relative; display: flex; flex-direction: column; gap: var(--s-1);\n        background: none; border: 1px solid var(--line-1); padding: 0;\n        cursor: pointer; color: inherit; font: inherit; overflow: hidden;\n    }\n    .db__herotools { flex-wrap: wrap; margin-bottom: var(--s-3); }\n    .db__hero--edit { cursor: default; }\n    .db__hero--edit .hero-picks__marks { padding: 0 var(--s-2) var(--s-2); margin-top: auto; }\n    .db__hero:not(.db__hero--edit):hover { border-color: var(--accent); }\n    .db__hero img { width: 100%; aspect-ratio: 1 / 1; object-fit: cover; object-position: top center; }\n    .db__hero-name {\n        font-size: var(--fs-small); color: var(--ink-2);\n        padding: 0 var(--s-2) var(--s-2); text-align: left;\n    }\n    /* A fan-made hero's designer, tucked under the name (the name's bottom padding moves below it). */\n    .db__hero-by {\n        font-size: var(--fs-tiny); color: var(--ink-3); text-align: left;\n        padding: 0 var(--s-2) var(--s-2); margin-top: calc(-1 * var(--s-2));\n    }\n    /* The custom heroes heading is a provenance note, not a warning. */\n    .db__heroes-head { display: flex; gap: var(--s-2); align-items: baseline; margin: var(--s-5) 0 var(--s-3); }\n    .db__custom-foot { margin: var(--s-4) 0; }\n\n    /* ---------------------------------------------------------------- bar */\n    .db__bar {\n        display: flex; align-items: center; gap: var(--s-2); flex-wrap: wrap;\n        padding-bottom: var(--s-3); margin-bottom: var(--s-4);\n        border-bottom: 1px solid var(--line-2);\n    }\n    .db__chip {\n        display: flex; align-items: center; gap: var(--s-2);\n        background: var(--surface-raised); border: 1px solid var(--line-2);\n        padding: var(--s-1) var(--s-3) var(--s-1) var(--s-1);\n        color: var(--ink-1); cursor: pointer; font: inherit;\n    }\n    .db__chip:hover { border-color: var(--line-3); }\n    .db__chip img { width: 26px; height: 26px; object-fit: cover; object-position: top center; }\n    /* Reads as the quieter sibling of the hero chip: same shape, no art, so the chip stays\n       the thing you reach for to CHANGE hero. */\n    .db__chip--view {\n        padding: var(--s-1) var(--s-3); color: var(--ink-2);\n        font-size: var(--fs-small);\n    }\n    .db__chip--view:hover { color: var(--ink-1); }\n\n    /* ------------------------------------------------------- identity card */\n    /* Height-bound, not width-bound: on a short laptop screen a card sized to the sheet's\n       width runs off the bottom, which is the one thing this view exists to prevent. */\n    .db__cardsheet-art {\n        display: block; margin: 0 auto;\n        max-width: min(100%, 420px); max-height: 62dvh;\n        width: auto; height: auto; border-radius: var(--r-card);\n    }\n    .db__faces {\n        display: flex; flex-wrap: wrap; justify-content: center;\n        gap: var(--s-2); margin-top: var(--s-4);\n    }\n    .db__face {\n        display: flex; flex-direction: column; align-items: center; gap: 2px;\n        background: none; border: 1px solid var(--line-2); color: var(--ink-2);\n        padding: var(--s-1) var(--s-3); cursor: pointer; font: inherit;\n        font-size: var(--fs-small);\n    }\n    .db__face:hover { color: var(--ink-1); border-color: var(--line-3); }\n    .db__face.is-on { color: var(--accent-ink); border-color: var(--accent); }\n    .db__face-kind {\n        font-size: var(--fs-micro); color: var(--ink-4);\n        text-transform: uppercase; letter-spacing: var(--track-label);\n    }\n\n    .db__aspects { display: flex; }\n    .db__precon {\n        display: flex; flex-wrap: wrap; align-items: center; gap: var(--s-2);\n        margin-bottom: var(--s-3); color: var(--ink-2);\n    }\n    .db__aspect {\n        background: none; border: 1px solid var(--line-1); border-right: none;\n        color: var(--ink-3); padding: var(--s-2) var(--s-3); cursor: pointer;\n        font: inherit; font-size: var(--fs-small);\n    }\n    .db__aspect:last-child { border-right: 1px solid var(--line-1); }\n    .db__aspect:hover { color: var(--ink-1); }\n    .db__aspect.is-on { color: var(--ink-1); border-color: currentColor; }\n    .db__deckname { display: block; width: 100%; margin-bottom: var(--s-2); font-size: var(--fs-body); }\n\n    /* Aspect identity, one token each. */\n    .is-aggression { color: var(--aspect-aggression); background-color: var(--aspect-aggression); }\n    .is-justice    { color: var(--aspect-justice);    background-color: var(--aspect-justice); }\n    .is-leadership { color: var(--aspect-leadership); background-color: var(--aspect-leadership); }\n    .is-protection { color: var(--aspect-protection); background-color: var(--aspect-protection); }\n    .is-pool       { color: var(--accent-ink);        background-color: var(--accent-ink); }\n    .is-determination { color: var(--aspect-determination); background-color: var(--aspect-determination); }\n    .is-venomized { color: var(--aspect-venomized); background-color: var(--aspect-venomized); }\n    .is-basic      { color: var(--aspect-basic);      background-color: var(--aspect-basic); }\n    .db__aspect { background-color: transparent; }\n    .db__aspect.is-on { background-color: transparent; }\n    /* Moon Knight does not choose: Cheap Shots hands him all four. Drawn as the same chips so\n       the row still reads as \"this deck's aspects\", but as a read-out rather than buttons that\n       would do nothing when pressed. */\n    .db__aspect.is-fixed { cursor: default; }\n\n    /* --------------------------------------------------------------- body */\n    .db__body { display: grid; grid-template-columns: minmax(0, 1fr) 380px; gap: var(--s-5); }\n\n    .db__filters { display: flex; flex-direction: column; gap: var(--s-2); margin-bottom: var(--s-3); }\n    .db__chips { display: flex; flex-wrap: wrap; gap: var(--s-1); }\n    .db__filter {\n        background: none; border: 1px solid var(--line-1); color: var(--ink-3);\n        padding: 3px var(--s-2); font: inherit; font-size: var(--fs-tiny);\n        cursor: pointer;\n    }\n    .db__filter:hover { color: var(--ink-1); border-color: var(--line-3); }\n    .db__filter.is-on { color: var(--ink-1); border-color: var(--accent); }\n    .db__filter--cost { min-width: 26px; }\n\n    .db__toggle {\n        background: none; border: 1px solid var(--line-2); color: var(--ink-3);\n        padding: var(--s-2) var(--s-3); font: inherit; font-size: var(--fs-small);\n        cursor: pointer;\n    }\n    .db__toggle:hover { color: var(--ink-1); border-color: var(--line-3); }\n    .db__toggle.is-on { color: var(--accent-ink); border-color: var(--accent); }\n\n    .db__envpick { display: inline-flex; align-items: center; gap: var(--s-2); }\n    .db__envpick .field__input { width: auto; min-width: 0; }\n    .db__env { flex-direction: column; align-items: stretch; }\n    .db__envgroup { display: flex; flex-direction: column; gap: var(--s-1); min-width: 0; }\n\n    .db__list {\n        height: min(62vh, 680px); overflow-y: auto;\n        border: 1px solid var(--line-1); background: var(--surface-inset);\n    }\n\n    .db__row, .db__drow {\n        display: flex; align-items: center; gap: var(--s-2);\n        padding: 0 var(--s-2); height: 38px; cursor: pointer;\n        border-bottom: 1px solid var(--line-1);\n    }\n    .db__row:hover, .db__drow:hover { background: var(--g-4); }\n    .db__row.is-in { box-shadow: inset 2px 0 0 var(--accent); }\n    /* A held row opens the card, so on touch the hold must not also select the name or\n       raise the browser's callout. Mouse users keep selectable text. */\n    @media (hover: none) {\n        .db__row, .db__drow { -webkit-user-select: none; user-select: none; -webkit-touch-callout: none; }\n    }\n\n    .db__cost {\n        flex: none; width: 22px; height: 22px; display: grid; place-items: center;\n        font-family: var(--font-num); font-size: var(--num-sm); font-weight: var(--wt-display);\n        color: var(--ink-1); background: var(--g-4); border-radius: var(--r-token);\n    }\n    .db__name {\n        flex: 1; min-width: 0; overflow: hidden; text-overflow: ellipsis;\n        white-space: nowrap; color: var(--ink-1); font-size: var(--fs-small);\n    }\n    .db__uniq { color: var(--crisis); font-style: normal; font-size: var(--fs-micro); }\n    /* A printed \"Max N per deck\". Quieter than the unique diamond, which is a rule about the\n       card; this is a rule about how many of it you may take. */\n    .db__max {\n        color: var(--ink-3); font-style: normal; font-size: var(--fs-micro);\n        text-transform: uppercase; letter-spacing: var(--track-label); white-space: nowrap;\n    }\n    /* A fan-made card. Set apart from the name and from a \"max N\" beside it. */\n    .db__custom { margin-left: var(--s-2); }\n    .db__pips { display: flex; gap: 3px; flex: none; align-items: center; }\n    /* The printed icon, at the size of the text it sits beside. Colour comes from the\n       .glyph-- modifier in the primitives, so the four resources stay consistent with\n       everywhere else that draws them. */\n    .db__pip { font-size: 13px; }\n\n    .db__type {\n        flex: none; width: 66px; font-size: var(--fs-micro); color: var(--ink-3);\n        text-transform: uppercase; letter-spacing: var(--track-label);\n    }\n    .db__qty { flex: none; display: flex; align-items: center; gap: var(--s-1); }\n    .db__step {\n        width: 22px; height: 22px; display: grid; place-items: center;\n        background: none; border: 1px solid var(--line-2); color: var(--ink-2);\n        cursor: pointer; font: inherit; line-height: 1;\n    }\n    .db__step:hover:not(:disabled) { color: var(--ink-1); border-color: var(--line-3); }\n    /* Disabled rather than absent: the control keeps its width so the row never reflows\n       under the pointer. Still legible, just plainly not pressable. */\n    .db__step:disabled { opacity: .35; cursor: default; }\n    .db__n {\n        font-family: var(--font-num); font-size: var(--num-sm);\n        font-weight: var(--wt-display); color: var(--ink-1); min-width: 12px;\n        text-align: center;\n    }\n    .db__n.is-none { color: var(--ink-4); }\n\n    /* ---------------------------------------------------------- deck panel */\n    .db__deck {\n        display: flex; flex-direction: column; gap: var(--s-3);\n        align-self: start; position: sticky; top: var(--s-4);\n    }\n\n    .db__meter { border: 1px solid var(--line-2); padding: var(--s-3); }\n    .db__meter-n {\n        display: flex; align-items: baseline; gap: var(--s-2);\n        font-family: var(--font-num); line-height: var(--lh-display);\n    }\n    .db__meter-n strong { font-size: var(--num-lg); font-weight: var(--wt-max); }\n    .db__meter-n span { font-size: var(--fs-small); color: var(--ink-3); }\n    .db__meter-n.is-ok strong { color: var(--ok-ink); }\n    .db__meter-n.is-under strong { color: var(--ink-1); }\n    .db__meter-n.is-over strong { color: var(--danger-ink); }\n    .db__meter-bar { height: 3px; background: var(--g-3); margin: var(--s-2) 0; }\n    .db__meter-bar > i { display: block; height: 100%; background: var(--accent); }\n    .db__meter-sub { font-size: var(--fs-tiny); color: var(--ink-3); }\n\n    .db__problems { display: flex; flex-direction: column; gap: var(--s-1); }\n    .db__problem {\n        font-size: var(--fs-small); color: var(--danger-ink);\n        border-left: 2px solid var(--danger); padding: var(--s-1) var(--s-2);\n        background: var(--surface-raised);\n    }\n    .db__legal {\n        font-size: var(--fs-small); color: var(--ok-ink);\n        border-left: 2px solid var(--ok); padding: var(--s-1) var(--s-2);\n        background: var(--surface-raised);\n    }\n\n    .db__deck-list {\n        max-height: 46vh; overflow-y: auto;\n        border: 1px solid var(--line-1); background: var(--surface-inset);\n    }\n    .db__group-head {\n        display: flex; justify-content: space-between;\n        padding: var(--s-2); font-size: var(--fs-micro);\n        text-transform: uppercase; letter-spacing: var(--track-label);\n        color: var(--ink-3); border-bottom: 1px solid var(--line-1);\n        position: sticky; top: 0; background: var(--surface-inset);\n    }\n    .db__drow.is-sig { cursor: default; }\n\n    /* Draft cards: the same rows as the deck list, in their own box below it, so nobody\n       reads them as part of the deck. */\n    .db__draft { border: 1px dashed var(--line-2); background: var(--surface-inset); }\n    .db__draft .db__group-head { position: static; }\n    .db__draft-note { margin: 0; padding: var(--s-2); font-size: var(--fs-tiny); color: var(--ink-3); }\n    .db__options { border-style: solid; margin-bottom: var(--s-2); }\n    .db__opt-chips { padding: 0 var(--s-2) var(--s-2); flex-wrap: wrap; align-items: center; }\n    .db__target { font-size: var(--fs-small); padding: var(--s-1) var(--s-3); }\n    .db__sigmark {\n        font-size: var(--fs-micro); text-transform: uppercase;\n        letter-spacing: var(--track-label); color: var(--ink-4);\n    }\n\n    .db__stats { border: 1px solid var(--line-1); padding: var(--s-3); }\n    .db__stat-head {\n        font-size: var(--fs-micro); text-transform: uppercase;\n        letter-spacing: var(--track-label); color: var(--ink-3);\n        margin-bottom: var(--s-2);\n    }\n    /* Not .db__bar: that is the hero toolbar above, and sharing the name merged its\n       align-items:center (zero-width empty bars), wrap, padding and border into every\n       curve column. The bar sits in its own grid row so its % height is a share of the\n       track above the label, and the peak bucket fills it exactly. */\n    .db__curve { display: flex; gap: 3px; height: 54px; }\n    .db__curvecol {\n        flex: 1 1 0; min-width: 0; height: 100%;\n        display: grid; grid-template-rows: minmax(0, 1fr) auto;\n    }\n    .db__curvecol > i { display: block; align-self: end; background: var(--accent); min-height: 1px; }\n    .db__curvecol > span { font-size: var(--fs-micro); color: var(--ink-4); text-align: center; margin-top: 2px; }\n    .db__res { display: flex; gap: var(--s-3); margin-top: var(--s-3); }\n    .db__resitem {\n        display: flex; align-items: center; gap: var(--s-1);\n        font-size: var(--fs-small); color: var(--ink-2);\n    }\n\n    /* -------------------------------------------------------------- peek --\n       Pinned to the viewport rather than tracked to the cursor: no JS, and it\n       never jumps out from under the pointer. Desktop only — a phone has no\n       hover, and the sheet would cover the list it is describing. */\n    .db__peek {\n        position: fixed; right: var(--s-4); bottom: var(--s-4);\n        width: 240px; z-index: 40; pointer-events: none;\n        box-shadow: var(--e-lift);\n    }\n    .db__peek--left { right: auto; left: var(--s-4); }\n    .db__peek img { width: 100%; display: block; border-radius: var(--r-card); }\n\n    .db__mobilebar { display: none; }\n    .db__headcount { display: none; }\n    /* Phone sheet only. Also hidden here so a window widened with the sheet open never\n       shows them on the desktop panel. */\n    .db__ov-head, .db__ov-mix { display: none; }\n\n    @media (max-width: 900px) {\n        .db__body { grid-template-columns: minmax(0, 1fr); }\n        .db__list { height: calc(100vh - 340px); }\n        .db__peek { display: none; }\n\n        /* The deck becomes a full-screen sheet over the browser. Laid over the page rather\n           than replacing it, so closing it lands back on the same spot in the card list.\n           It used to be a 76vh drawer in which the card list, a flex child that scrolled on\n           its own, was squeezed by the meter, problems, draft box and curve to about two\n           rows: a strip you scrolled one card at a time. Now the sheet is the one scroller\n           and the list is as tall as the deck. */\n        /* align-self: the desktop panel's \"start\" also applies to a fixed box, and sizes it to\n           its content instead of to the screen, so the sheet never scrolled. */\n        .db__deck {\n            position: fixed; inset: 0; z-index: var(--z-sheet); align-self: stretch;\n            max-height: none; overflow-y: auto; overscroll-behavior: contain;\n            background: var(--surface-raised); box-shadow: var(--e-sheet);\n            padding: 0 var(--s-4) calc(var(--s-6) + env(safe-area-inset-bottom, 0px));\n            transform: translateY(101%); visibility: hidden;\n            transition: transform var(--dur-2, .18s) ease, visibility 0s linear var(--dur-2, .18s);\n        }\n        .db__deck.is-open { transform: translateY(0); visibility: visible; transition: transform var(--dur-2, .18s) ease; }\n        .db__deck-list { max-height: none; overflow: visible; flex: none; }\n        .db__deck .db__group-head { position: static; }\n\n        .db__ov-head {\n            display: flex; align-items: center; justify-content: space-between; gap: var(--s-3);\n            position: sticky; top: 0; z-index: 2;\n            margin: 0 calc(-1 * var(--s-4));\n            padding: calc(var(--s-3) + env(safe-area-inset-top, 0px)) var(--s-4) var(--s-3);\n            background: var(--surface-raised); border-bottom: 1px solid var(--line-2);\n        }\n        .db__ov-count { color: var(--ink-2); font-size: var(--fs-small); white-space: nowrap; }\n        .db__ov-count strong {\n            font-family: var(--font-num); font-size: var(--num-md); color: var(--ink-1);\n            margin-right: 2px;\n        }\n        .db__ov-count.is-ok strong { color: var(--ok-ink); }\n        .db__ov-count.is-over strong { color: var(--danger-ink); }\n        .db__ov-close {\n            flex: none; min-height: 40px; padding: 0 var(--s-4);\n            background: none; border: 1px solid var(--line-3); color: var(--ink-1);\n            font: inherit; font-size: var(--fs-small); cursor: pointer;\n        }\n        /* The header carries the count now; the meter keeps its bar and its breakdown. */\n        .db__deck .db__meter-n { display: none; }\n        .db__deck .db__meter-bar { margin-top: 0; }\n\n        .db__ov-mix {\n            display: flex; flex-wrap: wrap; gap: var(--s-1) var(--s-4);\n            font-size: var(--fs-small); color: var(--ink-2);\n        }\n        .db__ov-mix strong { font-family: var(--font-num); color: var(--ink-1); }\n\n        .db__kit-toggle {\n            width: 100%; min-height: 44px; align-items: center; gap: var(--s-2);\n            border: 0; border-bottom: 1px solid var(--line-1);\n            font-family: inherit; text-align: left; cursor: pointer;\n        }\n        .db__kit-note { text-transform: none; letter-spacing: 0; color: var(--ink-3); margin-left: var(--s-1); }\n\n        /* Rows sized for a thumb: two lines (name, then aspect) and 36px steppers. */\n        .db__deck .db__drow { height: auto; min-height: 52px; padding: 0 var(--s-2); }\n        .db__deck .db__drow.is-sig { min-height: 44px; }\n        .db__ovname {\n            display: flex; flex-direction: column; justify-content: center; align-items: flex-start;\n            gap: 2px; min-height: 48px; padding: 0; margin: 0;\n            background: none; border: 0; font: inherit; text-align: left; cursor: pointer;\n        }\n        .db__ovtitle {\n            max-width: 100%; overflow: hidden; text-overflow: ellipsis; white-space: nowrap;\n            color: var(--ink-1); font-size: var(--fs-small);\n        }\n        .db__ovasp {\n            display: inline-flex; align-items: center; gap: 5px;\n            font-size: var(--fs-micro); color: var(--ink-3);\n            text-transform: uppercase; letter-spacing: var(--track-label);\n        }\n        .db__deck .db__step { width: 36px; height: 36px; font-size: var(--fs-body); }\n        .db__deck .db__n { min-width: 20px; }\n\n        /* The Ko-fi bubble sits on the deck bar and takes the taps meant for it. */\n        body:has(.db__mobilebar) [id*=\"kofi-widget\"] { display: none !important; }\n\n        .db__mobilebar {\n            display: flex; align-items: center; justify-content: space-between;\n            position: fixed; inset: auto 0 0 0; z-index: 31;\n            padding: var(--s-3) var(--s-4);\n            background: var(--surface-raised); border-top: 1px solid var(--line-2);\n            color: var(--ink-1); font: inherit; cursor: pointer;\n        }\n        .db__headcount { display: inline-flex; align-items: baseline; gap: 2px; color: var(--ink-2); white-space: nowrap; }\n        .db__headcount strong { font-family: var(--font-num); color: var(--ink-1); }\n        .db__headcount.is-ok strong { color: var(--ok-ink); }\n        .db__headcount.is-over strong { color: var(--danger-ink); }\n        .db__mobilebar strong { font-family: var(--font-num); font-size: var(--num-md); }\n        .db__mobilebar .is-ok strong { color: var(--ok-ink); }\n        .db__mobilebar .is-over strong { color: var(--danger-ink); }\n\n        .db__name { max-width: none; }\n        .db__type { display: none; }\n    }\n</style>");
	}

	private static string FaceName(IdentityFaceDto face)
	{
		string name;
		if (!face.Name.EndsWith(" (Hero)", StringComparison.OrdinalIgnoreCase))
		{
			if (!face.Name.EndsWith(" (Alter-Ego)", StringComparison.OrdinalIgnoreCase))
			{
				return face.Name;
			}
			name = face.Name;
			return name.Substring(0, name.Length - 12);
		}
		name = face.Name;
		return name.Substring(0, name.Length - 7);
	}

	private void OpenHeroCard()
	{
		heroFaceIndex = 0;
		heroCardOpen = true;
	}

	private void CloseHeroCard()
	{
		heroCardOpen = false;
	}

	private List<CatalogCardDto> OfferedOptions(CatalogHeroDto hero)
	{
		return hero.OptionalCards.Where((CatalogCardDto o) => !o.IsCustom || Custom.ShowCustom || hero.Availability == HeroAvailability.Custom || draft.Slots.GetValueOrDefault(o.Id) > 0).ToList();
	}

	private static string CustomTitle(CatalogCardDto card)
	{
		if (!string.IsNullOrEmpty(card.Creator))
		{
			return "Custom card by " + card.Creator;
		}
		return "Custom card";
	}

	private async Task LoadCustomCards()
	{
		try
		{
			showCustomCards = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "deckbuilder.customCards" }) == "on";
		}
		catch
		{
		}
	}

	private async Task ToggleCustomCards()
	{
		showCustomCards = !showCustomCards;
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "deckbuilder.customCards", showCustomCards ? "on" : "off");
		}
		catch
		{
		}
		RebuildPool();
	}

	private bool CustomAllowed(CatalogCardDto card)
	{
		if (card.IsCustom && (!Custom.ShowCustom || !showCustomCards))
		{
			return draft.Slots.ContainsKey(card.Id);
		}
		return true;
	}

	private int LimitedCount(ProductKind kind)
	{
		return limitedProducts.Count((string code) =>
		{
			GameProduct? gameProduct = GameEnvironments.Product(code);
			return (object)gameProduct != null && gameProduct.Kind == kind;
		});
	}

	private async Task LoadEnvironment()
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "deckbuilder.environment" });
			if (!string.IsNullOrEmpty(text))
			{
				string[] array = text.Split('|');
				if (Enum.TryParse<GameEnvironment>(array[0], out var result))
				{
					environment = result;
				}
				limitedProducts = ((array.Length > 1) ? (from c in array[1].Split(',', StringSplitOptions.RemoveEmptyEntries)
					where GameEnvironments.Product(c) != null
					select c).ToList() : new List<string>());
			}
		}
		catch
		{
		}
	}

	private async Task SaveEnvironment()
	{
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "deckbuilder.environment", $"{environment}|{string.Join(",", limitedProducts)}");
		}
		catch
		{
		}
	}

	private async Task EnvironmentPicked(ChangeEventArgs e)
	{
		if (Enum.TryParse<GameEnvironment>(e.Value?.ToString(), out var result))
		{
			environment = result;
			await SaveEnvironment();
			RebuildPool();
			await Revalidate();
		}
	}

	private async Task ToggleLimitedProduct(GameProduct product)
	{
		if (limitedProducts.Contains(product.Code))
		{
			limitedProducts.Remove(product.Code);
		}
		else
		{
			int num = ((product.Kind == ProductKind.Expansion) ? 3 : 4);
			if (LimitedCount(product.Kind) >= num)
			{
				Toast.ShowInfo((product.Kind == ProductKind.Expansion) ? $"A Limited Environment uses up to {num} expansions. Take one off first." : $"A Limited Environment uses up to {num} hero packs. Take one off first.");
				return;
			}
			limitedProducts.Add(product.Code);
		}
		await SaveEnvironment();
		RebuildPool();
		await Revalidate();
	}

	protected override async Task OnInitializedAsync()
	{
		await Custom.LoadAsync();
		await Custom.LoadHeroesAsync();
		await Picks.LoadAsync();
		deckSort = (await DeckSortMemory.LoadAsync<DeckSort>(JS)).GetValueOrDefault();
		await LoadEnvironment();
		await LoadCustomCards();
		if (EndeavorQuery == "1")
		{
			endeavorMode = true;
		}
		await LoadCampaignSeat();
		await LoadCatalog();
		await LoadDecks();
		Guid? deckId = DeckId;
		if (deckId.HasValue)
		{
			Guid id = deckId.GetValueOrDefault();
			if (id != Guid.Empty)
			{
				SavedDraftDto savedDraftDto = savedDecks.FirstOrDefault((SavedDraftDto d) => d.Id == id);
				if (savedDraftDto != null)
				{
					await OpenSavedCore(savedDraftDto);
				}
				return;
			}
		}
		if (!Navigation.Uri.Contains("/decks/new", StringComparison.OrdinalIgnoreCase))
		{
			return;
		}
		StartNew();
		if (!string.IsNullOrWhiteSpace(HeroQuery))
		{
			CatalogHeroDto catalogHeroDto = catalog.Heroes.FirstOrDefault((CatalogHeroDto h) => string.Equals(h.Name, HeroQuery, StringComparison.OrdinalIgnoreCase));
			if (catalogHeroDto != null)
			{
				await ChooseHero(catalogHeroDto);
			}
		}
	}

	private async Task LoadCampaignSeat()
	{
		int? campaignRunQuery = CampaignRunQuery;
		if (!campaignRunQuery.HasValue)
		{
			return;
		}
		int valueOrDefault = campaignRunQuery.GetValueOrDefault();
		campaignRunQuery = CampaignSeatQuery;
		if (!campaignRunQuery.HasValue)
		{
			return;
		}
		int seatNumber = campaignRunQuery.GetValueOrDefault();
		try
		{
			CampaignDetailDto campaignDetailDto = await Http.GetFromJsonAsync<CampaignDetailDto>($"api/campaigns/runs/{valueOrDefault}");
			campaignSeat = campaignDetailDto?.Run?.Seats.FirstOrDefault((CampaignSeatDto s) => s.SeatNumber == seatNumber);
			campaignTitle = campaignDetailDto?.Title;
			if (campaignSeat == null)
			{
				campaignSeatError = "That campaign seat could not be found, so its campaign cards aren't shown here.";
			}
		}
		catch (Exception)
		{
			campaignSeatError = "That campaign run could not be loaded, so its campaign cards and bans aren't shown here.";
		}
	}

	private string BannedLabel(string banned)
	{
		return FindByAnyId(banned)?.Name ?? banned;
	}

	private bool IsCampaignBanned(CatalogCardDto card)
	{
		return campaignSeat?.Overlay.Banned.Any((string b) => string.Equals(b, card.Name, StringComparison.OrdinalIgnoreCase) || card.AllIds.Any((string id) => string.Equals(id, b, StringComparison.OrdinalIgnoreCase))) ?? false;
	}

	private CatalogCardDto? FindByAnyId(string code)
	{
		string[] array = code.Split(',');
		foreach (string text in array)
		{
			string id = text.Trim();
			if (id.Length != 0)
			{
				if (cardsById.TryGetValue(id, out CatalogCardDto value))
				{
					return value;
				}
				CatalogCardDto catalogCardDto = catalog.Cards.FirstOrDefault((CatalogCardDto c) => c.AllIds.Contains(id, StringComparer.OrdinalIgnoreCase));
				if (catalogCardDto != null)
				{
					return catalogCardDto;
				}
			}
		}
		return null;
	}

	private string CopiesLabel(string cardId, int copies)
	{
		return (Find(cardId)?.Name ?? cardId) + ((copies > 1) ? $" ×{copies}" : "");
	}

	private async Task LoadCatalog()
	{
		catalog = await Builder.GetCatalogAsync(endeavorMode);
		endeavorNoCampaign = endeavorMode && catalog.Cards.Count == 0;
		catalogCardCount = catalog.Cards.Count;
		cardsById = (from c in catalog.Cards
			group c by c.Id).ToDictionary((IGrouping<string, CatalogCardDto> g) => g.Key, (IGrouping<string, CatalogCardDto> g) => g.First());
		RebuildPool();
	}

	private async Task ToggleEndeavor()
	{
		endeavorMode = !endeavorMode;
		await LoadCatalog();
		await Revalidate();
	}

	private async Task PickDeckSort(DeckSort sort)
	{
		deckSort = sort;
		await DeckSortMemory.SaveAsync(JS, sort);
	}

	private static IEnumerable<string> DeckAspects(SavedDraftDto deck)
	{
		if (deck.Aspects.Count <= 0)
		{
			return new string[1] { deck.Aspect };
		}
		return deck.Aspects;
	}

	private bool FitsEndeavorLibrary(SavedDraftDto deck)
	{
		if (!string.IsNullOrEmpty(deck.HeroName) && !catalog.Heroes.Any((CatalogHeroDto h) => string.Equals(h.Name, deck.HeroName, StringComparison.OrdinalIgnoreCase)))
		{
			return false;
		}
		return deck.Slots.Keys.All(cardsById.ContainsKey);
	}

	private async Task LoadDecks()
	{
		loadingDecks = true;
		savedDecks = await Builder.GetDecksAsync();
		loadingDecks = false;
	}

	private void StartNew()
	{
		draft = new DeckDraftDto();
		editingId = null;
		legality = null;
		addToDraft = false;
		heroSearch = "";
		heroEditing = false;
		importSkipped = null;
		heroPrecons = new List<BuilderPreconDto>();
		view = View.PickHero;
	}

	private RenderFragment HeroTile(CatalogHeroDto hero)
	{
		if (!heroEditing || endeavorMode)
		{
			return (RenderTreeBuilder __builder2) =>
			{
				__builder2.OpenElement(938, "button");
				__builder2.AddAttribute(939, "class", "db__hero");
				__builder2.AddAttribute(940, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ChooseHero(hero)));
				__builder2.AddAttribute(941, "onmouseover", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					heroHover = hero;
				}));
				__builder2.AddAttribute(942, "onmouseout", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					heroHover = null;
				}));
				__builder2.AddAttribute(943, "onfocus", EventCallback.Factory.Create<FocusEventArgs>(this, () =>
				{
					heroHover = hero;
				}));
				__builder2.AddAttribute(944, "onblur", EventCallback.Factory.Create<FocusEventArgs>(this, () =>
				{
					heroHover = null;
				}));
				__builder2.SetKey(hero.Name);
				if (!string.IsNullOrEmpty(hero.ImageUrl))
				{
					__builder2.OpenElement(945, "img");
					__builder2.AddAttribute(946, "src", hero.ImageUrl);
					__builder2.AddAttribute(947, "alt");
					__builder2.AddAttribute(948, "loading", "lazy");
					__builder2.CloseElement();
				}
				__builder2.OpenElement(949, "span");
				__builder2.AddAttribute(950, "class", "db__hero-name");
				if (Picks.IsFavorite(hero.Name))
				{
					__builder2.OpenComponent<Glyph>(951);
					__builder2.AddComponentParameter(952, "Name", "star");
					__builder2.AddComponentParameter(953, "Size", RuntimeHelpers.TypeCheck(12));
					__builder2.AddComponentParameter(954, "Class", "hero-picks__star");
					__builder2.AddComponentParameter(955, "Title", "Favorite");
					__builder2.CloseComponent();
				}
				__builder2.AddContent(956, hero.Name);
				__builder2.CloseElement();
				if (hero.Availability == HeroAvailability.Custom)
				{
					string text = CreatorCatalog.HeroCreator(hero.Name);
					if (text != null)
					{
						__builder2.OpenElement(957, "span");
						__builder2.AddAttribute(958, "class", "db__hero-by");
						__builder2.AddContent(959, "by ");
						__builder2.AddContent(960, text);
						__builder2.CloseElement();
					}
				}
				__builder2.CloseElement();
			};
		}
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(924, "div");
			__builder2.AddAttribute(925, "class", "db__hero db__hero--edit " + (Picks.IsHidden(hero.Name) ? "is-hidden" : ""));
			__builder2.SetKey(hero.Name);
			if (!string.IsNullOrEmpty(hero.ImageUrl))
			{
				__builder2.OpenElement(926, "img");
				__builder2.AddAttribute(927, "src", hero.ImageUrl);
				__builder2.AddAttribute(928, "alt");
				__builder2.AddAttribute(929, "loading", "lazy");
				__builder2.CloseElement();
			}
			__builder2.OpenElement(930, "span");
			__builder2.AddAttribute(931, "class", "db__hero-name");
			__builder2.AddContent(932, hero.Name);
			__builder2.CloseElement();
			__builder2.AddMarkupContent(933, "\n              ");
			__builder2.OpenComponent<HeroPickMarks>(934);
			__builder2.AddComponentParameter(935, "Hero", RuntimeHelpers.TypeCheck(hero.Name));
			__builder2.AddComponentParameter(936, "OnChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StateHasChanged)));
			__builder2.CloseComponent();
			__builder2.CloseElement();
			__builder2.AddMarkupContent(937, "\n");
		};
	}

	private string PreconLabel(BuilderPreconDto precon)
	{
		if (heroPrecons.Count != 1 && precon.Aspects.Count != 0)
		{
			return "Use the " + string.Join(" and ", precon.Aspects) + " precon";
		}
		return "Use the precon";
	}

	private async Task StartFromPrecon(BuilderPreconDto precon)
	{
		draft.Aspect = precon.Draft.Aspect;
		draft.Aspects = new List<string>(precon.Draft.Aspects);
		draft.Slots = new Dictionary<string, int>(precon.Draft.Slots);
		RecomputeSignature();
		RebuildPool();
		await Revalidate();
	}

	private void ToggleImport()
	{
		importOpen = !importOpen;
		importError = null;
		importInput = "";
	}

	private async Task ImportDeck()
	{
		importError = null;
		if (PastedDeckList.LooksLikeList(importInput))
		{
			await ImportPastedList();
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(importInput, out var deckId))
		{
			importError = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";
			return;
		}
		importing = true;
		BuilderImportDto builderImportDto = await Builder.ImportAsync(deckId);
		importing = false;
		if (builderImportDto.Draft == null)
		{
			importError = builderImportDto.Error ?? "That deck couldn't be imported.";
			return;
		}
		draft = builderImportDto.Draft;
		editingId = null;
		legality = null;
		importSkipped = builderImportDto.Skipped;
		importSource = builderImportDto.SourceName;
		importOpen = false;
		importInput = "";
		RecomputeSignature();
		RebuildPool();
		view = View.Build;
		Toast.ShowSuccess("Imported " + draft.Name + ". Save it to add it to your decks.");
		await Revalidate();
	}

	private async Task ImportPastedList()
	{
		PastedDeckList.Result pasted = PastedDeckList.Parse(importInput, catalog);
		if (pasted.Slots.Count == 0)
		{
			importError = ((pasted.Skipped.Count > 0) ? ("None of those cards are in this app's card pool (" + string.Join(", ", from s in pasted.Skipped.Take(5)
				select s.Name) + ").") : "That doesn't look like a deck. Paste a link, a deck ID, or cards as \"3x Card Name\", one per line.");
			return;
		}
		CatalogHeroDto catalogHeroDto = catalog.Heroes.FirstOrDefault((CatalogHeroDto h) => string.Equals(h.Name, pasted.HeroName, StringComparison.OrdinalIgnoreCase));
		draft = new DeckDraftDto
		{
			HeroName = (catalogHeroDto?.Name ?? ""),
			Aspect = (pasted.Aspects.FirstOrDefault() ?? ""),
			Aspects = pasted.Aspects.ToList(),
			Name = (pasted.Name ?? ((catalogHeroDto != null) ? (catalogHeroDto.Name + " deck") : "")),
			Slots = new Dictionary<string, int>(pasted.Slots)
		};
		editingId = null;
		legality = null;
		importSkipped = ((pasted.Skipped.Count > 0) ? pasted.Skipped : null);
		importSource = "the pasted list";
		importOpen = false;
		importInput = "";
		if (catalogHeroDto == null)
		{
			heroSearch = "";
			view = View.PickHero;
			Toast.ShowSuccess($"Read {draft.Slots.Values.Sum()} cards. Choose the hero for this deck.");
		}
		else
		{
			RecomputeSignature();
			RebuildPool();
			view = View.Build;
			Toast.ShowSuccess("Imported " + draft.Name + ". Save it to add it to your decks.");
			await Revalidate();
		}
	}

	private void BackToList()
	{
		view = View.List;
		deckOpen = false;
		hover = null;
	}

	private void ChangeHero()
	{
		heroSearch = "";
		heroCardOpen = false;
		view = View.PickHero;
	}

	private async Task ChooseHero(CatalogHeroDto hero)
	{
		heroHover = null;
		heroFaceIndex = 0;
		draft.HeroName = hero.Name;
		if (string.IsNullOrWhiteSpace(draft.Name))
		{
			draft.Name = hero.Name + " deck";
		}
		RecomputeSignature();
		RebuildPool();
		view = View.Build;
		await Revalidate();
		Guid? guid = editingId;
		List<BuilderPreconDto> list = ((guid.HasValue || draft.Slots.Count != 0) ? new List<BuilderPreconDto>() : (await Builder.GetPreconsAsync(hero.Name)));
		heroPrecons = list;
	}

	private bool IsChosenAspect(string aspect)
	{
		return draft.ChosenAspects.Any((string a) => a.Equals(aspect, StringComparison.OrdinalIgnoreCase));
	}

	private async Task ToggleAspect(string aspect)
	{
		List<string> list = draft.ChosenAspects;
		string text = AspectKey(list);
		if (IsChosenAspect(aspect))
		{
			if (AspectsWanted <= 1)
			{
				return;
			}
			list.RemoveAll((string a) => a.Equals(aspect, StringComparison.OrdinalIgnoreCase));
		}
		else if (AspectsWanted <= 1)
		{
			list = new List<string> { aspect };
		}
		else
		{
			if (list.Count >= AspectsWanted)
			{
				list.RemoveAt(0);
			}
			list.Add(aspect);
		}
		draft.Aspects = list;
		draft.Aspect = list.FirstOrDefault() ?? "";
		List<string> aspects = HeroDeckRules.EffectiveAspects(draft.HeroName, list, draft.Slots.Keys).ToList();
		if (_aspectStashDeck != draft)
		{
			_aspectStash.Clear();
			_aspectStashDeck = draft;
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		Dictionary<string, int> dictionary2 = new Dictionary<string, int>();
		foreach (string item in draft.Slots.Keys.ToList())
		{
			CatalogCardDto catalogCardDto = Find(item);
			if (catalogCardDto != null && !HeroDeckRules.IsEligible(draft.HeroName, aspects, catalogCardDto))
			{
				dictionary[item] = draft.Slots[item];
				draft.Slots.Remove(item);
			}
		}
		foreach (string item2 in draft.DraftSlots.Keys.ToList())
		{
			CatalogCardDto catalogCardDto2 = Find(item2);
			if (catalogCardDto2 != null && !HeroDeckRules.IsEligible(draft.HeroName, aspects, catalogCardDto2))
			{
				dictionary2[item2] = draft.DraftSlots[item2];
				draft.DraftSlots.Remove(item2);
			}
		}
		if (dictionary.Count > 0 || dictionary2.Count > 0)
		{
			_aspectStash[text] = (dictionary, dictionary2);
		}
		int num = 0;
		if (_aspectStash.Remove(AspectKey(list), out (Dictionary<string, int>, Dictionary<string, int>) value))
		{
			string key;
			int value2;
			foreach (KeyValuePair<string, int> item3 in value.Item1)
			{
				item3.Deconstruct(out key, out value2);
				string text2 = key;
				int num2 = value2;
				CatalogCardDto catalogCardDto3 = Find(text2);
				if (catalogCardDto3 != null && HeroDeckRules.IsEligible(draft.HeroName, aspects, catalogCardDto3) && !draft.Slots.ContainsKey(text2))
				{
					draft.Slots[text2] = num2;
					num += num2;
				}
			}
			foreach (KeyValuePair<string, int> item4 in value.Item2)
			{
				item4.Deconstruct(out key, out value2);
				string text3 = key;
				int value3 = value2;
				CatalogCardDto catalogCardDto4 = Find(text3);
				if (catalogCardDto4 != null && HeroDeckRules.IsEligible(draft.HeroName, aspects, catalogCardDto4) && !draft.DraftSlots.ContainsKey(text3))
				{
					draft.DraftSlots[text3] = value3;
				}
			}
		}
		int num3 = dictionary.Values.Sum();
		if (num3 > 0 && num > 0)
		{
			Toast.ShowInfo($"Took out {num3} {Cards(num3)} that need {text.Replace("|", " or ")} and put back {num} you had with {string.Join(" and ", list)}.");
		}
		else if (num3 > 0)
		{
			Toast.ShowInfo($"Took out {num3} {Cards(num3)} that need {text.Replace("|", " or ")}. Pick it again to put them back.");
		}
		else if (num > 0)
		{
			Toast.ShowInfo($"Put back {num} {Cards(num)} you had with {string.Join(" and ", list)}.");
		}
		RebuildPool();
		await Revalidate();
	}

	private static string AspectKey(IEnumerable<string> aspects)
	{
		return string.Join("|", aspects.OrderBy((string a) => a, StringComparer.OrdinalIgnoreCase));
	}

	private static string Cards(int n)
	{
		if (n != 1)
		{
			return "cards";
		}
		return "card";
	}

	private void RecomputeSignature()
	{
		signatureCounted = (from c in HeroKitOptions.Kit(SelectedHero, draft.Slots)
			where !c.IsPermanent
			select c).Sum((CatalogCardDto c) => Math.Max(1, c.SignatureQuantity));
	}

	private async Task OpenSaved(SavedDraftDto deck)
	{
		await OpenSavedCore(deck);
	}

	private void OpenPage(SavedDraftDto deck)
	{
		Navigation.NavigateTo($"/decks/view/{deck.Id}");
	}

	private async Task CopyShareLink(SavedDraftDto deck)
	{
		if (string.IsNullOrEmpty(deck.ShareCode))
		{
			return;
		}
		string url = Navigation.ToAbsoluteUri("/d/" + deck.ShareCode).ToString();
		try
		{
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", url);
			Toast.ShowSuccess("Share link copied.");
		}
		catch (Exception)
		{
			Toast.ShowInfo(url);
		}
	}

	private async Task DeleteDeck(SavedDraftDto deck)
	{
		if (deleteArmed != deck.Id)
		{
			deleteArmed = deck.Id;
			return;
		}
		deleteArmed = null;
		if (await Builder.DeleteAsync(deck.Id))
		{
			savedDecks.Remove(deck);
			Toast.ShowSuccess("Deleted " + deck.Name + ".");
		}
		else
		{
			Toast.ShowError("Could not delete " + deck.Name + ". Try again?");
			await LoadDecks();
		}
	}

	private async Task OpenSavedCore(SavedDraftDto deck)
	{
		importSkipped = null;
		editingId = deck.Id;
		draft = new DeckDraftDto
		{
			HeroName = deck.HeroName,
			Aspect = deck.Aspect,
			Aspects = new List<string>(deck.Aspects),
			Name = deck.Name,
			Slots = new Dictionary<string, int>(deck.Slots),
			DraftSlots = new Dictionary<string, int>(deck.DraftSlots ?? new Dictionary<string, int>())
		};
		addToDraft = false;
		if (!endeavorMode && cardsById.Count > 0)
		{
			List<string> list = draft.Slots.Keys.Where((string id) => FindByAnyId(id) == null && !HeroKitOptions.IsOptional(SelectedHero, id)).ToList();
			foreach (string item in list)
			{
				draft.Slots.Remove(item);
			}
			foreach (string item2 in draft.DraftSlots.Keys.Where((string id) => FindByAnyId(id) == null).ToList())
			{
				draft.DraftSlots.Remove(item2);
			}
			if (list.Count > 0)
			{
				Toast.ShowWarning((list.Count == 1) ? "1 card in this deck isn't available to build with (usually: not released yet) and was left out. Save to keep the change." : $"{list.Count} cards in this deck aren't available to build with (usually: not released yet) and were left out. Save to keep the change.");
			}
		}
		RecomputeSignature();
		RebuildPool();
		view = View.Build;
		await Revalidate();
	}

	private CatalogCardDto? Find(string cardId)
	{
		if (!cardsById.TryGetValue(cardId, out CatalogCardDto value))
		{
			return null;
		}
		return value;
	}

	private int Copies(CatalogCardDto card)
	{
		return draft.Slots.GetValueOrDefault(card.Id);
	}

	private async Task Add(CatalogCardDto card)
	{
		int num = card.CopyLimit;
		bool flag = num > 1 && ShinobiPaths.HasLastRonin(draft.Slots.Keys);
		if (flag)
		{
			num = 1;
		}
		int num2 = Copies(card);
		if (num2 >= num)
		{
			IToastService toast = Toast;
			string message;
			if (flag)
			{
				message = "The Last Rōnin allows 1 copy of any card.";
			}
			else
			{
				message = (card.IsUnique ? (card.Name + " is unique: one copy per deck.") : $"{card.Name} is Max {num} per deck.");
			}
			toast.ShowInfo(message);
		}
		else
		{
			draft.Slots[card.Id] = num2 + 1;
			PathChanged(card);
			await Revalidate();
		}
	}

	private Task Press(CatalogCardDto card, PointerEventArgs e)
	{
		return _peek.BeginPress(string.IsNullOrEmpty(card.ImageUrl) ? null : card.ImageUrl, card.Name, CardShape.IsWide(card.Type), e.PointerType);
	}

	private Task TapAdd(CatalogCardDto card)
	{
		if (!_peek.Pinned)
		{
			return Add(card);
		}
		return Task.CompletedTask;
	}

	private Task TapRemove(CatalogCardDto card)
	{
		if (!_peek.Pinned)
		{
			return Remove(card);
		}
		return Task.CompletedTask;
	}

	private void TapAddDraft(CatalogCardDto card)
	{
		if (!_peek.Pinned)
		{
			AddDraft(card);
		}
	}

	private void TapRemoveDraft(CatalogCardDto card)
	{
		if (!_peek.Pinned)
		{
			RemoveDraft(card);
		}
	}

	private Task TapAddHere(CatalogCardDto card)
	{
		if (!addToDraft)
		{
			return TapAdd(card);
		}
		TapAddDraft(card);
		return Task.CompletedTask;
	}

	private Task TapRemoveHere(CatalogCardDto card)
	{
		if (!addToDraft)
		{
			return TapRemove(card);
		}
		TapRemoveDraft(card);
		return Task.CompletedTask;
	}

	private int BrowserCopies(CatalogCardDto card)
	{
		if (!addToDraft)
		{
			return Copies(card);
		}
		return DraftCopiesOf(card);
	}

	private int DraftCopiesOf(CatalogCardDto card)
	{
		return draft.DraftSlots.GetValueOrDefault(card.Id);
	}

	private void AddDraft(CatalogCardDto card)
	{
		int copyLimit = card.CopyLimit;
		int num = DraftCopiesOf(card);
		if (num >= copyLimit)
		{
			Toast.ShowInfo(card.IsUnique ? (card.Name + " is unique, so one copy in the draft cards.") : $"{card.Name} is Max {copyLimit} per deck, so {copyLimit} in the draft cards.");
		}
		else if (DraftCopies >= 15)
		{
			Toast.ShowInfo($"A deck keeps up to {15} draft cards. Take one out first.");
		}
		else
		{
			draft.DraftSlots[card.Id] = num + 1;
		}
	}

	private void RemoveDraft(CatalogCardDto card)
	{
		int num = DraftCopiesOf(card);
		if (num <= 1)
		{
			draft.DraftSlots.Remove(card.Id);
		}
		else
		{
			draft.DraftSlots[card.Id] = num - 1;
		}
	}

	private async Task CopyDeck(SavedDraftDto deck)
	{
		if (!copyingId.HasValue)
		{
			copyingId = deck.Id;
			SavedDraftDto savedDraftDto = await Builder.CopyAsync(deck.Id);
			copyingId = null;
			if (savedDraftDto == null)
			{
				Toast.ShowError("Couldn't copy " + deck.Name + ". Try again?");
				return;
			}
			savedDecks.Insert(0, savedDraftDto);
			Toast.ShowSuccess("Made " + savedDraftDto.Name + ". You're editing the copy.");
			await OpenSavedCore(savedDraftDto);
		}
	}

	private async Task ChooseOption(CatalogHeroDto hero, string kitId, string? optionalId)
	{
		HeroKitOptions.ChooseFor(hero, draft.Slots, kitId, optionalId);
		RecomputeSignature();
		await Revalidate();
	}

	private async Task ToggleAddOn(CatalogHeroDto hero, string optionalId, bool on)
	{
		HeroKitOptions.SetAddOn(hero, draft.Slots, optionalId, on);
		RecomputeSignature();
		await Revalidate();
	}

	private async Task Remove(CatalogCardDto card)
	{
		int num = Copies(card);
		if (num <= 1)
		{
			draft.Slots.Remove(card.Id);
		}
		else
		{
			draft.Slots[card.Id] = num - 1;
		}
		PathChanged(card);
		await Revalidate();
	}

	private async Task Revalidate()
	{
		validateCts?.Cancel();
		CancellationTokenSource cts = (validateCts = new CancellationTokenSource());
		StateHasChanged();
		try
		{
			await Task.Delay(250, cts.Token);
			draft.Environment = environment;
			draft.LimitedProducts = new List<string>(limitedProducts);
			DeckLegalityDto deckLegalityDto = await Builder.ValidateAsync(draft, endeavorMode);
			if (!cts.IsCancellationRequested)
			{
				legality = deckLegalityDto;
				if (deckLegalityDto != null)
				{
					minSize = deckLegalityDto.MinDeckSize;
				}
				StateHasChanged();
			}
		}
		catch (TaskCanceledException)
		{
		}
	}

	private async Task Save()
	{
		await SaveCore();
	}

	private async Task SaveAndOpenPage()
	{
		if (await SaveCore())
		{
			Guid? guid = editingId;
			if (guid.HasValue)
			{
				Guid valueOrDefault = guid.GetValueOrDefault();
				Navigation.NavigateTo($"/decks/view/{valueOrDefault}");
			}
		}
	}

	private async Task<bool> SaveCore()
	{
		if (string.IsNullOrWhiteSpace(draft.HeroName))
		{
			Toast.ShowError("Choose a hero first.");
			return false;
		}
		saving = true;
		SavedDraftDto savedDraftDto = await Builder.SaveAsync(editingId, draft);
		saving = false;
		if (savedDraftDto == null)
		{
			Toast.ShowError("Could not save the deck.");
			return false;
		}
		editingId = savedDraftDto.Id;
		Toast.ShowSuccess("Saved " + savedDraftDto.Name + ".");
		string safeReturnUrl = SafeReturnUrl;
		if (safeReturnUrl != null)
		{
			Navigation.NavigateTo($"{safeReturnUrl}{(char)(safeReturnUrl.Contains('?') ? 38 : 63)}deck={savedDraftDto.DeckRef}");
			return true;
		}
		await LoadDecks();
		return true;
	}

	private void SetAspectFilter(string source)
	{
		aspectFilter = source;
		RebuildVisible();
	}

	private void SetType(string type)
	{
		typeFilter = type;
		RebuildVisible();
	}

	private static string TypeLabel(string type)
	{
		if (!(type == "Player Side Scheme"))
		{
			return type;
		}
		return "PSS";
	}

	private void SetCost(int cost)
	{
		costFilter = cost;
		RebuildVisible();
	}

	private static string PackOf(CatalogCardDto c)
	{
		if (!string.IsNullOrWhiteSpace(c.CustomPack))
		{
			return c.CustomPack;
		}
		return "Other custom";
	}

	private static string PackLabel(string pack)
	{
		if (pack == null || pack.Length != 0)
		{
			if (pack == "\u0001official")
			{
				return "Official";
			}
			return ShortPackName(pack);
		}
		return "All packs";
	}

	private static string ShortPackName(string pack)
	{
		string text = pack.Trim();
		string[] array = new string[4] { " Custom Aspect Cards Expansion Pack", " Aspect Cards Expansion Pack", " player cards", " Aspect" };
		foreach (string text2 in array)
		{
			if (text.EndsWith(text2, StringComparison.OrdinalIgnoreCase) && text.Length > text2.Length)
			{
				string text3 = text;
				int length = text2.Length;
				text = text3.Substring(0, text3.Length - length);
			}
		}
		if (text.StartsWith("Custom ", StringComparison.OrdinalIgnoreCase) && text.Length > 7)
		{
			string text3 = text;
			text = text3.Substring(7, text3.Length - 7);
		}
		return text;
	}

	private void SetPack(string pack)
	{
		packFilter = pack;
		RebuildVisible();
	}

	private void OnSearch(ChangeEventArgs e)
	{
		search = e.Value?.ToString() ?? "";
		RebuildVisible();
	}

	private bool HeroMatches(CatalogHeroDto h)
	{
		if (string.IsNullOrWhiteSpace(heroSearch) || h.Name.Contains(heroSearch, StringComparison.OrdinalIgnoreCase) || h.AlterEgo.Contains(heroSearch, StringComparison.OrdinalIgnoreCase))
		{
			if (heroFavoritesOnly && !endeavorMode)
			{
				return Picks.IsFavorite(h.Name);
			}
			return true;
		}
		return false;
	}

	private void RebuildPool()
	{
		List<string> aspects = EffectiveAspects;
		HashSet<string> allowed = AllowedProducts;
		pool = ((aspects.Count == 0) ? new List<CatalogCardDto>() : catalog.Cards.Where((CatalogCardDto c) =>
		{
			if (HeroDeckRules.IsEligible(draft.HeroName, aspects, c) && !IsCampaignBanned(c) && CustomAllowed(c) && ShinobiPaths.Offered(c, draft.Slots.Keys) && DeckCardMatching.TeamUpAllows(c, SelectedHero) && GameEnvironments.Allows(allowed, c.Products))
			{
				int? num = HeroRule?.MaxPrintedCost;
				if (num.HasValue)
				{
					int valueOrDefault = num.GetValueOrDefault();
					if (c.Cost > valueOrDefault)
					{
						goto IL_00eb;
					}
				}
				Func<CatalogCardDto, bool> func = HeroRule?.Forbids;
				if (func != null)
				{
					return !func(c);
				}
				return true;
			}
			goto IL_00eb;
			IL_00eb:
			return false;
		}).ToList());
		aspectFilter = "All";
		filterKey = "";
		RebuildVisible();
	}

	private void PathChanged(CatalogCardDto card)
	{
		if (ShinobiPaths.IsPath(card.Id))
		{
			string value = aspectFilter;
			RebuildPool();
			if (AspectFilters.Contains(value, StringComparer.OrdinalIgnoreCase))
			{
				SetAspectFilter(value);
			}
		}
	}

	private void RebuildVisible()
	{
		if (packFilter != "" && packFilter != "\u0001official" && !pool.Any((CatalogCardDto c) => c.IsCustom && PackOf(c) == packFilter))
		{
			packFilter = "";
		}
		string text = $"{string.Join("+", EffectiveAspects)}|{aspectFilter}|{typeFilter}|{costFilter}|{packFilter}|{search}";
		if (text == filterKey)
		{
			return;
		}
		filterKey = text;
		visible = (from c in pool
			where aspectFilter == "All" || c.Aspect.Equals(aspectFilter, StringComparison.OrdinalIgnoreCase)
			where typeFilter == "All" || c.Type.Equals(typeFilter, StringComparison.OrdinalIgnoreCase)
			where costFilter < 0 || ((costFilter != 5) ? (c.Cost == costFilter) : (c.Cost >= 5))
			where packFilter == "" || ((!(packFilter == "\u0001official")) ? (c.IsCustom && PackOf(c) == packFilter) : (!c.IsCustom))
			where string.IsNullOrWhiteSpace(search) || c.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || c.Traits.Any((string t) => t.Contains(search, StringComparison.OrdinalIgnoreCase)) || c.Text.Contains(search, StringComparison.OrdinalIgnoreCase)
			select c).OrderBy((CatalogCardDto c) => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
	}

	protected override void OnParametersSet()
	{
		RebuildVisible();
	}

	private void PinCard(CatalogCardDto card)
	{
		if (!string.IsNullOrEmpty(card.ImageUrl))
		{
			_peek.Pin(card.ImageUrl, card.Name, CardShape.IsWide(card.Type));
		}
	}

	private void CloseDeckSheet()
	{
		deckOpen = false;
	}

	private static int TypeOrder(string type)
	{
		return type switch
		{
			"Ally" => 0,
			"Event" => 1,
			"Player Side Scheme" => 2,
			"Path" => -1,
			"Support" => 3,
			"Upgrade" => 4,
			"Resource" => 5,
			_ => 6,
		};
	}

	private int CurveHeight(string bucket)
	{
		if (legality == null || legality.CostCurve.Count == 0)
		{
			return 0;
		}
		int num = legality.CostCurve.Values.Max();
		if (num <= 0)
		{
			return 0;
		}
		return legality.CostCurve.GetValueOrDefault(bucket) * 100 / num;
	}

	private static string AspectClass(string? aspect)
	{
		return aspect?.ToLowerInvariant() switch
		{
			"aggression" => "is-aggression",
			"justice" => "is-justice",
			"leadership" => "is-leadership",
			"protection" => "is-protection",
			"pool" => "is-pool",
			"determination" => "is-determination",
			"venomized" => "is-venomized",
			_ => "is-basic",
		};
	}

	private static string ResClass(string symbol)
	{
		return symbol?.ToLowerInvariant() switch
		{
			"physical" => "glyph--physical",
			"mental" => "glyph--mental",
			"energy" => "glyph--energy",
			_ => "glyph--wild",
		};
	}

	public void Dispose()
	{
		validateCts?.Cancel();
		_peek.EndPress();
	}
}
