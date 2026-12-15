using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components;

public class DeckBrowser : ComponentBase
{
	private string activeTab = "browse";

	private List<SharedDeck> displayedDecks = new List<SharedDeck>();

	private bool isLoading;

	private bool showShareModal;

	private DeckSearchCriteria searchCriteria = new DeckSearchCriteria();

	private DeckShareRequest shareRequest = new DeckShareRequest
	{
		AuthorId = "current-user",
		AuthorName = "Current User",
		Difficulty = DeckDifficulty.Intermediate,
		IsPublic = true
	};

	private string tagsInput = "";

	private string heroFilter = "";

	private string aspectFilter = "";

	private string? difficultyFilter;

	private DeckSortOption sortBy;

	private List<string> availableHeroes = new List<string>
	{
		"Spider-Man", "Iron Man", "Captain America", "Black Panther", "She-Hulk", "Captain Marvel", "Thor", "Black Widow", "Doctor Strange", "Hulk",
		"Hawkeye", "Ant-Man", "Wasp", "Quicksilver", "Scarlet Witch", "Ms. Marvel", "Spider-Woman", "Groot", "Rocket Raccoon", "Star-Lord"
	};

	[Parameter]
	public EventCallback<SharedDeck> OnDeckSelected { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private DeckSharingService DeckSharingService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "deck-browser");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "browser-header");
		__builder.AddMarkupContent(4, "<h2><i class=\"fas fa-layer-group\"></i> Community Decks</h2>\n        ");
		__builder.OpenElement(5, "button");
		__builder.AddAttribute(6, "class", "btn-share-deck");
		__builder.AddAttribute(7, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ShowShareModal));
		__builder.AddMarkupContent(8, "<i class=\"fas fa-share-alt\"></i> Share Your Deck\n        ");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(9, "\n\n    ");
		__builder.OpenElement(10, "div");
		__builder.AddAttribute(11, "class", "browser-controls");
		__builder.OpenElement(12, "div");
		__builder.AddAttribute(13, "class", "search-bar");
		__builder.AddMarkupContent(14, "<i class=\"fas fa-search\"></i>\n            ");
		__builder.OpenElement(15, "input");
		__builder.AddAttribute(16, "type", "text");
		__builder.AddAttribute(17, "placeholder", "Search decks...");
		__builder.AddAttribute(18, "onkeyup", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)OnSearchKeyUp));
		__builder.AddAttribute(19, "value", BindConverter.FormatValue(searchCriteria.SearchTerm));
		__builder.AddAttribute(20, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			searchCriteria.SearchTerm = __value;
		}, searchCriteria.SearchTerm));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(21, "\n\n        ");
		__builder.OpenElement(22, "div");
		__builder.AddAttribute(23, "class", "filters");
		__builder.OpenElement(24, "select");
		__builder.AddAttribute(25, "value", BindConverter.FormatValue(heroFilter));
		__builder.AddAttribute(26, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
		{
			heroFilter = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
		}, heroFilter), heroFilter));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(27, "option");
		__builder.AddAttribute(28, "value");
		__builder.AddContent(29, "All Heroes");
		__builder.CloseElement();
		foreach (string availableHero in availableHeroes)
		{
			__builder.OpenElement(30, "option");
			__builder.AddAttribute(31, "value", availableHero);
			__builder.AddContent(32, availableHero);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(33, "\n\n            ");
		__builder.OpenElement(34, "select");
		__builder.AddAttribute(35, "value", BindConverter.FormatValue(aspectFilter));
		__builder.AddAttribute(36, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
		{
			aspectFilter = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
		}, aspectFilter), aspectFilter));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(37, "option");
		__builder.AddAttribute(38, "value");
		__builder.AddContent(39, "All Aspects");
		__builder.CloseElement();
		__builder.AddMarkupContent(40, "\n                ");
		__builder.OpenElement(41, "option");
		__builder.AddAttribute(42, "value", "Aggression");
		__builder.AddContent(43, "Aggression");
		__builder.CloseElement();
		__builder.AddMarkupContent(44, "\n                ");
		__builder.OpenElement(45, "option");
		__builder.AddAttribute(46, "value", "Justice");
		__builder.AddContent(47, "Justice");
		__builder.CloseElement();
		__builder.AddMarkupContent(48, "\n                ");
		__builder.OpenElement(49, "option");
		__builder.AddAttribute(50, "value", "Leadership");
		__builder.AddContent(51, "Leadership");
		__builder.CloseElement();
		__builder.AddMarkupContent(52, "\n                ");
		__builder.OpenElement(53, "option");
		__builder.AddAttribute(54, "value", "Protection");
		__builder.AddContent(55, "Protection");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(56, "\n\n            ");
		__builder.OpenElement(57, "select");
		__builder.AddAttribute(58, "value", BindConverter.FormatValue(difficultyFilter));
		__builder.AddAttribute(59, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
		{
			difficultyFilter = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplyFilters);
		}, difficultyFilter), difficultyFilter));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(60, "option");
		__builder.AddAttribute(61, "value");
		__builder.AddContent(62, "All Difficulties");
		__builder.CloseElement();
		__builder.AddMarkupContent(63, "\n                ");
		__builder.OpenElement(64, "option");
		__builder.AddAttribute(65, "value", DeckDifficulty.Beginner);
		__builder.AddContent(66, "Beginner");
		__builder.CloseElement();
		__builder.AddMarkupContent(67, "\n                ");
		__builder.OpenElement(68, "option");
		__builder.AddAttribute(69, "value", DeckDifficulty.Intermediate);
		__builder.AddContent(70, "Intermediate");
		__builder.CloseElement();
		__builder.AddMarkupContent(71, "\n                ");
		__builder.OpenElement(72, "option");
		__builder.AddAttribute(73, "value", DeckDifficulty.Advanced);
		__builder.AddContent(74, "Advanced");
		__builder.CloseElement();
		__builder.AddMarkupContent(75, "\n                ");
		__builder.OpenElement(76, "option");
		__builder.AddAttribute(77, "value", DeckDifficulty.Expert);
		__builder.AddContent(78, "Expert");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(79, "\n\n            ");
		__builder.OpenElement(80, "select");
		__builder.AddAttribute(81, "value", BindConverter.FormatValue(sortBy));
		__builder.AddAttribute(82, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((DeckSortOption __value) =>
		{
			sortBy = __value;
			return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)ApplySort);
		}, sortBy), sortBy));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(83, "option");
		__builder.AddAttribute(84, "value", DeckSortOption.Newest);
		__builder.AddContent(85, "Newest");
		__builder.CloseElement();
		__builder.AddMarkupContent(86, "\n                ");
		__builder.OpenElement(87, "option");
		__builder.AddAttribute(88, "value", DeckSortOption.Trending);
		__builder.AddContent(89, "Trending");
		__builder.CloseElement();
		__builder.AddMarkupContent(90, "\n                ");
		__builder.OpenElement(91, "option");
		__builder.AddAttribute(92, "value", DeckSortOption.HighestRated);
		__builder.AddContent(93, "Highest Rated");
		__builder.CloseElement();
		__builder.AddMarkupContent(94, "\n                ");
		__builder.OpenElement(95, "option");
		__builder.AddAttribute(96, "value", DeckSortOption.MostViewed);
		__builder.AddContent(97, "Most Viewed");
		__builder.CloseElement();
		__builder.AddMarkupContent(98, "\n                ");
		__builder.OpenElement(99, "option");
		__builder.AddAttribute(100, "value", DeckSortOption.MostFavorited);
		__builder.AddContent(101, "Most Favorited");
		__builder.CloseElement();
		__builder.AddMarkupContent(102, "\n                ");
		__builder.OpenElement(103, "option");
		__builder.AddAttribute(104, "value", DeckSortOption.MostCloned);
		__builder.AddContent(105, "Most Cloned");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(106, "\n\n    ");
		__builder.OpenElement(107, "div");
		__builder.AddAttribute(108, "class", "browser-tabs");
		__builder.OpenElement(109, "button");
		__builder.AddAttribute(110, "class", "tab " + ((activeTab == "browse") ? "active" : ""));
		__builder.AddAttribute(111, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			SetTab("browse");
		}));
		__builder.AddMarkupContent(112, "<i class=\"fas fa-compass\"></i> Browse\n        ");
		__builder.CloseElement();
		__builder.AddMarkupContent(113, "\n        ");
		__builder.OpenElement(114, "button");
		__builder.AddAttribute(115, "class", "tab " + ((activeTab == "trending") ? "active" : ""));
		__builder.AddAttribute(116, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			SetTab("trending");
		}));
		__builder.AddMarkupContent(117, "<i class=\"fas fa-fire\"></i> Trending\n        ");
		__builder.CloseElement();
		__builder.AddMarkupContent(118, "\n        ");
		__builder.OpenElement(119, "button");
		__builder.AddAttribute(120, "class", "tab " + ((activeTab == "top-rated") ? "active" : ""));
		__builder.AddAttribute(121, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			SetTab("top-rated");
		}));
		__builder.AddMarkupContent(122, "<i class=\"fas fa-star\"></i> Top Rated\n        ");
		__builder.CloseElement();
		__builder.AddMarkupContent(123, "\n        ");
		__builder.OpenElement(124, "button");
		__builder.AddAttribute(125, "class", "tab " + ((activeTab == "my-decks") ? "active" : ""));
		__builder.AddAttribute(126, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			SetTab("my-decks");
		}));
		__builder.AddMarkupContent(127, "<i class=\"fas fa-user\"></i> My Decks\n        ");
		__builder.CloseElement();
		__builder.AddMarkupContent(128, "\n        ");
		__builder.OpenElement(129, "button");
		__builder.AddAttribute(130, "class", "tab " + ((activeTab == "favorites") ? "active" : ""));
		__builder.AddAttribute(131, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			SetTab("favorites");
		}));
		__builder.AddMarkupContent(132, "<i class=\"fas fa-heart\"></i> Favorites\n        ");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(133, "\n\n    ");
		__builder.OpenElement(134, "div");
		__builder.AddAttribute(135, "class", "deck-grid");
		if (isLoading)
		{
			__builder.AddMarkupContent(136, "<div class=\"loading-state\"><div class=\"spinner\"></div>\n                <p>Loading decks...</p></div>");
		}
		else if (displayedDecks.Any())
		{
			foreach (SharedDeck deck in displayedDecks)
			{
				__builder.OpenElement(137, "div");
				__builder.AddAttribute(138, "class", "deck-card");
				__builder.AddAttribute(139, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ViewDeck(deck);
				}));
				__builder.OpenElement(140, "div");
				__builder.AddAttribute(141, "class", "deck-header");
				__builder.OpenElement(142, "div");
				__builder.AddAttribute(143, "class", "hero-aspect");
				__builder.OpenElement(144, "span");
				__builder.AddAttribute(145, "class", "hero-name");
				__builder.AddContent(146, deck.HeroName);
				__builder.CloseElement();
				__builder.AddMarkupContent(147, "\n                            ");
				__builder.OpenElement(148, "span");
				__builder.AddAttribute(149, "class", "aspect-badge " + GetAspectClass(deck.AspectName));
				__builder.AddContent(150, deck.AspectName);
				__builder.CloseElement();
				__builder.CloseElement();
				if (deck.Difficulty != DeckDifficulty.Intermediate)
				{
					__builder.OpenElement(151, "span");
					__builder.AddAttribute(152, "class", "difficulty-badge " + GetDifficultyClass(deck.Difficulty));
					__builder.AddContent(153, deck.Difficulty);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(154, "\n\n                    ");
				__builder.OpenElement(155, "div");
				__builder.AddAttribute(156, "class", "deck-body");
				__builder.OpenElement(157, "h3");
				__builder.AddContent(158, deck.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(159, "\n                        ");
				__builder.OpenElement(160, "p");
				__builder.AddAttribute(161, "class", "description");
				__builder.AddContent(162, TruncateText(deck.Description, 100));
				__builder.CloseElement();
				__builder.AddMarkupContent(163, "\n                        \n                        ");
				__builder.OpenElement(164, "div");
				__builder.AddAttribute(165, "class", "deck-author");
				__builder.AddMarkupContent(166, "<i class=\"fas fa-user\"></i> ");
				__builder.AddContent(167, deck.AuthorName);
				__builder.AddMarkupContent(168, "\n                            ");
				__builder.OpenElement(169, "span");
				__builder.AddAttribute(170, "class", "deck-date");
				__builder.AddContent(171, GetTimeAgo(deck.CreatedAt));
				__builder.CloseElement();
				__builder.CloseElement();
				if (deck.Tags.Any())
				{
					__builder.OpenElement(172, "div");
					__builder.AddAttribute(173, "class", "deck-tags");
					foreach (string item in deck.Tags.Take(3))
					{
						__builder.OpenElement(174, "span");
						__builder.AddAttribute(175, "class", "tag");
						__builder.AddContent(176, "#");
						__builder.AddContent(177, item);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.OpenElement(178, "div");
				__builder.AddAttribute(179, "class", "deck-stats");
				__builder.OpenElement(180, "div");
				__builder.AddAttribute(181, "class", "stat");
				__builder.AddMarkupContent(182, "<i class=\"fas fa-eye\"></i> ");
				__builder.AddContent(183, FormatNumber(deck.Statistics.Views));
				__builder.CloseElement();
				__builder.AddMarkupContent(184, "\n                            ");
				__builder.OpenElement(185, "div");
				__builder.AddAttribute(186, "class", "stat");
				__builder.AddMarkupContent(187, "<i class=\"fas fa-star\"></i> ");
				__builder.AddContent(188, deck.Statistics.AverageRating.ToString("0.0"));
				__builder.AddMarkupContent(189, "\n                                ");
				__builder.OpenElement(190, "span");
				__builder.AddAttribute(191, "class", "rating-count");
				__builder.AddContent(192, "(");
				__builder.AddContent(193, deck.Statistics.RatingCount);
				__builder.AddContent(194, ")");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(195, "\n                            ");
				__builder.OpenElement(196, "div");
				__builder.AddAttribute(197, "class", "stat");
				__builder.AddMarkupContent(198, "<i class=\"fas fa-heart\"></i> ");
				__builder.AddContent(199, FormatNumber(deck.Statistics.Favorites));
				__builder.CloseElement();
				__builder.AddMarkupContent(200, "\n                            ");
				__builder.OpenElement(201, "div");
				__builder.AddAttribute(202, "class", "stat");
				__builder.AddMarkupContent(203, "<i class=\"fas fa-copy\"></i> ");
				__builder.AddContent(204, FormatNumber(deck.Statistics.Clones));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(205, "\n\n                        ");
				__builder.OpenElement(206, "div");
				__builder.AddAttribute(207, "class", "deck-actions");
				__builder.AddEventStopPropagationAttribute(208, "onclick", value: true);
				if (DeckSharingService.IsFavorite(deck.Id))
				{
					__builder.OpenElement(209, "button");
					__builder.AddAttribute(210, "class", "action-btn favorited");
					__builder.AddAttribute(211, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => UnfavoriteDeck(deck)));
					__builder.AddMarkupContent(212, "<i class=\"fas fa-heart\"></i>");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(213, "button");
					__builder.AddAttribute(214, "class", "action-btn");
					__builder.AddAttribute(215, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => FavoriteDeck(deck)));
					__builder.AddMarkupContent(216, "<i class=\"far fa-heart\"></i>");
					__builder.CloseElement();
				}
				__builder.OpenElement(217, "button");
				__builder.AddAttribute(218, "class", "action-btn");
				__builder.AddAttribute(219, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => CloneDeck(deck)));
				__builder.AddMarkupContent(220, "<i class=\"fas fa-copy\"></i> Clone\n                            ");
				__builder.CloseElement();
				__builder.AddMarkupContent(221, "\n                            \n                            ");
				__builder.OpenElement(222, "button");
				__builder.AddAttribute(223, "class", "action-btn");
				__builder.AddAttribute(224, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ShareDeck(deck)));
				__builder.AddMarkupContent(225, "<i class=\"fas fa-share\"></i> Share\n                            ");
				__builder.CloseElement();
				if (DeckSharingService.IsMyDeck(deck.Id))
				{
					__builder.OpenElement(226, "button");
					__builder.AddAttribute(227, "class", "action-btn");
					__builder.AddAttribute(228, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						EditDeck(deck);
					}));
					__builder.AddMarkupContent(229, "<i class=\"fas fa-edit\"></i>");
					__builder.CloseElement();
					__builder.AddMarkupContent(230, "\n                                ");
					__builder.OpenElement(231, "button");
					__builder.AddAttribute(232, "class", "action-btn delete");
					__builder.AddAttribute(233, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DeleteDeck(deck)));
					__builder.AddMarkupContent(234, "<i class=\"fas fa-trash\"></i>");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		else
		{
			__builder.AddMarkupContent(235, "<div class=\"empty-state\"><i class=\"fas fa-layer-group fa-3x\"></i>\n                <h3>No decks found</h3>\n                <p>Try adjusting your filters or search criteria</p></div>");
		}
		__builder.CloseElement();
		if (showShareModal)
		{
			__builder.OpenElement(236, "div");
			__builder.AddAttribute(237, "class", "modal-overlay");
			__builder.AddAttribute(238, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseShareModal));
			__builder.OpenElement(239, "div");
			__builder.AddAttribute(240, "class", "modal-content share-modal");
			__builder.AddEventStopPropagationAttribute(241, "onclick", value: true);
			__builder.AddMarkupContent(242, "<h3>Share Your Deck</h3>\n                \n                ");
			__builder.OpenElement(243, "div");
			__builder.AddAttribute(244, "class", "form-group");
			__builder.AddMarkupContent(245, "<label>Deck Name *</label>\n                    ");
			__builder.OpenElement(246, "input");
			__builder.AddAttribute(247, "type", "text");
			__builder.AddAttribute(248, "placeholder", "Enter deck name");
			__builder.AddAttribute(249, "value", BindConverter.FormatValue(shareRequest.Name));
			__builder.AddAttribute(250, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				shareRequest.Name = __value;
			}, shareRequest.Name));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(251, "\n\n                ");
			__builder.OpenElement(252, "div");
			__builder.AddAttribute(253, "class", "form-group");
			__builder.AddMarkupContent(254, "<label>Description</label>\n                    ");
			__builder.OpenElement(255, "textarea");
			__builder.AddAttribute(256, "placeholder", "Describe your deck strategy...");
			__builder.AddAttribute(257, "rows", "4");
			__builder.AddAttribute(258, "value", BindConverter.FormatValue(shareRequest.Description));
			__builder.AddAttribute(259, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				shareRequest.Description = __value;
			}, shareRequest.Description));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(260, "\n\n                ");
			__builder.OpenElement(261, "div");
			__builder.AddAttribute(262, "class", "form-row");
			__builder.OpenElement(263, "div");
			__builder.AddAttribute(264, "class", "form-group");
			__builder.AddMarkupContent(265, "<label>Hero *</label>\n                        ");
			__builder.OpenElement(266, "select");
			__builder.AddAttribute(267, "value", BindConverter.FormatValue(shareRequest.HeroName));
			__builder.AddAttribute(268, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				shareRequest.HeroName = __value;
			}, shareRequest.HeroName));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(269, "option");
			__builder.AddAttribute(270, "value");
			__builder.AddContent(271, "Select Hero");
			__builder.CloseElement();
			foreach (string availableHero2 in availableHeroes)
			{
				__builder.OpenElement(272, "option");
				__builder.AddAttribute(273, "value", availableHero2);
				__builder.AddContent(274, availableHero2);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(275, "\n\n                    ");
			__builder.OpenElement(276, "div");
			__builder.AddAttribute(277, "class", "form-group");
			__builder.AddMarkupContent(278, "<label>Aspect *</label>\n                        ");
			__builder.OpenElement(279, "select");
			__builder.AddAttribute(280, "value", BindConverter.FormatValue(shareRequest.AspectName));
			__builder.AddAttribute(281, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				shareRequest.AspectName = __value;
			}, shareRequest.AspectName));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(282, "option");
			__builder.AddAttribute(283, "value");
			__builder.AddContent(284, "Select Aspect");
			__builder.CloseElement();
			__builder.AddMarkupContent(285, "\n                            ");
			__builder.OpenElement(286, "option");
			__builder.AddAttribute(287, "value", "Aggression");
			__builder.AddContent(288, "Aggression");
			__builder.CloseElement();
			__builder.AddMarkupContent(289, "\n                            ");
			__builder.OpenElement(290, "option");
			__builder.AddAttribute(291, "value", "Justice");
			__builder.AddContent(292, "Justice");
			__builder.CloseElement();
			__builder.AddMarkupContent(293, "\n                            ");
			__builder.OpenElement(294, "option");
			__builder.AddAttribute(295, "value", "Leadership");
			__builder.AddContent(296, "Leadership");
			__builder.CloseElement();
			__builder.AddMarkupContent(297, "\n                            ");
			__builder.OpenElement(298, "option");
			__builder.AddAttribute(299, "value", "Protection");
			__builder.AddContent(300, "Protection");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(301, "\n\n                ");
			__builder.OpenElement(302, "div");
			__builder.AddAttribute(303, "class", "form-row");
			__builder.OpenElement(304, "div");
			__builder.AddAttribute(305, "class", "form-group");
			__builder.AddMarkupContent(306, "<label>Difficulty Level</label>\n                        ");
			__builder.OpenElement(307, "select");
			__builder.AddAttribute(308, "value", BindConverter.FormatValue(shareRequest.Difficulty));
			__builder.AddAttribute(309, "onchange", EventCallback.Factory.CreateBinder(this, (DeckDifficulty __value) =>
			{
				shareRequest.Difficulty = __value;
			}, shareRequest.Difficulty));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(310, "option");
			__builder.AddAttribute(311, "value", DeckDifficulty.Beginner);
			__builder.AddContent(312, "Beginner");
			__builder.CloseElement();
			__builder.AddMarkupContent(313, "\n                            ");
			__builder.OpenElement(314, "option");
			__builder.AddAttribute(315, "value", DeckDifficulty.Intermediate);
			__builder.AddContent(316, "Intermediate");
			__builder.CloseElement();
			__builder.AddMarkupContent(317, "\n                            ");
			__builder.OpenElement(318, "option");
			__builder.AddAttribute(319, "value", DeckDifficulty.Advanced);
			__builder.AddContent(320, "Advanced");
			__builder.CloseElement();
			__builder.AddMarkupContent(321, "\n                            ");
			__builder.OpenElement(322, "option");
			__builder.AddAttribute(323, "value", DeckDifficulty.Expert);
			__builder.AddContent(324, "Expert");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(325, "\n\n                    ");
			__builder.OpenElement(326, "div");
			__builder.AddAttribute(327, "class", "form-group");
			__builder.AddMarkupContent(328, "<label>MarvelCDB Deck ID (optional)</label>\n                        ");
			__builder.OpenElement(329, "input");
			__builder.AddAttribute(330, "type", "text");
			__builder.AddAttribute(331, "placeholder", "e.g., 12345");
			__builder.AddAttribute(332, "value", BindConverter.FormatValue(shareRequest.DeckId));
			__builder.AddAttribute(333, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				shareRequest.DeckId = __value;
			}, shareRequest.DeckId));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(334, "\n\n                ");
			__builder.OpenElement(335, "div");
			__builder.AddAttribute(336, "class", "form-group");
			__builder.AddMarkupContent(337, "<label>Tags (comma separated)</label>\n                    ");
			__builder.OpenElement(338, "input");
			__builder.AddAttribute(339, "type", "text");
			__builder.AddAttribute(340, "placeholder", "e.g., combo, aggro, control");
			__builder.AddAttribute(341, "value", BindConverter.FormatValue(tagsInput));
			__builder.AddAttribute(342, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				tagsInput = __value;
			}, tagsInput));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(343, "\n\n                ");
			__builder.OpenElement(344, "div");
			__builder.AddAttribute(345, "class", "form-group");
			__builder.OpenElement(346, "label");
			__builder.OpenElement(347, "input");
			__builder.AddAttribute(348, "type", "checkbox");
			__builder.AddAttribute(349, "checked", BindConverter.FormatValue(shareRequest.IsPublic));
			__builder.AddAttribute(350, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
			{
				shareRequest.IsPublic = __value;
			}, shareRequest.IsPublic));
			__builder.SetUpdatesAttributeName("checked");
			__builder.CloseElement();
			__builder.AddMarkupContent(351, "\n                        Make deck public (visible to everyone)\n                    ");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(352, "\n\n                ");
			__builder.OpenElement(353, "div");
			__builder.AddAttribute(354, "class", "modal-actions");
			__builder.OpenElement(355, "button");
			__builder.AddAttribute(356, "class", "btn btn-primary");
			__builder.AddAttribute(357, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SubmitShareDeck));
			__builder.AddMarkupContent(358, "<i class=\"fas fa-share\"></i> Share Deck\n                    ");
			__builder.CloseElement();
			__builder.AddMarkupContent(359, "\n                    ");
			__builder.OpenElement(360, "button");
			__builder.AddAttribute(361, "class", "btn btn-secondary");
			__builder.AddAttribute(362, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseShareModal));
			__builder.AddMarkupContent(363, "\n                        Cancel\n                    ");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(364, "\n\n");
		__builder.AddMarkupContent(365, "<style>\n    .deck-browser {\n        padding: 20px;\n        background: linear-gradient(135deg, #1a1a2e 0%, #16213e 100%);\n        min-height: 100vh;\n    }\n\n    .browser-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 30px;\n        color: white;\n    }\n\n    .browser-header h2 {\n        font-size: 2rem;\n        display: flex;\n        align-items: center;\n        gap: 10px;\n    }\n\n    .btn-share-deck {\n        background: linear-gradient(135deg, #28a745 0%, #20c997 100%);\n        color: white;\n        border: none;\n        padding: 12px 24px;\n        border-radius: 25px;\n        font-weight: bold;\n        cursor: pointer;\n        transition: all 0.3s;\n    }\n\n    .btn-share-deck:hover {\n        transform: translateY(-2px);\n        box-shadow: 0 5px 20px rgba(40, 167, 69, 0.4);\n    }\n\n    .browser-controls {\n        display: flex;\n        gap: 20px;\n        margin-bottom: 20px;\n        flex-wrap: wrap;\n    }\n\n    .search-bar {\n        flex: 1;\n        min-width: 300px;\n        position: relative;\n    }\n\n    .search-bar i {\n        position: absolute;\n        left: 15px;\n        top: 50%;\n        transform: translateY(-50%);\n        color: #aaa;\n    }\n\n    .search-bar input {\n        width: 100%;\n        padding: 12px 15px 12px 40px;\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 215, 0, 0.3);\n        border-radius: 25px;\n        color: white;\n        font-size: 1rem;\n    }\n\n    .filters {\n        display: flex;\n        gap: 10px;\n        flex-wrap: wrap;\n    }\n\n    .filters select {\n        padding: 10px 15px;\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 215, 0, 0.3);\n        border-radius: 8px;\n        color: white;\n        cursor: pointer;\n    }\n\n    .browser-tabs {\n        display: flex;\n        gap: 10px;\n        margin-bottom: 30px;\n        border-bottom: 2px solid rgba(255, 215, 0, 0.3);\n        flex-wrap: wrap;\n    }\n\n    .tab {\n        background: transparent;\n        color: #aaa;\n        border: none;\n        padding: 12px 20px;\n        cursor: pointer;\n        font-weight: bold;\n        transition: all 0.3s;\n        border-bottom: 3px solid transparent;\n        margin-bottom: -2px;\n        display: flex;\n        align-items: center;\n        gap: 8px;\n    }\n\n    .tab.active {\n        color: #FFD700;\n        border-bottom-color: #FFD700;\n    }\n\n    .tab:hover {\n        color: white;\n    }\n\n    .deck-grid {\n        display: grid;\n        grid-template-columns: repeat(auto-fill, minmax(380px, 1fr));\n        gap: 20px;\n    }\n\n    .deck-card {\n        background: rgba(255, 255, 255, 0.05);\n        border: 2px solid rgba(255, 215, 0, 0.2);\n        border-radius: 15px;\n        padding: 20px;\n        cursor: pointer;\n        transition: all 0.3s;\n        position: relative;\n    }\n\n    .deck-card:hover {\n        transform: translateY(-5px);\n        border-color: #FFD700;\n        box-shadow: 0 10px 30px rgba(255, 215, 0, 0.2);\n    }\n\n    .deck-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 15px;\n    }\n\n    .hero-aspect {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n    }\n\n    .hero-name {\n        color: white;\n        font-weight: bold;\n    }\n\n    .aspect-badge {\n        padding: 4px 10px;\n        border-radius: 15px;\n        font-size: 0.8rem;\n        font-weight: bold;\n        color: white;\n    }\n\n    .aspect-badge.Aggression { background: #ED1D24; }\n    .aspect-badge.Justice { background: #FFD700; color: #333; }\n    .aspect-badge.Leadership { background: #007bff; }\n    .aspect-badge.Protection { background: #28a745; }\n\n    .difficulty-badge {\n        padding: 4px 10px;\n        border-radius: 15px;\n        font-size: 0.8rem;\n        font-weight: bold;\n    }\n\n    .difficulty-badge.Beginner { background: #28a745; color: white; }\n    .difficulty-badge.Intermediate { background: #007bff; color: white; }\n    .difficulty-badge.Advanced { background: #ffc107; color: #333; }\n    .difficulty-badge.Expert { background: #dc3545; color: white; }\n\n    .deck-body h3 {\n        color: white;\n        margin: 0 0 10px 0;\n    }\n\n    .description {\n        color: #aaa;\n        font-size: 0.9rem;\n        margin-bottom: 15px;\n        line-height: 1.4;\n    }\n\n    .deck-author {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n        color: #ccc;\n        font-size: 0.9rem;\n        margin-bottom: 10px;\n    }\n\n    .deck-date {\n        margin-left: auto;\n        color: #888;\n    }\n\n    .deck-tags {\n        display: flex;\n        gap: 8px;\n        margin: 10px 0;\n        flex-wrap: wrap;\n    }\n\n    .tag {\n        background: rgba(255, 215, 0, 0.2);\n        color: #FFD700;\n        padding: 3px 8px;\n        border-radius: 12px;\n        font-size: 0.8rem;\n    }\n\n    .deck-stats {\n        display: flex;\n        gap: 15px;\n        margin: 15px 0;\n        padding: 10px 0;\n        border-top: 1px solid rgba(255, 255, 255, 0.1);\n        border-bottom: 1px solid rgba(255, 255, 255, 0.1);\n    }\n\n    .stat {\n        display: flex;\n        align-items: center;\n        gap: 5px;\n        color: #ccc;\n        font-size: 0.9rem;\n    }\n\n    .stat i {\n        color: #FFD700;\n    }\n\n    .rating-count {\n        color: #888;\n        font-size: 0.8rem;\n    }\n\n    .deck-actions {\n        display: flex;\n        gap: 10px;\n        margin-top: 15px;\n    }\n\n    .action-btn {\n        padding: 8px 15px;\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 215, 0, 0.3);\n        color: white;\n        border-radius: 8px;\n        cursor: pointer;\n        transition: all 0.3s;\n    }\n\n    .action-btn:hover {\n        background: rgba(255, 215, 0, 0.2);\n        border-color: #FFD700;\n    }\n\n    .action-btn.favorited {\n        background: rgba(220, 53, 69, 0.2);\n        border-color: #dc3545;\n        color: #dc3545;\n    }\n\n    .action-btn.delete {\n        color: #dc3545;\n    }\n\n    .action-btn.delete:hover {\n        background: rgba(220, 53, 69, 0.2);\n        border-color: #dc3545;\n    }\n\n    /* Loading State */\n    .loading-state {\n        grid-column: 1 / -1;\n        text-align: center;\n        padding: 60px;\n        color: #aaa;\n    }\n\n    .spinner {\n        width: 50px;\n        height: 50px;\n        border: 3px solid rgba(255, 215, 0, 0.3);\n        border-top-color: #FFD700;\n        border-radius: 50%;\n        animation: spin 1s linear infinite;\n        margin: 0 auto 20px;\n    }\n\n    @keyframes spin {\n        to { transform: rotate(360deg); }\n    }\n\n    /* Empty State */\n    .empty-state {\n        grid-column: 1 / -1;\n        text-align: center;\n        padding: 60px;\n        color: #666;\n    }\n\n    .empty-state i {\n        color: #FFD700;\n        margin-bottom: 20px;\n    }\n\n    /* Share Modal */\n    .modal-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.9);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        z-index: 1000;\n    }\n\n    .share-modal {\n        background: linear-gradient(135deg, #1a1a2e 0%, #16213e 100%);\n        padding: 30px;\n        border-radius: 15px;\n        border: 2px solid #FFD700;\n        max-width: 600px;\n        width: 90%;\n        max-height: 90vh;\n        overflow-y: auto;\n        color: white;\n    }\n\n    .share-modal h3 {\n        color: #FFD700;\n        margin-bottom: 20px;\n    }\n\n    .form-group {\n        margin-bottom: 20px;\n    }\n\n    .form-group label {\n        display: block;\n        color: white;\n        margin-bottom: 8px;\n        font-weight: bold;\n    }\n\n    .form-group input[type=\"text\"],\n    .form-group textarea,\n    .form-group select {\n        width: 100%;\n        padding: 10px;\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 215, 0, 0.3);\n        border-radius: 5px;\n        color: white;\n        font-size: 1rem;\n    }\n\n    .form-group input[type=\"checkbox\"] {\n        margin-right: 10px;\n    }\n\n    .form-row {\n        display: grid;\n        grid-template-columns: 1fr 1fr;\n        gap: 20px;\n    }\n\n    .modal-actions {\n        display: flex;\n        gap: 10px;\n        justify-content: flex-end;\n        margin-top: 30px;\n    }\n\n    .btn {\n        padding: 10px 20px;\n        border: none;\n        border-radius: 5px;\n        font-weight: bold;\n        cursor: pointer;\n        transition: all 0.3s;\n    }\n\n    .btn-primary {\n        background: #28a745;\n        color: white;\n    }\n\n    .btn-secondary {\n        background: #6c757d;\n        color: white;\n    }\n\n    @media (max-width: 768px) {\n        .deck-grid {\n            grid-template-columns: 1fr;\n        }\n\n        .form-row {\n            grid-template-columns: 1fr;\n        }\n\n        .browser-controls {\n            flex-direction: column;\n        }\n\n        .filters {\n            width: 100%;\n        }\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		await LoadDecks();
		DeckSharingService.OnDecksUpdated += OnDecksUpdated;
		await DeckSharingService.InitializeAsync("current-user");
	}

	private async Task LoadDecks()
	{
		isLoading = true;
		StateHasChanged();
		switch (activeTab)
		{
		case "browse":
			displayedDecks = await SearchDecks();
			break;
		case "trending":
			displayedDecks = DeckSharingService.GetTrendingDecks();
			break;
		case "top-rated":
			displayedDecks = DeckSharingService.GetTopRatedDecks();
			break;
		case "my-decks":
			displayedDecks = DeckSharingService.GetMySharedDecks();
			break;
		case "favorites":
			displayedDecks = DeckSharingService.GetFavoriteDecks();
			break;
		}
		isLoading = false;
		StateHasChanged();
	}

	private async Task<List<SharedDeck>> SearchDecks()
	{
		searchCriteria.HeroFilter = heroFilter;
		searchCriteria.AspectFilter = aspectFilter;
		searchCriteria.DifficultyFilter = (string.IsNullOrEmpty(difficultyFilter) ? ((DeckDifficulty?)null) : new DeckDifficulty?(Enum.Parse<DeckDifficulty>(difficultyFilter)));
		searchCriteria.SortBy = sortBy;
		if (string.IsNullOrWhiteSpace(searchCriteria.SearchTerm) && string.IsNullOrWhiteSpace(searchCriteria.HeroFilter) && string.IsNullOrWhiteSpace(searchCriteria.AspectFilter) && !searchCriteria.DifficultyFilter.HasValue)
		{
			return DeckSharingService.GetPublicDecks(sortBy);
		}
		return await DeckSharingService.SearchDecksAsync(searchCriteria);
	}

	private void SetTab(string tab)
	{
		activeTab = tab;
		InvokeAsync((Func<Task>)LoadDecks);
	}

	private async Task ApplyFilters()
	{
		await LoadDecks();
	}

	private async Task ApplySort()
	{
		await LoadDecks();
	}

	private async Task OnSearchKeyUp(KeyboardEventArgs e)
	{
		if (e.Key == "Enter")
		{
			await LoadDecks();
		}
	}

	private void ViewDeck(SharedDeck deck)
	{
		OnDeckSelected.InvokeAsync(deck);
		Navigation.NavigateTo("/deck/" + deck.Id);
	}

	private async Task FavoriteDeck(SharedDeck deck)
	{
		await DeckSharingService.FavoriteDeckAsync(deck.Id);
	}

	private async Task UnfavoriteDeck(SharedDeck deck)
	{
		await DeckSharingService.UnfavoriteDeckAsync(deck.Id);
	}

	private async Task CloneDeck(SharedDeck deck)
	{
		DeckCloneResult deckCloneResult = await DeckSharingService.CloneDeckAsync(deck.Id);
		if (deckCloneResult != null && deckCloneResult.Success)
		{
			Navigation.NavigateTo("/deck-builder/" + deckCloneResult.NewDeckId);
		}
	}

	private async Task ShareDeck(SharedDeck deck)
	{
		string text = Navigation.BaseUri + "deck/" + deck.Id;
		await JSRuntime.InvokeVoidAsync("navigator.clipboard.writeText", text);
		ToastService.ShowSuccess("Deck link copied to clipboard!", "Shared");
	}

	private void EditDeck(SharedDeck deck)
	{
		Navigation.NavigateTo("/deck/" + deck.Id + "/edit");
	}

	private async Task DeleteDeck(SharedDeck deck)
	{
		if (await JSRuntimeExtensions.InvokeAsync<bool>(JSRuntime, "confirm", new object[1] { "Are you sure you want to delete '" + deck.Name + "'?" }))
		{
			await DeckSharingService.DeleteSharedDeckAsync(deck.Id);
		}
	}

	private void ShowShareModal()
	{
		showShareModal = true;
		shareRequest = new DeckShareRequest
		{
			AuthorId = "current-user",
			AuthorName = "Current User",
			Difficulty = DeckDifficulty.Intermediate,
			IsPublic = true
		};
		tagsInput = "";
	}

	private void CloseShareModal()
	{
		showShareModal = false;
	}

	private async Task SubmitShareDeck()
	{
		if (string.IsNullOrWhiteSpace(shareRequest.Name))
		{
			ToastService.ShowError("Deck name is required", "Validation Error");
			return;
		}
		if (string.IsNullOrWhiteSpace(shareRequest.HeroName))
		{
			ToastService.ShowError("Hero selection is required", "Validation Error");
			return;
		}
		if (string.IsNullOrWhiteSpace(shareRequest.AspectName))
		{
			ToastService.ShowError("Aspect selection is required", "Validation Error");
			return;
		}
		if (!string.IsNullOrWhiteSpace(tagsInput))
		{
			shareRequest.Tags = (from t in tagsInput.Split(',')
				select t.Trim() into t
				where !string.IsNullOrWhiteSpace(t)
				select t).ToList();
		}
		SharedDeck sharedDeck = await DeckSharingService.ShareDeckAsync(shareRequest);
		if (sharedDeck != null)
		{
			CloseShareModal();
			ViewDeck(sharedDeck);
		}
	}

	private void OnDecksUpdated()
	{
		InvokeAsync((Func<Task>)LoadDecks);
	}

	private string GetAspectClass(string aspect)
	{
		return aspect;
	}

	private string GetDifficultyClass(DeckDifficulty difficulty)
	{
		return difficulty.ToString();
	}

	private string TruncateText(string text, int maxLength)
	{
		if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
		{
			return text;
		}
		return text.Substring(0, maxLength) + "...";
	}

	private string FormatNumber(int number)
	{
		if (number >= 1000000)
		{
			return $"{(double)number / 1000000.0:0.#}M";
		}
		if (number >= 1000)
		{
			return $"{(double)number / 1000.0:0.#}K";
		}
		return number.ToString();
	}

	private string GetTimeAgo(DateTime dateTime)
	{
		TimeSpan timeSpan = DateTime.UtcNow - dateTime;
		if (timeSpan.TotalMinutes < 1.0)
		{
			return "just now";
		}
		if (timeSpan.TotalMinutes < 60.0)
		{
			return $"{(int)timeSpan.TotalMinutes}m ago";
		}
		if (timeSpan.TotalHours < 24.0)
		{
			return $"{(int)timeSpan.TotalHours}h ago";
		}
		if (timeSpan.TotalDays < 30.0)
		{
			return $"{(int)timeSpan.TotalDays}d ago";
		}
		return dateTime.ToString("MMM dd, yyyy");
	}
}
