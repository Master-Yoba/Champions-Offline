using System;
using System.Collections.Generic;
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

[Authorize(Roles = "Admin")]
[Route("/admin/decks")]
public class AdminDecks : ComponentBase
{
	private List<AdminDeckRowDto>? _rows;

	private string _q = "";

	private bool _loading;

	private string? _error;

	[SupplyParameterFromQuery(Name = "user")]
	public string? User { get; set; }

	[Inject]
	private NavigationManager Nav { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Admin · Decks · Marvel Champions");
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
		__builder.OpenElement(17, "header");
		__builder.AddAttribute(18, "class", "cyc__head");
		__builder.OpenElement(19, "div");
		__builder.AddMarkupContent(20, "<div class=\"page__eyebrow\">Admin</div>\n        ");
		__builder.AddMarkupContent(21, "<h1 class=\"page__title\">Decks</h1>\n        ");
		__builder.OpenElement(22, "p");
		__builder.AddAttribute(23, "class", "page__sub");
		__builder.AddMarkupContent(24, "\n          Every deck built here, shared or private.");
		__builder.AddContent(25, string.IsNullOrEmpty(User) ? "" : " Showing one account's decks.");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(26, "\n\n    ");
		__builder.OpenElement(27, "div");
		__builder.AddAttribute(28, "class", "sift admdecks__bar");
		__builder.OpenElement(29, "input");
		__builder.AddAttribute(30, "class", "field__input");
		__builder.AddAttribute(31, "type", "search");
		__builder.AddAttribute(32, "placeholder", "Deck, hero or owner");
		__builder.AddAttribute(33, "aria-label", "Search decks");
		__builder.AddAttribute(34, "value", _q);
		__builder.AddAttribute(35, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
		{
			_q = e.Value?.ToString() ?? string.Empty;
		}));
		__builder.AddAttribute(36, "onkeyup", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)KeyUp));
		__builder.CloseElement();
		__builder.AddMarkupContent(37, "\n      ");
		__builder.OpenComponent<Button>(38);
		__builder.AddComponentParameter(39, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LoadAsync)));
		__builder.AddComponentParameter(40, "Disabled", RuntimeHelpers.TypeCheck(_loading));
		__builder.AddAttribute(41, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(42, _loading ? "Searching…" : "Search");
		}));
		__builder.CloseComponent();
		if (!string.IsNullOrEmpty(User))
		{
			__builder.OpenComponent<Button>(43);
			__builder.AddComponentParameter(44, "Weight", "quiet");
			__builder.AddComponentParameter(45, "Href", "/admin/decks");
			__builder.AddAttribute(46, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(47, "All accounts");
			}));
			__builder.CloseComponent();
		}
		__builder.CloseElement();
		if (_error != null)
		{
			__builder.OpenElement(48, "p");
			__builder.AddAttribute(49, "class", "t-small t-danger");
			__builder.AddContent(50, _error);
			__builder.CloseElement();
		}
		else if (_rows == null)
		{
			__builder.AddMarkupContent(51, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (_rows.Count == 0)
		{
			__builder.AddMarkupContent(52, "<p class=\"t-prose t-ink-3\">No decks match.</p>");
		}
		else
		{
			__builder.OpenElement(53, "div");
			__builder.AddAttribute(54, "class", "tbl-wrap");
			__builder.OpenElement(55, "table");
			__builder.AddAttribute(56, "class", "tbl");
			__builder.AddMarkupContent(57, "<thead><tr><th>Deck</th><th>Hero</th><th>Aspect</th><th>Owner</th><th>Shared</th><th>Edited</th></tr></thead>\n          ");
			__builder.OpenElement(58, "tbody");
			foreach (AdminDeckRowDto row in _rows)
			{
				__builder.OpenElement(59, "tr");
				__builder.OpenElement(60, "td");
				__builder.OpenElement(61, "a");
				__builder.AddAttribute(62, "href", $"/admin/deck/{row.Id}");
				__builder.AddContent(63, string.IsNullOrWhiteSpace(row.Name) ? "(unnamed)" : row.Name);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(64, "\n                ");
				__builder.OpenElement(65, "td");
				__builder.AddContent(66, row.HeroName);
				__builder.CloseElement();
				__builder.AddMarkupContent(67, "\n                ");
				__builder.OpenElement(68, "td");
				__builder.AddContent(69, row.Aspects.Replace("|", " / ").Replace(",", " / "));
				__builder.CloseElement();
				__builder.AddMarkupContent(70, "\n                ");
				__builder.OpenElement(71, "td");
				__builder.OpenElement(72, "a");
				__builder.AddAttribute(73, "class", "t-ink-2");
				__builder.AddAttribute(74, "href", "/admin/decks?user=" + Uri.EscapeDataString(row.OwnerId));
				__builder.AddContent(75, string.IsNullOrEmpty(row.OwnerName) ? "(no name)" : row.OwnerName);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(76, "\n                ");
				__builder.OpenElement(77, "td");
				__builder.AddContent(78, row.IsPublic ? "Shared" : "Private");
				__builder.CloseElement();
				__builder.AddMarkupContent(79, "\n                ");
				__builder.OpenElement(80, "td");
				__builder.AddAttribute(81, "class", "t-ink-3");
				__builder.AddContent(82, row.ModifiedAt.ToLocalTime().ToString("d MMM yyyy"));
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(83, "\n      ");
			__builder.OpenElement(84, "p");
			__builder.AddAttribute(85, "class", "t-tiny t-ink-3");
			__builder.AddContent(86, _rows.Count);
			__builder.AddContent(87, " shown, newest first (up to 500).");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override Task OnParametersSetAsync()
	{
		return LoadAsync();
	}

	private async Task KeyUp(KeyboardEventArgs e)
	{
		if (e.Key == "Enter")
		{
			await LoadAsync();
		}
	}

	private async Task LoadAsync()
	{
		_loading = true;
		_error = null;
		try
		{
			string text = "api/deck-builder/admin/decks?take=500";
			if (!string.IsNullOrEmpty(User))
			{
				text = text + "&userId=" + Uri.EscapeDataString(User);
			}
			if (!string.IsNullOrWhiteSpace(_q))
			{
				text = text + "&q=" + Uri.EscapeDataString(_q.Trim());
			}
			_rows = (await Http.GetFromJsonAsync<List<AdminDeckRowDto>>(text)) ?? new List<AdminDeckRowDto>();
		}
		catch
		{
			_error = "Couldn't load decks. Admins only.";
		}
		finally
		{
			_loading = false;
		}
	}
}
