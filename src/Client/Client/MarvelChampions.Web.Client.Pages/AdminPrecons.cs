using System;
using System.Collections.Generic;
using System.Linq;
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

namespace MarvelChampions.Web.Client.Pages;

[Authorize(Roles = "Admin")]
[Route("/admin/precons")]
public class AdminPrecons : ComponentBase
{
	private bool loading = true;

	private bool saving;

	private PreconConfigDto config = new PreconConfigDto();

	private List<PreconCardDto> cards = new List<PreconCardDto>();

	private List<PreconCardDto> Ordered => (from c in cards
		orderby c.Unreleased, config.DeckIds.ContainsKey(c.Id)
		select c).ThenBy((PreconCardDto c) => c.HeroName, StringComparer.OrdinalIgnoreCase).ToList();

	private int LiveCount => cards.Count((PreconCardDto c) => !c.Unreleased && config.DeckIds.ContainsKey(c.Id) && !config.DisabledPreconIds.Contains(c.Id));

	private int NeedsDeckCount => cards.Count((PreconCardDto c) => !c.Unreleased && !config.DeckIds.ContainsKey(c.Id));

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
			renderTreeBuilder.AddMarkupContent(2, "Precons · Admin");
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
		__builder.AddContent(15, " Play");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n        <h1 class=\"page__title\">Precons</h1>\n        <p class=\"page__sub\">\n          What the precon picker offers behind every deck field. A precon appears to\n          players only when it is ticked AND has a deck — the picker works by filling in\n          a deck id, so one without a deck has nothing to hand back. New precons default\n          to enabled. Heroes not yet released are never shown to players whatever you\n          tick here.\n        </p></div></header>");
		if (loading)
		{
			__builder.AddMarkupContent(18, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else
		{
			__builder.OpenElement(19, "section");
			__builder.AddAttribute(20, "class", "admb-section");
			__builder.OpenElement(21, "div");
			__builder.AddAttribute(22, "class", "admb-section__head");
			__builder.AddMarkupContent(23, "<h2 class=\"t-label t-label--lg\">Decks</h2>\n          ");
			__builder.OpenElement(24, "span");
			__builder.AddAttribute(25, "class", "t-small t-ink-3");
			__builder.AddContent(26, LiveCount);
			__builder.AddContent(27, " of ");
			__builder.AddContent(28, cards.Count);
			__builder.AddMarkupContent(29, " live · ");
			__builder.AddContent(30, NeedsDeckCount);
			__builder.AddContent(31, " need a deck");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(32, "\n\n        ");
			__builder.OpenElement(33, "div");
			__builder.AddAttribute(34, "class", "precon-admin-list");
			foreach (PreconCardDto item in Ordered)
			{
				PreconCardDto card = item;
				__builder.OpenElement(35, "div");
				__builder.AddAttribute(36, "class", "precon-admin-row " + (card.Unreleased ? "is-locked" : ""));
				__builder.OpenElement(37, "label");
				__builder.AddAttribute(38, "class", "admb-check precon-admin-row__on");
				__builder.OpenElement(39, "input");
				__builder.AddAttribute(40, "type", "checkbox");
				__builder.AddAttribute(41, "disabled", card.Unreleased);
				__builder.AddAttribute(42, "checked", !config.DisabledPreconIds.Contains(card.Id));
				__builder.AddAttribute(43, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					ToggleEnabled(card.Id, e.Value);
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(44, "\n                ");
				__builder.OpenElement(45, "span");
				__builder.AddContent(46, card.HeroName);
				__builder.AddContent(47, string.IsNullOrEmpty(card.Aspect) ? "" : (" (" + card.Aspect + ")"));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(48, "\n\n              ");
				__builder.OpenElement(49, "code");
				__builder.AddAttribute(50, "class", "precon-admin-row__id");
				__builder.AddContent(51, card.Id);
				__builder.CloseElement();
				__builder.AddMarkupContent(52, "\n\n              ");
				__builder.OpenElement(53, "input");
				__builder.AddAttribute(54, "class", "field__input precon-admin-row__deck");
				__builder.AddAttribute(55, "type", "text");
				__builder.AddAttribute(56, "placeholder", "Deck ID or marvelcdb / mc4db link");
				__builder.AddAttribute(57, "value", DeckText(card.Id));
				__builder.AddAttribute(58, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					DeckEntered(card.Id, e.Value?.ToString());
				}));
				__builder.CloseElement();
				__builder.AddMarkupContent(59, "\n\n              ");
				__builder.OpenElement(60, "span");
				__builder.AddAttribute(61, "class", "precon-admin-row__state");
				if (card.Unreleased)
				{
					__builder.AddMarkupContent(62, "<span class=\"t-ink-3\">unreleased, hidden</span>");
				}
				else if (!config.DeckIds.ContainsKey(card.Id))
				{
					__builder.AddMarkupContent(63, "<span class=\"t-ink-3\">needs a deck</span>");
				}
				else if (config.DisabledPreconIds.Contains(card.Id))
				{
					__builder.AddMarkupContent(64, "<span class=\"t-ink-3\">off</span>");
				}
				else
				{
					__builder.AddMarkupContent(65, "<span class=\"precon-admin-row__live\">live</span>");
					if (IsAuto(card.Id))
					{
						__builder.AddMarkupContent(66, "<span class=\"t-ink-3\">, built from the precon's code</span>");
					}
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(67, "div");
			__builder.AddAttribute(68, "class", "admb-acts");
			__builder.OpenComponent<Button>(69);
			__builder.AddComponentParameter(70, "Weight", "primary");
			__builder.AddComponentParameter(71, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Save)));
			__builder.AddComponentParameter(72, "Disabled", RuntimeHelpers.TypeCheck(saving));
			__builder.AddAttribute(73, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(74, saving ? "Saving…" : "Save");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private bool IsAuto(string id)
	{
		if (config.AutoDeckIds != null && config.AutoDeckIds.TryGetValue(id, out var value) && config.DeckIds.TryGetValue(id, out var value2))
		{
			return value == value2;
		}
		return false;
	}

	protected override async Task OnInitializedAsync()
	{
		_ = 1;
		try
		{
			config = (await Http.GetFromJsonAsync<PreconConfigDto>("api/precons/config")) ?? new PreconConfigDto();
			cards = (await Http.GetFromJsonAsync<List<PreconCardDto>>("api/precons/admin/catalog")) ?? new List<PreconCardDto>();
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Failed to load precons: " + ex.Message);
		}
		finally
		{
			loading = false;
		}
	}

	private string DeckText(string id)
	{
		if (!config.DeckIds.TryGetValue(id, out var value))
		{
			return "";
		}
		return value.ToString();
	}

	private void ToggleEnabled(string id, object? value)
	{
		if ((value is bool flag) ? flag : (bool.TryParse(value?.ToString(), out var result) & result))
		{
			config.DisabledPreconIds.Remove(id);
		}
		else if (!config.DisabledPreconIds.Contains(id))
		{
			config.DisabledPreconIds.Add(id);
		}
	}

	private void DeckEntered(string id, string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw))
		{
			config.DeckIds.Remove(id);
			return;
		}
		if (MarvelCdbDeckInput.TryExtractDeckId(raw, out var deckId) && deckId > 0)
		{
			config.DeckIds[id] = deckId;
			return;
		}
		config.DeckIds.Remove(id);
		ToastService.ShowError("Could not read a deck id from \"" + raw + "\".");
	}

	private async Task Save()
	{
		saving = true;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/precons/config", config);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				ToastService.ShowSuccess("Precons saved");
				return;
			}
			ToastService.ShowError($"Save failed: {httpResponseMessage.StatusCode}");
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
