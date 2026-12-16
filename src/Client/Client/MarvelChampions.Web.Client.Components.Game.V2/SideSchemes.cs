using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class SideSchemes : ComponentBase
{
	[Parameter]
	public List<SchemeStateDto> Schemes { get; set; } = new List<SchemeStateDto>();

	[Parameter]
	public List<CardDto> Environments { get; set; } = new List<CardDto>();

	[Parameter]
	public BoardTargeting Targeting { get; set; } = BoardTargeting.None;

	[Parameter]
	public IReadOnlySet<string>? UsableIds { get; set; }

	[Parameter]
	public int EncounterDeck { get; set; }

	[Parameter]
	public int EncounterDiscard { get; set; }

	[Parameter]
	public int SetAside { get; set; }

	[Parameter]
	public int Victory { get; set; }

	[Parameter]
	public int Removed { get; set; }

	[Parameter]
	public int StoneDeck { get; set; }

	[Parameter]
	public int StoneDiscard { get; set; }

	[Parameter]
	public bool CanPeekTop { get; set; }

	[Parameter]
	public bool CanBrowseDeck { get; set; } = true;

	[Parameter]
	public CardDto? TopCard { get; set; }

	[Parameter]
	public CardDto? DiscardTop { get; set; }

	[Parameter]
	public int CollectionCount { get; set; }

	[Parameter]
	public int CollectionLimit { get; set; } = 5;

	[Parameter]
	public int HoldingCells { get; set; }

	[Parameter]
	public int PortalDeck { get; set; }

	[Parameter]
	public EvidenceDossierDto? Evidence { get; set; }

	[Parameter]
	public MissionAreaDto? Mission { get; set; }

	[Parameter]
	public EventCallback<string> OnOpenPile { get; set; }

	[Parameter]
	public EventCallback<CardDto> OnUseAbility { get; set; }

	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	[CascadingParameter(Name = "TextBlanked")]
	public HashSet<Guid>? TextBlanked { get; set; }

	[CascadingParameter]
	public CardMenuHost? MenuHost { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "col3");
		__builder.AddAttribute(2, "data-tiles", Schemes.Count + Environments.Count);
		int num = Schemes.Count + Environments.Count;
		string text;
		if (num <= 3)
		{
			text = "";
		}
		else
		{
			text = ((num > 5) ? "col3__list--dense" : "col3__list--mid");
		}
		string text2 = text;
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "col3__zones");
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "col3__list " + text2);
		if (Schemes.Count == 0)
		{
			__builder.AddMarkupContent(7, "<div class=\"col3__none t-label\">No side schemes</div>");
		}
		foreach (SchemeStateDto s in Schemes)
		{
			string[] ids = new string[2]
			{
				s.UniqueId.ToString(),
				s.SchemeId
			};
			bool targetable = Targeting.IsTargetable(ids);
			bool actionable = !Targeting.Active && ((UsableIds != null) ? UsableIds.Contains(s.UniqueId.ToString()) : s.CanUseAbility);
			__builder.OpenElement(8, "div");
			__builder.AddAttribute(9, "class", "side-item");
			__builder.AddAttribute(10, "data-uid", s.UniqueId);
			__builder.OpenElement(11, "button");
			__builder.AddAttribute(12, "type", "button");
			__builder.AddAttribute(13, "class", "side " + (s.Crisis ? "side--crisis" : "") + " " + (targetable ? "is-targetable" : "") + " " + (actionable ? "is-actionable" : ""));
			__builder.AddAttribute(14, "aria-label", Label(s) + (actionable ? ", ability available" : ", tap to read"));
			__builder.AddAttribute(15, "title", actionable ? ("Use " + s.Name + "'s ability") : null);
			__builder.AddAttribute(16, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				Task result = ((!targetable) ? ((!actionable) ? Read(s.ImageUrl, s.Name, wide: true) : OnUseAbility.InvokeAsync(new CardDto
				{
					UniqueId = s.UniqueId,
					Name = s.Name
				})) : Targeting.Pick(ids));
				return result;
			}));
			__builder.AddAttribute(17, "data-peek");
			__builder.AddAttribute(18, "oncontextmenu", EventCallback.Factory.Create(this, (MouseEventArgs ev) => Context(ev, s.ImageUrl, s.Name, wide: true, targetable, $"Side scheme, {s.Threat} threat", actionable ? ((Func<Task>)(() => OnUseAbility.InvokeAsync(new CardDto
			{
				UniqueId = s.UniqueId,
				Name = s.Name
			}))) : null)));
			__builder.AddEventPreventDefaultAttribute(19, "oncontextmenu", value: true);
			__builder.AddAttribute(20, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e2) => Peek?.HoverAt(JS, e2.ClientX, e2.ClientY, s.ImageUrl, s.Name, wide: true)));
			__builder.AddAttribute(21, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				Peek?.Clear();
			}));
			__builder.AddAttribute(22, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e2) => Peek?.BeginPress(s.ImageUrl, s.Name, wide: true, e2.PointerType)));
			__builder.AddAttribute(23, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
			{
				Peek?.EndPress();
			}));
			__builder.AddAttribute(24, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
			{
				Peek?.EndPress();
			}));
			if (!string.IsNullOrEmpty(s.ImageUrl))
			{
				__builder.OpenElement(25, "img");
				__builder.AddAttribute(26, "class", "side__art");
				__builder.AddAttribute(27, "src", s.ImageUrl);
				__builder.AddAttribute(28, "alt");
				__builder.AddAttribute(29, "onload", "mcUpright(this)");
				__builder.CloseElement();
			}
			__builder.OpenElement(30, "span");
			__builder.AddAttribute(31, "class", "side__body");
			__builder.OpenElement(32, "span");
			__builder.AddAttribute(33, "class", "side__name");
			__builder.AddAttribute(34, "translate", "no");
			__builder.AddContent(35, s.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(36, "\n                ");
			__builder.OpenElement(37, "span");
			__builder.AddAttribute(38, "class", "side__threat float-host");
			__builder.AddContent(39, s.Threat);
			__builder.OpenElement(40, "span");
			__builder.AddAttribute(41, "class", "t-num__of");
			__builder.AddContent(42, "/");
			__builder.AddContent(43, s.ThreatLimit?.ToString() ?? "-");
			__builder.CloseElement();
			__builder.AddMarkupContent(44, "\n                    ");
			__builder.OpenComponent<FloatNum>(45);
			__builder.AddComponentParameter(46, "Id", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(s.UniqueId.ToString()));
			__builder.CloseComponent();
			__builder.CloseElement();
			int? num2;
			if (Targeting.IsTargetable(ids))
			{
				num2 = Targeting.ResultingThreat(s.Threat, s.Assault, s.Siege || s.BasicThwartStat != null);
				if (num2.HasValue)
				{
					int valueOrDefault = num2.GetValueOrDefault();
					__builder.OpenElement(47, "span");
					__builder.AddAttribute(48, "class", "consequence");
					__builder.AddContent(49, "→ ");
					__builder.AddContent(50, valueOrDefault);
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(51, "\n            ");
			__builder.OpenElement(52, "span");
			__builder.AddAttribute(53, "style", "margin-left:auto;display:flex;gap:4px;flex:none;align-items:center");
			HashSet<Guid>? textBlanked = TextBlanked;
			if (textBlanked != null && textBlanked.Contains(s.UniqueId))
			{
				__builder.AddMarkupContent(54, "<span class=\"kw kw--blank\" title=\"This card's text box is blank: its abilities don't work until the effect ends\">Blank</span>");
			}
			if (s.Crisis)
			{
				__builder.OpenComponent<Token>(55);
				__builder.AddComponentParameter(56, "Icon", "crisis");
				__builder.AddComponentParameter(57, "Count", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(1));
				__builder.AddComponentParameter(58, "Variant", "crisis");
				__builder.AddComponentParameter(59, "Tooltip", "Crisis");
				__builder.CloseComponent();
			}
			num2 = s.CardsLeft;
			if (num2.HasValue)
			{
				int valueOrDefault2 = num2.GetValueOrDefault();
				__builder.OpenElement(60, "span");
				__builder.AddAttribute(61, "class", "t-label");
				__builder.AddAttribute(62, "title", $"{valueOrDefault2} {s.CardsLeftLabel}");
				__builder.AddContent(63, valueOrDefault2);
				__builder.AddContent(64, " left");
				__builder.CloseElement();
			}
			if (s.Assault)
			{
				__builder.AddMarkupContent(65, "<span class=\"t-label\" title=\"Assault: basic thwarts against this scheme use ATK instead of THW\">ATK</span>");
			}
			if (s.Siege)
			{
				__builder.AddMarkupContent(66, "<span class=\"t-label\" title=\"Siege: basic thwarts against this scheme use DEF instead of THW\">DEF</span>");
			}
			string basicThwartStat = s.BasicThwartStat;
			if (basicThwartStat != null && !s.Assault && !s.Siege)
			{
				__builder.OpenElement(67, "span");
				__builder.AddAttribute(68, "class", "t-label");
				__builder.AddAttribute(69, "title", "Basic thwarts against this scheme use " + basicThwartStat);
				__builder.AddContent(70, basicThwartStat);
				__builder.CloseElement();
			}
			if (s.AccelerationIcons > 0)
			{
				__builder.OpenComponent<Token>(71);
				__builder.AddComponentParameter(72, "Icon", "acceleration");
				__builder.AddComponentParameter(73, "Count", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(s.AccelerationIcons));
				__builder.AddComponentParameter(74, "Variant", "accel");
				__builder.AddComponentParameter(75, "ShowPlus", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(value: true));
				__builder.CloseComponent();
			}
			if (s.AmplifyIcons > 0)
			{
				__builder.OpenComponent<Token>(76);
				__builder.AddComponentParameter(77, "Icon", "amplify");
				__builder.AddComponentParameter(78, "Count", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(s.AmplifyIcons));
				__builder.AddComponentParameter(79, "Variant", "accel");
				__builder.AddComponentParameter(80, "ShowPlus", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(value: true));
				__builder.AddComponentParameter(81, "Tooltip", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck($"Amplify: +{s.AmplifyIcons} boost icon on every boost card"));
				__builder.CloseComponent();
			}
			foreach (string item in s.CoveredIcons ?? new List<string>())
			{
				__builder.OpenElement(82, "span");
				__builder.AddAttribute(83, "class", "covered-icon");
				__builder.AddAttribute(84, "role", "img");
				__builder.AddAttribute(85, "title", "Acceleration token covering the " + item + " icon: the icon is ignored, and the token adds 1 threat to the main scheme each villain phase");
				__builder.AddAttribute(86, "aria-label", item + " icon covered by an acceleration token");
				__builder.OpenElement(87, "span");
				__builder.AddAttribute(88, "class", "covered-icon__printed");
				__builder.OpenComponent<Glyph>(89);
				__builder.AddComponentParameter(90, "Name", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(item));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.AddMarkupContent(91, "\n                        ");
				__builder.OpenElement(92, "span");
				__builder.AddAttribute(93, "class", "covered-icon__token");
				__builder.OpenComponent<Glyph>(94);
				__builder.AddComponentParameter(95, "Name", "acceleration");
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (actionable)
			{
				__builder.AddMarkupContent(96, "<span class=\"zone__dot\" aria-hidden=\"true\"></span>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			List<CardDto> attachedCards = s.AttachedCards;
			if (attachedCards != null && attachedCards.Count > 0)
			{
				__builder.OpenElement(97, "div");
				__builder.AddAttribute(98, "class", "side__attached");
				__builder.OpenComponent<Attached>(99);
				__builder.AddComponentParameter(100, "Cards", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(s.AttachedCards));
				__builder.AddComponentParameter(101, "Targeting", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(Targeting));
				__builder.AddComponentParameter(102, "OnUseAbility", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnUseAbility)));
				__builder.CloseComponent();
				if (s.AttachedCards.Count > 2)
				{
					__builder.OpenElement(103, "span");
					__builder.AddAttribute(104, "class", "side__attached-more");
					__builder.AddContent(105, "+");
					__builder.AddContent(106, s.AttachedCards.Count - 2);
					__builder.AddContent(107, " more (");
					__builder.AddContent(108, s.AttachedCards.Count);
					__builder.AddContent(109, " total)");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (Environments.Count > 0)
		{
			__builder.OpenElement(110, "div");
			__builder.AddAttribute(111, "class", "col3__env");
			__builder.OpenElement(112, "div");
			__builder.AddAttribute(113, "class", "col3__envhead t-label");
			__builder.AddContent(114, (Environments.Count == 1) ? "Environment" : "Environments");
			__builder.CloseElement();
			__builder.AddMarkupContent(115, "\n        ");
			__builder.OpenElement(116, "div");
			__builder.AddAttribute(117, "class", "col3__list " + text2);
			foreach (CardDto e in Environments)
			{
				string[] ids2 = new string[2]
				{
					e.UniqueId.ToString(),
					e.CardId
				};
				bool targetable2 = Targeting.IsTargetable(ids2);
				bool actionable2 = !Targeting.Active && ((UsableIds != null) ? UsableIds.Contains(e.UniqueId.ToString()) : e.CanUseAbility);
				__builder.OpenElement(118, "div");
				__builder.AddAttribute(119, "class", "side-item");
				__builder.AddAttribute(120, "data-uid", e.UniqueId);
				__builder.OpenElement(121, "button");
				__builder.AddAttribute(122, "type", "button");
				__builder.AddAttribute(123, "class", "side side--flat " + (targetable2 ? "is-targetable" : "") + " " + (actionable2 ? "is-actionable" : ""));
				__builder.AddAttribute(124, "aria-label", ExtraLabel(e) + (actionable2 ? ", ability available" : ", tap to read"));
				__builder.AddAttribute(125, "title", actionable2 ? ("Use " + e.Name + "'s ability") : null);
				__builder.AddAttribute(126, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Task result = ((!targetable2) ? ((!actionable2) ? Read(e.ImageUrl, e.Name, wide: false) : OnUseAbility.InvokeAsync(e)) : Targeting.Pick(ids2));
					return result;
				}));
				__builder.AddAttribute(127, "data-peek");
				__builder.AddAttribute(128, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs ev) => Peek?.HoverAt(JS, ev.ClientX, ev.ClientY, e.ImageUrl, e.Name, wide: false)));
				__builder.AddAttribute(129, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Peek?.Clear();
				}));
				__builder.AddAttribute(130, "oncontextmenu", EventCallback.Factory.Create(this, (MouseEventArgs ev) => Context(ev, e.ImageUrl, e.Name, wide: false, targetable2, e.Type, actionable2 ? ((Func<Task>)(() => OnUseAbility.InvokeAsync(e))) : null)));
				__builder.AddEventPreventDefaultAttribute(131, "oncontextmenu", value: true);
				__builder.AddAttribute(132, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs ev) => Peek?.BeginPress(e.ImageUrl, e.Name, wide: false, ev.PointerType)));
				__builder.AddAttribute(133, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.AddAttribute(134, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				if (!string.IsNullOrEmpty(e.ImageUrl))
				{
					__builder.OpenElement(135, "img");
					__builder.AddAttribute(136, "class", "side__art");
					__builder.AddAttribute(137, "src", e.ImageUrl);
					__builder.AddAttribute(138, "alt");
					__builder.CloseElement();
				}
				__builder.OpenElement(139, "span");
				__builder.AddAttribute(140, "class", "side__body");
				__builder.OpenElement(141, "span");
				__builder.AddAttribute(142, "class", "side__name");
				__builder.AddAttribute(143, "translate", "no");
				__builder.AddContent(144, e.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(145, "\n                ");
				__builder.AddMarkupContent(146, "<span class=\"side__kind t-label\">Environment</span>");
				if (!string.IsNullOrEmpty(e.OwnerName))
				{
					__builder.OpenElement(147, "span");
					__builder.AddAttribute(148, "class", "side__owner t-label");
					__builder.OpenElement(149, "span");
					__builder.AddAttribute(150, "class", "side__owner-lead");
					__builder.AddContent(151, IsSpell(e) ? "Applies to " : "");
					__builder.CloseElement();
					__builder.AddContent(152, e.OwnerName);
					__builder.OpenElement(153, "span");
					__builder.AddAttribute(154, "class", "side__owner-lead");
					__builder.AddContent(155, IsSpell(e) ? "" : "'s play area");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(156, "\n            ");
				__builder.OpenElement(157, "span");
				__builder.AddAttribute(158, "style", "margin-left:auto;display:flex;gap:4px;flex:none;align-items:center");
				foreach (TokenDto item2 in e.Tokens.Where((TokenDto t) => t.Count > 0))
				{
					__builder.OpenComponent<Token>(159);
					__builder.AddComponentParameter(160, "Icon", "threat");
					__builder.AddComponentParameter(161, "Count", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(item2.Count));
					__builder.AddComponentParameter(162, "Tooltip", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(item2.Type));
					__builder.CloseComponent();
				}
				if (actionable2)
				{
					__builder.AddMarkupContent(163, "<span class=\"zone__dot\" aria-hidden=\"true\"></span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
				List<CardDto> attachedCards = e.AttachedCards;
				if (attachedCards != null && attachedCards.Count > 0)
				{
					__builder.OpenElement(164, "div");
					__builder.AddAttribute(165, "class", "side__attached");
					__builder.OpenComponent<Attached>(166);
					__builder.AddComponentParameter(167, "Cards", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(e.AttachedCards));
					__builder.AddComponentParameter(168, "Targeting", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(Targeting));
					__builder.AddComponentParameter(169, "OnUseAbility", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnUseAbility)));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(170, "\n\n    ");
		__builder.OpenComponent<EvidenceDossier>(171);
		__builder.AddComponentParameter(172, "Dossier", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(Evidence));
		__builder.CloseComponent();
		__builder.AddMarkupContent(173, "\n\n    ");
		__builder.OpenComponent<MissionZone>(174);
		__builder.AddComponentParameter(175, "Mission", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(Mission));
		__builder.CloseComponent();
		__builder.AddMarkupContent(176, "\n\n    ");
		__builder.OpenElement(177, "div");
		__builder.AddAttribute(178, "class", "stacks");
		if (CanPeekTop)
		{
			__builder.OpenElement(179, "button");
			__builder.AddAttribute(180, "type", "button");
			__builder.AddAttribute(181, "data-peek-through");
			__builder.AddAttribute(182, "class", "stacks__item stacks__item--pile stacks__item--open is-peekable");
			__builder.AddAttribute(183, "title", "Look at the top card of the encounter deck");
			__builder.AddAttribute(184, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("encounter-top")));
			__builder.OpenComponent<PileFace>(185);
			__builder.AddComponentParameter(186, "Kind", "encounter");
			__builder.AddComponentParameter(187, "Count", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EncounterDeck));
			__builder.AddComponentParameter(188, "Label", "Encounter");
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		else if (CanBrowseDeck)
		{
			__builder.OpenElement(189, "button");
			__builder.AddAttribute(190, "type", "button");
			__builder.AddAttribute(191, "data-peek-through");
			__builder.AddAttribute(192, "class", "stacks__item stacks__item--pile stacks__item--open");
			__builder.AddAttribute(193, "disabled", EncounterDeck == 0);
			__builder.AddAttribute(194, "title", "See what's left in the encounter deck (by type, not draw order)");
			__builder.AddAttribute(195, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("encounter-deck")));
			__builder.OpenComponent<PileFace>(196);
			__builder.AddComponentParameter(197, "Kind", "encounter");
			__builder.AddComponentParameter(198, "Count", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EncounterDeck));
			__builder.AddComponentParameter(199, "Label", "Encounter");
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(200, "div");
			__builder.AddAttribute(201, "class", "stacks__item stacks__item--pile");
			__builder.OpenComponent<PileFace>(202);
			__builder.AddComponentParameter(203, "Kind", "encounter");
			__builder.AddComponentParameter(204, "Count", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EncounterDeck));
			__builder.AddComponentParameter(205, "Label", "Encounter");
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		CardDto topCard = TopCard;
		if (topCard != null)
		{
			__builder.OpenElement(206, "div");
			__builder.AddAttribute(207, "class", "stacks__item stacks__item--top");
			__builder.AddAttribute(208, "data-peek-through");
			__builder.OpenComponent<Card>(209);
			__builder.AddComponentParameter(210, "Art", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(topCard.ImageUrl));
			__builder.AddComponentParameter(211, "Name", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(topCard.Name));
			__builder.AddComponentParameter(212, "Size", "mini");
			__builder.AddComponentParameter(213, "ShowName", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(214, "Wide", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(CardShape.IsWide(topCard.Type)));
			__builder.AddComponentParameter(215, "AriaLabel", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck("Top of the encounter deck: " + topCard.Name));
			__builder.CloseComponent();
			__builder.AddMarkupContent(216, "\n                ");
			__builder.AddMarkupContent(217, "<div class=\"t-label\">Next encounter</div>");
			__builder.CloseElement();
		}
		__builder.OpenElement(218, "button");
		__builder.AddAttribute(219, "type", "button");
		__builder.AddAttribute(220, "data-peek-through");
		__builder.AddAttribute(221, "class", "stacks__item stacks__item--pile stacks__item--open");
		__builder.AddAttribute(222, "disabled", EncounterDiscard == 0);
		CardDto discardTop = DiscardTop;
		__builder.AddAttribute(223, "title", (discardTop != null) ? ("Look through the encounter discard pile (top card: " + discardTop.Name + ")") : "Look through the encounter discard pile");
		__builder.AddAttribute(224, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("encounter-discard")));
		__builder.OpenComponent<PileFace>(225);
		__builder.AddComponentParameter(226, "Kind", "encounter");
		__builder.AddComponentParameter(227, "Count", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(EncounterDiscard));
		__builder.AddComponentParameter(228, "Top", Microsoft.AspNetCore.Components.CompilerServices.RuntimeHelpers.TypeCheck(DiscardTop));
		__builder.AddComponentParameter(229, "Label", "Discard");
		__builder.CloseComponent();
		__builder.CloseElement();
		if (SetAside > 0)
		{
			__builder.OpenElement(230, "button");
			__builder.AddAttribute(231, "type", "button");
			__builder.AddAttribute(232, "data-peek-through");
			__builder.AddAttribute(233, "class", "stacks__item stacks__item--pile stacks__item--open");
			__builder.AddAttribute(234, "title", "Look at the set-aside cards");
			__builder.AddAttribute(235, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("set-aside")));
			__builder.OpenElement(236, "div");
			__builder.AddAttribute(237, "class", "stacks__n");
			__builder.AddContent(238, SetAside);
			__builder.CloseElement();
			__builder.AddMarkupContent(239, "\n                ");
			__builder.AddMarkupContent(240, "<div class=\"t-label\">Set aside</div>");
			__builder.CloseElement();
		}
		if (CollectionCount > 0)
		{
			__builder.OpenElement(241, "button");
			__builder.AddAttribute(242, "type", "button");
			__builder.AddAttribute(243, "data-peek-through");
			__builder.AddAttribute(244, "class", "stacks__item stacks__item--open " + ((CollectionCount >= CollectionLimit - 1) ? "is-urgent" : ""));
			__builder.AddAttribute(245, "title", $"Look at what is in the Collection - {CollectionLimit} and the players lose");
			__builder.AddAttribute(246, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("collection")));
			__builder.OpenElement(247, "div");
			__builder.AddAttribute(248, "class", "stacks__n");
			__builder.AddContent(249, CollectionCount);
			__builder.OpenElement(250, "span");
			__builder.AddAttribute(251, "class", "t-num__of");
			__builder.AddContent(252, "/");
			__builder.AddContent(253, CollectionLimit);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(254, "\n                ");
			__builder.AddMarkupContent(255, "<div class=\"t-label\">Collection</div>");
			__builder.CloseElement();
		}
		if (StoneDeck > 0 || StoneDiscard > 0)
		{
			__builder.OpenElement(256, "button");
			__builder.AddAttribute(257, "type", "button");
			__builder.AddAttribute(258, "data-peek-through");
			__builder.AddAttribute(259, "class", "stacks__item stacks__item--open");
			__builder.AddAttribute(260, "title", "Look at the Infinity Stones, still in the deck and already resolved");
			__builder.AddAttribute(261, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("stones")));
			__builder.OpenElement(262, "div");
			__builder.AddAttribute(263, "class", "stacks__n");
			__builder.AddContent(264, StoneDeck);
			__builder.OpenElement(265, "span");
			__builder.AddAttribute(266, "class", "t-num__of");
			__builder.AddContent(267, "/");
			__builder.AddContent(268, StoneDeck + StoneDiscard);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(269, "\n                ");
			__builder.AddMarkupContent(270, "<div class=\"t-label\">Stones</div>");
			__builder.CloseElement();
		}
		if (HoldingCells > 0)
		{
			__builder.OpenElement(271, "div");
			__builder.AddAttribute(272, "class", "stacks__item");
			__builder.AddAttribute(273, "title", "Holding Cells left, the face-up one included - M.O.D.O.K. cannot be defeated while any remain");
			__builder.OpenElement(274, "div");
			__builder.AddAttribute(275, "class", "stacks__n");
			__builder.AddContent(276, HoldingCells);
			__builder.CloseElement();
			__builder.AddMarkupContent(277, "\n                ");
			__builder.AddMarkupContent(278, "<div class=\"t-label\">Cells</div>");
			__builder.CloseElement();
		}
		if (PortalDeck > 0)
		{
			__builder.OpenElement(279, "div");
			__builder.AddAttribute(280, "class", "stacks__item");
			__builder.AddAttribute(281, "title", "Portal deck. Leyline Network reveals the top card each time a main scheme is completed.");
			__builder.OpenElement(282, "div");
			__builder.AddAttribute(283, "class", "stacks__n");
			__builder.AddContent(284, PortalDeck);
			__builder.CloseElement();
			__builder.AddMarkupContent(285, "\n                ");
			__builder.AddMarkupContent(286, "<div class=\"t-label\">Portals</div>");
			__builder.CloseElement();
		}
		if (Victory > 0)
		{
			__builder.OpenElement(287, "button");
			__builder.AddAttribute(288, "type", "button");
			__builder.AddAttribute(289, "data-peek-through");
			__builder.AddAttribute(290, "class", "stacks__item stacks__item--open");
			__builder.AddAttribute(291, "title", "Look at the victory display");
			__builder.AddAttribute(292, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("victory")));
			__builder.OpenElement(293, "div");
			__builder.AddAttribute(294, "class", "stacks__n");
			__builder.AddContent(295, Victory);
			__builder.CloseElement();
			__builder.AddMarkupContent(296, "\n                ");
			__builder.AddMarkupContent(297, "<div class=\"t-label\">Victory</div>");
			__builder.CloseElement();
		}
		if (Removed > 0)
		{
			__builder.OpenElement(298, "button");
			__builder.AddAttribute(299, "type", "button");
			__builder.AddAttribute(300, "data-peek-through");
			__builder.AddAttribute(301, "class", "stacks__item stacks__item--open");
			__builder.AddAttribute(302, "title", "Look at the cards removed from the game");
			__builder.AddAttribute(303, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("removed")));
			__builder.OpenElement(304, "div");
			__builder.AddAttribute(305, "class", "stacks__n");
			__builder.AddContent(306, Removed);
			__builder.CloseElement();
			__builder.AddMarkupContent(307, "\n                ");
			__builder.AddMarkupContent(308, "<div class=\"t-label\">Removed</div>");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static bool IsSpell(CardDto c)
	{
		return (c.Keywords?.Contains("Spell") ?? false) || (c.Traits?.Contains("Spell") ?? false);
	}

	private static string ExtraLabel(CardDto c)
	{
		List<string> list = (from t in c.Tokens
			where t.Count > 0
			select $"{t.Count} {t.Type}").ToList();
		string text;
		if (string.IsNullOrEmpty(c.OwnerName))
		{
			text = "Environment";
		}
		else
		{
			text = (IsSpell(c) ? ("Spell, applies to " + c.OwnerName) : ("Environment in " + c.OwnerName + "'s play area"));
		}
		if (list.Count != 0)
		{
			return $"{c.Name}, {text}, {string.Join(", ", list)}";
		}
		return c.Name + ", " + text;
	}

	private async Task Context(MouseEventArgs ev, string? art, string? name, bool wide, bool targetable, string? subtitle, Func<Task>? use)
	{
		if (!targetable && MenuHost != null && !string.IsNullOrEmpty(art))
		{
			CardMenuRequest cardMenuRequest = new CardMenuRequest
			{
				Art = art,
				Name = name,
				Wide = wide,
				Subtitle = subtitle,
				X = ev.ClientX,
				Y = ev.ClientY
			};
			if (use != null)
			{
				cardMenuRequest.Actions.Add(new CardMenuAction("Use ability", "ability", use, "Use " + name + "'s ability"));
			}
			Peek?.Clear();
			if (await MenuHost.TryOpen(JS, cardMenuRequest))
			{
				return;
			}
		}
		ShowOtherSide(art, name, wide);
	}

	private void ShowOtherSide(string? art, string? name, bool wide)
	{
		if (Peek != null && !string.IsNullOrEmpty(art))
		{
			Peek.SetFace(art, hideFlip: false, null, thirdSide: false);
			if (Peek.CanFlip)
			{
				Peek.Pin(art, name, wide);
				Peek.Flip();
			}
		}
	}

	private static string Label(SchemeStateDto s)
	{
		string value = s.ThreatLimit?.ToString() ?? "no limit";
		DefaultInterpolatedStringHandler defaultInterpolatedStringHandler = new DefaultInterpolatedStringHandler(26, 5);
		defaultInterpolatedStringHandler.AppendFormatted(s.Name);
		defaultInterpolatedStringHandler.AppendLiteral(", side scheme, ");
		defaultInterpolatedStringHandler.AppendFormatted(s.Threat);
		defaultInterpolatedStringHandler.AppendLiteral(" of ");
		defaultInterpolatedStringHandler.AppendFormatted(value);
		defaultInterpolatedStringHandler.AppendLiteral(" threat");
		defaultInterpolatedStringHandler.AppendFormatted(s.Crisis ? ", crisis" : "");
		int? cardsLeft = s.CardsLeft;
		string value2;
		if (cardsLeft.HasValue)
		{
			int valueOrDefault = cardsLeft.GetValueOrDefault();
			value2 = $", {valueOrDefault} {s.CardsLeftLabel}";
		}
		else
		{
			value2 = "";
		}
		defaultInterpolatedStringHandler.AppendFormatted(value2);
		return defaultInterpolatedStringHandler.ToStringAndClear();
	}

	private Task Read(string? art, string? name, bool wide)
	{
		if (Peek == null || string.IsNullOrEmpty(art))
		{
			return Task.CompletedTask;
		}
		Peek.SetFace(art, hideFlip: false, null, thirdSide: false);
		Peek.Pin(art, name ?? "", wide);
		return Task.CompletedTask;
	}
}
