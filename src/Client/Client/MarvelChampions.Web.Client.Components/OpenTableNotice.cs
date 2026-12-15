using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components;

public class OpenTableNotice : ComponentBase, IDisposable
{
	public const string OffKey = "mc-table-notices";

	private const string HiddenKey = "mc-table-hidden";

	private const string HidesKey = "mc-table-hides";

	private const string PausedKey = "mc-table-paused-until";

	private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(30L);

	private List<OpenTableDto> _tables = new List<OpenTableDto>();

	private HashSet<string> _hidden = new HashSet<string>();

	private bool _off;

	private DateTime? _pausedUntil;

	private bool _pausedNote;

	private bool _signedIn;

	private bool _expanded;

	private string? _confirming;

	private bool _playsExpert;

	private Timer? _timer;

	[Parameter]
	public string Placement { get; set; } = "page";

	[Parameter]
	public bool Quiet { get; set; } = true;

	private bool Paused
	{
		get
		{
			DateTime? pausedUntil = _pausedUntil;
			if (pausedUntil.HasValue)
			{
				DateTime valueOrDefault = pausedUntil.GetValueOrDefault();
				return valueOrDefault > DateTime.UtcNow;
			}
			return false;
		}
	}

	private bool Shown
	{
		get
		{
			bool flag = !_off && !Paused && _signedIn;
			if (flag)
			{
				string placement = Placement;
				bool flag2 = ((placement == "board") ? Quiet : (placement == "result" || Allowed()));
				flag = flag2;
			}
			return flag;
		}
	}

	private List<OpenTableDto> Visible
	{
		get
		{
			if (Shown)
			{
				return _tables.Where((OpenTableDto t) => !t.IsMine && !_hidden.Contains(t.Id) && DateTime.UtcNow - t.PostedAt < Fresh).OrderByDescending(Fits).ThenByDescending((OpenTableDto t) => t.PostedAt)
					.ToList();
			}
			return new List<OpenTableDto>();
		}
	}

	private OpenTableDto? Current => Visible.FirstOrDefault();

