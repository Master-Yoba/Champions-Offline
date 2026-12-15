using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Route("/campaigns/{CampaignId}")]
public class Campaign : ComponentBase
{
	private bool loaded;

	private bool isAuthenticated;

	private bool busy;

	private bool startExpert;

	private bool startDeckRestrictions;

	private int startStandardTier = 1;

	private int startExpertTier;

	private string startStyle = "solo";

	private string startName = "";

	private string? error;

	private string? startError;

	private CampaignDetailDto? campaign;

	[Parameter]
	public string CampaignId { get; set; } = string.Empty;

	private string LoginHref => "/login?returnUrl=" + Uri.EscapeDataString("/campaigns/" + CampaignId);

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, campaign?.Title ?? "Campaign");
			renderTreeBuilder.AddContent(3, " - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(4, "\n\n\n");
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "page");
		__builder.OpenElement(7, "div");
		__builder.AddAttribute(8, "class", "page__inner cmp");
		__builder.OpenElement(9, "a");
		__builder.AddAttribute(10, "class", "cmp__back t-label");
		__builder.AddAttribute(11, "href", "/campaigns");
		__builder.OpenComponent<Glyph>(12);
		__builder.AddComponentParameter(13, "Name", "chevron-right");
		__builder.AddComponentParameter(14, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(15, "Class", "cmp__backicon");
		__builder.CloseComponent();
		__builder.AddContent(16, " Campaigns");
		__builder.CloseElement();
		if (!loaded)
		{
			__builder.AddMarkupContent(17, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (!isAuthenticated)
		{
			__builder.AddMarkupContent(18, "<p class=\"t-prose\">Campaigns save your progress, so you need an account to play one.</p>\n      ");
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "style", "margin-top:var(--s-4)");
			__builder.OpenComponent<Button>(21);
			__builder.AddComponentParameter(22, "Href", RuntimeHelpers.TypeCheck(LoginHref));
			__builder.AddComponentParameter(23, "Weight", "primary");
			__builder.AddAttribute(24, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(25, "Sign in");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		else if (campaign == null)
		{
			__builder.OpenElement(26, "p");
			__builder.AddAttribute(27, "class", "t-prose t-ink-3");
			__builder.AddContent(28, error ?? "That campaign could not be found.");
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(29, "header");
			__builder.AddAttribute(30, "class", "cmp__head");
			__builder.OpenElement(31, "h1");
			__builder.AddAttribute(32, "class", "page__title");
			__builder.AddContent(33, campaign.Title);
			__builder.CloseElement();
			if (campaign.IsOfficial)
			{
				__builder.OpenElement(34, "p");
				__builder.AddAttribute(35, "class", "cmp__credit t-small t-ink-3");
				__builder.AddMarkupContent(36, "Official campaign · ");
				__builder.OpenElement(37, "b");
				__builder.AddContent(38, campaign.BoxName);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(39, "p");
				__builder.AddAttribute(40, "class", "cmp__credit t-small t-ink-3");
				__builder.AddMarkupContent(41, "\n            By ");
				__builder.OpenElement(42, "b");
				__builder.AddContent(43, campaign.Creator);
				__builder.CloseElement();
				__builder.AddMarkupContent(44, " —\n            ");
				__builder.OpenElement(45, "a");
				__builder.AddAttribute(46, "href", campaign.OriginUrl);
				__builder.AddAttribute(47, "target", "_blank");
				__builder.AddAttribute(48, "rel", "noopener noreferrer");
				__builder.AddContent(49, campaign.Origin);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (!string.IsNullOrWhiteSpace(campaign.Introduction))
			{
				__builder.OpenElement(50, "div");
				__builder.AddAttribute(51, "class", "cmp__intro");
				__builder.AddContent(52, Paragraphs(campaign.Introduction));
				__builder.CloseElement();
			}
			if (campaign.CampaignRules.Count > 0)
			{
				__builder.OpenComponent<Panel>(53);
				__builder.AddComponentParameter(54, "Title", "Campaign rules");
				__builder.AddComponentParameter(55, "Class", "cmp__rules");
				__builder.AddAttribute(56, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenElement(57, "ul");
					renderTreeBuilder.AddAttribute(58, "class", "cmp__ruleslist t-prose");
					foreach (string campaignRule in campaign.CampaignRules)
					{
						renderTreeBuilder.OpenElement(59, "li");
						renderTreeBuilder.AddContent(60, campaignRule);
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
				}));
				__builder.CloseComponent();
			}
			if (campaign.Runs.Count > 0)
			{
				__builder.OpenComponent<Panel>(61);
				__builder.AddComponentParameter(62, "Title", "Your runs");
				__builder.AddComponentParameter(63, "Class", "cmp__rules");
				__builder.AddAttribute(64, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenElement(65, "ul");
					renderTreeBuilder.AddAttribute(66, "class", "cmps__runs");
					foreach (CampaignRunDto run in campaign.Runs)
					{
						renderTreeBuilder.OpenElement(67, "li");
						renderTreeBuilder.OpenElement(68, "a");
						renderTreeBuilder.AddAttribute(69, "class", "cmps__run");
						renderTreeBuilder.AddAttribute(70, "href", $"/campaigns/run/{run.Id}");
						renderTreeBuilder.OpenElement(71, "span");
						renderTreeBuilder.AddAttribute(72, "class", "cmps__runname");
						renderTreeBuilder.OpenElement(73, "b");
						renderTreeBuilder.AddContent(74, string.IsNullOrWhiteSpace(run.Name) ? $"Run started {run.CreatedAt.ToLocalTime():d MMM yyyy}" : run.Name);
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(75, "\n                  ");
						renderTreeBuilder.OpenElement(76, "span");
						renderTreeBuilder.AddAttribute(77, "class", "cmps__runmeta t-small t-ink-3");
						renderTreeBuilder.OpenElement(78, "span");
						renderTreeBuilder.AddAttribute(79, "class", "crun__status crun__status--" + run.Status.ToLowerInvariant());
						renderTreeBuilder.AddContent(80, (run.Status == "Active") ? "In progress" : run.Status);
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(81, "\n                    ");
						renderTreeBuilder.OpenElement(82, "span");
						renderTreeBuilder.AddContent(83, (run.Status == "Active") ? $"Chapter {run.ChapterIndex + 1} of {campaign.ChapterCount}" : $"{Math.Min(run.ChapterIndex, campaign.ChapterCount)} of {campaign.ChapterCount} chapters");
						renderTreeBuilder.CloseElement();
						if (run.IsPractice)
						{
							renderTreeBuilder.AddMarkupContent(84, "<span>Practice</span>");
						}
						if (run.IsExpert)
						{
							renderTreeBuilder.AddMarkupContent(85, "<span>Expert campaign</span>");
						}
						renderTreeBuilder.OpenElement(86, "span");
						renderTreeBuilder.AddContent(87, CampaignRun.DifficultyLabel(run.StandardTier, run.ExpertTier));
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(88, "\n                  ");
						renderTreeBuilder.OpenComponent<Glyph>(89);
						renderTreeBuilder.AddComponentParameter(90, "Name", "chevron-right");
						renderTreeBuilder.AddComponentParameter(91, "Size", RuntimeHelpers.TypeCheck(16));
						renderTreeBuilder.AddComponentParameter(92, "Class", "cmps__rungo");
						renderTreeBuilder.CloseComponent();
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
				}));
				__builder.CloseComponent();
			}
			__builder.OpenComponent<Panel>(93);
			__builder.AddComponentParameter(94, "Title", RuntimeHelpers.TypeCheck((campaign.Runs.Count > 0) ? "Start another run" : "Begin"));
			__builder.AddComponentParameter(95, "Class", "cmp__begin");
			__builder.AddAttribute(96, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddMarkupContent(97, "<p class=\"t-prose t-ink-2\">\n          Your hero is fixed once you play the first chapter. Your deck is not, so you can\n          change it between chapters. You can keep several runs of one campaign going.\n        </p>\n\n        ");
				renderTreeBuilder.OpenElement(98, "label");
				renderTreeBuilder.AddAttribute(99, "class", "field cmp__field");
				renderTreeBuilder.AddMarkupContent(100, "<span class=\"t-label\">Name (optional)</span>\n          ");
				renderTreeBuilder.OpenElement(101, "input");
				renderTreeBuilder.AddAttribute(102, "class", "field__input");
				renderTreeBuilder.AddAttribute(103, "type", "text");
				renderTreeBuilder.AddAttribute(104, "maxlength", "100");
				renderTreeBuilder.AddAttribute(105, "placeholder", "e.g. Cap and Widow, second try");
				renderTreeBuilder.AddAttribute(106, "value", BindConverter.FormatValue(startName));
				renderTreeBuilder.AddAttribute(107, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					startName = __value;
				}, startName));
				renderTreeBuilder.SetUpdatesAttributeName("value");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(108, "\n\n        ");
				renderTreeBuilder.OpenElement(109, "label");
				renderTreeBuilder.AddAttribute(110, "class", "cmp__expert");
				renderTreeBuilder.OpenElement(111, "input");
				renderTreeBuilder.AddAttribute(112, "type", "checkbox");
				renderTreeBuilder.AddAttribute(113, "checked", BindConverter.FormatValue(startExpert));
				renderTreeBuilder.AddAttribute(114, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((bool __value) =>
				{
					startExpert = __value;
					return RuntimeHelpers.InvokeAsynchronousDelegate((Action)ExpertToggled);
				}, startExpert), startExpert));
				renderTreeBuilder.SetUpdatesAttributeName("checked");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(115, "\n          ");
				renderTreeBuilder.AddMarkupContent(116, "<span><b>Expert campaign</b>\n            <span class=\"t-small t-ink-3 cmp__experthelp\">\n              The campaign's expert rules: you start each chapter with the health you had left at\n              the end of the last one, plus any expert steps the campaign has.\n            </span></span>");
				renderTreeBuilder.CloseElement();
				if (startExpert && campaign.ExpertDeckLock == "optional")
				{
					renderTreeBuilder.OpenElement(117, "label");
					renderTreeBuilder.AddAttribute(118, "class", "cmp__expert");
					renderTreeBuilder.OpenElement(119, "input");
					renderTreeBuilder.AddAttribute(120, "type", "checkbox");
					renderTreeBuilder.AddAttribute(121, "checked", BindConverter.FormatValue(startDeckRestrictions));
					renderTreeBuilder.AddAttribute(122, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
					{
						startDeckRestrictions = __value;
					}, startDeckRestrictions));
					renderTreeBuilder.SetUpdatesAttributeName("checked");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(123, "\n            ");
					renderTreeBuilder.AddMarkupContent(124, "<span><b>Deck customization restrictions</b>\n              <span class=\"t-small t-ink-3 cmp__experthelp\">\n                Optional expert rule: your aspect and basic cards are fixed from the first chapter. Campaign cards can still be added.\n              </span></span>");
					renderTreeBuilder.CloseElement();
				}
				else if (startExpert && campaign.ExpertDeckLock == "mandatory")
				{
					renderTreeBuilder.AddMarkupContent(125, "<p class=\"t-small t-ink-3\">\n            On the expert rules your aspect and basic cards are fixed from the first chapter. Campaign cards can still be added.\n          </p>");
				}
				renderTreeBuilder.OpenElement(126, "div");
				renderTreeBuilder.AddAttribute(127, "class", "rnd__diff");
				renderTreeBuilder.OpenElement(128, "label");
				renderTreeBuilder.AddMarkupContent(129, "\n            Standard set\n            ");
				renderTreeBuilder.OpenElement(130, "select");
				renderTreeBuilder.AddAttribute(131, "value", BindConverter.FormatValue(startStandardTier));
				renderTreeBuilder.AddAttribute(132, "onchange", EventCallback.Factory.CreateBinder(this, (int __value) =>
				{
					startStandardTier = __value;
				}, startStandardTier));
				renderTreeBuilder.SetUpdatesAttributeName("value");
				renderTreeBuilder.OpenElement(133, "option");
				renderTreeBuilder.AddAttribute(134, "value", "1");
				renderTreeBuilder.AddContent(135, "I");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(136, "\n              ");
				renderTreeBuilder.OpenElement(137, "option");
				renderTreeBuilder.AddAttribute(138, "value", "2");
				renderTreeBuilder.AddContent(139, "II (harder)");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(140, "\n              ");
				renderTreeBuilder.OpenElement(141, "option");
				renderTreeBuilder.AddAttribute(142, "value", "3");
				renderTreeBuilder.AddContent(143, "III");
				renderTreeBuilder.CloseElement();
				if (campaign.SkrullDifficultySets)
				{
					renderTreeBuilder.OpenElement(144, "option");
					renderTreeBuilder.AddAttribute(145, "value", "4");
					renderTreeBuilder.AddContent(146, "Standard Skrull");
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(147, "\n          ");
				renderTreeBuilder.OpenElement(148, "label");
				renderTreeBuilder.AddMarkupContent(149, "\n            Expert set\n            ");
				renderTreeBuilder.OpenElement(150, "select");
				renderTreeBuilder.AddAttribute(151, "value", BindConverter.FormatValue(startExpertTier));
				renderTreeBuilder.AddAttribute(152, "onchange", EventCallback.Factory.CreateBinder(this, (int __value) =>
				{
					startExpertTier = __value;
				}, startExpertTier));
				renderTreeBuilder.SetUpdatesAttributeName("value");
				renderTreeBuilder.OpenElement(153, "option");
				renderTreeBuilder.AddAttribute(154, "value", "0");
				renderTreeBuilder.AddContent(155, "None");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(156, "\n              ");
				renderTreeBuilder.OpenElement(157, "option");
				renderTreeBuilder.AddAttribute(158, "value", "1");
				renderTreeBuilder.AddContent(159, "Expert I");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(160, "\n              ");
				renderTreeBuilder.OpenElement(161, "option");
				renderTreeBuilder.AddAttribute(162, "value", "2");
				renderTreeBuilder.AddContent(163, "Expert II");
				renderTreeBuilder.CloseElement();
				if (campaign.SkrullDifficultySets)
				{
					renderTreeBuilder.OpenElement(164, "option");
					renderTreeBuilder.AddAttribute(165, "value", "3");
					renderTreeBuilder.AddContent(166, "Expert Skrull");
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(167, "\n\n        ");
				renderTreeBuilder.OpenElement(168, "fieldset");
				renderTreeBuilder.AddAttribute(169, "class", "cmp__style");
				renderTreeBuilder.AddMarkupContent(170, "<legend class=\"t-label\">How you'll play</legend>\n          ");
				renderTreeBuilder.OpenElement(171, "label");
				renderTreeBuilder.AddAttribute(172, "class", "crun__mode");
				renderTreeBuilder.OpenElement(173, "input");
				renderTreeBuilder.AddAttribute(174, "type", "radio");
				renderTreeBuilder.AddAttribute(175, "name", "style");
				renderTreeBuilder.AddAttribute(176, "checked", startStyle == "solo");
				renderTreeBuilder.AddAttribute(177, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () =>
				{
					startStyle = "solo";
				}));
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(178, "\n            ");
				renderTreeBuilder.AddMarkupContent(179, "<span><b>Solo</b> <span class=\"t-small t-ink-3\">One hero: yours.</span></span>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(180, "\n          ");
				renderTreeBuilder.OpenElement(181, "label");
				renderTreeBuilder.AddAttribute(182, "class", "crun__mode");
				renderTreeBuilder.OpenElement(183, "input");
				renderTreeBuilder.AddAttribute(184, "type", "radio");
				renderTreeBuilder.AddAttribute(185, "name", "style");
				renderTreeBuilder.AddAttribute(186, "checked", startStyle == "hands");
				renderTreeBuilder.AddAttribute(187, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () =>
				{
					startStyle = "hands";
				}));
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(188, "\n            ");
				renderTreeBuilder.AddMarkupContent(189, "<span><b>Multi-handed</b> <span class=\"t-small t-ink-3\">You play two to four heroes on this screen.</span></span>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(190, "\n          ");
				renderTreeBuilder.OpenElement(191, "label");
				renderTreeBuilder.AddAttribute(192, "class", "crun__mode");
				renderTreeBuilder.OpenElement(193, "input");
				renderTreeBuilder.AddAttribute(194, "type", "radio");
				renderTreeBuilder.AddAttribute(195, "name", "style");
				renderTreeBuilder.AddAttribute(196, "checked", startStyle == "table");
				renderTreeBuilder.AddAttribute(197, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () =>
				{
					startStyle = "table";
				}));
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(198, "\n            ");
				renderTreeBuilder.AddMarkupContent(199, "<span><b>Online</b> <span class=\"t-small t-ink-3\">You get an invite code; each friend joins and plays their own hero.</span></span>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				if (!string.IsNullOrEmpty(startError))
				{
					renderTreeBuilder.OpenElement(200, "p");
					renderTreeBuilder.AddAttribute(201, "class", "chap__seaterr t-small");
					renderTreeBuilder.AddContent(202, startError);
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.OpenElement(203, "div");
				renderTreeBuilder.AddAttribute(204, "class", "cmp__beginact");
				renderTreeBuilder.OpenComponent<Button>(205);
				renderTreeBuilder.AddComponentParameter(206, "Weight", "primary");
				renderTreeBuilder.AddComponentParameter(207, "Disabled", RuntimeHelpers.TypeCheck(busy));
				renderTreeBuilder.AddComponentParameter(208, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)StartRun)));
				renderTreeBuilder.AddAttribute(209, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(210, busy ? "Starting…" : "Start this campaign");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
				if (campaign.CanHandSetup)
				{
					renderTreeBuilder.OpenElement(211, "p");
					renderTreeBuilder.AddAttribute(212, "class", "t-small t-ink-3 cmp__handsetup");
					renderTreeBuilder.AddMarkupContent(213, "\n            Part-way through it on paper? ");
					renderTreeBuilder.OpenElement(214, "a");
					renderTreeBuilder.AddAttribute(215, "href", "/campaigns/" + CampaignId + "/set-up");
					renderTreeBuilder.AddContent(216, "Set up a practice run from your campaign log");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(217, ".\n          ");
					renderTreeBuilder.CloseElement();
				}
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(218, "<h2 class=\"cmps__section t-label t-label--lg\">Chapters</h2>\n      ");
			__builder.OpenElement(219, "ol");
			__builder.AddAttribute(220, "class", "cmp__chapters");
			foreach (CampaignChapterDto chapter in campaign.Chapters)
			{
				__builder.OpenElement(221, "li");
				__builder.AddAttribute(222, "class", "chap");
				__builder.OpenElement(223, "div");
				__builder.AddAttribute(224, "class", "chap__head");
				__builder.OpenElement(225, "span");
				__builder.AddAttribute(226, "class", "chap__num t-label");
				__builder.AddContent(227, "Chapter ");
				__builder.AddContent(228, chapter.Number);
				__builder.CloseElement();
				__builder.AddMarkupContent(229, "\n              ");
				__builder.OpenElement(230, "h3");
				__builder.AddAttribute(231, "class", "chap__title");
				__builder.AddContent(232, chapter.Title);
				__builder.CloseElement();
				__builder.CloseElement();
				if (chapter.Number == 1 && !string.IsNullOrWhiteSpace(chapter.Prologue))
				{
					__builder.OpenElement(233, "div");
					__builder.AddAttribute(234, "class", "chap__prose t-ink-2");
					__builder.AddContent(235, Paragraphs(chapter.Prologue));
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static RenderFragment Paragraphs(string text)
	{
		return (RenderTreeBuilder builder) =>
		{
			int num = 0;
			string[] array = text.Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
			foreach (string text2 in array)
			{
				builder.OpenElement(num++, "p");
				builder.AddAttribute(num++, "class", "t-prose");
				builder.AddContent(num++, text2.Trim());
				builder.CloseElement();
			}
		};
	}

	protected override async Task OnInitializedAsync()
	{
		isAuthenticated = (await AuthState.GetAuthenticationStateAsync()).User.Identity?.IsAuthenticated ?? false;
		if (isAuthenticated)
		{
			try
			{
				campaign = await Http.GetFromJsonAsync<CampaignDetailDto>("api/campaigns/" + CampaignId);
				if (campaign?.SkrullDifficultySets ?? false)
				{
					startStandardTier = 4;
				}
			}
			catch (Exception ex)
			{
				error = "That campaign could not be loaded: " + ex.Message;
			}
		}
		loaded = true;
	}

	private void ExpertToggled()
	{
		CampaignDetailDto? campaignDetailDto = campaign;
		if (campaignDetailDto != null && campaignDetailDto.SkrullDifficultySets)
		{
			if (startExpert && startExpertTier == 0)
			{
				startExpertTier = 3;
			}
			else if (!startExpert && startExpertTier == 3)
			{
				startExpertTier = 0;
			}
		}
	}

	private async Task StartRun()
	{
		busy = true;
		startError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/campaigns/start", new StartCampaignRequest
			{
				CampaignId = CampaignId,
				Name = (string.IsNullOrWhiteSpace(startName) ? null : startName.Trim()),
				Expert = startExpert,
				DeckRestrictions = (startExpert && startDeckRestrictions && campaign?.ExpertDeckLock == "optional"),
				StandardTier = startStandardTier,
				ExpertTier = startExpertTier,
				AnotherRun = true
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				startError = await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			CampaignRunDto run = await httpResponseMessage.Content.ReadFromJsonAsync<CampaignRunDto>();
			if (run == null)
			{
				return;
			}
			if (startStyle == "table")
			{
				try
				{
					await Http.PostAsJsonAsync($"api/campaigns/runs/{run.Id}/invite", new { });
				}
				catch
				{
				}
			}
			Navigation.NavigateTo($"/campaigns/run/{run.Id}?style={startStyle}");
		}
		catch (Exception ex)
		{
			startError = ex.Message;
		}
		finally
		{
			busy = false;
		}
	}
}
