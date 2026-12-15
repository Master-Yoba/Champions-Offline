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
[Route("/admin/users/games")]
public class AdminUserGames : ComponentBase
{
	private class AdminUserGamesResponse
	{
		public int TotalPlayers { get; set; }

		public int TotalGames { get; set; }

		public int TotalWins { get; set; }

		public int TotalLosses { get; set; }

		public int Returned { get; set; }

		public List<AdminUserGamesRow> Rows { get; set; } = new List<AdminUserGamesRow>();
	}

	private class AdminUserGamesRow
	{
		public string? UserId { get; set; }

		public string? GuestId { get; set; }

		public bool IsGuest { get; set; }

		public string DisplayName { get; set; } = "";

		public string? Email { get; set; }

		public string? Slug { get; set; }

		public int Games { get; set; }

		public int Wins { get; set; }

		public int Losses { get; set; }

		public int TotalTurns { get; set; }

		public DateTime FirstGame { get; set; }

		public DateTime LastGame { get; set; }

		public double WinRate { get; set; }
	}

	private AdminUserGamesResponse? data;

	private bool includeGuests;

	private string sort = "games";

	private bool loading = true;

	private string? error;

	private string OverallWinRate
	{
		get
		{
			if (data == null)
			{
				return "—";
			}
			int num = data.TotalWins + data.TotalLosses;
			if (num <= 0)
			{
				return "—";
			}
			return (100.0 * (double)data.TotalWins / (double)num).ToString("0.#") + "%";
		}
	}