	[Inject]
	private GameHubService Hub { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private NavigationManager Nav { get; set; }

	[Inject]
	private DifficultyPreferenceService DifficultyPrefs { get; set; }

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	public static event Action? SettingChanged;

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		OpenTableDto table = Current;
		if (table != null)
		{
			int free = Math.Max(0, table.MaxPlayers - table.Seated);
			if (Placement == "result")
			{
				__builder.OpenElement(0, "section");
				__builder.AddAttribute(1, "class", "table-offer");
				__builder.AddAttribute(2, "aria-label", "A table is looking for players");
				__builder.AddMarkupContent(3, "<span class=\"page__eyebrow\">Or play with others</span>\n            ");
				__builder.OpenElement(4, "span");
				__builder.AddAttribute(5, "class", "table-offer__title");
				__builder.AddContent(6, table.VillainName);
				__builder.AddContent(7, " · ");
				__builder.AddContent(8, table.Difficulty);
				__builder.CloseElement();
				__builder.AddMarkupContent(9, "\n            ");
				__builder.OpenElement(10, "span");
				__builder.AddAttribute(11, "class", "t-small t-ink-2");
				__builder.AddContent(12, Who(table));
				__builder.CloseElement();
				__builder.AddMarkupContent(13, "\n            ");
				__builder.OpenElement(14, "span");
				__builder.AddAttribute(15, "class", "t-small t-ink-3");
				__builder.AddContent(16, Facts(table, free));
				__builder.CloseElement();
				__builder.AddMarkupContent(17, "\n            ");
				__builder.OpenElement(18, "span");
				__builder.AddAttribute(19, "class", "table-offer__acts");
				__builder.OpenComponent<Button>(20);
				__builder.AddComponentParameter(21, "Weight", "primary");
				__builder.AddComponentParameter(22, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					Join(table);
				})));
				__builder.AddAttribute(23, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(24, "Take a seat");
				}));
				__builder.CloseComponent();
				__builder.AddMarkupContent(25, "\n                ");
				__builder.OpenComponent<Button>(26);
				__builder.AddComponentParameter(27, "Weight", "quiet");
				__builder.AddComponentParameter(28, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Hide(table))));
				__builder.AddAttribute(29, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(30, "Not now");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
				return;
			}
			if (Placement == "board" && !_expanded)
			{
				__builder.OpenElement(31, "span");
				__builder.AddAttribute(32, "class", "table-pill");
				__builder.OpenElement(33, "button");
				__builder.AddAttribute(34, "type", "button");
				__builder.AddAttribute(35, "class", "table-pill__open");
				__builder.AddAttribute(36, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					_expanded = true;
				}));
				__builder.AddAttribute(37, "title", "A table is looking for players");
				__builder.AddMarkupContent(38, "<span class=\"table-notice__live\" aria-hidden=\"true\"></span>\n                Open table &middot; ");
				__builder.AddContent(39, table.VillainName);
				__builder.CloseElement();
				__builder.AddMarkupContent(40, "\n            ");
				__builder.OpenElement(41, "button");
				__builder.AddAttribute(42, "type", "button");
				__builder.AddAttribute(43, "class", "table-pill__x");
				__builder.AddAttribute(44, "aria-label", "Hide this table");
				__builder.AddAttribute(45, "title", "Hide this table");
				__builder.AddAttribute(46, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Hide(table)));
				__builder.AddContent(47, "×");
				__builder.CloseElement();
				__builder.CloseElement();
				return;
			}
			__builder.OpenElement(48, "aside");
			__builder.AddAttribute(49, "class", "table-notice " + ((Placement == "board") ? "table-notice--board" : ""));
			__builder.AddAttribute(50, "aria-label", "A table is looking for players");
			__builder.AddMarkupContent(51, "<span class=\"table-notice__live\" aria-hidden=\"true\"></span>\n            ");
			__builder.OpenElement(52, "div");
			__builder.AddAttribute(53, "class", "table-notice__body");
			__builder.OpenElement(54, "span");
			__builder.AddAttribute(55, "class", "table-notice__title");
			__builder.AddContent(56, table.VillainName);
			__builder.AddContent(57, " · ");
			__builder.AddContent(58, table.Difficulty);
			__builder.CloseElement();
			if (_confirming == table.Id)
			{
				__builder.AddMarkupContent(59, "<span class=\"table-notice__meta\">Your game is saved. Resume it any time from Play.</span>");
			}
			else
			{
				__builder.OpenElement(60, "span");
				__builder.AddAttribute(61, "class", "table-notice__who");
				__builder.AddContent(62, Who(table));
				__builder.CloseElement();
				__builder.AddMarkupContent(63, "\n                    ");
				__builder.OpenElement(64, "span");
				__builder.AddAttribute(65, "class", "table-notice__meta");
				__builder.AddContent(66, Facts(table, free));
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (Placement == "board" && _confirming != table.Id)
			{
				__builder.OpenComponent<Button>(67);
				__builder.AddComponentParameter(68, "Weight", "primary");
				__builder.AddComponentParameter(69, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					_confirming = table.Id;
				})));
				__builder.AddAttribute(70, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(71, "Join");
				}));
				__builder.CloseComponent();
			}
			else
			{
				__builder.OpenComponent<Button>(72);
				__builder.AddComponentParameter(73, "Weight", "primary");
				__builder.AddComponentParameter(74, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					Join(table);
				})));
				__builder.AddAttribute(75, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(76, (Placement == "board") ? "Leave and join" : "Join");
				}));
				__builder.CloseComponent();
			}
			__builder.OpenElement(77, "button");
			__builder.AddAttribute(78, "type", "button");
			__builder.AddAttribute(79, "class", "table-notice__x");
			__builder.AddAttribute(80, "aria-label", "Hide this table");
			__builder.AddAttribute(81, "title", "Hide this table");
			__builder.AddAttribute(82, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Hide(table)));
			__builder.AddContent(83, "×");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else if (_pausedNote)
		{
			__builder.OpenElement(84, "aside");
			__builder.AddAttribute(85, "class", "table-notice table-notice--note " + ((Placement == "board") ? "table-notice--board" : ""));
			__builder.AddAttribute(86, "role", "status");
			__builder.AddMarkupContent(87, "<span class=\"table-notice__meta\">Table notices paused until tomorrow. Turn them back on from Play or Settings.</span>\n        ");
			__builder.OpenElement(88, "button");
			__builder.AddAttribute(89, "type", "button");
			__builder.AddAttribute(90, "class", "table-notice__x");
			__builder.AddAttribute(91, "aria-label", "Close");
			__builder.AddAttribute(92, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				_pausedNote = false;
			}));
			__builder.AddContent(93, "×");
			__builder.CloseElement();
			__builder.CloseElement();
		}
	}

	public static void NotifySettingChanged()
	{
		SettingChanged?.Invoke();
	}

	private bool Fits(OpenTableDto t)
	{
		return t.Difficulty.StartsWith("Expert", StringComparison.OrdinalIgnoreCase) == _playsExpert;
	}

	private static string Who(OpenTableDto t)
	{
		if (t.Heroes.Count <= 0)
		{
			return t.HostDisplayName + "'s table";
		}
		return t.HostDisplayName + "'s table, with " + string.Join(", ", t.Heroes);
	}

	private static string Facts(OpenTableDto t, int free)
	{
		int num = (int)Math.Max(0.0, (DateTime.UtcNow - t.PostedAt).TotalMinutes);
		string value = ((num < 1) ? "posted just now" : $"posted {num} min ago");
		return $"{LfgWants.Label(t.Wants)} · {free} {((free == 1) ? "seat" : "seats")} open · {value}";
	}

	private bool Allowed()
	{
		string text = Nav.ToBaseRelativePath(Nav.Uri).Split('?')[0].TrimEnd('/');
		if (!text.StartsWith("game/", StringComparison.OrdinalIgnoreCase) && !text.StartsWith("replay", StringComparison.OrdinalIgnoreCase) && !text.Equals("play", StringComparison.OrdinalIgnoreCase))
		{
			return !text.StartsWith("admin", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	protected override async Task OnInitializedAsync()
	{
		Nav.LocationChanged += OnNav;
		SettingChanged += OnSetting;
		_signedIn = (await AuthState.GetAuthenticationStateAsync()).User.Identity?.IsAuthenticated ?? false;
		if (!_signedIn)
		{
			return;
		}
		Hub.OnOpenTablesChanged += OnPushed;
		_timer = new Timer((object? _) =>
		{
			InvokeAsync((Func<Task>)LoadAsync);
		}, null, TimeSpan.Zero, TimeSpan.FromSeconds(20L));
		try
		{
			_playsExpert = (await DifficultyPrefs.GetAsync()).Item2 != null;
		}
		catch
		{
		}
	}

	private void OnPushed()
	{
		InvokeAsync(async () =>
		{
			await Task.Delay(1200);
			await LoadAsync();
		});
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			await ReadStorageAsync();
			StateHasChanged();
		}
	}

	private async Task ReadStorageAsync()
	{
		_ = 2;
		try
		{
			_off = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-table-notices" }) == "off";
			string text = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-table-hidden" });
			if (!string.IsNullOrEmpty(text))
			{
				_hidden = text.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
			}
			_pausedUntil = (DateTime.TryParse(await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-table-paused-until" }), null, DateTimeStyles.RoundtripKind, out var result) ? new DateTime?(result) : ((DateTime?)null));
		}
		catch
		{
		}
	}

	private async Task LoadAsync()
	{
		if (!_off && !Paused && _signedIn && (!(Placement == "page") || Allowed()))
		{
			try
			{
				_tables = await GameApi.GetOpenTablesAsync();
			}
			catch
			{
				return;
			}
			StateHasChanged();
		}
	}

	private void Join(OpenTableDto table)
	{
		Nav.NavigateTo("/game/" + table.Id);
	}

	private async Task Hide(OpenTableDto table)
	{
		_hidden.Add(table.Id);
		_expanded = false;
		_confirming = null;
		try
		{
			IEnumerable<string> values = _hidden.Where((string id) => _tables.Any((OpenTableDto t) => t.Id == id));
			await JS.InvokeVoidAsync("localStorage.setItem", "mc-table-hidden", string.Join(",", values));
			DateTime now = DateTime.UtcNow;
			string text = (await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-table-hides" })) ?? "";
			List<DateTime> recent = (from s in text.Split(',', StringSplitOptions.RemoveEmptyEntries)
				select (!long.TryParse(s, out var result)) ? DateTime.MinValue : new DateTime(result, DateTimeKind.Utc) into t
				where now - t < TimeSpan.FromDays(1)
				select t).Append(now).ToList();
			if (recent.Count >= 3)
			{
				_pausedUntil = now.AddDays(1.0);
				_pausedNote = true;
				await JS.InvokeVoidAsync("localStorage.setItem", "mc-table-paused-until", _pausedUntil.Value.ToString("o"));
				recent.Clear();
			}
			await JS.InvokeVoidAsync("localStorage.setItem", "mc-table-hides", string.Join(",", recent.Select((DateTime t) => t.Ticks)));
		}
		catch
		{
		}
	}

	private void OnNav(object? sender, LocationChangedEventArgs e)
	{
		InvokeAsync(async () =>
		{
			await ReadStorageAsync();
			await LoadAsync();
			StateHasChanged();
		});
	}

	private void OnSetting()
	{
		InvokeAsync(async () =>
		{
			await ReadStorageAsync();
			if (!_off && Paused)
			{
				_pausedUntil = null;
				try
				{
					await JS.InvokeVoidAsync("localStorage.removeItem", "mc-table-paused-until");
				}
				catch
				{
				}
			}
			await LoadAsync();
			StateHasChanged();
		});
	}

	public void Dispose()
	{
		Hub.OnOpenTablesChanged -= OnPushed;
		SettingChanged -= OnSetting;
		Nav.LocationChanged -= OnNav;
		_timer?.Dispose();
	}
}
