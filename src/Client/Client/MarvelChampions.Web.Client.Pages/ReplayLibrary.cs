using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[Authorize]
[Route("/replays")]
public class ReplayLibrary : ComponentBase
{
	private string tab = "mine";

	private const int PublicPageSize = 30;

	private List<ReplayMetadataDto> publicReplays = new List<ReplayMetadataDto>();

	private int publicPage = 1;

	private bool publicLoading;

	private bool publicCanLoadMore;

	private string? publicError;

	private bool publicLoaded;

	private List<ReplayData> savedReplays = new List<ReplayData>();

	private bool isLoading = true;

	private string? errorMessage;

	private bool isAdmin;

	private string searchText = "";

	private const long MaxReplayFile = 104857600L;

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private ReplayService ReplayService { get; set; }

	[Inject]
	private ReplayRecorderService ReplayRecorder { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Ui.IsV2)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "page");
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "page__inner cyc");
			__builder.OpenElement(4, "a");
			__builder.AddAttribute(5, "class", "cyc__back t-label");
			__builder.AddAttribute(6, "href", "/");
			__builder.OpenComponent<Glyph>(7);
			__builder.AddComponentParameter(8, "Name", "chevron-right");
			__builder.AddComponentParameter(9, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.AddComponentParameter(10, "Class", "cyc__backicon");
			__builder.CloseComponent();
			__builder.AddContent(11, " Play");
			__builder.CloseElement();
			__builder.AddMarkupContent(12, "\n\n    ");
			__builder.AddMarkupContent(13, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Watch a game back, turn by turn</div>\n        <h1 class=\"page__title\">Replays</h1></div></header>\n\n    ");
			__builder.OpenElement(14, "div");
			__builder.AddAttribute(15, "class", "cyc__filters");
			__builder.AddAttribute(16, "role", "tablist");
			__builder.AddAttribute(17, "aria-label", "Which replays");
			__builder.OpenElement(18, "button");
			__builder.AddAttribute(19, "type", "button");
			__builder.AddAttribute(20, "role", "tab");
			__builder.AddAttribute(21, "aria-selected", tab == "mine");
			__builder.AddAttribute(22, "class", "cyc__filter " + ((tab == "mine") ? "is-on" : ""));
			__builder.AddAttribute(23, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				tab = "mine";
			}));
			__builder.AddContent(24, "Yours");
			__builder.CloseElement();
			__builder.AddMarkupContent(25, "\n      ");
			__builder.OpenElement(26, "button");
			__builder.AddAttribute(27, "type", "button");
			__builder.AddAttribute(28, "role", "tab");
			__builder.AddAttribute(29, "aria-selected", tab == "public");
			__builder.AddAttribute(30, "class", "cyc__filter " + ((tab == "public") ? "is-on" : ""));
			__builder.AddAttribute(31, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ShowPublic));
			__builder.AddContent(32, "Shared by everyone");
			__builder.CloseElement();
			__builder.CloseElement();
			if (tab == "mine")
			{
				__builder.OpenElement(33, "div");
				__builder.AddAttribute(34, "class", "sift");
				__builder.OpenElement(35, "label");
				__builder.AddAttribute(36, "class", "field");
				__builder.AddAttribute(37, "style", "flex:1 1 280px");
				__builder.AddMarkupContent(38, "<span class=\"t-label\">Search</span>\n          ");
				__builder.OpenElement(39, "input");
				__builder.AddAttribute(40, "class", "field__input");
				__builder.AddAttribute(41, "type", "search");
				__builder.AddAttribute(42, "placeholder", "Name, villain, player, or game id");
				__builder.AddAttribute(43, "value", BindConverter.FormatValue(searchText));
				__builder.AddAttribute(44, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					searchText = __value;
				}, searchText));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(45, "\n        ");
				__builder.OpenComponent<Button>(46);
				__builder.AddComponentParameter(47, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LoadReplayFromFile)));
				__builder.AddAttribute(48, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(49, "Import a file");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.AddMarkupContent(50, "\n      ");
				__builder.OpenComponent<InputFile>(51);
				__builder.AddComponentParameter(52, "id", "replay-file");
				__builder.AddComponentParameter(53, "style", "display:none");
				__builder.AddComponentParameter(54, "accept", ".json,.gz");
				__builder.AddComponentParameter(55, "OnChange", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<InputFileChangeEventArgs, Task>)HandleFileSelected)));
				__builder.CloseComponent();
				if (isLoading)
				{
					__builder.AddMarkupContent(56, "<p class=\"t-prose t-ink-3\">Loading replays…</p>");
				}
				else if (!string.IsNullOrEmpty(errorMessage))
				{
					__builder.OpenElement(57, "p");
					__builder.AddAttribute(58, "class", "t-prose t-danger");
					__builder.AddContent(59, errorMessage);
					__builder.CloseElement();
					__builder.AddMarkupContent(60, "\n        ");
					__builder.OpenComponent<Button>(61);
					__builder.AddComponentParameter(62, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)RetryLoad)));
					__builder.AddAttribute(63, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(64, "Try again");
					}));
					__builder.CloseComponent();
				}
				else if (savedReplays.Count == 0)
				{
					__builder.AddMarkupContent(65, "<p class=\"t-prose t-ink-3\">\n          No replays saved yet.\n        </p>");
				}
				else
				{
					List<ReplayData> list = savedReplays.Where(MatchesSearch).ToList();
					if (list.Count == 0)
					{
						__builder.AddMarkupContent(66, "<p class=\"t-prose t-ink-3\">No matches.</p>");
					}
					__builder.OpenElement(67, "ul");
					__builder.AddAttribute(68, "class", "games");
					foreach (ReplayData item in list)
					{
						ReplayData rep = item;
						ReplayMetadata metadata = rep.Metadata;
						__builder.OpenElement(69, "li");
						__builder.AddAttribute(70, "class", "game " + OutcomeClass(metadata.Outcome));
						__builder.OpenElement(71, "div");
						__builder.AddAttribute(72, "class", "game__line");
						__builder.OpenElement(73, "span");
						__builder.AddAttribute(74, "class", "game__matchup");
						__builder.OpenElement(75, "b");
						__builder.AddContent(76, string.Join(", ", metadata.Players));
						__builder.CloseElement();
						__builder.AddMarkupContent(77, "\n                  ");
						__builder.AddMarkupContent(78, "<span class=\"game__vs\">vs</span>\n                  ");
						__builder.OpenElement(79, "b");
						__builder.AddContent(80, metadata.Villain);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(81, "\n                ");
						__builder.OpenElement(82, "span");
						__builder.AddAttribute(83, "class", "game__when t-small t-ink-3");
						__builder.AddContent(84, metadata.RecordedAt.ToString("MMM d, yyyy"));
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(85, "\n              ");
						__builder.OpenElement(86, "div");
						__builder.AddAttribute(87, "class", "game__line game__line--sub");
						__builder.OpenElement(88, "span");
						__builder.AddAttribute(89, "class", "t-small t-ink-3");
						__builder.AddContent(90, metadata.TotalTurns);
						__builder.AddContent(91, " turns · ");
						__builder.AddContent(92, rep.Frames.Count);
						__builder.AddMarkupContent(93, " frames\n");
						if (!string.IsNullOrEmpty(metadata.Outcome))
						{
							__builder.AddContent(94, " · ");
							__builder.AddContent(95, metadata.Outcome);
						}
						if (!string.IsNullOrEmpty(metadata.ServerId) && (metadata.IsOwner || isAdmin) && metadata.IsPublic)
						{
							__builder.AddContent(96, " · ");
							__builder.AddContent(97, metadata.ViewCount);
							__builder.AddContent(98, " views");
						}
						__builder.CloseElement();
						__builder.AddMarkupContent(99, "\n                ");
						__builder.OpenElement(100, "span");
						__builder.AddAttribute(101, "class", "game__acts");
						if (!string.IsNullOrEmpty(metadata.ServerId) && (metadata.IsOwner || isAdmin))
						{
							__builder.OpenElement(102, "label");
							__builder.AddAttribute(103, "class", "share t-label");
							__builder.AddAttribute(104, "title", "Anyone with the link can watch a public replay");
							__builder.OpenElement(105, "input");
							__builder.AddAttribute(106, "type", "checkbox");
							__builder.AddAttribute(107, "checked", metadata.IsPublic);
							__builder.AddAttribute(108, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () => ToggleVisibility(rep)));
							__builder.CloseElement();
							__builder.AddMarkupContent(109, "\n                      ");
							__builder.OpenElement(110, "span");
							__builder.AddContent(111, metadata.IsPublic ? "Public" : "Private");
							__builder.CloseElement();
							__builder.CloseElement();
							if (metadata.IsPublic)
							{
								__builder.OpenComponent<Button>(112);
								__builder.AddComponentParameter(113, "Size", "sm");
								__builder.AddComponentParameter(114, "Weight", "quiet");
								__builder.AddComponentParameter(115, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => CopyShareLink(rep))));
								__builder.AddAttribute(116, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
								{
									renderTreeBuilder.AddContent(117, "Copy link");
								}));
								__builder.CloseComponent();
							}
						}
						__builder.OpenComponent<Button>(118);
						__builder.AddComponentParameter(119, "Size", "sm");
						__builder.AddComponentParameter(120, "Weight", "quiet");
						__builder.AddComponentParameter(121, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => WatchReplay(rep))));
						__builder.AddAttribute(122, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(123, "Watch");
						}));
						__builder.CloseComponent();
						__builder.AddMarkupContent(124, "\n                  ");
						__builder.OpenComponent<Button>(125);
						__builder.AddComponentParameter(126, "Size", "sm");
						__builder.AddComponentParameter(127, "Weight", "quiet");
						__builder.AddComponentParameter(128, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => DownloadReplay(rep))));
						__builder.AddAttribute(129, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(130, "Download");
						}));
						__builder.CloseComponent();
						__builder.AddMarkupContent(131, "\n                  ");
						__builder.OpenComponent<Button>(132);
						__builder.AddComponentParameter(133, "Size", "sm");
						__builder.AddComponentParameter(134, "Weight", "quiet");
						__builder.AddComponentParameter(135, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => DeleteReplay(rep.Metadata.GameId))));
						__builder.AddAttribute(136, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(137, "Delete");
						}));
						__builder.CloseComponent();
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
			}
			else
			{
				if (publicError != null)
				{
					__builder.OpenElement(138, "p");
					__builder.AddAttribute(139, "class", "t-prose t-danger");
					__builder.AddContent(140, publicError);
					__builder.CloseElement();
				}
				else if (publicReplays.Count == 0 && !publicLoading)
				{
					__builder.AddMarkupContent(141, "<p class=\"t-prose t-ink-3\">\n          Nothing shared yet. Public replays show up here.\n        </p>");
				}
				else
				{
					__builder.OpenElement(142, "ul");
					__builder.AddAttribute(143, "class", "games");
					foreach (ReplayMetadataDto publicReplay in publicReplays)
					{
						ReplayMetadataDto rep2 = publicReplay;
						__builder.OpenElement(144, "li");
						__builder.AddAttribute(145, "class", "game " + OutcomeClass(rep2.Outcome));
						__builder.OpenElement(146, "div");
						__builder.AddAttribute(147, "class", "game__line");
						__builder.OpenElement(148, "span");
						__builder.AddAttribute(149, "class", "game__matchup");
						__builder.OpenElement(150, "b");
						__builder.AddContent(151, string.Join(", ", rep2.Players));
						__builder.CloseElement();
						__builder.AddMarkupContent(152, "\n                  ");
						__builder.AddMarkupContent(153, "<span class=\"game__vs\">vs</span>\n                  ");
						__builder.OpenElement(154, "b");
						__builder.AddContent(155, rep2.Villain);
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(156, "\n                ");
						__builder.OpenElement(157, "span");
						__builder.AddAttribute(158, "class", "game__when t-small t-ink-3");
						__builder.AddContent(159, rep2.RecordedAt.ToLocalTime().ToString("MMM d, yyyy"));
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(160, "\n              ");
						__builder.OpenElement(161, "div");
						__builder.AddAttribute(162, "class", "game__line game__line--sub");
						__builder.OpenElement(163, "span");
						__builder.AddAttribute(164, "class", "t-small t-ink-3");
						__builder.AddContent(165, rep2.TotalTurns);
						__builder.AddContent(166, " turns · ");
						__builder.AddContent(167, rep2.ViewCount);
						__builder.AddMarkupContent(168, " views\n");
						if (!string.IsNullOrEmpty(rep2.Outcome))
						{
							__builder.AddContent(169, " · ");
							__builder.AddContent(170, rep2.Outcome);
						}
						if (!string.IsNullOrEmpty(rep2.OwnerName))
						{
							__builder.AddContent(171, " · shared by ");
							__builder.AddContent(172, rep2.OwnerName);
						}
						__builder.CloseElement();
						__builder.AddMarkupContent(173, "\n                ");
						__builder.OpenElement(174, "span");
						__builder.AddAttribute(175, "class", "game__acts");
						__builder.OpenComponent<Button>(176);
						__builder.AddComponentParameter(177, "Size", "sm");
						__builder.AddComponentParameter(178, "Weight", "quiet");
						__builder.AddComponentParameter(179, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							WatchPublic(rep2);
						})));
						__builder.AddAttribute(180, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(181, "Watch");
						}));
						__builder.CloseComponent();
						__builder.AddMarkupContent(182, "\n                  ");
						__builder.OpenComponent<Button>(183);
						__builder.AddComponentParameter(184, "Size", "sm");
						__builder.AddComponentParameter(185, "Weight", "quiet");
						__builder.AddComponentParameter(186, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => CopyPublicLink(rep2))));
						__builder.AddAttribute(187, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(188, "Copy link");
						}));
						__builder.CloseComponent();
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					if (publicCanLoadMore)
					{
						__builder.OpenElement(189, "div");
						__builder.AddAttribute(190, "class", "pager");
						__builder.OpenComponent<Button>(191);
						__builder.AddComponentParameter(192, "Disabled", RuntimeHelpers.TypeCheck(publicLoading));
						__builder.AddComponentParameter(193, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LoadMorePublic)));
						__builder.AddAttribute(194, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(195, publicLoading ? "Loading…" : "Show more");
						}));
						__builder.CloseComponent();
						__builder.CloseElement();
					}
				}
				if (publicLoading && publicReplays.Count == 0)
				{
					__builder.AddMarkupContent(196, "<p class=\"t-prose t-ink-3\">Loading shared replays…</p>");
				}
			}
			__builder.CloseElement();
			__builder.CloseElement();
			return;
		}
		__builder.OpenElement(197, "div");
		__builder.AddAttribute(198, "class", "replay-library-container");
		__builder.OpenElement(199, "div");
		__builder.AddAttribute(200, "class", "replay-header");
		__builder.AddMarkupContent(201, "<h1>\ud83d\udcf9 Replay Library</h1>\n        ");
		__builder.OpenElement(202, "div");
		__builder.AddAttribute(203, "class", "header-actions");
		__builder.OpenElement(204, "input");
		__builder.AddAttribute(205, "class", "replay-search");
		__builder.AddAttribute(206, "type", "text");
		__builder.AddAttribute(207, "placeholder", "Search name, villain, player, or game ID…");
		__builder.AddAttribute(208, "value", BindConverter.FormatValue(searchText));
		__builder.AddAttribute(209, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			searchText = __value;
		}, searchText));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.AddMarkupContent(210, "\n            ");
		__builder.OpenElement(211, "button");
		__builder.AddAttribute(212, "class", "btn btn-primary");
		__builder.AddAttribute(213, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LoadReplayFromFile));
		__builder.AddMarkupContent(214, "<i class=\"fas fa-upload\"></i> Import Replay\n            ");
		__builder.CloseElement();
		__builder.AddMarkupContent(215, "\n            ");
		__builder.OpenComponent<InputFile>(216);
		__builder.AddComponentParameter(217, "id", "replay-file");
		__builder.AddComponentParameter(218, "style", "display: none;");
		__builder.AddComponentParameter(219, "accept", ".json,.gz");
		__builder.AddComponentParameter(220, "OnChange", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<InputFileChangeEventArgs, Task>)HandleFileSelected)));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(221, "\n\n    ");
		__builder.OpenElement(222, "div");
		__builder.AddAttribute(223, "class", "replay-content");
		if (isLoading)
		{
			__builder.AddMarkupContent(224, "<div class=\"empty-state\"><div class=\"spinner-border text-light\" role=\"status\"><span class=\"visually-hidden\">Loading...</span></div>\n                <h3>Loading Replays...</h3></div>");
		}
		else if (!string.IsNullOrEmpty(errorMessage))
		{
			__builder.OpenElement(225, "div");
			__builder.AddAttribute(226, "class", "empty-state");
			__builder.AddMarkupContent(227, "<i class=\"fas fa-exclamation-triangle fa-4x text-warning mb-3\"></i>\n                ");
			__builder.AddMarkupContent(228, "<h3>Error Loading Replays</h3>\n                ");
			__builder.OpenElement(229, "p");
			__builder.AddAttribute(230, "class", "text-danger");
			__builder.AddContent(231, errorMessage);
			__builder.CloseElement();
			__builder.AddMarkupContent(232, "\n                ");
			__builder.OpenElement(233, "button");
			__builder.AddAttribute(234, "class", "btn btn-primary mt-3");
			__builder.AddAttribute(235, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)RetryLoad));
			__builder.AddMarkupContent(236, "<i class=\"fas fa-redo\"></i> Retry\n                ");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else if (savedReplays.Count == 0)
		{
			__builder.AddMarkupContent(237, "<div class=\"empty-state\"><i class=\"fas fa-film fa-4x text-muted mb-3\"></i>\n                <h3>No Replays Saved</h3>\n                <p class=\"text-muted\">Replays will appear here after you finish a game.</p></div>");
		}
		else
		{
			List<ReplayData> list2 = (from r in savedReplays.Where(MatchesSearch)
				orderby r.Metadata.RecordedAt descending
				select r).ToList();
			if (list2.Count == 0)
			{
				__builder.OpenElement(238, "div");
				__builder.AddAttribute(239, "class", "empty-state");
				__builder.AddMarkupContent(240, "<i class=\"fas fa-search fa-4x text-muted mb-3\"></i>\n                    ");
				__builder.AddMarkupContent(241, "<h3>No Matching Replays</h3>\n                    ");
				__builder.OpenElement(242, "p");
				__builder.AddAttribute(243, "class", "text-muted");
				__builder.AddContent(244, "No replays match \"");
				__builder.AddContent(245, searchText);
				__builder.AddContent(246, "\".");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(247, "div");
			__builder.AddAttribute(248, "class", "replay-grid");
			foreach (ReplayData replay in list2)
			{
				__builder.OpenElement(249, "div");
				__builder.AddAttribute(250, "class", "replay-card");
				__builder.OpenElement(251, "div");
				__builder.AddAttribute(252, "class", "replay-card-header");
				__builder.OpenElement(253, "h4");
				__builder.AddContent(254, replay.Metadata.GameName);
				__builder.CloseElement();
				__builder.AddMarkupContent(255, "\n                            ");
				__builder.OpenElement(256, "span");
				__builder.AddAttribute(257, "class", "replay-date");
				__builder.AddContent(258, replay.Metadata.RecordedAt.ToString("MMM dd, yyyy HH:mm"));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(259, "\n                        ");
				__builder.OpenElement(260, "div");
				__builder.AddAttribute(261, "class", "replay-card-body");
				__builder.OpenElement(262, "div");
				__builder.AddAttribute(263, "class", "replay-info");
				__builder.OpenElement(264, "div");
				__builder.AddAttribute(265, "class", "info-row");
				__builder.AddMarkupContent(266, "<i class=\"fas fa-users\"></i>\n                                    ");
				__builder.OpenElement(267, "span");
				__builder.AddContent(268, string.Join(", ", replay.Metadata.Players));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(269, "\n                                ");
				__builder.OpenElement(270, "div");
				__builder.AddAttribute(271, "class", "info-row");
				__builder.AddMarkupContent(272, "<i class=\"fas fa-skull\"></i>\n                                    ");
				__builder.OpenElement(273, "span");
				__builder.AddContent(274, "vs ");
				__builder.AddContent(275, replay.Metadata.Villain);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(276, "\n                                ");
				__builder.OpenElement(277, "div");
				__builder.AddAttribute(278, "class", "info-row");
				__builder.AddMarkupContent(279, "<i class=\"fas fa-clock\"></i>\n                                    ");
				__builder.OpenElement(280, "span");
				__builder.AddContent(281, "Turn ");
				__builder.AddContent(282, replay.Metadata.TotalTurns);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(283, "\n                                ");
				__builder.OpenElement(284, "div");
				__builder.AddAttribute(285, "class", "info-row");
				__builder.AddMarkupContent(286, "<i class=\"fas fa-film\"></i>\n                                    ");
				__builder.OpenElement(287, "span");
				__builder.AddContent(288, replay.Frames.Count);
				__builder.AddContent(289, " frames");
				__builder.CloseElement();
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(replay.Metadata.Outcome))
				{
					__builder.OpenElement(290, "div");
					__builder.AddAttribute(291, "class", "info-row");
					__builder.AddMarkupContent(292, "<i class=\"fas fa-trophy\"></i>\n                                        ");
					__builder.OpenElement(293, "span");
					__builder.AddContent(294, replay.Metadata.Outcome);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(replay.Metadata.ServerId) && (replay.Metadata.IsOwner || isAdmin))
				{
					__builder.OpenElement(295, "div");
					__builder.AddAttribute(296, "class", "replay-card-share");
					__builder.OpenElement(297, "label");
					__builder.AddAttribute(298, "class", "share-toggle");
					__builder.AddAttribute(299, "title", "Anyone with the link can watch a public replay");
					__builder.OpenElement(300, "input");
					__builder.AddAttribute(301, "type", "checkbox");
					__builder.AddAttribute(302, "checked", replay.Metadata.IsPublic);
					__builder.AddAttribute(303, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () => ToggleVisibility(replay)));
					__builder.CloseElement();
					__builder.AddMarkupContent(304, "\n                                    ");
					__builder.OpenElement(305, "span");
					__builder.AddContent(306, replay.Metadata.IsPublic ? "Public" : "Private");
					__builder.CloseElement();
					__builder.CloseElement();
					if (replay.Metadata.IsPublic)
					{
						__builder.OpenElement(307, "button");
						__builder.AddAttribute(308, "class", "btn btn-sm btn-secondary");
						__builder.AddAttribute(309, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => CopyShareLink(replay)));
						__builder.AddMarkupContent(310, "<i class=\"fas fa-link\"></i> Copy link\n                                    ");
						__builder.CloseElement();
						__builder.AddMarkupContent(311, "\n                                    ");
						__builder.OpenElement(312, "span");
						__builder.AddAttribute(313, "class", "view-count");
						__builder.AddAttribute(314, "title", "Views");
						__builder.AddMarkupContent(315, "<i class=\"fas fa-eye\"></i> ");
						__builder.AddContent(316, replay.Metadata.ViewCount);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.OpenElement(317, "div");
				__builder.AddAttribute(318, "class", "replay-card-footer");
				__builder.OpenElement(319, "button");
				__builder.AddAttribute(320, "class", "btn btn-sm btn-primary");
				__builder.AddAttribute(321, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => WatchReplay(replay)));
				__builder.AddMarkupContent(322, "<i class=\"fas fa-play\"></i> Watch\n                            ");
				__builder.CloseElement();
				__builder.AddMarkupContent(323, "\n                            ");
				__builder.OpenElement(324, "button");
				__builder.AddAttribute(325, "class", "btn btn-sm btn-secondary");
				__builder.AddAttribute(326, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DownloadReplay(replay)));
				__builder.AddMarkupContent(327, "<i class=\"fas fa-download\"></i> Export\n                            ");
				__builder.CloseElement();
				__builder.AddMarkupContent(328, "\n                            ");
				__builder.OpenElement(329, "button");
				__builder.AddAttribute(330, "class", "btn btn-sm btn-danger");
				__builder.AddAttribute(331, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DeleteReplay(replay.Metadata.GameId)));
				__builder.AddMarkupContent(332, "<i class=\"fas fa-trash\"></i> Delete\n                            ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(333, "<style>\n    .replay-library-container {\n        min-height: 100vh;\n        background: linear-gradient(135deg, #1a1a2e 0%, #0f0f1e 100%);\n        padding: 2rem;\n    }\n\n    .replay-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 2rem;\n        padding-bottom: 1rem;\n        border-bottom: 1px solid rgba(255, 255, 255, 0.1);\n    }\n\n    .replay-header h1 {\n        color: white;\n        margin: 0;\n        font-size: 2rem;\n    }\n\n    .header-actions {\n        display: flex;\n        gap: 1rem;\n    }\n\n    .replay-content {\n        max-width: 1400px;\n        margin: 0 auto;\n    }\n\n    .empty-state {\n        text-align: center;\n        padding: 4rem 2rem;\n        color: white;\n    }\n\n    .replay-grid {\n        display: grid;\n        grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));\n        gap: 1.5rem;\n    }\n\n    .replay-card {\n        background: rgba(255, 255, 255, 0.05);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 12px;\n        overflow: hidden;\n        transition: all 0.3s ease;\n    }\n\n    .replay-card:hover {\n        background: rgba(255, 255, 255, 0.08);\n        border-color: rgba(255, 255, 255, 0.2);\n        transform: translateY(-4px);\n        box-shadow: 0 8px 24px rgba(0, 0, 0, 0.4);\n    }\n\n    .replay-card-header {\n        padding: 1rem 1.25rem;\n        background: rgba(255, 0, 0, 0.1);\n        border-bottom: 1px solid rgba(255, 255, 255, 0.1);\n    }\n\n    .replay-card-header h4 {\n        margin: 0;\n        color: white;\n        font-size: 1.1rem;\n    }\n\n    .replay-date {\n        color: rgba(255, 255, 255, 0.6);\n        font-size: 0.85rem;\n    }\n\n    .replay-card-body {\n        padding: 1.25rem;\n    }\n\n    .replay-info {\n        display: flex;\n        flex-direction: column;\n        gap: 0.75rem;\n    }\n\n    .info-row {\n        display: flex;\n        align-items: center;\n        gap: 0.75rem;\n        color: rgba(255, 255, 255, 0.8);\n        font-size: 0.9rem;\n    }\n\n    .info-row i {\n        width: 20px;\n        color: rgba(255, 255, 255, 0.5);\n    }\n\n    .replay-card-share {\n        padding: 0.6rem 1.25rem;\n        background: rgba(0, 0, 0, 0.12);\n        border-top: 1px solid rgba(255, 255, 255, 0.06);\n        display: flex;\n        align-items: center;\n        gap: 0.75rem;\n        flex-wrap: wrap;\n        color: rgba(255, 255, 255, 0.8);\n        font-size: 0.85rem;\n    }\n\n    .share-toggle {\n        display: flex;\n        align-items: center;\n        gap: 0.4rem;\n        cursor: pointer;\n        margin: 0;\n        user-select: none;\n    }\n\n    .share-toggle input {\n        cursor: pointer;\n    }\n\n    .view-count {\n        color: rgba(255, 255, 255, 0.6);\n        margin-left: auto;\n    }\n\n    .replay-card-footer {\n        padding: 1rem 1.25rem;\n        background: rgba(0, 0, 0, 0.2);\n        display: flex;\n        gap: 0.5rem;\n        justify-content: center;\n    }\n\n    .btn {\n        padding: 0.5rem 1rem;\n        border: none;\n        border-radius: 6px;\n        cursor: pointer;\n        font-weight: 500;\n        transition: all 0.2s ease;\n        color: white;\n    }\n\n    .btn-primary {\n        background: linear-gradient(135deg, #ff0000, #cc0000);\n    }\n\n    .btn-primary:hover {\n        background: linear-gradient(135deg, #ff3333, #ff0000);\n        transform: translateY(-2px);\n    }\n\n    .btn-secondary {\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 255, 255, 0.2);\n    }\n\n    .btn-secondary:hover {\n        background: rgba(255, 255, 255, 0.15);\n    }\n\n    .btn-danger {\n        background: rgba(255, 0, 0, 0.2);\n        border: 1px solid rgba(255, 0, 0, 0.3);\n    }\n\n    .btn-danger:hover {\n        background: rgba(255, 0, 0, 0.3);\n    }\n\n    .btn-sm {\n        padding: 0.35rem 0.75rem;\n        font-size: 0.85rem;\n    }\n\n    .replay-search {\n        padding: 0.5rem 0.75rem;\n        background: rgba(255, 255, 255, 0.08);\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        border-radius: 6px;\n        color: white;\n        min-width: 260px;\n    }\n\n    .replay-search::placeholder {\n        color: rgba(255, 255, 255, 0.4);\n    }\n</style>");
	}

	private async Task ShowPublic()
	{
		tab = "public";
		if (!publicLoaded)
		{
			publicLoaded = true;
			await LoadPublicPage();
		}
	}

	private async Task LoadMorePublic()
	{
		publicPage++;
		await LoadPublicPage();
	}

	private async Task LoadPublicPage()
	{
		publicLoading = true;
		publicError = null;
		StateHasChanged();
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, $"api/replay/public?page={publicPage}&pageSize={30}");
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				List<ReplayMetadataDto> list = (await httpResponseMessage.Content.ReadFromJsonAsync<List<ReplayMetadataDto>>()) ?? new List<ReplayMetadataDto>();
				publicReplays.AddRange(list);
				publicCanLoadMore = list.Count == 30;
			}
			else
			{
				publicError = "Could not load shared replays.";
			}
		}
		catch (Exception ex)
		{
			publicError = "Failed to load shared replays: " + ex.Message;
		}
		finally
		{
			publicLoading = false;
			StateHasChanged();
		}
	}

	private static string OutcomeClass(string? outcome)
	{
		if (!string.Equals(outcome, "Victory", StringComparison.OrdinalIgnoreCase))
		{
			if (!string.Equals(outcome, "Defeat", StringComparison.OrdinalIgnoreCase))
			{
				return "";
			}
			return "is-lost";
		}
		return "is-won";
	}

	private void WatchPublic(ReplayMetadataDto r)
	{
		Navigation.NavigateTo("/replay/" + r.Id);
	}

	private async Task CopyPublicLink(ReplayMetadataDto r)
	{
		try
		{
			string text = Navigation.BaseUri.TrimEnd('/') + "/replay/" + r.Id;
			await JSRuntime.InvokeVoidAsync("navigator.clipboard.writeText", text);
			ToastService.ShowSuccess("Share link copied to clipboard!");
		}
		catch
		{
			ToastService.ShowError("Could not copy the link.");
		}
	}

	protected override async Task OnInitializedAsync()
	{
		isAdmin = (await AuthState.GetAuthenticationStateAsync()).User?.IsInRole("Admin") ?? false;
		await LoadSavedReplays();
		isLoading = false;
	}

	private bool MatchesSearch(ReplayData replay)
	{
		if (string.IsNullOrWhiteSpace(searchText))
		{
			return true;
		}
		string term = searchText.Trim();
		ReplayMetadata metadata = replay.Metadata;
		string gameName = metadata.GameName;
		if (gameName == null || !gameName.Contains(term, StringComparison.OrdinalIgnoreCase))
		{
			string villain = metadata.Villain;
			if (villain == null || !villain.Contains(term, StringComparison.OrdinalIgnoreCase))
			{
				string gameId = metadata.GameId;
				if (gameId == null || !gameId.Contains(term, StringComparison.OrdinalIgnoreCase))
				{
					return metadata.Players?.Any((string p) => p?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false) ?? false;
				}
			}
		}
		return true;
	}

	private async Task RetryLoad()
	{
		errorMessage = null;
		isLoading = true;
		StateHasChanged();
		await LoadSavedReplays();
		isLoading = false;
		StateHasChanged();
	}

	private async Task LoadSavedReplays()
	{
		_ = 2;
		try
		{
			Console.WriteLine("[ReplayLibrary] Starting to load replays...");
			savedReplays.Clear();
			try
			{
				HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "api/replay");
				httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
				HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage);
				if (httpResponseMessage.IsSuccessStatusCode)
				{
					List<ReplayMetadataDto> list = await httpResponseMessage.Content.ReadFromJsonAsync<List<ReplayMetadataDto>>();
					if (list != null && list.Count > 0)
					{
						Console.WriteLine($"[ReplayLibrary] Found {list.Count} replays on server");
						IEnumerable<ReplayData> collection = list.Select((ReplayMetadataDto m) => new ReplayData
						{
							Metadata = new ReplayMetadata
							{
								ServerId = m.Id,
								GameId = m.GameId,
								GameName = m.GameName,
								RecordedAt = m.RecordedAt,
								TotalTurns = m.TotalTurns,
								Players = m.Players,
								Villain = m.Villain,
								Outcome = m.Outcome,
								IsPublic = m.IsPublic,
								IsOwner = m.IsOwner,
								ViewCount = m.ViewCount
							},
							Frames = Enumerable.Repeat<GameStateSnapshot>(null, m.TotalFrames).ToList(),
							Events = new List<ReplayEvent>()
						});
						savedReplays.AddRange(collection);
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine("[ReplayLibrary] Server fetch failed: " + ex.Message);
			}
			Console.WriteLine("[ReplayLibrary] Loading replays from localStorage...");
			await LoadFromLocalStorage();
		}
		catch (Exception ex2)
		{
			errorMessage = "Failed to load replays: " + ex2.Message;
			Console.Error.WriteLine($"[ReplayLibrary] Error loading replays: {ex2}");
		}
	}

	private async Task LoadFromLocalStorage()
	{
		_ = 1;
		try
		{
			Console.WriteLine("[ReplayLibrary] Loading from localStorage...");
			List<string> list = await GetReplayKeysFromLocalStorage();
			Console.WriteLine($"[ReplayLibrary] Found {list.Count} replay keys in localStorage");
			HashSet<string> existingIds = savedReplays.Select((ReplayData r) => r.Metadata.GameId).ToHashSet();
			int addedCount = 0;
			foreach (string key in list)
			{
				try
				{
					Console.WriteLine("[ReplayLibrary] Loading replay with key: " + key);
					string text = await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "localStorage.getItem", new object[1] { key });
					if (string.IsNullOrEmpty(text))
					{
						continue;
					}
					Console.WriteLine($"[ReplayLibrary] Replay JSON length: {text.Length}");
					ReplayData replayData = JsonSerializer.Deserialize<ReplayData>(text);
					if (replayData != null)
					{
						if (!existingIds.Contains(replayData.Metadata.GameId))
						{
							savedReplays.Add(replayData);
							existingIds.Add(replayData.Metadata.GameId);
							addedCount++;
							Console.WriteLine("[ReplayLibrary] Successfully loaded replay: " + replayData.Metadata.GameName);
						}
						else
						{
							Console.WriteLine("[ReplayLibrary] Skipping duplicate replay: " + replayData.Metadata.GameName);
						}
					}
				}
				catch (Exception ex)
				{
					Console.Error.WriteLine("[ReplayLibrary] Failed to load replay " + key + ": " + ex.Message);
				}
			}
			Console.WriteLine($"[ReplayLibrary] Added {addedCount} replays from localStorage (total: {savedReplays.Count})");
		}
		catch (Exception ex2)
		{
			Console.Error.WriteLine("[ReplayLibrary] Failed to load from localStorage: " + ex2.Message);
		}
	}

	private async Task<List<string>> GetReplayKeysFromLocalStorage()
	{
		List<string> keys = new List<string>();
		try
		{
			Console.WriteLine("Getting replay keys from localStorage...");
			int length = await JSRuntimeExtensions.InvokeAsync<int>(JSRuntime, "eval", new object[1] { "localStorage.length" });
			Console.WriteLine($"localStorage has {length} total items");
			for (int i = 0; i < length; i++)
			{
				try
				{
					string text = await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "eval", new object[1] { $"localStorage.key({i})" });
					if (text != null && text.StartsWith("replay_"))
					{
						keys.Add(text);
						Console.WriteLine("Found replay key: " + text);
					}
				}
				catch (Exception ex)
				{
					Console.Error.WriteLine($"Error getting localStorage key at index {i}: {ex.Message}");
				}
			}
		}
		catch
		{
		}
		return keys;
	}

	private async Task WatchReplay(ReplayData replay)
	{
		_ = 2;
		try
		{
			if (replay.Frames == null || replay.Frames.Count == 0 || replay.Frames.All((GameStateSnapshot f) => f == null))
			{
				Console.WriteLine("[ReplayLibrary] Loading full replay data for " + replay.Metadata.GameId);
				string text = await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "localStorage.getItem", new object[1] { "replay_" + replay.Metadata.GameId });
				if (!string.IsNullOrEmpty(text))
				{
					ReplayData replayData = JsonSerializer.Deserialize<ReplayData>(text);
					if (replayData != null)
					{
						List<GameStateSnapshot> frames = replayData.Frames;
						if (frames != null && frames.Count > 0)
						{
							replay = replayData;
							Console.WriteLine($"[ReplayLibrary] Loaded full replay from localStorage with {replay.Frames.Count} frames");
						}
					}
				}
				if ((replay.Frames == null || replay.Frames.Count == 0 || replay.Frames.All((GameStateSnapshot f) => f == null)) && !string.IsNullOrEmpty(replay.Metadata.ServerId))
				{
					Console.WriteLine("[ReplayLibrary] Fetching full replay from server: " + replay.Metadata.ServerId);
					try
					{
						ReplayData replayData2 = await Http.GetFromJsonAsync<ReplayData>("api/replay/" + replay.Metadata.ServerId);
						if (replayData2 != null)
						{
							List<GameStateSnapshot> frames2 = replayData2.Frames;
							if (frames2 != null && frames2.Count > 0)
							{
								replay = replayData2;
								Console.WriteLine($"[ReplayLibrary] Loaded full replay from server with {replay.Frames.Count} frames");
							}
						}
					}
					catch (Exception ex)
					{
						Console.Error.WriteLine("[ReplayLibrary] Failed to fetch from server: " + ex.Message);
					}
				}
				if (replay.Frames == null || replay.Frames.Count == 0 || replay.Frames.All((GameStateSnapshot f) => f == null))
				{
					ToastService.ShowError("Could not load replay data");
					return;
				}
			}
			await ReplayService.LoadReplay(replay);
			Navigation.NavigateTo("/replay-viewer");
		}
		catch (Exception ex2)
		{
			Console.Error.WriteLine($"[ReplayLibrary] Error loading replay: {ex2}");
			ToastService.ShowError("Failed to load replay: " + ex2.Message);
		}
	}

	private async Task ToggleVisibility(ReplayData replay)
	{
		string serverId = replay.Metadata.ServerId;
		if (string.IsNullOrEmpty(serverId))
		{
			return;
		}
		bool newValue = !replay.Metadata.IsPublic;
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Put, "api/replay/" + serverId + "/visibility")
			{
				Content = JsonContent.Create(newValue)
			};
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			if ((await Http.SendAsync(httpRequestMessage)).IsSuccessStatusCode)
			{
				replay.Metadata.IsPublic = newValue;
				ToastService.ShowSuccess(newValue ? "Replay is now public — anyone with the link can watch it." : "Replay is now private.");
				if (newValue)
				{
					await CopyShareLink(replay);
				}
			}
			else
			{
				ToastService.ShowError("Failed to update sharing setting.");
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Failed to update sharing: " + ex.Message);
		}
		StateHasChanged();
	}

	private async Task CopyShareLink(ReplayData replay)
	{
		string serverId = replay.Metadata.ServerId;
		if (string.IsNullOrEmpty(serverId))
		{
			return;
		}
		try
		{
			string text = Navigation.BaseUri.TrimEnd('/') + "/replay/" + serverId;
			await JSRuntime.InvokeVoidAsync("navigator.clipboard.writeText", text);
			ToastService.ShowSuccess("Share link copied to clipboard!");
		}
		catch
		{
			ToastService.ShowError("Failed to copy link");
		}
	}

	private async Task DownloadReplay(ReplayData replay)
	{
		try
		{
			string text = JsonSerializer.Serialize(replay);
			string text2 = $"replay_{replay.Metadata.GameId}_{DateTime.Now:yyyyMMdd_HHmmss}.json";
			await JSRuntime.InvokeVoidAsync("downloadFile", text2, text);
			ToastService.ShowSuccess("Replay exported successfully");
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Failed to export replay: " + ex.Message);
		}
	}

	private async Task DeleteReplay(string gameId)
	{
		_ = 1;
		try
		{
			await JSRuntime.InvokeVoidAsync("localStorage.removeItem", "replay_" + gameId);
			await LoadSavedReplays();
			ToastService.ShowInfo("Replay deleted");
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Failed to delete replay: " + ex.Message);
		}
	}

	private async Task LoadReplayFromFile()
	{
		await JSRuntime.InvokeVoidAsync("eval", "document.getElementById('replay-file')?.click()");
	}

	private async Task HandleFileSelected(InputFileChangeEventArgs e)
	{
		IBrowserFile file = e.File;
		if (file.Size > 104857600)
		{
			ToastService.ShowError("That file is over 100 MB, too big to open here.");
			return;
		}
		try
		{
			await using Stream stream = file.OpenReadStream(104857600L);
			if (await ReplayService.LoadReplayFromFile(stream))
			{
				Navigation.NavigateTo("/replay-viewer");
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Could not open " + file.Name + ": " + ex.Message);
		}
	}
}
