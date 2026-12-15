using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class TutorialCoach : ComponentBase, IAsyncDisposable
{
	private sealed class Ctx
	{
		public required GameStateSnapshot S { get; init; }

		public PlayerStateDto? Me { get; init; }

		public bool Hero => Me?.IsHeroForm ?? false;

		public bool Ready => Me?.Ready ?? false;

		public int Turn => S.TurnNumber;

		public string Decision => S.PendingDecision?.DecisionType ?? "";

		public bool Mulligan
		{
			get
			{
				if (!(Decision == "Mulligan"))
				{
					return S.CurrentPhase.Contains("Mulligan");
				}
				return true;
			}
		}

		public bool VillainPhase => S.CurrentPhase.Contains("Villain");

		public bool PlayerPhase
		{
			get
			{
				if (!VillainPhase && !Mulligan && S.CurrentPhase.Contains("Player"))
				{
					return !S.GameOver;
				}
				return false;
			}
		}

		public VillainStateDto V => S.Villain;

		public SchemeStateDto? Main => S.MainSchemes.FirstOrDefault();

		public int Threat => Main?.Threat ?? 0;

		public int Limit => (Main?.ThreatLimit).GetValueOrDefault();

		public int SideThreat => S.SideSchemes.Sum((SchemeStateDto s) => s.Threat);

		public bool AnyEnemyStunned
		{
			get
			{
				if (!V.Stunned)
				{
					return S.Minions.Any((MinionStateDto m) => m.Stunned);
				}
				return true;
			}
		}

		public bool InHand(string name)
		{
			PlayerStateDto? me = Me;
			if (me == null)
			{
				return false;
			}
			return me.Hand?.Any((CardDto c) => c.Name == name) == true;
		}

		public bool InPlay(string name)
		{
			if (Me != null)
			{
				return Me.Allies.Concat(Me.Supports).Concat(Me.Upgrades).Any((CardDto c) => c.Name == name);
			}
			return false;
		}
	}

	private sealed record Lesson(string Id, string Title, Func<Ctx, string> Body, string? Spot = null, bool Step = false, Func<Ctx, bool>? When = null, Func<Ctx, bool>? Done = null, Func<Ctx, bool>? Skip = null, string? Button = null, string? Waiting = null);

	private sealed class Saved
	{
		public List<string>? Done { get; set; }

		public bool Minimized { get; set; }
	}

	private static readonly IReadOnlyList<Lesson> Lessons = new List<Lesson>
	{
		new Lesson("gameover", "", (Ctx c) => (!GameStateSnapshot.IsVictoryResult(c.S.Result)) ? Defeat(c) : Victory(c), null, Step: false, (Ctx c) => c.S.GameOver),
		new Lesson("interrupt", "Something triggered", (Ctx c) => "Something that just happened lets you use a card or ability, even though it is not your turn. <b>Spider-Sense</b> draws you a card when a villain attacks you. <b>Backflip</b> prevents all the damage from one attack. Cards like these are worth holding for this moment.", ".prompt-stage__panel", Step: false, (Ctx c) => c.Decision == "InterruptSelection", (Ctx c) => c.Decision != "InterruptSelection"),
		new Lesson("defend", "Rhino attacks", (Ctx c) => "Your cards readied at the end of your turn, so Spider-Man can <b>defend</b>: his DEF is taken off the damage, but he exhausts, and he stays exhausted through your next turn. Or <b>take the damage</b> and keep him ready to attack.<br><br>The <b>boost card</b> turned over from the encounter deck adds its boost icons to Rhino's attack.", ".stage", Step: false, (Ctx c) =>
		{
			string decision = c.Decision;
			return (decision == "DefendDecision" || decision == "DefendRequest") ? true : false;
		}, (Ctx c) =>
		{
			string decision = c.Decision;
			bool flag = ((decision == "DefendDecision" || decision == "DefendRequest") ? true : false);
			return !flag;
		}, null, null, "Pick who defends, or take the hit."),
		new Lesson("welcome", "Learn Marvel Champions", (Ctx c) => "You are Spider-Man, and Rhino is breaking into a lab. <b>You win</b> by defeating both of Rhino's stages. <b>You lose</b> if you are defeated, or if his scheme reaches its threat limit.<br><br>This game is set up so each part of a turn comes up in order. Your choices are real, so play it however you like.", null, Step: true, null, null, (Ctx c) => c.Turn > 1, "Show me around"),
		new Lesson("villain", "The villain", (Ctx c) => $"Rhino has <b>{c.V.MaxHealth} hit points</b> at stage I. Bring them to 0 and stage II arrives with a fresh set. Defeat stage II to win.", ".stage", Step: true, null, null, (Ctx c) => c.Turn > 1),
		new Lesson("scheme", "The main scheme", (Ctx c) => $"This is Rhino's plan, <b>The Break-In!</b> Threat is added to it every villain phase. At <b>{c.Limit} threat</b> he gets away and you lose. " + "Hitting Rhino never removes threat. Only thwarting does.", ".track", Step: true, null, null, (Ctx c) => c.Turn > 1),
		new Lesson("identity", "You", (Ctx c) => "Your identity card has two sides. This is <b>Peter Parker</b>, the alter-ego. Flip it and you are <b>Spider-Man</b>, the hero.<br><br>As a hero you can attack and thwart. As an alter-ego you can recover, and Rhino schemes against you instead of attacking.", ".identity", Step: true, null, null, (Ctx c) => c.Turn > 1),
		new Lesson("encounter", "The encounter deck", (Ctx c) => "Rhino's deck of henchmen, tricks and extra schemes. You are dealt one of these cards every villain phase.", "[data-encounter-deck]", Step: true, null, null, (Ctx c) => c.Turn > 1),
		new Lesson("mulligan", "Your opening hand", (Ctx c) => "Before the first turn you may discard any of these cards and draw replacements, once.<br><br><b>First Aid</b> heals damage, but you are at full health, so it does nothing yet. Click First Aid, then <b>Mulligan</b>. Or keep the hand you have.", ".hand", Step: true, (Ctx c) => c.Mulligan, (Ctx c) => !c.Mulligan, (Ctx c) => !c.Mulligan, null, "Choose cards to replace, or keep your hand."),
		new Lesson("anatomy", "Reading a card", (Ctx c) => "The number at the top left of a card is its <b>cost</b>. The icons at the bottom left are the <b>resources</b> it is worth when you spend it to pay for something else.<br><br>So every card in your hand is two things: a card to play, and money to pay with. Hover over a card (long-press on a phone) to read it full size.", ".hand", Step: true, (Ctx c) => c.PlayerPhase, null, (Ctx c) => c.Turn > 1),
		new Lesson("aunt-may", "Play a card", (Ctx c) => "<b>Aunt May</b> is a support. Supports stay in play to be used again. She costs 1.<br><br>Click Aunt May, then Play. To pay, click <b>Peter Parker</b> under <i>Also spendable</i>: his <b>Scientist</b> ability makes a mental resource once each round, so no card has to leave your hand.", ".hand", Step: true, (Ctx c) => c.PlayerPhase, (Ctx c) => c.InPlay("Aunt May"), (Ctx c) => c.Turn > 1 || (!c.InHand("Aunt May") && !c.InPlay("Aunt May"))),
		new Lesson("flip", "Become Spider-Man", (Ctx c) => "Once per turn you may change form. Click <b>Hero</b> under your identity card.<br><br>Spider-Man's hand size is 5 and Peter's is 6, so as a hero you draw one card fewer at the end of the turn.", ".powers", Step: true, (Ctx c) => c.PlayerPhase, (Ctx c) => c.Hero, (Ctx c) => c.Turn > 1),
		new Lesson("attack", "Basic attack", (Ctx c) => $"Spider-Man's ATK is {c.Me?.Attack ?? 2}. Click <b>Attack</b>, then Rhino.<br><br>" + "Attack, thwart and recover are <b>basic powers</b>. Using one exhausts your hero: the card turns sideways and stays that way until next turn.", ".powers", Step: true, (Ctx c) => c.PlayerPhase, (Ctx c) => !c.Ready || c.V.Health < c.V.MaxHealth, (Ctx c) => c.Turn > 1 || !c.Hero),
		new Lesson("event", "Events work while exhausted", (Ctx c) => "Spider-Man is exhausted, but playing an event doesn't need him ready.<br><br><b>Swinging Web Kick</b> deals 8 damage and costs 3. <b>Genius</b> is worth 2 resources on its own, so pay with Genius and one more card. If you can, keep Haymaker and For Justice! for next turn.", ".hand", Step: true, (Ctx c) => c.PlayerPhase, (Ctx c) => !c.InHand("Swinging Web Kick"), (Ctx c) => c.Turn > 1 || !c.Hero),
		new Lesson("end-turn", "End your turn", (Ctx c) => "When your turn ends you may discard any cards you don't want. Then you <b>draw up to your hand size</b> and your exhausted cards ready.<br><br>The fewer cards you keep, the more fresh ones you draw.", ".rail__foot || .board__bar", Step: true, (Ctx c) => c.PlayerPhase || c.S.CurrentPhase.Contains("Discard"), (Ctx c) => c.VillainPhase || c.Turn > 1, null, null, "Press End turn when you are done."),
		new Lesson("villain-phase", "The villain phase", (Ctx c) => "Now Rhino takes his turn, in four steps:<ol class=\"coach__steps\"><li><b>Threat</b> goes on the main scheme.</li><li><b>Rhino activates</b>: he attacks a hero, or schemes against an alter-ego. Minions engaged with you activate too.</li><li>You are <b>dealt an encounter card</b>.</li><li>It is <b>revealed</b> and resolved.</li></ol>Press <b>Continue</b> to go through each step.", ".reveal", Step: false, (Ctx c) => c.VillainPhase, null, null, "Got it"),
		new Lesson("minion", "A minion", (Ctx c) => MinionBody(c), ".row2", Step: false, (Ctx c) => c.S.Minions.Count > 0),
		new Lesson("ally", "Call in an ally", (Ctx c) => "Allies fight beside you. <b>Mockingbird</b> costs 3, and <b>Energy</b> is worth 2. When she enters play she stuns an enemy.<br><br>You may have up to 3 allies in play.", ".hand", Step: false, (Ctx c) => c.PlayerPhase && c.Turn >= 2 && c.InHand("Mockingbird"), (Ctx c) => c.InPlay("Mockingbird"), (Ctx c) => !c.InHand("Mockingbird") && !c.InPlay("Mockingbird")),
		new Lesson("stun", "Stunned", (Ctx c) => "A <b>stunned</b> enemy's next activation doesn't happen: the stun card is discarded instead. Stunned is a <b>status card</b>. Status cards change the next relevant action, then go away.", null, Step: false, (Ctx c) => c.AnyEnemyStunned),
		new Lesson("ally-use", "Use your ally", (Ctx c) => "Click an ally to attack or thwart with it. Each use exhausts it and deals it <b>consequential damage</b>, the small number beside the stat. Allies wear out, so use them while you have them.", ".zones", Step: false, (Ctx c) => c.PlayerPhase && (c.Me?.Allies.Any((CardDto a) => a.Ready) ?? false), (Ctx c) =>
		{
			PlayerStateDto? me = c.Me;
			return me == null || !me.Allies.Any((CardDto a) => a.Ready) || !c.PlayerPhase;
		}, null, null, "Click your ally."),
		new Lesson("tough", "Tough", (Ctx c) => "Rhino has a <b>tough</b> status card. The next time he would take damage, none is dealt and the tough card is discarded instead.<br><br>Break it with your smallest hit, then use the big ones.", ".stage", Step: false, (Ctx c) => c.V.Tough),
		new Lesson("recover", "Time to recover", (Ctx c) => $"You are down to <b>{c.Me?.Health} hit points</b>. Click <b>Alter-ego</b> to change back to Peter Parker: " + "in the villain phase Rhino schemes against Peter instead of attacking him.<br><br>Peter can <b>Recover</b> (this turn too, if you haven't used a basic power yet), and Aunt May heals 4 more. The price is threat on the scheme, so don't stay away too long.", ".powers", Step: false, (Ctx c) =>
		{
			if (c.PlayerPhase && c.Hero)
			{
				PlayerStateDto me = c.Me;
				if (me != null && me.Health <= 5)
				{
					return me.CanChangeForm;
				}
				return false;
			}
			return false;
		}, (Ctx c) => !c.Hero),
		new Lesson("heal", "Heal up", (Ctx c) => $"As Peter Parker you can <b>Recover</b>: exhaust him to heal {c.Me?.Recovery} hit points. " + (c.InPlay("Aunt May") ? "Click <b>Aunt May</b> to heal 4 more. " : "") + "Change back to Spider-Man when you are ready to fight.", ".identity", Step: false, (Ctx c) =>
		{
			if (c.PlayerPhase && !c.Hero && c.Turn >= 2)
			{
				PlayerStateDto me = c.Me;
				if (me != null)
				{
					return me.Health < me.MaxHealth;
				}
			}
			return false;
		}, (Ctx c) =>
		{
			if (c.PlayerPhase)
			{
				PlayerStateDto me = c.Me;
				if (me == null || me.Health < me.MaxHealth)
				{
					return c.Hero;
				}
			}
			return true;
		}),
		new Lesson("thwart", "Thwart", (Ctx c) => $"Threat is building: <b>{c.Threat + c.SideThreat}</b> on the schemes. Thwarting removes threat equal to your THW. " + "Click <b>Thwart</b>, then a scheme. <b>For Justice!</b> removes more.<br><br>Damaging Rhino never lowers threat.", ".track", Step: false, (Ctx c) => c.PlayerPhase && c.Turn >= 2 && c.Hero && c.Ready && (c.Threat >= 3 || c.SideThreat > 0), (Ctx c) => !c.Ready || !c.PlayerPhase, null, null, "Thwart, or carry on if something else matters more."),
		new Lesson("stage-two", "Stage II", (Ctx c) => $"Rhino's first stage is defeated. Stage II arrives with <b>{c.V.MaxHealth} hit points</b> and a harder attack.<br><br>" + "Some stages do something when they are revealed. This one put a side scheme into play: <b>Breakin' &amp; Takin'</b>. " + $"Its hazard icon deals you an extra encounter card each round, so threat comes faster from here. The Break-In! is at <b>{c.Threat} of {c.Limit}</b>.", ".stage", Step: false, (Ctx c) => c.V.Stage >= 2),
		new Lesson("side-scheme", "Side schemes", (Ctx c) => "A side scheme carries its own threat, and its icons change the rules. A <b>hazard</b> icon deals you an extra encounter card each round. A <b>crisis</b> icon stops you removing threat from the main scheme.<br><br>Thwart a side scheme down to 0 and it is gone for good.", ".col3", Step: false, (Ctx c) => c.S.SideSchemes.Count > 0),
		new Lesson("free-play", "Your turn to lead", (Ctx c) => "You have seen every part of a round. From here the coach steps back.<br><br>At the start of each turn, ask: <b>what is my biggest problem?</b> Threat close to the limit: thwart. Low health: recover. Otherwise: damage Rhino.<br><br>The <b>Hint</b> button asks the same question for you.", null, Step: false, (Ctx c) => c.PlayerPhase && c.Turn >= 4, null, null, "Let me play")
	};

	private Ctx? _ctx;

	private readonly HashSet<string> _done = new HashSet<string>();

	private bool _minimized;

	private string? _hint;

	private int? _hintClosedTurn;

	private bool _loaded;

	private string? _spot;

	[Parameter]
	[EditorRequired]
	public GameStateSnapshot GameState { get; set; }

	[Parameter]
	public string? MyPlayerId { get; set; }

	[Parameter]
	public string GameId { get; set; } = "";

	[Parameter]
	public EventCallback OnRestart { get; set; }

	private Lesson? Current { get; set; }

	private string Progress
	{
		get
		{
			int value = Lessons.Count((Lesson l) => l.Id != "gameover");
			int value2 = Lessons.Count((Lesson l) => l.Id != "gameover" && _done.Contains(l.Id));
			return $"{value2} of {value}";
		}
	}

	private string StorageKey => "mc.tutorial." + GameId;

	[Inject]
	private NavigationManager Nav { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		Lesson lesson = Current;
		if ((object)lesson != null)
		{
			__builder.OpenElement(0, "aside");
			__builder.AddAttribute(1, "class", "coach " + (_minimized ? "is-min" : "") + " " + ((lesson.Id == "gameover") ? "is-final" : ""));
			__builder.AddAttribute(2, "role", "status");
			__builder.AddAttribute(3, "aria-live", "polite");
			__builder.AddAttribute(4, "aria-label", "Tutorial coach");
			if (_minimized)
			{
				__builder.OpenElement(5, "button");
				__builder.AddAttribute(6, "type", "button");
				__builder.AddAttribute(7, "class", "coach__pill");
				__builder.AddAttribute(8, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetMinimized(value: false)));
				__builder.OpenComponent<Glyph>(9);
				__builder.AddComponentParameter(10, "Name", "ability");
				__builder.AddComponentParameter(11, "Size", RuntimeHelpers.TypeCheck(14));
				__builder.CloseComponent();
				__builder.AddMarkupContent(12, " Coach\n            ");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(13, "div");
				__builder.AddAttribute(14, "class", "coach__head");
				__builder.OpenElement(15, "span");
				__builder.AddAttribute(16, "class", "coach__kicker t-label");
				__builder.AddMarkupContent(17, "Learn to play · ");
				__builder.AddContent(18, Progress);
				__builder.CloseElement();
				__builder.AddMarkupContent(19, "\n                ");
				__builder.OpenElement(20, "button");
				__builder.AddAttribute(21, "type", "button");
				__builder.AddAttribute(22, "class", "coach__x");
				__builder.AddAttribute(23, "title", "Hide the coach");
				__builder.AddAttribute(24, "aria-label", "Hide the coach");
				__builder.AddAttribute(25, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetMinimized(value: true)));
				__builder.AddMarkupContent(26, "–");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(27, "\n            ");
				__builder.OpenElement(28, "h3");
				__builder.AddAttribute(29, "class", "coach__title");
				RenderTreeBuilder renderTreeBuilder = __builder;
				string? textContent;
				if (lesson.Id == "gameover")
				{
					textContent = (GameStateSnapshot.IsVictoryResult(GameState.Result) ? "Victory" : "Defeat");
				}
				else
				{
					textContent = lesson.Title;
				}
				renderTreeBuilder.AddContent(30, textContent);
				__builder.CloseElement();
				__builder.AddMarkupContent(31, "\n            ");
				__builder.OpenElement(32, "div");
				__builder.AddAttribute(33, "class", "coach__body");
				__builder.AddContent(34, (MarkupString)lesson.Body(_ctx));
				__builder.CloseElement();
				__builder.AddMarkupContent(35, "\n            ");
				__builder.OpenElement(36, "div");
				__builder.AddAttribute(37, "class", "coach__foot");
				if (lesson.Id == "gameover")
				{
					__builder.OpenComponent<Button>(38);
					__builder.AddComponentParameter(39, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Restart)));
					__builder.AddAttribute(40, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(41, "Play the tutorial again");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(42, "\n                    ");
					__builder.OpenComponent<Button>(43);
					__builder.AddComponentParameter(44, "Weight", "primary");
					__builder.AddComponentParameter(45, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						Nav.NavigateTo("/play");
					})));
					__builder.AddAttribute(46, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(47, "Pick your own game");
					}));
					__builder.CloseComponent();
				}
				else if (lesson.Done == null)
				{
					__builder.OpenComponent<Button>(48);
					__builder.AddComponentParameter(49, "Weight", "primary");
					__builder.AddComponentParameter(50, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Complete(lesson))));
					__builder.AddAttribute(51, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(52, lesson.Button ?? "Next");
					}));
					__builder.CloseComponent();
				}
				else
				{
					__builder.OpenElement(53, "span");
					__builder.AddAttribute(54, "class", "coach__waiting t-small");
					__builder.AddContent(55, lesson.Waiting ?? "Your move.");
					__builder.CloseElement();
					__builder.AddMarkupContent(56, "\n                    ");
					__builder.OpenElement(57, "button");
					__builder.AddAttribute(58, "type", "button");
					__builder.AddAttribute(59, "class", "coach__skip t-small");
					__builder.AddAttribute(60, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Complete(lesson)));
					__builder.AddContent(61, "Skip");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			return;
		}
		Ctx c = _ctx;
		if (c == null || !c.PlayerPhase || c.S.GameOver)
		{
			return;
		}
		__builder.OpenElement(62, "aside");
		__builder.AddAttribute(63, "class", "coach is-min");
		__builder.AddAttribute(64, "aria-label", "Tutorial hint");
		if (_hint == null)
		{
			__builder.OpenElement(65, "button");
			__builder.AddAttribute(66, "type", "button");
			__builder.AddAttribute(67, "class", "coach__pill");
			__builder.AddAttribute(68, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				_hint = Hint(c);
			}));
			__builder.OpenComponent<Glyph>(69);
			__builder.AddComponentParameter(70, "Name", "ability");
			__builder.AddComponentParameter(71, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.CloseComponent();
			__builder.AddMarkupContent(72, " Hint\n            ");
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(73, "div");
			__builder.AddAttribute(74, "class", "coach__hint");
			__builder.OpenElement(75, "span");
			__builder.AddAttribute(76, "class", "t-small");
			__builder.AddContent(77, _hint);
			__builder.CloseElement();
			__builder.AddMarkupContent(78, "\n                ");
			__builder.OpenElement(79, "button");
			__builder.AddAttribute(80, "type", "button");
			__builder.AddAttribute(81, "class", "coach__x");
			__builder.AddAttribute(82, "aria-label", "Close the hint");
			__builder.AddAttribute(83, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseHint));
			__builder.AddMarkupContent(84, "×");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}

	private static string MinionBody(Ctx c)
	{
		MinionStateDto minionStateDto = c.S.Minions[0];
		bool flag = minionStateDto.ActiveKeywords.Concat(minionStateDto.Keywords).Any((string k) => k.StartsWith("Guard", StringComparison.OrdinalIgnoreCase));
		return $"<b>{minionStateDto.Name}</b> is a minion, and it is <b>engaged</b> with you. Every villain phase it activates against you, just like Rhino: it has {minionStateDto.Health} hit points, {minionStateDto.Attack} ATK and {minionStateDto.Scheme} SCH." + (flag ? "<br><br>It has <b>Guard</b>: while it is in play you can't attack Rhino. Defeat it first." : "");
	}

	private static string Victory(Ctx c)
	{
		return "<b>You beat Rhino.</b> That was a whole game of Marvel Champions.<br><br>You used both sides of your identity, paid for cards with other cards, attacked, thwarted, called in help and read the villain's turn. Every scenario is built from those same pieces. The next step is a villain of your choice.";
	}

	private static string Defeat(Ctx c)
	{
		PlayerStateDto me = c.Me;
		return "<b>Rhino got away this time.</b> That happens, and it is how this game is learned.<br><br>" + ((me != null && me.Health <= 0) ? "You were defeated. Next time, change to Peter Parker and recover before your hit points run low." : "His scheme reached its limit. Next time, thwart before the threat gets close: damage to Rhino never slows his plan.") + "<br><br>Play it again, or pick your own game.";
	}

	private static bool SchemeDanger(Ctx c)
	{
		if (c.Limit > 0)
		{
			return c.Threat + 3 >= c.Limit;
		}
		return false;
	}

	private static string Hint(Ctx c)
	{
		if (SchemeDanger(c))
		{
			SchemeStateDto schemeStateDto = c.S.SideSchemes.FirstOrDefault((SchemeStateDto s) => s.Crisis && s.Threat > 0);
			if (schemeStateDto == null)
			{
				return $"The main scheme is at {c.Threat} of {c.Limit}. Thwart before anything else.";
			}
			return $"The main scheme is at {c.Threat} of {c.Limit}, and {schemeStateDto.Name}'s crisis icon stops you thwarting it. Clear {schemeStateDto.Name} first.";
		}
		PlayerStateDto me = c.Me;
		if (me != null && me.Health <= 4)
		{
			if (!c.Hero)
			{
				return "Recover, and use Aunt May if she is ready.";
			}
			return "Your health is low. Change to Peter Parker and recover next turn.";
		}
		if (c.S.Minions.Count > 0)
		{
			return c.S.Minions[0].Name + " will attack you every villain phase. Defeating it stops that.";
		}
		SchemeStateDto schemeStateDto2 = c.S.SideSchemes.FirstOrDefault((SchemeStateDto s) => s.Crisis && s.Threat > 0);
		if (schemeStateDto2 != null)
		{
			return schemeStateDto2.Name + " has a crisis icon: you can't thwart the main scheme until it is cleared.";
		}
		SchemeStateDto schemeStateDto3 = c.S.SideSchemes.FirstOrDefault((SchemeStateDto s) => s.Threat > 0);
		if (schemeStateDto3 != null)
		{
			return $"{schemeStateDto3.Name} has {schemeStateDto3.Threat} threat and makes Rhino's turns worse. Thwart it to get rid of it for good.";
		}
		if (c.V.Tough)
		{
			return "Rhino is tough. Break the tough card with a small hit first.";
		}
		if (!c.Hero)
		{
			return "Nothing urgent. Change to Spider-Man and attack Rhino.";
		}
		return "Nothing urgent. Attack Rhino, and play cards that hit hard.";
	}

	protected override async Task OnParametersSetAsync()
	{
		if (!_loaded)
		{
			_loaded = true;
			await Load();
		}
		PlayerStateDto me = ((MyPlayerId != null && GameState.Players.TryGetValue(MyPlayerId, out PlayerStateDto value)) ? value : GameState.Players.Values.FirstOrDefault());
		_ctx = new Ctx
		{
			S = GameState,
			Me = me
		};
		if (_ctx.Mulligan && _done.Contains("end-turn"))
		{
			_done.Clear();
		}
		int count = _done.Count;
		Current = Pick(_ctx);
		if (_done.Count != count)
		{
			await Save();
		}
		_hint = (((object)Current == null && _ctx.PlayerPhase && SchemeDanger(_ctx) && _hintClosedTurn != _ctx.Turn) ? Hint(_ctx) : null);
	}

	private void CloseHint()
	{
		_hint = null;
		_hintClosedTurn = _ctx?.Turn;
	}

	private Lesson? Pick(Ctx c)
	{
		bool flag = false;
		foreach (Lesson lesson in Lessons)
		{
			if (_done.Contains(lesson.Id) || (lesson.Id != "gameover" && c.S.GameOver))
			{
				continue;
			}
			Func<Ctx, bool>? skip = lesson.Skip;
			if (skip != null && skip(c))
			{
				_done.Add(lesson.Id);
				continue;
			}
			Func<Ctx, bool>? done = lesson.Done;
			if (done != null && done(c) && (IsLastingGoal(lesson) || (object)lesson == Current))
			{
				_done.Add(lesson.Id);
			}
			else
			{
				if (lesson.Step & flag)
				{
					continue;
				}
				Func<Ctx, bool>? when = lesson.When;
				if (when == null || when(c))
				{
					if (lesson.Step)
					{
						flag = true;
					}
					return lesson;
				}
				if (lesson.Step)
				{
					flag = true;
				}
			}
		}
		return null;
	}

	private static bool IsLastingGoal(Lesson l)
	{
		bool flag;
		switch (l.Id)
		{
		case "defend":
		case "thwart":
		case "ally-use":
		case "mulligan":
		case "interrupt":
		case "heal":
		case "recover":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		return !flag;
	}

	private async Task Complete(Lesson l)
	{
		_done.Add(l.Id);
		Current = ((_ctx == null) ? null : Pick(_ctx));
		await Save();
	}

	private async Task SetMinimized(bool value)
	{
		_minimized = value;
		await Save();
	}

	private async Task Restart()
	{
		_done.Clear();
		await Save();
		await OnRestart.InvokeAsync();
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		Lesson current = Current;
		string text = (((object)current != null && !_minimized) ? current.Spot : null);
		if (text == _spot)
		{
			return;
		}
		_spot = text;
		try
		{
			await JS.InvokeVoidAsync("mcCoach.spot", text);
		}
		catch
		{
		}
	}

	private async Task Load()
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { StorageKey });
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			Saved saved = JsonSerializer.Deserialize<Saved>(text);
			if (saved == null)
			{
				return;
			}
			foreach (string item in saved.Done ?? new List<string>())
			{
				_done.Add(item);
			}
			_minimized = saved.Minimized;
		}
		catch
		{
		}
	}

	private async Task Save()
	{
		try
		{
			string text = JsonSerializer.Serialize(new Saved
			{
				Done = _done.ToList(),
				Minimized = _minimized
			});
			await JS.InvokeVoidAsync("localStorage.setItem", StorageKey, text);
		}
		catch
		{
		}
	}

	public async ValueTask DisposeAsync()
	{
		try
		{
			await JS.InvokeVoidAsync("mcCoach.clear");
		}
		catch
		{
		}
	}
}
