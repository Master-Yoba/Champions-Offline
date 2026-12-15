using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/civilwar")]
public class CivilWar : ComponentBase
{
	private sealed class TableByCode
	{
		public string? GameId { get; set; }
	}

	private int _teamSize = 1;

	private int _side = 1;

	private bool _opening;

	private string? _error;

	private string _code = "";

	private bool _joining;

	private string? _codeError;

	private List<CompetitiveMatchDto>? _matches;

	private bool _mine;

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddMarkupContent(2, "Civil War · Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc cw-body");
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
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Competitive mode</div>\n        <h1 class=\"page__title\">Civil War</h1>\n        <p class=\"page__sub\">\n            Two teams, 1v1 or 2v2. Each side builds a scenario from its own leaders, modular sets and main\n            schemes, then faces the one the other side built. First team to defeat the enemy leader, complete\n            its leader's main scheme, or defeat every enemy identity wins, once both sides have played an equal\n            number of phases. Registration goes first each round.\n        </p></div></header>\n\n    ");
		__builder.OpenElement(18, "div");
		__builder.AddAttribute(19, "class", "cw-open");
		__builder.OpenElement(20, "div");
		__builder.AddAttribute(21, "class", "cw-open__card");
		__builder.AddMarkupContent(22, "<h2>Open a table</h2>\n            ");
		__builder.OpenElement(23, "div");
		__builder.AddAttribute(24, "class", "cw-open__row");
		__builder.AddMarkupContent(25, "<span class=\"t-label\">Teams</span>\n                ");
		__builder.OpenComponent<Button>(26);
		__builder.AddComponentParameter(27, "Size", "sm");
		__builder.AddComponentParameter(28, "Weight", RuntimeHelpers.TypeCheck((_teamSize == 1) ? "primary" : "quiet"));
		__builder.AddComponentParameter(29, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
		{
			_teamSize = 1;
		})));
		__builder.AddAttribute(30, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(31, "1 v 1");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(32, "\n                ");
		__builder.OpenComponent<Button>(33);
		__builder.AddComponentParameter(34, "Size", "sm");
		__builder.AddComponentParameter(35, "Weight", RuntimeHelpers.TypeCheck((_teamSize == 2) ? "primary" : "quiet"));
		__builder.AddComponentParameter(36, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
		{
			_teamSize = 2;
		})));
		__builder.AddAttribute(37, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(38, "2 v 2");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(39, "\n            ");
		__builder.OpenElement(40, "div");
		__builder.AddAttribute(41, "class", "cw-open__row");
		__builder.AddMarkupContent(42, "<span class=\"t-label\">Your side</span>\n                ");
		__builder.OpenComponent<Button>(43);
		__builder.AddComponentParameter(44, "Size", "sm");
		__builder.AddComponentParameter(45, "Weight", RuntimeHelpers.TypeCheck((_side == 1) ? "primary" : "quiet"));
		__builder.AddComponentParameter(46, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
		{
			_side = 1;
		})));
		__builder.AddAttribute(47, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(48, "Registration");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(49, "\n                ");
		__builder.OpenComponent<Button>(50);
		__builder.AddComponentParameter(51, "Size", "sm");
		__builder.AddComponentParameter(52, "Weight", RuntimeHelpers.TypeCheck((_side == 2) ? "primary" : "quiet"));
		__builder.AddComponentParameter(53, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
		{
			_side = 2;
		})));
		__builder.AddAttribute(54, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(55, "Resistance");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(56, "\n            ");
		__builder.AddMarkupContent(57, "<p class=\"t-tiny t-ink-3\">\n                Registration leaders: Iron Man, Captain Marvel, She-Hulk. Resistance leaders: Captain America, Spider-Woman, Vision.\n                Decks and scenarios are chosen in the room; friends join with the table code.\n            </p>\n            ");
		__builder.OpenElement(58, "div");
		__builder.AddAttribute(59, "class", "table__acts");
		__builder.OpenComponent<Button>(60);
		__builder.AddComponentParameter(61, "Weight", "primary");
		__builder.AddComponentParameter(62, "Disabled", RuntimeHelpers.TypeCheck(_opening));
		__builder.AddComponentParameter(63, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)OpenTable)));
		__builder.AddAttribute(64, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(65, _opening ? "Opening…" : "Open the table");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(_error))
		{
			__builder.OpenElement(66, "p");
			__builder.AddAttribute(67, "class", "t-small t-danger");
			__builder.AddContent(68, _error);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(69, "\n\n        ");
		__builder.OpenElement(70, "form");
		__builder.AddAttribute(71, "class", "cw-open__card");
		__builder.AddAttribute(72, "onsubmit", EventCallback.Factory.Create<EventArgs>((object)this, (Func<Task>)JoinByCode));
		__builder.AddMarkupContent(73, "<h2>Join a table</h2>\n            ");
		__builder.OpenElement(74, "label");
		__builder.AddAttribute(75, "class", "field");
		__builder.AddMarkupContent(76, "<span class=\"t-label\">Table code</span>\n                ");
		__builder.OpenElement(77, "input");
		__builder.AddAttribute(78, "class", "field__input");
		__builder.AddAttribute(79, "type", "text");
		__builder.AddAttribute(80, "placeholder", "e.g. 3566W4");
		__builder.AddAttribute(81, "maxlength", "8");
		__builder.AddAttribute(82, "autocapitalize", "characters");
		__builder.AddAttribute(83, "autocomplete", "off");
		__builder.AddAttribute(84, "spellcheck", "false");
		__builder.AddAttribute(85, "value", _code);
		__builder.AddAttribute(86, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
		{
			_code = e.Value?.ToString() ?? string.Empty;
		}));
		__builder.AddAttribute(87, "disabled", _joining);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(88, "\n            ");
		__builder.OpenElement(89, "div");
		__builder.AddAttribute(90, "class", "table__acts");
		__builder.OpenComponent<Button>(91);
		__builder.AddComponentParameter(92, "Size", "sm");
		__builder.AddComponentParameter(93, "Type", "submit");
		__builder.AddComponentParameter(94, "Disabled", RuntimeHelpers.TypeCheck(_joining || _code.Trim().Length < 4));
		__builder.AddAttribute(95, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(96, _joining ? "Finding…" : "Join");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(_codeError))
		{
			__builder.OpenElement(97, "p");
			__builder.AddAttribute(98, "class", "t-small t-danger");
			__builder.AddContent(99, _codeError);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(100, "\n\n    ");
		__builder.AddMarkupContent(101, "<section class=\"cw-rules\"><h2>How a round goes</h2>\n        <ol class=\"t-small t-ink-2\"><li>Registration hero phase, then Resistance hero phase: each team takes its turns, discards, draws and readies.</li>\n            <li>Registration villain phase, then Resistance villain phase: each team's enemy leader schemes or attacks, minions activate, encounter cards are dealt from that team's own deck.</li>\n            <li>Choosing Sides starts in each area. Clear it to earn two of your leader's own player cards per player.</li>\n            <li>Cards that say \"the enemy team\" hand the pick to the other side. \"Your leader\" is the leader your team brought, fighting on the enemy's side of the table.</li>\n            <li>If both sides win in the same window, the tie-breaks decide: enemy main scheme not past stage 1, fewest minions and side schemes, least threat, most hit points, fewest leader attachments.</li></ol></section>");
		List<CompetitiveMatchDto> matches = _matches;
		if (matches != null && matches.Count > 0)
		{
			__builder.OpenElement(102, "section");
			__builder.AddAttribute(103, "class", "cw-matches");
			__builder.OpenElement(104, "h2");
			__builder.AddContent(105, _mine ? "Your matches" : "Recent matches");
			__builder.CloseElement();
			__builder.AddMarkupContent(106, "\n            ");
			__builder.OpenElement(107, "div");
			__builder.AddAttribute(108, "class", "cw-matches__list");
			foreach (CompetitiveMatchDto match in _matches)
			{
				__builder.OpenElement(109, "div");
				RenderTreeBuilder renderTreeBuilder = __builder;
				string text;
				if (match.WinningSide == 1)
				{
					text = "is-reg";
				}
				else
				{
					text = ((match.WinningSide == 2) ? "is-res" : "");
				}
				renderTreeBuilder.AddAttribute(110, "class", "cw-match " + text);
				__builder.OpenElement(111, "div");
				__builder.AddAttribute(112, "class", "cw-match__who");
				__builder.OpenElement(113, "b");
				RenderTreeBuilder renderTreeBuilder2 = __builder;
				string? textContent;
				if (match.WinningSide > 0)
				{
					textContent = CivilWarCatalog.SideName(match.WinningSide) + " won";
				}
				else
				{
					textContent = (match.IsTie ? "Tie" : "Both lost");
				}
				renderTreeBuilder2.AddContent(114, textContent);
				__builder.CloseElement();
				__builder.AddMarkupContent(115, "\n                            ");
				__builder.OpenElement(116, "span");
				__builder.AddAttribute(117, "class", "t-tiny t-ink-3");
				__builder.AddContent(118, match.PlayedAt.ToLocalTime().ToString("d MMM yyyy"));
				__builder.AddMarkupContent(119, " · ");
				__builder.AddContent(120, match.TeamSize);
				__builder.AddContent(121, "v");
				__builder.AddContent(122, match.TeamSize);
				__builder.AddMarkupContent(123, " · ");
				__builder.AddContent(124, match.Turns);
				__builder.AddContent(125, " rounds");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(126, "\n                        ");
				__builder.OpenElement(127, "div");
				__builder.AddAttribute(128, "class", "t-small t-ink-2");
				__builder.AddMarkupContent(129, "\n                            Registration (");
				__builder.AddContent(130, match.RegistrationLeader);
				__builder.AddContent(131, "): ");
				__builder.AddContent(132, string.Join(", ", match.RegistrationPlayers.Zip(match.RegistrationHeroes, (string p, string h) => p + " as " + h)));
				__builder.CloseElement();
				__builder.AddMarkupContent(133, "\n                        ");
				__builder.OpenElement(134, "div");
				__builder.AddAttribute(135, "class", "t-small t-ink-2");
				__builder.AddMarkupContent(136, "\n                            Resistance (");
				__builder.AddContent(137, match.ResistanceLeader);
				__builder.AddContent(138, "): ");
				__builder.AddContent(139, string.Join(", ", match.ResistancePlayers.Zip(match.ResistanceHeroes, (string p, string h) => p + " as " + h)));
				__builder.CloseElement();
				__builder.AddMarkupContent(140, "\n                        ");
				__builder.OpenElement(141, "div");
				__builder.AddAttribute(142, "class", "t-tiny t-ink-3");
				__builder.AddContent(143, match.Summary);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		_ = 2;
		try
		{
			AuthenticationState authenticationState = await AuthState.GetAuthenticationStateAsync();
			CivilWar civilWar = this;
			ClaimsPrincipal user = authenticationState.User;
			civilWar._mine = user != null && user.Identity?.IsAuthenticated == true;
			List<CompetitiveMatchDto> list = ((!_mine) ? null : (await Http.GetFromJsonAsync<List<CompetitiveMatchDto>>("api/game/competitive/matches?mine=true")));
			List<CompetitiveMatchDto> list2 = list;
			if (list2 != null && list2.Count > 0)
			{
				_matches = list2;
				return;
			}
			_mine = false;
			_matches = await Http.GetFromJsonAsync<List<CompetitiveMatchDto>>("api/game/competitive/matches");
		}
		catch
		{
			_matches = null;
		}
	}

	private async Task OpenTable()
	{
		_opening = true;
		_error = null;
		try
		{
			CreateGameRequest request = new CreateGameRequest
			{
				Name = "Civil War",
				MaxPlayers = _teamSize * 2,
				VillainId = string.Empty,
				Difficulty = "Standard",
				Competitive = new CompetitiveTableDto
				{
					TeamSize = _teamSize
				},
				CompetitiveSide = _side
			};
			GameSessionDto gameSessionDto = await GameApi.CreateGameAsync(request);
			if (gameSessionDto == null)
			{
				_error = "The table could not be opened.";
			}
			else
			{
				Navigation.NavigateTo("/game/" + gameSessionDto.Id);
			}
		}
		catch (Exception ex)
		{
			_error = ex.Message;
		}
		finally
		{
			_opening = false;
		}
	}

	private async Task JoinByCode()
	{
		string text = _code.Trim().ToUpperInvariant().Replace("-", "");
		if (text.Length < 4 || _joining)
		{
			return;
		}
		_joining = true;
		_codeError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.GetAsync("api/game/code/" + Uri.EscapeDataString(text));
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				TableByCode tableByCode = await httpResponseMessage.Content.ReadFromJsonAsync<TableByCode>();
				if (!string.IsNullOrEmpty(tableByCode?.GameId))
				{
					Navigation.NavigateTo("/game/" + tableByCode.GameId);
					return;
				}
			}
			_codeError = "No open table has that code. Check it with the host.";
		}
		catch (Exception ex)
		{
			_codeError = ex.Message;
		}
		finally
		{
			_joining = false;
		}
	}
}
