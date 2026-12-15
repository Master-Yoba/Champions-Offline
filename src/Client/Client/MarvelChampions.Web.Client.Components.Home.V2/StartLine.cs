using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class StartLine : ComponentBase
{
	private sealed class DeckLookup
	{
		public bool IsValid { get; set; }

		public string? Error { get; set; }

		public string? DeckName { get; set; }

		public string? HeroName { get; set; }

		public string? Aspect { get; set; }

		public string? Aspect2 { get; set; }

		public List<string> Errors { get; set; } = new List<string>();

		public List<string> Warnings { get; set; } = new List<string>();
	}

	private string? _seatsBlocking;

	private string? _deckCaption;

	private bool _deckCaptionIsError;

	private CancellationTokenSource? _describe;

	[Parameter]
	public string? InputId { get; set; }

	[Parameter]
	public string Deck { get; set; } = "";

	[Parameter]
	public EventCallback<string> DeckChanged { get; set; }

	[Parameter]
	public Dictionary<string, int>? DeckSlots { get; set; }

	[Parameter]
	public EventCallback<Dictionary<string, int>?> DeckSlotsChanged { get; set; }

	[Parameter]
	public string Standard { get; set; } = "Standard I";

	[Parameter]
	public EventCallback<string> StandardChanged { get; set; }

	[Parameter]
	public string Expert { get; set; } = "";

	[Parameter]
	public EventCallback<string> ExpertChanged { get; set; }

	[Parameter]
	public List<string> StandardOptions { get; set; } = new List<string>();

	[Parameter]
	public List<string> ExpertOptions { get; set; } = new List<string>();

	[Parameter]
	public EventCallback OnDifficultyChanged { get; set; }

	[Parameter]
	public bool Busy { get; set; }

	[Parameter]
	public List<SeatSetup> ExtraSeats { get; set; } = new List<SeatSetup>();

	[Parameter]
	public EventCallback<List<SeatSetup>> ExtraSeatsChanged { get; set; }

	[Parameter]
	public int MaxSeats { get; set; } = 4;

	[Parameter]
	public int Friends { get; set; }

	[Parameter]
	public EventCallback<int> FriendsChanged { get; set; }

	[Parameter]
	public bool AllowFriends { get; set; } = true;

	[Parameter]
	public EventCallback<string?> BlockingChanged { get; set; }

	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "startline-wrap");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "startline");
		__builder.OpenElement(4, "label");
		__builder.AddAttribute(5, "class", "field startline__deck");
		__builder.AddMarkupContent(6, "<span class=\"t-label\">Deck</span>\n        ");
		__builder.OpenElement(7, "input");
		__builder.AddAttribute(8, "id", InputId);
		__builder.AddAttribute(9, "class", "field__input");
		__builder.AddAttribute(10, "type", "text");
		__builder.AddAttribute(11, "placeholder", "Deck ID or marvelcdb.com link");
		__builder.AddAttribute(12, "value", Deck);
		__builder.AddAttribute(13, "oninput", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)DeckTyped));
		__builder.AddAttribute(14, "disabled", Busy);
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(_deckCaption))
		{
			__builder.OpenElement(15, "span");
			__builder.AddAttribute(16, "class", "t-tiny " + (_deckCaptionIsError ? "t-danger" : "t-ink-3"));
			__builder.AddContent(17, _deckCaption);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(18, "\n\n    ");
		__builder.OpenElement(19, "label");
		__builder.AddAttribute(20, "class", "field startline__diff");
		__builder.AddMarkupContent(21, "<span class=\"t-label\">Standard</span>\n        ");
		__builder.OpenElement(22, "select");
		__builder.AddAttribute(23, "class", "field__input");
		__builder.AddAttribute(24, "value", Standard);
		__builder.AddAttribute(25, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)StandardPicked));
		__builder.AddAttribute(26, "disabled", Busy);
		foreach (string standardOption in StandardOptions)
		{
			__builder.OpenElement(27, "option");
			__builder.AddAttribute(28, "value", standardOption);
			__builder.AddContent(29, standardOption.Replace("Standard ", ""));
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(30, "\n\n    ");
		__builder.OpenElement(31, "label");
		__builder.AddAttribute(32, "class", "field startline__diff");
		__builder.AddMarkupContent(33, "<span class=\"t-label\">Expert</span>\n        ");
		__builder.OpenElement(34, "select");
		__builder.AddAttribute(35, "class", "field__input");
		__builder.AddAttribute(36, "value", Expert);
		__builder.AddAttribute(37, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)ExpertPicked));
		__builder.AddAttribute(38, "disabled", Busy);
		__builder.OpenElement(39, "option");
		__builder.AddAttribute(40, "value");
		__builder.AddContent(41, "None");
		__builder.CloseElement();
		foreach (string expertOption in ExpertOptions)
		{
			__builder.OpenElement(42, "option");
			__builder.AddAttribute(43, "value", expertOption);
			__builder.AddContent(44, expertOption.Replace("Expert ", ""));
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(45, "\n\n    ");
		__builder.OpenElement(46, "div");
		__builder.AddAttribute(47, "class", "startline__acts");
		__builder.OpenComponent<BuiltDeckPicker>(48);
		__builder.AddComponentParameter(49, "Size", "sm");
		__builder.AddComponentParameter(50, "Disabled", RuntimeHelpers.TypeCheck(Busy));
		__builder.AddComponentParameter(51, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)PreconPicked)));
		__builder.CloseComponent();
		__builder.AddMarkupContent(52, "\n        ");
		__builder.OpenComponent<PreconPicker>(53);
		__builder.AddComponentParameter(54, "Size", "sm");
		__builder.AddComponentParameter(55, "Disabled", RuntimeHelpers.TypeCheck(Busy));
		__builder.AddComponentParameter(56, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)PreconPicked)));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		if (DeckSlotsChanged.HasDelegate)
		{
			__builder.OpenComponent<DraftSwap>(57);
			__builder.AddComponentParameter(58, "Deck", RuntimeHelpers.TypeCheck(Deck));
			__builder.AddComponentParameter(59, "Slots", RuntimeHelpers.TypeCheck(DeckSlots));
			__builder.AddComponentParameter(60, "SlotsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, DeckSlotsChanged)));
			__builder.AddComponentParameter(61, "Disabled", RuntimeHelpers.TypeCheck(Busy));
			__builder.CloseComponent();
		}
		__builder.OpenComponent<RecentDeckRow>(62);
		__builder.AddComponentParameter(63, "Disabled", RuntimeHelpers.TypeCheck(Busy));
		__builder.AddComponentParameter(64, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)PreconPicked)));
		__builder.CloseComponent();
		__builder.AddMarkupContent(65, "\n");
		__builder.OpenComponent<SeatRows>(66);
		__builder.AddComponentParameter(67, "Seats", RuntimeHelpers.TypeCheck(ExtraSeats));
		__builder.AddComponentParameter(68, "SeatsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, ExtraSeatsChanged)));
		__builder.AddComponentParameter(69, "MaxSeats", RuntimeHelpers.TypeCheck(MaxSeats));
		__builder.AddComponentParameter(70, "Busy", RuntimeHelpers.TypeCheck(Busy));
		__builder.AddComponentParameter(71, "Friends", RuntimeHelpers.TypeCheck(Friends));
		__builder.AddComponentParameter(72, "FriendsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, FriendsChanged)));
		__builder.AddComponentParameter(73, "AllowFriends", RuntimeHelpers.TypeCheck(AllowFriends));
		__builder.AddComponentParameter(74, "BlockingChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)SeatsBlockingChanged)));
		__builder.CloseComponent();
		if (ChildContent != null)
		{
			__builder.OpenElement(75, "fieldset");
			__builder.AddAttribute(76, "class", "startline__go");
			__builder.AddAttribute(77, "disabled", _seatsBlocking != null);
			__builder.AddContent(78, ChildContent);
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}

	private Task SeatsBlockingChanged(string? why)
	{
		_seatsBlocking = why;
		return BlockingChanged.InvokeAsync(why);
	}

	private async Task DeckTyped(ChangeEventArgs e)
	{
		string text = e.Value?.ToString() ?? string.Empty;
		await DeckChanged.InvokeAsync(text);
		await DescribeDeckAsync(text);
	}

	private async Task PreconPicked(string deckId)
	{
		await DeckChanged.InvokeAsync(deckId);
		await DescribeDeckAsync(deckId);
	}

	private async Task DescribeDeckAsync(string text)
	{
		_describe?.Cancel();
		CancellationTokenSource cts = (_describe = new CancellationTokenSource());
		_deckCaption = null;
		_deckCaptionIsError = false;
		if (!MarvelCdbDeckInput.TryExtractDeckId(text, out var deckId))
		{
			StateHasChanged();
			return;
		}
		try
		{
			await Task.Delay(500, cts.Token);
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", new
			{
				DeckId = deckId
			}, cts.Token);
			DeckLookup deckLookup = ((!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<DeckLookup>(cts.Token)));
			DeckLookup deckLookup2 = deckLookup;
			if (cts.IsCancellationRequested)
			{
				return;
			}
			if (deckLookup2 != null && deckLookup2.IsValid && !string.IsNullOrEmpty(deckLookup2.HeroName))
			{
				string text2 = string.Join(" / ", new string[2] { deckLookup2.Aspect, deckLookup2.Aspect2 }.Where((string a) => !string.IsNullOrEmpty(a)));
				_deckCaption = deckLookup2.HeroName + ((text2.Length > 0) ? (" · " + text2) : "") + (string.IsNullOrEmpty(deckLookup2.DeckName) ? "" : (" · " + deckLookup2.DeckName)) + ((deckLookup2.Warnings.Count > 0) ? (" · Note: " + string.Join(" ", deckLookup2.Warnings)) : "");
			}
			else
			{
				_deckCaption = deckLookup2?.Error ?? deckLookup2?.Errors?.FirstOrDefault() ?? "That deck could not be loaded.";
				_deckCaptionIsError = true;
			}
		}
		catch (OperationCanceledException)
		{
			return;
		}
		catch
		{
			_deckCaption = null;
		}
		StateHasChanged();
	}

	private async Task StandardPicked(ChangeEventArgs e)
	{
		await StandardChanged.InvokeAsync(e.Value?.ToString() ?? "Standard I");
		await OnDifficultyChanged.InvokeAsync();
	}

	private async Task ExpertPicked(ChangeEventArgs e)
	{
		await ExpertChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty);
		await OnDifficultyChanged.InvokeAsync();
	}
}
