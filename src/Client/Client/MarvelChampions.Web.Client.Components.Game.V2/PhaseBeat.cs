using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class PhaseBeat : ComponentBase
{
	private (string Label, string Text)? _showing;

	private string? _last;

	private CancellationTokenSource? _cts;

	[Parameter]
	public string Phase { get; set; } = "";

	[Parameter]
	public int Turn { get; set; }

	[Parameter]
	public bool Suppressed { get; set; }

	[Parameter]
	public string? Acting { get; set; }

	[Parameter]
	public string ActingLabel { get; set; } = "";

	[Parameter]
	public bool ActingIsYou { get; set; }

	[Parameter]
	public bool Multi { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		(string, string)? showing = _showing;
		if (showing.HasValue && !Suppressed)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "beat m-cut-in");
			__builder.AddAttribute(2, "role", "status");
			__builder.AddAttribute(3, "aria-live", "polite");
			__builder.OpenElement(4, "div");
			__builder.AddAttribute(5, "class", "beat__label");
			__builder.AddContent(6, _showing.Value.Label);
			__builder.CloseElement();
			__builder.AddMarkupContent(7, "\n        ");
			__builder.OpenElement(8, "div");
			__builder.AddAttribute(9, "class", "beat__text");
			__builder.AddContent(10, _showing.Value.Text);
			__builder.CloseElement();
			__builder.CloseElement();
		}
	}

	protected override async Task OnParametersSetAsync()
	{
		if (string.IsNullOrEmpty(Phase))
		{
			return;
		}
		string text = (Multi ? (Phase + "|" + Acting) : Phase);
		if (text == _last)
		{
			return;
		}
		bool flag = _last == null;
		_last = text;
		if (flag)
		{
			return;
		}
		_cts?.Cancel();
		_cts = new CancellationTokenSource();
		CancellationToken token = _cts.Token;
		bool flag2 = Phase.Contains("Villain", StringComparison.OrdinalIgnoreCase);
		ref(string Label, string Text)? showing = ref _showing;
		(string, string) value;
		if (flag2)
		{
			value = ($"Turn {Turn} · villain phase", "The villain acts");
		}
		else
		{
			value = ((Multi && !string.IsNullOrEmpty(ActingLabel)) ? ($"Turn {Turn} · {Phase.ToLowerInvariant()}", ActingIsYou ? "Your turn" : (ActingLabel + "'s turn")) : ($"Turn {Turn} · {Phase.ToLowerInvariant()}", "Your turn"));
		}
		showing = value;
		StateHasChanged();
		try
		{
			await Task.Delay(1100, token);
			_showing = null;
			StateHasChanged();
		}
		catch (TaskCanceledException)
		{
		}
	}

	public void Dispose()
	{
		_cts?.Cancel();
	}
}
