using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using __Blazor.MarvelChampions.Web.Client.Components.Game.V2.BeatTheatre;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class BeatTheatre : ComponentBase, IDisposable
{
	private GameStateSnapshot? _seen;

	private GameStateSnapshot? _target;

	private long _lastSeq = -1L;

	private readonly Queue<BeatDto> _queue = new Queue<BeatDto>();

	private bool _playing;

	private readonly BeatPlayback _view = new BeatPlayback();

	private GameStateSnapshot? _front;

	private GameStateSnapshot? _back;

	private List<BeatChangeDto> _pending = new List<BeatChangeDto>();

	private CancellationTokenSource? _skip;

	private double _pace = 1.0;

	[Parameter]
	public GameStateSnapshot? State { get; set; }

	[Parameter]
	public RenderFragment<GameStateSnapshot?> ChildContent { get; set; }

	private GameStateSnapshot? Shown
	{
		get
		{
			if (!_playing)
			{
				return State;
			}
			return _front;
		}
	}

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		TypeInference.CreateCascadingValue_0(__builder, 0, 1, _view, 2, (RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(3, ChildContent(Shown));
		});
		if (_playing)
		{
			__builder.OpenElement(4, "div");
			__builder.AddAttribute(5, "class", "beats-catch");
			__builder.AddAttribute(6, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)Skip));
			__builder.CloseElement();
		}
	}

	protected override void OnParametersSet()
	{
		if (State == null || State == _target)
		{
			return;
		}
		GameStateSnapshot seen = _seen;
		_target = State;
		if (_lastSeq < 0 || seen == null || seen.GameId != State.GameId)
		{
			_lastSeq = ((State.Beats.Count > 0) ? State.Beats.Max((BeatDto b) => b.Seq) : 0);
			_seen = State;
			return;
		}
		List<BeatDto> list = (from b in State.Beats
			where b.Seq > _lastSeq
			orderby b.Seq
			select b).ToList();
		if (list.Count > 0)
		{
			_lastSeq = list[list.Count - 1].Seq;
		}
		bool flag = false;
		foreach (BeatDto item in list)
		{
			flag |= Playable(item);
			if (flag && (item.Changes.Count > 0 || item.Reveal != null))
			{
				_queue.Enqueue(item);
			}
		}
		if (_pace <= 0.0)
		{
			_queue.Clear();
		}
		if (_playing && _queue.Count > 8)
		{
			_pace = Math.Min(_pace, 0.5);
		}
		if (!_playing && _queue.Count > 0)
		{
			_front = Clone(seen);
			_back = Clone(seen);
			_pending = new List<BeatChangeDto>();
			_playing = _front != null && _back != null;
			if (_playing)
			{
				PlayAsync();
			}
			else
			{
				_queue.Clear();
			}
		}
		if (!_playing)
		{
			_seen = State;
		}
	}

	private static bool Playable(BeatDto b)
	{
		if (b.VillainPhase || b.Reveal != null)
		{
			if (b.Changes.Count <= 0)
			{
				return b.Reveal != null;
			}
			return true;
		}
		return false;
	}

	private async Task PlayAsync()
	{
		_pace = await ReadPace();
		_skip = new CancellationTokenSource();
		_view.Active = _pace > 0.0;
		_view.Skip = Skip;
		CancellationToken token = _skip.Token;
		try
		{
			try
			{
				if (_pace <= 0.0)
				{
					goto end_IL_014d;
				}
				while (_queue.Count > 0 && !token.IsCancellationRequested)
				{
					BeatDto beat = _queue.Dequeue();
					if (!string.IsNullOrWhiteSpace(beat.Caption))
					{
						_view.Caption = beat.Caption;
					}
					BeatRevealDto reveal = beat.Reveal;
					if (reveal != null && reveal.Kind == "boost-deal")
					{
						_view.Eyebrow = reveal.Name + " activates";
						_view.Title = $"{reveal.Name} is dealt {reveal.Total} boost card{((reveal.Total == 1) ? "" : "s")}";
						_view.WhoArt = reveal.ImageUrl;
						_view.Cards = (from num3 in Enumerable.Range(0, reveal.Total)
							select new PanelCard
							{
								Key = "boost:" + num3,
								Tag = $"Boost {num3 + 1}"
							}).ToList();
						await Show(520, token);
					}
					else
					{
						BeatRevealDto boost = beat.Reveal;
						if (boost != null && boost.Kind == "boost")
						{
							if (_view.Cards.Count != Math.Max(boost.Total, boost.Index + 1) || !_view.Cards.All((PanelCard c) => c.Key.StartsWith("boost:")))
							{
								_view.Cards = (from num3 in Enumerable.Range(0, Math.Max(boost.Total, boost.Index + 1))
									select new PanelCard
									{
										Key = "boost:" + num3,
										Tag = $"Boost {num3 + 1}"
									}).ToList();
							}
							foreach (PanelCard card in _view.Cards)
							{
								card.Now = false;
								if (card.AbilityState == "live")
								{
									card.AbilityState = "done";
								}
							}
							PanelCard slot = _view.Cards[boost.Index];
							slot.Now = true;
							await Show(260, token);
							slot.Art = boost.ImageUrl;
							slot.Name = boost.Name;
							slot.Wide = CardShape.IsWide(boost.Type);
							slot.Icons = boost.BoostIcons;
							slot.Ability = boost.AbilityText;
							slot.FaceUp = true;
							await Show(460, token);
							for (int i = 0; i < boost.BoostIcons; i++)
							{
								slot.Lit = i + 1;
								await Show(260, token);
							}
							if (slot.Ability != null)
							{
								slot.AbilityState = "live";
								await Show(380, token);
							}
						}
						else
						{
							BeatRevealDto brought = beat.Reveal;
							if (brought != null && brought.Kind == "brought-in")
							{
								if (!_view.Cards.Any((PanelCard c) => c.Key == "enc:" + brought.SourceId))
								{
									_view.Eyebrow = "Encounter card";
									_view.Title = brought.Source ?? brought.Name;
									_view.WhoArt = null;
									_view.Cards = new List<PanelCard>
									{
										new PanelCard
										{
											Key = "enc:" + brought.SourceId,
											Tag = "Encounter",
											Art = brought.SourceImageUrl,
											Name = (brought.Source ?? ""),
											FaceUp = true
										}
									};
								}
								foreach (PanelCard card2 in _view.Cards)
								{
									card2.Now = false;
								}
								PanelCard slot = new PanelCard
								{
									Key = "enc:" + brought.CardId,
									Tag = "Revealed by " + brought.Source,
									Wide = CardShape.IsWide(brought.Type),
									Now = true
								};
								_view.Cards.Add(slot);
								await Show(380, token);
								slot.Art = brought.ImageUrl;
								slot.Name = brought.Name;
								slot.FaceUp = true;
								await Show(460, token);
							}
							else
							{
								BeatRevealDto r = beat.Reveal;
								if (r != null)
								{
									_view.Eyebrow = "Encounter card";
									_view.Title = r.Name;
									_view.WhoArt = null;
									PanelCard slot = new PanelCard
									{
										Key = "enc:" + r.CardId,
										Tag = "Encounter",
										Wide = CardShape.IsWide(r.Type),
										Now = true
									};
									_view.Cards = new List<PanelCard> { slot };
									await Show(380, token);
									slot.Art = r.ImageUrl;
									slot.Name = r.Name;
									slot.FaceUp = true;
									await Show(460, token);
								}
							}
						}
					}
					foreach (BeatChangeDto change in beat.Changes)
					{
						int i = Math.Abs(change.Delta);
						int ticks = Math.Min(i, 6);
						int sign = Math.Sign(change.Delta);
						for (int t = 0; t < ticks; t++)
						{
							int num2 = i / ticks + ((t < i % ticks) ? 1 : 0);
							Tick(new BeatChangeDto
							{
								CardId = change.CardId,
								Kind = change.Kind,
								Delta = sign * num2
							});
							await Mark(change);
							await Show(190, token);
						}
					}
					await Show((beat.Reveal != null) ? 600 : 420, token);
				}
				goto end_IL_010d;
				end_IL_014d:;
			}
			catch (TaskCanceledException)
			{
				goto end_IL_010d;
			}
			end_IL_010d:;
		}
		finally
		{
			_queue.Clear();
			_playing = false;
			_view.Active = false;
			_view.Cards = new List<PanelCard>();
			BeatPlayback view = _view;
			BeatPlayback view2 = _view;
			string text = (_view.Title = "");
			string caption = (view2.Eyebrow = text);
			view.Caption = caption;
			_view.WhoArt = null;
			_front = (_back = null);
			_seen = _target;
			await InvokeAsync((Action)StateHasChanged);
		}
	}

	private async Task Show(int ms, CancellationToken token)
	{
		await InvokeAsync((Action)StateHasChanged);
		await Task.Delay((int)((double)ms * _pace), token);
	}

	private void Skip()
	{
		_skip?.Cancel();
	}

	private async Task Mark(BeatChangeDto change)
	{
		PlayerStateDto playerStateDto = _front?.Players.Values.FirstOrDefault((PlayerStateDto p) => p.IdentityUniqueId == change.CardId);
		string text = ((playerStateDto != null) ? ("identity:" + playerStateDto.PlayerId) : change.CardId.ToString());
		try
		{
			await JS.InvokeVoidAsync("mcBeats.mark", text, (int)(900.0 * Math.Max(_pace, 0.5)));
		}
		catch
		{
		}
	}

	public void Dispose()
	{
		_skip?.Cancel();
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			_pace = await ReadPace();
		}
	}

	private void Tick(BeatChangeDto change)
	{
		foreach (BeatChangeDto item in _pending)
		{
			Apply(_back, item);
		}
		Apply(_back, change);
		_pending = new List<BeatChangeDto> { change };
		GameStateSnapshot back = _back;
		GameStateSnapshot front = _front;
		_front = back;
		_back = front;
	}

	private static void Apply(GameStateSnapshot s, BeatChangeDto c)
	{
		if (c.Kind == "threat")
		{
			foreach (SchemeStateDto item in s.MainSchemes.Concat(s.SideSchemes).Concat(s.GameAreas.SelectMany((GameAreaDto a) => a.MainSchemes.Concat(a.SideSchemes))))
			{
				if (item.UniqueId == c.CardId)
				{
					item.Threat = Math.Max(0, item.Threat + c.Delta);
				}
			}
			return;
		}
		foreach (VillainStateDto item2 in from v in s.AdditionalVillains.Prepend(s.Villain).Concat(s.GameAreas.Select((GameAreaDto a) => a.Villain))
			where v != null
			select v)
		{
			if (item2.UniqueId == c.CardId)
			{
				item2.Health = Math.Max(0, item2.Health + c.Delta);
			}
		}
		foreach (MinionStateDto minion in s.Minions)
		{
			if (minion.UniqueId == c.CardId)
			{
				minion.Health = Math.Max(0, minion.Health + c.Delta);
			}
		}
		foreach (PlayerStateDto value in s.Players.Values)
		{
			if (value.IdentityUniqueId == c.CardId)
			{
				value.Health = Math.Max(0, value.Health + c.Delta);
			}
			foreach (CardDto ally in value.Allies)
			{
				if (ally.UniqueId == c.CardId)
				{
					int? health = ally.Health;
					if (health.HasValue)
					{
						int valueOrDefault = health.GetValueOrDefault();
						ally.Health = Math.Max(0, valueOrDefault + c.Delta);
					}
				}
			}
		}
	}

	private static GameStateSnapshot? Clone(GameStateSnapshot s)
	{
		try
		{
			return JsonSerializer.Deserialize<GameStateSnapshot>(JsonSerializer.SerializeToUtf8Bytes(s));
		}
		catch
		{
			return null;
		}
	}

	private async Task<double> ReadPace()
	{
		try
		{
			return await JSRuntimeExtensions.InvokeAsync<string>(JS, "mcBeats.pace", Array.Empty<object>()) switch
			{
				"slow" => 1.6,
				"fast" => 0.5,
				"instant" => 0.0,
				_ => 1.0,
			};
		}
		catch
		{
			return 1.0;
		}
	}
}
