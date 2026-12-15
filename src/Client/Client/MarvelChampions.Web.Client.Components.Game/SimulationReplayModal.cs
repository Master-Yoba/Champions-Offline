using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class SimulationReplayModal : ComponentBase
{
	private int currentStep;

	private bool isAutoplaying;

	private bool isProcessing;

	private Timer? autoplayTimer;

	private SimulateTurnResponse? previousResult;

	[Parameter]
	public bool IsVisible { get; set; }

	[Parameter]
	public SimulateTurnResponse? Result { get; set; }

	[Parameter]
	public EventCallback OnApply { get; set; }

	[Parameter]
	public EventCallback OnDiscard { get; set; }

	private int TotalSteps
	{
		get
		{
			if (Result != null)
			{
				List<GameStateSnapshot> frames = Result.Frames;
				if (frames == null || frames.Count <= 0)
				{
					return Result.LogLines?.Count ?? 0;
				}
				return Result.Frames.Count;
			}
			return 0;
		}
	}

	private bool HasFrames
	{
		get
		{
			SimulateTurnResponse? result = Result;
			if (result == null)
			{
				return false;
			}
			return result.Frames?.Count > 0;
		}
	}

	private GameStateSnapshot? CurrentFrame
	{
		get
		{
			if (Result?.Frames == null || currentStep >= Result.Frames.Count)
			{
				return null;
			}
			return Result.Frames[currentStep];
		}
	}

	private string? CurrentLogLine
	{
		get
		{
			if (Result?.LogLines == null)
			{
				return null;
			}
			if (currentStep >= 0 && currentStep < Result.LogLines.Count)
			{
				return Result.LogLines[currentStep];
			}
			return null;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (IsVisible && Result != null)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "sim-modal-overlay");
			__builder.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HandleOverlayClick));
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "sim-modal");
			__builder.AddEventStopPropagationAttribute(5, "onclick", value: true);
			__builder.OpenElement(6, "div");
			__builder.AddAttribute(7, "class", "sim-modal-header");
			__builder.AddMarkupContent(8, "<h3>Simulated Turn</h3>");
			if (Result.Summary != null)
			{
				__builder.OpenElement(9, "span");
				__builder.AddAttribute(10, "class", "sim-meta");
				__builder.AddMarkupContent(11, "\n                        Turn ");
				__builder.AddContent(12, Result.Summary.TurnBefore);
				__builder.AddMarkupContent(13, " → ");
				__builder.AddContent(14, Result.Summary.TurnAfter);
				__builder.AddMarkupContent(15, " ·\n                        ");
				__builder.AddContent(16, Result.Summary.IterationsRun);
				__builder.AddMarkupContent(17, " iters · ");
				__builder.AddContent(18, Result.ElapsedMs);
				__builder.AddMarkupContent(19, " ms\n                    ");
				__builder.CloseElement();
			}
			__builder.OpenElement(20, "button");
			__builder.AddAttribute(21, "class", "close-btn");
			__builder.AddAttribute(22, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)HandleDiscard));
			__builder.AddAttribute(23, "title", "Discard simulation");
			__builder.AddMarkupContent(24, "×");
			__builder.CloseElement();
			__builder.CloseElement();
			if (Result.IsBlocked)
			{
				__builder.OpenElement(25, "div");
				__builder.AddAttribute(26, "class", "sim-blocked");
				__builder.OpenElement(27, "p");
				__builder.AddAttribute(28, "class", "error");
				__builder.AddContent(29, Result.BlockedReason ?? "Simulation could not run.");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				if (Result.Summary != null)
				{
					__builder.OpenElement(30, "div");
					__builder.AddAttribute(31, "class", "sim-deltas");
					__builder.AddContent(32, RenderDelta("Hero", Result.Summary.HeroHealthBefore, Result.Summary.HeroHealthAfter, Result.Summary.HeroFormBefore, Result.Summary.HeroFormAfter));
					__builder.AddMarkupContent(33, "\n                        ");
					__builder.AddContent(34, RenderDelta("Villain", Result.Summary.VillainHealthBefore, Result.Summary.VillainHealthAfter, $"Stage {Result.Summary.VillainStageBefore}", $"Stage {Result.Summary.VillainStageAfter}"));
					__builder.AddMarkupContent(35, "\n                        ");
					__builder.AddContent(36, RenderDelta("Main Scheme", Result.Summary.MainSchemeThreatBefore, Result.Summary.MainSchemeThreatAfter, $"Stage {Result.Summary.MainSchemeStageBefore}", $"Stage {Result.Summary.MainSchemeStageAfter}"));
					if (Result.Summary.GameOver)
					{
						__builder.OpenElement(37, "div");
						__builder.AddAttribute(38, "class", "sim-game-over " + ((Result.Summary.Result == "Victory") ? "victory" : "loss"));
						__builder.AddMarkupContent(39, "\n                                Game Over: ");
						__builder.AddContent(40, Result.Summary.Result);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.OpenElement(41, "div");
				__builder.AddAttribute(42, "class", "replay-controls");
				__builder.OpenElement(43, "button");
				__builder.AddAttribute(44, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)JumpToStart));
				__builder.AddAttribute(45, "disabled", currentStep <= 0);
				__builder.AddAttribute(46, "title", "First step");
				__builder.AddMarkupContent(47, "⏮");
				__builder.CloseElement();
				__builder.AddMarkupContent(48, "\n                    ");
				__builder.OpenElement(49, "button");
				__builder.AddAttribute(50, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)StepBack));
				__builder.AddAttribute(51, "disabled", currentStep <= 0);
				__builder.AddAttribute(52, "title", "Back");
				__builder.AddMarkupContent(53, "◀");
				__builder.CloseElement();
				__builder.AddMarkupContent(54, "\n                    ");
				__builder.OpenElement(55, "button");
				__builder.AddAttribute(56, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleAutoplay));
				__builder.AddAttribute(57, "class", "autoplay-btn " + (isAutoplaying ? "active" : ""));
				__builder.AddAttribute(58, "disabled", TotalSteps == 0);
				__builder.AddContent(59, isAutoplaying ? "⏸ Pause" : "▶ Auto");
				__builder.CloseElement();
				__builder.AddMarkupContent(60, "\n                    ");
				__builder.OpenElement(61, "button");
				__builder.AddAttribute(62, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)StepForward));
				__builder.AddAttribute(63, "disabled", currentStep >= TotalSteps - 1);
				__builder.AddAttribute(64, "title", "Next");
				__builder.AddMarkupContent(65, "▶");
				__builder.CloseElement();
				__builder.AddMarkupContent(66, "\n                    ");
				__builder.OpenElement(67, "button");
				__builder.AddAttribute(68, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)JumpToEnd));
				__builder.AddAttribute(69, "disabled", currentStep >= TotalSteps - 1);
				__builder.AddAttribute(70, "title", "Last step");
				__builder.AddMarkupContent(71, "⏭");
				__builder.CloseElement();
				__builder.AddMarkupContent(72, "\n                    ");
				__builder.OpenElement(73, "span");
				__builder.AddAttribute(74, "class", "step-counter");
				__builder.AddContent(75, (TotalSteps == 0) ? "—" : $"{currentStep + 1} / {TotalSteps}");
				__builder.CloseElement();
				__builder.AddMarkupContent(76, "\n                    ");
				__builder.OpenElement(77, "input");
				__builder.AddAttribute(78, "type", "range");
				__builder.AddAttribute(79, "class", "step-scrubber");
				__builder.AddAttribute(80, "min", "0");
				__builder.AddAttribute(81, "max", Math.Max(0, TotalSteps - 1));
				__builder.AddAttribute(82, "value", currentStep);
				__builder.AddAttribute(83, "oninput", EventCallback.Factory.Create((object)this, (Action<ChangeEventArgs>)HandleScrub));
				__builder.AddAttribute(84, "disabled", TotalSteps == 0);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(85, "div");
				__builder.AddAttribute(86, "class", "replay-body");
				__builder.OpenElement(87, "div");
				__builder.AddAttribute(88, "class", "board-frame");
				if (HasFrames && CurrentFrame != null)
				{
					__builder.OpenComponent<GameBoard>(89);
					__builder.AddComponentParameter(90, "GameState", RuntimeHelpers.TypeCheck(CurrentFrame));
					__builder.AddComponentParameter(91, "MyPlayerId", RuntimeHelpers.TypeCheck(GetCurrentPlayerId(CurrentFrame)));
					__builder.AddComponentParameter(92, "IsReplayMode", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(93, "GameId", "");
					__builder.AddComponentParameter(94, "IsSpectator", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(95, "OnAction", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<PlayerAction>)NoOpAction)));
					__builder.AddComponentParameter(96, "OnDecision", "NoOpDecision");
					__builder.AddComponentParameter(97, "OnDefenderSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)NoOpString)));
					__builder.AddComponentParameter(98, "OnInterruptSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<InterruptDecision>)NoOpInterrupt)));
					__builder.AddComponentParameter(99, "OnCardChoiceSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<string>)NoOpString)));
					__builder.AddComponentParameter(100, "OnVillainPhaseContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)NoOp)));
					__builder.AddComponentParameter(101, "OnMulligan", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action<List<string>>)NoOpMulligan)));
					__builder.AddComponentParameter(102, "OnAcknowledgmentContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)NoOp)));
					__builder.AddComponentParameter(103, "OnRequestAISuggestions", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)NoOp)));
					__builder.AddComponentParameter(104, "OnUndo", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)NoOp)));
					__builder.AddComponentParameter(105, "OnResetGame", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)NoOp)));
					__builder.CloseComponent();
				}
				else
				{
					__builder.AddMarkupContent(106, "<div class=\"board-fallback\"><p>No state frames captured for this simulation.</p>\n                                <p class=\"muted\">Server may be running an older build. Apply still works — it uses the final state.</p></div>");
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(107, "\n                    ");
				__builder.OpenElement(108, "div");
				__builder.AddAttribute(109, "class", "log-caption");
				if (CurrentLogLine != null)
				{
					__builder.OpenElement(110, "span");
					__builder.AddAttribute(111, "class", "caption-label");
					__builder.AddContent(112, "Step ");
					__builder.AddContent(113, currentStep + 1);
					__builder.AddContent(114, ":");
					__builder.CloseElement();
					__builder.AddMarkupContent(115, "\n                            ");
					__builder.OpenElement(116, "span");
					__builder.AddAttribute(117, "class", "caption-text");
					__builder.AddContent(118, CurrentLogLine);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(119, "div");
			__builder.AddAttribute(120, "class", "sim-modal-footer");
			if (Result.IsBlocked)
			{
				__builder.OpenElement(121, "button");
				__builder.AddAttribute(122, "class", "footer-btn primary");
				__builder.AddAttribute(123, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)HandleDiscard));
				__builder.AddContent(124, "Close");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(125, "button");
				__builder.AddAttribute(126, "class", "footer-btn");
				__builder.AddAttribute(127, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)HandleDiscard));
				__builder.AddAttribute(128, "disabled", isProcessing);
				__builder.AddContent(129, "Discard");
				__builder.CloseElement();
				__builder.AddMarkupContent(130, "\n                    ");
				__builder.OpenElement(131, "button");
				__builder.AddAttribute(132, "class", "footer-btn primary");
				__builder.AddAttribute(133, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)HandleApply));
				__builder.AddAttribute(134, "disabled", isProcessing);
				__builder.AddContent(135, isProcessing ? "Applying…" : "Apply Turn");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(136, "<style>\n    .sim-modal-overlay {\n        position: fixed; inset: 0; background: rgba(0,0,0,0.85);\n        display: flex; align-items: center; justify-content: center;\n        z-index: 9000;\n    }\n    .sim-modal {\n        background: #0e1218; color: #e8eaed; border: 1px solid var(--border-subtle);\n        border-radius: 10px; width: 96vw; height: 94vh;\n        display: flex; flex-direction: column;\n        box-shadow: 0 10px 40px rgba(0,0,0,0.6);\n        overflow: hidden;\n    }\n    .sim-modal-header {\n        display: flex; align-items: center; padding: 0.7rem 1.1rem;\n        border-bottom: 1px solid var(--border-subtle); gap: 0.8rem; flex: 0 0 auto;\n    }\n    .sim-modal-header h3 { margin: 0; font-size: 1.05rem; }\n    .sim-modal-header .sim-meta { flex: 1; font-size: 0.8rem; color: var(--text-secondary); }\n    .sim-modal-header .close-btn {\n        background: transparent; border: none; color: var(--text-secondary);\n        font-size: 1.5rem; line-height: 1; cursor: pointer; padding: 0 0.4rem;\n    }\n    .sim-modal-header .close-btn:hover { color: #fff; }\n    .sim-blocked { padding: 1.5rem; }\n    .sim-blocked .error { color: #ff7676; margin: 0; }\n    .sim-deltas {\n        display: flex; flex-wrap: wrap; gap: 0.5rem;\n        padding: 0.55rem 1.1rem; border-bottom: 1px solid var(--border-subtle);\n        flex: 0 0 auto;\n    }\n    .delta-pill {\n        background: var(--surface-raised); border: 1px solid var(--border-subtle); border-radius: 6px;\n        padding: 0.35rem 0.6rem; display: flex; flex-direction: column;\n        font-size: 0.78rem; min-width: 110px;\n    }\n    .delta-pill .label { font-size: 0.66rem; color: var(--text-secondary); text-transform: uppercase; letter-spacing: 0.04em; }\n    .delta-pill .value { display: flex; align-items: center; gap: 0.3rem; }\n    .delta-pill .arrow { color: #6a7280; }\n    .delta-pill .delta-up { color: var(--color-danger); }\n    .delta-pill .delta-down { color: #4ade80; }\n    .delta-pill .form-line { font-size: 0.7rem; color: var(--text-secondary); margin-top: 0.1rem; }\n    .sim-game-over {\n        padding: 0.35rem 0.7rem; border-radius: 6px; font-size: 0.85rem;\n        align-self: center;\n    }\n    .sim-game-over.victory { background: #1f3a26; color: #86efac; }\n    .sim-game-over.loss { background: #3a1f1f; color: #ff8a8a; }\n    .replay-controls {\n        display: flex; align-items: center; gap: 0.4rem;\n        padding: 0.55rem 1.1rem; border-bottom: 1px solid var(--border-subtle);\n        background: var(--surface-raised); flex: 0 0 auto;\n    }\n    .replay-controls button {\n        background: var(--border-subtle); color: #e8eaed; border: 1px solid #3a414c;\n        padding: 0.32rem 0.65rem; border-radius: 5px; cursor: pointer;\n        font-size: 0.85rem; min-width: 36px;\n    }\n    .replay-controls button:hover:not(:disabled) { background: #343b46; }\n    .replay-controls button:disabled { opacity: 0.35; cursor: not-allowed; }\n    .replay-controls .autoplay-btn.active { background: #2e7d4a; border-color: #2e7d4a; }\n    .replay-controls .step-counter {\n        font-variant-numeric: tabular-nums; font-size: 0.85rem;\n        color: var(--text-secondary); min-width: 72px; text-align: center;\n    }\n    .replay-controls .step-scrubber {\n        flex: 1; min-width: 100px; cursor: pointer;\n    }\n    .replay-body {\n        flex: 1; display: flex; flex-direction: column;\n        overflow: hidden; position: relative;\n    }\n    .board-frame {\n        flex: 1; overflow: hidden; position: relative;\n        background: #0a0d12;\n        /* Anchor the embedded GameBoard's fixed panels (hand, sidebar) to\n           this frame instead of the viewport — without this the player\n           board renders underneath the fixed hand panel. */\n        transform: translateZ(0);\n    }\n    /* Note: :deep() only works in CSS-isolation files; in this inline style\n       block plain descendant selectors are required. */\n    .board-frame .game-board {\n        height: 100%;\n        /* The modal chrome (header, deltas, controls, footer) eats vertical\n           space — shrink the embedded board's cards a notch to compensate. */\n        --board-card-w: clamp(44px, 6.8vh, 60px);\n        /* Replay surfaces stay compact: keep minions at the same tile scale. */\n        --minion-card-w: clamp(44px, 6.8vh, 60px);\n        --hand-card-w: clamp(60px, 9.8vh, 84px);\n    }\n    .board-frame .board-sidebar {\n        height: calc(100% - var(--bottom-panel-height, 290px));\n    }\n\n    /* Read-only preview: hide the live-game action buttons — the embedded\n       board is inert; Apply/Discard in the modal footer are the real actions. */\n    .board-frame .bottom-panel .control-right,\n    .board-frame .board-sidebar .sidebar-actions {\n        display: none;\n    }\n    .board-fallback {\n        padding: 2rem; text-align: center; color: var(--text-secondary);\n    }\n    .board-fallback .muted { color: #6a7280; font-size: 0.85rem; }\n    .log-caption {\n        padding: 0.55rem 1.1rem; border-top: 1px solid var(--border-subtle);\n        background: var(--surface-raised); font-family: ui-monospace, SFMono-Regular, Menlo, monospace;\n        font-size: 0.82rem; flex: 0 0 auto;\n        white-space: nowrap; overflow: hidden; text-overflow: ellipsis;\n    }\n    .log-caption .caption-label { color: #4ade80; margin-right: 0.5rem; }\n    .log-caption .caption-text { color: #c4cad3; }\n    .sim-modal-footer {\n        display: flex; justify-content: flex-end; gap: 0.5rem;\n        padding: 0.65rem 1.1rem; border-top: 1px solid var(--border-subtle);\n        flex: 0 0 auto;\n    }\n    .footer-btn {\n        background: var(--border-subtle); color: #e8eaed; border: 1px solid #3a414c;\n        padding: 0.5rem 1rem; border-radius: 6px; cursor: pointer; font-size: 0.9rem;\n    }\n    .footer-btn:hover:not(:disabled) { background: #343b46; }\n    .footer-btn:disabled { opacity: 0.5; cursor: not-allowed; }\n    .footer-btn.primary { background: #2e7d4a; border-color: #2e7d4a; }\n    .footer-btn.primary:hover:not(:disabled) { background: #357a4d; }\n</style>");
	}

	protected override void OnParametersSet()
	{
		if (Result != null && Result != previousResult)
		{
			currentStep = 0;
			StopAutoplay();
			previousResult = Result;
		}
		if (!IsVisible)
		{
			StopAutoplay();
		}
	}

	private void StepForward()
	{
		if (currentStep < TotalSteps - 1)
		{
			currentStep++;
		}
		else
		{
			StopAutoplay();
		}
	}

	private void StepBack()
	{
		if (currentStep > 0)
		{
			currentStep--;
			StopAutoplay();
		}
	}

	private void JumpToStart()
	{
		currentStep = 0;
		StopAutoplay();
	}

	private void JumpToEnd()
	{
		currentStep = Math.Max(0, TotalSteps - 1);
		StopAutoplay();
	}

	private void HandleScrub(ChangeEventArgs e)
	{
		if (int.TryParse(e.Value?.ToString(), out var result))
		{
			currentStep = Math.Clamp(result, 0, Math.Max(0, TotalSteps - 1));
			StopAutoplay();
		}
	}

	private void ToggleAutoplay()
	{
		if (isAutoplaying)
		{
			StopAutoplay();
		}
		else
		{
			StartAutoplay();
		}
	}

	private void StartAutoplay()
	{
		if (TotalSteps == 0)
		{
			return;
		}
		isAutoplaying = true;
		autoplayTimer = new Timer((object? _) =>
		{
			InvokeAsync(() =>
			{
				if (currentStep >= TotalSteps - 1)
				{
					StopAutoplay();
				}
				else
				{
					currentStep++;
					StateHasChanged();
				}
			});
		}, null, 600, 600);
	}

	private void StopAutoplay()
	{
		isAutoplaying = false;
		autoplayTimer?.Dispose();
		autoplayTimer = null;
	}

	private async Task HandleApply()
	{
		if (isProcessing)
		{
			return;
		}
		isProcessing = true;
		StopAutoplay();
		try
		{
			await OnApply.InvokeAsync();
		}
		finally
		{
			isProcessing = false;
		}
	}

	private async Task HandleDiscard()
	{
		if (!isProcessing)
		{
			StopAutoplay();
			await OnDiscard.InvokeAsync();
		}
	}

	private void HandleOverlayClick()
	{
		HandleDiscard();
	}

	private string GetCurrentPlayerId(GameStateSnapshot frame)
	{
		return frame.Players?.Keys.FirstOrDefault() ?? "";
	}

	private void NoOp()
	{
	}

	private void NoOpString(string _)
	{
	}

	private void NoOpAction(PlayerAction _)
	{
	}

	private void NoOpDecision(DecisionResponse _)
	{
	}

	private void NoOpInterrupt(InterruptDecision _)
	{
	}

	private void NoOpMulligan(List<string> _)
	{
	}

	private RenderFragment RenderDelta(string label, int before, int after, string? subBefore, string? subAfter)
	{
		return (RenderTreeBuilder __builder) =>
		{
			int num = after - before;
			string value = ((num > 0) ? "delta-up" : ((num < 0) ? "delta-down" : ""));
			__builder.OpenElement(137, "div");
			__builder.AddAttribute(138, "class", "delta-pill");
			__builder.OpenElement(139, "span");
			__builder.AddAttribute(140, "class", "label");
			__builder.AddContent(141, label);
			__builder.CloseElement();
			__builder.AddMarkupContent(142, "\n            ");
			__builder.OpenElement(143, "span");
			__builder.AddAttribute(144, "class", "value");
			__builder.OpenElement(145, "span");
			__builder.AddContent(146, before);
			__builder.CloseElement();
			__builder.AddMarkupContent(147, "\n                ");
			__builder.AddMarkupContent(148, "<span class=\"arrow\">→</span>\n                ");
			__builder.OpenElement(149, "span");
			__builder.AddContent(150, after);
			__builder.CloseElement();
			if (num != 0)
			{
				__builder.OpenElement(151, "span");
				__builder.AddAttribute(152, "class", value);
				__builder.AddContent(153, "(");
				__builder.AddContent(154, (num > 0) ? "+" : "");
				__builder.AddContent(155, num);
				__builder.AddContent(156, ")");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(subBefore) || !string.IsNullOrEmpty(subAfter))
			{
				__builder.OpenElement(157, "span");
				__builder.AddAttribute(158, "class", "form-line");
				__builder.AddContent(159, subBefore);
				__builder.AddMarkupContent(160, " → ");
				__builder.AddContent(161, subAfter);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		};
	}
}
