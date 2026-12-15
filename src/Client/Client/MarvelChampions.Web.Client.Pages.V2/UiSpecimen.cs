using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Game.V2;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages.V2;

[AllowAnonymous]
[Route("/ui")]
public class UiSpecimen : ComponentBase
{
	private bool _sheet;

	private string _anim = "";

	private bool _reduced;

	private static readonly (string, string)[] Ramp = new (string, string)[10]
	{
		("--g-0", "the void behind the table"),
		("--g-1", "the table"),
		("--g-2", "a raised surface"),
		("--g-3", "an inset"),
		("--g-4", "an edge"),
		("--g-5", "a strong edge"),
		("--ink-1", "primary text"),
		("--ink-2", "secondary"),
		("--ink-3", "micro-labels"),
		("--ink-4", "disabled only")
	};

	private static readonly (string, string)[] Semantic = new (string, string)[13]
	{
		("--hero", "what you do"),
		("--hp-hero", "your health"),
		("--hp-villain", "damage"),
		("--crisis", "crisis, acceleration"),
		("--res-physical", "physical"),
		("--res-mental", "mental"),
		("--res-energy", "energy"),
		("--res-wild", "wild"),
		("--aspect-aggression", "aggression"),
		("--aspect-justice", "justice"),
		("--aspect-leadership", "leadership"),
		("--aspect-protection", "protection"),
		("--status-confused", "confused")
	};

	private static readonly (string, string, string, bool, bool, bool, bool, bool)[] CardStates = new (string, string, string, bool, bool, bool, bool, bool)[6]
	{
		("/images/cards/01131.webp", "Tiger Shark", "ready", false, false, false, false, false),
		("/images/cards/01130.webp", "Whirlwind", "targetable", false, false, true, false, false),
		("/images/cards/01132.webp", "Melter", "target", false, false, true, true, false),
		("/images/cards/01120.webp", "Armored Guard", "confused", false, false, false, false, true),
		("/images/cards/01002.webp", "Black Cat", "exhausted", true, false, false, false, false),
		("/images/cards/01005.webp", "Web Kick", "unplayable", false, true, false, false, false)
	};

	private static readonly (string, string)[] Log = new (string, string)[6]
	{
		("villain", "Klaw attacks Spider-Man for 4."),
		("defend", "Spider-Man defends. 1 damage through."),
		("enemy", "Tiger Shark engages Spider-Man."),
		("scheme", "Defense Network reaches its crisis threshold."),
		("status", "Melter is confused."),
		("player", "Web-Shooter readied.")
	};

	private static readonly PendingDecisionDto SplitDecision = new PendingDecisionDto
	{
		DecisionType = "IndirectDamage",
		SourceCardShortName = "Shocking Revelation",
		Prompt = "Assign 3 damage among your characters",
		TotalIndirectDamage = 3,
		IndirectDamageTargets = new List<IndirectDamageTargetDto>
		{
			new IndirectDamageTargetDto
			{
				TargetId = "id",
				TargetName = "Spider-Man",
				CurrentHealth = 9,
				MaxHealth = 10,
				MaxAssignable = 9,
				IsIdentity = true
			},
			new IndirectDamageTargetDto
			{
				TargetId = "a1",
				TargetName = "Wasp",
				CurrentHealth = 3,
				MaxHealth = 3,
				MaxAssignable = 2
			},
			new IndirectDamageTargetDto
			{
				TargetId = "a2",
				TargetName = "Nick Fury",
				CurrentHealth = 1,
				MaxHealth = 4,
				MaxAssignable = 1,
				HasTough = true
			}
		}
	};

