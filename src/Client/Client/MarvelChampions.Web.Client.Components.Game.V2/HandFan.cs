using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class HandFan : ComponentBase, IDisposable
{
	private Guid? _open;

	private static readonly Dictionary<Guid, int> _rank = new Dictionary<Guid, int>();

	private Guid? _dragging;

	private Guid? _dropOn;

	private ElementReference _root;

	private DotNetObjectReference<HandFan>? _self;

	[Parameter]
	public List<CardDto> Cards { get; set; } = new List<CardDto>();

	[CascadingParameter(Name = "Responders")]
	public HashSet<Guid>? Responders { get; set; }

	[Parameter]
	public bool Enabled { get; set; } = true;

	[Parameter]
	public bool Resting { get; set; }

	[Parameter]
	public HandPick? Pick { get; set; }

	[Parameter]
	public RenderFragment? Strip { get; set; }

	[Parameter]
	public bool EventsOnly { get; set; }

	[Parameter]
	public List<ResourceAbilityDto> Abilities { get; set; } = new List<ResourceAbilityDto>();

	[Parameter]
	public EventCallback<CardDto> OnPlay { get; set; }

	[Parameter]
	public EventCallback<CardDto> OnUseAbility { get; set; }

	[Parameter]
	public EventCallback<CardDto> OnBlocked { get; set; }

	private bool CanArrange
	{
		get
		{
			if (Pick == null)
			{
				return Cards.Count > 1;
			}
			return false;
		}
	}

	private int InHand => Cards.Count((CardDto c) => !c.IsPhantom);

	private List<ResourceCount> CanPay => ResourceTally.Of(Cards.Where((CardDto c) => !c.IsPhantom), Abilities.Where((ResourceAbilityDto a) => a.Available && !a.OverpayOnly));

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "hand " + ((Pick != null) ? "hand--picking" : "") + " " + ((Resting && Pick == null) ? "hand--resting" : ""));
		__builder.AddAttribute(2, "style", AsideBudget());
		__builder.AddElementReferenceCapture(3, (ElementReference __value) =>
		{
			_root = __value;
		});
		if (Cards.Count == 0)
		{
			__builder.AddMarkupContent(4, "<span class=\"hand__empty t-small\">No cards in hand</span>");
		}
		else
		{
			HandPick pick = Pick;
			if (pick != null)
			{
				if (Strip != null)
				{
					__builder.OpenElement(5, "div");
					__builder.AddAttribute(6, "class", "hand__strip");
					__builder.AddContent(7, Strip);
					__builder.CloseElement();
				}
				CardDto cardDto = Cards.FirstOrDefault((CardDto cardDto3) => pick.Subject == cardDto3.UniqueId);
				if (cardDto != null || pick.Pool.Count > 0)
				{
					__builder.OpenElement(8, "div");
					__builder.AddAttribute(9, "class", "hand__aside");
					if (cardDto != null)
					{
						CardDto cardDto2 = cardDto;
						__builder.OpenElement(10, "div");
						__builder.AddAttribute(11, "class", "hand__subject");
						__builder.AddMarkupContent(12, "<div class=\"hand__poollabel t-label\">Playing</div>\n                        ");
						__builder.OpenComponent<Card>(13);
						__builder.AddComponentParameter(14, "Art", RuntimeHelpers.TypeCheck(cardDto2.ImageUrl));
						__builder.AddComponentParameter(15, "Name", RuntimeHelpers.TypeCheck(cardDto2.Name));
						__builder.AddComponentParameter(16, "Size", "mini");
						__builder.AddComponentParameter(17, "ShowName", RuntimeHelpers.TypeCheck(value: true));
						__builder.AddComponentParameter(18, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(cardDto2.Type)));
						__builder.AddComponentParameter(19, "AriaLabel", RuntimeHelpers.TypeCheck(cardDto2.Name + ", the card you are paying for"));
						__builder.AddComponentParameter(20, "Class", "hand__subjectcard");
						__builder.CloseComponent();
						__builder.CloseElement();
					}
					foreach (IGrouping<string, SpendableSource> item3 in from p in pick.Pool
						group p by p.Group)
					{
						__builder.OpenElement(21, "div");
						__builder.AddAttribute(22, "class", "hand__pool " + ((item3.Key == null) ? "" : "hand__pool--ally"));
						__builder.OpenElement(23, "div");
						__builder.AddAttribute(24, "class", "hand__poollabel t-label");
						__builder.AddContent(25, item3.Key ?? "Also spendable");
						__builder.CloseElement();
						__builder.AddMarkupContent(26, "\n                ");
						__builder.OpenElement(27, "div");
						__builder.AddAttribute(28, "class", "hand__poollist");
						foreach (SpendableSource item4 in item3)
						{
							SpendableSource s = item4;
							__builder.OpenComponent<Card>(29);
							__builder.AddComponentParameter(30, "Art", RuntimeHelpers.TypeCheck(s.ImageUrl));
							__builder.AddComponentParameter(31, "Name", RuntimeHelpers.TypeCheck(s.Name));
							__builder.AddComponentParameter(32, "Size", "mini");
							__builder.AddComponentParameter(33, "ShowName", RuntimeHelpers.TypeCheck(value: true));
							__builder.AddComponentParameter(34, "AriaLabel", RuntimeHelpers.TypeCheck(s.Name + ", " + s.Detail));
							__builder.AddComponentParameter(35, "Targetable", RuntimeHelpers.TypeCheck(s.Usable && !s.Picked));
							__builder.AddComponentParameter(36, "Targeted", RuntimeHelpers.TypeCheck(s.Picked));
							__builder.AddComponentParameter(37, "Dimmed", RuntimeHelpers.TypeCheck(!s.Usable && !s.Picked));
							__builder.AddComponentParameter(38, "Grabbable", RuntimeHelpers.TypeCheck(s.Usable || s.Picked));
							__builder.AddComponentParameter(39, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (s.Usable || s.Picked) ? EventCallback.Factory.Create(this, () => pick.TogglePool.InvokeAsync(s)) : default(EventCallback))));
							__builder.AddAttribute(40, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
							{
								renderTreeBuilder3.OpenElement(41, "span");
								renderTreeBuilder3.AddAttribute(42, "class", "hand__worth " + (s.Boosted ? "is-boosted" : ""));
								renderTreeBuilder3.AddContent(43, s.Worth);
								renderTreeBuilder3.CloseElement();
							}));
							__builder.CloseComponent();
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				foreach (var item5 in (from cardDto3 in Arranged(Cards)
					where pick.Subject != cardDto3.UniqueId
					select cardDto3).Select((CardDto item3, int i) => (c: item3, i: i)))
				{
					CardDto c = item5.c;
					int item = item5.i;
					bool flag = pick.Picked(c);
					bool flag2 = pick.Live(c);
					__builder.OpenElement(44, "div");
					__builder.AddAttribute(45, "data-uid", c.UniqueId);
					__builder.AddAttribute(46, "class", "hand__card " + (c.IsPhantom ? "is-phantom" : ""));
					__builder.AddAttribute(47, "style", Fan(item));
					__builder.SetKey(c.UniqueId);
					__builder.OpenComponent<Card>(48);
					__builder.AddComponentParameter(49, "Art", RuntimeHelpers.TypeCheck(c.ImageUrl));
					__builder.AddComponentParameter(50, "Name", RuntimeHelpers.TypeCheck(c.Name));
					__builder.AddComponentParameter(51, "Size", "hand");
					__builder.AddComponentParameter(52, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(c.Type)));
					__builder.AddComponentParameter(53, "AriaLabel", RuntimeHelpers.TypeCheck(pick.Label(c)));
					__builder.AddComponentParameter(54, "Targetable", RuntimeHelpers.TypeCheck(flag2 && !flag));
					__builder.AddComponentParameter(55, "Targeted", RuntimeHelpers.TypeCheck(flag));
					__builder.AddComponentParameter(56, "Dimmed", RuntimeHelpers.TypeCheck(!flag2));
					__builder.AddComponentParameter(57, "Grabbable", RuntimeHelpers.TypeCheck(value: true));
					RenderTreeBuilder renderTreeBuilder = __builder;
					EventCallbackFactory factory = EventCallback.Factory;
					HandFan receiver = this;
					EventCallback callback;
					if (flag2)
					{
						callback = EventCallback.Factory.Create(this, () => pick.Toggle.InvokeAsync(c));
					}
					else
					{
						callback = ((pick.Why(c) != null) ? EventCallback.Factory.Create(this, () => pick.OnBlocked.InvokeAsync(c)) : default(EventCallback));
					}
					renderTreeBuilder.AddComponentParameter(58, "OnClick", RuntimeHelpers.TypeCheck(factory.Create(receiver, callback)));
					__builder.AddAttribute(59, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						int? num = pick.Worth(c);
						if (num.HasValue)
						{
							int valueOrDefault = num.GetValueOrDefault();
							renderTreeBuilder3.OpenElement(60, "span");
							renderTreeBuilder3.AddAttribute(61, "class", "hand__worth " + (pick.Boosted(c) ? "is-boosted" : ""));
							renderTreeBuilder3.AddContent(62, valueOrDefault);
							renderTreeBuilder3.CloseElement();
						}
					}));
					__builder.AddAttribute(63, "Foot", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.OpenElement(64, "span");
						renderTreeBuilder3.AddAttribute(65, "class", "hand__cost");
						renderTreeBuilder3.AddContent(66, c.Cost?.ToString() ?? "-");
						renderTreeBuilder3.CloseElement();
						string text = Symbol(c);
						if (text != null)
						{
							renderTreeBuilder3.OpenElement(67, "span");
							renderTreeBuilder3.AddAttribute(68, "class", "hand__res");
							renderTreeBuilder3.AddAttribute(69, "style", "color:" + ResColour(text));
							renderTreeBuilder3.OpenComponent<Glyph>(70);
							renderTreeBuilder3.AddComponentParameter(71, "Name", RuntimeHelpers.TypeCheck("res-" + text));
							renderTreeBuilder3.AddComponentParameter(72, "Size", RuntimeHelpers.TypeCheck(12));
							renderTreeBuilder3.AddComponentParameter(73, "Title", RuntimeHelpers.TypeCheck(text + " resource"));
							renderTreeBuilder3.CloseComponent();
							renderTreeBuilder3.CloseElement();
						}
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				if (Strip == null)
				{
					__builder.OpenElement(74, "div");
					__builder.AddAttribute(75, "class", "hand__ask");
					List<ResourceCount> spent = pick.Spent;
					if (spent != null)
					{
						__builder.OpenComponent<ResourceChips>(76);
						__builder.AddComponentParameter(77, "Items", RuntimeHelpers.TypeCheck(spent));
						__builder.AddComponentParameter(78, "Bonus", RuntimeHelpers.TypeCheck(pick.SpentBonus));
						__builder.AddComponentParameter(79, "Label", "Paying");
						__builder.CloseComponent();
					}
					if (!string.IsNullOrEmpty(pick.Tally))
					{
						__builder.OpenElement(80, "span");
						__builder.AddAttribute(81, "class", "hand__tally t-label");
						__builder.AddContent(82, pick.Tally);
						__builder.CloseElement();
					}
					string needs = pick.Needs;
					if (needs != null)
					{
						__builder.OpenElement(83, "span");
						__builder.AddAttribute(84, "class", "rchips__needs t-small " + (pick.NeedsMet ? "is-met" : ""));
						__builder.AddContent(85, needs);
						__builder.CloseElement();
					}
					__builder.OpenElement(86, "span");
					__builder.AddAttribute(87, "class", "hand__askacts");
					string backout = pick.CancelLabel;
					if (backout != null)
					{
						__builder.OpenComponent<Button>(88);
						__builder.AddComponentParameter(89, "Size", "sm");
						__builder.AddComponentParameter(90, "Title", RuntimeHelpers.TypeCheck(pick.CancelTitle));
						__builder.AddComponentParameter(91, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, pick.OnCancel)));
						__builder.AddAttribute(92, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
						{
							renderTreeBuilder3.AddContent(93, backout);
						}));
						__builder.CloseComponent();
					}
					__builder.OpenComponent<Button>(94);
					__builder.AddComponentParameter(95, "Size", "sm");
					__builder.AddComponentParameter(96, "Weight", "primary");
					__builder.AddComponentParameter(97, "Disabled", RuntimeHelpers.TypeCheck(!pick.CanConfirm));
					__builder.AddComponentParameter(98, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, pick.OnConfirm)));
					__builder.AddAttribute(99, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.AddContent(100, pick.ConfirmLabel);
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
					__builder.CloseElement();
				}
			}
			else
			{
				foreach (var item6 in Arranged(Cards).Select((CardDto item3, int i) => (c: item3, i: i)))
				{
					CardDto c2 = item6.c;
					int item2 = item6.i;
					bool flag3 = EventsOnly && c2.Type != "Event" && !c2.OnCall;
					bool playable = c2.CanPlay && Enabled && !flag3;
					bool usable = c2.CanUseAbility && Enabled;
					bool flag4 = (_open == c2.UniqueId) & playable & usable;
					__builder.OpenElement(101, "div");
					__builder.AddAttribute(102, "data-uid", c2.UniqueId);
					string[] array = new string[10]
					{
						"hand__card ",
						flag4 ? "is-open" : "",
						" ",
						c2.IsPhantom ? "is-phantom" : "",
						" ",
						null,
						null,
						null,
						null,
						null
					};
					HashSet<Guid>? responders = Responders;
					array[5] = ((responders != null && responders.Contains(c2.UniqueId)) ? "is-responder" : "");
					array[6] = " ";
					array[7] = ((_dragging == c2.UniqueId) ? "is-dragging" : "");
					array[8] = " ";
					Guid? dropOn = _dropOn;
					Guid uniqueId = c2.UniqueId;
					array[9] = ((dropOn.HasValue && dropOn.GetValueOrDefault() == uniqueId && _dragging != c2.UniqueId) ? "is-drop" : "");
					__builder.AddAttribute(103, "class", string.Concat(array));
					__builder.AddAttribute(104, "style", Fan(item2));
					__builder.AddAttribute(105, "draggable", CanArrange ? "true" : "false");
					__builder.AddAttribute(106, "title", CanArrange ? "Drag to rearrange" : null);
					__builder.AddAttribute(107, "ondragstart", EventCallback.Factory.Create<DragEventArgs>(this, () =>
					{
						if (CanArrange)
						{
							_dragging = c2.UniqueId;
						}
					}));
					__builder.AddAttribute(108, "ondragenter", EventCallback.Factory.Create<DragEventArgs>(this, () =>
					{
						Guid? dragging = _dragging;
						if (dragging.HasValue)
						{
							_dropOn = c2.UniqueId;
						}
					}));
					__builder.AddAttribute(109, "ondrop", EventCallback.Factory.Create<DragEventArgs>(this, () =>
					{
						Drop(c2.UniqueId);
					}));
					__builder.AddAttribute(110, "ondragend", EventCallback.Factory.Create<DragEventArgs>((object)this, (Action)EndDrag));
					__builder.SetKey(c2.UniqueId);
					__builder.OpenComponent<Card>(111);
					__builder.AddComponentParameter(112, "Art", RuntimeHelpers.TypeCheck(c2.ImageUrl));
					__builder.AddComponentParameter(113, "Name", RuntimeHelpers.TypeCheck(c2.Name));
					__builder.AddComponentParameter(114, "Size", "hand");
					__builder.AddComponentParameter(115, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(c2.Type)));
					__builder.AddComponentParameter(116, "AriaLabel", RuntimeHelpers.TypeCheck(Label(c2, playable | usable)));
					__builder.AddComponentParameter(117, "Dimmed", RuntimeHelpers.TypeCheck(!Resting && !playable && !usable));
					__builder.AddComponentParameter(118, "Grabbable", RuntimeHelpers.TypeCheck(value: true));
					RenderTreeBuilder renderTreeBuilder2 = __builder;
					EventCallbackFactory factory2 = EventCallback.Factory;
					HandFan receiver2 = this;
					EventCallback callback2;
					if (playable | usable)
					{
						callback2 = EventCallback.Factory.Create(this, () => Click(c2, playable, usable));
					}
					else
					{
						callback2 = ((Enabled && (flag3 || c2.CannotPlayReason != null)) ? EventCallback.Factory.Create(this, () => OnBlocked.InvokeAsync(c2)) : default(EventCallback));
					}
					renderTreeBuilder2.AddComponentParameter(119, "OnClick", RuntimeHelpers.TypeCheck(factory2.Create(receiver2, callback2)));
					__builder.AddAttribute(120, "Foot", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.OpenElement(121, "span");
						renderTreeBuilder3.AddAttribute(122, "class", "hand__cost");
						renderTreeBuilder3.AddContent(123, c2.Cost?.ToString() ?? "-");
						renderTreeBuilder3.CloseElement();
						string text = Symbol(c2);
						if (text != null)
						{
							renderTreeBuilder3.OpenElement(124, "span");
							renderTreeBuilder3.AddAttribute(125, "class", "hand__res");
							renderTreeBuilder3.AddAttribute(126, "style", "color:" + ResColour(text));
							renderTreeBuilder3.OpenComponent<Glyph>(127);
							renderTreeBuilder3.AddComponentParameter(128, "Name", RuntimeHelpers.TypeCheck("res-" + text));
							renderTreeBuilder3.AddComponentParameter(129, "Size", RuntimeHelpers.TypeCheck(12));
							renderTreeBuilder3.AddComponentParameter(130, "Title", RuntimeHelpers.TypeCheck(text + " resource"));
							renderTreeBuilder3.CloseComponent();
							renderTreeBuilder3.CloseElement();
						}
					}));
					__builder.CloseComponent();
					if (flag4)
					{
						__builder.OpenElement(131, "div");
						__builder.AddAttribute(132, "class", "hand__acts");
						__builder.OpenElement(133, "button");
						__builder.AddAttribute(134, "type", "button");
						__builder.AddAttribute(135, "class", "zone__act");
						__builder.AddAttribute(136, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Choose(c2, OnPlay)));
						__builder.AddContent(137, "Play");
						__builder.CloseElement();
						__builder.AddMarkupContent(138, "\n                        ");
						__builder.OpenElement(139, "button");
						__builder.AddAttribute(140, "type", "button");
						__builder.AddAttribute(141, "class", "zone__act");
						__builder.AddAttribute(142, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Choose(c2, OnUseAbility)));
						__builder.AddContent(143, "Use ability");
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.OpenElement(144, "div");
				__builder.AddAttribute(145, "class", "hand__meta");
				__builder.OpenElement(146, "div");
				__builder.AddAttribute(147, "class", "t-num t-num--lg");
				__builder.AddContent(148, InHand);
				__builder.CloseElement();
				__builder.AddMarkupContent(149, "\n            ");
				__builder.AddMarkupContent(150, "<div class=\"t-label\">in hand</div>\n            ");
				__builder.OpenComponent<ResourceChips>(151);
				__builder.AddComponentParameter(152, "Items", RuntimeHelpers.TypeCheck(CanPay));
				__builder.AddComponentParameter(153, "Class", "hand__res-sum");
				__builder.CloseComponent();
				if (Resting && Pick == null)
				{
					__builder.AddMarkupContent(154, "<div class=\"t-tiny t-ink-3\">not playable now</div>");
				}
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
	}

	private string? AsideBudget()
	{
		HandPick p = Pick;
		if (p == null)
		{
			return null;
		}
		int num = (Cards.Any((CardDto c) => p.Subject == c.UniqueId) ? 1 : 0) + p.Pool.Count;
		if (num <= 1)
		{
			return null;
		}
		string value = ((double)num * 0.78).ToString(CultureInfo.InvariantCulture);
		return $"--hand-aside-k: {value}; --hand-aside-w: {56 + 16 * (num - 1)}px;";
	}

	private static List<CardDto> Arranged(List<CardDto> cards)
	{
		return (from x in cards.Select((CardDto c, int i) => (c: c, i: i))
			orderby (!_rank.TryGetValue(x.c.UniqueId, out var value)) ? int.MaxValue : value, x.i
			select x.c).ToList();
	}

	private void Drop(Guid onto)
	{
		Guid? dragging = _dragging;
		if (dragging.HasValue)
		{
			Guid valueOrDefault = dragging.GetValueOrDefault();
			Move(valueOrDefault, onto);
		}
		EndDrag();
	}

	private void Move(Guid moving, Guid onto)
	{
		if (moving == onto)
		{
			return;
		}
		List<Guid> list = (from c in Arranged(Cards)
			select c.UniqueId).ToList();
		int num = list.IndexOf(moving);
		int num2 = list.IndexOf(onto);
		if (num >= 0 && num2 >= 0)
		{
			list.RemoveAt(num);
			list.Insert(num2, moving);
			for (int num3 = 0; num3 < list.Count; num3++)
			{
				_rank[list[num3]] = num3;
			}
		}
	}

	private void EndDrag()
	{
		_dragging = null;
		_dropOn = null;
	}

	[JSInvokable]
	public void HandDrop(string moving, string onto)
	{
		if (CanArrange && Guid.TryParse(moving, out var result) && Guid.TryParse(onto, out var result2))
		{
			Move(result, result2);
			StateHasChanged();
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (!firstRender)
		{
			return;
		}
		_self = DotNetObjectReference.Create(this);
		try
		{
			await JS.InvokeVoidAsync("mcHandDrag.attach", _root, _self);
		}
		catch (JSException)
		{
		}
	}

	public void Dispose()
	{
		_self?.Dispose();
	}

	private Task Click(CardDto c, bool playable, bool usable)
	{
		if (playable & usable)
		{
			_open = ((_open == c.UniqueId) ? ((Guid?)null) : new Guid?(c.UniqueId));
			return Task.CompletedTask;
		}
		if (!playable)
		{
			return OnUseAbility.InvokeAsync(c);
		}
		return OnPlay.InvokeAsync(c);
	}

	private Task Choose(CardDto c, EventCallback<CardDto> route)
	{
		_open = null;
		return route.InvokeAsync(c);
	}

	private string Fan(int i)
	{
		int count = Cards.Count;
		if (count <= 1)
		{
			return "";
		}
		double num = ((double)i - (double)(count - 1) / 2.0) / Math.Max(1.0, (double)(count - 1) / 2.0);
		double value = Math.Round(num * 5.0, 2);
		double value2 = Math.Round(Math.Abs(num) * Math.Abs(num) * 9.0, 1);
		return $"transform:rotate({value}deg) translateY({value2}px)";
	}

	private static string? Symbol(CardDto c)
	{
		string text = c.Resources?.FirstOrDefault((CardResourceDto x) => x.Amount > 0)?.Symbol?.ToLowerInvariant();
		bool flag;
		switch (text)
		{
		case "physical":
		case "mental":
		case "energy":
		case "wild":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			return null;
		}
		return text;
	}

	private static string ResColour(string sym)
	{
		return "var(--res-" + sym + ")";
	}

	private static string Label(CardDto c, bool playable)
	{
		string text = ((!c.Cost.HasValue) ? "" : $", cost {c.Cost}");
		string text2 = (string.IsNullOrEmpty(c.Type) ? "" : (", " + c.Type.ToLowerInvariant()));
		string text3 = (c.IsPhantom ? " (in your discard pile)" : "");
		if (playable)
		{
			return c.Name + text2 + text + text3;
		}
		string cannotPlayReason = c.CannotPlayReason;
		string value = ((cannotPlayReason != null && cannotPlayReason.Length > 0) ? (". " + cannotPlayReason) : ", not playable now");
		return $"{c.Name}{text2}{text}{text3}{value}";
	}
}
