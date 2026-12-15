using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class ReleaseModal : ComponentBase, IDisposable
{
	private const string DismissedKey = "announcement-dismissed-modal";

	private AnnouncementDto? notice;

	private string? dismissedId;

	private bool dismissed;

	private bool isNewVisitor;

	private ElementReference dialog;

	private bool focusPending;

	private Dictionary<string, object> spotlightParams = new Dictionary<string, object>();

	private string? viewing;

	[Parameter]
	public string? Preview { get; set; }

	[Parameter]
	public List<string>? PreviewAlso { get; set; }

	[Parameter]
	public EventCallback OnPreviewClosed { get; set; }

	[Parameter]
	public bool Suppressed { get; set; }

	private bool Showing
	{
		get
		{
			if (Preview == null)
			{
				if (notice != null && !dismissed && !Suppressed)
				{
					if (!(notice.Audience != "new"))
					{
						return isNewVisitor;
					}
					return true;
				}
				return false;
			}
			return true;
		}
	}

	private List<ReleaseSpotlights.Spotlight> Releases
	{
		get
		{
			if (!Showing)
			{
				return new List<ReleaseSpotlights.Spotlight>();
			}
			IEnumerable<string> source = ((Preview != null) ? new string[1] { Preview }.Concat(PreviewAlso ?? new List<string>()) : new string[1] { notice.Feature }.Concat(notice.AlsoFeatures ?? new List<string>()));
			HashSet<string> set = source.Where((string k) => k != null).ToHashSet(StringComparer.OrdinalIgnoreCase);
			return ReleaseSpotlights.All.Where((ReleaseSpotlights.Spotlight s) => set.Contains(s.Key) && (Preview != null || Custom.ShowCustom || !s.IsCustom)).ToList();
		}
	}

	private ReleaseSpotlights.Spotlight? Open
	{
		get
		{
			List<ReleaseSpotlights.Spotlight> releases = Releases;
			if (releases.Count != 1)
			{
				return releases.FirstOrDefault((ReleaseSpotlights.Spotlight r) => r.Key == viewing);
			}
			return releases[0];
		}
	}

	[Inject]
	private CustomContentFilter Custom { get; set; }

	[Inject]
	private GameHubService HubService { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Releases.Count <= 0)
		{
			return;
		}
		ReleaseSpotlights.Spotlight open = Open;
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relmodal");
		__builder.AddAttribute(2, "role", "dialog");
		__builder.AddAttribute(3, "aria-modal", "true");
		__builder.AddAttribute(4, "aria-label", open?.Title ?? "New releases");
		__builder.AddAttribute(5, "onkeydown", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)OnKey));
		__builder.AddAttribute(6, "tabindex", "-1");
		__builder.AddElementReferenceCapture(7, (ElementReference __value) =>
		{
			dialog = __value;
		});
		__builder.OpenElement(8, "div");
		__builder.AddAttribute(9, "class", "relmodal__scrim");
		__builder.AddAttribute(10, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Dismiss));
		__builder.CloseElement();
		__builder.AddMarkupContent(11, "\n        ");
		__builder.OpenElement(12, "div");
		__builder.AddAttribute(13, "class", "relmodal__panel");
		__builder.OpenElement(14, "button");
		__builder.AddAttribute(15, "type", "button");
		__builder.AddAttribute(16, "class", "relmodal__x");
		__builder.AddAttribute(17, "aria-label", "Close");
		__builder.AddAttribute(18, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Dismiss));
		__builder.OpenComponent<Glyph>(19);
		__builder.AddComponentParameter(20, "Name", "close");
		__builder.AddComponentParameter(21, "Size", RuntimeHelpers.TypeCheck(20));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (open != null)
		{
			if (Releases.Count > 1)
			{
				__builder.OpenElement(22, "button");
				__builder.AddAttribute(23, "type", "button");
				__builder.AddAttribute(24, "class", "relmodal__back");
				__builder.AddAttribute(25, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ShowGrid));
				__builder.AddContent(26, "All new releases");
				__builder.CloseElement();
			}
			__builder.OpenComponent<DynamicComponent>(27);
			__builder.AddComponentParameter(28, "Type", RuntimeHelpers.TypeCheck(open.Component));
			__builder.AddComponentParameter(29, "Parameters", RuntimeHelpers.TypeCheck((IDictionary<string, object>)spotlightParams));
			__builder.SetKey(open.Key);
			__builder.CloseComponent();
		}
		else
		{
			__builder.OpenElement(30, "div");
			__builder.AddAttribute(31, "class", "relmodal__grid-wrap");
			__builder.OpenElement(32, "div");
			__builder.AddAttribute(33, "class", "relmodal__head");
			__builder.AddMarkupContent(34, "<span class=\"relmodal__label\">New on the site</span>\n                        ");
			__builder.OpenElement(35, "h2");
			__builder.AddAttribute(36, "class", "relmodal__heading");
			__builder.AddContent(37, Releases.Count);
			__builder.AddContent(38, " new releases");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(39, "\n                    ");
			__builder.OpenElement(40, "div");
			__builder.AddAttribute(41, "class", "relmodal__grid");
			foreach (ReleaseSpotlights.Spotlight release in Releases)
			{
				ReleaseSpotlights.Spotlight r = release;
				__builder.OpenElement(42, "button");
				__builder.AddAttribute(43, "type", "button");
				__builder.AddAttribute(44, "class", "relmodal__tile relspot--" + r.Theme);
				__builder.AddAttribute(45, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Show(r.Key);
				}));
				__builder.OpenElement(46, "span");
				__builder.AddAttribute(47, "class", "relmodal__tile-frame");
				__builder.OpenElement(48, "img");
				__builder.AddAttribute(49, "class", "relmodal__tile-art");
				__builder.AddAttribute(50, "src", ReleaseSpotlights.ArtUrl(r.ArtCode));
				__builder.AddAttribute(51, "alt");
				__builder.AddAttribute(52, "loading", "lazy");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(53, "\n                                ");
				__builder.OpenElement(54, "span");
				__builder.AddAttribute(55, "class", "relmodal__tile-text");
				__builder.OpenElement(56, "span");
				__builder.AddAttribute(57, "class", "relmodal__tile-eyebrow");
				__builder.AddContent(58, r.Eyebrow);
				__builder.CloseElement();
				__builder.AddMarkupContent(59, "\n                                    ");
				__builder.OpenElement(60, "span");
				__builder.AddAttribute(61, "class", "relmodal__tile-title");
				__builder.AddContent(62, r.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(63, "\n                                    ");
				__builder.OpenElement(64, "span");
				__builder.AddAttribute(65, "class", "relmodal__tile-sum");
				__builder.AddContent(66, r.Summary);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(67, "\n                                ");
				__builder.AddMarkupContent(68, "<span class=\"relmodal__tile-go\" aria-hidden=\"true\">See the cards</span>");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(69, "\n                    ");
			__builder.OpenElement(70, "div");
			__builder.AddAttribute(71, "class", "relmodal__foot");
			__builder.OpenElement(72, "button");
			__builder.AddAttribute(73, "type", "button");
			__builder.AddAttribute(74, "class", "relspot__later");
			__builder.AddAttribute(75, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Dismiss));
			__builder.AddContent(76, "Maybe later");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		spotlightParams = new Dictionary<string, object> { ["OnDone"] = EventCallback.Factory.Create((object)this, (Func<Task>)Dismiss) };
		if (Preview != null)
		{
			return;
		}
		HubService.OnAnnouncement += OnPushed;
		try
		{
			dismissedId = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "announcement-dismissed-modal" });
		}
		catch
		{
		}
		try
		{
			isNewVisitor = await JSRuntimeExtensions.InvokeAsync<bool>(JS, "mcVisit.isNew", Array.Empty<object>());
		}
		catch
		{
		}
		await Custom.LoadAsync();
		try
		{
			Apply(await Http.GetFromJsonAsync<List<AnnouncementDto>>("api/announcement"));
		}
		catch
		{
		}
	}

	protected override void OnParametersSet()
	{
		focusPending = Releases.Count > 0;
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (!focusPending || Releases.Count == 0)
		{
			return;
		}
		focusPending = false;
		try
		{
			await dialog.FocusAsync();
		}
		catch
		{
		}
	}

	private void Apply(List<AnnouncementDto>? all)
	{
		bool flag = Releases.Count > 0;
		notice = all?.FirstOrDefault((AnnouncementDto a) => a.Placement == "modal" && ReleaseSpotlights.Find(a.Feature) != null);
		dismissed = notice != null && notice.Id == dismissedId;
		viewing = null;
		if (!flag && Releases.Count > 0)
		{
			focusPending = true;
		}
	}

	private void Show(string key)
	{
		viewing = key;
		focusPending = true;
	}

	private void ShowGrid()
	{
		viewing = null;
		focusPending = true;
	}

	private async Task Dismiss()
	{
		if (Preview != null)
		{
			await OnPreviewClosed.InvokeAsync();
			return;
		}
		dismissed = true;
		dismissedId = notice?.Id;
		try
		{
			if (dismissedId != null)
			{
				await JS.InvokeVoidAsync("localStorage.setItem", "announcement-dismissed-modal", dismissedId);
			}
		}
		catch
		{
		}
	}

	private async Task OnKey(KeyboardEventArgs e)
	{
		if (e.Key == "Escape")
		{
			await Dismiss();
		}
	}

	private void OnPushed(List<AnnouncementDto>? all)
	{
		InvokeAsync(() =>
		{
			Apply(all);
			StateHasChanged();
		});
	}

	public void Dispose()
	{
		HubService.OnAnnouncement -= OnPushed;
	}
}
