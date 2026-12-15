using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.Library;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/mcdc")]
[Route("/mc-dc")]
public class MCDC : ComponentBase
{
	private sealed record McdcCard(string Code, string Name, string Type);

	private sealed record Battle(string Title, string Blurb, McdcCard Card, string[] Tags, McdcCard? Reward, bool Branch = false);

	private sealed record Scenario(string VillainId, string Name, string Kind, string Blurb, string Recommended, McdcCard Card, string? Modules = null);

	private sealed record SetTile(string Id, string Name, string Blurb, McdcCard Card);

	private static readonly McdcCard Hobgoblin = new McdcCard("6071A", "Hobgoblin", "Villain");

	private static readonly McdcCard Jigsaw = new McdcCard("6056A", "Jigsaw", "Villain");

	private static readonly List<McdcCard> HeroFan = new List<McdcCard>
	{
		new McdcCard("6048A", "Count Nefaria", "Villain"),
		Hobgoblin,
		new McdcCard("6086A", "Punisher", "Villain"),
		Jigsaw,
		new McdcCard("6053A", "The Rose", "Villain")
	};

	private static readonly List<Battle> Battles = new List<Battle>
	{
		new Battle("Big Apple Gang War!", "Three Capos carve New York into turfs. Work the streets of a 3×3 city, chase the leads, and unmask the Gunrunner.", new McdcCard("6132A", "Big Apple Gang War!", "Environment"), new string[3] { "The Big Apple", "Cops", "Tracksuit Mafia" }, new McdcCard("6132B", "Seized Tech Crates", "Upgrade")),
		new Battle("Tracking the Buyer", "The Gunrunner decides who you hunt; where the last lead was solved decides the Fear No Evil scheme you face.", new McdcCard("6133A", "Tracking the Buyer", "Environment"), new string[3] { "Punisher's Hit List", "The Syndicate", "Capo of the Past" }, new McdcCard("6133B", "Punisher's Ordnance Cache", "Upgrade"), Branch: true),
		new Battle("Punishment", "The Punisher has the Underling you didn't fight in his sights, and you need them alive. Midway, S.H.I.E.L.D. arrives.", new McdcCard("6134A", "Punishment", "Environment"), new string[2] { "Punishment", "Punisher's Armory" }, new McdcCard("6138", "Punisher (ally)", "Ally")),
		new Battle("Kingsfall", "Kingpin, with Frank Castle fighting beside you. Turn the city's support against the King. By dawn, will he fall?", new McdcCard("6135A", "Long Live the King?", "Environment"), new string[3] { "Kingpin", "SWAT Team", "Tracksuit Mafia" }, null)
	};

	private static readonly List<Scenario> Scenarios = new List<Scenario>
	{
		new Scenario("the-big-apple", "The Big Apple", "Scenario · 55 cards", "Three Capos split the city into turfs. Move block by block across nine locations, solve the leads, and survive the gang war until the Gunrunner shows their face.", "Cops + Tracksuit Mafia", new McdcCard("6005", "The City", "Environment")),
		new Scenario("punishment", "Punishment", "Scenario · two villains", "Punisher is hunting an Underling and you need the Underling alive. Defend them, distract him with Target Lock, and don't let them escape.", "Punisher's Armory + Jigsaw or Hobgoblin", new McdcCard("6086A", "Punisher", "Villain"), "punishers-armory,jigsaw-underling"),
		new Scenario("hobgoblin", "Hobgoblin", "Villain · any Fear No Evil scheme", "Goblin Glider and Pumpkin Bombs: a storm of small hits, extra threat and acceleration every time he attacks.", "Two modular sets", Hobgoblin),
		new Scenario("jigsaw", "Jigsaw", "Villain · any Fear No Evil scheme", "Maggia muscle in waves. Every attack drags a minion back off the encounter discard pile.", "Two modular sets", Jigsaw)
	};

	private static readonly List<McdcCard> Capos = new List<McdcCard>
	{
		new McdcCard("6048A", "Count Nefaria", "Villain"),
		new McdcCard("6049A", "Crime-Master", "Villain"),
		new McdcCard("6050A", "Ringmaster", "Villain"),
		new McdcCard("6051A", "Lady Yulan", "Villain"),
		new McdcCard("6052A", "Mister Negative", "Villain"),
		new McdcCard("6053A", "The Rose", "Villain"),
		new McdcCard("6054A", "Nightshade", "Villain"),
		new McdcCard("6055A", "Diamondback", "Villain")
	};

