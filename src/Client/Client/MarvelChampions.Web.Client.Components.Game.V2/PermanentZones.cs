using System;
using System.Collections.Generic;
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

public class PermanentZones : ComponentBase
{
	private static readonly Dictionary<Guid, int> _rank = new Dictionary<Guid, int>();

	private Guid? _dragging;

	private Guid? _dropOn;

	private string? _dragZone;

	private Guid? _open;

	[Parameter]
	[EditorRequired]
	public PlayerStateDto Player { get; set; } = new PlayerStateDto();

	private List<CardDto> UpgradesNotOnIdentity => Player.Upgrades.Where((CardDto u) => !Player.IdentityAttachments.Any((CardDto a) => a.UniqueId == u.UniqueId)).ToList();

	[Parameter]
	public BoardTargeting Targeting { get; set; } = BoardTargeting.None;

	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	[CascadingParameter(Name = "Responders")]
	public HashSet<Guid>? Responders { get; set; }

	[CascadingParameter(Name = "TextBlanked")]
	public HashSet<Guid>? TextBlanked { get; set; }

	[CascadingParameter(Name = "JustPlayed")]
	public HashSet<Guid>? JustPlayed { get; set; }

	[Parameter]
	public Func<CardDto, SpendableSource?>? PaySource { get; set; }

	[Parameter]
	public EventCallback<SpendableSource> OnPaySource { get; set; }

	[Parameter]
	public EventCallback<CardDto> OnUseAbility { get; set; }

	[Parameter]
	public ILookup<string, AvailableActionDto>? Abilities { get; set; }

	[Parameter]
	public EventCallback<AvailableActionDto> OnUseAbilityAction { get; set; }

	[Parameter]
	public ILookup<string, AvailableActionDto>? Activations { get; set; }

	[Parameter]
	public EventCallback<AvailableActionDto> OnActivate { get; set; }

	[Parameter]
	public bool CanAct { get; set; } = true;

	[Parameter]
	public bool Strips { get; set; }

	[Parameter]
	public EventCallback<CardDto?> OnOpenActions { get; set; }

	[Parameter]
	public EventCallback<string> OnOpenPile { get; set; }

	private CardDto? DiscardTop => Player.DiscardPile?.LastOrDefault();

	[Parameter]
	public EventCallback OnPlayTopCard { get; set; }

	[Parameter]
	public bool SensePlayable { get; set; }

