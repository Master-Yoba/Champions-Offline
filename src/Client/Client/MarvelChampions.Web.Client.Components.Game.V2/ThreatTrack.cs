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

public class ThreatTrack : ComponentBase
{
	private ElementReference _art;

	private string? _lit;

	[CascadingParameter]
	public CardMenuHost? MenuHost { get; set; }

	[Parameter]
	public SchemeStateDto? Scheme { get; set; }

	[Parameter]
	public int Acceleration { get; set; }

	[Parameter]
	public EventCallback<string?> OnIconHover { get; set; }

	[Parameter]
	public BoardTargeting Targeting { get; set; } = BoardTargeting.None;

	[Parameter]
	public IReadOnlySet<string>? UsableIds { get; set; }

	private bool SchemeActionable
	{
		get
		{
			if (Scheme != null && !Targeting.Active)
			{
				if (UsableIds == null)
				{
					return Scheme.CanUseAbility;
				}
				return UsableIds.Contains(Scheme.UniqueId.ToString());
			}
			return false;
		}
	}

	[Parameter]
	public EventCallback<CardDto> OnUseAbility { get; set; }

	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	private string?[] Ids
	{
		get
		{
			if (Scheme != null)
			{
				return new string[4]
				{
					Scheme.UniqueId.ToString(),
					Scheme.SchemeId,
					"main",
					"mainscheme"
				};
			}
			return Array.Empty<string>();
		}
	}

	private bool Unlimited
	{
		get
		{
			SchemeStateDto? scheme = Scheme;
			if (scheme == null)
			{
				return false;
			}
			return scheme.ThreatLimit == int.MaxValue;
		}
	}

	private int Limit
	{
		get
		{
			if (!Unlimited)
			{
				int? num = Scheme?.ThreatLimit;
				if (num.HasValue && num.GetValueOrDefault() > 0)
				{
					return Scheme.ThreatLimit.Value;
				}
			}
			return 0;
		}
	}

	private int Steps
	{
		get
		{
			if (Limit <= 0)
			{
				return Math.Max(1, Scheme?.Threat ?? 1);
			}
			return Math.Min(Limit, 24);
		}
	}

	private int Lit
	{
		get
		{
			if (Limit <= Steps)
			{
				return Scheme?.Threat ?? 0;
			}
			return (int)Math.Round((double)(Scheme?.Threat ?? 0) * (double)Steps / (double)Limit);
		}
	}

	private int? Remaining
	{
		get
		{
			if (Limit <= 0)
			{
				return null;
			}
			return Limit - (Scheme?.Threat ?? 0);
		}
	}

	private bool AdvancesOnComplete
	{
		get
		{
			SchemeStateDto scheme = Scheme;
			if (scheme != null && !scheme.IsFinalStage)
			{
				return scheme.TotalStages > 0;
			}
			return false;
		}
	}

	private int StagesLeft
	{
		get
		{
			if (Scheme != null)
			{
				return Math.Max(0, Scheme.TotalStages - Scheme.Stage);
			}
			return 0;
		}
	}

	private string StageTitle
	{
		get
		{
			if (Scheme != null)
			{
				if (!Scheme.IsFinalStage)
				{
					if (StagesLeft != 0)
					{
						return $"{StagesLeft} more main scheme stage{((StagesLeft == 1) ? "" : "s")} behind this one - completing it advances the scheme, it does not lose the game";
					}
					return "Completing this scheme does not lose the game";
				}
				if (StagesLeft <= 0)
				{
					return "The last main scheme stage - completing this one loses the game";
				}
				return "Completing this stage loses the game, even with stages behind it";
			}
			return string.Empty;
		}
	}

	private bool CanThwart => Targeting.IsTargetable(Ids);

	private bool IsTarget => Targeting.IsChosen(Ids);

