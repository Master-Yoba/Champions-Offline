using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class VillainStage : ComponentBase
{
	private ElementReference _stage;

	[Parameter]
	[EditorRequired]
	public VillainStateDto Villain { get; set; } = new VillainStateDto();

	[Parameter]
	public VillainTheme Theme { get; set; } = VillainThemes.Default;

	[Parameter]
	public BoardTargeting Targeting { get; set; } = BoardTargeting.None;

	[Parameter]
	public int BoostCards { get; set; }

	[Parameter]
	public bool MultipleVillains { get; set; }

	[Parameter]
	public EventCallback<CardDto> OnUseAbility { get; set; }

	[Parameter]
	public IReadOnlySet<string>? UsableAttachmentIds { get; set; }

	[Parameter]
	public int EncounterDeck { get; set; }

	[Parameter]
	public int EncounterDiscard { get; set; }

	[Parameter]
	public CardDto? DiscardTop { get; set; }

	[Parameter]
	public int SetAside { get; set; }

	[Parameter]
	public bool CanBrowseDeck { get; set; } = true;

	[Parameter]
	public bool CanPeekTop { get; set; }

	[Parameter]
	public EventCallback<string> OnOpenPile { get; set; }

	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	private string?[] Ids => new string[3]
	{
		"villain",
		Villain.VillainId,
		Villain.UniqueId.ToString()
	};

	private int NameSize
	{
		get
		{
			int num = Villain.Name?.Length ?? 0;
			if (num <= 13)
			{
				if (num > 6)
				{
					if (num <= 9)
					{
						return 44;
					}
					return 34;
				}
				return 54;
			}
			if (num <= 18)
			{
				return 26;
			}
			return 20;
		}
	}

	[Parameter]
	public bool Acting { get; set; }

	private bool Clickable => Targeting.IsTargetable(Ids);

	[CascadingParameter]
	public CardMenuHost? MenuHost { get; set; }

	private string PickCss
	{
		get
		{
			if (!Clickable)
			{
				return "";
			}
			return "is-pickable";
		}
	}

	private string Label
	{
		get
		{
			string value;
			if (Villain.NoHitPoints)
			{
				value = "no hit points";
			}
			else if (Villain.MaxHealth != int.MaxValue)
			{
				value = $"{Villain.Health} of {Villain.MaxHealth} health";
			}
			else
			{
				value = ((Villain.Health == int.MaxValue) ? "unlimited health" : $"{Villain.Health} health");
			}
			List<string> list = new List<string>();
			if (Villain.Stunned)
			{
				list.Add("stunned");
			}
			if (Villain.Confused)
			{
				list.Add("confused");
			}
			if (Villain.Tough)
			{
				list.Add("tough");
			}
			if (Villain.Cloaked)
			{
				list.Add((Villain.CloakedCount > 1) ? $"{Villain.CloakedCount} cloaked" : "cloaked");
			}
			if (Villain.Dazed)
			{
				list.Add("dazed");
			}
			List<CardDto> attachments = Villain.Attachments;
			if (attachments != null && attachments.Count > 0)
			{
				list.Add("attached: " + string.Join(", ", Villain.Attachments.Select((CardDto a) => a.Name)));
			}
			string value2 = ((list.Count > 0) ? (", " + string.Join(", ", list)) : "");
			return $"{Villain.Name}, {StageSpoken}, {value}, attack {Villain.Attack}, scheme {Villain.Scheme}{value2}";
		}
	}

	private string StageText
	{
		get
		{
			string stageLabel = Villain.StageLabel;
			if (stageLabel == null || stageLabel.Length <= 0)
			{
				return $"Stage {Villain.Stage}";
			}
			return stageLabel;
		}
	}

	private string StageSpoken
	{
		get
		{
			string stageLabel = Villain.StageLabel;
			if (stageLabel == null || stageLabel.Length <= 0)
			{
				return $"stage {Villain.Stage}";
			}
			return "side " + stageLabel;
		}
	}

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "stage");
		__builder.AddAttribute(2, "data-nameplate", Theme.Nameplate);
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "stage__id");
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "stage__id-top " + PickCss);
		__builder.AddAttribute(7, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Pick));
		__builder.OpenElement(8, "span");
		__builder.AddAttribute(9, "class", "stage__name");
		__builder.AddAttribute(10, "translate", "no");
		__builder.AddAttribute(11, "style", "--name-px:" + NameSize);
		__builder.AddContent(12, Villain.Name);
		__builder.CloseElement();
		__builder.AddMarkupContent(13, "\n            ");
		__builder.OpenElement(14, "span");
		__builder.AddAttribute(15, "class", "stage__stage");
		__builder.AddContent(16, StageText);
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(Villain.AltArtCaption))
		{
			__builder.OpenElement(17, "span");
			__builder.AddAttribute(18, "class", "stage__stage stage__stage--alt");
			__builder.AddAttribute(19, "title", "Alternate art, earned: " + Villain.AltArtCaption);
			__builder.AddContent(20, "Alt art");
			__builder.CloseElement();
		}
		if (MultipleVillains && Villain.IsActiveVillain)
		{
			__builder.AddMarkupContent(21, "<span class=\"stage__stage stage__stage--active\" title=\"Holds the active counter - this is the villain that activates\">Active</span>");
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(22, "\n\n        ");
		__builder.OpenElement(23, "div");
		__builder.AddAttribute(24, "class", "stage__piles");
		if (CanPeekTop)
		{
			__builder.OpenElement(25, "button");
			__builder.AddAttribute(26, "type", "button");
			__builder.AddAttribute(27, "class", "pile-mini pile-mini--open is-peekable");
			__builder.AddAttribute(28, "data-encounter-deck");
			__builder.AddAttribute(29, "data-peek-through");
			__builder.AddAttribute(30, "title", "Look at the top card of the encounter deck");
			__builder.AddAttribute(31, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("encounter-top")));
			__builder.OpenComponent<PileFace>(32);
			__builder.AddComponentParameter(33, "Kind", "encounter");
			__builder.AddComponentParameter(34, "Count", RuntimeHelpers.TypeCheck(EncounterDeck));
			__builder.AddComponentParameter(35, "Label", "Enc");
			__builder.AddComponentParameter(36, "LabelClass", "pile-mini__l");
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		else if (CanBrowseDeck)
		{
			__builder.OpenElement(37, "button");
			__builder.AddAttribute(38, "type", "button");
			__builder.AddAttribute(39, "class", "pile-mini pile-mini--open");
			__builder.AddAttribute(40, "data-encounter-deck");
			__builder.AddAttribute(41, "data-peek-through");
			__builder.AddAttribute(42, "disabled", EncounterDeck == 0);
			__builder.AddAttribute(43, "title", "See what's left in the encounter deck (by type, not draw order)");
			__builder.AddAttribute(44, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("encounter-deck")));
			__builder.OpenComponent<PileFace>(45);
			__builder.AddComponentParameter(46, "Kind", "encounter");
			__builder.AddComponentParameter(47, "Count", RuntimeHelpers.TypeCheck(EncounterDeck));
			__builder.AddComponentParameter(48, "Label", "Enc");
			__builder.AddComponentParameter(49, "LabelClass", "pile-mini__l");
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(50, "div");
			__builder.AddAttribute(51, "class", "pile-mini");
			__builder.AddAttribute(52, "title", "Encounter deck");
			__builder.AddAttribute(53, "data-encounter-deck");
			__builder.OpenComponent<PileFace>(54);
			__builder.AddComponentParameter(55, "Kind", "encounter");
			__builder.AddComponentParameter(56, "Count", RuntimeHelpers.TypeCheck(EncounterDeck));
			__builder.AddComponentParameter(57, "Label", "Enc");
			__builder.AddComponentParameter(58, "LabelClass", "pile-mini__l");
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.OpenElement(59, "button");
		__builder.AddAttribute(60, "type", "button");
		__builder.AddAttribute(61, "class", "pile-mini pile-mini--open");
		__builder.AddAttribute(62, "data-peek-through");
		__builder.AddAttribute(63, "disabled", EncounterDiscard == 0);
		CardDto discardTop = DiscardTop;
		__builder.AddAttribute(64, "title", (discardTop != null) ? ("Look through the encounter discard pile (top card: " + discardTop.Name + ")") : "Look through the encounter discard pile");
		__builder.AddAttribute(65, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("encounter-discard")));
		__builder.OpenComponent<PileFace>(66);
		__builder.AddComponentParameter(67, "Kind", "encounter");
		__builder.AddComponentParameter(68, "Count", RuntimeHelpers.TypeCheck(EncounterDiscard));
		__builder.AddComponentParameter(69, "Top", RuntimeHelpers.TypeCheck(DiscardTop));
		__builder.AddComponentParameter(70, "Label", "Disc");
		__builder.AddComponentParameter(71, "LabelClass", "pile-mini__l");
		__builder.CloseComponent();
		__builder.CloseElement();
		if (SetAside > 0)
		{
			__builder.OpenElement(72, "button");
			__builder.AddAttribute(73, "type", "button");
			__builder.AddAttribute(74, "class", "pile-mini pile-mini--open");
			__builder.AddAttribute(75, "data-peek-through");
			__builder.AddAttribute(76, "title", "Look at the set-aside cards");
			__builder.AddAttribute(77, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnOpenPile.InvokeAsync("set-aside")));
			__builder.OpenElement(78, "span");
			__builder.AddAttribute(79, "class", "pile-mini__n");
			__builder.AddContent(80, SetAside);
			__builder.CloseElement();
			__builder.AddMarkupContent(81, "\n                    ");
			__builder.AddMarkupContent(82, "<span class=\"pile-mini__l\">Aside</span>");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(83, "\n\n    ");
		__builder.OpenElement(84, "div");
		__builder.AddAttribute(85, "data-uid", Villain.UniqueId);
		__builder.AddAttribute(86, "class", "stage__frame " + (Targeting.IsChosen(Ids) ? "is-target" : "") + " " + (Targeting.IsTargetable(Ids) ? "is-targetable" : "") + " " + (Acting ? "is-acting" : ""));
		__builder.AddAttribute(87, "role", Clickable ? "button" : "img");
		__builder.AddAttribute(88, "tabindex", (!Clickable) ? (-1) : 0);
		__builder.AddAttribute(89, "aria-label", Label);
		__builder.AddAttribute(90, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Pick));
		__builder.AddAttribute(91, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PeekStage));
		__builder.AddAttribute(92, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Peek?.Clear();
		}));
		__builder.AddAttribute(93, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => Peek?.BeginPress(Villain.ImageUrl, Villain.Name, wide: false, e.PointerType)));
		__builder.AddAttribute(94, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
		{
			Peek?.EndPress();
		}));
		__builder.AddAttribute(95, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
		{
			Peek?.EndPress();
		}));
		__builder.AddAttribute(96, "oncontextmenu", EventCallback.Factory.Create((object)this, (Func<MouseEventArgs, Task>)Context));
		__builder.AddEventPreventDefaultAttribute(97, "oncontextmenu", Peek != null && !string.IsNullOrEmpty(Villain.ImageUrl));
		__builder.AddElementReferenceCapture(98, (ElementReference __value) =>
		{
			_stage = __value;
		});
		if (!string.IsNullOrEmpty(Villain.ImageUrl))
		{
			__builder.OpenElement(99, "img");
			__builder.AddAttribute(100, "class", "stage__art");
			__builder.AddAttribute(101, "src", Villain.ImageUrl);
			__builder.AddAttribute(102, "alt");
			__builder.CloseElement();
		}
		__builder.OpenElement(103, "div");
		__builder.AddAttribute(104, "class", "stage__markers");
		if (Villain.StunnedCount > 0)
		{
			__builder.OpenComponent<StatusMarker>(105);
			__builder.AddComponentParameter(106, "Named", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(107, "Type", "stunned");
			__builder.AddComponentParameter(108, "Count", RuntimeHelpers.TypeCheck(Villain.StunnedCount));
			__builder.AddComponentParameter(109, "Active", RuntimeHelpers.TypeCheck(Villain.Stunned));
			__builder.AddComponentParameter(110, "Large", RuntimeHelpers.TypeCheck(value: true));
			__builder.CloseComponent();
		}
		if (Villain.ConfusedCount > 0)
		{
			__builder.OpenComponent<StatusMarker>(111);
			__builder.AddComponentParameter(112, "Named", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(113, "Type", "confused");
			__builder.AddComponentParameter(114, "Count", RuntimeHelpers.TypeCheck(Villain.ConfusedCount));
			__builder.AddComponentParameter(115, "Active", RuntimeHelpers.TypeCheck(Villain.Confused));
			__builder.AddComponentParameter(116, "Large", RuntimeHelpers.TypeCheck(value: true));
			__builder.CloseComponent();
		}
		if (Villain.Tough)
		{
			__builder.OpenComponent<StatusMarker>(117);
			__builder.AddComponentParameter(118, "Named", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(119, "Type", "tough");
			__builder.AddComponentParameter(120, "Count", RuntimeHelpers.TypeCheck(Math.Max(1, Villain.ToughCount)));
			__builder.AddComponentParameter(121, "Large", RuntimeHelpers.TypeCheck(value: true));
			__builder.CloseComponent();
		}
		if (Villain.Weakened)
		{
			__builder.OpenComponent<StatusMarker>(122);
			__builder.AddComponentParameter(123, "Named", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(124, "Type", "weakened");
			__builder.AddComponentParameter(125, "Large", RuntimeHelpers.TypeCheck(value: true));
			__builder.CloseComponent();
		}
		if (Villain.Empowered)
		{
			__builder.OpenComponent<StatusMarker>(126);
			__builder.AddComponentParameter(127, "Named", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(128, "Type", "empowered");
			__builder.AddComponentParameter(129, "Large", RuntimeHelpers.TypeCheck(value: true));
			__builder.CloseComponent();
		}
		if (Villain.Cloaked)
		{
			__builder.OpenComponent<StatusMarker>(130);
			__builder.AddComponentParameter(131, "Named", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(132, "Type", "cloaked");
			__builder.AddComponentParameter(133, "Count", RuntimeHelpers.TypeCheck(Math.Max(1, Villain.CloakedCount)));
			__builder.AddComponentParameter(134, "Large", RuntimeHelpers.TypeCheck(value: true));
			__builder.CloseComponent();
		}
		if (Villain.Dazed)
		{
			__builder.OpenComponent<StatusMarker>(135);
			__builder.AddComponentParameter(136, "Named", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(137, "Type", "dazed");
			__builder.AddComponentParameter(138, "Large", RuntimeHelpers.TypeCheck(value: true));
			__builder.CloseComponent();
		}
		if (Villain.Retaliate > 0)
		{
			__builder.OpenComponent<StatusMarker>(139);
			__builder.AddComponentParameter(140, "Named", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(141, "Type", "retaliate");
			__builder.AddComponentParameter(142, "Count", RuntimeHelpers.TypeCheck(Villain.Retaliate));
			__builder.AddComponentParameter(143, "Large", RuntimeHelpers.TypeCheck(value: true));
			__builder.CloseComponent();
		}
		__builder.OpenComponent<KeywordChip>(144);
		__builder.AddComponentParameter(145, "Keywords", RuntimeHelpers.TypeCheck(Villain.ActiveKeywords));
		__builder.CloseComponent();
		List<CardDto> otherForms = Villain.OtherForms;
		if (otherForms != null && otherForms.Count > 0)
		{
			__builder.OpenElement(146, "span");
			__builder.AddAttribute(147, "class", "stage__forms");
			__builder.AddMarkupContent(148, "<span class=\"stage__forms-label\">Other forms</span>");
			foreach (CardDto f in otherForms)
			{
				__builder.OpenElement(149, "button");
				__builder.AddAttribute(150, "type", "button");
				__builder.AddAttribute(151, "class", "stage__form");
				__builder.AddAttribute(152, "translate", "no");
				__builder.AddAttribute(153, "data-peek");
				__builder.AddAttribute(154, "title", f.Name + " form - hover or press to read it");
				__builder.AddEventStopPropagationAttribute(155, "onclick", value: true);
				__builder.AddAttribute(156, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => Peek?.HoverAt(JS, e.ClientX, e.ClientY, f.ImageUrl, f.Name, wide: false)));
				__builder.AddAttribute(157, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Peek?.Clear();
				}));
				__builder.AddAttribute(158, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => Peek?.BeginPress(f.ImageUrl, f.Name, wide: false, e.PointerType)));
				__builder.AddAttribute(159, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.AddAttribute(160, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.AddContent(161, f.Name);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		List<CardDto> attachments = Villain.Attachments;
		if (attachments != null && attachments.Count > 0)
		{
			__builder.OpenElement(162, "span");
			__builder.AddAttribute(163, "class", "stage__attach-count");
			__builder.AddAttribute(164, "title", string.Join(", ", attachments.Select((CardDto a) => a.Name)));
			__builder.AddContent(165, attachments.Count);
			__builder.AddMarkupContent(166, " attached\n                ");
			__builder.CloseElement();
		}
		if (BoostCards > 0)
		{
			__builder.OpenComponent<Token>(167);
			__builder.AddComponentParameter(168, "Icon", "boost");
			__builder.AddComponentParameter(169, "Count", RuntimeHelpers.TypeCheck(BoostCards));
			__builder.AddComponentParameter(170, "Variant", "boost");
			__builder.AddComponentParameter(171, "Label", "boost");
			__builder.AddComponentParameter(172, "ShowLabel", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(173, "Tooltip", RuntimeHelpers.TypeCheck(FacedownBoost.Tip(BoostCards)));
			__builder.CloseComponent();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		List<CardDto> attachments2 = Villain.Attachments;
		if (attachments2 != null && attachments2.Count > 0)
		{
			__builder.OpenElement(174, "div");
			__builder.AddAttribute(175, "class", "stage__attachments " + PickCss);
			__builder.AddAttribute(176, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Pick));
			__builder.OpenComponent<Attached>(177);
			__builder.AddComponentParameter(178, "Cards", RuntimeHelpers.TypeCheck(Villain.Attachments));
			__builder.AddComponentParameter(179, "Targeting", RuntimeHelpers.TypeCheck(Targeting));
			__builder.AddComponentParameter(180, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnUseAbility)));
			__builder.AddComponentParameter(181, "UsableIds", RuntimeHelpers.TypeCheck(UsableAttachmentIds));
			__builder.AddComponentParameter(182, "OnHostPick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, Clickable ? EventCallback.Factory.Create((object)this, (Func<Task>)Pick) : default(EventCallback))));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.OpenElement(183, "div");
		__builder.AddAttribute(184, "class", "stage__readout");
		__builder.OpenElement(185, "div");
		__builder.AddAttribute(186, "class", "stage__hp " + PickCss);
		__builder.AddAttribute(187, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Pick));
		if (Villain.NoHitPoints)
		{
			__builder.AddMarkupContent(188, "<div class=\"counter counter--villain\" role=\"img\" aria-label=\"No hit points\"><span class=\"counter__n t-num--2xl\"><span aria-hidden=\"true\">&ndash;</span></span></div>");
		}
		else
		{
			__builder.OpenComponent<Counter>(189);
			__builder.AddComponentParameter(190, "Value", RuntimeHelpers.TypeCheck(Villain.Health));
			__builder.AddComponentParameter(191, "Max", RuntimeHelpers.TypeCheck(Villain.MaxHealth));
			__builder.AddComponentParameter(192, "Kind", "villain");
			__builder.AddComponentParameter(193, "Size", "2xl");
			__builder.CloseComponent();
		}
		__builder.OpenComponent<FloatNum>(194);
		__builder.AddComponentParameter(195, "Id", RuntimeHelpers.TypeCheck(Villain.UniqueId.ToString()));
		__builder.CloseComponent();
		if (Villain.MaxHealth != int.MaxValue && Targeting.IsTargetable(Ids))
		{
			int? num = Targeting.Resulting(Villain.Health, Villain.Tough);
			if (num.HasValue)
			{
				int valueOrDefault = num.GetValueOrDefault();
				__builder.OpenElement(196, "span");
				__builder.AddAttribute(197, "class", "consequence");
				__builder.AddContent(198, "→ ");
				__builder.AddContent(199, valueOrDefault);
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(200, "\n\n    ");
		__builder.OpenElement(201, "div");
		__builder.AddAttribute(202, "class", "stage__stats " + PickCss);
		__builder.AddAttribute(203, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Pick));
		__builder.OpenComponent<StatReadout>(204);
		__builder.AddComponentParameter(205, "Stat", "sch");
		__builder.AddComponentParameter(206, "Value", RuntimeHelpers.TypeCheck(Villain.Scheme));
		__builder.CloseComponent();
		__builder.AddMarkupContent(207, "\n        ");
		__builder.OpenComponent<StatReadout>(208);
		__builder.AddComponentParameter(209, "Stat", "atk");
		__builder.AddComponentParameter(210, "Value", RuntimeHelpers.TypeCheck(Villain.Attack));
		__builder.CloseComponent();
		foreach (TokenDto item in (Villain.Tokens ?? new List<TokenDto>()).Where((TokenDto t) => t.Count > 0))
		{
			__builder.OpenElement(211, "span");
			__builder.AddAttribute(212, "class", "stage__token");
			__builder.AddAttribute(213, "title", $"{item.Count} {item.Type} counter{((item.Count == 1) ? "" : "s")}");
			__builder.OpenComponent<Token>(214);
			__builder.AddComponentParameter(215, "Icon", "boost");
			__builder.AddComponentParameter(216, "Count", RuntimeHelpers.TypeCheck(item.Count));
			__builder.AddComponentParameter(217, "Tooltip", RuntimeHelpers.TypeCheck($"{item.Count} {item.Type} counter{((item.Count == 1) ? "" : "s")}"));
			__builder.CloseComponent();
			__builder.AddMarkupContent(218, "\n                ");
			__builder.OpenElement(219, "small");
			__builder.AddContent(220, item.Type);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private Task PeekStage()
	{
		if (Peek != null)
		{
			return Peek.HoverElement(JS, _stage, Villain.ImageUrl, Villain.Name, wide: false);
		}
		return Task.CompletedTask;
	}

	private async Task Context(MouseEventArgs e)
	{
		if (Peek == null || string.IsNullOrEmpty(Villain.ImageUrl))
		{
			return;
		}
		if (!Clickable && MenuHost != null)
		{
			CardMenuRequest request = new CardMenuRequest
			{
				Art = Villain.ImageUrl,
				Name = Villain.Name,
				Subtitle = "Villain, " + StageSpoken,
				Scheme = Villain.Scheme,
				Attack = Villain.Attack,
				Health = Villain.Health,
				MaxHealth = Villain.MaxHealth,
				X = e.ClientX,
				Y = e.ClientY
			};
			Peek.Clear();
			if (await MenuHost.TryOpen(JS, request))
			{
				return;
			}
		}
		Peek.SetFace(Villain.ImageUrl, hideFlip: false, null, thirdSide: false);
		if (Peek.CanFlip)
		{
			Peek.Pin(Villain.ImageUrl, Villain.Name, wide: false);
			Peek.Flip();
		}
	}

	private Task Pick()
	{
		if (!Clickable)
		{
			return Task.CompletedTask;
		}
		return Targeting.Pick(Ids);
	}
}