	private static readonly PendingDecisionDto BinDecision = new PendingDecisionDto
	{
		DecisionType = "PlaceCardsIntoBins",
		SourceCardShortName = "Global Logistics",
		Prompt = "Place each card from the top of your deck",
		Bins = new List<BinOptionDto>
		{
			new BinOptionDto
			{
				Id = "top",
				Label = "Top of deck"
			},
			new BinOptionDto
			{
				Id = "bottom",
				Label = "Bottom of deck"
			},
			new BinOptionDto
			{
				Id = "discard",
				Label = "Discard"
			}
		},
		PlaceableCards = new List<CardDto>
		{
			new CardDto
			{
				UniqueId = Guid.NewGuid(),
				Name = "Enhanced Spider-Sense"
			},
			new CardDto
			{
				UniqueId = Guid.NewGuid(),
				Name = "Backflip"
			},
			new CardDto
			{
				UniqueId = Guid.NewGuid(),
				Name = "Swinging Web Kick"
			},
			new CardDto
			{
				UniqueId = Guid.NewGuid(),
				Name = "Aunt May"
			}
		}
	};

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "Specimen");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner");
		__builder.AddMarkupContent(8, "<header class=\"page__head\"><div class=\"page__eyebrow\">Design system &mdash; phase 1</div>\n      <h1 class=\"page__title\">Specimen</h1>\n      <p class=\"page__sub\">\n        Every token, icon and primitive the app is built from. If something here is\n        wrong, it is wrong everywhere, which is the point of the sheet.\n      </p></header>\n\n    ");
		__builder.OpenElement(9, "div");
		__builder.AddAttribute(10, "class", "stack stack--7");
		__builder.OpenComponent<Panel>(11);
		__builder.AddComponentParameter(12, "Title", "Ramp");
		__builder.AddAttribute(13, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(14, "<p class=\"t-prose\">\n          One warm value scale. Components never reference these directly &mdash; they\n          reference the surface aliases, so a retune is one edit.\n        </p>\n        ");
			renderTreeBuilder.OpenElement(15, "div");
			renderTreeBuilder.AddAttribute(16, "class", "spec-swatches");
			(string, string)[] ramp = Ramp;
			for (int i = 0; i < ramp.Length; i++)
			{
				var (text, textContent) = ramp[i];
				renderTreeBuilder.OpenElement(17, "div");
				renderTreeBuilder.AddAttribute(18, "class", "spec-swatch");
				renderTreeBuilder.OpenElement(19, "span");
				renderTreeBuilder.AddAttribute(20, "class", "spec-swatch__chip");
				renderTreeBuilder.AddAttribute(21, "style", "background:var(" + text + ")");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(22, "\n              ");
				renderTreeBuilder.OpenElement(23, "span");
				renderTreeBuilder.AddAttribute(24, "class", "t-label");
				renderTreeBuilder.AddContent(25, text.TrimStart('-'));
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(26, "\n              ");
				renderTreeBuilder.OpenElement(27, "span");
				renderTreeBuilder.AddAttribute(28, "class", "t-tiny t-ink-3");
				renderTreeBuilder.AddContent(29, textContent);
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(30, "\n\n      ");
		__builder.OpenComponent<Panel>(31);
		__builder.AddComponentParameter(32, "Title", "Semantic");
		__builder.AddAttribute(33, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(34, "<p class=\"t-prose\">\n          Meaning that comes from the rules. Stable across every villain and every\n          surface; a villain accent never overrides one of these.\n        </p>\n        ");
			renderTreeBuilder.OpenElement(35, "div");
			renderTreeBuilder.AddAttribute(36, "class", "spec-swatches");
			(string, string)[] semantic = Semantic;
			for (int i = 0; i < semantic.Length; i++)
			{
				var (text, textContent) = semantic[i];
				renderTreeBuilder.OpenElement(37, "div");
				renderTreeBuilder.AddAttribute(38, "class", "spec-swatch");
				renderTreeBuilder.OpenElement(39, "span");
				renderTreeBuilder.AddAttribute(40, "class", "spec-swatch__chip");
				renderTreeBuilder.AddAttribute(41, "style", "background:var(" + text + ")");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(42, "\n              ");
				renderTreeBuilder.OpenElement(43, "span");
				renderTreeBuilder.AddAttribute(44, "class", "t-label");
				renderTreeBuilder.AddContent(45, text.TrimStart('-'));
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(46, "\n              ");
				renderTreeBuilder.OpenElement(47, "span");
				renderTreeBuilder.AddAttribute(48, "class", "t-tiny t-ink-3");
				renderTreeBuilder.AddContent(49, textContent);
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(50, "\n\n      ");
		__builder.OpenComponent<Panel>(51);
		__builder.AddComponentParameter(52, "Title", "Accent");
		__builder.AddAttribute(53, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenElement(54, "p");
			renderTreeBuilder.AddAttribute(55, "class", "t-prose");
			renderTreeBuilder.AddMarkupContent(56, "\n          One accent, supplied per villain by the theme table and written onto the board\n          root. It appears in exactly four places: the phase marker, the threat fill, the\n          current target, and the villain nameplate. ");
			renderTreeBuilder.OpenElement(57, "strong");
			renderTreeBuilder.AddContent(58, VillainThemes.Count);
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(59, "\n          rows are seeded; every other villain gets the neutral default and never breaks.\n        ");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(60, "\n        ");
			renderTreeBuilder.AddMarkupContent(61, "<p class=\"t-prose\">\n          Never a button. A primary action is something <em>you</em> do, so it wears\n          <code>--hero</code> on every table &mdash; the confirm a player presses hundreds\n          of times a game is the same colour under Klaw as it is under Ultron.\n        </p>\n        ");
			renderTreeBuilder.OpenElement(62, "div");
			renderTreeBuilder.AddAttribute(63, "class", "spec-accents");
			foreach (var (text, villainTheme) in VillainThemes.Named)
			{
				renderTreeBuilder.OpenElement(64, "div");
				renderTreeBuilder.AddAttribute(65, "class", "spec-accent mat");
				renderTreeBuilder.AddAttribute(66, "data-material", villainTheme.Material);
				renderTreeBuilder.AddAttribute(67, "style", VillainThemes.Style(text));
				renderTreeBuilder.OpenElement(68, "span");
				renderTreeBuilder.AddAttribute(69, "class", "spec-accent__name t-h3");
				renderTreeBuilder.AddContent(70, text);
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(71, "\n              ");
				renderTreeBuilder.OpenElement(72, "span");
				renderTreeBuilder.AddAttribute(73, "class", "t-label");
				renderTreeBuilder.AddContent(74, villainTheme.Material);
				renderTreeBuilder.AddContent(75, " · ");
				renderTreeBuilder.AddContent(76, villainTheme.Nameplate);
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(77, "\n              ");
				renderTreeBuilder.OpenElement(78, "span");
				renderTreeBuilder.AddAttribute(79, "class", "t-tiny t-ink-3");
				renderTreeBuilder.AddContent(80, villainTheme.Reads);
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(81, "\n              <span class=\"spec-accent__bar\"></span>");
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(82, "\n\n      ");
		__builder.OpenComponent<Panel>(83);
		__builder.AddComponentParameter(84, "Title", "Type");
		__builder.AddAttribute(85, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(86, "<div class=\"stack stack--4\"><div class=\"spec-type\"><span class=\"t-label\">hero / 56</span>\n            <span class=\"t-hero\">Victory</span></div>\n          <div class=\"spec-type\"><span class=\"t-label\">h1 / 33</span>\n            <span class=\"t-h1\">Klaw, stage 2</span></div>\n          <div class=\"spec-type\"><span class=\"t-label\">h2 / 27</span>\n            <span class=\"t-h2\">Choose an enemy to deal 5 damage</span></div>\n          <div class=\"spec-type\"><span class=\"t-label\">h3 / 19</span>\n            <span class=\"t-h3\">Engaged enemies</span></div>\n          <div class=\"spec-type\"><span class=\"t-label\">lead / 15</span>\n            <span class=\"t-lead\">Tiger Shark is selected &mdash; 4 HP, Tough.</span></div>\n          <div class=\"spec-type\"><span class=\"t-label\">body / 13</span>\n            <span class=\"t-body\">Klaw attacks Spider-Man for 4. Spider-Man defends, 1 damage through.</span></div>\n          <div class=\"spec-type\"><span class=\"t-label\">small / 11.5</span>\n            <span class=\"t-small\">Defense Network reaches its crisis threshold.</span></div>\n          <div class=\"spec-type\"><span class=\"t-label\">label / 9</span>\n            <span class=\"t-label\">Upgrades and supports</span></div>\n          <div class=\"spec-type\"><span class=\"t-label\">numerals</span>\n            <span class=\"row row--4\" style=\"align-items:baseline\"><span class=\"t-num t-num--2xl\">12<span class=\"t-num__of\">/18</span></span>\n              <span class=\"t-num t-num--xl\">6</span>\n              <span class=\"t-num t-num--lg\">30</span>\n              <span class=\"t-num t-num--md\">19</span>\n              <span class=\"t-num t-num--sm\">13</span></span></div></div>");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(87, "\n\n      ");
		__builder.OpenComponent<Panel>(88);
		__builder.AddComponentParameter(89, "Title", "Icons");
		__builder.AddAttribute(90, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenElement(91, "p");
			renderTreeBuilder.AddAttribute(92, "class", "t-prose");
			renderTreeBuilder.AddMarkupContent(93, "\n          A 24px grid. The printed game symbols (resources, boost, star, crisis, hazard,\n          amplify, acceleration) are DesignHacker's vectors; the rest is drawn for this\n          app. Solid for symbols printed on a card, stroke for interface chrome. Colour is\n          never set here. Every path uses currentColor, so an icon is recoloured by its wrapper.\n          ");
			renderTreeBuilder.OpenElement(94, "strong");
			renderTreeBuilder.AddContent(95, IconSet.All.Count);
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(96, " in the set.\n        ");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(97, "\n        ");
			renderTreeBuilder.OpenElement(98, "div");
			renderTreeBuilder.AddAttribute(99, "class", "stack stack--5");
			(string, string[])[] groups = IconSet.Groups;
			for (int i = 0; i < groups.Length; i++)
			{
				var (textContent, array) = groups[i];
				renderTreeBuilder.OpenElement(100, "div");
				renderTreeBuilder.OpenElement(101, "div");
				renderTreeBuilder.AddAttribute(102, "class", "t-label");
				renderTreeBuilder.AddAttribute(103, "style", "margin-bottom:var(--s-3)");
				renderTreeBuilder.AddContent(104, textContent);
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(105, "\n              ");
				renderTreeBuilder.OpenElement(106, "div");
				renderTreeBuilder.AddAttribute(107, "class", "spec-icons");
				string[] array2 = array;
				foreach (string text in array2)
				{
					renderTreeBuilder.OpenElement(108, "div");
					renderTreeBuilder.AddAttribute(109, "class", "spec-icon " + IconTone(text));
					renderTreeBuilder.OpenComponent<Glyph>(110);
					renderTreeBuilder.AddComponentParameter(111, "Name", RuntimeHelpers.TypeCheck(text));
					renderTreeBuilder.AddComponentParameter(112, "Size", RuntimeHelpers.TypeCheck(24));
					renderTreeBuilder.CloseComponent();
					renderTreeBuilder.AddMarkupContent(113, "\n                    ");
					renderTreeBuilder.OpenElement(114, "span");
					renderTreeBuilder.AddAttribute(115, "class", "t-tiny t-ink-3");
					renderTreeBuilder.AddContent(116, text);
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(117, "\n\n      ");
		__builder.OpenComponent<Panel>(118);
		__builder.AddComponentParameter(119, "Title", "Buttons");
		__builder.AddAttribute(120, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(121, "<p class=\"t-prose\">Three weights and no more. One primary per surface.</p>\n        ");
			renderTreeBuilder.OpenElement(122, "div");
			renderTreeBuilder.AddAttribute(123, "class", "stack stack--4");
			renderTreeBuilder.OpenElement(124, "div");
			renderTreeBuilder.AddAttribute(125, "class", "row row--3 row--wrap");
			renderTreeBuilder.OpenComponent<Button>(126);
			renderTreeBuilder.AddComponentParameter(127, "Weight", "primary");
			renderTreeBuilder.AddAttribute(128, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(129, "End turn");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(130, "\n            ");
			renderTreeBuilder.OpenComponent<Button>(131);
			renderTreeBuilder.AddAttribute(132, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(133, "Undo");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(134, "\n            ");
			renderTreeBuilder.OpenComponent<Button>(135);
			renderTreeBuilder.AddComponentParameter(136, "Weight", "quiet");
			renderTreeBuilder.AddAttribute(137, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(138, "Cancel");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(139, "\n            ");
			renderTreeBuilder.OpenComponent<Button>(140);
			renderTreeBuilder.AddComponentParameter(141, "Weight", "danger");
			renderTreeBuilder.AddAttribute(142, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(143, "Concede");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(144, "\n          ");
			renderTreeBuilder.OpenElement(145, "div");
			renderTreeBuilder.AddAttribute(146, "class", "row row--3 row--wrap");
			renderTreeBuilder.OpenComponent<Button>(147);
			renderTreeBuilder.AddComponentParameter(148, "Weight", "primary");
			renderTreeBuilder.AddComponentParameter(149, "Icon", "end-turn");
			renderTreeBuilder.AddAttribute(150, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(151, "End turn");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(152, "\n            ");
			renderTreeBuilder.OpenComponent<Button>(153);
			renderTreeBuilder.AddComponentParameter(154, "Icon", "undo");
			renderTreeBuilder.AddAttribute(155, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(156, "Undo");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(157, "\n            ");
			renderTreeBuilder.OpenComponent<Button>(158);
			renderTreeBuilder.AddComponentParameter(159, "Icon", "log");
			renderTreeBuilder.AddComponentParameter(160, "Title", "Event log");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(161, "\n            ");
			renderTreeBuilder.OpenComponent<Button>(162);
			renderTreeBuilder.AddComponentParameter(163, "Icon", "settings");
			renderTreeBuilder.AddComponentParameter(164, "Title", "Settings");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(165, "\n            ");
			renderTreeBuilder.OpenComponent<Button>(166);
			renderTreeBuilder.AddComponentParameter(167, "Icon", "sound-off");
			renderTreeBuilder.AddComponentParameter(168, "Title", "Sound is off");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(169, "\n          ");
			renderTreeBuilder.OpenElement(170, "div");
			renderTreeBuilder.AddAttribute(171, "class", "row row--3 row--wrap");
			renderTreeBuilder.OpenComponent<Button>(172);
			renderTreeBuilder.AddComponentParameter(173, "Size", "lg");
			renderTreeBuilder.AddComponentParameter(174, "Weight", "primary");
			renderTreeBuilder.AddAttribute(175, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(176, "Start the game");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(177, "\n            ");
			renderTreeBuilder.OpenComponent<Button>(178);
			renderTreeBuilder.AddComponentParameter(179, "Size", "sm");
			renderTreeBuilder.AddAttribute(180, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(181, "Small");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(182, "\n            ");
			renderTreeBuilder.OpenComponent<Button>(183);
			renderTreeBuilder.AddComponentParameter(184, "Disabled", RuntimeHelpers.TypeCheck(value: true));
			renderTreeBuilder.AddAttribute(185, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(186, "Unavailable");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(187, "\n\n      ");
		__builder.OpenComponent<Panel>(188);
		__builder.AddComponentParameter(189, "Title", "Status markers and keywords");
		__builder.AddAttribute(190, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenElement(191, "div");
			renderTreeBuilder.AddAttribute(192, "class", "stack stack--4");
			renderTreeBuilder.OpenElement(193, "div");
			renderTreeBuilder.AddAttribute(194, "class", "row row--3 row--wrap");
			renderTreeBuilder.OpenComponent<StatusMarker>(195);
			renderTreeBuilder.AddComponentParameter(196, "Type", "tough");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(197, "\n            ");
			renderTreeBuilder.OpenComponent<StatusMarker>(198);
			renderTreeBuilder.AddComponentParameter(199, "Type", "stunned");
			renderTreeBuilder.AddComponentParameter(200, "Count", RuntimeHelpers.TypeCheck(2));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(201, "\n            ");
			renderTreeBuilder.OpenComponent<StatusMarker>(202);
			renderTreeBuilder.AddComponentParameter(203, "Type", "confused");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(204, "\n            ");
			renderTreeBuilder.OpenComponent<StatusMarker>(205);
			renderTreeBuilder.AddComponentParameter(206, "Type", "weakened");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(207, "\n            ");
			renderTreeBuilder.OpenComponent<StatusMarker>(208);
			renderTreeBuilder.AddComponentParameter(209, "Type", "empowered");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(210, "\n            ");
			renderTreeBuilder.OpenComponent<StatusMarker>(211);
			renderTreeBuilder.AddComponentParameter(212, "Type", "guard");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(213, "\n            ");
			renderTreeBuilder.OpenComponent<StatusMarker>(214);
			renderTreeBuilder.AddComponentParameter(215, "Type", "retaliate");
			renderTreeBuilder.AddComponentParameter(216, "Count", RuntimeHelpers.TypeCheck(2));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(217, "\n            ");
			renderTreeBuilder.OpenComponent<StatusMarker>(218);
			renderTreeBuilder.AddComponentParameter(219, "Type", "stunned");
			renderTreeBuilder.AddComponentParameter(220, "Active", RuntimeHelpers.TypeCheck(value: false));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(221, "\n            ");
			renderTreeBuilder.AddMarkupContent(222, "<span class=\"t-tiny t-ink-3\" style=\"align-self:center\">\n              the last one is a stun card held by a steady character &mdash; on the board,\n              not in effect\n            </span>");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(223, "\n          ");
			renderTreeBuilder.OpenComponent<KeywordChip>(224);
			renderTreeBuilder.AddComponentParameter(225, "Keywords", RuntimeHelpers.TypeCheck(new List<string> { "Guard", "Overkill", "Piercing", "Quickstrike", "Peril", "Victory 3" }));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(226, "\n          ");
			renderTreeBuilder.OpenElement(227, "div");
			renderTreeBuilder.AddAttribute(228, "class", "row row--3 row--wrap");
			renderTreeBuilder.OpenComponent<Token>(229);
			renderTreeBuilder.AddComponentParameter(230, "Icon", "boost");
			renderTreeBuilder.AddComponentParameter(231, "Count", RuntimeHelpers.TypeCheck(2));
			renderTreeBuilder.AddComponentParameter(232, "Variant", "boost");
			renderTreeBuilder.AddComponentParameter(233, "Label", "boost cards");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(234, "\n            ");
			renderTreeBuilder.OpenComponent<Token>(235);
			renderTreeBuilder.AddComponentParameter(236, "Icon", "acceleration");
			renderTreeBuilder.AddComponentParameter(237, "Count", RuntimeHelpers.TypeCheck(1));
			renderTreeBuilder.AddComponentParameter(238, "Variant", "accel");
			renderTreeBuilder.AddComponentParameter(239, "ShowPlus", RuntimeHelpers.TypeCheck(value: true));
			renderTreeBuilder.AddComponentParameter(240, "Label", "acceleration");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(241, "\n            ");
			renderTreeBuilder.OpenComponent<Token>(242);
			renderTreeBuilder.AddComponentParameter(243, "Icon", "crisis");
			renderTreeBuilder.AddComponentParameter(244, "Count", RuntimeHelpers.TypeCheck(1));
			renderTreeBuilder.AddComponentParameter(245, "Variant", "crisis");
			renderTreeBuilder.AddComponentParameter(246, "Label", "crisis");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(247, "\n\n      ");
		__builder.OpenComponent<Panel>(248);
		__builder.AddComponentParameter(249, "Title", "Counters and stats");
		__builder.AddAttribute(250, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenElement(251, "div");
			renderTreeBuilder.AddAttribute(252, "class", "row row--5 row--wrap");
			renderTreeBuilder.AddAttribute(253, "style", "align-items:flex-end");
			renderTreeBuilder.OpenElement(254, "div");
			renderTreeBuilder.AddAttribute(255, "class", "stack stack--2");
			renderTreeBuilder.AddMarkupContent(256, "<span class=\"t-label\">villain HP</span>\n            ");
			renderTreeBuilder.OpenComponent<Counter>(257);
			renderTreeBuilder.AddComponentParameter(258, "Value", RuntimeHelpers.TypeCheck(12));
			renderTreeBuilder.AddComponentParameter(259, "Max", RuntimeHelpers.TypeCheck(18));
			renderTreeBuilder.AddComponentParameter(260, "Kind", "villain");
			renderTreeBuilder.AddComponentParameter(261, "Size", "2xl");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(262, "\n          ");
			renderTreeBuilder.OpenElement(263, "div");
			renderTreeBuilder.AddAttribute(264, "class", "stack stack--2");
			renderTreeBuilder.AddMarkupContent(265, "<span class=\"t-label\">hero HP</span>\n            ");
			renderTreeBuilder.OpenComponent<Counter>(266);
			renderTreeBuilder.AddComponentParameter(267, "Value", RuntimeHelpers.TypeCheck(8));
			renderTreeBuilder.AddComponentParameter(268, "Max", RuntimeHelpers.TypeCheck(10));
			renderTreeBuilder.AddComponentParameter(269, "Kind", "hero");
			renderTreeBuilder.AddComponentParameter(270, "Size", "xl");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(271, "\n          ");
			renderTreeBuilder.OpenElement(272, "div");
			renderTreeBuilder.AddAttribute(273, "class", "stack stack--2");
			renderTreeBuilder.AddMarkupContent(274, "<span class=\"t-label\">threat</span>\n            ");
			renderTreeBuilder.OpenComponent<Counter>(275);
			renderTreeBuilder.AddComponentParameter(276, "Value", RuntimeHelpers.TypeCheck(6));
			renderTreeBuilder.AddComponentParameter(277, "Max", RuntimeHelpers.TypeCheck(8));
			renderTreeBuilder.AddComponentParameter(278, "Kind", "threat");
			renderTreeBuilder.AddComponentParameter(279, "Size", "xl");
			renderTreeBuilder.AddComponentParameter(280, "Ticks", RuntimeHelpers.TypeCheck(value: false));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(281, "\n          ");
			renderTreeBuilder.OpenElement(282, "div");
			renderTreeBuilder.AddAttribute(283, "class", "stack stack--2");
			renderTreeBuilder.AddMarkupContent(284, "<span class=\"t-label\">stats</span>\n            ");
			renderTreeBuilder.OpenElement(285, "div");
			renderTreeBuilder.AddAttribute(286, "style", "display:flex");
			renderTreeBuilder.OpenComponent<StatReadout>(287);
			renderTreeBuilder.AddComponentParameter(288, "Stat", "atk");
			renderTreeBuilder.AddComponentParameter(289, "Value", RuntimeHelpers.TypeCheck(2));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(290, "\n              ");
			renderTreeBuilder.OpenComponent<StatReadout>(291);
			renderTreeBuilder.AddComponentParameter(292, "Stat", "thw");
			renderTreeBuilder.AddComponentParameter(293, "Value", RuntimeHelpers.TypeCheck(1));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(294, "\n              ");
			renderTreeBuilder.OpenComponent<StatReadout>(295);
			renderTreeBuilder.AddComponentParameter(296, "Stat", "def");
			renderTreeBuilder.AddComponentParameter(297, "Value", RuntimeHelpers.TypeCheck(3));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(298, "\n              ");
			renderTreeBuilder.OpenComponent<StatReadout>(299);
			renderTreeBuilder.AddComponentParameter(300, "Stat", "rec");
			renderTreeBuilder.AddComponentParameter(301, "Value", RuntimeHelpers.TypeCheck(3));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(302, "\n\n      ");
		__builder.OpenComponent<Panel>(303);
		__builder.AddComponentParameter(304, "Title", "Cards");
		__builder.AddAttribute(305, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(306, "<p class=\"t-prose\">\n          Real art, real states. Thickness and cast shadow come from one light source at\n          the upper left; every state below is a physical treatment on the object, not a\n          label beside it.\n        </p>\n        ");
			renderTreeBuilder.OpenElement(307, "div");
			renderTreeBuilder.AddAttribute(308, "class", "spec-cards");
			(string, string, string, bool, bool, bool, bool, bool)[] cardStates = CardStates;
			for (int i = 0; i < cardStates.Length; i++)
			{
				var (value, value2, textContent, value3, value4, value5, targeted, confused) = cardStates[i];
				renderTreeBuilder.OpenElement(309, "div");
				renderTreeBuilder.AddAttribute(310, "class", "stack stack--2");
				renderTreeBuilder.OpenComponent<Card>(311);
				renderTreeBuilder.AddComponentParameter(312, "Art", RuntimeHelpers.TypeCheck(value));
				renderTreeBuilder.AddComponentParameter(313, "Name", RuntimeHelpers.TypeCheck(value2));
				renderTreeBuilder.AddComponentParameter(314, "Size", "board");
				renderTreeBuilder.AddComponentParameter(315, "ShowName", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.AddComponentParameter(316, "Exhausted", RuntimeHelpers.TypeCheck(value3));
				renderTreeBuilder.AddComponentParameter(317, "Dimmed", RuntimeHelpers.TypeCheck(value4));
				renderTreeBuilder.AddComponentParameter(318, "Targetable", RuntimeHelpers.TypeCheck(value5));
				renderTreeBuilder.AddComponentParameter(319, "Targeted", RuntimeHelpers.TypeCheck(targeted));
				renderTreeBuilder.AddComponentParameter(320, "Confused", RuntimeHelpers.TypeCheck(confused));
				renderTreeBuilder.AddComponentParameter(321, "Grabbable", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.AddAttribute(322, "Markers", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					if (confused)
					{
						renderTreeBuilder2.OpenComponent<StatusMarker>(323);
						renderTreeBuilder2.AddComponentParameter(324, "Type", "confused");
						renderTreeBuilder2.CloseComponent();
					}
					if (targeted)
					{
						renderTreeBuilder2.OpenComponent<StatusMarker>(325);
						renderTreeBuilder2.AddComponentParameter(326, "Type", "tough");
						renderTreeBuilder2.CloseComponent();
					}
				}));
				renderTreeBuilder.AddAttribute(327, "Foot", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddMarkupContent(328, "<div class=\"statbar\"><div>3<small>ATK</small></div>\n                    <div>1<small>SCH</small></div>\n                    <div>6<small>HP</small></div></div>");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.AddMarkupContent(329, "\n              ");
				renderTreeBuilder.OpenElement(330, "span");
				renderTreeBuilder.AddAttribute(331, "class", "t-label");
				renderTreeBuilder.AddContent(332, textContent);
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.OpenElement(333, "div");
			renderTreeBuilder.AddAttribute(334, "class", "stack stack--2");
			renderTreeBuilder.OpenComponent<CardBack>(335);
			renderTreeBuilder.AddComponentParameter(336, "Kind", "encounter");
			renderTreeBuilder.AddComponentParameter(337, "Count", RuntimeHelpers.TypeCheck(9));
			renderTreeBuilder.AddComponentParameter(338, "Label", "Encounter");
			renderTreeBuilder.AddComponentParameter(339, "Size", "board");
			renderTreeBuilder.AddComponentParameter(340, "ShowLabel", RuntimeHelpers.TypeCheck(value: false));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(341, "\n            ");
			renderTreeBuilder.AddMarkupContent(342, "<span class=\"t-label\">face down</span>");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(343, "\n\n      ");
		__builder.OpenComponent<Panel>(344);
		__builder.AddComponentParameter(345, "Title", "The caption box");
		__builder.AddAttribute(346, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(347, "<p class=\"t-prose\">\n          The one place the interface speaks, and the single place on screen the eye\n          learns to check. In game it lives at the top of the rail on desktop and in a\n          sheet above the action bar on a phone &mdash; same component, same identity.\n        </p>\n        ");
			renderTreeBuilder.OpenElement(348, "div");
			renderTreeBuilder.AddAttribute(349, "class", "spec-two");
			renderTreeBuilder.OpenComponent<CaptionBox>(350);
			renderTreeBuilder.AddComponentParameter(351, "Source", "Swinging Web Kick");
			renderTreeBuilder.AddComponentParameter(352, "Text", "Choose an enemy to deal 5 damage");
			renderTreeBuilder.AddComponentParameter(353, "Hint", "Click a target on the table. Tiger Shark is selected — 4 HP, Tough, so 5 damage removes Tough and leaves 1.");
			renderTreeBuilder.AddAttribute(354, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.OpenComponent<Button>(355);
				renderTreeBuilder2.AddComponentParameter(356, "Weight", "primary");
				renderTreeBuilder2.AddAttribute(357, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(358, "Confirm");
				}));
				renderTreeBuilder2.CloseComponent();
				renderTreeBuilder2.AddMarkupContent(359, "\n              ");
				renderTreeBuilder2.OpenComponent<Button>(360);
				renderTreeBuilder2.AddComponentParameter(361, "Weight", "quiet");
				renderTreeBuilder2.AddAttribute(362, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(363, "Cancel");
				}));
				renderTreeBuilder2.CloseComponent();
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(364, "\n          ");
			renderTreeBuilder.OpenElement(365, "div");
			renderTreeBuilder.AddAttribute(366, "class", "panel--filled");
			renderTreeBuilder.AddAttribute(367, "style", "padding:0");
			renderTreeBuilder.AddMarkupContent(368, "<div class=\"rail__head\"><span class=\"t-label t-label--lg t-label--bright\">Event log</span>\n              <span class=\"t-label\">Turn 8</span></div>\n            ");
			renderTreeBuilder.OpenElement(369, "ul");
			renderTreeBuilder.AddAttribute(370, "class", "log");
			(string, string)[] log = Log;
			for (int num = 0; num < log.Length; num++)
			{
				var (text, textContent) = log[num];
				renderTreeBuilder.OpenElement(371, "li");
				renderTreeBuilder.AddAttribute(372, "class", "log__row log__row--" + text);
				renderTreeBuilder.AddMarkupContent(373, "<b class=\"log__kind\"></b>");
				renderTreeBuilder.OpenElement(374, "span");
				renderTreeBuilder.AddContent(375, textContent);
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(376, "\n\n      ");
		__builder.OpenComponent<Panel>(377);
		__builder.AddComponentParameter(378, "Title", "Fields");
		__builder.AddAttribute(379, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(380, "<div class=\"spec-two\"><div class=\"field\"><label class=\"t-label\" for=\"spec-deck\">MarvelCDB deck</label>\n            <input class=\"field__input\" id=\"spec-deck\" placeholder=\"Paste a deck URL or ID\">\n            <span class=\"field__hint\">Public decklists only. The deck is validated before the game starts.</span></div>\n          <div class=\"field\"><label class=\"t-label\" for=\"spec-bad\">Deck</label>\n            <input class=\"field__input\" id=\"spec-bad\" value=\"marvelcdb.com/decklist/view/0\">\n            <span class=\"field__error\">That deck is private, so it cannot be read. Make it public on MarvelCDB and try again.</span></div></div>");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(381, "\n\n      ");
		__builder.OpenComponent<Panel>(382);
		__builder.AddComponentParameter(383, "Title", "Motion");
		__builder.AddAttribute(384, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(385, "<p class=\"t-prose\">\n          Every effect in the app, at its real duration. Nothing exceeds 250ms, nothing\n          queues, everything is interruptible, and reduced motion removes all of it while\n          keeping every state change.\n        </p>\n        ");
			renderTreeBuilder.OpenElement(386, "div");
			renderTreeBuilder.AddAttribute(387, "class", "row row--3 row--wrap");
			renderTreeBuilder.OpenComponent<Button>(388);
			renderTreeBuilder.AddComponentParameter(389, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Replay("m-land"))));
			renderTreeBuilder.AddAttribute(390, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(391, "Card lands — 190ms");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(392, "\n          ");
			renderTreeBuilder.OpenComponent<Button>(393);
			renderTreeBuilder.AddComponentParameter(394, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Replay("m-hit"))));
			renderTreeBuilder.AddAttribute(395, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(396, "Damage — 140ms");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(397, "\n          ");
			renderTreeBuilder.OpenComponent<Button>(398);
			renderTreeBuilder.AddComponentParameter(399, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Replay("m-punch"))));
			renderTreeBuilder.AddAttribute(400, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(401, "Status — 140ms");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(402, "\n          ");
			renderTreeBuilder.OpenComponent<Button>(403);
			renderTreeBuilder.AddComponentParameter(404, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Replay("m-drop"))));
			renderTreeBuilder.AddAttribute(405, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(406, "Threat token — 190ms");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(407, "\n          ");
			renderTreeBuilder.OpenComponent<Button>(408);
			renderTreeBuilder.AddComponentParameter(409, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Replay("m-shove"))));
			renderTreeBuilder.AddAttribute(410, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(411, "Villain attacks — 240ms");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(412, "\n        ");
			renderTreeBuilder.OpenElement(413, "div");
			renderTreeBuilder.AddAttribute(414, "class", "spec-motion");
			renderTreeBuilder.OpenElement(415, "div");
			renderTreeBuilder.AddAttribute(416, "class", _anim);
			renderTreeBuilder.OpenComponent<Card>(417);
			renderTreeBuilder.AddComponentParameter(418, "Art", "/images/cards/01131.webp");
			renderTreeBuilder.AddComponentParameter(419, "Name", "Tiger Shark");
			renderTreeBuilder.AddComponentParameter(420, "Size", "mini");
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(421, "\n          ");
			renderTreeBuilder.OpenElement(422, "span");
			renderTreeBuilder.AddAttribute(423, "class", "t-tiny t-ink-3");
			renderTreeBuilder.AddContent(424, _reduced ? "Reduced motion is on: the state changes, the travel does not." : "Press a button.");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(425, "\n\n      ");
		__builder.OpenComponent<Panel>(426);
		__builder.AddComponentParameter(427, "Title", "Sheet");
		__builder.AddAttribute(428, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenElement(429, "div");
			renderTreeBuilder.AddAttribute(430, "class", "row row--3");
			renderTreeBuilder.OpenComponent<Button>(431);
			renderTreeBuilder.AddComponentParameter(432, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
			{
				_sheet = true;
			})));
			renderTreeBuilder.AddAttribute(433, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(434, "Open a sheet");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.AddMarkupContent(435, "\n          ");
			renderTreeBuilder.AddMarkupContent(436, "<span class=\"t-tiny t-ink-3\">\n            The mobile-first surface, used at every width. Escape closes it.\n          </span>");
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(437, "\n\n      ");
		__builder.OpenComponent<Panel>(438);
		__builder.AddComponentParameter(439, "Title", "Decisions");
		__builder.AddAttribute(440, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(441, "<p class=\"t-prose\">\n          The two decision surfaces that cannot be reached on demand in a game:\n          splitting damage, and sorting cards into places. Live components, not\n          pictures &mdash; the buttons work, so the layout can be checked at any\n          width and the counts can be driven to their limits.\n        </p>\n        ");
			renderTreeBuilder.OpenElement(442, "div");
			renderTreeBuilder.AddAttribute(443, "class", "spec-prompt");
			renderTreeBuilder.OpenComponent<PromptHost>(444);
			renderTreeBuilder.AddComponentParameter(445, "Decision", RuntimeHelpers.TypeCheck(SplitDecision));
			renderTreeBuilder.AddComponentParameter(446, "OnChoice", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)Swallow)));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(447, "\n        ");
			renderTreeBuilder.OpenElement(448, "div");
			renderTreeBuilder.AddAttribute(449, "class", "spec-prompt");
			renderTreeBuilder.OpenComponent<PromptHost>(450);
			renderTreeBuilder.AddComponentParameter(451, "Decision", RuntimeHelpers.TypeCheck(BinDecision));
			renderTreeBuilder.AddComponentParameter(452, "OnChoice", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)Swallow)));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(453, "\n\n");
		__builder.OpenComponent<Sheet>(454);
		__builder.AddComponentParameter(455, "Open", RuntimeHelpers.TypeCheck(_sheet));
		__builder.AddComponentParameter(456, "Title", "Event log");
		__builder.AddComponentParameter(457, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
		{
			_sheet = false;
		})));
		__builder.AddAttribute(458, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenElement(459, "ul");
			renderTreeBuilder.AddAttribute(460, "class", "log");
			renderTreeBuilder.AddAttribute(461, "style", "margin:calc(var(--s-4) * -1)");
			(string, string)[] log = Log;
			for (int i = 0; i < log.Length; i++)
			{
				var (text, textContent) = log[i];
				renderTreeBuilder.OpenElement(462, "li");
				renderTreeBuilder.AddAttribute(463, "class", "log__row log__row--" + text);
				renderTreeBuilder.AddMarkupContent(464, "<b class=\"log__kind\"></b>");
				renderTreeBuilder.OpenElement(465, "span");
				renderTreeBuilder.AddContent(466, textContent);
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
	}

	private static string IconTone(string n)
	{
		switch (n)
		{
		case "res-physical":
		case "atk":
		case "aggression":
			return "spec-icon--physical";
		case "thw":
		case "leadership":
		case "res-mental":
		case "stunned":
			return "spec-icon--mental";
		case "res-energy":
			return "spec-icon--energy";
		case "res-wild":
			return "spec-icon--wild";
		case "confused":
			return "spec-icon--confused";
		case "acceleration":
		case "justice":
		case "crisis":
		case "guard":
		case "empowered":
			return "spec-icon--crisis";
		case "def":
		case "rec":
		case "protection":
		case "tough":
			return "spec-icon--hero";
		case "weakened":
		case "retaliate":
		case "hp":
			return "spec-icon--villain";
		case "sch":
		case "scheme":
		case "threat":
			return "spec-icon--accent";
		default:
			return "";
		}
	}

	private static Task Swallow(string _)
	{
		return Task.CompletedTask;
	}

	private async Task Replay(string cls)
	{
		_anim = "";
		StateHasChanged();
		await Task.Yield();
		_anim = cls;
	}
}
