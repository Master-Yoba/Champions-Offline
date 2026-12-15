using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[Authorize(Roles = "Admin")]
[Route("/admin/feedback")]
[Route("/admin/feedback/{FeedbackIdParam:guid}")]
public class AdminFeedback : ComponentBase, IAsyncDisposable
{
	private record FeedbackNewEnvelope(Guid FeedbackId, string Category);

	private class AdminItem
	{
		public Guid Id { get; set; }

		public string GameSessionId { get; set; } = "";

		public Guid? ReplayId { get; set; }

		public int? FrameIndex { get; set; }

		public int TurnNumber { get; set; }

		public string Phase { get; set; } = "";

		public string Category { get; set; } = "";

		public string Text { get; set; } = "";

		public string? HeroName { get; set; }

		public string? VillainName { get; set; }

		public string? Difficulty { get; set; }

		public string Status { get; set; } = "";

		public DateTime CreatedAt { get; set; }

		public bool HasContext { get; set; }

		public string? UserId { get; set; }

		public string? ReporterName { get; set; }

		public string? AdminNotes { get; set; }

		public string? ReporterReply { get; set; }

		public bool FromDiscord { get; set; }
	}

	private const int PageSize = 50;

	private List<AdminItem> items = new List<AdminItem>();

	private bool isLoading = true;

	private bool isLoadingMore;

	private string statusFilter = "New";

	private int page = 1;

	private bool hasMore;

	private readonly HashSet<Guid> busyIds = new HashSet<Guid>();

	private HubConnection? hubConnection;

	private Guid? highlightId;

	private Guid? pendingScrollId;

	private Guid? noteOpenId;

	private string noteDraft = "";

	private Guid? replyOpenId;

	private string replyDraft = "";

	private int loadToken;

	private bool labsOpen = true;

	[Parameter]
	public Guid? FeedbackIdParam { get; set; }

