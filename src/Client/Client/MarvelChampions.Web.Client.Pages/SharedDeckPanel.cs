using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

public class SharedDeckPanel : ComponentBase
{
	private SharedDeckDto? shownDeck;

	private SharedDeckCardDto? hover;

	private bool zoomed;

	private int faceIndex;

	[Parameter]
	[EditorRequired]
	public SharedDeckDto Deck { get; set; }

	private List<IdentityFaceDto> PanelFaces
	{
		get
		{
			if (hover == null)
			{
				if (Deck.Faces.Count <= 0)
				{
					return new List<IdentityFaceDto>
					{
						new IdentityFaceDto
						{
							Name = (Deck.HeroName ?? ""),
							ImageUrl = (Deck.HeroImageUrl ?? "")
						}
					};
				}
				return Deck.Faces;
			}
			return CardFaces(hover);
		}
	}

	private IdentityFaceDto? CurrentFace
	{
		get
		{
			if (faceIndex >= PanelFaces.Count)
			{
				return PanelFaces.FirstOrDefault();
			}
			return PanelFaces[faceIndex];
		}
	}

	private string PreviewArt => CurrentFace?.ImageUrl ?? Deck.HeroImageUrl ?? "";

	private string PreviewName => CurrentFace?.Name ?? Deck.HeroName ?? "";

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "aside");
		__builder.AddAttribute(1, "class", "sd__aside");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "sd__preview");
		__builder.OpenComponent<Card>(4);
		__builder.AddComponentParameter(5, "Art", RuntimeHelpers.TypeCheck(PreviewArt));
		__builder.AddComponentParameter(6, "Name", RuntimeHelpers.TypeCheck(PreviewName));
		__builder.AddComponentParameter(7, "Size", "stage");
		__builder.AddComponentParameter(8, "Wide", RuntimeHelpers.TypeCheck(hover != null && CardShape.IsWide(hover.Type)));
		__builder.AddComponentParameter(9, "AriaLabel", RuntimeHelpers.TypeCheck(PreviewName));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (hover != null || PanelFaces.Count > 1)
		{
			__builder.OpenElement(10, "div");
			__builder.AddAttribute(11, "class", "sd__faces");
			if (hover != null)
			{
				__builder.OpenElement(12, "button");
				__builder.AddAttribute(13, "type", "button");
				__builder.AddAttribute(14, "class", "sd__face sd__face--back");
				__builder.AddAttribute(15, "title", "Back to " + Deck.HeroName);
				__builder.AddAttribute(16, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ShowIdentity));
				__builder.AddContent(17, "← ");
				__builder.AddContent(18, Deck.HeroName);
				__builder.CloseElement();
			}
			if (PanelFaces.Count > 1)
			{
				foreach (var item in PanelFaces.Select((IdentityFaceDto f, int item) => (f: f, i: item)))
				{
					var (identityFaceDto, i) = item;
					__builder.OpenElement(19, "button");
					__builder.AddAttribute(20, "type", "button");
					__builder.AddAttribute(21, "class", "sd__face " + ((i == faceIndex) ? "is-on" : ""));
					__builder.AddAttribute(22, "title", identityFaceDto.Kind);
					__builder.AddAttribute(23, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						faceIndex = i;
					}));
					__builder.SetKey($"{identityFaceDto.ImageUrl}:{i}");
					__builder.AddContent(24, identityFaceDto.Name);
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (!zoomed)
		{
			return;
		}
		__builder.OpenElement(25, "div");
		__builder.AddAttribute(26, "class", "sd__zoom");
		__builder.AddAttribute(27, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			zoomed = false;
		}));
		__builder.OpenComponent<Card>(28);
		__builder.AddComponentParameter(29, "Art", RuntimeHelpers.TypeCheck(PreviewArt));
		__builder.AddComponentParameter(30, "Name", RuntimeHelpers.TypeCheck(PreviewName));
		__builder.AddComponentParameter(31, "Size", "stage");
		__builder.AddComponentParameter(32, "Wide", RuntimeHelpers.TypeCheck(hover != null && CardShape.IsWide(hover.Type)));
		__builder.AddComponentParameter(33, "AriaLabel", RuntimeHelpers.TypeCheck(PreviewName));
		__builder.CloseComponent();
		if (PanelFaces.Count > 1)
		{
			__builder.OpenElement(34, "div");
			__builder.AddAttribute(35, "class", "sd__faces");
			__builder.AddEventStopPropagationAttribute(36, "onclick", value: true);
			foreach (var item2 in PanelFaces.Select((IdentityFaceDto f, int item) => (f: f, i: item)))
			{
				var (identityFaceDto2, i2) = item2;
				__builder.OpenElement(37, "button");
				__builder.AddAttribute(38, "type", "button");
				__builder.AddAttribute(39, "class", "sd__face " + ((i2 == faceIndex) ? "is-on" : ""));
				__builder.AddAttribute(40, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					faceIndex = i2;
				}));
				__builder.SetKey($"z:{identityFaceDto2.ImageUrl}:{i2}");
				__builder.AddContent(41, identityFaceDto2.Name);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.OpenComponent<Button>(42);
		__builder.AddComponentParameter(43, "Weight", "quiet");
		__builder.AddComponentParameter(44, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
		{
			zoomed = false;
		})));
		__builder.AddAttribute(45, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(46, "Close");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
	}

	protected override void OnParametersSet()
	{
		if (shownDeck != Deck)
		{
			shownDeck = Deck;
			hover = null;
			zoomed = false;
			faceIndex = 0;
		}
	}

	public void Show(SharedDeckCardDto card)
	{
		if (hover != card)
		{
			faceIndex = 0;
			hover = card;
			StateHasChanged();
		}
	}

	public void Zoom(SharedDeckCardDto card)
	{
		if (hover != card)
		{
			faceIndex = 0;
		}
		hover = card;
		zoomed = true;
		StateHasChanged();
	}

	public void ShowIdentityFace(int face, bool zoom)
	{
		if (hover != null || faceIndex != face || (zoom && !zoomed))
		{
			hover = null;
			faceIndex = face;
			if (zoom)
			{
				zoomed = true;
			}
			StateHasChanged();
		}
	}

	private void ShowIdentity()
	{
		hover = null;
		faceIndex = 0;
	}

	private static List<IdentityFaceDto> CardFaces(SharedDeckCardDto card)
	{
		return (from s in CardArtSides.Of(card.ImageUrl)
			select new IdentityFaceDto
			{
				Name = ((s.Side == '\0') ? card.Name : CardArtSides.Label(s.Side)),
				ImageUrl = s.Url,
				Kind = card.Name
			}).ToList();
	}
}
