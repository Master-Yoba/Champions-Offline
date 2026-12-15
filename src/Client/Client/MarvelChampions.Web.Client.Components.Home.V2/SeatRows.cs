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
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class SeatRows : ComponentBase
{
	private enum PlayMode
	{
		Solo,
		MultiHanded,
		Online
	}

	private sealed class Seat
	{
		public string Input { get; set; } = "";

		public long? DeckId { get; set; }

		public string? HeroName { get; set; }

		public string? Aspect { get; set; }

		public string? DeckName { get; set; }

		public string? Error { get; set; }

		public bool IsValidating { get; set; }

		public CancellationTokenSource? Pending { get; set; }

		public bool IsReady
		{
			get
			{
				if (DeckId.HasValue)
				{
					return !string.IsNullOrEmpty(HeroName);
				}
				return false;
			}
		}
	}

	private sealed class ValidateRequest
	{
		public long? DeckId { get; set; }
	}

	private sealed class ValidateResponse
	{
		public bool IsValid { get; set; }

		public string? Error { get; set; }

		public string? DeckName { get; set; }

		public string? HeroName { get; set; }

		public string? Aspect { get; set; }

		public string? Aspect2 { get; set; }

		public List<string> Errors { get; set; } = new List<string>();
	}

	private PlayMode Mode;

	private readonly string _group = "playmode-" + Guid.NewGuid().ToString("N").Substring(0, 8);

	private string? _lastBlocking;

	private readonly List<Seat> _seats = new List<Seat>();

	private int _firstPlayer = 1;

	[Parameter]
	public List<SeatSetup> Seats { get; set; } = new List<SeatSetup>();

	[Parameter]
	public EventCallback<List<SeatSetup>> SeatsChanged { get; set; }

	[Parameter]
	public int MaxSeats { get; set; } = 4;

	[Parameter]
	public int MinSeats { get; set; } = 1;

	[Parameter]
	public bool Busy { get; set; }

	[Parameter]
	public bool Endeavor { get; set; }

	[Parameter]
	public int Friends { get; set; }

	[Parameter]
	public EventCallback<int> FriendsChanged { get; set; }

	[Parameter]
	public bool AllowFriends { get; set; } = true;

	[Parameter]
	public EventCallback<string?> BlockingChanged { get; set; }

	private bool OffersSolo => MinSeats <= 1;

	private bool OffersMultiHanded => MaxSeats > 1;

	private bool OffersOnline
	{
		get
		{
			if (AllowFriends)
			{
				return MaxSeats > 1;
			}
			return false;
		}
	}

	private int HeroCount => 1 + ((Mode == PlayMode.MultiHanded) ? _seats.Count : ((Mode == PlayMode.Online) ? Friends : 0));

	private string ModeHint => Mode switch
	{
		PlayMode.MultiHanded => $"You play 2-{MaxSeats} heroes on this screen.",
		PlayMode.Online => "Friends join with a code and each plays their own hero.",
		_ => "One hero: yours.",
	};

	private string? Blocking
	{
		get
		{
			if (Mode != PlayMode.Solo || OffersSolo)
			{
				if (Mode == PlayMode.MultiHanded)
				{
					var (seat, num) = _seats.Select((Seat s, int i) => (s: s, i: i)).FirstOrDefault(((Seat s, int i) x) => !x.s.IsReady);
					if (seat == null)
					{
						return null;
					}
					if (seat.IsValidating)
					{
						return $"Checking hero {num + 2}'s deck…";
					}
					return $"Hero {num + 2} needs a deck.";
				}
				return null;
			}
			return $"This game is played with at least {MinSeats} heroes.";
		}
	}

	[Inject]
	private RecentDecksService Recents { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "hands");
		if ((OffersSolo ? 1 : 0) + (OffersMultiHanded ? 1 : 0) + (OffersOnline ? 1 : 0) > 1)
		{
			__builder.OpenElement(2, "fieldset");
			__builder.AddAttribute(3, "class", "playmode");
			__builder.AddMarkupContent(4, "<legend class=\"t-label\">How you'll play</legend>\n            ");
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "playmode__opts");
			if (OffersSolo)
			{
				__builder.OpenElement(7, "label");
				__builder.AddAttribute(8, "class", "playmode__opt");
				__builder.OpenElement(9, "input");
				__builder.AddAttribute(10, "type", "radio");
				__builder.AddAttribute(11, "name", _group);
				__builder.AddAttribute(12, "checked", Mode == PlayMode.Solo);
				__builder.AddAttribute(13, "disabled", Busy);
				__builder.AddAttribute(14, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () => SetMode(PlayMode.Solo)));
				__builder.CloseElement();
				__builder.AddMarkupContent(15, "\n                        ");
				__builder.AddMarkupContent(16, "<span>Solo</span>");
				__builder.CloseElement();
			}
			if (OffersMultiHanded)
			{
				__builder.OpenElement(17, "label");
				__builder.AddAttribute(18, "class", "playmode__opt");
				__builder.OpenElement(19, "input");
				__builder.AddAttribute(20, "type", "radio");
				__builder.AddAttribute(21, "name", _group);
				__builder.AddAttribute(22, "checked", Mode == PlayMode.MultiHanded);
				__builder.AddAttribute(23, "disabled", Busy);
				__builder.AddAttribute(24, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () => SetMode(PlayMode.MultiHanded)));
				__builder.CloseElement();
				__builder.AddMarkupContent(25, "\n                        ");
				__builder.AddMarkupContent(26, "<span>Multi-handed</span>");
				__builder.CloseElement();
			}
			if (OffersOnline)
			{
				__builder.OpenElement(27, "label");
				__builder.AddAttribute(28, "class", "playmode__opt");
				__builder.OpenElement(29, "input");
				__builder.AddAttribute(30, "type", "radio");
				__builder.AddAttribute(31, "name", _group);
				__builder.AddAttribute(32, "checked", Mode == PlayMode.Online);
				__builder.AddAttribute(33, "disabled", Busy);
				__builder.AddAttribute(34, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () => SetMode(PlayMode.Online)));
				__builder.CloseElement();
				__builder.AddMarkupContent(35, "\n                        ");
				__builder.AddMarkupContent(36, "<span>Online</span>");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(37, "\n            ");
			__builder.OpenElement(38, "span");
			__builder.AddAttribute(39, "class", "t-tiny t-ink-3");
			__builder.AddContent(40, ModeHint);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (Mode == PlayMode.MultiHanded)
		{
			foreach (Seat seat in _seats)
			{
				Seat s = seat;
				__builder.OpenElement(41, "div");
				__builder.AddAttribute(42, "class", "hand-seat " + (s.IsReady ? "is-ready" : ""));
				if (s.IsReady)
				{
					__builder.OpenElement(43, "div");
					__builder.AddAttribute(44, "class", "hand-seat__who");
					__builder.OpenElement(45, "b");
					__builder.AddAttribute(46, "class", "hand-seat__hero");
					__builder.AddContent(47, s.HeroName);
					__builder.CloseElement();
					__builder.AddMarkupContent(48, "\n                        ");
					__builder.OpenElement(49, "span");
					__builder.AddAttribute(50, "class", "t-small t-ink-3");
					__builder.AddContent(51, s.Aspect);
					__builder.AddContent(52, string.IsNullOrEmpty(s.DeckName) ? "" : (" · " + s.DeckName));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(53, "\n                    ");
					__builder.OpenElement(54, "div");
					__builder.AddAttribute(55, "class", "hand-seat__acts");
					__builder.OpenComponent<Button>(56);
					__builder.AddComponentParameter(57, "Size", "sm");
					__builder.AddComponentParameter(58, "Weight", "quiet");
					__builder.AddComponentParameter(59, "Disabled", RuntimeHelpers.TypeCheck(Busy));
					__builder.AddComponentParameter(60, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Change(s))));
					__builder.AddAttribute(61, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(62, "Change");
					}));
					__builder.CloseComponent();
					if (OffersSolo || _seats.Count > MinSeats - 1)
					{
						__builder.OpenComponent<Button>(63);
						__builder.AddComponentParameter(64, "Size", "sm");
						__builder.AddComponentParameter(65, "Weight", "quiet");
						__builder.AddComponentParameter(66, "Disabled", RuntimeHelpers.TypeCheck(Busy));
						__builder.AddComponentParameter(67, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Remove(s))));
						__builder.AddAttribute(68, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(69, "Remove");
						}));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(70, "label");
					__builder.AddAttribute(71, "class", "field hand-seat__deck");
					__builder.OpenElement(72, "span");
					__builder.AddAttribute(73, "class", "t-label");
					__builder.AddContent(74, "Hero ");
					__builder.AddContent(75, _seats.IndexOf(s) + 2);
					__builder.CloseElement();
					__builder.AddMarkupContent(76, "\n                        ");
					__builder.OpenElement(77, "input");
					__builder.AddAttribute(78, "class", "field__input");
					__builder.AddAttribute(79, "type", "text");
					__builder.AddAttribute(80, "placeholder", "Deck ID or marvelcdb.com link");
					__builder.AddAttribute(81, "value", s.Input);
					__builder.AddAttribute(82, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) => Typed(s, e)));
					__builder.AddAttribute(83, "onkeyup", EventCallback.Factory.Create(this, (KeyboardEventArgs e) => KeyUp(e, s)));
					__builder.AddAttribute(84, "disabled", Busy);
					__builder.CloseElement();
					if (s.IsValidating)
					{
						__builder.AddMarkupContent(85, "<span class=\"t-tiny t-ink-3\">Checking…</span>");
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(86, "\n                    ");
					__builder.OpenElement(87, "div");
					__builder.AddAttribute(88, "class", "hand-seat__acts");
					__builder.OpenComponent<BuiltDeckPicker>(89);
					__builder.AddComponentParameter(90, "Size", "sm");
					__builder.AddComponentParameter(91, "Endeavor", RuntimeHelpers.TypeCheck(Endeavor));
					__builder.AddComponentParameter(92, "Disabled", RuntimeHelpers.TypeCheck(Busy || s.IsValidating));
					__builder.AddComponentParameter(93, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string id) => UseDeck(s, id))));
					__builder.CloseComponent();
					if (!Endeavor)
					{
						__builder.OpenComponent<PreconPicker>(94);
						__builder.AddComponentParameter(95, "Size", "sm");
						__builder.AddComponentParameter(96, "Disabled", RuntimeHelpers.TypeCheck(Busy || s.IsValidating));
						__builder.AddComponentParameter(97, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string id) => UseDeck(s, id))));
						__builder.CloseComponent();
					}
					if (_seats.Count > Math.Max(1, MinSeats - 1))
					{
						__builder.OpenComponent<Button>(98);
						__builder.AddComponentParameter(99, "Size", "sm");
						__builder.AddComponentParameter(100, "Weight", "quiet");
						__builder.AddComponentParameter(101, "Disabled", RuntimeHelpers.TypeCheck(Busy));
						__builder.AddComponentParameter(102, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Remove(s))));
						__builder.AddAttribute(103, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(104, "Remove");
						}));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
					if (Recents.Decks.Count > 0)
					{
						__builder.OpenElement(105, "div");
						__builder.AddAttribute(106, "class", "hand-seat__recent");
						__builder.AddMarkupContent(107, "<span class=\"t-tiny t-ink-3\">Recent</span>");
						foreach (RecentDecksService.RecentDeck deck in Recents.Decks)
						{
							RecentDecksService.RecentDeck rd = deck;
							__builder.OpenComponent<Button>(108);
							__builder.AddComponentParameter(109, "Size", "sm");
							__builder.AddComponentParameter(110, "Weight", "quiet");
							__builder.AddComponentParameter(111, "Disabled", RuntimeHelpers.TypeCheck(Busy || s.IsValidating));
							__builder.AddComponentParameter(112, "Title", RuntimeHelpers.TypeCheck(rd.Name + (string.IsNullOrEmpty(rd.Aspect) ? "" : (" · " + rd.Aspect))));
							__builder.AddComponentParameter(113, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => UseDeck(s, rd.Id.ToString()))));
							__builder.AddAttribute(114, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
							{
								renderTreeBuilder.AddContent(115, rd.Label);
							}));
							__builder.CloseComponent();
						}
						__builder.CloseElement();
					}
					if (!string.IsNullOrEmpty(s.Error))
					{
						__builder.OpenElement(116, "p");
						__builder.AddAttribute(117, "class", "t-small t-danger hand-seat__error");
						__builder.AddContent(118, s.Error);
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
			}
		}
		if (Mode == PlayMode.Online)
		{
			for (int num = 0; num < Friends; num++)
			{
				__builder.OpenElement(119, "div");
				__builder.AddAttribute(120, "class", "hand-seat is-friend");
				__builder.OpenElement(121, "div");
				__builder.AddAttribute(122, "class", "hand-seat__who");
				__builder.OpenElement(123, "b");
				__builder.AddAttribute(124, "class", "hand-seat__hero");
				__builder.AddContent(125, "Friend ");
				__builder.AddContent(126, num + 1);
				__builder.CloseElement();
				__builder.AddMarkupContent(127, "\n                    ");
				__builder.AddMarkupContent(128, "<span class=\"t-small t-ink-3\">Joins with the table code and picks their own hero</span>");
				__builder.CloseElement();
				if (Friends > 1)
				{
					__builder.OpenElement(129, "div");
					__builder.AddAttribute(130, "class", "hand-seat__acts");
					__builder.OpenComponent<Button>(131);
					__builder.AddComponentParameter(132, "Size", "sm");
					__builder.AddComponentParameter(133, "Weight", "quiet");
					__builder.AddComponentParameter(134, "Disabled", RuntimeHelpers.TypeCheck(Busy));
					__builder.AddComponentParameter(135, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)RemoveFriend)));
					__builder.AddAttribute(136, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(137, "Remove");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
		}
		if (Mode == PlayMode.MultiHanded && _seats.Count > 0)
		{
			__builder.OpenElement(138, "label");
			__builder.AddAttribute(139, "class", "field hands__first");
			__builder.AddMarkupContent(140, "<span class=\"t-label\">First player</span>\n            ");
			__builder.OpenElement(141, "select");
			__builder.AddAttribute(142, "class", "field__input");
			__builder.AddAttribute(143, "value", _firstPlayer);
			__builder.AddAttribute(144, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)FirstPlayerPicked));
			__builder.AddAttribute(145, "disabled", Busy);
			__builder.OpenElement(146, "option");
			__builder.AddAttribute(147, "value", "1");
			__builder.AddContent(148, "Hero 1 (your deck)");
			__builder.CloseElement();
			for (int num2 = 0; num2 < _seats.Count; num2++)
			{
				int num3 = num2 + 2;
				string heroName = _seats[num2].HeroName;
				__builder.OpenElement(149, "option");
				__builder.AddAttribute(150, "value", num3);
				__builder.AddContent(151, string.IsNullOrEmpty(heroName) ? $"Hero {num3}" : $"Hero {num3} · {heroName}");
				__builder.CloseElement();
			}
			__builder.OpenElement(152, "option");
			__builder.AddAttribute(153, "value", "0");
			__builder.AddContent(154, "Random");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (Mode != PlayMode.Solo)
		{
			__builder.OpenElement(155, "div");
			__builder.AddAttribute(156, "class", "hands__foot");
			if (Mode == PlayMode.MultiHanded && _seats.Count < MaxSeats - 1)
			{
				__builder.OpenComponent<Button>(157);
				__builder.AddComponentParameter(158, "Size", "sm");
				__builder.AddComponentParameter(159, "Weight", "quiet");
				__builder.AddComponentParameter(160, "Disabled", RuntimeHelpers.TypeCheck(Busy));
				__builder.AddComponentParameter(161, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Add)));
				__builder.AddAttribute(162, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(163, "+ Add a hero");
				}));
				__builder.CloseComponent();
			}
			if (Mode == PlayMode.Online && Friends < MaxSeats - 1)
			{
				__builder.OpenComponent<Button>(164);
				__builder.AddComponentParameter(165, "Size", "sm");
				__builder.AddComponentParameter(166, "Weight", "quiet");
				__builder.AddComponentParameter(167, "Disabled", RuntimeHelpers.TypeCheck(Busy));
				__builder.AddComponentParameter(168, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)AddFriend)));
				__builder.AddAttribute(169, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(170, "+ Invite another friend");
				}));
				__builder.CloseComponent();
			}
			__builder.OpenElement(171, "span");
			__builder.AddAttribute(172, "class", "t-tiny t-ink-3");
			__builder.AddContent(173, HeroCount);
			__builder.AddContent(174, " heroes: villain health, threat and encounter cards scale with the number of heroes.");
			__builder.CloseElement();
			__builder.CloseElement();
			string blocking = Blocking;
			if (blocking != null)
			{
				__builder.OpenElement(175, "p");
				__builder.AddAttribute(176, "class", "t-small t-ink-3 hands__block");
				__builder.AddContent(177, blocking);
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		if (Friends > 0 && OffersOnline)
		{
			Mode = PlayMode.Online;
		}
		else if (!OffersSolo)
		{
			Mode = PlayMode.MultiHanded;
			while (_seats.Count < MinSeats - 1)
			{
				_seats.Add(new Seat());
			}
			_lastBlocking = null;
			await Publish();
		}
		try
		{
			await Recents.LoadAsync();
		}
		catch
		{
		}
	}

	private async Task SetMode(PlayMode mode)
	{
		Mode = mode;
		if (mode != PlayMode.MultiHanded)
		{
			_seats.Clear();
		}
		else if (_seats.Count == 0)
		{
			_seats.Add(new Seat());
		}
		await FriendsChanged.InvokeAsync((mode == PlayMode.Online) ? Math.Max(1, Friends) : 0);
		await Publish();
	}

	private Task AddFriend()
	{
		return FriendsChanged.InvokeAsync(Math.Min(MaxSeats - 1, Friends + 1));
	}

	private Task RemoveFriend()
	{
		return FriendsChanged.InvokeAsync(Math.Max(1, Friends - 1));
	}

	private Task Add()
	{
		if (_seats.Count < MaxSeats - 1)
		{
			_seats.Add(new Seat());
		}
		return Publish();
	}

	private Task Remove(Seat s)
	{
		s.Pending?.Cancel();
		int num = _seats.IndexOf(s) + 2;
		if (_firstPlayer == num)
		{
			_firstPlayer = 1;
		}
		else if (_firstPlayer > num)
		{
			_firstPlayer--;
		}
		_seats.Remove(s);
		if (_seats.Count == 0 && OffersSolo)
		{
			Mode = PlayMode.Solo;
		}
		return Publish();
	}

	private Task Change(Seat s)
	{
		s.DeckId = null;
		s.HeroName = null;
		s.Aspect = null;
		s.DeckName = null;
		s.Error = null;
		s.Input = "";
		return Publish();
	}

	private async Task Typed(Seat s, ChangeEventArgs e)
	{
		s.Input = e.Value?.ToString() ?? string.Empty;
		s.Error = null;
		s.Pending?.Cancel();
		if (!MarvelCdbDeckInput.TryExtractDeckId(s.Input, out var _))
		{
			await Publish();
			return;
		}
		CancellationTokenSource cancellationTokenSource = (s.Pending = new CancellationTokenSource());
		CancellationTokenSource cancellationTokenSource3 = cancellationTokenSource;
		try
		{
			await Task.Delay(500, cancellationTokenSource3.Token);
		}
		catch (OperationCanceledException)
		{
			return;
		}
		await Validate(s);
	}

	private Task KeyUp(KeyboardEventArgs e, Seat s)
	{
		if (!(e.Key == "Enter"))
		{
			return Task.CompletedTask;
		}
		return Validate(s);
	}

	private Task UseDeck(Seat s, string deckId)
	{
		s.Pending?.Cancel();
		s.Input = deckId;
		return Validate(s);
	}

	private async Task Validate(Seat s)
	{
		if (string.IsNullOrWhiteSpace(s.Input))
		{
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(s.Input, out var deckId))
		{
			s.Error = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";
			await Publish();
			return;
		}
		s.IsValidating = true;
		s.Error = null;
		await Publish();
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", new ValidateRequest
			{
				DeckId = deckId
			});
			ValidateResponse validateResponse = ((!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<ValidateResponse>()));
			ValidateResponse validateResponse2 = validateResponse;
			if (!_seats.Contains(s))
			{
				return;
			}
			if (validateResponse2 != null && validateResponse2.IsValid && !string.IsNullOrEmpty(validateResponse2.HeroName))
			{
				s.DeckId = deckId;
				s.HeroName = validateResponse2.HeroName;
				s.Aspect = validateResponse2.Aspect;
				s.DeckName = validateResponse2.DeckName;
				s.Input = "";
				try
				{
					await Recents.RememberAsync(deckId, validateResponse2.HeroName, validateResponse2.Aspect, validateResponse2.Aspect2, validateResponse2.DeckName);
				}
				catch
				{
				}
			}
			else
			{
				s.Error = validateResponse2?.Error ?? validateResponse2?.Errors?.FirstOrDefault() ?? "That deck could not be loaded.";
			}
		}
		catch (Exception ex)
		{
			s.Error = "Error: " + ex.Message;
		}
		finally
		{
			s.IsValidating = false;
		}
		await Publish();
	}

	private Task FirstPlayerPicked(ChangeEventArgs e)
	{
		_firstPlayer = ((!int.TryParse(e.Value?.ToString(), out var result)) ? 1 : result);
		return Publish();
	}

	private async Task Publish()
	{
		if (_firstPlayer > _seats.Count + 1 || Mode != PlayMode.MultiHanded)
		{
			_firstPlayer = 1;
		}
		int first = _firstPlayer;
		await SeatsChanged.InvokeAsync((Mode != PlayMode.MultiHanded) ? new List<SeatSetup>() : (from s in _seats
			where s.IsReady
			select new SeatSetup
			{
				HeroId = s.HeroName,
				Aspect = s.Aspect,
				DeckId = s.DeckId,
				FirstPlayerSeat = first
			}).ToList());
		string blocking = Blocking;
		if (blocking != _lastBlocking)
		{
			_lastBlocking = blocking;
			await BlockingChanged.InvokeAsync(blocking);
		}
		StateHasChanged();
	}
}
