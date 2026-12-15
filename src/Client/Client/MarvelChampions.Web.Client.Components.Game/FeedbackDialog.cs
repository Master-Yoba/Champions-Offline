using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class FeedbackDialog : ComponentBase
{
	private static readonly (string, string)[] Categories = new (string, string)[4]
	{
		("rules", "Rules bug"),
		("ui", "UI problem"),
		("suggestion", "Suggestion"),
		("other", "Other")
	};

	private string category = "rules";

	private string text = "";

	private string? error;

	private bool isSubmitting;

	[Parameter]
	public bool IsOpen { get; set; }

	[Parameter]
	public string GameId { get; set; } = "";

	[Parameter]
	public GameStateSnapshot? GameState { get; set; }

	[Parameter]
	public int? FrameIndex { get; set; }

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Inject]
	private ReplayRecorderService ReplayRecorder { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (IsOpen)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "fb-overlay");
			__builder.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "fb-dialog");
			__builder.AddEventStopPropagationAttribute(5, "onclick", value: true);
			__builder.OpenElement(6, "div");
			__builder.AddAttribute(7, "class", "fb-header");
			__builder.OpenElement(8, "span");
			__builder.AddAttribute(9, "class", "fb-title");
			__builder.OpenComponent<Icon>(10);
			__builder.AddComponentParameter(11, "Name", "flag");
			__builder.AddComponentParameter(12, "Size", RuntimeHelpers.TypeCheck(16));
			__builder.CloseComponent();
			__builder.AddContent(13, " Send Feedback");
			__builder.CloseElement();
			__builder.AddMarkupContent(14, "\n                ");
			__builder.OpenElement(15, "button");
			__builder.AddAttribute(16, "class", "fb-close");
			__builder.AddAttribute(17, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
			__builder.AddAttribute(18, "title", "Close");
			__builder.AddContent(19, "×");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(20, "\n\n            ");
			__builder.OpenElement(21, "div");
			__builder.AddAttribute(22, "class", "fb-body");
			__builder.OpenElement(23, "div");
			__builder.AddAttribute(24, "class", "fb-context-line");
			__builder.AddMarkupContent(25, "\n                    Turn ");
			__builder.AddContent(26, GameState?.TurnNumber ?? 0);
			__builder.AddMarkupContent(27, " · ");
			__builder.AddContent(28, GameState?.CurrentPhase ?? "");
			__builder.AddMarkupContent(29, " — your note is\n                    saved with the game state at this exact moment.\n                ");
			__builder.CloseElement();
			__builder.AddMarkupContent(30, "\n\n                ");
			__builder.OpenElement(31, "div");
			__builder.AddAttribute(32, "class", "fb-categories");
			(string, string)[] categories = Categories;
			for (int i = 0; i < categories.Length; i++)
			{
				var (id, textContent) = categories[i];
				__builder.OpenElement(33, "button");
				__builder.AddAttribute(34, "class", "fb-cat " + ((category == id) ? "active" : ""));
				__builder.AddAttribute(35, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					category = id;
				}));
				__builder.AddContent(36, textContent);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(37, "\n\n                ");
			__builder.OpenElement(38, "textarea");
			__builder.AddAttribute(39, "class", "fb-text");
			__builder.AddAttribute(40, "maxlength", "2000");
			__builder.AddAttribute(41, "placeholder", "What happened? What did you expect?");
			__builder.AddAttribute(42, "disabled", isSubmitting);
			__builder.AddAttribute(43, "value", BindConverter.FormatValue(text));
			__builder.AddAttribute(44, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				text = __value;
			}, text));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(45, "\n                ");
			__builder.OpenElement(46, "div");
			__builder.AddAttribute(47, "class", "fb-char-count");
			__builder.AddContent(48, text?.Length ?? 0);
			__builder.AddContent(49, " / 2000");
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(error))
			{
				__builder.OpenElement(50, "div");
				__builder.AddAttribute(51, "class", "fb-error");
				__builder.AddContent(52, error);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(53, "\n\n            ");
			__builder.OpenElement(54, "div");
			__builder.AddAttribute(55, "class", "fb-footer");
			__builder.OpenElement(56, "button");
			__builder.AddAttribute(57, "class", "fb-btn");
			__builder.AddAttribute(58, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
			__builder.AddAttribute(59, "disabled", isSubmitting);
			__builder.AddContent(60, "Cancel");
			__builder.CloseElement();
			__builder.AddMarkupContent(61, "\n                ");
			__builder.OpenElement(62, "button");
			__builder.AddAttribute(63, "class", "fb-btn primary");
			__builder.AddAttribute(64, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Submit));
			__builder.AddAttribute(65, "disabled", isSubmitting || string.IsNullOrWhiteSpace(text));
			__builder.AddContent(66, isSubmitting ? "Sending…" : "Send");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(67, "<style>\n    .fb-overlay {\n        position: fixed; inset: 0; background: rgba(0, 0, 0, 0.6);\n        display: flex; align-items: center; justify-content: center;\n        z-index: 9500;\n    }\n    .fb-dialog {\n        width: min(480px, 92vw);\n        background: var(--surface-raised); border: 1px solid var(--border-default);\n        border-radius: 12px; box-shadow: var(--elev-3);\n        display: flex; flex-direction: column;\n    }\n    .fb-header {\n        display: flex; align-items: center; justify-content: space-between;\n        padding: 0.8rem 1rem; border-bottom: 1px solid var(--border-subtle);\n    }\n    .fb-title { font-weight: 600; color: var(--text-primary); display: inline-flex; align-items: center; gap: 0.45rem; }\n    .fb-close {\n        background: transparent; border: none; color: var(--text-secondary);\n        font-size: 1.4rem; line-height: 1; cursor: pointer; padding: 0 0.3rem;\n    }\n    .fb-close:hover { color: var(--text-primary); }\n    .fb-body { padding: 0.9rem 1rem 0.4rem; }\n    .fb-context-line { font-size: 0.78rem; color: var(--text-tertiary); margin-bottom: 0.7rem; }\n    .fb-categories { display: flex; gap: 0.4rem; flex-wrap: wrap; margin-bottom: 0.7rem; }\n    .fb-cat {\n        padding: 0.35rem 0.8rem; border-radius: var(--radius-pill);\n        background: var(--surface-input); border: 1px solid var(--border-default);\n        color: var(--text-secondary); font-size: 0.82rem; cursor: pointer;\n    }\n    .fb-cat:hover { color: var(--text-primary); }\n    .fb-cat.active {\n        background: rgba(255, 214, 10, 0.14); border-color: rgba(255, 214, 10, 0.5);\n        color: var(--marvel-gold);\n    }\n    .fb-text {\n        width: 100%; min-height: 110px; resize: vertical; box-sizing: border-box;\n        background: var(--surface-input); border: 1px solid var(--border-default);\n        border-radius: 8px; color: var(--text-primary); padding: 0.6rem 0.7rem;\n        font-family: inherit; font-size: 0.9rem;\n    }\n    .fb-text:focus { outline: none; border-color: var(--color-info); }\n    .fb-char-count { text-align: right; font-size: 0.7rem; color: var(--text-quaternary); margin-top: 0.2rem; }\n    .fb-error {\n        margin-top: 0.5rem; padding: 0.5rem 0.7rem; border-radius: 6px;\n        background: var(--color-danger-bg); border: 1px solid var(--color-danger-border);\n        color: var(--color-danger); font-size: 0.85rem;\n    }\n    .fb-footer {\n        display: flex; justify-content: flex-end; gap: 0.5rem;\n        padding: 0.7rem 1rem 0.9rem;\n    }\n    .fb-btn {\n        padding: 0.5rem 1rem; border-radius: 8px; font-size: 0.9rem; cursor: pointer;\n        background: var(--surface-input); border: 1px solid var(--border-default);\n        color: var(--text-primary);\n    }\n    .fb-btn:hover:not(:disabled) { background: var(--surface-hover); }\n    .fb-btn.primary {\n        background: var(--color-success-bg); border-color: var(--color-success-border);\n        color: var(--color-success); font-weight: 600;\n    }\n    .fb-btn:disabled { opacity: 0.5; cursor: not-allowed; }\n</style>");
	}

	private async Task Close()
	{
		if (!isSubmitting)
		{
			error = null;
			await OnClose.InvokeAsync();
		}
	}

	private async Task Submit()
	{
		if (string.IsNullOrWhiteSpace(text) || isSubmitting)
		{
			return;
		}
		isSubmitting = true;
		error = null;
		try
		{
			string contextJson = null;
			try
			{
				if (GameState != null)
				{
					contextJson = JsonSerializer.Serialize(GameState);
				}
			}
			catch
			{
			}
			string recentFramesJson = null;
			try
			{
				IReadOnlyList<GameStateSnapshot> recentFrames = ReplayRecorder.RecentFrames;
				if (recentFrames.Count > 0)
				{
					recentFramesJson = JsonSerializer.Serialize(recentFrames);
				}
			}
			catch
			{
			}
			string villainName = GameState?.Villain?.Name;
			string heroName = GameState?.Players?.Values?.FirstOrDefault()?.HeroName;
			var value = new
			{
				GameSessionId = GameId,
				FrameIndex = FrameIndex,
				TurnNumber = (GameState?.TurnNumber ?? 0),
				Phase = GameState?.CurrentPhase,
				Category = category,
				Text = text,
				HeroName = heroName,
				VillainName = villainName,
				Difficulty = (string)null,
				ContextJson = contextJson,
				RecentFramesJson = recentFramesJson
			};
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/feedback", value);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				ToastService.ShowSuccess("Thanks, your feedback was filed with the game state attached.", "Feedback");
				text = "";
				await OnClose.InvokeAsync();
			}
			else
			{
				error = $"Could not send feedback ({(int)httpResponseMessage.StatusCode}). Try again?";
			}
		}
		catch (Exception ex)
		{
			error = "Could not send feedback: " + ex.Message;
		}
		finally
		{
			isSubmitting = false;
		}
	}
}
