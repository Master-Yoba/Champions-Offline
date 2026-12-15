using System;
using System.Collections.Generic;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class ResumeStrip : ComponentBase
{
	[Parameter]
	public List<ResumableGameDto> Games { get; set; } = new List<ResumableGameDto>();

	[Parameter]
	public EventCallback<string> OnResume { get; set; }

	[Parameter]
	public EventCallback<string> OnForget { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Games.Count <= 0)
		{
			return;
		}
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "resume");
		__builder.OpenElement(2, "h2");
		__builder.AddAttribute(3, "class", "t-label t-label--lg");
		__builder.AddContent(4, (Games.Count == 1) ? "You've got a game in progress" : $"{Games.Count} games in progress");
		__builder.CloseElement();
		__builder.AddMarkupContent(5, "\n        ");
		__builder.OpenElement(6, "ul");
		__builder.AddAttribute(7, "class", "resume__list");
		foreach (ResumableGameDto g in Games)
		{
			__builder.OpenElement(8, "li");
			__builder.AddAttribute(9, "class", "resume__row");
			__builder.OpenElement(10, "div");
			__builder.AddAttribute(11, "class", "resume__matchup");
			__builder.OpenElement(12, "span");
			__builder.AddAttribute(13, "class", "resume__hero");
			__builder.AddContent(14, g.HeroName);
			__builder.CloseElement();
			__builder.AddMarkupContent(15, "\n                        ");
			__builder.AddMarkupContent(16, "<span class=\"resume__vs\">against</span>\n                        ");
			__builder.OpenElement(17, "span");
			__builder.AddAttribute(18, "class", "resume__villain");
			__builder.AddContent(19, g.VillainName);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(20, "\n                    ");
			__builder.OpenElement(21, "div");
			__builder.AddAttribute(22, "class", "resume__meta t-small t-ink-3");
			__builder.AddMarkupContent(23, "\n                        Turn ");
			__builder.AddContent(24, g.Turn);
			__builder.AddContent(25, " · ");
			__builder.AddContent(26, g.Difficulty);
			if (g.PlayerCount > 1)
			{
				__builder.AddContent(27, " · ");
				__builder.AddContent(28, g.PlayerCount);
				__builder.AddContent(29, " heroes");
			}
			__builder.AddContent(30, "                        · saved ");
			__builder.AddContent(31, Ago(g.SavedAt));
			__builder.CloseElement();
			__builder.AddMarkupContent(32, "\n                    ");
			__builder.OpenElement(33, "div");
			__builder.AddAttribute(34, "class", "resume__acts");
			__builder.OpenComponent<Button>(35);
			__builder.AddComponentParameter(36, "Weight", "primary");
			__builder.AddComponentParameter(37, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnResume.InvokeAsync(g.GameId))));
			__builder.AddAttribute(38, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddMarkupContent(39, "\n                            Resume at turn ");
				renderTreeBuilder.AddContent(40, g.Turn);
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(41, "\n                        ");
			__builder.OpenComponent<Button>(42);
			__builder.AddComponentParameter(43, "Weight", "quiet");
			__builder.AddComponentParameter(44, "Icon", "close");
			__builder.AddComponentParameter(45, "Title", RuntimeHelpers.TypeCheck("Forget " + g.HeroName + " against " + g.VillainName));
			__builder.AddComponentParameter(46, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnForget.InvokeAsync(g.GameId))));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static string Ago(DateTime when)
	{
		TimeSpan timeSpan = DateTime.UtcNow - DateTime.SpecifyKind(when, DateTimeKind.Utc);
		if (timeSpan.TotalMinutes < 2.0)
		{
			return "just now";
		}
		if (timeSpan.TotalMinutes < 60.0)
		{
			return $"{(int)timeSpan.TotalMinutes} minutes ago";
		}
		if (timeSpan.TotalHours < 24.0)
		{
			return $"{(int)timeSpan.TotalHours} hour{(((int)timeSpan.TotalHours == 1) ? "" : "s")} ago";
		}
		if (timeSpan.TotalDays < 30.0)
		{
			return $"{(int)timeSpan.TotalDays} day{(((int)timeSpan.TotalDays == 1) ? "" : "s")} ago";
		}
		return "over a month ago";
	}
}
