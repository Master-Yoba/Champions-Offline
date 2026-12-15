using System.Linq;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class MissionZone : ComponentBase
{
	[Parameter]
	public MissionAreaDto? Mission { get; set; }

	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	private string SchemeLabel
	{
		get
		{
			if (Mission != null)
			{
				if (!Mission.Finished)
				{
					return $"{Mission.MissionName}, MISSION side scheme, {Mission.Threat} threat, {Mission.AttemptCounters} of {Mission.MaxAttempts} attempt counters";
				}
				return Mission.MissionName + ", MISSION side scheme, finished, " + (Mission.Defeated ? "defeated" : "not defeated");
			}
			return "";
		}
	}

	private bool SeveralOwners
	{
		get
		{
			MissionAreaDto? mission = Mission;
			if (mission == null)
			{
				return false;
			}
			return mission.Allies.Select((MissionCardDto a) => a.OwnerSeat).Distinct().Count() > 1;
		}
	}

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Mission == null)
		{
			return;
		}
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "mission " + (Mission.Finished ? "is-finished" : ""));
		__builder.AddAttribute(2, "aria-label", "Mission area");
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "mission__head");
		__builder.AddMarkupContent(5, "<span class=\"mission__title t-label\">Mission area</span>\n            ");
		__builder.OpenElement(6, "button");
		__builder.AddAttribute(7, "type", "button");
		__builder.AddAttribute(8, "class", "mission__scheme");
		__builder.AddAttribute(9, "data-peek");
		__builder.AddAttribute(10, "aria-label", SchemeLabel);
		__builder.AddAttribute(11, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e2) => Peek?.HoverAt(JS, e2.ClientX, e2.ClientY, Mission.ImageUrl, Mission.MissionName, wide: true)));
		__builder.AddAttribute(12, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Peek?.Clear();
		}));
		__builder.AddAttribute(13, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e2) => Peek?.BeginPress(Mission.ImageUrl, Mission.MissionName, wide: true, e2.PointerType)));
		__builder.AddAttribute(14, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
		{
			Peek?.EndPress();
		}));
		__builder.AddAttribute(15, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
		{
			Peek?.EndPress();
		}));
		__builder.AddContent(16, Mission.MissionName);
		__builder.CloseElement();
		if (!Mission.Finished)
		{
			__builder.OpenElement(17, "span");
			__builder.AddAttribute(18, "class", "mission__threat");
			__builder.AddAttribute(19, "title", "Threat on the MISSION side scheme. Players cannot thwart it; mission attempts remove threat.");
			__builder.OpenComponent<Glyph>(20);
			__builder.AddComponentParameter(21, "Name", "threat");
			__builder.AddComponentParameter(22, "Size", RuntimeHelpers.TypeCheck(12));
			__builder.CloseComponent();
			__builder.AddContent(23, " ");
			__builder.AddContent(24, Mission.Threat);
			__builder.CloseElement();
			__builder.AddMarkupContent(25, "\n                ");
			__builder.OpenElement(26, "span");
			__builder.AddAttribute(27, "class", "mission__attempts");
			__builder.AddAttribute(28, "title", $"{Mission.AttemptCounters} of {Mission.MaxAttempts} attempt counters - the fourth finishes the mission undefeated");
			for (int num = 0; num < Mission.MaxAttempts; num++)
			{
				__builder.OpenElement(29, "span");
				__builder.AddAttribute(30, "class", "mission__pip " + ((num < Mission.AttemptCounters) ? "is-on" : ""));
				__builder.AddAttribute(31, "aria-hidden", "true");
				__builder.CloseElement();
			}
			__builder.OpenElement(32, "span");
			__builder.AddAttribute(33, "class", "t-label");
			__builder.AddContent(34, Mission.AttemptCounters);
			__builder.AddContent(35, "/");
			__builder.AddContent(36, Mission.MaxAttempts);
			__builder.AddContent(37, " attempts");
			__builder.CloseElement();
			__builder.CloseElement();
			if (Mission.CostReductionPending)
			{
				__builder.AddMarkupContent(38, "<span class=\"mission__tag\" title=\"Mission Team: the next ally played to the mission this phase costs 2 less\">Next ally to the mission &minus;2</span>");
			}
		}
		else
		{
			__builder.OpenElement(39, "span");
			__builder.AddAttribute(40, "class", "mission__outcome " + (Mission.Defeated ? "is-won" : "is-lost"));
			__builder.AddContent(41, Mission.Defeated ? "Defeated" : "Not defeated");
			__builder.CloseElement();
		}
		__builder.OpenElement(42, "details");
		__builder.AddAttribute(43, "class", "mission__rules");
		__builder.AddMarkupContent(44, "<summary class=\"t-label\">Mission rules</summary>\n                ");
		__builder.OpenElement(45, "div");
		__builder.AddAttribute(46, "class", "mission__rulesbody");
		__builder.OpenElement(47, "ul");
		__builder.AddAttribute(48, "class", "t-small");
		foreach (string rule in Mission.Rules)
		{
			__builder.OpenElement(49, "li");
			__builder.AddContent(50, rule);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(51, "\n                ");
		__builder.AddMarkupContent(52, "<div class=\"t-label\">A mission attempt</div>\n                ");
		__builder.OpenElement(53, "ol");
		__builder.AddAttribute(54, "class", "t-small");
		foreach (string attemptStep in Mission.AttemptSteps)
		{
			__builder.OpenElement(55, "li");
			__builder.AddContent(56, attemptStep);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		if (Mission.Finished)
		{
			__builder.OpenElement(57, "p");
			__builder.AddAttribute(58, "class", "mission__finished t-small");
			__builder.AddContent(59, Mission.FinishedText);
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(60, "div");
			__builder.AddAttribute(61, "class", "mission__cards");
			foreach (MissionCardDto e in Mission.Enemies)
			{
				__builder.OpenElement(62, "div");
				__builder.AddAttribute(63, "class", "mcard mcard--enemy " + (e.CannotTakeDamage ? "is-shielded" : ""));
				__builder.AddAttribute(64, "data-peek");
				__builder.AddAttribute(65, "tabindex", "0");
				__builder.AddAttribute(66, "aria-label", EnemyLabel(e));
				__builder.AddAttribute(67, "title", e.Ability ?? e.Name);
				__builder.AddAttribute(68, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs ev) => Peek?.HoverAt(JS, ev.ClientX, ev.ClientY, e.ImageUrl, e.Name, wide: false)));
				__builder.AddAttribute(69, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Peek?.Clear();
				}));
				__builder.AddAttribute(70, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs ev) => Peek?.BeginPress(e.ImageUrl, e.Name, wide: false, ev.PointerType)));
				__builder.AddAttribute(71, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.AddAttribute(72, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.OpenElement(73, "span");
				__builder.AddAttribute(74, "class", "mcard__name");
				__builder.AddContent(75, e.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(76, "\n                        ");
				__builder.OpenElement(77, "span");
				__builder.AddAttribute(78, "class", "mcard__stats");
				__builder.OpenElement(79, "span");
				__builder.AddAttribute(80, "title", "Hit points");
				__builder.OpenComponent<Glyph>(81);
				__builder.AddComponentParameter(82, "Name", "hp");
				__builder.AddComponentParameter(83, "Size", RuntimeHelpers.TypeCheck(12));
				__builder.CloseComponent();
				__builder.AddContent(84, " ");
				__builder.AddContent(85, e.Health);
				__builder.AddContent(86, "/");
				__builder.AddContent(87, e.MaxHealth);
				__builder.CloseElement();
				if (e.Tough)
				{
					__builder.OpenElement(88, "span");
					__builder.AddAttribute(89, "title", "Tough");
					__builder.OpenComponent<Glyph>(90);
					__builder.AddComponentParameter(91, "Name", "tough");
					__builder.AddComponentParameter(92, "Size", RuntimeHelpers.TypeCheck(12));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				if (e.FacedownCount > 0)
				{
					__builder.OpenElement(93, "span");
					__builder.AddAttribute(94, "title", "Cards attached facedown");
					__builder.AddContent(95, "+");
					__builder.AddContent(96, e.FacedownCount);
					__builder.CloseElement();
				}
				if (e.CannotTakeDamage)
				{
					__builder.OpenElement(97, "span");
					__builder.AddAttribute(98, "class", "mcard__shield");
					__builder.AddAttribute(99, "title", "Cannot take damage while another minion is at the mission");
					__builder.OpenComponent<Glyph>(100);
					__builder.AddComponentParameter(101, "Name", "guard");
					__builder.AddComponentParameter(102, "Size", RuntimeHelpers.TypeCheck(12));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (Mission.Enemies.Count > 0)
			{
				__builder.AddMarkupContent(103, "<span class=\"mission__divider\" aria-hidden=\"true\"></span>");
			}
			foreach (MissionCardDto a in Mission.Allies)
			{
				__builder.OpenElement(104, "div");
				__builder.AddAttribute(105, "class", "mcard");
				__builder.AddAttribute(106, "data-peek");
				__builder.AddAttribute(107, "tabindex", "0");
				__builder.AddAttribute(108, "aria-label", AllyLabel(a));
				__builder.AddAttribute(109, "title", AllyLabel(a));
				__builder.AddAttribute(110, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs ev) => Peek?.HoverAt(JS, ev.ClientX, ev.ClientY, a.ImageUrl, a.Name, wide: false)));
				__builder.AddAttribute(111, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Peek?.Clear();
				}));
				__builder.AddAttribute(112, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs ev) => Peek?.BeginPress(a.ImageUrl, a.Name, wide: false, ev.PointerType)));
				__builder.AddAttribute(113, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.AddAttribute(114, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.OpenElement(115, "span");
				__builder.AddAttribute(116, "class", "mcard__icons");
				foreach (string icon in a.Icons)
				{
					string text = icon.ToLowerInvariant();
					__builder.OpenElement(117, "span");
					__builder.AddAttribute(118, "style", "color:var(--res-" + text + ")");
					__builder.OpenComponent<Glyph>(119);
					__builder.AddComponentParameter(120, "Name", RuntimeHelpers.TypeCheck("res-" + text));
					__builder.AddComponentParameter(121, "Size", RuntimeHelpers.TypeCheck(12));
					__builder.AddComponentParameter(122, "Title", RuntimeHelpers.TypeCheck(icon + " resource"));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(123, "\n                        ");
				__builder.OpenElement(124, "span");
				__builder.AddAttribute(125, "class", "mcard__name");
				__builder.AddContent(126, a.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(127, "\n                        ");
				__builder.OpenElement(128, "span");
				__builder.AddAttribute(129, "class", "mcard__stats");
				__builder.OpenElement(130, "span");
				__builder.AddAttribute(131, "title", "THW");
				__builder.OpenComponent<Glyph>(132);
				__builder.AddComponentParameter(133, "Name", "thw");
				__builder.AddComponentParameter(134, "Size", RuntimeHelpers.TypeCheck(12));
				__builder.AddComponentParameter(135, "Class", "stat-glyph--thw");
				__builder.CloseComponent();
				__builder.AddContent(136, " ");
				__builder.AddContent(137, a.Thwart);
				__builder.CloseElement();
				__builder.AddMarkupContent(138, "\n                            ");
				__builder.OpenElement(139, "span");
				__builder.AddAttribute(140, "title", "ATK");
				__builder.OpenComponent<Glyph>(141);
				__builder.AddComponentParameter(142, "Name", "atk");
				__builder.AddComponentParameter(143, "Size", RuntimeHelpers.TypeCheck(12));
				__builder.AddComponentParameter(144, "Class", "stat-glyph--atk");
				__builder.CloseComponent();
				__builder.AddContent(145, " ");
				__builder.AddContent(146, a.Attack);
				__builder.CloseElement();
				__builder.AddMarkupContent(147, "\n                            ");
				__builder.OpenElement(148, "span");
				__builder.AddAttribute(149, "title", "Hit points");
				__builder.OpenComponent<Glyph>(150);
				__builder.AddComponentParameter(151, "Name", "hp");
				__builder.AddComponentParameter(152, "Size", RuntimeHelpers.TypeCheck(12));
				__builder.CloseComponent();
				__builder.AddContent(153, " ");
				__builder.AddContent(154, a.Health);
				__builder.CloseElement();
				if (a.Attachments.Count > 0)
				{
					__builder.OpenElement(155, "span");
					__builder.AddAttribute(156, "class", "mcard__att");
					__builder.AddAttribute(157, "title", string.Join(", ", a.Attachments));
					__builder.AddContent(158, "+");
					__builder.AddContent(159, a.Attachments.Count);
					__builder.CloseElement();
				}
				if (SeveralOwners)
				{
					__builder.OpenElement(160, "span");
					__builder.AddAttribute(161, "class", "mcard__owner");
					__builder.AddAttribute(162, "title", OwnerTitle(a));
					__builder.AddContent(163, "P");
					__builder.AddContent(164, a.OwnerSeat);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (Mission.Allies.Count == 0)
			{
				__builder.AddMarkupContent(165, "<span class=\"mission__empty t-small\">No allies at the mission. Play an ally and choose the mission area.</span>");
			}
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(Mission.LastAttempt))
			{
				__builder.OpenElement(166, "p");
				__builder.AddAttribute(167, "class", "mission__last t-small");
				__builder.AddContent(168, "Last attempt: ");
				__builder.AddContent(169, Mission.LastAttempt);
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
	}

	private static string EnemyLabel(MissionCardDto e)
	{
		return $"{e.Name}, at the mission, {e.Health} of {e.MaxHealth} hit points{(e.CannotTakeDamage ? ", cannot take damage while another minion is at the mission" : "")}";
	}

	private static string AllyLabel(MissionCardDto a)
	{
		return $"{a.Name}, ally at the mission ({Owner(a)}), {a.Attack} ATK, {a.Thwart} THW, {a.Health} hit points, {string.Join(" and ", a.Icons)} resource" + ((a.Attachments.Count > 0) ? (", with " + string.Join(", ", a.Attachments)) : "");
	}

	private static string OwnerTitle(MissionCardDto a)
	{
		return Owner(a) + "'s card";
	}

	private static string Owner(MissionCardDto a)
	{
		if (!string.IsNullOrEmpty(a.OwnerHero))
		{
			return a.OwnerHero;
		}
		return $"Player {a.OwnerSeat}";
	}
}