	private static readonly List<SetTile> Sets = new List<SetTile>
	{
		new SetTile("punishers-hit-list", "Punisher's Hit List", "The Punisher stalks the board, gunning for whoever has the fewest hit points. Every kill feeds his Hit List until it flips to Satchel Charge.", new McdcCard("6107", "Punisher", "Minion")),
		new SetTile("punishers-armory", "Punisher's Armory", "Shotgun, sniper rifle, SMG, frag grenade. Whoever holds the Armory keeps the villain armed.", new McdcCard("6115", "Punisher's Shotgun", "Attachment")),
		new SetTile("the-syndicate", "The Syndicate", "Beetle, White Rabbit, Electro, Lady Octopus, Scorpia and Trapster. Take one down and another Criminal answers.", new McdcCard("6125", "Beetle", "Minion")),
		new SetTile("swat-team", "SWAT Team", "Every enemy you defeat brings the cops closer. Five wanted counters and the heroes go down too.", new McdcCard("6120", "Cole North", "Minion")),
		new SetTile("capo-of-the-past", "Capo of the Past", "A random Big Apple capo returns as an Elite minion with steady and villainous.", new McdcCard("6139", "Capo of the Past", "Attachment"))
	};

	private static readonly List<(string Role, string Names)> Credits = new List<(string, string)>
	{
		("Lead organizers", "VJakson (Brian), InigoMontoya (Dave), JG (Jonah), Phork37 (Phil), Boomguy (Trevor)"),
		("Custom content development", "Brian, Jonah, Trevor"),
		("Additional development", "CDB (Chris), Marvin, Phil, Scott"),
		("Campaign insert", "Chris"),
		("Full art reprint development", "Jonah, Marvin, Scott, Tim"),
		("Playtesters", "Alyssa, Chris, Craig, Dave, Darren, Derek, Derek, Erin, James, Marvin, Maris, Max, Michael, Tyler, Paul, Pedro, Scott, Tim"),
		("Extra special thanks", "David, Rob and Leo from Huzzah Hobbies")
	};

	private List<CardViewer.ViewerCard> viewerCards = new List<CardViewer.ViewerCard>();

