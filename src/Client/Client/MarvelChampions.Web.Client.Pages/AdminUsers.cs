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
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[Authorize(Roles = "Admin")]
[Route("/admin/users")]
public class AdminUsers : ComponentBase
{
	private class AdminUserDto
	{
		public string Id { get; set; } = "";

		public string Email { get; set; } = "";

		public string DisplayName { get; set; } = "";

		public string? Slug { get; set; }

		public bool HasPassword { get; set; }

		public DateTime CreatedAt { get; set; }

		public DateTime LastLoginAt { get; set; }

		public List<string> PrivateHeroes { get; set; } = new List<string>();
	}

	private class AdminResetPasswordRequest
	{
		public string? NewPassword { get; set; }
	}

	private class AdminResetPasswordResponse
	{
		public bool Success { get; set; }

		public string Message { get; set; } = "";

		public string Email { get; set; } = "";

		public string TemporaryPassword { get; set; } = "";
	}

	private List<AdminUserDto> users = new List<AdminUserDto>();

	private Dictionary<string, string> resetResults = new Dictionary<string, string>();

	private string searchTerm = "";

	private bool loading = true;

	private string? confirmingId;

	private string? resettingId;

	private string? listError;

	private List<string> privateHeroes = new List<string>();

	private string? accessBusyId;

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Admin · Users");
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
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n        <h1 class=\"page__title\">Users</h1>\n        <p class=\"page__sub\">\n          Look up an account and issue a temporary password for someone who's locked out.\n        </p>\n        <p class=\"t-small t-ink-3 adm__note\">\n          Private heroes and scenarios (fan-made content still being vetted) are visible only\n          to admins and the accounts granted them below. A scenario and its recommended\n          modular set are granted separately.\n        </p>\n        <p class=\"t-small t-ink-3 adm__note\">\n          The temporary password is shown once, here — send it to the player yourself, and\n          tell them to change it at <code class=\"t-mono\">/profile/edit</code>. Their existing sessions stay\n          valid for up to 30 minutes after a reset.\n        </p></div></header>\n\n    ");
		__builder.OpenElement(18, "section");
		__builder.AddAttribute(19, "class", "adm__section");
		__builder.OpenElement(20, "div");
		__builder.AddAttribute(21, "class", "sift");
		__builder.OpenElement(22, "input");
		__builder.AddAttribute(23, "class", "field__input admusers__search");
		__builder.AddAttribute(24, "onkeydown", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)OnSearchKeyDown));
		__builder.AddAttribute(25, "placeholder", "Search by email, display name, or handle");
		__builder.AddAttribute(26, "aria-label", "Search accounts");
		__builder.AddAttribute(27, "value", BindConverter.FormatValue(searchTerm));
		__builder.AddAttribute(28, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			searchTerm = __value;
		}, searchTerm));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.AddMarkupContent(29, "\n        ");
		__builder.OpenElement(30, "button");
		__builder.AddAttribute(31, "class", "btn btn--primary");
		__builder.AddAttribute(32, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LoadUsers));
		__builder.AddAttribute(33, "disabled", loading);
		__builder.AddContent(34, loading ? "Searching…" : "Search");
		__builder.CloseElement();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(listError))
		{
			__builder.OpenElement(35, "p");
			__builder.AddAttribute(36, "class", "t-small t-danger");
			__builder.AddContent(37, listError);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(38, "\n\n    ");
		__builder.OpenElement(39, "section");
		__builder.AddAttribute(40, "class", "adm__section");
		if (loading)
		{
			__builder.AddMarkupContent(41, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (users.Count == 0)
		{
			__builder.AddMarkupContent(42, "<p class=\"t-prose t-ink-3\">No accounts matched.</p>");
		}
		else
		{
			__builder.OpenElement(43, "div");
			__builder.AddAttribute(44, "class", "adm__list");
			foreach (AdminUserDto u in users)
			{
				__builder.OpenElement(45, "div");
				__builder.AddAttribute(46, "class", "adm__item");
				__builder.OpenElement(47, "div");
				__builder.AddAttribute(48, "class", "adm__itemmain");
				__builder.OpenElement(49, "div");
				__builder.AddAttribute(50, "class", "row row--2 t-body t-ink-1 adm__itemname");
				__builder.AddContent(51, u.DisplayName);
				if (!u.HasPassword)
				{
					__builder.AddMarkupContent(52, "<span class=\"adm__tag adm__tag--warn\">no password</span>");
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(53, "\n                ");
				__builder.OpenElement(54, "div");
				__builder.AddAttribute(55, "class", "t-small");
				__builder.AddContent(56, u.Email);
				__builder.CloseElement();
				__builder.AddMarkupContent(57, "\n                ");
				__builder.OpenElement(58, "div");
				__builder.AddAttribute(59, "class", "t-small");
				__builder.OpenElement(60, "a");
				__builder.AddAttribute(61, "class", "adm__link");
				__builder.AddAttribute(62, "href", "/admin/profile/" + u.Id);
				__builder.AddContent(63, "Profile");
				__builder.CloseElement();
				__builder.AddMarkupContent(64, " ·\n                  ");
				__builder.OpenElement(65, "a");
				__builder.AddAttribute(66, "class", "adm__link");
				__builder.AddAttribute(67, "href", "/admin/decks?user=" + Uri.EscapeDataString(u.Id));
				__builder.AddContent(68, "Decks");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(69, "\n                ");
				__builder.OpenElement(70, "div");
				__builder.AddAttribute(71, "class", "t-small t-ink-3");
				__builder.AddContent(72, string.IsNullOrEmpty(u.Slug) ? "no handle" : ("/u/" + u.Slug));
				__builder.AddMarkupContent(73, "\n                  · joined ");
				__builder.AddContent(74, u.CreatedAt.ToLocalTime().ToString("MMM d, yyyy"));
				__builder.AddMarkupContent(75, "\n                  · last seen ");
				__builder.AddContent(76, u.LastLoginAt.ToLocalTime().ToString("MMM d, yyyy"));
				__builder.CloseElement();
				if (privateHeroes.Count > 0)
				{
					__builder.OpenElement(77, "div");
					__builder.AddAttribute(78, "class", "row row--2 row--wrap admusers__access");
					foreach (string hero in privateHeroes)
					{
						bool granted = u.PrivateHeroes.Contains(hero);
						__builder.OpenElement(79, "button");
						__builder.AddAttribute(80, "class", "btn btn--sm " + (granted ? "admusers__granted" : ""));
						__builder.AddAttribute(81, "disabled", accessBusyId == u.Id);
						__builder.AddAttribute(82, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetHeroAccess(u, hero, !granted)));
						__builder.AddContent(83, granted ? (hero + " — revoke") : ("Grant " + hero));
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (resetResults.TryGetValue(u.Id, out string temp))
				{
					__builder.OpenElement(84, "div");
					__builder.AddAttribute(85, "class", "row row--3 row--wrap admusers__temp");
					__builder.AddMarkupContent(86, "<span class=\"t-label\">Temporary password</span>\n                    ");
					__builder.OpenElement(87, "code");
					__builder.AddAttribute(88, "class", "t-mono admusers__code");
					__builder.AddContent(89, temp);
					__builder.CloseElement();
					__builder.AddMarkupContent(90, "\n                    ");
					__builder.OpenElement(91, "button");
					__builder.AddAttribute(92, "class", "btn btn--sm");
					__builder.AddAttribute(93, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => CopyAsync(temp)));
					__builder.AddContent(94, "Copy");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(95, "\n              ");
				__builder.OpenElement(96, "div");
				__builder.AddAttribute(97, "class", "row row--2 adm__acts");
				if (confirmingId == u.Id)
				{
					__builder.OpenElement(98, "button");
					__builder.AddAttribute(99, "class", "btn btn--danger btn--sm");
					__builder.AddAttribute(100, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ResetPassword(u)));
					__builder.AddAttribute(101, "disabled", resettingId != null);
					__builder.AddContent(102, (resettingId == u.Id) ? "Resetting…" : "Confirm reset");
					__builder.CloseElement();
					__builder.AddMarkupContent(103, "\n                  ");
					__builder.OpenElement(104, "button");
					__builder.AddAttribute(105, "class", "btn btn--sm");
					__builder.AddAttribute(106, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						confirmingId = null;
					}));
					__builder.AddContent(107, "Cancel");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(108, "button");
					__builder.AddAttribute(109, "class", "btn btn--sm");
					__builder.AddAttribute(110, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						confirmingId = u.Id;
					}));
					__builder.AddContent(111, "Reset password");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			privateHeroes = (await Http.GetFromJsonAsync<List<string>>("api/admin/private-heroes")) ?? new List<string>();
		}
		catch
		{
		}
		await LoadUsers();
	}

	private async Task SetHeroAccess(AdminUserDto user, string hero, bool granted)
	{
		accessBusyId = user.Id;
		listError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/admin/users/" + user.Id + "/private-heroes", new
			{
				Hero = hero,
				Granted = granted
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				user.PrivateHeroes = (await httpResponseMessage.Content.ReadFromJsonAsync<List<string>>()) ?? new List<string>();
			}
			else
			{
				listError = "Couldn't update " + hero + " access: " + await httpResponseMessage.Content.ReadAsStringAsync();
			}
		}
		catch (Exception ex)
		{
			listError = "Error: " + ex.Message;
		}
		finally
		{
			accessBusyId = null;
		}
	}

	private async Task OnSearchKeyDown(KeyboardEventArgs e)
	{
		if (e.Key == "Enter")
		{
			await LoadUsers();
		}
	}

	private async Task LoadUsers()
	{
		loading = true;
		listError = null;
		confirmingId = null;
		try
		{
			string requestUri = (string.IsNullOrWhiteSpace(searchTerm) ? "api/admin/users" : ("api/admin/users?q=" + Uri.EscapeDataString(searchTerm.Trim())));
			users = (await Http.GetFromJsonAsync<List<AdminUserDto>>(requestUri)) ?? new List<AdminUserDto>();
		}
		catch (Exception ex)
		{
			listError = "Failed to load users: " + ex.Message;
		}
		finally
		{
			loading = false;
		}
	}

	private async Task ResetPassword(AdminUserDto user)
	{
		resettingId = user.Id;
		listError = null;
		try
		{
			AdminResetPasswordResponse adminResetPasswordResponse = await (await Http.PostAsJsonAsync("api/admin/users/" + user.Id + "/reset-password", new AdminResetPasswordRequest())).Content.ReadFromJsonAsync<AdminResetPasswordResponse>();
			if (adminResetPasswordResponse != null && adminResetPasswordResponse.Success)
			{
				resetResults[user.Id] = adminResetPasswordResponse.TemporaryPassword;
				user.HasPassword = true;
				confirmingId = null;
			}
			else
			{
				listError = adminResetPasswordResponse?.Message ?? "Reset failed.";
			}
		}
		catch (Exception ex)
		{
			listError = "Error: " + ex.Message;
		}
		finally
		{
			resettingId = null;
		}
	}

	private async Task CopyAsync(string text)
	{
		try
		{
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", text);
		}
		catch
		{
		}
	}
}