	private string AveragePerPlayer
	{
		get
		{
			AdminUserGamesResponse adminUserGamesResponse = data;
			if (adminUserGamesResponse == null || adminUserGamesResponse.TotalPlayers <= 0)
			{
				return "—";
			}
			return ((double)data.TotalGames / (double)data.TotalPlayers).ToString("0.#");
		}
	}

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Admin · Games by user");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/admin/users");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Users");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n        <h1 class=\"page__title\">Games by user</h1>\n        <p class=\"page__sub\">\n          How many games each player has finished, and how they've fared. Click a column\n          heading to sort by it.\n        </p>\n        <p class=\"t-small t-ink-3 adm__note\">\n          Completed games only — a game someone abandoned partway never gets recorded, and\n          accounts that have never finished one don't appear at all. Win rate is measured\n          over decided games, so an unresolved result doesn't count against anyone.\n        </p></div></header>\n\n    ");
		__builder.OpenElement(18, "section");
		__builder.AddAttribute(19, "class", "row row--3 row--wrap adm__section");
		__builder.OpenElement(20, "label");
		__builder.AddAttribute(21, "class", "row row--2 t-small");
		__builder.OpenElement(22, "input");
		__builder.AddAttribute(23, "type", "checkbox");
		__builder.AddAttribute(24, "checked", includeGuests);
		__builder.AddAttribute(25, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)ToggleGuests));
		__builder.CloseElement();
		__builder.AddMarkupContent(26, "\n        ");
		__builder.AddMarkupContent(27, "<span>Include anonymous guests</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(28, "\n      <span class=\"row__spacer\"></span>\n      ");
		__builder.OpenElement(29, "button");
		__builder.AddAttribute(30, "class", "btn btn--sm");
		__builder.AddAttribute(31, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Load));
		__builder.AddAttribute(32, "disabled", loading);
		__builder.AddContent(33, loading ? "Loading…" : "Refresh");
		__builder.CloseElement();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(error))
		{
			__builder.OpenElement(34, "p");
			__builder.AddAttribute(35, "class", "t-small t-danger");
			__builder.AddContent(36, error);
			__builder.CloseElement();
		}
		if (loading && data == null)
		{
			__builder.AddMarkupContent(37, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (data == null || data.Rows.Count == 0)
		{
			__builder.AddMarkupContent(38, "<p class=\"t-prose t-ink-3\">No completed games recorded yet.</p>");
		}
		else
		{
			__builder.OpenElement(39, "dl");
			__builder.AddAttribute(40, "class", "tally");
			__builder.OpenElement(41, "div");
			__builder.AddMarkupContent(42, "<dt>Players</dt>");
			__builder.OpenElement(43, "dd");
			__builder.AddAttribute(44, "class", "t-num");
			__builder.AddContent(45, data.TotalPlayers.ToString("N0"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(46, "\n        ");
			__builder.OpenElement(47, "div");
			__builder.AddMarkupContent(48, "<dt>Games</dt>");
			__builder.OpenElement(49, "dd");
			__builder.AddAttribute(50, "class", "t-num");
			__builder.AddContent(51, data.TotalGames.ToString("N0"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(52, "\n        ");
			__builder.OpenElement(53, "div");
			__builder.AddMarkupContent(54, "<dt>Overall win rate</dt>");
			__builder.OpenElement(55, "dd");
			__builder.AddAttribute(56, "class", "t-num");
			__builder.AddContent(57, OverallWinRate);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(58, "\n        ");
			__builder.OpenElement(59, "div");
			__builder.AddMarkupContent(60, "<dt>Games per player</dt>");
			__builder.OpenElement(61, "dd");
			__builder.AddAttribute(62, "class", "t-num");
			__builder.AddContent(63, AveragePerPlayer);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(64, "section");
			__builder.OpenElement(65, "div");
			__builder.AddAttribute(66, "class", "tbl-wrap");
			__builder.OpenElement(67, "table");
			__builder.AddAttribute(68, "class", "tbl");
			__builder.OpenElement(69, "thead");
			__builder.OpenElement(70, "tr");
			__builder.AddMarkupContent(71, "<th class=\"adm__num\">#</th>\n                ");
			__builder.OpenElement(72, "th");
			__builder.OpenElement(73, "button");
			__builder.AddAttribute(74, "class", "adm__sort");
			__builder.AddAttribute(75, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SortBy("name")));
			__builder.AddContent(76, "Player ");
			__builder.AddContent(77, SortMark("name"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(78, "\n                ");
			__builder.OpenElement(79, "th");
			__builder.AddAttribute(80, "class", "adm__num");
			__builder.OpenElement(81, "button");
			__builder.AddAttribute(82, "class", "adm__sort");
			__builder.AddAttribute(83, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SortBy("games")));
			__builder.AddContent(84, "Games ");
			__builder.AddContent(85, SortMark("games"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(86, "\n                ");
			__builder.OpenElement(87, "th");
			__builder.AddAttribute(88, "class", "adm__num");
			__builder.OpenElement(89, "button");
			__builder.AddAttribute(90, "class", "adm__sort");
			__builder.AddAttribute(91, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SortBy("wins")));
			__builder.AddContent(92, "W ");
			__builder.AddContent(93, SortMark("wins"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(94, "\n                ");
			__builder.AddMarkupContent(95, "<th class=\"adm__num\">L</th>\n                ");
			__builder.OpenElement(96, "th");
			__builder.AddAttribute(97, "class", "adm__num");
			__builder.OpenElement(98, "button");
			__builder.AddAttribute(99, "class", "adm__sort");
			__builder.AddAttribute(100, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SortBy("winrate")));
			__builder.AddContent(101, "Win % ");
			__builder.AddContent(102, SortMark("winrate"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(103, "\n                ");
			__builder.AddMarkupContent(104, "<th class=\"adm__num\">Turns</th>\n                ");
			__builder.OpenElement(105, "th");
			__builder.OpenElement(106, "button");
			__builder.AddAttribute(107, "class", "adm__sort");
			__builder.AddAttribute(108, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SortBy("first")));
			__builder.AddContent(109, "First ");
			__builder.AddContent(110, SortMark("first"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(111, "\n                ");
			__builder.OpenElement(112, "th");
			__builder.OpenElement(113, "button");
			__builder.AddAttribute(114, "class", "adm__sort");
			__builder.AddAttribute(115, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SortBy("last")));
			__builder.AddContent(116, "Last ");
			__builder.AddContent(117, SortMark("last"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(118, "\n            ");
			__builder.OpenElement(119, "tbody");
			int num = 0;
			foreach (AdminUserGamesRow row in data.Rows)
			{
				num++;
				__builder.OpenElement(120, "tr");
				__builder.OpenElement(121, "td");
				__builder.AddAttribute(122, "class", "adm__num t-ink-3");
				__builder.AddContent(123, num);
				__builder.CloseElement();
				__builder.AddMarkupContent(124, "\n                  ");
				__builder.OpenElement(125, "td");
				__builder.OpenElement(126, "div");
				__builder.AddAttribute(127, "class", "row row--2 adm__itemname");
				__builder.AddContent(128, row.DisplayName);
				if (row.IsGuest)
				{
					__builder.AddMarkupContent(129, "<span class=\"adm__tag\">guest</span>");
				}
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(row.Email))
				{
					__builder.OpenElement(130, "div");
					__builder.AddAttribute(131, "class", "t-tiny t-ink-3 adm__hide-sm");
					__builder.AddContent(132, row.Email);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(133, "\n                  ");
				__builder.OpenElement(134, "td");
				__builder.AddAttribute(135, "class", "adm__num adm__itemname");
				__builder.AddContent(136, row.Games);
				__builder.CloseElement();
				__builder.AddMarkupContent(137, "\n                  ");
				__builder.OpenElement(138, "td");
				__builder.AddAttribute(139, "class", "adm__num t-ok");
				__builder.AddContent(140, row.Wins);
				__builder.CloseElement();
				__builder.AddMarkupContent(141, "\n                  ");
				__builder.OpenElement(142, "td");
				__builder.AddAttribute(143, "class", "adm__num t-danger");
				__builder.AddContent(144, row.Losses);
				__builder.CloseElement();
				__builder.AddMarkupContent(145, "\n                  ");
				__builder.OpenElement(146, "td");
				__builder.AddAttribute(147, "class", "adm__num");
				__builder.AddContent(148, row.WinRate.ToString("0.#"));
				__builder.AddContent(149, "%");
				__builder.CloseElement();
				__builder.AddMarkupContent(150, "\n                  ");
				__builder.OpenElement(151, "td");
				__builder.AddAttribute(152, "class", "adm__num t-ink-3");
				__builder.AddContent(153, row.TotalTurns);
				__builder.CloseElement();
				__builder.AddMarkupContent(154, "\n                  ");
				__builder.OpenElement(155, "td");
				__builder.AddAttribute(156, "class", "t-ink-3 adm__nowrap");
				__builder.AddContent(157, row.FirstGame.ToLocalTime().ToString("MMM d, yyyy"));
				__builder.CloseElement();
				__builder.AddMarkupContent(158, "\n                  ");
				__builder.OpenElement(159, "td");
				__builder.AddAttribute(160, "class", "t-ink-3 adm__nowrap");
				__builder.AddContent(161, row.LastGame.ToLocalTime().ToString("MMM d, yyyy"));
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (data.TotalPlayers > data.Rows.Count)
			{
				__builder.OpenElement(162, "p");
				__builder.AddAttribute(163, "class", "t-small t-ink-3");
				__builder.AddMarkupContent(164, "\n            Showing the top ");
				__builder.AddContent(165, data.Rows.Count);
				__builder.AddContent(166, " of ");
				__builder.AddContent(167, data.TotalPlayers);
				__builder.AddMarkupContent(168, " players.\n          ");
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		await Load();
	}

	private async Task ToggleGuests(ChangeEventArgs e)
	{
		AdminUserGames adminUserGames = this;
		object value = e.Value;
		bool flag = default;
		int num;
		if (value is bool)
		{
			flag = (bool)value;
			num = 1;
		}
		else
		{
			num = 0;
		}
		adminUserGames.includeGuests = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		await Load();
	}

	private async Task SortBy(string column)
	{
		sort = column;
		await Load();
	}

	private string SortMark(string column)
	{
		if (!(sort == column))
		{
			return "";
		}
		return "▼";
	}

	private async Task Load()
	{
		loading = true;
		error = null;
		try
		{
			string requestUri = "api/admin/users/games?includeGuests=" + includeGuests.ToString().ToLowerInvariant() + "&sort=" + sort;
			data = await Http.GetFromJsonAsync<AdminUserGamesResponse>(requestUri);
		}
		catch (Exception ex)
		{
			error = "Failed to load games: " + ex.Message;
		}
		finally
		{
			loading = false;
		}
	}
}
