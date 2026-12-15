using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace MarvelChampions.Web.Client.Pages;

[Authorize(Roles = "Admin")]
[Route("/admin/randomizer")]
public class AdminRandomizer : ComponentBase
{
	private static readonly string[] AllDifficulties = new string[5] { "Standard I", "Standard II", "Standard III", "Expert I", "Expert II" };

	private RandomizerConfigDto config = new RandomizerConfigDto();

	private bool loading = true;

	private bool saving;

	private static HashSet<string> AlwaysExcluded => OfficialCatalog.PlaytestVillainIds;

	private static HashSet<string> AlwaysExcludedModules => OfficialCatalog.PlaytestModuleIds;

	private List<SimpleVillain> SelectableVillains { get; } = OfficialCatalog.Villains.Where((SimpleVillain v) => !AlwaysExcluded.Contains(v.Id)).ToList();

	private List<SimpleModule> SelectableModules { get; } = OfficialCatalog.Modules.Where((SimpleModule m) => !m.IsNemesis && !AlwaysExcludedModules.Contains(m.Id)).ToList();

	private int EnabledVillainCount => SelectableVillains.Count((SimpleVillain v) => !config.DisabledVillainIds.Contains(v.Id));

	private int EnabledModuleCount => SelectableModules.Count((SimpleModule m) => !config.DisabledModuleIds.Contains(m.Id));

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Randomizer · Admin");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Back");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n        <h1 class=\"page__title\">Random Scenario Pool</h1>\n        <p class=\"page__sub\">\n          Uncheck anything the home-page roller should skip. New villains and modules\n          default to enabled. Wrecking Crew, the playtest villain, and the four\n          playtest modules are always excluded.\n        </p></div></header>");
		if (loading)
		{
			__builder.AddMarkupContent(18, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else
		{
			__builder.OpenElement(19, "section");
			__builder.AddAttribute(20, "class", "admrand__section");
			__builder.AddMarkupContent(21, "<div class=\"admrand__head\"><h2 class=\"t-label t-label--lg\">Difficulties</h2></div>\n        ");
			__builder.OpenElement(22, "div");
			__builder.AddAttribute(23, "class", "admrand__grid admrand__grid--narrow");
			string[] allDifficulties = AllDifficulties;
			foreach (string d in allDifficulties)
			{
				__builder.OpenElement(24, "label");
				__builder.AddAttribute(25, "class", "admrand__item");
				__builder.OpenElement(26, "input");
				__builder.AddAttribute(27, "type", "checkbox");
				__builder.AddAttribute(28, "checked", !config.DisabledDifficulties.Contains(d));
				__builder.AddAttribute(29, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					Toggle(config.DisabledDifficulties, d, e.Value);
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(30, "\n              ");
				__builder.AddContent(31, d);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(32, "section");
			__builder.AddAttribute(33, "class", "admrand__section");
			__builder.OpenElement(34, "div");
			__builder.AddAttribute(35, "class", "admrand__head");
			__builder.OpenElement(36, "h2");
			__builder.AddAttribute(37, "class", "t-label t-label--lg");
			__builder.AddContent(38, "Villains ");
			__builder.OpenElement(39, "span");
			__builder.AddAttribute(40, "class", "t-ink-3");
			__builder.AddContent(41, "(");
			__builder.AddContent(42, EnabledVillainCount);
			__builder.AddContent(43, " of ");
			__builder.AddContent(44, SelectableVillains.Count);
			__builder.AddContent(45, " enabled)");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(46, "\n          <span class=\"row__spacer\"></span>\n          ");
			__builder.OpenElement(47, "button");
			__builder.AddAttribute(48, "class", "btn btn--sm");
			__builder.AddAttribute(49, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetAllVillains(enabled: true);
			}));
			__builder.AddContent(50, "All");
			__builder.CloseElement();
			__builder.AddMarkupContent(51, "\n          ");
			__builder.OpenElement(52, "button");
			__builder.AddAttribute(53, "class", "btn btn--sm");
			__builder.AddAttribute(54, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetAllVillains(enabled: false);
			}));
			__builder.AddContent(55, "None");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(56, "\n        ");
			__builder.OpenElement(57, "div");
			__builder.AddAttribute(58, "class", "admrand__grid");
			foreach (SimpleVillain v in SelectableVillains)
			{
				__builder.OpenElement(59, "label");
				__builder.AddAttribute(60, "class", "admrand__item");
				__builder.OpenElement(61, "input");
				__builder.AddAttribute(62, "type", "checkbox");
				__builder.AddAttribute(63, "checked", !config.DisabledVillainIds.Contains(v.Id));
				__builder.AddAttribute(64, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					Toggle(config.DisabledVillainIds, v.Id, e.Value);
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(65, "\n              ");
				__builder.AddContent(66, v.Name);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(67, "section");
			__builder.AddAttribute(68, "class", "admrand__section");
			__builder.OpenElement(69, "div");
			__builder.AddAttribute(70, "class", "admrand__head");
			__builder.OpenElement(71, "h2");
			__builder.AddAttribute(72, "class", "t-label t-label--lg");
			__builder.AddContent(73, "Modules ");
			__builder.OpenElement(74, "span");
			__builder.AddAttribute(75, "class", "t-ink-3");
			__builder.AddContent(76, "(");
			__builder.AddContent(77, EnabledModuleCount);
			__builder.AddContent(78, " of ");
			__builder.AddContent(79, SelectableModules.Count);
			__builder.AddContent(80, " enabled)");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(81, "\n          <span class=\"row__spacer\"></span>\n          ");
			__builder.OpenElement(82, "button");
			__builder.AddAttribute(83, "class", "btn btn--sm");
			__builder.AddAttribute(84, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetAllModules(enabled: true);
			}));
			__builder.AddContent(85, "All");
			__builder.CloseElement();
			__builder.AddMarkupContent(86, "\n          ");
			__builder.OpenElement(87, "button");
			__builder.AddAttribute(88, "class", "btn btn--sm");
			__builder.AddAttribute(89, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetAllModules(enabled: false);
			}));
			__builder.AddContent(90, "None");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(91, "\n        ");
			__builder.AddMarkupContent(92, "<p class=\"t-small t-ink-3\">\n          Disabling a module only removes it from the random draw — scenarios that\n          require it still get it.\n        </p>\n        ");
			__builder.OpenElement(93, "div");
			__builder.AddAttribute(94, "class", "admrand__grid");
			foreach (SimpleModule m in SelectableModules)
			{
				__builder.OpenElement(95, "label");
				__builder.AddAttribute(96, "class", "admrand__item");
				__builder.OpenElement(97, "input");
				__builder.AddAttribute(98, "type", "checkbox");
				__builder.AddAttribute(99, "checked", !config.DisabledModuleIds.Contains(m.Id));
				__builder.AddAttribute(100, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					Toggle(config.DisabledModuleIds, m.Id, e.Value);
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(101, "\n              ");
				__builder.AddContent(102, m.Name);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(103, "div");
			__builder.AddAttribute(104, "class", "admrand__save");
			__builder.OpenElement(105, "button");
			__builder.AddAttribute(106, "class", "btn btn--primary");
			__builder.AddAttribute(107, "disabled", saving);
			__builder.AddAttribute(108, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Save));
			__builder.AddContent(109, saving ? "Saving…" : "Save");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			config = (await Http.GetFromJsonAsync<RandomizerConfigDto>("api/randomizer/config")) ?? new RandomizerConfigDto();
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Failed to load config: " + ex.Message);
		}
		finally
		{
			loading = false;
		}
	}

	private static void Toggle(List<string> disabledList, string id, object? isCheckedValue)
	{
		bool flag = default;
		int num;
		if (isCheckedValue is bool)
		{
			flag = (bool)isCheckedValue;
			num = 1;
		}
		else
		{
			num = 0;
		}
		if (((uint)num & (flag ? 1u : 0u)) != 0)
		{
			disabledList.RemoveAll((string x) => string.Equals(x, id, StringComparison.OrdinalIgnoreCase));
		}
		else if (!disabledList.Contains(id))
		{
			disabledList.Add(id);
		}
	}

	private void SetAllVillains(bool enabled)
	{
		config.DisabledVillainIds = (enabled ? new List<string>() : SelectableVillains.Select((SimpleVillain v) => v.Id).ToList());
	}

	private void SetAllModules(bool enabled)
	{
		config.DisabledModuleIds = (enabled ? new List<string>() : SelectableModules.Select((SimpleModule m) => m.Id).ToList());
	}

	private async Task Save()
	{
		saving = true;
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, "api/randomizer/config")
			{
				Content = JsonContent.Create(config)
			};
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				ToastService.ShowSuccess("Randomizer config saved");
				return;
			}
			if (httpResponseMessage.StatusCode == HttpStatusCode.Unauthorized || httpResponseMessage.StatusCode == HttpStatusCode.Forbidden)
			{
				ToastService.ShowError("Your admin session expired — sign in again.");
				return;
			}
			ToastService.ShowError($"Save failed ({(int)httpResponseMessage.StatusCode})");
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Save failed: " + ex.Message);
		}
		finally
		{
			saving = false;
		}
	}
}