	private int viewIndex = -1;

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "MC/DC 2026 - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n\n");
		__builder.OpenElement(4, "section");
		__builder.AddAttribute(5, "class", "mcdc-hero");
		__builder.AddMarkupContent(6, "<div class=\"mcdc-hero__sky\" aria-hidden=\"true\"></div>\n    <div class=\"mcdc-hero__rain\" aria-hidden=\"true\"></div>\n    ");
		__builder.OpenElement(7, "div");
		__builder.AddAttribute(8, "class", "page__inner mcdc-hero__inner");
		__builder.OpenElement(9, "div");
		__builder.AddAttribute(10, "class", "mcdc-hero__copy");
		__builder.AddMarkupContent(11, "<div class=\"mcdc-eyebrow\">Fan-made event content · New York · 2026</div>\n            ");
		__builder.AddMarkupContent(12, "<h1 class=\"mcdc-logo\"><img src=\"/images/mcdc/logo.webp\" alt=\"MC/DC\" width=\"1102\" height=\"373\">\n                <span class=\"mcdc-logo__year\">2026</span></h1>\n            ");
		__builder.AddMarkupContent(13, "<p class=\"mcdc-hero__lede\">\n                New York at night was a ledger with too many open tabs. Crates of military-grade weapons are flooding the\n                streets. Follow the leads through the city's gangs, track the buyer, survive the Punisher's justice, and\n                bring down the King.\n            </p>\n            ");
		__builder.OpenElement(14, "div");
		__builder.AddAttribute(15, "class", "mcdc-hero__cta");
		__builder.OpenComponent<Button>(16);
		__builder.AddComponentParameter(17, "Weight", "primary");
		__builder.AddComponentParameter(18, "Size", "lg");
		__builder.AddComponentParameter(19, "Href", "/campaigns/mcdc-2026");
		__builder.AddComponentParameter(20, "Class", "mcdc-bolt-btn");
		__builder.AddAttribute(21, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(22, "Start the campaign");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(23, "\n                ");
		__builder.OpenComponent<Button>(24);
		__builder.AddComponentParameter(25, "Weight", "standard");
		__builder.AddComponentParameter(26, "Size", "lg");
		__builder.AddComponentParameter(27, "Href", RuntimeHelpers.TypeCheck(QuickPlay("the-big-apple")));
		__builder.AddComponentParameter(28, "Class", "mcdc-ghost-btn");
		__builder.AddAttribute(29, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(30, "Quick play The Big Apple");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(31, "\n            ");
		__builder.AddMarkupContent(32, "<div class=\"mcdc-facts\"><span><b>4</b> battles</span>\n                <span><b>2</b> scenarios</span>\n                <span><b>2</b> new villains</span>\n                <span><b>5</b> modular sets</span>\n                <span><b>8</b> capos</span></div>");
		__builder.CloseElement();
		__builder.AddMarkupContent(33, "\n        ");
		__builder.OpenElement(34, "div");
		__builder.AddAttribute(35, "class", "mcdc-fan");
		__builder.AddAttribute(36, "aria-label", "Key cards");
		foreach (var item2 in HeroFan.Select((McdcCard c, int i) => (c: c, i: i)))
		{
			var (card, num) = item2;
			__builder.OpenElement(37, "button");
			__builder.AddAttribute(38, "type", "button");
			__builder.AddAttribute(39, "class", "mcdc-fan__card");
			__builder.AddAttribute(40, "style", "--i:" + num + "; --n:" + HeroFan.Count);
			__builder.AddAttribute(41, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				Open(card);
			}));
			__builder.AddAttribute(42, "aria-label", "View " + card.Name);
			__builder.OpenElement(43, "img");
			__builder.AddAttribute(44, "src", Art(card.Code));
			__builder.AddAttribute(45, "alt");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(46, "\n\n");
		__builder.OpenElement(47, "div");
		__builder.AddAttribute(48, "class", "page mcdc");
		__builder.OpenElement(49, "div");
		__builder.AddAttribute(50, "class", "page__inner");
		__builder.OpenElement(51, "section");
		__builder.AddAttribute(52, "class", "mcdc-section");
		__builder.AddAttribute(53, "id", "campaign");
		__builder.AddMarkupContent(54, "<header class=\"mcdc-head\"><div class=\"page__eyebrow\">The campaign</div>\n                <h2 class=\"mcdc-h2\">Four battles. One city.</h2>\n                <p class=\"mcdc-lede\">Every battle decides the next: who ran the guns picks the villain you chase, where the trail\n                    ended picks the scheme, and what you seize comes with you. Solo, multi-handed or online.</p></header>\n\n            ");
		__builder.OpenElement(55, "ol");
		__builder.AddAttribute(56, "class", "mcdc-battles");
		foreach (var item3 in Battles.Select((Battle b, int i) => (b: b, i: i)))
		{
			Battle battle = item3.b;
			int item = item3.i;
			__builder.OpenElement(57, "li");
			__builder.AddAttribute(58, "class", "mcdc-battle");
			__builder.AddAttribute(59, "style", "--i:" + item);
			__builder.OpenElement(60, "button");
			__builder.AddAttribute(61, "type", "button");
			__builder.AddAttribute(62, "class", "mcdc-battle__art");
			__builder.AddAttribute(63, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				Open(battle.Card);
			}));
			__builder.AddAttribute(64, "aria-label", "View " + battle.Card.Name);
			__builder.OpenElement(65, "img");
			__builder.AddAttribute(66, "src", Art(battle.Card.Code));
			__builder.AddAttribute(67, "alt");
			__builder.AddAttribute(68, "loading", "lazy");
			__builder.CloseElement();
			__builder.AddMarkupContent(69, "\n                            ");
			__builder.OpenElement(70, "span");
			__builder.AddAttribute(71, "class", "mcdc-battle__n");
			__builder.AddContent(72, (item + 1).ToString("00"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(73, "\n                        ");
			__builder.OpenElement(74, "div");
			__builder.AddAttribute(75, "class", "mcdc-battle__text");
			__builder.OpenElement(76, "h3");
			__builder.AddAttribute(77, "class", "mcdc-h3");
			__builder.AddContent(78, battle.Title);
			__builder.CloseElement();
			__builder.AddMarkupContent(79, "\n                            ");
			__builder.OpenElement(80, "p");
			__builder.AddContent(81, battle.Blurb);
			__builder.CloseElement();
			if (battle.Branch)
			{
				__builder.OpenElement(82, "div");
				__builder.AddAttribute(83, "class", "mcdc-branch");
				__builder.AddAttribute(84, "aria-label", "Hobgoblin or Jigsaw");
				__builder.OpenElement(85, "button");
				__builder.AddAttribute(86, "type", "button");
				__builder.AddAttribute(87, "class", "mcdc-branch__face");
				__builder.AddAttribute(88, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Open(Hobgoblin);
				}));
				__builder.OpenElement(89, "img");
				__builder.AddAttribute(90, "src", Art(Hobgoblin.Code));
				__builder.AddAttribute(91, "alt", "Hobgoblin");
				__builder.AddAttribute(92, "loading", "lazy");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(93, "\n                                    ");
				__builder.AddMarkupContent(94, "<span class=\"mcdc-branch__or\">or</span>\n                                    ");
				__builder.OpenElement(95, "button");
				__builder.AddAttribute(96, "type", "button");
				__builder.AddAttribute(97, "class", "mcdc-branch__face");
				__builder.AddAttribute(98, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Open(Jigsaw);
				}));
				__builder.OpenElement(99, "img");
				__builder.AddAttribute(100, "src", Art(Jigsaw.Code));
				__builder.AddAttribute(101, "alt", "Jigsaw");
				__builder.AddAttribute(102, "loading", "lazy");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(103, "div");
			__builder.AddAttribute(104, "class", "mcdc-tags");
			string[] tags = battle.Tags;
			foreach (string textContent in tags)
			{
				__builder.OpenElement(105, "span");
				__builder.AddAttribute(106, "class", "mcdc-tag");
				__builder.AddContent(107, textContent);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			McdcCard reward = battle.Reward;
			if ((object)reward != null)
			{
				__builder.OpenElement(108, "button");
				__builder.AddAttribute(109, "type", "button");
				__builder.AddAttribute(110, "class", "mcdc-reward");
				__builder.AddAttribute(111, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Open(reward);
				}));
				__builder.OpenElement(112, "img");
				__builder.AddAttribute(113, "src", Art(reward.Code));
				__builder.AddAttribute(114, "alt");
				__builder.AddAttribute(115, "loading", "lazy");
				__builder.CloseElement();
				__builder.AddMarkupContent(116, "\n                                    ");
				__builder.OpenElement(117, "span");
				__builder.AddMarkupContent(118, "<span class=\"mcdc-reward__k\">Win and keep</span>");
				__builder.OpenElement(119, "span");
				__builder.AddAttribute(120, "class", "mcdc-reward__name");
				__builder.AddContent(121, reward.Name);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(122, "\n\n            ");
		__builder.OpenElement(123, "div");
		__builder.AddAttribute(124, "class", "mcdc-callout");
		__builder.AddMarkupContent(125, "<div><div class=\"mcdc-callout__title\">Bring the whole crew</div>\n                    <p>Play it solo, multi-handed, or online with friends. Each battle remembers what you unmasked and what you seized.</p></div>\n                ");
		__builder.OpenComponent<Button>(126);
		__builder.AddComponentParameter(127, "Weight", "primary");
		__builder.AddComponentParameter(128, "Size", "lg");
		__builder.AddComponentParameter(129, "Href", "/campaigns/mcdc-2026");
		__builder.AddComponentParameter(130, "Class", "mcdc-bolt-btn");
		__builder.AddAttribute(131, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(132, "Start the campaign");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(133, "\n\n        ");
		__builder.OpenElement(134, "section");
		__builder.AddAttribute(135, "class", "mcdc-section");
		__builder.AddAttribute(136, "id", "scenarios");
		__builder.AddMarkupContent(137, "<header class=\"mcdc-head\"><div class=\"page__eyebrow\">Scenarios and villains</div>\n                <h2 class=\"mcdc-h2\">Pick a fight</h2>\n                <p class=\"mcdc-lede\">Each one opens the custom game builder already set up with its recommended sets. Choose your deck and go.</p></header>\n            ");
		__builder.OpenElement(138, "div");
		__builder.AddAttribute(139, "class", "mcdc-scenarios");
		foreach (Scenario s in Scenarios)
		{
			__builder.OpenElement(140, "article");
			__builder.AddAttribute(141, "class", "mcdc-scn");
			__builder.OpenElement(142, "button");
			__builder.AddAttribute(143, "type", "button");
			__builder.AddAttribute(144, "class", "mcdc-scn__art");
			__builder.AddAttribute(145, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				Open(s.Card);
			}));
			__builder.AddAttribute(146, "aria-label", "View " + s.Card.Name);
			__builder.OpenElement(147, "img");
			__builder.AddAttribute(148, "src", Art(s.Card.Code));
			__builder.AddAttribute(149, "alt");
			__builder.AddAttribute(150, "loading", "lazy");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(151, "\n                        ");
			__builder.OpenElement(152, "div");
			__builder.AddAttribute(153, "class", "mcdc-scn__text");
			__builder.OpenElement(154, "div");
			__builder.AddAttribute(155, "class", "mcdc-scn__kind");
			__builder.AddContent(156, s.Kind);
			__builder.CloseElement();
			__builder.AddMarkupContent(157, "\n                            ");
			__builder.OpenElement(158, "h3");
			__builder.AddAttribute(159, "class", "mcdc-scn__name");
			__builder.AddContent(160, s.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(161, "\n                            ");
			__builder.OpenElement(162, "p");
			__builder.AddContent(163, s.Blurb);
			__builder.CloseElement();
			__builder.AddMarkupContent(164, "\n                            ");
			__builder.OpenElement(165, "div");
			__builder.AddAttribute(166, "class", "mcdc-scn__rec");
			__builder.AddMarkupContent(167, "<span class=\"t-label\">Recommended</span> ");
			__builder.AddContent(168, s.Recommended);
			__builder.CloseElement();
			__builder.AddMarkupContent(169, "\n                            ");
			__builder.OpenElement(170, "div");
			__builder.AddAttribute(171, "class", "mcdc-scn__cta");
			__builder.OpenComponent<Button>(172);
			__builder.AddComponentParameter(173, "Weight", "primary");
			__builder.AddComponentParameter(174, "Href", RuntimeHelpers.TypeCheck(QuickPlay(s.VillainId, s.Modules)));
			__builder.AddAttribute(175, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(176, "Quick play");
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(177, "\n                                ");
			__builder.OpenElement(178, "a");
			__builder.AddAttribute(179, "class", "mcdc-link");
			__builder.AddAttribute(180, "href", "/cards?villain=" + s.VillainId);
			__builder.AddContent(181, "Every card ");
			__builder.OpenComponent<Glyph>(182);
			__builder.AddComponentParameter(183, "Name", "chevron-right");
			__builder.AddComponentParameter(184, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(185, "\n\n        ");
		__builder.OpenElement(186, "section");
		__builder.AddAttribute(187, "class", "mcdc-section mcdc-capos-wrap");
		__builder.AddMarkupContent(188, "<header class=\"mcdc-head mcdc-head--row\"><div><div class=\"page__eyebrow\">The Big Apple</div>\n                    <h2 class=\"mcdc-h2\">The eight Capos</h2></div>\n                <p class=\"mcdc-lede\">Three run the city's turfs each game. One of them is the Gunrunner.</p></header>\n            ");
		__builder.OpenElement(189, "div");
		__builder.AddAttribute(190, "class", "mcdc-capos");
		foreach (var item4 in Capos.Select((McdcCard c, int i) => (c: c, i: i)))
		{
			var (capo, num3) = item4;
			__builder.OpenElement(191, "button");
			__builder.AddAttribute(192, "type", "button");
			__builder.AddAttribute(193, "class", "mcdc-capo");
			__builder.AddAttribute(194, "style", "--i:" + num3);
			__builder.AddAttribute(195, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				Open(capo);
			}));
			__builder.OpenElement(196, "span");
			__builder.AddAttribute(197, "class", "mcdc-capo__art");
			__builder.OpenElement(198, "img");
			__builder.AddAttribute(199, "src", Art(capo.Code));
			__builder.AddAttribute(200, "alt");
			__builder.AddAttribute(201, "loading", "lazy");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(202, "\n                        ");
			__builder.OpenElement(203, "span");
			__builder.AddAttribute(204, "class", "mcdc-capo__name");
			__builder.AddContent(205, capo.Name);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(206, "\n\n        ");
		__builder.OpenElement(207, "section");
		__builder.AddAttribute(208, "class", "mcdc-section");
		__builder.AddAttribute(209, "id", "sets");
		__builder.AddMarkupContent(210, "<header class=\"mcdc-head\"><div class=\"page__eyebrow\">Modular sets</div>\n                <h2 class=\"mcdc-h2\">Add to any scenario</h2></header>\n            ");
		__builder.OpenElement(211, "div");
		__builder.AddAttribute(212, "class", "mcdc-sets");
		foreach (SetTile set in Sets)
		{
			__builder.OpenElement(213, "a");
			__builder.AddAttribute(214, "class", "mcdc-set");
			__builder.AddAttribute(215, "href", "/cards?set=" + set.Id);
			__builder.OpenElement(216, "span");
			__builder.AddAttribute(217, "class", "mcdc-set__art");
			__builder.OpenElement(218, "img");
			__builder.AddAttribute(219, "src", Art(set.Card.Code));
			__builder.AddAttribute(220, "alt");
			__builder.AddAttribute(221, "loading", "lazy");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(222, "\n                        ");
			__builder.OpenElement(223, "span");
			__builder.AddAttribute(224, "class", "mcdc-set__text");
			__builder.OpenElement(225, "span");
			__builder.AddAttribute(226, "class", "mcdc-set__name");
			__builder.AddContent(227, set.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(228, "\n                            ");
			__builder.OpenElement(229, "span");
			__builder.AddAttribute(230, "class", "mcdc-set__blurb");
			__builder.AddContent(231, set.Blurb);
			__builder.CloseElement();
			__builder.AddMarkupContent(232, "\n                            ");
			__builder.OpenElement(233, "span");
			__builder.AddAttribute(234, "class", "mcdc-link");
			__builder.AddContent(235, "Every card ");
			__builder.OpenComponent<Glyph>(236);
			__builder.AddComponentParameter(237, "Name", "chevron-right");
			__builder.AddComponentParameter(238, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(239, "\n\n        ");
		__builder.OpenElement(240, "section");
		__builder.AddAttribute(241, "class", "mcdc-section mcdc-credits");
		__builder.AddMarkupContent(242, "<header class=\"mcdc-head\"><div class=\"page__eyebrow\">Credits</div>\n                <h2 class=\"mcdc-h2\">Made by the community</h2>\n                <p class=\"mcdc-lede\">MC/DC 2026 is fan-made content from the MC/DC event at Huzzah Hobbies, played here with the creators' blessing.</p></header>\n            ");
		__builder.OpenElement(243, "dl");
		__builder.AddAttribute(244, "class", "mcdc-credits__list");
		foreach (var (textContent2, textContent3) in Credits)
		{
			__builder.OpenElement(245, "div");
			__builder.OpenElement(246, "dt");
			__builder.AddContent(247, textContent2);
			__builder.CloseElement();
			__builder.OpenElement(248, "dd");
			__builder.AddContent(249, textContent3);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(250, "\n            ");
		__builder.AddMarkupContent(251, "<p class=\"mcdc-signoff\">See you in 2027!</p>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(252, "\n\n");
		__builder.OpenComponent<CardViewer>(253);
		__builder.AddComponentParameter(254, "Cards", RuntimeHelpers.TypeCheck(viewerCards));
		__builder.AddComponentParameter(255, "Index", RuntimeHelpers.TypeCheck(viewIndex));
		__builder.AddComponentParameter(256, "IndexChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (int i) =>
		{
			viewIndex = i;
		})));
		__builder.CloseComponent();
	}

	private static string Art(string code)
	{
		return "/images/cards/" + code + ".webp";
	}

	private static string QuickPlay(string villainId, string? modules = null)
	{
		return "/?villain=" + Uri.EscapeDataString(villainId) + ((modules == null) ? "" : ("&modules=" + Uri.EscapeDataString(modules)));
	}

	protected override void OnInitialized()
	{
		List<McdcCard> source = (from c in HeroFan.Concat(Battles.SelectMany((Battle b) => new McdcCard[1] { b.Card }.Concat(((object)b.Reward == null) ? Array.Empty<McdcCard>() : new McdcCard[1] { b.Reward }))).Concat(new McdcCard[2] { Hobgoblin, Jigsaw }).Concat(Scenarios.Select((Scenario s) => s.Card))
				.Concat(Capos)
				.Concat(Sets.Select((SetTile s) => s.Card))
			group c by c.Code into g
			select g.First()).ToList();
		viewerCards = source.Select((McdcCard c) => new CardViewer.ViewerCard(c.Name, c.Type, "MC/DC 2026", Art(c.Code), 1)).ToList();
	}

	private void Open(McdcCard card)
	{
		viewIndex = Math.Max(0, viewerCards.FindIndex((CardViewer.ViewerCard v) => v.ImageUrl == Art(card.Code)));
	}
}
