using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/login")]
public class Login : ComponentBase
{
	private enum AuthMode
	{
		Login,
		Register
	}

	public class AuthResponse
	{
		public bool Success { get; set; }

		public string Message { get; set; } = "";

		public UserInfo? User { get; set; }
	}

	public class UserInfo
	{
		public string Email { get; set; } = "";

		public string DisplayName { get; set; } = "";

		public bool IsAdmin { get; set; }
	}

	private AuthMode mode;

	private string username = "";

	private string email = "";

	private string password = "";

	private bool rememberMe;

	private bool isLoading;

	private string errorMessage = "";

	private bool discordAvailable;

	[SupplyParameterFromQuery(Name = "mode")]
	public string? ModeParam { get; set; }

	[SupplyParameterFromQuery]
	public string? ReturnUrl { get; set; }

	[SupplyParameterFromQuery(Name = "error")]
	public string? Error { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "Login - Marvel Champions");
		}));
		__builder.CloseComponent();
		if (Ui.IsV2)
		{
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "page");
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "page__inner login2");
			__builder.OpenElement(7, "section");
			__builder.AddAttribute(8, "class", "login2__form");
			__builder.OpenElement(9, "div");
			__builder.AddAttribute(10, "class", "page__eyebrow");
			__builder.AddContent(11, (mode == AuthMode.Register) ? "New account" : "Account");
			__builder.CloseElement();
			__builder.AddMarkupContent(12, "\n      ");
			__builder.OpenElement(13, "h1");
			__builder.AddAttribute(14, "class", "page__title");
			__builder.AddContent(15, (mode == AuthMode.Register) ? "Create an account" : "Sign in");
			__builder.CloseElement();
			__builder.AddMarkupContent(16, "\n      ");
			__builder.OpenElement(17, "p");
			__builder.AddAttribute(18, "class", "page__sub");
			__builder.AddContent(19, (mode == AuthMode.Register) ? "Pick a name, an email and a password. Your games start being recorded from the next one you play." : "Your records, replays and trophies are attached to your account.");
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(errorMessage))
			{
				__builder.OpenElement(20, "div");
				__builder.AddAttribute(21, "class", "banner banner--warn");
				__builder.AddAttribute(22, "style", "margin:var(--s-5) 0 0");
				__builder.AddAttribute(23, "role", "alert");
				__builder.OpenComponent<Glyph>(24);
				__builder.AddComponentParameter(25, "Name", "warning");
				__builder.AddComponentParameter(26, "Size", RuntimeHelpers.TypeCheck(16));
				__builder.CloseComponent();
				__builder.AddMarkupContent(27, "\n          ");
				__builder.OpenElement(28, "span");
				__builder.AddContent(29, errorMessage);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (discordAvailable && mode == AuthMode.Login)
			{
				__builder.AddMarkupContent(30, "<a class=\"btn btn--lg btn--block login2__discord\" href=\"/api/auth/discord/login?returnUrl=/test\"><svg viewBox=\"0 0 24 24\" width=\"18\" height=\"18\" fill=\"currentColor\" aria-hidden=\"true\"><path d=\"M19.27 5.33A19.7 19.7 0 0 0 14.4 4l-.24.36A18.3 18.3 0 0 1 18 5.83a17.65 17.65 0 0 0-12 0A18.3 18.3 0 0 1 9.84 4.36L9.6 4a19.7 19.7 0 0 0-4.87 1.33A20.5 20.5 0 0 0 1 16.07c1.96 1.43 3.86 2.3 5.74 2.86l.5-.7a13.06 13.06 0 0 1-2.05-.97l.5-.39c3.86 1.78 8.05 1.78 11.86 0l.5.39c-.65.38-1.34.71-2.05.97l.5.7c1.88-.55 3.78-1.43 5.74-2.86a20.5 20.5 0 0 0-3.27-10.74zM8.52 14.13c-1.18 0-2.15-1.07-2.15-2.39 0-1.31.95-2.4 2.15-2.4s2.17 1.09 2.15 2.4c0 1.32-.95 2.39-2.15 2.39zm6.96 0c-1.18 0-2.15-1.07-2.15-2.39 0-1.31.95-2.4 2.15-2.4 1.2 0 2.17 1.09 2.15 2.4 0 1.32-.95 2.39-2.15 2.39z\"></path></svg>\n          Continue with Discord\n        </a>\n        ");
				__builder.AddMarkupContent(31, "<div class=\"login2__or\"><span>or use an email address</span></div>");
			}
			__builder.OpenElement(32, "form");
			__builder.AddAttribute(33, "class", "stack stack--4 login2__fields");
			__builder.AddAttribute(34, "onsubmit", EventCallback.Factory.Create<EventArgs>(this, (mode == AuthMode.Register) ? new Func<Task>(HandleRegister) : new Func<Task>(HandleLogin)));
			if (mode == AuthMode.Register)
			{
				__builder.OpenElement(35, "div");
				__builder.AddAttribute(36, "class", "field");
				__builder.AddMarkupContent(37, "<label class=\"t-label\" for=\"v2-username\">Username</label>\n            ");
				__builder.OpenElement(38, "input");
				__builder.AddAttribute(39, "class", "field__input");
				__builder.AddAttribute(40, "type", "text");
				__builder.AddAttribute(41, "id", "v2-username");
				__builder.AddAttribute(42, "autocomplete", "nickname");
				__builder.AddAttribute(43, "placeholder", "What should we call you?");
				__builder.AddAttribute(44, "maxlength", "30");
				__builder.AddAttribute(45, "required");
				__builder.AddAttribute(46, "value", BindConverter.FormatValue(username));
				__builder.AddAttribute(47, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					username = __value;
				}, username));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(48, "div");
			__builder.AddAttribute(49, "class", "field");
			__builder.AddMarkupContent(50, "<label class=\"t-label\" for=\"v2-email\">Email</label>\n          ");
			__builder.OpenElement(51, "input");
			__builder.AddAttribute(52, "class", "field__input");
			__builder.AddAttribute(53, "type", "email");
			__builder.AddAttribute(54, "id", "v2-email");
			__builder.AddAttribute(55, "name", "email");
			__builder.AddAttribute(56, "autocomplete", "username");
			__builder.AddAttribute(57, "placeholder", "you@example.com");
			__builder.AddAttribute(58, "required");
			__builder.AddAttribute(59, "value", BindConverter.FormatValue(email));
			__builder.AddAttribute(60, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				email = __value;
			}, email));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(61, "\n\n        ");
			__builder.OpenElement(62, "div");
			__builder.AddAttribute(63, "class", "field");
			__builder.AddMarkupContent(64, "<label class=\"t-label\" for=\"v2-password\">Password</label>\n          ");
			__builder.OpenElement(65, "input");
			__builder.AddAttribute(66, "class", "field__input");
			__builder.AddAttribute(67, "type", "password");
			__builder.AddAttribute(68, "id", "v2-password");
			__builder.AddAttribute(69, "name", "password");
			__builder.AddAttribute(70, "autocomplete", (mode == AuthMode.Register) ? "new-password" : "current-password");
			__builder.AddAttribute(71, "placeholder", (mode == AuthMode.Register) ? "At least 6 characters" : "");
			__builder.AddAttribute(72, "minlength", (mode != AuthMode.Register) ? 1 : 6);
			__builder.AddAttribute(73, "required");
			__builder.AddAttribute(74, "value", BindConverter.FormatValue(password));
			__builder.AddAttribute(75, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				password = __value;
			}, password));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			if (mode == AuthMode.Login)
			{
				__builder.OpenElement(76, "label");
				__builder.AddAttribute(77, "class", "row row--2 t-small");
				__builder.AddAttribute(78, "style", "cursor:pointer");
				__builder.OpenElement(79, "input");
				__builder.AddAttribute(80, "type", "checkbox");
				__builder.AddAttribute(81, "checked", BindConverter.FormatValue(rememberMe));
				__builder.AddAttribute(82, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
				{
					rememberMe = __value;
				}, rememberMe));
				__builder.SetUpdatesAttributeName("checked");
				__builder.CloseElement();
				__builder.AddMarkupContent(83, "\n            Stay signed in on this device\n          ");
				__builder.CloseElement();
			}
			__builder.OpenComponent<Button>(84);
			__builder.AddComponentParameter(85, "Weight", "primary");
			__builder.AddComponentParameter(86, "Size", "lg");
			__builder.AddComponentParameter(87, "Type", "submit");
			__builder.AddComponentParameter(88, "Disabled", RuntimeHelpers.TypeCheck(isLoading));
			__builder.AddComponentParameter(89, "Block", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddAttribute(90, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				if (isLoading)
				{
					renderTreeBuilder.AddMarkupContent(91, "<span class=\"spinner\"></span>\n            ");
					renderTreeBuilder.OpenElement(92, "span");
					renderTreeBuilder.AddContent(93, (mode == AuthMode.Register) ? "Creating the account" : "Signing in");
					renderTreeBuilder.CloseElement();
				}
				else
				{
					renderTreeBuilder.OpenElement(94, "span");
					renderTreeBuilder.AddContent(95, (mode == AuthMode.Register) ? "Create account" : "Sign in");
					renderTreeBuilder.CloseElement();
				}
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.AddMarkupContent(96, "\n\n      ");
			__builder.OpenElement(97, "p");
			__builder.AddAttribute(98, "class", "t-small login2__switch");
			__builder.AddContent(99, (mode == AuthMode.Register) ? "Already have an account?" : "No account yet?");
			__builder.AddMarkupContent(100, "\n        ");
			__builder.OpenElement(101, "button");
			__builder.AddAttribute(102, "type", "button");
			__builder.AddAttribute(103, "class", "btn btn--quiet btn--sm");
			__builder.AddAttribute(104, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetMode((mode != AuthMode.Register) ? AuthMode.Register : AuthMode.Login);
			}));
			__builder.AddContent(105, (mode == AuthMode.Register) ? "Sign in" : "Create one");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(106, "\n\n    ");
			__builder.OpenElement(107, "aside");
			__builder.AddAttribute(108, "class", "login2__aside");
			__builder.AddMarkupContent(109, "<div class=\"t-label\" style=\"margin-bottom:var(--s-4)\">What an account holds</div>\n      ");
			__builder.OpenElement(110, "ul");
			__builder.AddAttribute(111, "class", "login2__list");
			__builder.OpenElement(112, "li");
			__builder.OpenComponent<Glyph>(113);
			__builder.AddComponentParameter(114, "Name", "log");
			__builder.AddComponentParameter(115, "Size", RuntimeHelpers.TypeCheck(16));
			__builder.CloseComponent();
			__builder.AddMarkupContent(116, "<span><b>Game history.</b> Every completed game, with the deck, the villain and how it ended.</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(117, "\n        ");
			__builder.OpenElement(118, "li");
			__builder.OpenComponent<Glyph>(119);
			__builder.AddComponentParameter(120, "Name", "eye");
			__builder.AddComponentParameter(121, "Size", RuntimeHelpers.TypeCheck(16));
			__builder.CloseComponent();
			__builder.AddMarkupContent(122, "<span><b>Replays.</b> Any game can be replayed turn by turn, and shared with a link.</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(123, "\n        ");
			__builder.OpenElement(124, "li");
			__builder.OpenComponent<Glyph>(125);
			__builder.AddComponentParameter(126, "Name", "victory");
			__builder.AddComponentParameter(127, "Size", RuntimeHelpers.TypeCheck(16));
			__builder.CloseComponent();
			__builder.AddMarkupContent(128, "<span><b>Trophies.</b> 747 curated challenges across 11 cycles, tracked as you beat them.</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(129, "\n        ");
			__builder.OpenElement(130, "li");
			__builder.OpenComponent<Glyph>(131);
			__builder.AddComponentParameter(132, "Name", "acceleration");
			__builder.AddComponentParameter(133, "Size", RuntimeHelpers.TypeCheck(16));
			__builder.CloseComponent();
			__builder.AddMarkupContent(134, "<span><b>Leagues and Endeavor.</b> Seasonal ladders and the campaign, both account-bound.</span>");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(135, "\n      ");
			__builder.AddMarkupContent(136, "<p class=\"t-small login2__free\">\n        Free, and staying free. No paid tiers, nothing gated behind an account except the\n        things that need somewhere to be stored.\n      </p>");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(137, "div");
			__builder.AddAttribute(138, "class", "login-container");
			__builder.OpenElement(139, "div");
			__builder.AddAttribute(140, "class", "login-card");
			__builder.OpenElement(141, "h1");
			__builder.AddContent(142, (mode == AuthMode.Register) ? "Create account" : "Sign in");
			__builder.CloseElement();
			__builder.AddMarkupContent(143, "\n        ");
			__builder.OpenElement(144, "p");
			__builder.AddAttribute(145, "class", "subtitle");
			if (mode == AuthMode.Register)
			{
				__builder.AddMarkupContent(146, "<span>Pick a username, email, and password to start saving your records.</span>");
			}
			else
			{
				__builder.AddMarkupContent(147, "<span>Sign in to save your records and claim a profile handle.</span>");
			}
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(errorMessage))
			{
				__builder.OpenElement(148, "div");
				__builder.AddAttribute(149, "class", "error-message");
				__builder.AddContent(150, errorMessage);
				__builder.CloseElement();
			}
			if (discordAvailable && mode == AuthMode.Login)
			{
				__builder.AddMarkupContent(151, "<a class=\"discord-btn\" href=\"/api/auth/discord/login?returnUrl=/test\"><svg viewBox=\"0 0 24 24\" width=\"20\" height=\"20\" fill=\"currentColor\" aria-hidden=\"true\"><path d=\"M19.27 5.33A19.7 19.7 0 0 0 14.4 4l-.24.36A18.3 18.3 0 0 1 18 5.83a17.65 17.65 0 0 0-12 0A18.3 18.3 0 0 1 9.84 4.36L9.6 4a19.7 19.7 0 0 0-4.87 1.33A20.5 20.5 0 0 0 1 16.07c1.96 1.43 3.86 2.3 5.74 2.86l.5-.7a13.06 13.06 0 0 1-2.05-.97l.5-.39c3.86 1.78 8.05 1.78 11.86 0l.5.39c-.65.38-1.34.71-2.05.97l.5.7c1.88-.55 3.78-1.43 5.74-2.86a20.5 20.5 0 0 0-3.27-10.74zM8.52 14.13c-1.18 0-2.15-1.07-2.15-2.39 0-1.31.95-2.4 2.15-2.4s2.17 1.09 2.15 2.4c0 1.32-.95 2.39-2.15 2.39zm6.96 0c-1.18 0-2.15-1.07-2.15-2.39 0-1.31.95-2.4 2.15-2.4 1.2 0 2.17 1.09 2.15 2.4 0 1.32-.95 2.39-2.15 2.39z\"></path></svg>\n                <span>Continue with Discord</span></a>");
				__builder.AddMarkupContent(152, "<div class=\"divider\"><span>or sign in with email</span></div>");
			}
			if (mode == AuthMode.Register)
			{
				__builder.OpenElement(153, "form");
				__builder.AddAttribute(154, "onsubmit", EventCallback.Factory.Create<EventArgs>((object)this, (Func<Task>)HandleRegister));
				__builder.OpenElement(155, "div");
				__builder.AddAttribute(156, "class", "form-group");
				__builder.AddMarkupContent(157, "<label for=\"reg-username\">Username</label>\n                    ");
				__builder.OpenElement(158, "input");
				__builder.AddAttribute(159, "type", "text");
				__builder.AddAttribute(160, "id", "reg-username");
				__builder.AddAttribute(161, "autocomplete", "nickname");
				__builder.AddAttribute(162, "placeholder", "What should we call you?");
				__builder.AddAttribute(163, "maxlength", "30");
				__builder.AddAttribute(164, "required");
				__builder.AddAttribute(165, "value", BindConverter.FormatValue(username));
				__builder.AddAttribute(166, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					username = __value;
				}, username));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(167, "\n\n                ");
				__builder.OpenElement(168, "div");
				__builder.AddAttribute(169, "class", "form-group");
				__builder.AddMarkupContent(170, "<label for=\"reg-email\">Email</label>\n                    ");
				__builder.OpenElement(171, "input");
				__builder.AddAttribute(172, "type", "email");
				__builder.AddAttribute(173, "id", "reg-email");
				__builder.AddAttribute(174, "name", "email");
				__builder.AddAttribute(175, "autocomplete", "username");
				__builder.AddAttribute(176, "placeholder", "you@example.com");
				__builder.AddAttribute(177, "required");
				__builder.AddAttribute(178, "value", BindConverter.FormatValue(email));
				__builder.AddAttribute(179, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					email = __value;
				}, email));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(180, "\n\n                ");
				__builder.OpenElement(181, "div");
				__builder.AddAttribute(182, "class", "form-group");
				__builder.AddMarkupContent(183, "<label for=\"reg-password\">Password</label>\n                    ");
				__builder.OpenElement(184, "input");
				__builder.AddAttribute(185, "type", "password");
				__builder.AddAttribute(186, "id", "reg-password");
				__builder.AddAttribute(187, "name", "password");
				__builder.AddAttribute(188, "autocomplete", "new-password");
				__builder.AddAttribute(189, "placeholder", "At least 6 characters");
				__builder.AddAttribute(190, "minlength", "6");
				__builder.AddAttribute(191, "required");
				__builder.AddAttribute(192, "value", BindConverter.FormatValue(password));
				__builder.AddAttribute(193, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					password = __value;
				}, password));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(194, "\n\n                ");
				__builder.OpenElement(195, "button");
				__builder.AddAttribute(196, "type", "submit");
				__builder.AddAttribute(197, "class", "login-btn");
				__builder.AddAttribute(198, "disabled", isLoading);
				if (isLoading)
				{
					__builder.AddMarkupContent(199, "<span>Creating account...</span>");
				}
				else
				{
					__builder.AddMarkupContent(200, "<span>Create account</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(201, "p");
				__builder.AddAttribute(202, "class", "toggle-mode");
				__builder.AddMarkupContent(203, "\n                Already have an account?\n                ");
				__builder.OpenElement(204, "button");
				__builder.AddAttribute(205, "type", "button");
				__builder.AddAttribute(206, "class", "toggle-link");
				__builder.AddAttribute(207, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					SetMode(AuthMode.Login);
				}));
				__builder.AddContent(208, "Sign in");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(209, "form");
				__builder.AddAttribute(210, "onsubmit", EventCallback.Factory.Create<EventArgs>((object)this, (Func<Task>)HandleLogin));
				__builder.OpenElement(211, "div");
				__builder.AddAttribute(212, "class", "form-group");
				__builder.AddMarkupContent(213, "<label for=\"email\">Email</label>\n                    ");
				__builder.OpenElement(214, "input");
				__builder.AddAttribute(215, "type", "email");
				__builder.AddAttribute(216, "id", "email");
				__builder.AddAttribute(217, "name", "email");
				__builder.AddAttribute(218, "autocomplete", "username");
				__builder.AddAttribute(219, "placeholder", "you@example.com");
				__builder.AddAttribute(220, "required");
				__builder.AddAttribute(221, "value", BindConverter.FormatValue(email));
				__builder.AddAttribute(222, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					email = __value;
				}, email));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(223, "\n\n                ");
				__builder.OpenElement(224, "div");
				__builder.AddAttribute(225, "class", "form-group");
				__builder.AddMarkupContent(226, "<label for=\"password\">Password</label>\n                    ");
				__builder.OpenElement(227, "input");
				__builder.AddAttribute(228, "type", "password");
				__builder.AddAttribute(229, "id", "password");
				__builder.AddAttribute(230, "name", "password");
				__builder.AddAttribute(231, "autocomplete", "current-password");
				__builder.AddAttribute(232, "placeholder", "Enter password");
				__builder.AddAttribute(233, "required");
				__builder.AddAttribute(234, "value", BindConverter.FormatValue(password));
				__builder.AddAttribute(235, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					password = __value;
				}, password));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(236, "\n\n                ");
				__builder.OpenElement(237, "div");
				__builder.AddAttribute(238, "class", "form-group checkbox");
				__builder.OpenElement(239, "label");
				__builder.OpenElement(240, "input");
				__builder.AddAttribute(241, "type", "checkbox");
				__builder.AddAttribute(242, "checked", BindConverter.FormatValue(rememberMe));
				__builder.AddAttribute(243, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
				{
					rememberMe = __value;
				}, rememberMe));
				__builder.SetUpdatesAttributeName("checked");
				__builder.CloseElement();
				__builder.AddMarkupContent(244, "\n                        Remember me\n                    ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(245, "\n\n                ");
				__builder.OpenElement(246, "button");
				__builder.AddAttribute(247, "type", "submit");
				__builder.AddAttribute(248, "class", "login-btn");
				__builder.AddAttribute(249, "disabled", isLoading);
				if (isLoading)
				{
					__builder.AddMarkupContent(250, "<span>Signing in...</span>");
				}
				else
				{
					__builder.AddMarkupContent(251, "<span>Sign In</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(252, "p");
				__builder.AddAttribute(253, "class", "toggle-mode");
				__builder.AddMarkupContent(254, "\n                Don't have an account?\n                ");
				__builder.OpenElement(255, "button");
				__builder.AddAttribute(256, "type", "button");
				__builder.AddAttribute(257, "class", "toggle-link");
				__builder.AddAttribute(258, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					SetMode(AuthMode.Register);
				}));
				__builder.AddContent(259, "Create one");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.AddMarkupContent(260, "<div class=\"back-link\"><a href=\"/\">Back to Home</a></div>");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(261, "<style>\n    .login-container {\n        min-height: 100vh;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        background: linear-gradient(135deg, #1a1a2e 0%, #16213e 100%);\n        padding: 20px;\n    }\n\n    .login-card {\n        background: #1a1a2e;\n        border-radius: 16px;\n        padding: 40px;\n        width: 100%;\n        max-width: 400px;\n        box-shadow: 0 10px 40px rgba(0, 0, 0, 0.5);\n    }\n\n    .login-card h1 {\n        color: #e8e8e8;\n        text-align: center;\n        margin-bottom: 10px;\n        font-size: 2rem;\n    }\n\n    .subtitle {\n        color: #888;\n        text-align: center;\n        margin-bottom: 30px;\n        font-size: 0.95rem;\n    }\n\n    .discord-btn {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        gap: 0.6rem;\n        width: 100%;\n        padding: 0.85rem 1rem;\n        margin-bottom: 1.25rem;\n        background: #5865F2;\n        color: #fff;\n        border-radius: 10px;\n        font-weight: 700;\n        font-size: 0.95rem;\n        text-decoration: none;\n        transition: background 0.15s, transform 0.1s;\n    }\n    .discord-btn:hover { background: #4752c4; }\n    .discord-btn:active { transform: translateY(1px); }\n    .divider {\n        display: flex;\n        align-items: center;\n        gap: 0.75rem;\n        margin: 0.5rem 0 1.25rem;\n        color: #6b6b78;\n        font-size: 0.78rem;\n        text-transform: uppercase;\n        letter-spacing: 0.08em;\n    }\n    .divider::before, .divider::after {\n        content: \"\";\n        flex: 1;\n        border-bottom: 1px solid rgba(255,255,255,0.08);\n    }\n    .error-message {\n        background: rgba(239, 68, 68, 0.2);\n        border: 1px solid #ef4444;\n        color: #ef4444;\n        padding: 12px;\n        border-radius: 8px;\n        margin-bottom: 20px;\n        text-align: center;\n    }\n\n    .form-group {\n        margin-bottom: 20px;\n    }\n\n    .form-group label {\n        display: block;\n        color: #888;\n        margin-bottom: 8px;\n        font-size: 0.9rem;\n    }\n\n    .form-group input[type=\"text\"],\n    .form-group input[type=\"email\"],\n    .form-group input[type=\"password\"] {\n        width: 100%;\n        padding: 12px 16px;\n        background: #252540;\n        border: 1px solid #3a3a5a;\n        border-radius: 8px;\n        color: #e8e8e8;\n        font-size: 1rem;\n        transition: border-color 0.2s;\n    }\n\n    .form-group input:focus {\n        outline: none;\n        border-color: #3b82f6;\n    }\n\n    .form-group.checkbox {\n        display: flex;\n        align-items: center;\n    }\n\n    .form-group.checkbox label {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n        cursor: pointer;\n        margin-bottom: 0;\n    }\n\n    .form-group.checkbox input[type=\"checkbox\"] {\n        width: 18px;\n        height: 18px;\n        cursor: pointer;\n    }\n\n    .login-btn {\n        width: 100%;\n        padding: 14px;\n        background: #3b82f6;\n        border: none;\n        border-radius: 8px;\n        color: white;\n        font-size: 1rem;\n        font-weight: 600;\n        cursor: pointer;\n        transition: background 0.2s;\n    }\n\n    .login-btn:hover:not(:disabled) {\n        background: #2563eb;\n    }\n\n    .login-btn:disabled {\n        opacity: 0.6;\n        cursor: not-allowed;\n    }\n\n    .toggle-mode {\n        text-align: center;\n        margin-top: 16px;\n        margin-bottom: 0;\n        color: #888;\n        font-size: 0.9rem;\n    }\n\n    .toggle-link {\n        background: none;\n        border: none;\n        color: #60a5fa;\n        font: inherit;\n        cursor: pointer;\n        padding: 0;\n        margin-left: 4px;\n    }\n\n    .toggle-link:hover {\n        text-decoration: underline;\n        color: #93c5fd;\n    }\n\n    .back-link {\n        text-align: center;\n        margin-top: 20px;\n    }\n\n    .back-link a {\n        color: #60a5fa;\n        text-decoration: none;\n    }\n\n    .back-link a:hover {\n        text-decoration: underline;\n    }\n</style>");
	}

	private void SetMode(AuthMode newMode)
	{
		mode = newMode;
		errorMessage = "";
	}

	protected override async Task OnInitializedAsync()
	{
		if (string.Equals(ModeParam, "register", StringComparison.OrdinalIgnoreCase))
		{
			mode = AuthMode.Register;
		}
		if (Error == "discord_not_configured")
		{
			errorMessage = "Discord sign-in isn't configured on this server yet. Use email/password for now.";
		}
		else if (Error == "external")
		{
			errorMessage = "External sign-in failed or was cancelled.";
		}
		else if (Error == "external_missing")
		{
			errorMessage = "Sign-in didn't complete — please try again.";
		}
		else if (Error == "create_failed" || Error == "link_failed")
		{
			errorMessage = "Couldn't create or link your account. Try email/password instead.";
		}
		try
		{
			discordAvailable = (await Http.GetFromJsonAsync<List<string>>("api/auth/external-providers"))?.Contains("Discord") ?? false;
		}
		catch
		{
			discordAvailable = false;
		}
		try
		{
			AuthResponse authResponse = await Http.GetFromJsonAsync<AuthResponse>("api/auth/me");
			if (authResponse != null && authResponse.Success && (authResponse.User?.IsAdmin ?? false))
			{
				Navigation.NavigateTo(ReturnUrl ?? "/history");
			}
		}
		catch
		{
		}
	}

	private async Task HandleRegister()
	{
		errorMessage = "";
		isLoading = true;
		try
		{
			AuthResponse authResponse = await (await Http.PostAsJsonAsync("api/auth/register", new
			{
				Username = username,
				Email = email,
				Password = password
			})).Content.ReadFromJsonAsync<AuthResponse>();
			if (authResponse != null && authResponse.Success)
			{
				ToastService.ShowSuccess("Welcome, " + authResponse.User?.DisplayName + "!");
				Navigation.NavigateTo(ReturnUrl ?? "/history", forceLoad: true);
			}
			else
			{
				errorMessage = authResponse?.Message ?? "Could not create account";
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Unable to connect to server";
			Console.WriteLine("Register error: " + ex.Message);
		}
		finally
		{
			isLoading = false;
		}
	}

	private async Task HandleLogin()
	{
		errorMessage = "";
		isLoading = true;
		try
		{
			AuthResponse authResponse = await (await Http.PostAsJsonAsync("api/auth/login", new
			{
				Email = email.Trim(),
				Password = password,
				RememberMe = rememberMe
			})).Content.ReadFromJsonAsync<AuthResponse>();
			if (authResponse != null && authResponse.Success)
			{
				ToastService.ShowSuccess("Login successful!");
				Navigation.NavigateTo(ReturnUrl ?? "/history", forceLoad: true);
			}
			else
			{
				errorMessage = authResponse?.Message ?? "Login failed";
			}
		}
		catch (Exception ex)
		{
			errorMessage = "Unable to connect to server";
			Console.WriteLine("Login error: " + ex.Message);
		}
		finally
		{
			isLoading = false;
		}
	}
}
