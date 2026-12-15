using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/creators/submit")]
public class SubmitContent : ComponentBase
{
	private sealed class Form
	{
		public string DriveUrl { get; set; } = "";

		public string CreatorName { get; set; } = "";

		public string DiscordHandle { get; set; } = "";

		public List<ContentSubmissionItemDto> Items { get; set; } = new List<ContentSubmissionItemDto>
		{
			new ContentSubmissionItemDto()
		};
	}

	private Form form = new Form();

	private List<ContentSubmissionDto> mine = new List<ContentSubmissionDto>();

	private bool loading = true;

	private bool unauthorized;

	private bool sending;

	private string? error;

	private string? sentMessage;

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "Submit content - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc sub");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/creators");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Creators");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Custom content</div>\n        <h1 class=\"page__title\">Submit content</h1>\n        <p class=\"page__sub\">\n          Send the card images for a hero, scenario, modular set or aspect and basic cards\n          you designed. Once it's approved it gets coded and playtested, then it shows up in\n          your pickers. Only your account can see it until it's released.\n        </p>\n        <p class=\"page__sub\">\n          Follow it on <a class=\"sub__link\" href=\"/creators/mine\">My submissions</a>, which is also in\n          the account menu. That's where you mark built content ready for release.\n        </p></div></header>");
		if (loading)
		{
			__builder.AddMarkupContent(18, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (unauthorized)
		{
			__builder.AddMarkupContent(19, "<p class=\"t-prose\">Sign in to submit. The content is shared with your account when it's built, so it has to know who you are.</p>\n      ");
			__builder.OpenElement(20, "div");
			__builder.AddAttribute(21, "style", "margin-top:var(--s-4)");
			__builder.OpenComponent<Button>(22);
			__builder.AddComponentParameter(23, "Href", "/login?returnUrl=/creators/submit");
			__builder.AddComponentParameter(24, "Weight", "primary");
			__builder.AddAttribute(25, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(26, "Sign in");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(27, "section");
			__builder.AddAttribute(28, "class", "sub__form");
			__builder.OpenElement(29, "label");
			__builder.AddAttribute(30, "class", "field");
			__builder.AddMarkupContent(31, "<span class=\"t-label\">Google Drive link</span>\n          ");
			__builder.OpenElement(32, "input");
			__builder.AddAttribute(33, "class", "field__input");
			__builder.AddAttribute(34, "maxlength", "500");
			__builder.AddAttribute(35, "placeholder", "https://drive.google.com/drive/folders/...");
			__builder.AddAttribute(36, "value", BindConverter.FormatValue(form.DriveUrl));
			__builder.AddAttribute(37, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				form.DriveUrl = __value;
			}, form.DriveUrl));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(38, "\n          ");
			__builder.AddMarkupContent(39, "<span class=\"t-small t-ink-3\">\n            A folder, zip or PDF with every card face, fronts and backs, plus any rules or setup\n            sheets. One link can hold several heroes and sets. Set sharing to \"Anyone with the link\".\n          </span>");
			__builder.CloseElement();
			for (int num = 0; num < form.Items.Count; num++)
			{
				int i = num;
				ContentSubmissionItemDto item = form.Items[i];
				__builder.OpenElement(40, "fieldset");
				__builder.AddAttribute(41, "class", "sub__item");
				__builder.SetKey(item);
				__builder.OpenElement(42, "div");
				__builder.AddAttribute(43, "class", "sub__itemhead");
				__builder.OpenElement(44, "div");
				__builder.AddAttribute(45, "class", "seg");
				__builder.AddAttribute(46, "role", "radiogroup");
				__builder.AddAttribute(47, "aria-label", "Type");
				string[] all = ContentSubmissionTypes.All;
				foreach (string type in all)
				{
					__builder.OpenElement(48, "button");
					__builder.AddAttribute(49, "type", "button");
					__builder.AddAttribute(50, "class", "seg__btn " + ((item.Type == type) ? "is-on" : ""));
					__builder.AddAttribute(51, "role", "radio");
					__builder.AddAttribute(52, "aria-checked", (item.Type == type) ? "true" : "false");
					__builder.AddAttribute(53, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						item.Type = type;
					}));
					__builder.AddContent(54, type);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (form.Items.Count > 1)
				{
					__builder.OpenElement(55, "button");
					__builder.AddAttribute(56, "type", "button");
					__builder.AddAttribute(57, "class", "sub__remove t-small");
					__builder.AddAttribute(58, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						form.Items.RemoveAt(i);
					}));
					__builder.AddContent(59, "Remove");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(60, "\n            ");
				__builder.OpenElement(61, "label");
				__builder.AddAttribute(62, "class", "field");
				__builder.AddMarkupContent(63, "<span class=\"t-label\">Name</span>\n              ");
				__builder.OpenElement(64, "input");
				__builder.AddAttribute(65, "class", "field__input");
				__builder.AddAttribute(66, "maxlength", "80");
				__builder.AddAttribute(67, "placeholder", NamePlaceholder(item.Type));
				__builder.AddAttribute(68, "value", BindConverter.FormatValue(item.Name));
				__builder.AddAttribute(69, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					item.Name = __value;
				}, item.Name));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.AddMarkupContent(70, "\n              ");
				__builder.OpenElement(71, "span");
				__builder.AddAttribute(72, "class", "t-small t-ink-3");
				__builder.AddContent(73, (item.Type == "Player cards") ? "A name for the group of cards. Aspect and basic cards that came with a hero you already sent go here too." : "What the app should call it. Use the card's title unless something else already has that name.");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(74, "\n            ");
				__builder.OpenElement(75, "label");
				__builder.AddAttribute(76, "class", "field");
				__builder.AddMarkupContent(77, "<span class=\"t-label\">How it works</span>\n              ");
				__builder.OpenElement(78, "textarea");
				__builder.AddAttribute(79, "class", "field__input sub__how");
				__builder.AddAttribute(80, "maxlength", "4000");
				__builder.AddAttribute(81, "rows", "5");
				__builder.AddAttribute(82, "placeholder", HowPlaceholder(item.Type));
				__builder.AddAttribute(83, "value", BindConverter.FormatValue(item.HowItWorks));
				__builder.AddAttribute(84, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					item.HowItWorks = __value;
				}, item.HowItWorks));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.AddMarkupContent(85, "\n              ");
				__builder.AddMarkupContent(86, "<span class=\"t-small t-ink-3\">Every card gets checked against this, so put in the rulings you've already made.</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(87, "\n            ");
				__builder.OpenElement(88, "label");
				__builder.AddAttribute(89, "class", "field");
				__builder.AddMarkupContent(90, "<span class=\"t-label\">Wall squares (optional)</span>\n              ");
				__builder.OpenElement(91, "textarea");
				__builder.AddAttribute(92, "class", "field__input");
				__builder.AddAttribute(93, "maxlength", "2000");
				__builder.AddAttribute(94, "rows", "3");
				__builder.AddAttribute(95, "placeholder", WallPlaceholder(item.Type));
				__builder.AddAttribute(96, "value", BindConverter.FormatValue(item.WallSquareIdeas));
				__builder.AddAttribute(97, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					item.WallSquareIdeas = __value;
				}, item.WallSquareIdeas));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.AddMarkupContent(98, "\n              ");
				__builder.AddMarkupContent(99, "<span class=\"t-small t-ink-3\">Hidden goals that earn alt art on the wall. Say what has to happen in one game and why it fits how this plays. Each idea gets checked against real games before it goes up.</span>");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (form.Items.Count < 10)
			{
				__builder.OpenElement(100, "div");
				__builder.OpenComponent<Button>(101);
				__builder.AddComponentParameter(102, "Weight", "quiet");
				__builder.AddComponentParameter(103, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)AddItem)));
				__builder.AddAttribute(104, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(105, "Add another from this link");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			__builder.OpenElement(106, "div");
			__builder.AddAttribute(107, "class", "sub__who");
			__builder.OpenElement(108, "label");
			__builder.AddAttribute(109, "class", "field");
			__builder.AddMarkupContent(110, "<span class=\"t-label\">Credit as</span>\n            ");
			__builder.OpenElement(111, "input");
			__builder.AddAttribute(112, "class", "field__input");
			__builder.AddAttribute(113, "maxlength", "80");
			__builder.AddAttribute(114, "placeholder", "Your designer name");
			__builder.AddAttribute(115, "value", BindConverter.FormatValue(form.CreatorName));
			__builder.AddAttribute(116, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				form.CreatorName = __value;
			}, form.CreatorName));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(117, "\n            ");
			__builder.AddMarkupContent(118, "<span class=\"t-small t-ink-3\">Shown on the creators page.</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(119, "\n          ");
			__builder.OpenElement(120, "label");
			__builder.AddAttribute(121, "class", "field");
			__builder.AddMarkupContent(122, "<span class=\"t-label\">Discord handle</span>\n            ");
			__builder.OpenElement(123, "input");
			__builder.AddAttribute(124, "class", "field__input");
			__builder.AddAttribute(125, "maxlength", "80");
			__builder.AddAttribute(126, "placeholder", "yourname");
			__builder.AddAttribute(127, "value", BindConverter.FormatValue(form.DiscordHandle));
			__builder.AddAttribute(128, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				form.DiscordHandle = __value;
			}, form.DiscordHandle));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(129, "\n            ");
			__builder.AddMarkupContent(130, "<span class=\"t-small t-ink-3\">For questions about a card.</span>");
			__builder.CloseElement();
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(error))
			{
				__builder.OpenElement(131, "p");
				__builder.AddAttribute(132, "class", "t-small t-danger");
				__builder.AddContent(133, error);
				__builder.CloseElement();
			}
			if (sentMessage != null)
			{
				__builder.OpenElement(134, "p");
				__builder.AddAttribute(135, "class", "t-small t-ok");
				__builder.AddContent(136, sentMessage);
				__builder.CloseElement();
			}
			__builder.OpenElement(137, "div");
			__builder.OpenComponent<Button>(138);
			__builder.AddComponentParameter(139, "Weight", "primary");
			__builder.AddComponentParameter(140, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Send)));
			__builder.AddComponentParameter(141, "Disabled", RuntimeHelpers.TypeCheck(sending));
			__builder.AddAttribute(142, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(143, sending ? "Sending…" : "Send for review");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
			if (mine.Count > 0)
			{
				__builder.OpenElement(144, "section");
				__builder.AddAttribute(145, "class", "sub__mine");
				__builder.AddMarkupContent(146, "<div class=\"sub__minehead\"><h2 class=\"t-label\">Your submissions</h2>\n            <a class=\"sub__link t-small\" href=\"/creators/mine\">Mark built content ready for release</a></div>");
				foreach (ContentSubmissionDto s in mine)
				{
					__builder.OpenElement(147, "article");
					__builder.AddAttribute(148, "class", "sub__row");
					__builder.SetKey(s.Id);
					__builder.OpenElement(149, "div");
					__builder.AddAttribute(150, "class", "sub__rowhead");
					__builder.OpenElement(151, "span");
					__builder.AddAttribute(152, "class", "sub__names");
					__builder.AddContent(153, string.Join(", ", s.Items.Select((ContentSubmissionItemDto x) => x.Name + " (" + x.Type.ToLowerInvariant() + ")")));
					__builder.CloseElement();
					__builder.AddMarkupContent(154, "\n                ");
					__builder.OpenElement(155, "span");
					__builder.AddAttribute(156, "class", "sub__status sub__status--" + s.Status.ToLowerInvariant());
					__builder.AddContent(157, ContentSubmissionStatus.Label(s.Status));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(158, "\n              ");
					__builder.OpenElement(159, "div");
					__builder.AddAttribute(160, "class", "t-small t-ink-3");
					__builder.AddContent(161, "Sent ");
					__builder.AddContent(162, s.CreatedAt.ToLocalTime().ToString("MMM d, yyyy"));
					__builder.AddMarkupContent(163, " · ");
					__builder.OpenElement(164, "a");
					__builder.AddAttribute(165, "href", s.DriveUrl);
					__builder.AddAttribute(166, "target", "_blank");
					__builder.AddAttribute(167, "rel", "noopener");
					__builder.AddContent(168, "Drive link");
					__builder.CloseElement();
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(s.StatusNote))
					{
						__builder.OpenElement(169, "p");
						__builder.AddAttribute(170, "class", "t-small sub__note");
						__builder.AddContent(171, s.StatusNote);
						__builder.CloseElement();
					}
					__builder.OpenElement(172, "details");
					__builder.AddAttribute(173, "class", "sub__sent");
					__builder.AddMarkupContent(174, "<summary class=\"t-small\">What you sent</summary>");
					foreach (ContentSubmissionItemDto item2 in s.Items)
					{
						__builder.OpenElement(175, "div");
						__builder.AddAttribute(176, "class", "t-small");
						__builder.OpenElement(177, "div");
						__builder.AddAttribute(178, "class", "t-ink-1");
						__builder.AddContent(179, item2.Name);
						__builder.AddContent(180, " ");
						__builder.OpenElement(181, "span");
						__builder.AddAttribute(182, "class", "t-ink-3");
						__builder.AddContent(183, "(");
						__builder.AddContent(184, item2.Type.ToLowerInvariant());
						__builder.AddContent(185, ")");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(186, "\n                    ");
						__builder.OpenElement(187, "p");
						__builder.AddAttribute(188, "class", "sub__sent-text");
						__builder.AddContent(189, item2.HowItWorks);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					bool flag;
					switch (s.Status)
					{
					case "Pending":
					case "Approved":
					case "NeedsChanges":
						flag = true;
						break;
					default:
						flag = false;
						break;
					}
					if (flag)
					{
						__builder.OpenElement(190, "button");
						__builder.AddAttribute(191, "type", "button");
						__builder.AddAttribute(192, "class", "sub__remove t-small");
						__builder.AddAttribute(193, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Withdraw(s)));
						__builder.AddContent(194, "Withdraw");
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(195, "\n\n");
		__builder.AddMarkupContent(196, "<style>\n    .sub__form { display: grid; gap: var(--s-5); max-width: 720px; margin-top: var(--s-5); }\n    .sub__item {\n        margin: 0; padding: var(--s-4); display: grid; gap: var(--s-4);\n        border: 1px solid var(--line-1); background: var(--g-2);\n    }\n    .sub__itemhead { display: flex; justify-content: space-between; align-items: center; gap: var(--s-3); flex-wrap: wrap; }\n    .sub__how { resize: vertical; min-height: 110px; font: inherit; }\n    .sub__remove { background: none; border: 0; padding: 0; color: var(--ink-3); cursor: pointer; text-decoration: underline; text-underline-offset: 3px; justify-self: start; }\n    .sub__remove:hover { color: var(--ink-1); }\n    .sub__who { display: grid; gap: var(--s-4); grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); }\n    .sub__mine { max-width: 720px; margin-top: var(--s-7); display: grid; gap: var(--s-3); }\n    .sub__row { padding: var(--s-3) var(--s-4); border: 1px solid var(--line-1); display: grid; gap: var(--s-1); }\n    .sub__rowhead { display: flex; justify-content: space-between; gap: var(--s-3); flex-wrap: wrap; align-items: baseline; }\n    .sub__names { font-weight: var(--wt-strong); color: var(--ink-1); }\n    .sub__status { font-size: var(--fs-small); color: var(--ink-2); }\n    .sub__status--ready { color: var(--ok-ink); }\n    .sub__status--needschanges, .sub__status--rejected { color: var(--danger-ink); }\n    .sub__note { margin: 0; color: var(--ink-2); white-space: pre-line; }\n    .sub__sent summary { cursor: pointer; color: var(--ink-2); }\n    .sub__sent > div { margin-top: var(--s-2); }\n    .sub__sent-text { margin: var(--s-1) 0 0; color: var(--ink-2); white-space: pre-line; }\n    .sub__row a, .sub__link { color: var(--hero-ink); }\n    .sub__minehead { display: flex; justify-content: space-between; align-items: baseline; gap: var(--s-3); flex-wrap: wrap; }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		await LoadMine();
		loading = false;
	}

	private async Task LoadMine()
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.GetAsync("api/submissions/mine");
			if (httpResponseMessage.StatusCode == HttpStatusCode.Unauthorized)
			{
				unauthorized = true;
				return;
			}
			httpResponseMessage.EnsureSuccessStatusCode();
			mine = (await httpResponseMessage.Content.ReadFromJsonAsync<List<ContentSubmissionDto>>()) ?? new List<ContentSubmissionDto>();
			ContentSubmissionDto contentSubmissionDto = mine.FirstOrDefault();
			if (contentSubmissionDto != null && form.CreatorName == "")
			{
				form.CreatorName = contentSubmissionDto.CreatorName;
				form.DiscordHandle = contentSubmissionDto.DiscordHandle;
			}
		}
		catch (Exception)
		{
			error = "Couldn't load your submissions. Refresh to try again.";
		}
	}

	private void AddItem()
	{
		form.Items.Add(new ContentSubmissionItemDto
		{
			Type = form.Items.Last().Type
		});
	}

	private static string NamePlaceholder(string type)
	{
		return type switch
		{
			"Hero" => "Moon Girl",
			"Scenario" => "Mister Sinister",
			"Player cards" => "Dazzler's songs",
			_ => "Marauders",
		};
	}

	private static string HowPlaceholder(string type)
	{
		return type switch
		{
			"Player cards" => "Which aspect each card belongs to (or basic), any new keywords or traits, deck limits, and the rulings you've made. These show up in the deck builder as custom cards, which players turn on themselves.",
			"Hero" => "The hero's main idea, how the alter-ego and hero sides differ, any new keywords or counters, and the nemesis set if there is one.",
			"Scenario" => "How the villain and main scheme play, what each stage does, which modular sets it's meant to use, and the setup.",
			_ => "What the set adds to a scenario, any new keywords, and which villains it's meant for.",
		};
	}

	private static string WallPlaceholder(string type)
	{
		return type switch
		{
			"Hero" => "Win with Devil Dinosaur in play and 3 or more upgrades on Moon Girl.",
			"Scenario" => "Win on Expert without letting the main scheme reach stage 2.",
			"Player cards" => "Win a game where you played 3 different cards from this set.",
			_ => "Win with every minion from this set defeated.",
		};
	}

	private async Task Send()
	{
		error = null;
		sentMessage = null;
		sending = true;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/submissions", new NewContentSubmissionDto
			{
				DriveUrl = form.DriveUrl,
				CreatorName = form.CreatorName,
				DiscordHandle = form.DiscordHandle,
				Items = form.Items
			});
			string text;
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				text = ((httpResponseMessage.StatusCode != HttpStatusCode.Unauthorized) ? (await httpResponseMessage.Content.ReadAsStringAsync()).Trim('"') : "You've been signed out. Sign in again to send this.");
				error = text;
				return;
			}
			ContentSubmissionDto contentSubmissionDto = await httpResponseMessage.Content.ReadFromJsonAsync<ContentSubmissionDto>();
			(string, string) tuple = (form.CreatorName, form.DiscordHandle);
			form = new Form
			{
				CreatorName = tuple.Item1,
				DiscordHandle = tuple.Item2
			};
			if (contentSubmissionDto?.Status == "Approved")
			{
				text = "Sent. It's in the build queue, listed below.";
			}
			else
			{
				text = (string.IsNullOrEmpty(contentSubmissionDto?.StatusNote) ? "Sent. It's listed below while it waits for review." : ("Sent. " + contentSubmissionDto.StatusNote));
			}
			sentMessage = text;
			await LoadMine();
		}
		catch (Exception)
		{
			error = "That didn't go through. Try again in a moment.";
		}
		finally
		{
			sending = false;
		}
	}

	private async Task Withdraw(ContentSubmissionDto s)
	{
		HttpResponseMessage httpResponseMessage = await Http.PostAsync($"api/submissions/{s.Id}/withdraw", null);
		if (!httpResponseMessage.IsSuccessStatusCode)
		{
			error = (await httpResponseMessage.Content.ReadAsStringAsync()).Trim('"');
		}
		else
		{
			await LoadMine();
		}
	}
}
