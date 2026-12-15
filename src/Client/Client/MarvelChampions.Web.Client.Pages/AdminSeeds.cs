using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Authorize(Roles = "Admin")]
[Route("/admin/seeds")]
public class AdminSeeds : ComponentBase
{
	private class SaveSeedRequest
	{
		public string SourceGameId { get; set; } = "";

		public string? Name { get; set; }
	}

	private class GameSeedDto
	{
		public string Id { get; set; } = "";

		public string Name { get; set; } = "";

		public DateTime CreatedAt { get; set; }

		public string? SourceGameId { get; set; }

		public string HeroName { get; set; } = "";

		public string VillainName { get; set; } = "";

		public int Turn { get; set; }

		public string Difficulty { get; set; } = "Standard";

		public int TimesStarted { get; set; }
	}

	private class StartFromSeedResponse
	{
		public string GameSessionId { get; set; } = "";
	}

	private List<GameSeedDto> seeds = new List<GameSeedDto>();

	private bool loading = true;

	private bool isSaving;

	private string? startingSeedId;

	private string sourceGameId = "";

	private string seedName = "";

	private string? saveError;

	private string? saveSuccess;

	private string? listError;

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Admin · Game Seeds");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/test");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Back");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n        <h1 class=\"page__title\">Game Seeds</h1>\n        <p class=\"page__sub\">\n          Snapshot a live game into a named seed, then start fresh games from it —\n          identical decks, hands, and board state every time.\n        </p>\n        <p class=\"t-small t-ink-3 adm__note\">\n          Save only works during a quiet moment of the player phase (no open choices,\n          attacks, or villain phase). Seeds are held in server memory and are cleared\n          when the server restarts.\n        </p></div></header>\n\n    ");
		__builder.OpenElement(18, "section");
		__builder.AddAttribute(19, "class", "adm__section");
		__builder.AddMarkupContent(20, "<h2 class=\"t-label t-label--lg\">Save current game as seed</h2>\n      ");
		__builder.OpenElement(21, "div");
		__builder.AddAttribute(22, "class", "adm__form");
		__builder.OpenElement(23, "label");
		__builder.AddAttribute(24, "class", "field");
		__builder.AddMarkupContent(25, "<span class=\"t-label\">Game ID</span>\n          ");
		__builder.OpenElement(26, "input");
		__builder.AddAttribute(27, "class", "field__input");
		__builder.AddAttribute(28, "placeholder", "From the game URL: /game/{id}");
		__builder.AddAttribute(29, "value", BindConverter.FormatValue(sourceGameId));
		__builder.AddAttribute(30, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			sourceGameId = __value;
		}, sourceGameId));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(31, "\n        ");
		__builder.OpenElement(32, "label");
		__builder.AddAttribute(33, "class", "field");
		__builder.AddMarkupContent(34, "<span class=\"t-label\">Seed name</span>\n          ");
		__builder.OpenElement(35, "input");
		__builder.AddAttribute(36, "class", "field__input");
		__builder.AddAttribute(37, "placeholder", "e.g. Weekly seed — Taskmaster turn 3");
		__builder.AddAttribute(38, "value", BindConverter.FormatValue(seedName));
		__builder.AddAttribute(39, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			seedName = __value;
		}, seedName));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(40, "\n      ");
		__builder.OpenElement(41, "div");
		__builder.AddAttribute(42, "class", "row row--2");
		__builder.OpenElement(43, "button");
		__builder.AddAttribute(44, "class", "btn btn--primary");
		__builder.AddAttribute(45, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SaveSeed));
		__builder.AddAttribute(46, "disabled", isSaving);
		__builder.AddContent(47, isSaving ? "Saving…" : "Save as Seed");
		__builder.CloseElement();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(saveError))
		{
			__builder.OpenElement(48, "p");
			__builder.AddAttribute(49, "class", "t-small t-danger");
			__builder.AddContent(50, saveError);
			__builder.CloseElement();
		}
		if (!string.IsNullOrEmpty(saveSuccess))
		{
			__builder.OpenElement(51, "p");
			__builder.AddAttribute(52, "class", "t-small t-ok");
			__builder.AddContent(53, saveSuccess);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(54, "\n\n    ");
		__builder.OpenElement(55, "section");
		__builder.AddAttribute(56, "class", "adm__section");
		__builder.OpenElement(57, "div");
		__builder.AddAttribute(58, "class", "row row--3");
		__builder.AddMarkupContent(59, "<h2 class=\"t-label t-label--lg\">Saved seeds</h2>\n        <span class=\"row__spacer\"></span>\n        ");
		__builder.OpenElement(60, "button");
		__builder.AddAttribute(61, "class", "btn btn--sm");
		__builder.AddAttribute(62, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LoadSeeds));
		__builder.AddContent(63, "Refresh");
		__builder.CloseElement();
		__builder.CloseElement();
		if (loading)
		{
			__builder.AddMarkupContent(64, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (seeds.Count == 0)
		{
			__builder.AddMarkupContent(65, "<p class=\"t-prose t-ink-3\">No seeds saved yet.</p>");
		}
		else
		{
			__builder.OpenElement(66, "div");
			__builder.AddAttribute(67, "class", "adm__list");
			foreach (GameSeedDto s in seeds)
			{
				__builder.OpenElement(68, "div");
				__builder.AddAttribute(69, "class", "adm__item");
				__builder.OpenElement(70, "div");
				__builder.AddAttribute(71, "class", "adm__itemmain");
				__builder.OpenElement(72, "div");
				__builder.AddAttribute(73, "class", "t-body t-ink-1 adm__itemname");
				__builder.AddContent(74, s.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(75, "\n                ");
				__builder.OpenElement(76, "div");
				__builder.AddAttribute(77, "class", "t-small");
				__builder.AddContent(78, s.HeroName);
				__builder.AddContent(79, " vs ");
				__builder.AddContent(80, s.VillainName);
				__builder.AddMarkupContent(81, " · turn ");
				__builder.AddContent(82, s.Turn);
				__builder.AddMarkupContent(83, " · ");
				__builder.AddContent(84, s.Difficulty);
				__builder.CloseElement();
				__builder.AddMarkupContent(85, "\n                ");
				__builder.OpenElement(86, "div");
				__builder.AddAttribute(87, "class", "t-small t-ink-3");
				__builder.AddMarkupContent(88, "\n                  Saved ");
				__builder.AddContent(89, s.CreatedAt.ToLocalTime().ToString("g"));
				__builder.AddMarkupContent(90, " · started ");
				__builder.AddContent(91, s.TimesStarted);
				__builder.AddContent(92, " time");
				__builder.AddContent(93, (s.TimesStarted == 1) ? "" : "s");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(94, "\n              ");
				__builder.OpenElement(95, "div");
				__builder.AddAttribute(96, "class", "row row--2 adm__acts");
				__builder.OpenElement(97, "button");
				__builder.AddAttribute(98, "class", "btn btn--primary btn--sm");
				__builder.AddAttribute(99, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => StartFromSeed(s)));
				__builder.AddAttribute(100, "disabled", startingSeedId != null);
				__builder.AddContent(101, (startingSeedId == s.Id) ? "Starting…" : "Start Game");
				__builder.CloseElement();
				__builder.AddMarkupContent(102, "\n                ");
				__builder.OpenElement(103, "button");
				__builder.AddAttribute(104, "class", "btn btn--danger btn--sm");
				__builder.AddAttribute(105, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DeleteSeed(s)));
				__builder.AddContent(106, "Delete");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (!string.IsNullOrEmpty(listError))
		{
			__builder.OpenElement(107, "p");
			__builder.AddAttribute(108, "class", "t-small t-danger");
			__builder.AddContent(109, listError);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		await LoadSeeds();
	}

	private async Task LoadSeeds()
	{
		loading = true;
		listError = null;
		try
		{
			seeds = (await Http.GetFromJsonAsync<List<GameSeedDto>>("api/admin/seeds")) ?? new List<GameSeedDto>();
		}
		catch (Exception ex)
		{
			listError = "Failed to load seeds: " + ex.Message;
		}
		finally
		{
			loading = false;
		}
	}

	private async Task SaveSeed()
	{
		saveError = null;
		saveSuccess = null;
		if (string.IsNullOrWhiteSpace(sourceGameId))
		{
			saveError = "Enter the game ID (it's the last part of the game URL).";
			return;
		}
		isSaving = true;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/admin/seeds", new SaveSeedRequest
			{
				SourceGameId = sourceGameId.Trim(),
				Name = seedName
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				GameSeedDto gameSeedDto = await httpResponseMessage.Content.ReadFromJsonAsync<GameSeedDto>();
				saveSuccess = $"Saved seed \"{gameSeedDto?.Name}\" ({gameSeedDto?.HeroName} vs {gameSeedDto?.VillainName}, turn {gameSeedDto?.Turn}).";
				seedName = "";
				await LoadSeeds();
			}
			else
			{
				saveError = await httpResponseMessage.Content.ReadAsStringAsync();
			}
		}
		catch (Exception ex)
		{
			saveError = "Error: " + ex.Message;
		}
		finally
		{
			isSaving = false;
		}
	}

	private async Task StartFromSeed(GameSeedDto seed)
	{
		startingSeedId = seed.Id;
		listError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsync("api/admin/seeds/" + seed.Id + "/start", null);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				StartFromSeedResponse startFromSeedResponse = await httpResponseMessage.Content.ReadFromJsonAsync<StartFromSeedResponse>();
				if (!string.IsNullOrEmpty(startFromSeedResponse?.GameSessionId))
				{
					Navigation.NavigateTo("/game/" + startFromSeedResponse.GameSessionId);
				}
				else
				{
					listError = "Server did not return a game ID.";
				}
			}
			else
			{
				listError = await httpResponseMessage.Content.ReadAsStringAsync();
			}
		}
		catch (Exception ex)
		{
			listError = "Error: " + ex.Message;
		}
		finally
		{
			startingSeedId = null;
		}
	}

	private async Task DeleteSeed(GameSeedDto seed)
	{
		listError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.DeleteAsync("api/admin/seeds/" + seed.Id);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				seeds.Remove(seed);
			}
			else
			{
				listError = await httpResponseMessage.Content.ReadAsStringAsync();
			}
		}
		catch (Exception ex)
		{
			listError = "Error: " + ex.Message;
		}
	}
}
