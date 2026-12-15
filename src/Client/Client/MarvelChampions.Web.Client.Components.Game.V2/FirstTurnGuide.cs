using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class FirstTurnGuide : ComponentBase, IAsyncDisposable
{
	private sealed record GuideStep(string Title, string Body, string Spot);

	private const string Key = "mc.firstTurnGuide";

	private bool _decided;

	private bool _eligible;

	private bool _closed;

	private string _device = "desktop";

	private string? _boardSignature;

	private bool _acted;

	private readonly HashSet<string> _logged = new HashSet<string>();

	private string? _spot;

	[Parameter]
	[EditorRequired]
	public GameStateSnapshot GameState { get; set; }

	[Parameter]
	public string? MyPlayerId { get; set; }

	[Parameter]
	public string GameId { get; set; } = "";

	private PlayerStateDto? Me
	{
		get
		{
			if (MyPlayerId == null || !GameState.Players.TryGetValue(MyPlayerId, out PlayerStateDto value))
			{
				return GameState.Players.Values.FirstOrDefault();
			}
			return value;
		}
	}

	private bool Mulligan
	{
		get
		{
			if (!(GameState.PendingDecision?.DecisionType == "Mulligan"))
			{
				return GameState.CurrentPhase.Contains("Mulligan");
			}
			return true;
		}
	}

	private bool VillainPhase => GameState.CurrentPhase.Contains("Villain");

	private bool TurnOne
	{
		get
		{
			if (GameState.TurnNumber <= 1 && !VillainPhase)
			{
				return !GameState.GameOver;
			}
			return false;
		}
	}

	private bool PlayerPhase
	{
		get
		{
			if (TurnOne && !Mulligan)
			{
				return GameState.CurrentPhase.Contains("Player");
			}
			return false;
		}
	}

	private GuideStep? Step
	{
		get
		{
			PlayerStateDto me = Me;
			if (me == null)
			{
				return null;
			}
			string text = GameState.Villain?.Name ?? "the villain";
			if (TurnOne && GameState.CurrentPhase.Contains("Discard"))
			{
				return new GuideStep("Draw back up", "Click the cards you don't want, then press the prompt's button to <b>draw back up</b>. You must discard down to your hand size, and you may discard more to draw new cards.", ".hand");
			}
			if (!PlayerPhase)
			{
				return null;
			}
			if (!_acted)
			{
				string text2 = (me.IsHeroForm ? ("Use <b>Attack</b> on " + text + " or <b>Thwart</b> on the main scheme, under your identity card. ") : $"You start as <b>{me.HeroName}</b>. Click <b>Hero</b> under your identity card to change form, then <b>Attack</b> {text} or <b>Thwart</b> the main scheme. ");
				text2 += "To play a card from your hand, click it and pay its cost by spending other cards.";
				return new GuideStep("Your turn", text2, ".powers || .hand");
			}
			return new GuideStep("End your turn", "When you are done, press <b>End turn</b>. You discard any cards you don't want and draw back up to your hand size. Then " + text + " takes a turn.", ".rail__foot || .board__bar");
		}
	}

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (_eligible && !_closed)
		{
			GuideStep step = Step;
			if ((object)step != null)
			{
				__builder.OpenElement(0, "aside");
				__builder.AddAttribute(1, "class", "coach");
				__builder.AddAttribute(2, "role", "status");
				__builder.AddAttribute(3, "aria-live", "polite");
				__builder.AddAttribute(4, "aria-label", "First game");
				__builder.OpenElement(5, "div");
				__builder.AddAttribute(6, "class", "coach__head");
				__builder.AddMarkupContent(7, "<span class=\"coach__kicker t-label\">First game</span>\n            ");
				__builder.OpenElement(8, "button");
				__builder.AddAttribute(9, "type", "button");
				__builder.AddAttribute(10, "class", "coach__x");
				__builder.AddAttribute(11, "title", "Hide");
				__builder.AddAttribute(12, "aria-label", "Hide");
				__builder.AddAttribute(13, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
				__builder.AddMarkupContent(14, "×");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(15, "\n        ");
				__builder.OpenElement(16, "h3");
				__builder.AddAttribute(17, "class", "coach__title");
				__builder.AddContent(18, step.Title);
				__builder.CloseElement();
				__builder.AddMarkupContent(19, "\n        ");
				__builder.OpenElement(20, "div");
				__builder.AddAttribute(21, "class", "coach__body");
				__builder.AddContent(22, (MarkupString)step.Body);
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
	}

	protected override async Task OnParametersSetAsync()
	{
		if (_decided)
		{
			await Track();
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			_decided = true;
			_eligible = await IsFirstGame();
			if (_eligible)
			{
				try
				{
					int num = await JSRuntimeExtensions.InvokeAsync<int>(JS, "mcCoach.width", Array.Empty<object>());
					ref string device = ref _device;
					string text;
					if (num < 640)
					{
						text = "phone";
					}
					else
					{
						text = ((num < 1024) ? "tablet" : "desktop");
					}
					device = text;
				}
				catch
				{
				}
				await Track();
				StateHasChanged();
			}
			return;
		}
		string text2 = ((!_eligible || _closed) ? null : Step?.Spot);
		if (text2 == _spot)
		{
			return;
		}
		_spot = text2;
		try
		{
			await JS.InvokeVoidAsync("mcCoach.spot", text2);
		}
		catch
		{
		}
	}

	private async Task<bool> IsFirstGame()
	{
		if (GameState.TutorialId != null || GameState.TurnNumber > 1)
		{
			return false;
		}
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc.firstTurnGuide" });
			if (text != null && text.Length > 0)
			{
				return false;
			}
		}
		catch
		{
			return false;
		}
		try
		{
			ClaimsPrincipal user = (await AuthState.GetAuthenticationStateAsync()).User;
			if (user != null && user.Identity?.IsAuthenticated == true)
			{
				using JsonDocument doc = JsonDocument.Parse(await Http.GetStringAsync("api/games/stats?scope=mine"));
				if (doc.RootElement.TryGetProperty("totalGames", out var value) && value.GetInt32() > 0)
				{
					await Remember();
					return false;
				}
			}
		}
		catch
		{
		}
		return true;
	}

	private async Task Track()
	{
		if (!_eligible)
		{
			return;
		}
		PlayerStateDto me = Me;
		if (me == null)
		{
			return;
		}
		if (Mulligan)
		{
			await Log("mulligan");
		}
		if (PlayerPhase)
		{
			string text = Signature(me);
			if (_boardSignature == null)
			{
				_boardSignature = text;
				await Log("board");
			}
			else if (!_acted && text != _boardSignature)
			{
				_acted = true;
				await Log("acted");
			}
		}
		if (_boardSignature == null || (!VillainPhase && GameState.TurnNumber <= 1 && !GameState.GameOver))
		{
			return;
		}
		await Log("turn-ended");
		await Remember();
		_eligible = false;
		try
		{
			await JS.InvokeVoidAsync("mcCoach.spot", new object[1]);
		}
		catch
		{
		}
	}

	private string Signature(PlayerStateDto me)
	{
		_003C_003Ey__InlineArray6<object> buffer = default;
		buffer[0] = me.Hand?.Count ?? 0;
		buffer[1] = me.IsHeroForm;
		buffer[2] = me.Ready;
		buffer[3] = me.Allies.Count + me.Supports.Count + me.Upgrades.Count;
		buffer[4] = GameState.Villain?.Health ?? 0;
		buffer[5] = GameState.MainSchemes.Sum((SchemeStateDto s) => s.Threat) + GameState.SideSchemes.Sum((SchemeStateDto s) => s.Threat);
		return string.Join("|", (ReadOnlySpan<object?>)buffer);
	}

	private async Task Log(string step)
	{
		if (!_logged.Add(step))
		{
			return;
		}
		try
		{
			await Http.PostAsJsonAsync("api/funnel/event", new FunnelEventRequest
			{
				GameId = GameId,
				Step = step,
				Device = _device
			});
		}
		catch
		{
		}
	}

	private async Task Close()
	{
		_closed = true;
		await Remember();
		try
		{
			await JS.InvokeVoidAsync("mcCoach.spot", new object[1]);
		}
		catch
		{
		}
	}

	private async Task Remember()
	{
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "mc.firstTurnGuide", "done");
		}
		catch
		{
		}
	}

	public async ValueTask DisposeAsync()
	{
		try
		{
			await JS.InvokeVoidAsync("mcCoach.clear");
		}
		catch
		{
		}
	}
}