	[Inject]
	private LabsService Labs { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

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
			renderTreeBuilder.AddMarkupContent(2, "Feedback · Admin");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc fb-admin-page");
		__builder.OpenElement(8, "header");
		__builder.AddAttribute(9, "class", "cyc__head fb-admin-header");
		__builder.AddMarkupContent(10, "<div><div class=\"page__eyebrow\">Admin</div>\n            <h1 class=\"page__title\">Player feedback</h1></div>\n        ");
		__builder.OpenElement(11, "div");
		__builder.AddAttribute(12, "class", "fb-filters");
		string[] array = new string[6] { "New", "Seen", "Resolved", "Closed", "Withdrawn", "all" };
		foreach (string s in array)
		{
			__builder.OpenElement(13, "button");
			__builder.AddAttribute(14, "type", "button");
			__builder.AddAttribute(15, "class", "cyc__filter " + ((statusFilter == s) ? "is-on" : ""));
			__builder.AddAttribute(16, "disabled", isLoading);
			__builder.AddAttribute(17, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetFilter(s)));
			__builder.AddContent(18, (s == "all") ? "All" : s);
			__builder.CloseElement();
		}
		__builder.OpenElement(19, "button");
		__builder.AddAttribute(20, "type", "button");
		__builder.AddAttribute(21, "class", "cyc__filter");
		__builder.AddAttribute(22, "disabled", isLoading);
		__builder.AddAttribute(23, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => LoadAsync()));
		__builder.AddAttribute(24, "title", "Refresh");
		__builder.AddAttribute(25, "aria-label", "Refresh");
		__builder.AddMarkupContent(26, "↻");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		if (isLoading)
		{
			__builder.AddMarkupContent(27, "<div class=\"fb-empty\">Loading…</div>");
		}
		else if (items.Count == 0)
		{
			__builder.OpenElement(28, "div");
			__builder.AddAttribute(29, "class", "fb-empty");
			__builder.AddContent(30, "No ");
			__builder.AddContent(31, (statusFilter == "all") ? "" : (statusFilter.ToLower() + " "));
			__builder.AddContent(32, "feedback.");
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(33, "div");
			__builder.AddAttribute(34, "class", "fb-list");
			foreach (AdminItem item in items)
			{
				__builder.OpenElement(35, "div");
				__builder.AddAttribute(36, "id", "fb-" + item.Id);
				string text = item.Status.ToLower();
				Guid id = item.Id;
				Guid? guid = highlightId;
				__builder.AddAttribute(37, "class", "fb-item status-" + text + " " + ((id == guid) ? "highlight" : ""));
				__builder.OpenElement(38, "div");
				__builder.AddAttribute(39, "class", "fb-item-top");
				__builder.OpenElement(40, "span");
				__builder.AddAttribute(41, "class", "fb-cat cat-" + item.Category);
				__builder.AddContent(42, item.Category);
				__builder.CloseElement();
				__builder.AddMarkupContent(43, "\n                        ");
				__builder.OpenElement(44, "span");
				__builder.AddAttribute(45, "class", "fb-user");
				__builder.AddAttribute(46, "title", item.UserId ?? "no user id");
				__builder.AddContent(47, item.ReporterName ?? "Anonymous");
				__builder.CloseElement();
				__builder.AddMarkupContent(48, "\n                        ");
				__builder.OpenElement(49, "span");
				__builder.AddAttribute(50, "class", "fb-matchup");
				__builder.AddAttribute(51, "title", "Game session " + item.GameSessionId);
				__builder.AddContent(52, item.HeroName ?? "?");
				__builder.AddContent(53, " vs ");
				__builder.AddContent(54, item.VillainName ?? "?");
				__builder.AddContent(55, string.IsNullOrEmpty(item.Difficulty) ? "" : (" · " + item.Difficulty));
				__builder.CloseElement();
				__builder.AddMarkupContent(56, "\n                        ");
				__builder.OpenElement(57, "span");
				__builder.AddAttribute(58, "class", "fb-when");
				__builder.AddAttribute(59, "title", item.CreatedAt.ToLocalTime().ToString("F"));
				__builder.AddContent(60, item.CreatedAt.ToLocalTime().ToString("MMM d, h:mm tt"));
				__builder.AddMarkupContent(61, " · Turn ");
				__builder.AddContent(62, item.TurnNumber);
				__builder.AddMarkupContent(63, " · ");
				__builder.AddContent(64, item.Phase);
				__builder.CloseElement();
				__builder.AddMarkupContent(65, "\n                        ");
				__builder.OpenElement(66, "span");
				__builder.AddAttribute(67, "class", "fb-status");
				__builder.AddContent(68, item.Status);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(69, "\n                    ");
				__builder.OpenElement(70, "div");
				__builder.AddAttribute(71, "class", "fb-item-text");
				__builder.AddContent(72, item.Text);
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(item.AdminNotes))
				{
					__builder.OpenElement(73, "div");
					__builder.AddAttribute(74, "class", "fb-notes");
					__builder.AddContent(75, item.AdminNotes);
					__builder.CloseElement();
				}
				if (!string.IsNullOrEmpty(item.ReporterReply) && replyOpenId != item.Id)
				{
					__builder.OpenElement(76, "div");
					__builder.AddAttribute(77, "class", "fb-notes fb-notes--reply");
					__builder.AddMarkupContent(78, "<b>Reply to the reporter:</b> ");
					__builder.AddContent(79, item.ReporterReply);
					__builder.CloseElement();
				}
				if (replyOpenId == item.Id)
				{
					__builder.OpenElement(80, "div");
					__builder.AddAttribute(81, "class", "fb-note-editor");
					__builder.OpenElement(82, "textarea");
					__builder.AddAttribute(83, "class", "field__input");
					__builder.AddAttribute(84, "rows", "3");
					__builder.AddAttribute(85, "maxlength", "2000");
					__builder.AddAttribute(86, "aria-label", "Reply to the reporter");
					__builder.AddAttribute(87, "placeholder", "The reporter reads this. Blank takes the reply back.");
					__builder.AddAttribute(88, "value", BindConverter.FormatValue(replyDraft));
					__builder.AddAttribute(89, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
					{
						replyDraft = __value;
					}, replyDraft));
					__builder.SetUpdatesAttributeName("value");
					__builder.CloseElement();
					__builder.AddMarkupContent(90, "\n                            ");
					__builder.OpenElement(91, "div");
					__builder.AddAttribute(92, "class", "fb-note-editor-actions");
					__builder.OpenElement(93, "button");
					__builder.AddAttribute(94, "class", "fb-action");
					__builder.AddAttribute(95, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						replyOpenId = null;
					}));
					__builder.AddContent(96, "Cancel");
					__builder.CloseElement();
					__builder.AddMarkupContent(97, "\n                                ");
					__builder.OpenElement(98, "button");
					__builder.AddAttribute(99, "class", "fb-action resolve");
					__builder.AddAttribute(100, "disabled", busyIds.Contains(item.Id));
					__builder.AddAttribute(101, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SaveReply(item)));
					__builder.AddContent(102, "Save reply");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (noteOpenId == item.Id)
				{
					__builder.OpenElement(103, "div");
					__builder.AddAttribute(104, "class", "fb-note-editor");
					__builder.OpenElement(105, "textarea");
					__builder.AddAttribute(106, "class", "field__input");
					__builder.AddAttribute(107, "rows", "3");
					__builder.AddAttribute(108, "aria-label", "Triage note");
					__builder.AddAttribute(109, "placeholder", "Triage note (what was tried, what's ambiguous, hypothesis…)");
					__builder.AddAttribute(110, "value", BindConverter.FormatValue(noteDraft));
					__builder.AddAttribute(111, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
					{
						noteDraft = __value;
					}, noteDraft));
					__builder.SetUpdatesAttributeName("value");
					__builder.CloseElement();
					__builder.AddMarkupContent(112, "\n                            ");
					__builder.OpenElement(113, "div");
					__builder.AddAttribute(114, "class", "fb-note-editor-actions");
					__builder.OpenElement(115, "button");
					__builder.AddAttribute(116, "class", "fb-action");
					__builder.AddAttribute(117, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelNote));
					__builder.AddContent(118, "Cancel");
					__builder.CloseElement();
					__builder.AddMarkupContent(119, "\n                                ");
					__builder.OpenElement(120, "button");
					__builder.AddAttribute(121, "class", "fb-action resolve");
					__builder.AddAttribute(122, "disabled", busyIds.Contains(item.Id));
					__builder.AddAttribute(123, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SaveNote(item)));
					__builder.AddContent(124, "Save note");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(125, "div");
				__builder.AddAttribute(126, "class", "fb-item-actions");
				if (item.ReplayId.HasValue)
				{
					__builder.OpenElement(127, "a");
					__builder.AddAttribute(128, "class", "fb-action primary");
					__builder.AddAttribute(129, "href", GetReplayUrl(item));
					__builder.AddMarkupContent(130, "\n                                Watch this moment\n                            ");
					__builder.CloseElement();
				}
				else
				{
					__builder.AddMarkupContent(131, "<span class=\"fb-action disabled\" title=\"No replay uploaded for this game session\">No replay</span>");
				}
				if (item.HasContext)
				{
					__builder.OpenElement(132, "a");
					__builder.AddAttribute(133, "class", "fb-action");
					__builder.AddAttribute(134, "href", "/api/feedback/admin/" + item.Id.ToString() + "/context");
					__builder.AddAttribute(135, "target", "_blank");
					__builder.AddAttribute(136, "title", "Raw game-state snapshot at the moment of filing");
					__builder.AddContent(137, "State JSON");
					__builder.CloseElement();
				}
				if (noteOpenId != item.Id)
				{
					__builder.OpenElement(138, "button");
					__builder.AddAttribute(139, "class", "fb-action");
					__builder.AddAttribute(140, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						OpenNote(item);
					}));
					__builder.AddContent(141, "Add note");
					__builder.CloseElement();
				}
				if (replyOpenId != item.Id && !item.FromDiscord)
				{
					__builder.OpenElement(142, "button");
					__builder.AddAttribute(143, "class", "fb-action");
					__builder.AddAttribute(144, "title", "Shown to the reporter on My reports");
					__builder.AddAttribute(145, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						replyOpenId = item.Id;
						replyDraft = item.ReporterReply ?? string.Empty;
					}));
					__builder.AddContent(146, string.IsNullOrEmpty(item.ReporterReply) ? "Reply" : "Edit reply");
					__builder.CloseElement();
				}
				if (item.Status != "New")
				{
					__builder.OpenElement(147, "button");
					__builder.AddAttribute(148, "class", "fb-action");
					__builder.AddAttribute(149, "disabled", busyIds.Contains(item.Id));
					__builder.AddAttribute(150, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetStatus(item, "New")));
					__builder.AddContent(151, "Reopen");
					__builder.CloseElement();
				}
				if (item.Status != "Seen")
				{
					__builder.OpenElement(152, "button");
					__builder.AddAttribute(153, "class", "fb-action");
					__builder.AddAttribute(154, "disabled", busyIds.Contains(item.Id));
					__builder.AddAttribute(155, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetStatus(item, "Seen")));
					__builder.AddContent(156, "Mark Seen");
					__builder.CloseElement();
				}
				if (item.Status != "Resolved")
				{
					__builder.OpenElement(157, "button");
					__builder.AddAttribute(158, "class", "fb-action resolve");
					__builder.AddAttribute(159, "disabled", busyIds.Contains(item.Id));
					__builder.AddAttribute(160, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetStatus(item, "Resolved")));
					__builder.AddContent(161, "Resolve");
					__builder.CloseElement();
				}
				if (item.Status != "Closed")
				{
					__builder.OpenElement(162, "button");
					__builder.AddAttribute(163, "class", "fb-action");
					__builder.AddAttribute(164, "disabled", busyIds.Contains(item.Id));
					__builder.AddAttribute(165, "title", "Working as intended / won't fix — the reporter is NOT told it was fixed");
					__builder.AddAttribute(166, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetStatus(item, "Closed")));
					__builder.AddContent(167, "Close");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (hasMore)
			{
				__builder.OpenElement(168, "div");
				__builder.AddAttribute(169, "class", "fb-more");
				__builder.OpenElement(170, "button");
				__builder.AddAttribute(171, "class", "fb-action");
				__builder.AddAttribute(172, "disabled", isLoadingMore);
				__builder.AddAttribute(173, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LoadMoreAsync));
				__builder.AddContent(174, isLoadingMore ? "Loading…" : $"Load older ({items.Count} shown)");
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private async Task ToggleLabs(ChangeEventArgs e)
	{
		AdminFeedback adminFeedback = this;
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
		adminFeedback.labsOpen = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		try
		{
			if (!(await Http.PostAsJsonAsync("api/labs", new LabsService.LabsStateDto
			{
				Campaigns = labsOpen
			})).IsSuccessStatusCode)
			{
				ToastService.ShowError("Could not change the Labs switch.");
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError(ex.Message);
		}
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			labsOpen = (await Http.GetFromJsonAsync<LabsService.LabsStateDto>("api/labs"))?.Campaigns ?? true;
		}
		catch
		{
		}
		if (!FeedbackIdParam.HasValue)
		{
			await LoadAsync();
		}
		else
		{
			statusFilter = "all";
			await LoadAsync();
			await LocateDeepLinkTargetAsync(FeedbackIdParam.Value);
		}
		await StartHubAsync();
	}

	private async Task LocateDeepLinkTargetAsync(Guid id)
	{
		while (items.All((AdminItem i) => i.Id != id) && hasMore && page < 20)
		{
			await LoadMoreAsync();
		}
		if (items.Any((AdminItem i) => i.Id == id))
		{
			highlightId = id;
			pendingScrollId = id;
		}
		else
		{
			ToastService.ShowError("That feedback report wasn't found — it may have been deleted.");
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (pendingScrollId.HasValue)
		{
			Guid value = pendingScrollId.Value;
			pendingScrollId = null;
			try
			{
				await JS.InvokeVoidAsync("scrollToElement", $"fb-{value}");
			}
			catch
			{
			}
		}
	}

	private async Task StartHubAsync()
	{
		_ = 1;
		try
		{
			hubConnection = new HubConnectionBuilder().WithUrl(Navigation.ToAbsoluteUri("/adminhub")).WithAutomaticReconnect().Build();
			hubConnection.On("FeedbackNew", (Action<FeedbackNewEnvelope>)OnFeedbackNew);
			await hubConnection.StartAsync();
			await hubConnection.InvokeAsync("JoinFeedbackWorkers");
		}
		catch
		{
		}
	}

	private void OnFeedbackNew(FeedbackNewEnvelope envelope)
	{
		InvokeAsync(async () =>
		{
			ToastService.ShowInfo("New " + envelope.Category + " feedback filed");
			if ((statusFilter == "New" || statusFilter == "all") && !noteOpenId.HasValue && !replyOpenId.HasValue)
			{
				await LoadAsync();
			}
			StateHasChanged();
		});
	}

	public async ValueTask DisposeAsync()
	{
		if (hubConnection != null)
		{
			await hubConnection.DisposeAsync();
		}
	}

	private static string GetReplayUrl(AdminItem item)
	{
		return $"/replay/{item.ReplayId}" + (item.FrameIndex.HasValue ? $"?frame={item.FrameIndex}" : "");
	}

	private async Task SetFilter(string s)
	{
		if (!(statusFilter == s))
		{
			statusFilter = s;
			await LoadAsync();
		}
	}

	private Task LoadAsync()
	{
		return FetchAsync(1, append: false);
	}

	private Task LoadMoreAsync()
	{
		return FetchAsync(page + 1, append: true);
	}

	private async Task FetchAsync(int targetPage, bool append)
	{
		int token = ++loadToken;
		string filterAtRequest = statusFilter;
		if (append)
		{
			isLoadingMore = true;
		}
		else
		{
			isLoading = true;
		}
		StateHasChanged();
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, $"api/feedback/admin?status={statusFilter}&page={targetPage}&pageSize={50}");
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage);
			if (token != loadToken || filterAtRequest != statusFilter)
			{
				return;
			}
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				List<AdminItem> list = (await httpResponseMessage.Content.ReadFromJsonAsync<List<AdminItem>>()) ?? new List<AdminItem>();
				if (append)
				{
					items.AddRange(list);
				}
				else
				{
					items = list;
				}
				page = targetPage;
				hasMore = list.Count == 50;
			}
			else
			{
				ToastService.ShowError($"Failed to load feedback ({(int)httpResponseMessage.StatusCode})");
			}
		}
		catch (Exception ex)
		{
			if (token == loadToken)
			{
				ToastService.ShowError("Failed to load feedback: " + ex.Message);
			}
		}
		finally
		{
			if (token == loadToken)
			{
				isLoading = false;
				isLoadingMore = false;
			}
		}
	}

	private void OpenNote(AdminItem item)
	{
		noteOpenId = item.Id;
		noteDraft = "";
	}

	private void CancelNote()
	{
		noteOpenId = null;
		noteDraft = "";
	}

	private async Task SaveNote(AdminItem item)
	{
		string note = noteDraft?.Trim();
		if (string.IsNullOrEmpty(note) || !busyIds.Add(item.Id))
		{
			return;
		}
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, $"api/feedback/admin/{item.Id}/note")
			{
				Content = JsonContent.Create(new
				{
					Note = note
				})
			};
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				string text = $"[{DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC] {note}";
				item.AdminNotes = (string.IsNullOrEmpty(item.AdminNotes) ? text : (item.AdminNotes + "\n\n" + text));
				CancelNote();
			}
			else if (httpResponseMessage.StatusCode == HttpStatusCode.Unauthorized || httpResponseMessage.StatusCode == HttpStatusCode.Forbidden)
			{
				ToastService.ShowError("Your admin session expired — sign in again to triage.");
			}
			else
			{
				ToastService.ShowError($"Failed to save note ({(int)httpResponseMessage.StatusCode})");
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Failed to save note: " + ex.Message);
		}
		finally
		{
			busyIds.Remove(item.Id);
		}
	}

	private async Task SaveReply(AdminItem item)
	{
		if (!busyIds.Add(item.Id))
		{
			return;
		}
		try
		{
			string reply = replyDraft?.Trim();
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, $"api/feedback/admin/{item.Id}/reply")
			{
				Content = JsonContent.Create(new
				{
					Reply = reply
				})
			};
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				item.ReporterReply = (string.IsNullOrEmpty(reply) ? null : reply);
				replyOpenId = null;
				return;
			}
			ToastService.ShowError($"Failed to save the reply ({(int)httpResponseMessage.StatusCode})");
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Failed to save the reply: " + ex.Message);
		}
		finally
		{
			busyIds.Remove(item.Id);
		}
	}

	private async Task SetStatus(AdminItem item, string status)
	{
		if (!busyIds.Add(item.Id))
		{
			return;
		}
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, $"api/feedback/admin/{item.Id}/status")
			{
				Content = JsonContent.Create(new
				{
					Status = status
				})
			};
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				item.Status = status;
				if (statusFilter != "all" && item.Status != statusFilter)
				{
					items.Remove(item);
				}
			}
			else if (httpResponseMessage.StatusCode == HttpStatusCode.Unauthorized || httpResponseMessage.StatusCode == HttpStatusCode.Forbidden)
			{
				ToastService.ShowError("Your admin session expired — sign in again to triage.");
			}
			else if (httpResponseMessage.StatusCode == HttpStatusCode.NotFound)
			{
				ToastService.ShowError("That report no longer exists — refreshing.");
				items.Remove(item);
			}
			else
			{
				ToastService.ShowError($"Failed to set status to {status} ({(int)httpResponseMessage.StatusCode})");
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Failed to update: " + ex.Message);
		}
		finally
		{
			busyIds.Remove(item.Id);
		}
	}
}