	[Parameter]
	public RenderFragment? Identity { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "row3");
		__builder.AddContent(2, Identity);
		__builder.AddMarkupContent(3, "\n    ");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "zones");
		__builder.AddContent(6, RenderZone("Allies", Player.Allies, showHp: true));
		__builder.AddMarkupContent(7, "\n        ");
		__builder.AddContent(8, RenderZone("Upgrades", UpgradesNotOnIdentity, showHp: false));
		__builder.AddMarkupContent(9, "\n        ");
		__builder.AddContent(10, RenderZone("Supports", Player.Supports, showHp: false));
		__builder.AddMarkupContent(11, "\n        ");
		__builder.AddContent(12, RenderZone("Attached to you", Player.IdentityAttachments.Where((CardDto a) => a.Type != "Tucked").ToList(), showHp: false));
		__builder.AddMarkupContent(13, "\n        ");
		__builder.AddContent(14, RenderZone("Tucked under you", Player.IdentityAttachments.Where((CardDto a) => a.Type == "Tucked").ToList(), showHp: false));
		__builder.AddMarkupContent(15, "\n        ");
		__builder.AddContent(16, RenderZone("Obligations", Player.Obligations, showHp: false));
		if (Player.Allies.Count == 0 && Player.Upgrades.Count == 0 && Player.Supports.Count == 0 && Player.IdentityAttachments.Count == 0 && Player.Obligations.Count == 0)
		{
			__builder.AddMarkupContent(17, "<span class=\"zones__none t-small t-ink-3\" style=\"align-self:center\">No cards in play</span>");
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(18, "\n\n    ");
		__builder.OpenElement(19, "div");
		__builder.AddAttribute(20, "class", "mystacks");
		__builder.OpenElement(21, "button");
		__builder.AddAttribute(22, "type", "button");
		__builder.AddAttribute(23, "data-peek-through");
		__builder.AddAttribute(24, "class", "stacks__item stacks__item--deck stacks__item--open");
		List<CardDto> deck = Player.Deck;
		__builder.AddAttribute(25, "disabled", deck == null || deck.Count <= 0);
		__builder.AddAttribute(26, "title", "See what's left in your deck (in name order, not draw order)");
		__builder.AddAttribute(27, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("player-deck")));
		__builder.OpenComponent<PileFace>(28);
		__builder.AddComponentParameter(29, "Kind", "player");
		__builder.AddComponentParameter(30, "Count", RuntimeHelpers.TypeCheck(Player.DeckCount));
		__builder.AddComponentParameter(31, "Label", "Deck");
		__builder.CloseComponent();
		__builder.CloseElement();
		CardDto revealedTopCard = Player.RevealedTopCard;
		if (revealedTopCard != null)
		{
			__builder.OpenElement(32, "div");
			__builder.AddAttribute(33, "class", "stacks__item stacks__item--top");
			__builder.OpenComponent<Card>(34);
			__builder.AddComponentParameter(35, "Art", RuntimeHelpers.TypeCheck(revealedTopCard.ImageUrl));
			__builder.AddComponentParameter(36, "Name", RuntimeHelpers.TypeCheck(revealedTopCard.Name));
			__builder.AddComponentParameter(37, "Size", "mini");
			__builder.AddComponentParameter(38, "ShowName", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(39, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(revealedTopCard.Type)));
			__builder.AddComponentParameter(40, "AriaLabel", RuntimeHelpers.TypeCheck("Top of deck: " + revealedTopCard.Name + (Player.RevealedTopCardPlayable ? ", playable" : "")));
			__builder.AddComponentParameter(41, "Grabbable", RuntimeHelpers.TypeCheck(Player.RevealedTopCardPlayable));
			__builder.AddComponentParameter(42, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, Player.RevealedTopCardPlayable ? EventCallback.Factory.Create(this, () => OnPlayTopCard.InvokeAsync()) : default(EventCallback))));
			__builder.CloseComponent();
			__builder.AddMarkupContent(43, "\n                ");
			__builder.OpenElement(44, "div");
			__builder.AddAttribute(45, "class", "t-label");
			__builder.AddContent(46, "Top of deck");
			__builder.OpenElement(47, "span");
			__builder.AddAttribute(48, "class", "stacks__topname");
			__builder.AddContent(49, revealedTopCard.Name);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(50, "\n                ");
			__builder.OpenComponent<ResourceChips>(51);
			__builder.AddComponentParameter(52, "Class", "stacks__topres");
			__builder.AddComponentParameter(53, "Items", RuntimeHelpers.TypeCheck(ResourceTally.Of(new CardDto[1] { revealedTopCard }, Array.Empty<ResourceAbilityDto>())));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.OpenElement(54, "button");
		__builder.AddAttribute(55, "type", "button");
		__builder.AddAttribute(56, "data-peek-through");
		__builder.AddAttribute(57, "class", "stacks__item stacks__item--open");
		__builder.AddAttribute(58, "disabled", Player.DiscardCount == 0);
		CardDto discardTop = DiscardTop;
		__builder.AddAttribute(59, "title", (discardTop != null) ? ("Look through your discard pile (top card: " + discardTop.Name + ")") : "Look through your discard pile");
		__builder.AddAttribute(60, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) =>
		{
			CardDto discardTop2 = DiscardTop;
			if (discardTop2 != null)
			{
				string imageUrl = discardTop2.ImageUrl;
				if (imageUrl != null && imageUrl.Length > 0)
				{
					Peek?.HoverAt(JS, e.ClientX, e.ClientY, imageUrl, discardTop2.Name, CardShape.IsWide(discardTop2.Type));
				}
			}
		}));
		__builder.AddAttribute(61, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Peek?.Clear();
		}));
		__builder.AddAttribute(62, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("player-discard")));
		__builder.OpenComponent<PileFace>(63);
		__builder.AddComponentParameter(64, "Kind", "player");
		__builder.AddComponentParameter(65, "Count", RuntimeHelpers.TypeCheck(Player.DiscardCount));
		__builder.AddComponentParameter(66, "Top", RuntimeHelpers.TypeCheck(DiscardTop));
		__builder.AddComponentParameter(67, "Label", "Discard");
		__builder.CloseComponent();
		__builder.CloseElement();
		if (Player.SenseDeckCount > 0)
		{
			__builder.OpenElement(68, "button");
			__builder.AddAttribute(69, "type", "button");
			__builder.AddAttribute(70, "data-peek-through");
			__builder.AddAttribute(71, "class", "stacks__item stacks__item--open");
			__builder.AddAttribute(72, "title", "Look at your Sense deck, in order");
			__builder.AddAttribute(73, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("sense")));
			__builder.OpenElement(74, "div");
			__builder.AddAttribute(75, "class", "stacks__n");
			__builder.AddContent(76, Player.SenseDeckCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(77, "\n                ");
			__builder.AddMarkupContent(78, "<div class=\"t-label\">Sense</div>");
			__builder.CloseElement();
		}
		List<CardDto> senseDeck = Player.SenseDeck;
		if (senseDeck != null && senseDeck.Count > 0)
		{
			__builder.OpenElement(79, "div");
			__builder.AddAttribute(80, "class", "stacks__item stacks__item--top");
			__builder.OpenComponent<Card>(81);
			__builder.AddComponentParameter(82, "Art", RuntimeHelpers.TypeCheck(senseDeck[0].ImageUrl));
			__builder.AddComponentParameter(83, "Name", RuntimeHelpers.TypeCheck(senseDeck[0].Name));
			__builder.AddComponentParameter(84, "Size", "mini");
			__builder.AddComponentParameter(85, "ShowName", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(86, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(senseDeck[0].Type)));
			__builder.AddComponentParameter(87, "AriaLabel", RuntimeHelpers.TypeCheck($"Top of the Sense deck: {senseDeck[0].Name}, {Player.SenseDeckCount} in the deck{(SensePlayable ? ", playable" : "")}"));
			__builder.AddComponentParameter(88, "Grabbable", RuntimeHelpers.TypeCheck(SensePlayable));
			__builder.AddComponentParameter(89, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, SensePlayable ? EventCallback.Factory.Create(this, () => OnPlayTopCard.InvokeAsync()) : default(EventCallback))));
			__builder.CloseComponent();
			__builder.AddMarkupContent(90, "\n                ");
			__builder.OpenElement(91, "div");
			__builder.AddAttribute(92, "class", "t-label");
			__builder.AddContent(93, "Next sense");
			__builder.OpenElement(94, "span");
			__builder.AddAttribute(95, "class", "stacks__topname");
			__builder.AddContent(96, senseDeck[0].Name);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (Player.WeatherDeckCount > 0)
		{
			__builder.OpenElement(97, "button");
			__builder.AddAttribute(98, "type", "button");
			__builder.AddAttribute(99, "data-peek-through");
			__builder.AddAttribute(100, "class", "stacks__item stacks__item--open");
			__builder.AddAttribute(101, "title", "Look at the weather cards set aside");
			__builder.AddAttribute(102, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("weather")));
			__builder.OpenElement(103, "div");
			__builder.AddAttribute(104, "class", "stacks__n");
			__builder.AddContent(105, Player.WeatherDeckCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(106, "\n                ");
			__builder.AddMarkupContent(107, "<div class=\"t-label\">Weather</div>");
			__builder.CloseElement();
		}
		if (Player.NinjaDeckCount > 0)
		{
			__builder.OpenElement(108, "button");
			__builder.AddAttribute(109, "type", "button");
			__builder.AddAttribute(110, "data-peek-through");
			__builder.AddAttribute(111, "class", "stacks__item stacks__item--open");
			__builder.AddAttribute(112, "title", $"{Player.NinjaDeckCount} cards left in the Ninja deck. Look at the cards in the Ninja set");
			__builder.AddAttribute(113, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("ninja")));
			__builder.OpenElement(114, "div");
			__builder.AddAttribute(115, "class", "stacks__n");
			__builder.AddContent(116, Player.NinjaDeckCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(117, "\n                ");
			__builder.AddMarkupContent(118, "<div class=\"t-label\">Ninja</div>");
			__builder.CloseElement();
		}
		if (Player.JudgmentDeckCount > 0)
		{
			__builder.OpenElement(119, "div");
			__builder.AddAttribute(120, "class", "stacks__item");
			__builder.AddAttribute(121, "title", $"{Player.JudgmentDeckCount} cards in the Judgment deck. It stays facedown");
			__builder.OpenElement(122, "div");
			__builder.AddAttribute(123, "class", "stacks__n");
			__builder.AddContent(124, Player.JudgmentDeckCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(125, "\n                ");
			__builder.AddMarkupContent(126, "<div class=\"t-label\">Judgment</div>");
			__builder.CloseElement();
		}
		if (Player.NeoSpaceDiscard != null)
		{
			__builder.OpenElement(127, "div");
			__builder.AddAttribute(128, "class", "stacks__item");
			__builder.AddAttribute(129, "title", $"{Player.NeoSpaceDeckCount} {((Player.NeoSpaceDeckCount == 1) ? "card" : "cards")} in the Neo-Space deck. It stays facedown");
			__builder.OpenElement(130, "div");
			__builder.AddAttribute(131, "class", "stacks__n");
			__builder.AddContent(132, Player.NeoSpaceDeckCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(133, "\n                ");
			__builder.AddMarkupContent(134, "<div class=\"t-label\">Neo-Space</div>");
			__builder.CloseElement();
			__builder.AddMarkupContent(135, "\n            ");
			__builder.OpenElement(136, "button");
			__builder.AddAttribute(137, "type", "button");
			__builder.AddAttribute(138, "data-peek-through");
			__builder.AddAttribute(139, "class", "stacks__item stacks__item--open");
			__builder.AddAttribute(140, "disabled", Player.NeoSpaceDiscard.Count == 0);
			__builder.AddAttribute(141, "title", (Player.NeoSpaceDiscard.Count == 0) ? "The Neo-Space discard pile is empty" : $"{Player.NeoSpaceDiscard.Count} in the Neo-Space discard pile. Look at them");
			__builder.AddAttribute(142, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("neo-space-discard")));
			__builder.OpenElement(143, "div");
			__builder.AddAttribute(144, "class", "stacks__n");
			__builder.AddContent(145, Player.NeoSpaceDiscard.Count);
			__builder.CloseElement();
			__builder.AddMarkupContent(146, "\n                ");
			__builder.AddMarkupContent(147, "<div class=\"t-label\">Neo discard</div>");
			__builder.CloseElement();
		}
		int? lootDeckCount = Player.LootDeckCount;
		if (lootDeckCount.HasValue)
		{
			int valueOrDefault = lootDeckCount.GetValueOrDefault();
			__builder.OpenElement(148, "div");
			__builder.AddAttribute(149, "class", "stacks__item");
			__builder.AddAttribute(150, "title", (valueOrDefault == 0) ? "The Loot deck is empty" : $"{valueOrDefault} {((valueOrDefault == 1) ? "card" : "cards")} in the Loot deck. It stays facedown");
			__builder.OpenElement(151, "div");
			__builder.AddAttribute(152, "class", "stacks__n");
			__builder.AddContent(153, valueOrDefault);
			__builder.CloseElement();
			__builder.AddMarkupContent(154, "\n                ");
			__builder.AddMarkupContent(155, "<div class=\"t-label\">Loot</div>");
			__builder.CloseElement();
		}
		if (Player.MadTitanStoneDeck != null)
		{
			__builder.OpenElement(156, "button");
			__builder.AddAttribute(157, "type", "button");
			__builder.AddAttribute(158, "data-peek-through");
			__builder.AddAttribute(159, "class", "stacks__item stacks__item--open");
			__builder.AddAttribute(160, "disabled", Player.MadTitanStoneDeckCount == 0);
			__builder.AddAttribute(161, "title", (Player.MadTitanStoneDeckCount == 0) ? "The Infinity Stone deck is empty" : $"{Player.MadTitanStoneDeckCount} {((Player.MadTitanStoneDeckCount == 1) ? "stone" : "stones")} left in the Infinity Stone deck. Look at which ones");
			__builder.AddAttribute(162, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("mad-titan-stones")));
			__builder.OpenElement(163, "div");
			__builder.AddAttribute(164, "class", "stacks__n");
			__builder.AddContent(165, Player.MadTitanStoneDeckCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(166, "\n                ");
			__builder.AddMarkupContent(167, "<div class=\"t-label\">Stones</div>");
			__builder.CloseElement();
		}
		if (Player.InvocationDeckCount > 0 || Player.InvocationDiscardCount > 0)
		{
			CardDto nextSpell = Player.InvocationDeck?.FirstOrDefault();
			__builder.OpenElement(168, "button");
			__builder.AddAttribute(169, "type", "button");
			__builder.AddAttribute(170, "data-peek-through");
			__builder.AddAttribute(171, "class", "stacks__item stacks__item--open stacks__item--hero");
			string value;
			if (nextSpell != null)
			{
				CardDto cardDto = nextSpell;
				value = "Next spell: " + cardDto.Name + ". Look at your Invocation deck and its discards";
			}
			else
			{
				value = "Look at your Invocation deck and its discards";
			}
			__builder.AddAttribute(172, "title", value);
			__builder.AddAttribute(173, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) =>
			{
				if (nextSpell != null)
				{
					string imageUrl = nextSpell.ImageUrl;
					if (imageUrl != null && imageUrl.Length > 0)
					{
						Peek?.HoverAt(JS, e.ClientX, e.ClientY, imageUrl, nextSpell.Name, CardShape.IsWide(nextSpell.Type));
					}
				}
			}));
			__builder.AddAttribute(174, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				Peek?.Clear();
			}));
			__builder.AddAttribute(175, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("invocation")));
			__builder.OpenComponent<PileFace>(176);
			__builder.AddComponentParameter(177, "Kind", "player");
			__builder.AddComponentParameter(178, "Count", RuntimeHelpers.TypeCheck(Player.InvocationDeckCount));
			__builder.AddComponentParameter(179, "Top", RuntimeHelpers.TypeCheck(nextSpell));
			__builder.AddComponentParameter(180, "Label", "Invocation");
			__builder.AddComponentParameter(181, "Sub", RuntimeHelpers.TypeCheck(nextSpell?.Name));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		if (Player.InvocationDiscardCount > 0)
		{
			__builder.OpenElement(182, "button");
			__builder.AddAttribute(183, "type", "button");
			__builder.AddAttribute(184, "data-peek-through");
			__builder.AddAttribute(185, "class", "stacks__item stacks__item--open");
			__builder.AddAttribute(186, "title", "Look at the spells discarded from the Invocation deck");
			__builder.AddAttribute(187, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("invocation")));
			__builder.OpenElement(188, "div");
			__builder.AddAttribute(189, "class", "stacks__n");
			__builder.AddContent(190, Player.InvocationDiscardCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(191, "\n                ");
			__builder.AddMarkupContent(192, "<div class=\"t-label\">Spells used</div>");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static string? StripChip(AvailableActionDto a, CardDto c)
	{
		bool flag = a.ActionType == "AllyAttack";
		int? value = (flag ? c.Attack : c.Thwart);
		string text;
		if (value.HasValue)
		{
			text = (flag ? $"{value} dmg" : $"{value} threat");
		}
		else
		{
			text = null;
		}
		int? value2 = (flag ? c.AttackConsequential : c.ThwartConsequential);
		if (!value2.HasValue || value2.GetValueOrDefault() <= 0)
		{
			return text;
		}
		return $"{text}, takes {value2}";
	}

	private RenderFragment? RenderZone(string label, List<CardDto> serverCards, bool showHp)
	{
		if (serverCards.Count == 0)
		{
			return null;
		}
		List<CardDto> cards = Arranged(serverCards);
		bool canDrag = cards.Count > 1 && Targeting.OnPick == null;
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(193, "div");
			__builder2.AddAttribute(194, "class", "zone");
			__builder2.OpenElement(195, "div");
			__builder2.AddAttribute(196, "class", "zone__label t-label");
			__builder2.AddContent(197, label);
			__builder2.CloseElement();
			__builder2.AddMarkupContent(198, "\n            ");
			__builder2.OpenElement(199, "div");
			__builder2.AddAttribute(200, "class", "zone__cards");
			foreach (CardDto c in cards)
			{
				string[] ids = new string[2]
				{
					c.UniqueId.ToString(),
					c.CardId
				};
				bool targetable = Targeting.IsTargetable(ids);
				SpendableSource pay = (targetable ? null : PaySource?.Invoke(c));
				bool flag = (pay != null && pay.Usable) || (pay != null && pay.Picked);
				bool flag2 = showHp && (c.Attack.HasValue || c.Thwart.HasValue);
				bool flag3 = Strips && !targetable && !flag && HasActions(c);
				__builder2.OpenElement(201, "div");
				__builder2.AddAttribute(202, "data-uid", c.UniqueId);
				string[] array = new string[10]
				{
					"zone__card ",
					flag3 ? "can-act" : "",
					" ",
					null,
					null,
					null,
					null,
					null,
					null,
					null
				};
				HashSet<Guid>? responders = Responders;
				array[3] = ((responders != null && responders.Contains(c.UniqueId)) ? "is-responder" : "");
				array[4] = " ";
				HashSet<Guid>? justPlayed = JustPlayed;
				array[5] = ((justPlayed != null && justPlayed.Contains(c.UniqueId)) ? "is-played" : "");
				array[6] = " ";
				array[7] = ((_dragging == c.UniqueId) ? "is-dragging" : "");
				array[8] = " ";
				Guid? dropOn = _dropOn;
				Guid uniqueId = c.UniqueId;
				array[9] = ((dropOn.HasValue && dropOn.GetValueOrDefault() == uniqueId && _dragging != c.UniqueId) ? "is-drop" : "");
				__builder2.AddAttribute(203, "class", string.Concat(array));
				__builder2.AddAttribute(204, "draggable", canDrag ? "true" : "false");
				__builder2.AddAttribute(205, "title", canDrag ? "Drag to rearrange" : null);
				__builder2.AddAttribute(206, "ondragstart", EventCallback.Factory.Create<DragEventArgs>(this, () =>
				{
					if (canDrag)
					{
						_dragging = c.UniqueId;
						_dragZone = label;
					}
				}));
				__builder2.AddAttribute(207, "ondragenter", EventCallback.Factory.Create<DragEventArgs>(this, () =>
				{
					Guid? dragging = _dragging;
					if (dragging.HasValue && _dragZone == label)
					{
						_dropOn = c.UniqueId;
					}
				}));
				__builder2.AddAttribute(208, "ondrop", EventCallback.Factory.Create<DragEventArgs>(this, () =>
				{
					Drop(cards, c.UniqueId, label);
				}));
				__builder2.AddAttribute(209, "ondragend", EventCallback.Factory.Create<DragEventArgs>((object)this, (Action)EndDrag));
				__builder2.OpenComponent<Card>(210);
				__builder2.AddComponentParameter(211, "Art", RuntimeHelpers.TypeCheck(c.ImageUrl));
				__builder2.AddComponentParameter(212, "Name", RuntimeHelpers.TypeCheck(c.Name));
				__builder2.AddComponentParameter(213, "Size", "mini");
				__builder2.AddComponentParameter(214, "ShowName", RuntimeHelpers.TypeCheck(!flag2));
				__builder2.AddComponentParameter(215, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(c.Type) || CardShape.IsWide(c.CardType)));
				__builder2.AddComponentParameter(216, "AriaLabel", RuntimeHelpers.TypeCheck(Label(c, showHp)));
				__builder2.AddComponentParameter(217, "Exhausted", RuntimeHelpers.TypeCheck(!c.Ready));
				__builder2.AddComponentParameter(218, "Targetable", RuntimeHelpers.TypeCheck(targetable | flag));
				__builder2.AddComponentParameter(219, "Targeted", RuntimeHelpers.TypeCheck(Targeting.IsChosen(ids) || (pay != null && pay.Picked)));
				__builder2.AddComponentParameter(220, "Confused", RuntimeHelpers.TypeCheck(c.Confused));
				__builder2.AddComponentParameter(221, "Stunned", RuntimeHelpers.TypeCheck(c.Stunned));
				__builder2.AddComponentParameter(222, "Actionable", RuntimeHelpers.TypeCheck(!targetable && !flag && HasActions(c)));
				__builder2.AddComponentParameter(223, "Grabbable", RuntimeHelpers.TypeCheck((targetable | flag) || HasActions(c)));
				__builder2.AddComponentParameter(224, "Menu", RuntimeHelpers.TypeCheck(!targetable && !flag));
				__builder2.AddComponentParameter(225, "MenuFill", (Action<CardMenuRequest>)((CardMenuRequest m) =>
				{
					FillMenu(m, c, showHp);
				}));
				RenderTreeBuilder renderTreeBuilder = __builder2;
				EventCallbackFactory factory = EventCallback.Factory;
				PermanentZones receiver = this;
				EventCallback callback = (targetable ? EventCallback.Factory.Create(this, () => Targeting.Pick(ids)) : (flag ? EventCallback.Factory.Create(this, () => OnPaySource.InvokeAsync(pay)) : (HasActions(c) ? EventCallback.Factory.Create(this, () => Open(c)) : default(EventCallback))));
				renderTreeBuilder.AddComponentParameter(226, "OnClick", RuntimeHelpers.TypeCheck(factory.Create(receiver, callback)));
				__builder2.AddAttribute(227, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					if (showHp)
					{
						int? maxHealth = c.MaxHealth;
						if (maxHealth.HasValue && maxHealth.GetValueOrDefault() > 0)
						{
							renderTreeBuilder2.OpenElement(228, "span");
							renderTreeBuilder2.AddAttribute(229, "class", "zone__hp float-host " + ((c.Health < c.MaxHealth) ? "is-hurt" : ""));
							renderTreeBuilder2.AddContent(230, c.Health);
							renderTreeBuilder2.OpenComponent<FloatNum>(231);
							renderTreeBuilder2.AddComponentParameter(232, "Id", RuntimeHelpers.TypeCheck(c.UniqueId.ToString()));
							renderTreeBuilder2.CloseComponent();
							renderTreeBuilder2.CloseElement();
						}
					}
					if (!targetable && HasActions(c) && !Strips)
					{
						renderTreeBuilder2.OpenElement(233, "span");
						renderTreeBuilder2.AddAttribute(234, "class", "zone__dot " + ((ActionCount(c) > 1) ? "zone__dot--n" : "") + " " + ((_open == c.UniqueId) ? "is-open" : ""));
						renderTreeBuilder2.AddAttribute(235, "title", ActionsHint(c));
						renderTreeBuilder2.AddContent(236, (ActionCount(c) > 1) ? ActionCount(c).ToString() : "");
						renderTreeBuilder2.CloseElement();
					}
					renderTreeBuilder2.OpenComponent<KeywordChip>(237);
					renderTreeBuilder2.AddComponentParameter(238, "Keywords", RuntimeHelpers.TypeCheck(c.ActiveKeywords));
					renderTreeBuilder2.AddComponentParameter(239, "Class", "zone__kw");
					renderTreeBuilder2.CloseComponent();
					HashSet<Guid>? textBlanked = TextBlanked;
					if (textBlanked != null && textBlanked.Contains(c.UniqueId))
					{
						renderTreeBuilder2.AddMarkupContent(240, "<span class=\"zone__kw\"><span class=\"kw kw--blank\" title=\"This card's text box is blank: its abilities don't work until the effect ends\">Blank</span></span>");
					}
				}));
				__builder2.AddAttribute(241, "Markers", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					if (c.StunnedCount > 0)
					{
						renderTreeBuilder2.OpenComponent<StatusMarker>(242);
						renderTreeBuilder2.AddComponentParameter(243, "Named", RuntimeHelpers.TypeCheck(Strips));
						renderTreeBuilder2.AddComponentParameter(244, "Type", "stunned");
						renderTreeBuilder2.AddComponentParameter(245, "Count", RuntimeHelpers.TypeCheck(c.StunnedCount));
						renderTreeBuilder2.AddComponentParameter(246, "Active", RuntimeHelpers.TypeCheck(c.Stunned));
						renderTreeBuilder2.CloseComponent();
					}
					if (c.ConfusedCount > 0)
					{
						renderTreeBuilder2.OpenComponent<StatusMarker>(247);
						renderTreeBuilder2.AddComponentParameter(248, "Named", RuntimeHelpers.TypeCheck(Strips));
						renderTreeBuilder2.AddComponentParameter(249, "Type", "confused");
						renderTreeBuilder2.AddComponentParameter(250, "Count", RuntimeHelpers.TypeCheck(c.ConfusedCount));
						renderTreeBuilder2.AddComponentParameter(251, "Active", RuntimeHelpers.TypeCheck(c.Confused));
						renderTreeBuilder2.CloseComponent();
					}
					if (c.Tough)
					{
						renderTreeBuilder2.OpenComponent<StatusMarker>(252);
						renderTreeBuilder2.AddComponentParameter(253, "Named", RuntimeHelpers.TypeCheck(Strips));
						renderTreeBuilder2.AddComponentParameter(254, "Type", "tough");
						renderTreeBuilder2.AddComponentParameter(255, "Count", RuntimeHelpers.TypeCheck(Math.Max(1, c.ToughCount)));
						renderTreeBuilder2.CloseComponent();
					}
					if (c.Cloaked)
					{
						renderTreeBuilder2.OpenComponent<StatusMarker>(256);
						renderTreeBuilder2.AddComponentParameter(257, "Named", RuntimeHelpers.TypeCheck(Strips));
						renderTreeBuilder2.AddComponentParameter(258, "Type", "cloaked");
						renderTreeBuilder2.CloseComponent();
					}
					if (c.Dazed)
					{
						renderTreeBuilder2.OpenComponent<StatusMarker>(259);
						renderTreeBuilder2.AddComponentParameter(260, "Named", RuntimeHelpers.TypeCheck(Strips));
						renderTreeBuilder2.AddComponentParameter(261, "Type", "dazed");
						renderTreeBuilder2.CloseComponent();
					}
					if (Strips && c.Weakened)
					{
						renderTreeBuilder2.OpenComponent<StatusMarker>(262);
						renderTreeBuilder2.AddComponentParameter(263, "Named", RuntimeHelpers.TypeCheck(Strips));
						renderTreeBuilder2.AddComponentParameter(264, "Type", "weakened");
						renderTreeBuilder2.CloseComponent();
					}
					if (Strips && c.Empowered)
					{
						renderTreeBuilder2.OpenComponent<StatusMarker>(265);
						renderTreeBuilder2.AddComponentParameter(266, "Named", RuntimeHelpers.TypeCheck(Strips));
						renderTreeBuilder2.AddComponentParameter(267, "Type", "empowered");
						renderTreeBuilder2.CloseComponent();
					}
					if (c.Retaliate > 0)
					{
						renderTreeBuilder2.OpenComponent<StatusMarker>(268);
						renderTreeBuilder2.AddComponentParameter(269, "Named", RuntimeHelpers.TypeCheck(Strips));
						renderTreeBuilder2.AddComponentParameter(270, "Type", "retaliate");
						renderTreeBuilder2.AddComponentParameter(271, "Count", RuntimeHelpers.TypeCheck(c.Retaliate));
						renderTreeBuilder2.CloseComponent();
					}
					int? threat = c.Threat;
					if (threat.HasValue && threat.GetValueOrDefault() > 0)
					{
						renderTreeBuilder2.OpenComponent<Token>(272);
						renderTreeBuilder2.AddComponentParameter(273, "Icon", "threat");
						renderTreeBuilder2.AddComponentParameter(274, "Count", RuntimeHelpers.TypeCheck(c.Threat.Value));
						renderTreeBuilder2.AddComponentParameter(275, "Tooltip", "Threat");
						renderTreeBuilder2.CloseComponent();
					}
					foreach (TokenDto item in c.Tokens.Where((TokenDto t) =>
					{
						bool flag5 = t.Count > 0;
						if (!flag5)
						{
							string type = c.Type;
							bool flag6 = ((type == "Support" || type == "Upgrade") ? true : false);
							flag5 = flag6;
						}
						return flag5;
					}))
					{
						renderTreeBuilder2.OpenComponent<Token>(276);
						renderTreeBuilder2.AddComponentParameter(277, "Icon", "threat");
						renderTreeBuilder2.AddComponentParameter(278, "Count", RuntimeHelpers.TypeCheck(item.Count));
						renderTreeBuilder2.AddComponentParameter(279, "Tooltip", RuntimeHelpers.TypeCheck(item.Type));
						renderTreeBuilder2.CloseComponent();
					}
				}));
				__builder2.AddAttribute(280, "Foot", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					if (showHp && (c.Attack.HasValue || c.Thwart.HasValue))
					{
						renderTreeBuilder2.OpenElement(281, "div");
						renderTreeBuilder2.AddAttribute(282, "class", "statbar");
						renderTreeBuilder2.OpenElement(283, "div");
						renderTreeBuilder2.AddAttribute(284, "class", "st st--thw");
						renderTreeBuilder2.AddContent(285, c.Thwart?.ToString() ?? "–");
						renderTreeBuilder2.AddMarkupContent(286, "<small>THW</small>");
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.AddMarkupContent(287, "\n                                    ");
						renderTreeBuilder2.OpenElement(288, "div");
						renderTreeBuilder2.AddAttribute(289, "class", "st st--atk");
						renderTreeBuilder2.AddContent(290, c.Attack.GetValueOrDefault());
						renderTreeBuilder2.AddMarkupContent(291, "<small>ATK</small>");
						renderTreeBuilder2.CloseElement();
						renderTreeBuilder2.CloseElement();
					}
				}));
				__builder2.CloseComponent();
				if (flag3)
				{
					__builder2.OpenElement(292, "div");
					__builder2.AddAttribute(293, "class", "zone__strip");
					foreach (AvailableActionDto a in ActionsFor(c))
					{
						bool flag4 = a.ActionType == "AllyAttack";
						__builder2.OpenElement(294, "button");
						__builder2.AddAttribute(295, "type", "button");
						__builder2.AddAttribute(296, "class", "zone__sact zone__sact--" + (flag4 ? "atk" : "thw"));
						__builder2.AddAttribute(297, "title", ActLabel(a, c));
						__builder2.AddAttribute(298, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Run(a)));
						__builder2.OpenElement(299, "span");
						__builder2.AddContent(300, flag4 ? "Attack" : "Thwart");
						__builder2.CloseElement();
						string text = StripChip(a, c);
						if (text != null)
						{
							__builder2.OpenElement(301, "small");
							__builder2.AddContent(302, text);
							__builder2.CloseElement();
						}
						__builder2.CloseElement();
					}
					List<AvailableActionDto> list = AbilitiesFor(c);
					if (list != null && list.Count > 1)
					{
						foreach (AvailableActionDto a2 in list)
						{
							__builder2.OpenElement(303, "button");
							__builder2.AddAttribute(304, "type", "button");
							__builder2.AddAttribute(305, "class", "zone__sact");
							__builder2.AddAttribute(306, "title", a2.Description);
							__builder2.AddAttribute(307, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => UseNamed(a2)));
							__builder2.OpenElement(308, "span");
							__builder2.AddContent(309, AbilityLabel(a2, c));
							__builder2.CloseElement();
							__builder2.CloseElement();
						}
					}
					else if (CanUse(c))
					{
						__builder2.OpenElement(310, "button");
						__builder2.AddAttribute(311, "type", "button");
						__builder2.AddAttribute(312, "class", "zone__sact");
						__builder2.AddAttribute(313, "title", AbilitiesFor(c).FirstOrDefault()?.Description ?? ("Use " + c.Name + "'s ability"));
						__builder2.AddAttribute(314, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Use(c)));
						__builder2.AddMarkupContent(315, "<span>Use</span>");
						__builder2.CloseElement();
					}
					__builder2.CloseElement();
				}
				dropOn = _open;
				uniqueId = c.UniqueId;
				if (dropOn.HasValue && dropOn.GetValueOrDefault() == uniqueId && HasActions(c) && !Strips)
				{
					__builder2.OpenElement(316, "div");
					__builder2.AddAttribute(317, "class", "zone__acts " + ((AbilitiesFor(c).Count > 1) ? "zone__acts--list" : ""));
					foreach (AvailableActionDto a3 in ActionsFor(c))
					{
						__builder2.OpenElement(318, "button");
						__builder2.AddAttribute(319, "type", "button");
						__builder2.AddAttribute(320, "class", "zone__act");
						__builder2.AddAttribute(321, "title", ActLabel(a3, c));
						__builder2.AddAttribute(322, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Run(a3)));
						__builder2.OpenComponent<Glyph>(323);
						__builder2.AddComponentParameter(324, "Name", RuntimeHelpers.TypeCheck((a3.ActionType == "AllyAttack") ? "atk" : "thw"));
						__builder2.AddComponentParameter(325, "Size", RuntimeHelpers.TypeCheck(11));
						__builder2.CloseComponent();
						__builder2.AddMarkupContent(326, "\n                                    ");
						__builder2.AddContent(327, (a3.ActionType == "AllyAttack") ? "Attack" : "Thwart");
						__builder2.CloseElement();
					}
					List<AvailableActionDto> list2 = AbilitiesFor(c);
					if (list2 != null && list2.Count > 1)
					{
						foreach (AvailableActionDto a4 in list2)
						{
							__builder2.OpenElement(328, "button");
							__builder2.AddAttribute(329, "type", "button");
							__builder2.AddAttribute(330, "class", "zone__act zone__act--text");
							__builder2.AddAttribute(331, "title", a4.Description);
							__builder2.AddAttribute(332, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => UseNamed(a4)));
							__builder2.OpenComponent<Glyph>(333);
							__builder2.AddComponentParameter(334, "Name", "ability");
							__builder2.AddComponentParameter(335, "Size", RuntimeHelpers.TypeCheck(11));
							__builder2.CloseComponent();
							__builder2.AddMarkupContent(336, "\n                                        ");
							__builder2.AddContent(337, AbilityLabel(a4, c));
							__builder2.CloseElement();
						}
					}
					else if (CanUse(c))
					{
						__builder2.OpenElement(338, "button");
						__builder2.AddAttribute(339, "type", "button");
						__builder2.AddAttribute(340, "class", "zone__act");
						__builder2.AddAttribute(341, "title", "Use " + c.Name + "'s ability");
						__builder2.AddAttribute(342, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Use(c)));
						__builder2.OpenComponent<Glyph>(343);
						__builder2.AddComponentParameter(344, "Name", "ability");
						__builder2.AddComponentParameter(345, "Size", RuntimeHelpers.TypeCheck(11));
						__builder2.CloseComponent();
						__builder2.AddMarkupContent(346, "\n                                    Ability\n                                ");
						__builder2.CloseElement();
					}
					__builder2.CloseElement();
				}
				__builder2.OpenComponent<Attached>(347);
				__builder2.AddComponentParameter(348, "Cards", RuntimeHelpers.TypeCheck(c.AttachedCards));
				__builder2.AddComponentParameter(349, "Owner", "mine");
				__builder2.AddComponentParameter(350, "Targeting", RuntimeHelpers.TypeCheck(Targeting));
				__builder2.AddComponentParameter(351, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, CanAct ? OnUseAbility : default(EventCallback<CardDto>))));
				__builder2.AddComponentParameter(352, "OnHostUse", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, CanUse(c) ? EventCallback.Factory.Create(this, () => Use(c)) : default(EventCallback))));
				__builder2.CloseComponent();
				__builder2.CloseElement();
			}
			__builder2.CloseElement();
			__builder2.CloseElement();
		};
	}

	private static List<CardDto> Arranged(List<CardDto> cards)
	{
		List<CardDto> list = (from cardDto in cards
			where _rank.ContainsKey(cardDto.UniqueId)
			orderby _rank[cardDto.UniqueId]
			select cardDto).ToList();
		foreach (CardDto c in cards.Where((CardDto cardDto) => !_rank.ContainsKey(cardDto.UniqueId)))
		{
			int num = list.FindLastIndex((CardDto s) => s.Name == c.Name);
			if (num >= 0)
			{
				list.Insert(num + 1, c);
			}
			else
			{
				list.Add(c);
			}
		}
		return list;
	}

	private void Drop(List<CardDto> shown, Guid onto, string zone)
	{
		Guid? dragging = _dragging;
		if (dragging.HasValue)
		{
			Guid valueOrDefault = dragging.GetValueOrDefault();
			if (_dragZone == zone && valueOrDefault != onto)
			{
				List<Guid> list = shown.Select((CardDto c) => c.UniqueId).ToList();
				int num = list.IndexOf(valueOrDefault);
				int num2 = list.IndexOf(onto);
				if (num >= 0 && num2 >= 0)
				{
					list.RemoveAt(num);
					list.Insert(num2, valueOrDefault);
					for (int num3 = 0; num3 < list.Count; num3++)
					{
						_rank[list[num3]] = num3;
					}
				}
			}
		}
		EndDrag();
	}

	private void EndDrag()
	{
		_dragging = null;
		_dropOn = null;
		_dragZone = null;
	}

	private List<AvailableActionDto> ActionsFor(CardDto c)
	{
		return Activations?[c.UniqueId.ToString()].ToList() ?? new List<AvailableActionDto>();
	}

	private List<AvailableActionDto> AbilitiesFor(CardDto c)
	{
		return Abilities?[c.UniqueId.ToString()].ToList() ?? new List<AvailableActionDto>();
	}

	private bool HasActions(CardDto c)
	{
		if (!CanUse(c))
		{
			return ActionsFor(c).Count > 0;
		}
		return true;
	}

	private bool CanUse(CardDto c)
	{
		if (!CanAct || !c.CanUseAbility)
		{
			return AbilitiesFor(c).Count > 0;
		}
		return true;
	}

	private int ActionCount(CardDto c)
	{
		return ActionsFor(c).Count + Math.Max(AbilitiesFor(c).Count, CanUse(c) ? 1 : 0);
	}

	internal static string AbilityLabel(AvailableActionDto a, CardDto c)
	{
		string text = a.Description ?? "";
		string text2 = c.Name + ": ";
		if (text.StartsWith(text2, StringComparison.Ordinal))
		{
			string text3 = text;
			int length = text2.Length;
			text = text3.Substring(length, text3.Length - length);
		}
		if (!string.IsNullOrWhiteSpace(text) && !(text == "Use " + c.Name + "'s ability"))
		{
			return text;
		}
		return "Ability";
	}

	private string ActionsHint(CardDto c)
	{
		List<string> list = ActionsFor(c).Select((AvailableActionDto a) =>
		{
			string result = ((!(a.ActionType == "AllyAttack")) ? ((!(a.ActionType == "AllyThwart")) ? a.ActionType : "Thwart") : "Attack");
			return result;
		}).ToList();
		List<AvailableActionDto> list2 = AbilitiesFor(c);
		if (list2.Count > 1)
		{
			list.AddRange(list2.Select((AvailableActionDto a) => AbilityLabel(a, c)));
		}
		else if (CanUse(c))
		{
			list.Add("Ability");
		}
		if (list.Count != 0)
		{
			return string.Join(" · ", list) + ". Click the card.";
		}
		return "";
	}

	private async Task Open(CardDto c)
	{
		if (ActionsFor(c).Count == 0 && CanUse(c) && AbilitiesFor(c).Count <= 1)
		{
			await Use(c);
			return;
		}
		_open = ((_open == c.UniqueId) ? ((Guid?)null) : new Guid?(c.UniqueId));
		EventCallback<CardDto> onOpenActions = OnOpenActions;
		Guid? open = _open;
		await onOpenActions.InvokeAsync((!open.HasValue) ? null : c);
	}

	public void CloseActions()
	{
		_open = null;
		StateHasChanged();
	}

	private async Task Run(AvailableActionDto a)
	{
		_open = null;
		await OnActivate.InvokeAsync(a);
	}

	private async Task Use(CardDto c)
	{
		List<AvailableActionDto> list = AbilitiesFor(c);
		if (list != null && list.Count == 1)
		{
			await UseNamed(list[0]);
			return;
		}
		_open = null;
		await OnUseAbility.InvokeAsync(c);
	}

	private async Task UseNamed(AvailableActionDto a)
	{
		_open = null;
		await OnUseAbilityAction.InvokeAsync(a);
	}

	private void FillMenu(CardMenuRequest m, CardDto c, bool showHp)
	{
		m.Subtitle = c.Type;
		if (showHp)
		{
			m.Thwart = c.Thwart;
			m.Attack = c.Attack;
			int? maxHealth = c.MaxHealth;
			if (maxHealth.HasValue && maxHealth.GetValueOrDefault() > 0)
			{
				m.Health = c.Health;
				m.MaxHealth = c.MaxHealth;
			}
		}
		if (c.Tough)
		{
			m.Statuses.Add(new CardMenuStatus("tough", Math.Max(1, c.ToughCount)));
		}
		if (c.Cloaked)
		{
			m.Statuses.Add(new CardMenuStatus("cloaked"));
		}
		if (c.Dazed)
		{
			m.Statuses.Add(new CardMenuStatus("dazed"));
		}
		if (c.StunnedCount > 0)
		{
			m.Statuses.Add(new CardMenuStatus("stunned", c.StunnedCount, c.Stunned));
		}
		if (c.ConfusedCount > 0)
		{
			m.Statuses.Add(new CardMenuStatus("confused", c.ConfusedCount, c.Confused));
		}
		if (c.Retaliate > 0)
		{
			m.Statuses.Add(new CardMenuStatus("retaliate", c.Retaliate));
		}
		foreach (AvailableActionDto a in ActionsFor(c))
		{
			bool flag = a.ActionType == "AllyAttack";
			m.Actions.Add(new CardMenuAction(flag ? $"Attack for {c.Attack.GetValueOrDefault()}" : $"Thwart for {c.Thwart.GetValueOrDefault()}", flag ? "atk" : "thw", () => Run(a), ActLabel(a, c)));
		}
		List<AvailableActionDto> list = AbilitiesFor(c);
		if (list != null && list.Count > 1)
		{
			foreach (AvailableActionDto a2 in list)
			{
				m.Actions.Add(new CardMenuAction(AbilityLabel(a2, c), "ability", () => UseNamed(a2), a2.Description));
			}
			return;
		}
		if (CanUse(c))
		{
			m.Actions.Add(new CardMenuAction("Use ability", "ability", () => Use(c), "Use " + c.Name + "'s ability"));
		}
	}

	internal static string ActLabel(AvailableActionDto a, CardDto c)
	{
		if (a.ActionType == "AllyAttack")
		{
			return $"{c.Name} attacks for {c.Attack.GetValueOrDefault()}";
		}
		return $"{c.Name} thwarts for {c.Thwart.GetValueOrDefault()}";
	}

	private string Label(CardDto c, bool showHp)
	{
		string text;
		if (showHp)
		{
			int? maxHealth = c.MaxHealth;
			if (maxHealth.HasValue && maxHealth.GetValueOrDefault() > 0)
			{
				text = $", {c.Health} of {c.MaxHealth} health";
				goto IL_0074;
			}
		}
		text = "";
		goto IL_0074;
		IL_0074:
		string value = text;
		string value2 = (c.Ready ? "" : ", exhausted");
		string value3;
		if (HasActions(c))
		{
			value3 = ((ActionsFor(c).Count == 0) ? ", has an ability available, click to use it" : ", has actions available, click to show them");
		}
		else
		{
			value3 = "";
		}
		string value4 = (string.IsNullOrEmpty(c.AbilityText) ? "" : (", " + c.AbilityText + " (spend it when paying for a card)"));
		List<CardDto> attachedCards = c.AttachedCards;
		string value5 = ((attachedCards != null && attachedCards.Count > 0) ? (", attached: " + string.Join(", ", c.AttachedCards.Select((CardDto a) => a.Name))) : "");
		return $"{c.Name}{value}{value2}{value3}{value4}{value5}";
	}
}
