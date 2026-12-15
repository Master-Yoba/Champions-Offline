using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game;

public class GameEndConfirm : ComponentBase
{
	public const string StorageKey = "askBeforeGameEnd";

	private bool _busy;

	private bool _autoKeeping;

	private bool _autoKeepTried;

	[Parameter]
	public GameStateSnapshot? GameState { get; set; }

	[Parameter]
	public string? GameId { get; set; }

	[Parameter]
	public bool IsSpectator { get; set; }

	[Parameter]
	public EventCallback<GameStateSnapshot> OnStateReplaced { get; set; }

	private GameEndPendingDto? Pending
	{
		get
		{
			GameEndPendingDto gameEndPendingDto = GameState?.GameEndPending;
			if (gameEndPendingDto == null || gameEndPendingDto.WaitsForQuestion)
			{
				return null;
			}
			return gameEndPendingDto;
		}
	}

	private bool Answerable
	{
		get
		{
			GameEndPendingDto pending = Pending;
			if (pending != null && pending.CanAnswer)
			{
				return !IsSpectator;
			}
			return false;
		}
	}

	private bool AtATable => (GameState?.Players?.Count).GetValueOrDefault() > 1;

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		GameEndPendingDto p = Pending;
		if (p == null || _autoKeeping)
		{
			return;
		}
		if (Answerable)
		{
			if (Ui.IsV2)
			{
				__builder.OpenElement(0, "div");
				__builder.AddAttribute(1, "class", "prompt-stage");
				__builder.AddAttribute(2, "role", "alertdialog");
				__builder.AddAttribute(3, "aria-modal", "true");
				__builder.AddAttribute(4, "aria-label", "This ends the game");
				__builder.OpenElement(5, "div");
				__builder.AddAttribute(6, "class", "prompt-stage__panel");
				__builder.OpenComponent<CaptionBox>(7);
				__builder.AddComponentParameter(8, "Text", "This ends the game");
				__builder.AddComponentParameter(9, "Hint", RuntimeHelpers.TypeCheck(Detail(p)));
				__builder.AddComponentParameter(10, "Tone", "result");
				__builder.AddAttribute(11, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenComponent<Button>(12);
					renderTreeBuilder.AddComponentParameter(13, "Weight", RuntimeHelpers.TypeCheck(p.Won ? "standard" : "primary"));
					renderTreeBuilder.AddComponentParameter(14, "Disabled", RuntimeHelpers.TypeCheck(_busy));
					renderTreeBuilder.AddComponentParameter(15, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)TakeBack)));
					renderTreeBuilder.AddAttribute(16, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(17, "Take it back");
					}));
					renderTreeBuilder.CloseComponent();
					renderTreeBuilder.AddMarkupContent(18, "\n                            ");
					renderTreeBuilder.OpenComponent<Button>(19);
					renderTreeBuilder.AddComponentParameter(20, "Weight", RuntimeHelpers.TypeCheck(p.Won ? "primary" : "standard"));
					renderTreeBuilder.AddComponentParameter(21, "Disabled", RuntimeHelpers.TypeCheck(_busy));
					renderTreeBuilder.AddComponentParameter(22, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Keep)));
					renderTreeBuilder.AddAttribute(23, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(24, "End the game");
					}));
					renderTreeBuilder.CloseComponent();
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(25, "div");
				__builder.AddAttribute(26, "class", "modal d-block");
				__builder.AddAttribute(27, "tabindex", "-1");
				__builder.AddAttribute(28, "role", "alertdialog");
				__builder.AddAttribute(29, "aria-modal", "true");
				__builder.AddAttribute(30, "aria-label", "This ends the game");
				__builder.AddAttribute(31, "style", "background: rgba(0, 0, 0, 0.6);");
				__builder.OpenElement(32, "div");
				__builder.AddAttribute(33, "class", "modal-dialog modal-dialog-centered");
				__builder.OpenElement(34, "div");
				__builder.AddAttribute(35, "class", "modal-content");
				__builder.AddMarkupContent(36, "<div class=\"modal-header\"><h5 class=\"modal-title\">This ends the game</h5></div>\n                        ");
				__builder.OpenElement(37, "div");
				__builder.AddAttribute(38, "class", "modal-body");
				__builder.OpenElement(39, "p");
				__builder.AddAttribute(40, "class", "mb-0");
				__builder.AddContent(41, Detail(p));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(42, "\n                        ");
				__builder.OpenElement(43, "div");
				__builder.AddAttribute(44, "class", "modal-footer");
				__builder.OpenElement(45, "button");
				__builder.AddAttribute(46, "type", "button");
				__builder.AddAttribute(47, "class", "btn " + (p.Won ? "btn-secondary" : "btn-primary"));
				__builder.AddAttribute(48, "disabled", _busy);
				__builder.AddAttribute(49, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)TakeBack));
				__builder.AddContent(50, "Take it back");
				__builder.CloseElement();
				__builder.AddMarkupContent(51, "\n                            ");
				__builder.OpenElement(52, "button");
				__builder.AddAttribute(53, "type", "button");
				__builder.AddAttribute(54, "class", "btn " + (p.Won ? "btn-primary" : "btn-secondary"));
				__builder.AddAttribute(55, "disabled", _busy);
				__builder.AddAttribute(56, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Keep));
				__builder.AddContent(57, "End the game");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		else if (Ui.IsV2)
		{
			__builder.OpenElement(58, "div");
			__builder.AddAttribute(59, "class", "prompt-stage prompt-stage--waiting");
			__builder.AddAttribute(60, "role", "status");
			__builder.AddAttribute(61, "aria-live", "polite");
			__builder.OpenElement(62, "div");
			__builder.AddAttribute(63, "class", "prompt-stage__panel");
			__builder.OpenComponent<CaptionBox>(64);
			__builder.AddComponentParameter(65, "Source", "This ends the game");
			__builder.AddComponentParameter(66, "Text", RuntimeHelpers.TypeCheck(ResultLine(p)));
			__builder.AddComponentParameter(67, "Hint", RuntimeHelpers.TypeCheck(WaitingLine(p)));
			__builder.AddComponentParameter(68, "Tone", "result");
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(69, "div");
			__builder.AddAttribute(70, "class", "alert alert-info position-fixed top-0 start-50 translate-middle-x mt-3");
			__builder.AddAttribute(71, "role", "status");
			__builder.AddAttribute(72, "aria-live", "polite");
			__builder.AddAttribute(73, "style", "z-index: 1055;");
			__builder.AddMarkupContent(74, "<strong>This ends the game.</strong> ");
			__builder.AddContent(75, ResultLine(p));
			__builder.AddContent(76, " ");
			__builder.AddContent(77, WaitingLine(p));
			__builder.CloseElement();
		}
	}

	private static string ResultLine(GameEndPendingDto p)
	{
		string text = (p.Message ?? "").Trim().TrimEnd(new char[2] { '!', '.' }).Trim();
		string text2 = (p.Won ? "You win" : "You lose");
		if (!string.IsNullOrEmpty(text))
		{
			return text2 + ": " + text + ".";
		}
		return text2 + ".";
	}

	private string Detail(GameEndPendingDto p)
	{
		string text = ResultLine(p);
		if (p.Won && AtATable)
		{
			text += " The game ends now, even if some players haven't had their turn this round.";
		}
		return text;
	}

	private static string WaitingLine(GameEndPendingDto p)
	{
		return "Waiting for " + (string.IsNullOrWhiteSpace(p.PlayerName) ? "the other player" : p.PlayerName) + " to confirm.";
	}

	protected override async Task OnParametersSetAsync()
	{
		if (Pending == null)
		{
			_autoKeepTried = false;
			_autoKeeping = false;
		}
		else if (Answerable && !_autoKeepTried)
		{
			_autoKeepTried = true;
			_autoKeeping = true;
			bool ask = true;
			try
			{
				ask = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "askBeforeGameEnd" }) != "false";
			}
			catch
			{
			}
			if (ask)
			{
				_autoKeeping = false;
				return;
			}
			await Answer(keep: true);
			_autoKeeping = false;
		}
	}

	private Task Keep()
	{
		return Answer(keep: true);
	}

	private Task TakeBack()
	{
		return Answer(keep: false);
	}

	private async Task Answer(bool keep)
	{
		if (_busy || string.IsNullOrEmpty(GameId))
		{
			return;
		}
		_busy = true;
		try
		{
			GameStateSnapshot gameStateSnapshot = await GameApi.AnswerGameEndAsync(GameId, keep);
			if (gameStateSnapshot != null)
			{
				await OnStateReplaced.InvokeAsync(gameStateSnapshot);
			}
		}
		finally
		{
			_busy = false;
		}
	}
}
