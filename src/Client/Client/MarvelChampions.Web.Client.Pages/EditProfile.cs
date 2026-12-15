using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Authorize]
[Route("/profile/edit")]
public class EditProfile : ComponentBase
{
	private class FormModel
	{
		public string DisplayName { get; set; } = "";

		public string? Slug { get; set; }

		public string? Bio { get; set; }

		public bool IsPublic { get; set; }

		public bool ShowNameOnSharedDecks { get; set; } = true;
	}

	private class ErrorPayload
	{
		public string? Error { get; set; }
	}

	private class PasswordStatus
	{
		public bool HasPassword { get; set; }
	}

	private class PasswordChangeResult
	{
		public bool Success { get; set; }

		public string Message { get; set; } = "";
	}

	private bool loading = true;

	private bool unauthorized;

	private bool saving;

	private bool justSaved;

	private string? saveError;

	private FormModel form = new FormModel();

	private EmailReminderPreferencesDto reminders = new EmailReminderPreferencesDto();

	private bool savingReminders;

	private bool prefsSaved;

	private string? prefsError;

	private bool hasPassword = true;

	private string currentPassword = "";

	private string newPassword = "";

	private string confirmPassword = "";

	private bool savingPassword;

	private bool passwordSaved;

	private string? passwordError;

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
		{
			renderTreeBuilder2.AddMarkupContent(2, "Edit profile · Marvel Champions");
		}));
		__builder.CloseComponent();
		if (Ui.IsV2)
		{
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "page");
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "page__inner cyc");
			__builder.OpenElement(7, "a");
			__builder.AddAttribute(8, "class", "cyc__back t-label");
			__builder.AddAttribute(9, "href", "/");
			__builder.OpenComponent<Glyph>(10);
			__builder.AddComponentParameter(11, "Name", "chevron-right");
			__builder.AddComponentParameter(12, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.AddComponentParameter(13, "Class", "cyc__backicon");
			__builder.CloseComponent();
			__builder.AddContent(14, " Play");
			__builder.CloseElement();
			__builder.AddMarkupContent(15, "\n\n    ");
			__builder.AddMarkupContent(16, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Your account</div>\n        <h1 class=\"page__title\">Profile</h1></div></header>");
			if (loading)
			{
				__builder.AddMarkupContent(17, "<p class=\"t-prose t-ink-3\">Loading…</p>");
			}
			else if (unauthorized)
			{
				__builder.AddMarkupContent(18, "<p class=\"t-prose\">Your profile is kept against your account.</p>\n      ");
				__builder.OpenElement(19, "div");
				__builder.AddAttribute(20, "style", "margin-top:var(--s-4)");
				__builder.OpenComponent<Button>(21);
				__builder.AddComponentParameter(22, "Href", "/login");
				__builder.AddComponentParameter(23, "Weight", "primary");
				__builder.AddAttribute(24, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(25, "Sign in");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			else
			{
				if (!string.IsNullOrEmpty(saveError))
				{
					__builder.OpenElement(26, "p");
					__builder.AddAttribute(27, "class", "t-small t-danger");
					__builder.AddContent(28, saveError);
					__builder.CloseElement();
				}
				if (justSaved)
				{
					__builder.AddMarkupContent(29, "<p class=\"t-small t-ok\">Saved.</p>");
				}
				__builder.OpenElement(30, "section");
				__builder.AddAttribute(31, "class", "set__group");
				__builder.AddMarkupContent(32, "<h3 class=\"t-label\">Who you are</h3>\n        ");
				__builder.OpenElement(33, "label");
				__builder.AddAttribute(34, "class", "field");
				__builder.AddMarkupContent(35, "<span class=\"t-label\">Display name</span>\n          ");
				__builder.OpenElement(36, "input");
				__builder.AddAttribute(37, "class", "field__input");
				__builder.AddAttribute(38, "maxlength", "60");
				__builder.AddAttribute(39, "value", BindConverter.FormatValue(form.DisplayName));
				__builder.AddAttribute(40, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					form.DisplayName = __value;
				}, form.DisplayName));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(41, "\n        ");
				__builder.OpenElement(42, "label");
				__builder.AddAttribute(43, "class", "field");
				__builder.AddAttribute(44, "style", "margin-top:var(--s-3)");
				__builder.AddMarkupContent(45, "<span class=\"t-label\">Handle</span>\n          ");
				__builder.OpenElement(46, "input");
				__builder.AddAttribute(47, "class", "field__input");
				__builder.AddAttribute(48, "placeholder", "forsooth");
				__builder.AddAttribute(49, "maxlength", "30");
				__builder.AddAttribute(50, "value", BindConverter.FormatValue(form.Slug));
				__builder.AddAttribute(51, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					form.Slug = __value;
				}, form.Slug));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.AddMarkupContent(52, "\n          ");
				__builder.OpenElement(53, "span");
				__builder.AddAttribute(54, "class", "t-tiny t-ink-3");
				__builder.AddMarkupContent(55, "\n            Lowercase letters, numbers, dashes and underscores. Your profile lives at\n            /u/");
				__builder.AddContent(56, form.Slug ?? "your-handle");
				__builder.AddMarkupContent(57, ".\n          ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(58, "\n        ");
				__builder.OpenElement(59, "label");
				__builder.AddAttribute(60, "class", "field");
				__builder.AddAttribute(61, "style", "margin-top:var(--s-3)");
				__builder.AddMarkupContent(62, "<span class=\"t-label\">Bio</span>\n          ");
				__builder.OpenElement(63, "textarea");
				__builder.AddAttribute(64, "class", "field__input");
				__builder.AddAttribute(65, "rows", "3");
				__builder.AddAttribute(66, "maxlength", "280");
				__builder.AddAttribute(67, "placeholder", "Solo Spider-Man player. Try-hard.");
				__builder.AddAttribute(68, "value", BindConverter.FormatValue(form.Bio));
				__builder.AddAttribute(69, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					form.Bio = __value;
				}, form.Bio));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(70, "\n        ");
				__builder.OpenElement(71, "label");
				__builder.AddAttribute(72, "class", "set__row");
				__builder.OpenElement(73, "input");
				__builder.AddAttribute(74, "type", "checkbox");
				__builder.AddAttribute(75, "checked", BindConverter.FormatValue(form.IsPublic));
				__builder.AddAttribute(76, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
				{
					form.IsPublic = __value;
				}, form.IsPublic));
				__builder.SetUpdatesAttributeName("checked");
				__builder.CloseElement();
				__builder.AddMarkupContent(77, "\n          ");
				__builder.AddMarkupContent(78, "<span class=\"set__name\">Let anyone see this profile</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(79, "\n        ");
				__builder.OpenElement(80, "label");
				__builder.AddAttribute(81, "class", "set__row");
				__builder.OpenElement(82, "input");
				__builder.AddAttribute(83, "type", "checkbox");
				__builder.AddAttribute(84, "checked", BindConverter.FormatValue(form.ShowNameOnSharedDecks));
				__builder.AddAttribute(85, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
				{
					form.ShowNameOnSharedDecks = __value;
				}, form.ShowNameOnSharedDecks));
				__builder.SetUpdatesAttributeName("checked");
				__builder.CloseElement();
				__builder.AddMarkupContent(86, "\n          ");
				__builder.AddMarkupContent(87, "<span class=\"set__name\">Show my name on decks I share</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(88, "\n        ");
				__builder.AddMarkupContent(89, "<p class=\"t-tiny t-ink-3\">Off, a deck you share by link says \"Built by Anonymous\". Decks listed on the shared decks page always show your name.</p>\n        ");
				__builder.OpenElement(90, "div");
				__builder.AddAttribute(91, "class", "set__foot");
				__builder.OpenComponent<Button>(92);
				__builder.AddComponentParameter(93, "Weight", "primary");
				__builder.AddComponentParameter(94, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)SaveAsync)));
				__builder.AddComponentParameter(95, "Disabled", RuntimeHelpers.TypeCheck(saving));
				__builder.AddAttribute(96, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(97, saving ? "Saving…" : "Save changes");
				}));
				__builder.CloseComponent();
				if (!string.IsNullOrEmpty(form.Slug))
				{
					__builder.OpenComponent<Button>(98);
					__builder.AddComponentParameter(99, "Weight", "quiet");
					__builder.AddComponentParameter(100, "Href", RuntimeHelpers.TypeCheck("/u/" + form.Slug));
					__builder.AddAttribute(101, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(102, "View public profile");
					}));
					__builder.CloseComponent();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(103, "section");
				__builder.AddAttribute(104, "class", "set__group");
				__builder.AddMarkupContent(105, "<h3 class=\"t-label\">Nameplate</h3>\n        ");
				__builder.AddMarkupContent(106, "<p class=\"t-small t-ink-2\">\n          Choose the title you wear, see what you hold with every hero and villain, and what's next.\n        </p>\n        ");
				__builder.OpenElement(107, "div");
				__builder.AddAttribute(108, "class", "set__foot");
				__builder.OpenComponent<Button>(109);
				__builder.AddComponentParameter(110, "Href", "/nameplates");
				__builder.AddAttribute(111, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(112, "Your nameplates");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenComponent<CardLanguageSetting>(113);
				__builder.CloseComponent();
				__builder.AddMarkupContent(114, "\n      ");
				__builder.OpenComponent<CustomContentSetting>(115);
				__builder.CloseComponent();
				__builder.OpenElement(116, "section");
				__builder.AddAttribute(117, "class", "set__group");
				__builder.AddMarkupContent(118, "<h3 class=\"t-label\">Email reminders</h3>\n        ");
				__builder.AddMarkupContent(119, "<p class=\"t-small t-ink-2\">\n          Off unless you turn them on. Never more than one of a kind in five days,\n          and unsubscribing is one click.\n        </p>");
				if (!string.IsNullOrEmpty(prefsError))
				{
					__builder.OpenElement(120, "p");
					__builder.AddAttribute(121, "class", "t-small t-danger");
					__builder.AddContent(122, prefsError);
					__builder.CloseElement();
				}
				if (prefsSaved)
				{
					__builder.AddMarkupContent(123, "<p class=\"t-small t-ok\">Reminder preferences saved.</p>");
				}
				__builder.OpenElement(124, "label");
				__builder.AddAttribute(125, "class", "set__row");
				__builder.OpenElement(126, "input");
				__builder.AddAttribute(127, "type", "checkbox");
				__builder.AddAttribute(128, "checked", BindConverter.FormatValue(reminders.OptedInLeagueRoundEnding));
				__builder.AddAttribute(129, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
				{
					reminders.OptedInLeagueRoundEnding = __value;
				}, reminders.OptedInLeagueRoundEnding));
				__builder.SetUpdatesAttributeName("checked");
				__builder.CloseElement();
				__builder.AddMarkupContent(130, "\n          ");
				__builder.AddMarkupContent(131, "<span class=\"set__name\">\n            A league round is closing\n            <span class=\"t-tiny t-ink-3\">About a day before, if you still have runs unused.</span></span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(132, "\n        ");
				__builder.OpenElement(133, "label");
				__builder.AddAttribute(134, "class", "set__row");
				__builder.OpenElement(135, "input");
				__builder.AddAttribute(136, "type", "checkbox");
				__builder.AddAttribute(137, "checked", BindConverter.FormatValue(reminders.OptedInLeagueResults));
				__builder.AddAttribute(138, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
				{
					reminders.OptedInLeagueResults = __value;
				}, reminders.OptedInLeagueResults));
				__builder.SetUpdatesAttributeName("checked");
				__builder.CloseElement();
				__builder.AddMarkupContent(139, "\n          ");
				__builder.AddMarkupContent(140, "<span class=\"set__name\">\n            League results\n            <span class=\"t-tiny t-ink-3\">One email when a round ends, with where you finished.</span></span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(141, "\n        ");
				__builder.OpenElement(142, "label");
				__builder.AddAttribute(143, "class", "set__row");
				__builder.OpenElement(144, "input");
				__builder.AddAttribute(145, "type", "checkbox");
				__builder.AddAttribute(146, "checked", BindConverter.FormatValue(reminders.OptedInWeeklyChallenge));
				__builder.AddAttribute(147, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
				{
					reminders.OptedInWeeklyChallenge = __value;
				}, reminders.OptedInWeeklyChallenge));
				__builder.SetUpdatesAttributeName("checked");
				__builder.CloseElement();
				__builder.AddMarkupContent(148, "\n          ");
				__builder.AddMarkupContent(149, "<span class=\"set__name\">\n            A nudge if you have been away\n            <span class=\"t-tiny t-ink-3\">After about five days, one email with the current challenge.</span></span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(150, "\n        ");
				__builder.OpenElement(151, "div");
				__builder.AddAttribute(152, "class", "set__foot");
				__builder.OpenComponent<Button>(153);
				__builder.AddComponentParameter(154, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)SaveRemindersAsync)));
				__builder.AddComponentParameter(155, "Disabled", RuntimeHelpers.TypeCheck(savingReminders));
				__builder.AddAttribute(156, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(157, savingReminders ? "Saving…" : "Save reminder preferences");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(158, "section");
				__builder.AddAttribute(159, "class", "set__group");
				__builder.OpenElement(160, "h3");
				__builder.AddAttribute(161, "class", "t-label");
				__builder.AddContent(162, hasPassword ? "Change password" : "Set a password");
				__builder.CloseElement();
				__builder.AddMarkupContent(163, "\n        ");
				__builder.OpenElement(164, "p");
				__builder.AddAttribute(165, "class", "t-small t-ink-2");
				if (hasPassword)
				{
					__builder.AddContent(166, "At least 6 characters, with a number and a lowercase letter. You stay signed in on this device.");
				}
				else
				{
					__builder.AddMarkupContent(167, "\n              This account signs in through Discord and has no password yet. Setting one\n              lets you sign in with your email as well. At least 6 characters, with a\n              number and a lowercase letter.\n            ");
				}
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(passwordError))
				{
					__builder.OpenElement(168, "p");
					__builder.AddAttribute(169, "class", "t-small t-danger");
					__builder.AddContent(170, passwordError);
					__builder.CloseElement();
				}
				if (passwordSaved)
				{
					__builder.OpenElement(171, "p");
					__builder.AddAttribute(172, "class", "t-small t-ok");
					__builder.AddContent(173, hasPassword ? "Password changed." : "Password set.");
					__builder.CloseElement();
				}
				if (hasPassword)
				{
					__builder.OpenElement(174, "label");
					__builder.AddAttribute(175, "class", "field");
					__builder.AddMarkupContent(176, "<span class=\"t-label\">Current password</span>\n            ");
					__builder.OpenElement(177, "input");
					__builder.AddAttribute(178, "class", "field__input");
					__builder.AddAttribute(179, "type", "password");
					__builder.AddAttribute(180, "autocomplete", "current-password");
					__builder.AddAttribute(181, "value", BindConverter.FormatValue(currentPassword));
					__builder.AddAttribute(182, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
					{
						currentPassword = __value;
					}, currentPassword));
					__builder.SetUpdatesAttributeName("value");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(183, "label");
				__builder.AddAttribute(184, "class", "field");
				__builder.AddAttribute(185, "style", "margin-top:var(--s-3)");
				__builder.AddMarkupContent(186, "<span class=\"t-label\">New password</span>\n          ");
				__builder.OpenElement(187, "input");
				__builder.AddAttribute(188, "class", "field__input");
				__builder.AddAttribute(189, "type", "password");
				__builder.AddAttribute(190, "autocomplete", "new-password");
				__builder.AddAttribute(191, "value", BindConverter.FormatValue(newPassword));
				__builder.AddAttribute(192, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					newPassword = __value;
				}, newPassword));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(193, "\n        ");
				__builder.OpenElement(194, "label");
				__builder.AddAttribute(195, "class", "field");
				__builder.AddAttribute(196, "style", "margin-top:var(--s-3)");
				__builder.AddMarkupContent(197, "<span class=\"t-label\">Confirm new password</span>\n          ");
				__builder.OpenElement(198, "input");
				__builder.AddAttribute(199, "class", "field__input");
				__builder.AddAttribute(200, "type", "password");
				__builder.AddAttribute(201, "autocomplete", "new-password");
				__builder.AddAttribute(202, "value", BindConverter.FormatValue(confirmPassword));
				__builder.AddAttribute(203, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					confirmPassword = __value;
				}, confirmPassword));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(204, "\n\n        ");
				__builder.OpenElement(205, "div");
				__builder.AddAttribute(206, "class", "set__foot");
				__builder.OpenComponent<Button>(207);
				__builder.AddComponentParameter(208, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ChangePasswordAsync)));
				__builder.AddComponentParameter(209, "Disabled", RuntimeHelpers.TypeCheck(savingPassword));
				__builder.AddAttribute(210, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					RenderTreeBuilder renderTreeBuilder2 = renderTreeBuilder3;
					string textContent2 = (savingPassword ? "Saving…" : (hasPassword ? "Change password" : "Set password"));
					renderTreeBuilder2.AddContent(211, textContent2);
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(212, "section");
			__builder.AddAttribute(213, "class", "set__group");
			__builder.AddMarkupContent(214, "<h3 class=\"t-label\">Design</h3>\n      ");
			__builder.AddMarkupContent(215, "<p class=\"t-small t-ink-2\">\n        You're on the new design. The old one is still here if the new one is\n        getting in your way — nothing about your account, games or progress\n        changes either way, and you can switch back whenever you like.\n      </p>\n      ");
			__builder.OpenElement(216, "div");
			__builder.AddAttribute(217, "class", "set__foot");
			__builder.OpenComponent<Button>(218);
			__builder.AddComponentParameter(219, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)UseOldDesign)));
			__builder.AddAttribute(220, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(221, "Use the old design");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			return;
		}
		__builder.OpenElement(222, "div");
		__builder.AddAttribute(223, "class", "ep-page");
		__builder.AddMarkupContent(224, "<header class=\"ep-header\"><h1>Profile</h1>\n        <p>Pick a public handle so people can see your records at <code>/u/your-handle</code>.</p></header>");
		if (loading)
		{
			__builder.AddMarkupContent(225, "<div class=\"ep-empty\">Loading…</div>");
		}
		else if (unauthorized)
		{
			__builder.AddMarkupContent(226, "<div class=\"ep-empty\"><p>Sign in to manage your profile.</p>\n            <a class=\"ep-cta\" href=\"/Identity/Account/Login\">Sign in</a></div>");
		}
		else
		{
			__builder.OpenElement(227, "div");
			__builder.AddAttribute(228, "class", "ep-card");
			if (!string.IsNullOrEmpty(saveError))
			{
				__builder.OpenElement(229, "div");
				__builder.AddAttribute(230, "class", "ep-error");
				__builder.AddContent(231, saveError);
				__builder.CloseElement();
			}
			if (justSaved)
			{
				__builder.AddMarkupContent(232, "<div class=\"ep-success\">Saved.</div>");
			}
			__builder.OpenElement(233, "label");
			__builder.AddAttribute(234, "class", "ep-label");
			__builder.AddMarkupContent(235, "\n                Display name\n                ");
			__builder.OpenElement(236, "input");
			__builder.AddAttribute(237, "class", "ep-input");
			__builder.AddAttribute(238, "maxlength", "60");
			__builder.AddAttribute(239, "value", BindConverter.FormatValue(form.DisplayName));
			__builder.AddAttribute(240, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				form.DisplayName = __value;
			}, form.DisplayName));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(241, "\n\n            ");
			__builder.OpenElement(242, "label");
			__builder.AddAttribute(243, "class", "ep-label");
			__builder.AddMarkupContent(244, "\n                Handle (slug)\n                ");
			__builder.OpenElement(245, "input");
			__builder.AddAttribute(246, "class", "ep-input");
			__builder.AddAttribute(247, "placeholder", "forsooth");
			__builder.AddAttribute(248, "maxlength", "30");
			__builder.AddAttribute(249, "value", BindConverter.FormatValue(form.Slug));
			__builder.AddAttribute(250, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				form.Slug = __value;
			}, form.Slug));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(251, "\n                ");
			__builder.OpenElement(252, "span");
			__builder.AddAttribute(253, "class", "ep-help");
			__builder.AddContent(254, "Lowercase letters, numbers, dashes, underscores. Profile lives at ");
			__builder.OpenElement(255, "code");
			__builder.AddContent(256, "/u/");
			__builder.AddContent(257, form.Slug ?? "your-handle");
			__builder.CloseElement();
			__builder.AddContent(258, ".");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(259, "\n\n            ");
			__builder.OpenElement(260, "label");
			__builder.AddAttribute(261, "class", "ep-label");
			__builder.AddMarkupContent(262, "\n                Bio (optional)\n                ");
			__builder.OpenElement(263, "textarea");
			__builder.AddAttribute(264, "class", "ep-input ep-textarea");
			__builder.AddAttribute(265, "maxlength", "280");
			__builder.AddAttribute(266, "placeholder", "Solo Spider-Man player. Try-hard.");
			__builder.AddAttribute(267, "value", BindConverter.FormatValue(form.Bio));
			__builder.AddAttribute(268, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				form.Bio = __value;
			}, form.Bio));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(269, "\n\n            ");
			__builder.OpenElement(270, "label");
			__builder.AddAttribute(271, "class", "ep-toggle");
			__builder.OpenElement(272, "input");
			__builder.AddAttribute(273, "type", "checkbox");
			__builder.AddAttribute(274, "checked", BindConverter.FormatValue(form.IsPublic));
			__builder.AddAttribute(275, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
			{
				form.IsPublic = __value;
			}, form.IsPublic));
			__builder.SetUpdatesAttributeName("checked");
			__builder.CloseElement();
			__builder.AddMarkupContent(276, "\n                ");
			__builder.AddMarkupContent(277, "<div><strong>Make profile public</strong>\n                    <span>Anyone with the link can see your records, recent games, and personal bests. Off by default.</span></div>");
			__builder.CloseElement();
			__builder.AddMarkupContent(278, "\n\n            ");
			__builder.OpenElement(279, "label");
			__builder.AddAttribute(280, "class", "ep-toggle");
			__builder.OpenElement(281, "input");
			__builder.AddAttribute(282, "type", "checkbox");
			__builder.AddAttribute(283, "checked", BindConverter.FormatValue(form.ShowNameOnSharedDecks));
			__builder.AddAttribute(284, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
			{
				form.ShowNameOnSharedDecks = __value;
			}, form.ShowNameOnSharedDecks));
			__builder.SetUpdatesAttributeName("checked");
			__builder.CloseElement();
			__builder.AddMarkupContent(285, "\n                ");
			__builder.AddMarkupContent(286, "<div><strong>Show my name on decks I share</strong>\n                    <span>Off, a deck you share by link says \"Built by Anonymous\". Decks listed on the shared decks page always show your name.</span></div>");
			__builder.CloseElement();
			__builder.AddMarkupContent(287, "\n\n            ");
			__builder.OpenElement(288, "div");
			__builder.AddAttribute(289, "class", "ep-actions");
			__builder.OpenElement(290, "button");
			__builder.AddAttribute(291, "class", "ep-save");
			__builder.AddAttribute(292, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SaveAsync));
			__builder.AddAttribute(293, "disabled", saving);
			__builder.AddContent(294, saving ? "Saving…" : "Save changes");
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(form.Slug) && form.IsPublic)
			{
				__builder.OpenElement(295, "a");
				__builder.AddAttribute(296, "class", "ep-link");
				__builder.AddAttribute(297, "href", "/u/" + form.Slug);
				__builder.AddAttribute(298, "target", "_blank");
				__builder.AddMarkupContent(299, "View public profile →");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(300, "<div class=\"ep-card ep-card-secondary\"><h2 class=\"ep-section-title\">Nameplate</h2>\n            <p class=\"ep-section-sub\">Choose the title you wear, see what you hold with every hero and villain, and what's next.</p>\n            <a class=\"ep-link\" href=\"/nameplates\">Your nameplates →</a></div>");
			__builder.OpenComponent<CardLanguageSetting>(301);
			__builder.CloseComponent();
			__builder.AddMarkupContent(302, "\n        ");
			__builder.OpenComponent<CustomContentSetting>(303);
			__builder.CloseComponent();
			__builder.OpenElement(304, "div");
			__builder.AddAttribute(305, "class", "ep-card ep-card-secondary");
			__builder.AddMarkupContent(306, "<h2 class=\"ep-section-title\">Email reminders</h2>\n            ");
			__builder.AddMarkupContent(307, "<p class=\"ep-section-sub\">Optional, opt-in. We never email more than one reminder of the same type within 5 days, and unsubscribe is one click.</p>");
			if (prefsError != null)
			{
				__builder.OpenElement(308, "div");
				__builder.AddAttribute(309, "class", "ep-error");
				__builder.AddContent(310, prefsError);
				__builder.CloseElement();
			}
			if (prefsSaved)
			{
				__builder.AddMarkupContent(311, "<div class=\"ep-success\">Reminder preferences saved.</div>");
			}
			__builder.OpenElement(312, "label");
			__builder.AddAttribute(313, "class", "ep-toggle");
			__builder.OpenElement(314, "input");
			__builder.AddAttribute(315, "type", "checkbox");
			__builder.AddAttribute(316, "checked", BindConverter.FormatValue(reminders.OptedInLeagueRoundEnding));
			__builder.AddAttribute(317, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
			{
				reminders.OptedInLeagueRoundEnding = __value;
			}, reminders.OptedInLeagueRoundEnding));
			__builder.SetUpdatesAttributeName("checked");
			__builder.CloseElement();
			__builder.AddMarkupContent(318, "\n                    ");
			__builder.AddMarkupContent(319, "<div><strong>League round ending soon</strong>\n                        <span>Heads-up ~24h before a round closes if you have unused runs.</span></div>");
			__builder.CloseElement();
			__builder.OpenElement(320, "label");
			__builder.AddAttribute(321, "class", "ep-toggle");
			__builder.OpenElement(322, "input");
			__builder.AddAttribute(323, "type", "checkbox");
			__builder.AddAttribute(324, "checked", BindConverter.FormatValue(reminders.OptedInLeagueResults));
			__builder.AddAttribute(325, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
			{
				reminders.OptedInLeagueResults = __value;
			}, reminders.OptedInLeagueResults));
			__builder.SetUpdatesAttributeName("checked");
			__builder.CloseElement();
			__builder.AddMarkupContent(326, "\n                    ");
			__builder.AddMarkupContent(327, "<div><strong>League round results</strong>\n                        <span>One email when a round ends, with your final placement.</span></div>");
			__builder.CloseElement();
			__builder.OpenElement(328, "label");
			__builder.AddAttribute(329, "class", "ep-toggle");
			__builder.OpenElement(330, "input");
			__builder.AddAttribute(331, "type", "checkbox");
			__builder.AddAttribute(332, "checked", BindConverter.FormatValue(reminders.OptedInWeeklyChallenge));
			__builder.AddAttribute(333, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
			{
				reminders.OptedInWeeklyChallenge = __value;
			}, reminders.OptedInWeeklyChallenge));
			__builder.SetUpdatesAttributeName("checked");
			__builder.CloseElement();
			__builder.AddMarkupContent(334, "\n                ");
			__builder.AddMarkupContent(335, "<div><strong>Comeback nudge</strong>\n                    <span>If you haven't logged in for ~5 days, one nudge with today's challenge.</span></div>");
			__builder.CloseElement();
			__builder.AddMarkupContent(336, "\n\n            ");
			__builder.OpenElement(337, "div");
			__builder.AddAttribute(338, "class", "ep-actions");
			__builder.OpenElement(339, "button");
			__builder.AddAttribute(340, "class", "ep-save");
			__builder.AddAttribute(341, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SaveRemindersAsync));
			__builder.AddAttribute(342, "disabled", savingReminders);
			__builder.AddContent(343, savingReminders ? "Saving…" : "Save reminder preferences");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(344, "div");
			__builder.AddAttribute(345, "class", "ep-card ep-card-secondary");
			__builder.OpenElement(346, "h2");
			__builder.AddAttribute(347, "class", "ep-section-title");
			__builder.AddContent(348, hasPassword ? "Change password" : "Set a password");
			__builder.CloseElement();
			__builder.AddMarkupContent(349, "\n            ");
			__builder.OpenElement(350, "p");
			__builder.AddAttribute(351, "class", "ep-section-sub");
			if (hasPassword)
			{
				__builder.AddContent(352, "At least 6 characters, with a number and a lowercase letter. You'll stay signed in on this device.");
			}
			else
			{
				__builder.AddContent(353, "Your account signs in through Discord and has no password yet. Setting one lets you sign in with your email as well.");
			}
			__builder.CloseElement();
			if (passwordError != null)
			{
				__builder.OpenElement(354, "div");
				__builder.AddAttribute(355, "class", "ep-error");
				__builder.AddContent(356, passwordError);
				__builder.CloseElement();
			}
			if (passwordSaved)
			{
				__builder.OpenElement(357, "div");
				__builder.AddAttribute(358, "class", "ep-success");
				__builder.AddContent(359, hasPassword ? "Password changed." : "Password set.");
				__builder.CloseElement();
			}
			if (hasPassword)
			{
				__builder.OpenElement(360, "label");
				__builder.AddAttribute(361, "class", "ep-label");
				__builder.AddMarkupContent(362, "\n                    Current password\n                    ");
				__builder.OpenElement(363, "input");
				__builder.AddAttribute(364, "class", "ep-input");
				__builder.AddAttribute(365, "type", "password");
				__builder.AddAttribute(366, "autocomplete", "current-password");
				__builder.AddAttribute(367, "value", BindConverter.FormatValue(currentPassword));
				__builder.AddAttribute(368, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					currentPassword = __value;
				}, currentPassword));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(369, "label");
			__builder.AddAttribute(370, "class", "ep-label");
			__builder.AddMarkupContent(371, "\n                New password\n                ");
			__builder.OpenElement(372, "input");
			__builder.AddAttribute(373, "class", "ep-input");
			__builder.AddAttribute(374, "type", "password");
			__builder.AddAttribute(375, "autocomplete", "new-password");
			__builder.AddAttribute(376, "value", BindConverter.FormatValue(newPassword));
			__builder.AddAttribute(377, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				newPassword = __value;
			}, newPassword));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(378, "\n\n            ");
			__builder.OpenElement(379, "label");
			__builder.AddAttribute(380, "class", "ep-label");
			__builder.AddMarkupContent(381, "\n                Confirm new password\n                ");
			__builder.OpenElement(382, "input");
			__builder.AddAttribute(383, "class", "ep-input");
			__builder.AddAttribute(384, "type", "password");
			__builder.AddAttribute(385, "autocomplete", "new-password");
			__builder.AddAttribute(386, "value", BindConverter.FormatValue(confirmPassword));
			__builder.AddAttribute(387, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				confirmPassword = __value;
			}, confirmPassword));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(388, "\n\n            ");
			__builder.OpenElement(389, "div");
			__builder.AddAttribute(390, "class", "ep-actions");
			__builder.OpenElement(391, "button");
			__builder.AddAttribute(392, "class", "ep-save");
			__builder.AddAttribute(393, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ChangePasswordAsync));
			__builder.AddAttribute(394, "disabled", savingPassword);
			RenderTreeBuilder renderTreeBuilder = __builder;
			string textContent;
			if (savingPassword)
			{
				textContent = "Saving…";
			}
			else
			{
				textContent = (hasPassword ? "Change password" : "Set password");
			}
			renderTreeBuilder.AddContent(395, textContent);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(396, "<style>\n    .ep-page { max-width: 640px; margin: 0 auto; padding: 2rem 1.5rem 4rem; color: #f5f5f7; font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', sans-serif; }\n    .ep-header h1 { font-size: 1.75rem; font-weight: 700; margin: 0 0 0.4rem; letter-spacing: -0.01em; }\n    .ep-header p { color: #a1a1a6; margin: 0 0 2rem; }\n    .ep-empty { background: rgba(255,255,255,0.04); border: 1px dashed rgba(255,255,255,0.14); border-radius: 16px; padding: 3rem 1rem; text-align: center; color: #a1a1a6; }\n    .ep-cta { display: inline-block; margin-top: 1rem; padding: 0.6rem 1.2rem; background: #60a5fa; color: #0c2d5a; border-radius: 10px; font-weight: 700; text-decoration: none; }\n    .ep-card { background: rgba(255,255,255,0.04); border: 1px solid rgba(255,255,255,0.08); border-radius: 16px; padding: 1.5rem; }\n    .ep-card-secondary { margin-top: 1.5rem; }\n    .ep-section-title { font-size: 1.1rem; font-weight: 700; margin: 0 0 0.4rem; }\n    .ep-section-sub { color: #86868b; font-size: 0.85rem; margin: 0 0 1.25rem; line-height: 1.45; }\n    .ep-label { display: block; font-size: 0.85rem; font-weight: 600; color: #d1d1d6; margin-bottom: 1rem; }\n    .ep-input { display: block; width: 100%; margin-top: 0.4rem; padding: 0.6rem 0.8rem; background: rgba(0,0,0,0.3); border: 1px solid rgba(255,255,255,0.12); border-radius: 8px; color: #fff; font-size: 0.95rem; box-sizing: border-box; }\n    .ep-input:focus { outline: none; border-color: #60a5fa; }\n    .ep-textarea { min-height: 4.5rem; resize: vertical; font-family: inherit; }\n    .ep-help { display: block; margin-top: 0.35rem; font-size: 0.75rem; color: #86868b; font-weight: 500; }\n    .ep-help code, .ep-input + .ep-help code { background: rgba(96,165,250,0.12); color: #60a5fa; padding: 0.05rem 0.35rem; border-radius: 4px; font-family: ui-monospace, monospace; font-size: 0.75rem; }\n    .ep-toggle { display: flex; gap: 0.75rem; align-items: flex-start; padding: 1rem; background: rgba(0,0,0,0.2); border: 1px solid rgba(255,255,255,0.08); border-radius: 10px; margin-bottom: 1.25rem; cursor: pointer; }\n    .ep-toggle input { margin-top: 0.25rem; }\n    .ep-toggle strong { display: block; color: #fff; font-size: 0.9rem; margin-bottom: 0.15rem; }\n    .ep-toggle span { display: block; color: #86868b; font-size: 0.8rem; line-height: 1.4; }\n    .ep-actions { display: flex; align-items: center; gap: 1rem; }\n    .ep-save { padding: 0.7rem 1.4rem; background: #60a5fa; color: #0c2d5a; border: none; border-radius: 10px; font-weight: 700; font-size: 0.95rem; cursor: pointer; }\n    .ep-save:hover:not(:disabled) { background: #93c5fd; }\n    .ep-save:disabled { opacity: 0.5; cursor: not-allowed; }\n    .ep-link { color: #60a5fa; text-decoration: none; font-size: 0.9rem; font-weight: 600; }\n    .ep-error { background: rgba(248,113,113,0.12); border: 1px solid rgba(248,113,113,0.4); color: #fca5a5; padding: 0.7rem 1rem; border-radius: 10px; font-size: 0.85rem; margin-bottom: 1rem; }\n    .ep-success { background: rgba(52,211,153,0.12); border: 1px solid rgba(52,211,153,0.4); color: #86efac; padding: 0.7rem 1rem; border-radius: 10px; font-size: 0.85rem; margin-bottom: 1rem; }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		_ = 5;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.GetAsync("api/profile/me");
			if (httpResponseMessage.StatusCode == HttpStatusCode.Unauthorized)
			{
				unauthorized = true;
				return;
			}
			httpResponseMessage.EnsureSuccessStatusCode();
			MyProfileDto myProfileDto = await httpResponseMessage.Content.ReadFromJsonAsync<MyProfileDto>();
			if (myProfileDto != null)
			{
				form.DisplayName = myProfileDto.DisplayName;
				form.Slug = myProfileDto.Slug;
				form.Bio = myProfileDto.Bio;
				form.IsPublic = myProfileDto.IsPublic;
				form.ShowNameOnSharedDecks = myProfileDto.ShowNameOnSharedDecks;
			}
			try
			{
				HttpResponseMessage httpResponseMessage2 = await Http.GetAsync("api/reminders/preferences");
				if (httpResponseMessage2.IsSuccessStatusCode)
				{
					reminders = (await httpResponseMessage2.Content.ReadFromJsonAsync<EmailReminderPreferencesDto>()) ?? new EmailReminderPreferencesDto();
				}
			}
			catch
			{
			}
			try
			{
				HttpResponseMessage httpResponseMessage3 = await Http.GetAsync("api/auth/password-status");
				if (httpResponseMessage3.IsSuccessStatusCode)
				{
					hasPassword = (await httpResponseMessage3.Content.ReadFromJsonAsync<PasswordStatus>())?.HasPassword ?? true;
				}
			}
			catch
			{
			}
		}
		catch
		{
			saveError = "Couldn't load profile.";
		}
		finally
		{
			loading = false;
		}
	}

	private async Task SaveRemindersAsync()
	{
		savingReminders = true;
		prefsError = null;
		prefsSaved = false;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PutAsJsonAsync("api/reminders/preferences", new UpdateReminderPrefsRequest
			{
				OptedInLeagueRoundEnding = reminders.OptedInLeagueRoundEnding,
				OptedInWeeklyChallenge = reminders.OptedInWeeklyChallenge,
				OptedInLeagueResults = reminders.OptedInLeagueResults
			});
			httpResponseMessage.EnsureSuccessStatusCode();
			reminders = (await httpResponseMessage.Content.ReadFromJsonAsync<EmailReminderPreferencesDto>()) ?? reminders;
			prefsSaved = true;
		}
		catch (Exception ex)
		{
			prefsError = ex.Message;
		}
		finally
		{
			savingReminders = false;
		}
	}

	private async Task SaveAsync()
	{
		saving = true;
		saveError = null;
		justSaved = false;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PutAsJsonAsync("api/profile/me", new UpdateProfileRequest
			{
				Slug = form.Slug,
				DisplayName = form.DisplayName,
				Bio = form.Bio,
				IsPublic = form.IsPublic,
				ShowNameOnSharedDecks = form.ShowNameOnSharedDecks
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				try
				{
					saveError = (await httpResponseMessage.Content.ReadFromJsonAsync<ErrorPayload>())?.Error ?? "Save failed.";
					return;
				}
				catch
				{
					saveError = "Save failed.";
					return;
				}
			}
			MyProfileDto myProfileDto = await httpResponseMessage.Content.ReadFromJsonAsync<MyProfileDto>();
			if (myProfileDto != null)
			{
				form.DisplayName = myProfileDto.DisplayName;
				form.Slug = myProfileDto.Slug;
				form.Bio = myProfileDto.Bio;
				form.IsPublic = myProfileDto.IsPublic;
				form.ShowNameOnSharedDecks = myProfileDto.ShowNameOnSharedDecks;
			}
			justSaved = true;
		}
		catch (Exception ex)
		{
			saveError = ex.Message;
		}
		finally
		{
			saving = false;
		}
	}

	private Task UseOldDesign()
	{
		return Ui.SwitchToAsync("v1");
	}

	private async Task ChangePasswordAsync()
	{
		passwordError = null;
		passwordSaved = false;
		if (hasPassword && string.IsNullOrEmpty(currentPassword))
		{
			passwordError = "Enter your current password.";
			return;
		}
		if (newPassword.Length < 6)
		{
			passwordError = "New password must be at least 6 characters.";
			return;
		}
		if (newPassword != confirmPassword)
		{
			passwordError = "The two new passwords don't match.";
			return;
		}
		savingPassword = true;
		try
		{
			PasswordChangeResult passwordChangeResult = await (await Http.PostAsJsonAsync("api/auth/change-password", new
			{
				CurrentPassword = currentPassword,
				NewPassword = newPassword
			})).Content.ReadFromJsonAsync<PasswordChangeResult>();
			if (passwordChangeResult != null && passwordChangeResult.Success)
			{
				passwordSaved = true;
				hasPassword = true;
				currentPassword = "";
				newPassword = "";
				confirmPassword = "";
			}
			else
			{
				passwordError = passwordChangeResult?.Message ?? "Could not change password.";
			}
		}
		catch (Exception ex)
		{
			passwordError = ex.Message;
		}
		finally
		{
			savingPassword = false;
		}
	}
}
