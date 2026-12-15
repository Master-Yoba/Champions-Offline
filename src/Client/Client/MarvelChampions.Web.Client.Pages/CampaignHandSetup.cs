using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Principal;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Route("/campaigns/{CampaignId}/set-up")]
public class CampaignHandSetup : ComponentBase
{
	private bool loaded;

	private bool busy;

	private string? error;

	private HandSetupFormDto? form;

	private int startChapter = 1;

	private int seats = 1;

	private string name = "";

	private bool expert;

	private int standardTier = 1;

	private int expertTier;

	private readonly Dictionary<string, List<string>> answers = new Dictionary<string, List<string>>();

	[Parameter]
	public string CampaignId { get; set; } = string.Empty;

	private IEnumerable<HandSetupFieldDto> Shown => form.Fields.Where((HandSetupFieldDto f) => f.AppliesTo(startChapter, expert));

	private IEnumerable<HandSetupFieldDto> TableFields => Shown.Where((HandSetupFieldDto f) => !f.PerSeat);

	private IEnumerable<HandSetupFieldDto> SeatFields => Shown.Where((HandSetupFieldDto f) => f.PerSeat);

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
			renderTreeBuilder.AddContent(2, form?.Title ?? "Campaign");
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
		__builder.AddAttribute(11, "href", "/campaigns/" + CampaignId);
		__builder.OpenComponent<Glyph>(12);
		__builder.AddComponentParameter(13, "Name", "chevron-right");
		__builder.AddComponentParameter(14, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(15, "Class", "cmp__backicon");
		__builder.CloseComponent();
		__builder.AddContent(16, " ");
		__builder.AddContent(17, form?.Title ?? "Campaign");
		__builder.CloseElement();
		if (!loaded)
		{
			__builder.AddMarkupContent(18, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (form == null)
		{
			__builder.OpenElement(19, "p");
			__builder.AddAttribute(20, "class", "t-prose t-ink-3");
			__builder.AddContent(21, error ?? "This campaign cannot be set up by hand yet.");
			__builder.CloseElement();
		}
		else
		{
			__builder.AddMarkupContent(22, "<header class=\"cmp__head\"><h1 class=\"page__title\">Set up by hand</h1>\n        <p class=\"t-prose t-ink-2\">\n          For a campaign you are playing on paper. Copy your campaign log in and the run starts at\n          the chapter you are on. It is a practice run: nothing played in it counts for XP, records,\n          the art wall or nameplates, and its games are not in your history.\n        </p></header>");
			__builder.OpenComponent<Panel>(23);
			__builder.AddComponentParameter(24, "Title", "The run");
			__builder.AddComponentParameter(25, "Class", "cmp__begin");
			__builder.AddAttribute(26, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.OpenElement(27, "label");
				renderTreeBuilder.AddAttribute(28, "class", "field cmp__field");
				renderTreeBuilder.AddMarkupContent(29, "<span class=\"t-label\">Next chapter</span>\n          ");
				renderTreeBuilder.OpenElement(30, "select");
				renderTreeBuilder.AddAttribute(31, "class", "field__input");
				renderTreeBuilder.AddAttribute(32, "value", BindConverter.FormatValue(startChapter));
				renderTreeBuilder.AddAttribute(33, "onchange", EventCallback.Factory.CreateBinder(this, (int __value) =>
				{
					startChapter = __value;
				}, startChapter));
				renderTreeBuilder.SetUpdatesAttributeName("value");
				for (int num2 = 1; num2 < form.Chapters.Count; num2++)
				{
					renderTreeBuilder.OpenElement(34, "option");
					renderTreeBuilder.AddAttribute(35, "value", num2);
					renderTreeBuilder.AddContent(36, num2 + 1);
					renderTreeBuilder.AddContent(37, ". ");
					renderTreeBuilder.AddContent(38, form.Chapters[num2]);
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(39, "\n        ");
				renderTreeBuilder.OpenElement(40, "label");
				renderTreeBuilder.AddAttribute(41, "class", "field cmp__field");
				renderTreeBuilder.AddMarkupContent(42, "<span class=\"t-label\">Players</span>\n          ");
				renderTreeBuilder.OpenElement(43, "select");
				renderTreeBuilder.AddAttribute(44, "class", "field__input");
				renderTreeBuilder.AddAttribute(45, "value", BindConverter.FormatValue(seats));
				renderTreeBuilder.AddAttribute(46, "onchange", EventCallback.Factory.CreateBinder(this, (int __value) =>
				{
					seats = __value;
				}, seats));
				renderTreeBuilder.SetUpdatesAttributeName("value");
				for (int num3 = 1; num3 <= 4; num3++)
				{
					renderTreeBuilder.OpenElement(47, "option");
					renderTreeBuilder.AddAttribute(48, "value", num3);
					renderTreeBuilder.AddContent(49, num3);
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(50, "\n        ");
				renderTreeBuilder.OpenElement(51, "label");
				renderTreeBuilder.AddAttribute(52, "class", "field cmp__field");
				renderTreeBuilder.AddMarkupContent(53, "<span class=\"t-label\">Name (optional)</span>\n          ");
				renderTreeBuilder.OpenElement(54, "input");
				renderTreeBuilder.AddAttribute(55, "class", "field__input");
				renderTreeBuilder.AddAttribute(56, "type", "text");
				renderTreeBuilder.AddAttribute(57, "maxlength", "100");
				renderTreeBuilder.AddAttribute(58, "placeholder", "e.g. Our table, stuck on Loki");
				renderTreeBuilder.AddAttribute(59, "value", BindConverter.FormatValue(name));
				renderTreeBuilder.AddAttribute(60, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					name = __value;
				}, name));
				renderTreeBuilder.SetUpdatesAttributeName("value");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(61, "\n        ");
				renderTreeBuilder.OpenElement(62, "label");
				renderTreeBuilder.AddAttribute(63, "class", "cmp__expert");
				renderTreeBuilder.OpenElement(64, "input");
				renderTreeBuilder.AddAttribute(65, "type", "checkbox");
				renderTreeBuilder.AddAttribute(66, "checked", BindConverter.FormatValue(expert));
				renderTreeBuilder.AddAttribute(67, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((bool __value) =>
				{
					expert = __value;
					return RuntimeHelpers.InvokeAsynchronousDelegate((Action)ExpertToggled);
				}, expert), expert));
				renderTreeBuilder.SetUpdatesAttributeName("checked");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(68, "\n          ");
				renderTreeBuilder.AddMarkupContent(69, "<span><b>Expert campaign</b>\n            <span class=\"t-small t-ink-3 cmp__experthelp\">Adds the hit points your heroes had left and the campaign's expert lines.</span></span>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(70, "\n        ");
				renderTreeBuilder.OpenElement(71, "div");
				renderTreeBuilder.AddAttribute(72, "class", "rnd__diff");
				renderTreeBuilder.OpenElement(73, "label");
				renderTreeBuilder.AddMarkupContent(74, "\n            Standard set\n            ");
				renderTreeBuilder.OpenElement(75, "select");
				renderTreeBuilder.AddAttribute(76, "value", BindConverter.FormatValue(standardTier));
				renderTreeBuilder.AddAttribute(77, "onchange", EventCallback.Factory.CreateBinder(this, (int __value) =>
				{
					standardTier = __value;
				}, standardTier));
				renderTreeBuilder.SetUpdatesAttributeName("value");
				renderTreeBuilder.OpenElement(78, "option");
				renderTreeBuilder.AddAttribute(79, "value", "1");
				renderTreeBuilder.AddContent(80, "I");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(81, "\n              ");
				renderTreeBuilder.OpenElement(82, "option");
				renderTreeBuilder.AddAttribute(83, "value", "2");
				renderTreeBuilder.AddContent(84, "II");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(85, "\n              ");
				renderTreeBuilder.OpenElement(86, "option");
				renderTreeBuilder.AddAttribute(87, "value", "3");
				renderTreeBuilder.AddContent(88, "III");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(89, "\n          ");
				renderTreeBuilder.OpenElement(90, "label");
				renderTreeBuilder.AddMarkupContent(91, "\n            Expert set\n            ");
				renderTreeBuilder.OpenElement(92, "select");
				renderTreeBuilder.AddAttribute(93, "value", BindConverter.FormatValue(expertTier));
				renderTreeBuilder.AddAttribute(94, "onchange", EventCallback.Factory.CreateBinder(this, (int __value) =>
				{
					expertTier = __value;
				}, expertTier));
				renderTreeBuilder.SetUpdatesAttributeName("value");
				renderTreeBuilder.OpenElement(95, "option");
				renderTreeBuilder.AddAttribute(96, "value", "0");
				renderTreeBuilder.AddContent(97, "None");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(98, "\n              ");
				renderTreeBuilder.OpenElement(99, "option");
				renderTreeBuilder.AddAttribute(100, "value", "1");
				renderTreeBuilder.AddContent(101, "Expert I");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(102, "\n              ");
				renderTreeBuilder.OpenElement(103, "option");
				renderTreeBuilder.AddAttribute(104, "value", "2");
				renderTreeBuilder.AddContent(105, "Expert II");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}));
			__builder.CloseComponent();
			if (TableFields.Any())
			{
				__builder.OpenComponent<Panel>(106);
				__builder.AddComponentParameter(107, "Title", "Campaign log");
				__builder.AddComponentParameter(108, "Class", "cmp__begin");
				__builder.AddAttribute(109, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					foreach (HandSetupFieldDto tableField in TableFields)
					{
						renderTreeBuilder.AddContent(110, Line(tableField, 0));
					}
				}));
				__builder.CloseComponent();
			}
			if (SeatFields.Any())
			{
				for (int num = 1; num <= seats; num++)
				{
					int s = num;
					__builder.OpenComponent<Panel>(111);
					__builder.AddComponentParameter(112, "Title", RuntimeHelpers.TypeCheck((seats == 1) ? "Your hero" : $"Player {s}"));
					__builder.AddComponentParameter(113, "Class", "cmp__begin");
					__builder.AddAttribute(114, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						foreach (HandSetupFieldDto seatField in SeatFields)
						{
							renderTreeBuilder.AddContent(115, Line(seatField, s));
						}
					}));
					__builder.CloseComponent();
				}
			}
			if (!string.IsNullOrEmpty(error))
			{
				__builder.OpenElement(116, "p");
				__builder.AddAttribute(117, "class", "chap__seaterr t-small");
				__builder.AddAttribute(118, "role", "alert");
				__builder.AddContent(119, error);
				__builder.CloseElement();
			}
			__builder.OpenElement(120, "div");
			__builder.AddAttribute(121, "class", "cmp__beginact");
			__builder.OpenComponent<Button>(122);
			__builder.AddComponentParameter(123, "Weight", "primary");
			__builder.AddComponentParameter(124, "Disabled", RuntimeHelpers.TypeCheck(busy));
			__builder.AddComponentParameter(125, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Start)));
			__builder.AddAttribute(126, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(127, busy ? "Setting up…" : "Set up this run");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static string KeyOf(HandSetupFieldDto field, int seat)
	{
		if (seat != 0)
		{
			return $"{field.Key}#{seat}";
		}
		return field.Key;
	}

	private string Value(string key)
	{
		if (!answers.TryGetValue(key, out List<string> value))
		{
			return "";
		}
		return value.FirstOrDefault() ?? "";
	}

	private bool Has(string key, string value)
	{
		if (answers.TryGetValue(key, out List<string> value2))
		{
			return value2.Contains(value);
		}
		return false;
	}

	private void Put(string key, string? value)
	{
		answers[key] = (string.IsNullOrWhiteSpace(value) ? new List<string>() : new List<string> { value });
	}

	private void Toggle(string key, string value, bool on)
	{
		List<string> list3;
		if (!answers.TryGetValue(key, out List<string> value2))
		{
			List<string> list = (answers[key] = new List<string>());
			list3 = list;
		}
		else
		{
			list3 = value2;
		}
		List<string> list4 = list3;
		list4.Remove(value);
		if (on)
		{
			list4.Add(value);
		}
	}

	private void ExpertToggled()
	{
		if (expert && expertTier == 0)
		{
			expertTier = 1;
		}
		else if (!expert && expertTier == 1)
		{
			expertTier = 0;
		}
	}

	protected override async Task OnInitializedAsync()
	{
		IIdentity? identity = (await AuthState.GetAuthenticationStateAsync()).User.Identity;
		if (identity == null || !identity.IsAuthenticated)
		{
			Navigation.NavigateTo("/login?returnUrl=" + Uri.EscapeDataString("/campaigns/" + CampaignId + "/set-up"));
			return;
		}
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.GetAsync("api/campaigns/" + CampaignId + "/hand-setup");
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				form = await httpResponseMessage.Content.ReadFromJsonAsync<HandSetupFormDto>();
			}
		}
		catch (Exception ex)
		{
			error = ex.Message;
		}
		loaded = true;
	}

	private async Task Start()
	{
		busy = true;
		error = null;
		try
		{
			Dictionary<string, List<string>> dictionary = (from k in Shown.SelectMany((HandSetupFieldDto f) => (!f.PerSeat) ? new string[1] { f.Key } : (from s in Enumerable.Range(1, seats)
					select KeyOf(f, s)))
				where answers.TryGetValue(k, out List<string> value) && value.Count > 0
				select k).ToDictionary((string k) => k, (string k) => answers[k]);
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/campaigns/" + CampaignId + "/hand-setup", new HandSetupRequest
			{
				Name = (string.IsNullOrWhiteSpace(name) ? null : name.Trim()),
				StartChapter = startChapter,
				Seats = seats,
				Expert = expert,
				StandardTier = standardTier,
				ExpertTier = expertTier,
				Answers = dictionary
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				error = (await httpResponseMessage.Content.ReadAsStringAsync()).Trim('"');
				return;
			}
			CampaignRunDto campaignRunDto = await httpResponseMessage.Content.ReadFromJsonAsync<CampaignRunDto>();
			if (campaignRunDto != null)
			{
				Navigation.NavigateTo($"/campaigns/run/{campaignRunDto.Id}");
			}
		}
		catch (Exception ex)
		{
			error = ex.Message;
		}
		finally
		{
			busy = false;
		}
	}

	private RenderFragment Line(HandSetupFieldDto field, int seat)
	{
		return (RenderTreeBuilder __builder) =>
		{
			string key = KeyOf(field, seat);
			switch (field.Kind)
			{
			case HandSetupFieldKind.YesNo:
				__builder.OpenElement(128, "label");
				__builder.AddAttribute(129, "class", "hset__check");
				__builder.OpenElement(130, "input");
				__builder.AddAttribute(131, "type", "checkbox");
				__builder.AddAttribute(132, "checked", Value(key) == "1");
				__builder.AddAttribute(133, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					CampaignHandSetup campaignHandSetup = this;
					string key2 = key;
					object value = e.Value;
					campaignHandSetup.Put(key2, (value is bool && (bool)value) ? "1" : null);
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(134, "\n                    ");
				__builder.OpenElement(135, "span");
				__builder.AddContent(136, field.Label);
				__builder.CloseElement();
				__builder.CloseElement();
				break;
			case HandSetupFieldKind.Number:
				__builder.OpenElement(137, "label");
				__builder.AddAttribute(138, "class", "field hset__field");
				__builder.OpenElement(139, "span");
				__builder.AddAttribute(140, "class", "t-label");
				__builder.AddContent(141, field.Label);
				__builder.CloseElement();
				__builder.AddMarkupContent(142, "\n                    ");
				__builder.OpenElement(143, "input");
				__builder.AddAttribute(144, "class", "field__input hset__num");
				__builder.AddAttribute(145, "type", "number");
				__builder.AddAttribute(146, "inputmode", "numeric");
				__builder.AddAttribute(147, "min", "0");
				__builder.AddAttribute(148, "max", field.Max);
				__builder.AddAttribute(149, "value", Value(key));
				__builder.AddAttribute(150, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					Put(key, e.Value?.ToString());
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(151, "\n                    ");
				__builder.AddContent(152, Help(field));
				__builder.CloseElement();
				break;
			case HandSetupFieldKind.Text:
				__builder.OpenElement(153, "label");
				__builder.AddAttribute(154, "class", "field hset__field");
				__builder.OpenElement(155, "span");
				__builder.AddAttribute(156, "class", "t-label");
				__builder.AddContent(157, field.Label);
				__builder.CloseElement();
				__builder.AddMarkupContent(158, "\n                    ");
				__builder.OpenElement(159, "input");
				__builder.AddAttribute(160, "class", "field__input");
				__builder.AddAttribute(161, "type", "text");
				__builder.AddAttribute(162, "maxlength", "100");
				__builder.AddAttribute(163, "value", Value(key));
				__builder.AddAttribute(164, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					Put(key, e.Value?.ToString());
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(165, "\n                    ");
				__builder.AddContent(166, Help(field));
				__builder.CloseElement();
				break;
			case HandSetupFieldKind.Lines:
				__builder.OpenElement(167, "label");
				__builder.AddAttribute(168, "class", "field hset__field");
				__builder.OpenElement(169, "span");
				__builder.AddAttribute(170, "class", "t-label");
				__builder.AddContent(171, field.Label);
				__builder.CloseElement();
				__builder.AddMarkupContent(172, "\n                    ");
				__builder.OpenElement(173, "textarea");
				__builder.AddAttribute(174, "class", "field__input");
				__builder.AddAttribute(175, "rows", "4");
				__builder.AddAttribute(176, "value", Value(key));
				__builder.AddAttribute(177, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					Put(key, e.Value?.ToString());
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(178, "\n                    ");
				__builder.AddContent(179, Help(field));
				__builder.CloseElement();
				break;
			case HandSetupFieldKind.Choice:
				__builder.OpenElement(180, "label");
				__builder.AddAttribute(181, "class", "field hset__field");
				__builder.OpenElement(182, "span");
				__builder.AddAttribute(183, "class", "t-label");
				__builder.AddContent(184, field.Label);
				__builder.CloseElement();
				__builder.AddMarkupContent(185, "\n                    ");
				__builder.OpenElement(186, "select");
				__builder.AddAttribute(187, "class", "field__input");
				__builder.AddAttribute(188, "value", Value(key));
				__builder.AddAttribute(189, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					Put(key, e.Value?.ToString());
				}));
				__builder.OpenElement(190, "option");
				__builder.AddAttribute(191, "value");
				__builder.AddContent(192, "None");
				__builder.CloseElement();
				foreach (string option in field.Options)
				{
					__builder.OpenElement(193, "option");
					__builder.AddAttribute(194, "value", option);
					__builder.AddContent(195, option);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(196, "\n                    ");
				__builder.AddContent(197, Help(field));
				__builder.CloseElement();
				break;
			default:
				__builder.OpenElement(198, "fieldset");
				__builder.AddAttribute(199, "class", "hset__several " + ((field.Options.Count > 12) ? "hset__several--long" : null));
				__builder.OpenElement(200, "legend");
				__builder.AddAttribute(201, "class", "t-label");
				__builder.AddContent(202, field.Label);
				__builder.CloseElement();
				foreach (string option2 in field.Options)
				{
					string o = option2;
					__builder.OpenElement(203, "label");
					__builder.AddAttribute(204, "class", "hset__check");
					__builder.OpenElement(205, "input");
					__builder.AddAttribute(206, "type", "checkbox");
					__builder.AddAttribute(207, "checked", Has(key, o));
					__builder.AddAttribute(208, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
					{
						CampaignHandSetup campaignHandSetup = this;
						string key2 = key;
						string value = o;
						object value2 = e.Value;
						campaignHandSetup.Toggle(key2, value, value2 is bool && (bool)value2);
					}));
					__builder.CloseElement();
					__builder.AddMarkupContent(209, "\n                            ");
					__builder.OpenElement(210, "span");
					__builder.AddContent(211, o);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.AddContent(212, Help(field));
				__builder.CloseElement();
				break;
			}
		};
	}

	private RenderFragment Help(HandSetupFieldDto field)
	{
		return (RenderTreeBuilder __builder) =>
		{
			if (!string.IsNullOrEmpty(field.Help))
			{
				__builder.OpenElement(213, "span");
				__builder.AddAttribute(214, "class", "t-tiny t-ink-3");
				__builder.AddContent(215, field.Help);
				__builder.CloseElement();
			}
		};
	}
}