	private string BarLabel
	{
		get
		{
			if (Limit > 0)
			{
				return $"{Scheme?.Threat} of {Limit} threat";
			}
			return $"{Scheme?.Threat} threat";
		}
	}

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "track-wrap");
		if (Scheme == null)
		{
			__builder.AddMarkupContent(2, "<div class=\"track track--empty t-label\">No main scheme in play</div>");
		}
		else
		{
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "track " + (CanThwart ? "is-targetable" : ""));
			__builder.AddAttribute(5, "data-uid", Scheme.UniqueId);
			__builder.OpenElement(6, "div");
			__builder.AddAttribute(7, "class", "track__head");
			__builder.OpenElement(8, "div");
			__builder.AddAttribute(9, "class", "track__name");
			__builder.AddAttribute(10, "translate", "no");
			__builder.AddAttribute(11, "title", "Hold to see the scheme; right-click for its other side");
			__builder.AddAttribute(12, "onpointerdown", EventCallback.Factory.Create((object)this, (Func<PointerEventArgs, Task>)PressStart));
			__builder.AddAttribute(13, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
			{
				Peek?.EndPress();
			}));
			__builder.AddAttribute(14, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
			{
				Peek?.EndPress();
			}));
			__builder.AddAttribute(15, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PickIfOffered));
			__builder.AddAttribute(16, "oncontextmenu", EventCallback.Factory.Create((object)this, (Func<MouseEventArgs, Task>)Context));
			__builder.AddEventPreventDefaultAttribute(17, "oncontextmenu", value: true);
			__builder.AddContent(18, Scheme.Name);
			__builder.CloseElement();
			if (Scheme.TotalStages > 1)
			{
				__builder.OpenElement(19, "span");
				__builder.AddAttribute(20, "class", "track__stages " + (Scheme.IsFinalStage ? "is-final" : ""));
				__builder.AddAttribute(21, "title", StageTitle);
				__builder.AddAttribute(22, "aria-label", StageTitle);
				for (int num = 1; num <= Scheme.TotalStages; num++)
				{
					__builder.OpenElement(23, "span");
					__builder.AddAttribute(24, "class", "track__pip " + ((num < Scheme.Stage) ? "is-done" : "") + " " + ((num == Scheme.Stage) ? "is-now" : ""));
					__builder.CloseElement();
				}
				__builder.OpenElement(25, "span");
				__builder.AddAttribute(26, "class", "track__stages-n");
				__builder.AddContent(27, Scheme.IsFinalStage ? "final" : $"+{StagesLeft} more");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (Acceleration > 0)
			{
				__builder.OpenElement(28, "span");
				__builder.AddAttribute(29, "class", "track__icon");
				__builder.AddAttribute(30, "onpointerenter", EventCallback.Factory.Create(this, (PointerEventArgs e) => Hover(e, "acceleration")));
				__builder.AddAttribute(31, "onpointerleave", EventCallback.Factory.Create(this, (PointerEventArgs e) => Hover(e, null)));
				__builder.AddAttribute(32, "onpointerup", EventCallback.Factory.Create(this, (PointerEventArgs e) => Tap(e, "acceleration")));
				__builder.OpenComponent<Token>(33);
				__builder.AddComponentParameter(34, "Icon", "acceleration");
				__builder.AddComponentParameter(35, "Count", RuntimeHelpers.TypeCheck(Acceleration));
				__builder.AddComponentParameter(36, "Variant", "accel");
				__builder.AddComponentParameter(37, "ShowPlus", RuntimeHelpers.TypeCheck(value: true));
				__builder.AddComponentParameter(38, "Tooltip", RuntimeHelpers.TypeCheck($"+{Acceleration} threat every villain phase"));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			if (Scheme.AmplifyIcons > 0)
			{
				__builder.OpenElement(39, "span");
				__builder.AddAttribute(40, "class", "track__icon");
				__builder.AddAttribute(41, "onpointerenter", EventCallback.Factory.Create(this, (PointerEventArgs e) => Hover(e, "amplify")));
				__builder.AddAttribute(42, "onpointerleave", EventCallback.Factory.Create(this, (PointerEventArgs e) => Hover(e, null)));
				__builder.AddAttribute(43, "onpointerup", EventCallback.Factory.Create(this, (PointerEventArgs e) => Tap(e, "amplify")));
				__builder.OpenComponent<Token>(44);
				__builder.AddComponentParameter(45, "Icon", "amplify");
				__builder.AddComponentParameter(46, "Count", RuntimeHelpers.TypeCheck(Scheme.AmplifyIcons));
				__builder.AddComponentParameter(47, "Variant", "accel");
				__builder.AddComponentParameter(48, "ShowPlus", RuntimeHelpers.TypeCheck(value: true));
				__builder.AddComponentParameter(49, "Tooltip", RuntimeHelpers.TypeCheck($"Amplify: +{Scheme.AmplifyIcons} boost icon on every boost card"));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			if (Scheme.Crisis)
			{
				__builder.OpenElement(50, "span");
				__builder.AddAttribute(51, "class", "track__icon");
				__builder.AddAttribute(52, "onpointerenter", EventCallback.Factory.Create(this, (PointerEventArgs e) => Hover(e, "crisis")));
				__builder.AddAttribute(53, "onpointerleave", EventCallback.Factory.Create(this, (PointerEventArgs e) => Hover(e, null)));
				__builder.AddAttribute(54, "onpointerup", EventCallback.Factory.Create(this, (PointerEventArgs e) => Tap(e, "crisis")));
				__builder.OpenComponent<Token>(55);
				__builder.AddComponentParameter(56, "Icon", "crisis");
				__builder.AddComponentParameter(57, "Count", RuntimeHelpers.TypeCheck(1));
				__builder.AddComponentParameter(58, "Variant", "crisis");
				__builder.AddComponentParameter(59, "Tooltip", "Crisis");
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			if (Scheme.Assault)
			{
				__builder.AddMarkupContent(60, "<span class=\"t-label\" title=\"Assault: basic thwarts against this scheme use ATK instead of THW\">Assault</span>");
			}
			if (Scheme.Siege)
			{
				__builder.AddMarkupContent(61, "<span class=\"t-label\" title=\"Siege: basic thwarts against this scheme use DEF instead of THW\">Siege</span>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(62, "\n\n        ");
			__builder.OpenElement(63, "div");
			__builder.AddAttribute(64, "class", "track__body");
			if (!string.IsNullOrEmpty(Scheme.ImageUrl))
			{
				__builder.OpenElement(65, "img");
				__builder.AddAttribute(66, "class", "track__art");
				__builder.AddAttribute(67, "src", Scheme.ImageUrl);
				__builder.AddAttribute(68, "alt", Scheme.Name);
				__builder.AddAttribute(69, "onload", "mcUpright(this)");
				__builder.AddAttribute(70, "tabindex", "0");
				__builder.AddAttribute(71, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PeekArt));
				__builder.AddAttribute(72, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Peek?.Clear();
				}));
				__builder.AddAttribute(73, "oncontextmenu", EventCallback.Factory.Create((object)this, (Func<MouseEventArgs, Task>)Context));
				__builder.AddEventPreventDefaultAttribute(74, "oncontextmenu", value: true);
				__builder.AddAttribute(75, "onpointerdown", EventCallback.Factory.Create((object)this, (Func<PointerEventArgs, Task>)PressStart));
				__builder.AddAttribute(76, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.AddAttribute(77, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.AddAttribute(78, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PickIfOffered));
				__builder.AddElementReferenceCapture(79, (ElementReference __value) =>
				{
					_art = __value;
				});
				__builder.CloseElement();
			}
			__builder.OpenElement(80, "div");
			__builder.AddAttribute(81, "class", "min0");
			__builder.OpenElement(82, "div");
			__builder.AddAttribute(83, "class", "track__bars");
			__builder.AddAttribute(84, "role", "img");
			__builder.AddAttribute(85, "aria-label", BarLabel);
			for (int num2 = 0; num2 < Steps; num2++)
			{
				bool flag = num2 < Lit;
				bool flag2 = num2 == Lit;
				__builder.OpenElement(86, "span");
				__builder.AddAttribute(87, "class", "track__bar " + (flag ? "is-full" : "") + " " + (flag2 ? "is-next" : ""));
				__builder.AddAttribute(88, "style", "height:" + Height(num2) + "%");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(89, "\n\n                ");
			__builder.OpenElement(90, "div");
			__builder.AddAttribute(91, "class", "track__count float-host");
			__builder.OpenComponent<Counter>(92);
			__builder.AddComponentParameter(93, "Value", RuntimeHelpers.TypeCheck(Scheme.Threat));
			__builder.AddComponentParameter(94, "Max", RuntimeHelpers.TypeCheck(Unlimited ? int.MaxValue : Limit));
			__builder.AddComponentParameter(95, "Kind", "threat");
			__builder.AddComponentParameter(96, "Size", "lg");
			__builder.AddComponentParameter(97, "Ticks", RuntimeHelpers.TypeCheck(value: false));
			__builder.CloseComponent();
			__builder.AddMarkupContent(98, "\n                    ");
			__builder.OpenComponent<FloatNum>(99);
			__builder.AddComponentParameter(100, "Id", RuntimeHelpers.TypeCheck(Scheme.UniqueId.ToString()));
			__builder.CloseComponent();
			__builder.AddMarkupContent(101, "\n                    ");
			__builder.AddMarkupContent(102, "<span class=\"t-label\">threat</span>");
			if (CanThwart)
			{
				int? num3 = Targeting.ResultingThreat(Scheme.Threat, Scheme.Assault, Scheme.Siege);
				if (num3.HasValue)
				{
					int valueOrDefault = num3.GetValueOrDefault();
					__builder.OpenElement(103, "span");
					__builder.AddAttribute(104, "class", "consequence");
					__builder.AddContent(105, "→ ");
					__builder.AddContent(106, valueOrDefault);
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			if (Scheme.Tokens.Any((TokenDto t) => t.Count > 0))
			{
				__builder.OpenElement(107, "div");
				__builder.AddAttribute(108, "class", "track__counters");
				foreach (TokenDto item in Scheme.Tokens.Where((TokenDto t) => t.Count > 0))
				{
					__builder.OpenComponent<Token>(109);
					__builder.AddComponentParameter(110, "Icon", "threat");
					__builder.AddComponentParameter(111, "Count", RuntimeHelpers.TypeCheck(item.Count));
					__builder.AddComponentParameter(112, "Tooltip", RuntimeHelpers.TypeCheck($"{item.Count} {item.Type} counter{((item.Count == 1) ? "" : "s")}"));
					__builder.CloseComponent();
					__builder.AddMarkupContent(113, "\n                            ");
					__builder.OpenElement(114, "span");
					__builder.AddAttribute(115, "class", "t-label");
					__builder.AddContent(116, item.Type);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (CanThwart || SchemeActionable)
			{
				__builder.OpenElement(117, "div");
				__builder.AddAttribute(118, "class", "track__acts");
				if (CanThwart)
				{
					__builder.OpenElement(119, "button");
					__builder.AddAttribute(120, "type", "button");
					__builder.AddAttribute(121, "class", "btn btn--sm track__pick " + (IsTarget ? "btn--primary" : ""));
					__builder.AddAttribute(122, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Pick));
					__builder.AddMarkupContent(123, "\n                                Choose this\n                            ");
					__builder.CloseElement();
				}
				if (SchemeActionable)
				{
					__builder.OpenElement(124, "button");
					__builder.AddAttribute(125, "type", "button");
					__builder.AddAttribute(126, "class", "btn btn--sm track__pick");
					__builder.AddAttribute(127, "title", "Use " + Scheme.Name + "'s ability");
					__builder.AddAttribute(128, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)UseSchemeAbility));
					__builder.AddMarkupContent(129, "\n                                Use ability\n                            ");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			switch (Remaining)
			{
			case 1:
			case 2:
				__builder.OpenElement(130, "div");
				__builder.AddAttribute(131, "class", "track__warn " + (AdvancesOnComplete ? "track__warn--advance" : ""));
				if (AdvancesOnComplete)
				{
					__builder.AddContent(132, (StagesLeft > 0) ? $"{Remaining} more and the scheme advances" : $"{Remaining} more and the scheme completes");
				}
				else if (Scheme.TotalStages > 0)
				{
					__builder.AddContent(133, $"{Remaining} more and the villain wins");
				}
				else
				{
					__builder.AddContent(134, $"{Remaining} more and the scheme completes");
				}
				__builder.CloseElement();
				break;
			}
			List<CardDto> attachedCards = Scheme.AttachedCards;
			if (attachedCards != null && attachedCards.Count > 0)
			{
				__builder.OpenComponent<Attached>(135);
				__builder.AddComponentParameter(136, "Cards", RuntimeHelpers.TypeCheck(Scheme.AttachedCards));
				__builder.AddComponentParameter(137, "Targeting", RuntimeHelpers.TypeCheck(Targeting));
				__builder.AddComponentParameter(138, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnUseAbility)));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}

	private Task PeekArt()
	{
		if (Peek == null || Scheme == null)
		{
			return Task.CompletedTask;
		}
		Face();
		return Peek.HoverElement(JS, _art, Scheme.ImageUrl, Scheme.Name, wide: true);
	}

	private void Face()
	{
		Peek?.SetFace(Scheme?.ImageUrl, hideFlip: false, null, thirdSide: false);
	}

	private Task PressStart(PointerEventArgs e)
	{
		if (Peek == null || Scheme == null)
		{
			return Task.CompletedTask;
		}
		Face();
		return Peek.BeginPress(Scheme.ImageUrl, Scheme.Name, wide: true, e.PointerType);
	}

	private async Task Context(MouseEventArgs e)
	{
		if (Scheme != null && !CanThwart && MenuHost != null && !string.IsNullOrEmpty(Scheme.ImageUrl))
		{
			string value = Scheme.ThreatLimit?.ToString() ?? "no limit";
			CardMenuRequest request = new CardMenuRequest
			{
				Art = Scheme.ImageUrl,
				Name = Scheme.Name,
				Wide = true,
				Subtitle = $"Main scheme, {Scheme.Threat} of {value} threat",
				X = e.ClientX,
				Y = e.ClientY
			};
			Peek?.Clear();
			if (await MenuHost.TryOpen(JS, request))
			{
				return;
			}
		}
		ShowOtherSide();
	}

	private void ShowOtherSide()
	{
		if (Peek != null && Scheme != null)
		{
			Face();
			if (Peek.CanFlip)
			{
				Peek.Pin(Scheme.ImageUrl, Scheme.Name, wide: true);
				Peek.Flip();
			}
		}
	}

	private Task Light(string? icon)
	{
		_lit = icon;
		return OnIconHover.InvokeAsync(icon);
	}

	private Task Hover(PointerEventArgs e, string? icon)
	{
		if (!(e.PointerType == "mouse"))
		{
			return Task.CompletedTask;
		}
		return Light(icon);
	}

	private Task Tap(PointerEventArgs e, string icon)
	{
		if (!(e.PointerType == "mouse"))
		{
			return Light((_lit == icon) ? null : icon);
		}
		return Task.CompletedTask;
	}

	private int Height(int i)
	{
		if (Steps > 1)
		{
			return 26 + (int)Math.Round(74.0 * (double)i / (double)(Steps - 1));
		}
		return 100;
	}

	private Task Pick()
	{
		return Targeting.Pick(Ids);
	}

	private Task PickIfOffered()
	{
		if (!CanThwart)
		{
			return Task.CompletedTask;
		}
		return Pick();
	}

	private Task UseSchemeAbility()
	{
		if (Scheme != null)
		{
			return OnUseAbility.InvokeAsync(new CardDto
			{
				UniqueId = Scheme.UniqueId,
				Name = Scheme.Name
			});
		}
		return Task.CompletedTask;
	}
}
