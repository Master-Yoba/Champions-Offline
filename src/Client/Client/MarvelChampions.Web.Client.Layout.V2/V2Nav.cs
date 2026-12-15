using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Layout.V2;

public class V2Nav : ComponentBase, IDisposable
{
	private bool _open;

	private string _theme = "dark";

	private string _path = "";

	private static readonly (string Href, string Label)[] Sections = new (string, string)[5]
	{
		("/", "Play"),
		("/decks", "Decks"),
		("/decks/shared", "Shared decks"),
		("/cards", "Cards"),
		("/tiers", "Tiers")
	};

	private string? _group;

	[Parameter]
	public RenderFragment? Account { get; set; }

	private static IEnumerable<(string Label, (string Href, string Label)[] Items)> Groups
	{
		get
		{
			List<(string, string)> list = new List<(string, string)>();
			list.Add(("/endeavor", "Endeavor"));
			list.Add(("/campaigns", "Campaigns"));
			list.Add(("/leagues", "Leagues"));
			list.Add(("/challenges", "Challenges"));
			list.Add(("/civilwar", "Civil War"));
			yield return (Label: "Modes", Items: list.ToArray());
			yield return (Label: "Progress", Items: new (string, string)[5]
			{
				("/nameplates", "Nameplates"),
				("/wall", "The Wall"),
				("/achievements", "Trophies"),
				("/records", "Records"),
				("/history", "History")
			});
		}
	}

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private NavigationManager Nav { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "nav");
		__builder.AddAttribute(1, "class", "nav");
		__builder.AddAttribute(2, "aria-label", "Main");
		__builder.OpenElement(3, "a");
		__builder.AddAttribute(4, "class", "nav__brand");
		__builder.AddAttribute(5, "href", "/");
		__builder.OpenComponent<Glyph>(6);
		__builder.AddComponentParameter(7, "Name", "res-physical");
		__builder.AddComponentParameter(8, "Size", RuntimeHelpers.TypeCheck(20));
		__builder.AddComponentParameter(9, "Class", "nav__mark");
		__builder.CloseComponent();
		__builder.AddMarkupContent(10, "\n        Marvel Champions <span style=\"font-size:0.65em;opacity:0.72;font-weight:500;letter-spacing:0.04em;margin-left:0.35em;text-transform:uppercase;\">Offline Edition</span>\n    ");
		__builder.CloseElement();
		__builder.AddMarkupContent(11, "\n\n    ");
		__builder.OpenComponent<Button>(12);
		__builder.AddComponentParameter(13, "Weight", "quiet");
		__builder.AddComponentParameter(14, "Icon", "menu");
		__builder.AddComponentParameter(15, "Title", "Sections");
		__builder.AddComponentParameter(16, "Class", "nav__toggle");
		__builder.AddComponentParameter(17, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
		{
			_open = !_open;
		})));
		__builder.CloseComponent();
		__builder.AddMarkupContent(18, "\n\n    ");
		__builder.OpenElement(19, "div");
		__builder.AddAttribute(20, "class", "nav__links " + (_open ? "is-open" : ""));
		__builder.AddAttribute(21, "id", "nav-sections");
		(string, string)[] sections = Sections;
		for (int num = 0; num < sections.Length; num++)
		{
			var (text, textContent) = sections[num];
			__builder.OpenElement(22, "a");
			__builder.AddAttribute(23, "class", "nav__link " + (IsActive(text) ? "is-active" : ""));
			__builder.AddAttribute(24, "href", text);
			__builder.AddAttribute(25, "aria-current", IsActive(text) ? "page" : null);
			__builder.AddAttribute(26, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)Close));
			__builder.AddContent(27, textContent);
			__builder.CloseElement();
		}
		foreach (var group in Groups)
		{
			(string Label, (string Href, string Label)[] Items) g = group;
			bool expanded = _group == g.Label;
			bool flag = g.Items.Any(((string Href, string Label) i) => IsActive(i.Href));
			__builder.OpenElement(28, "div");
			__builder.AddAttribute(29, "class", "nav__group " + (expanded ? "is-open" : ""));
			__builder.OpenElement(30, "button");
			__builder.AddAttribute(31, "type", "button");
			__builder.AddAttribute(32, "class", "nav__link nav__grouphead " + (flag ? "is-active" : ""));
			__builder.AddAttribute(33, "aria-expanded", expanded);
			__builder.AddAttribute(34, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				_group = (expanded ? null : g.Label);
			}));
			__builder.AddContent(35, g.Label);
			__builder.AddContent(36, " ");
			__builder.OpenComponent<Glyph>(37);
			__builder.AddComponentParameter(38, "Name", "chevron-right");
			__builder.AddComponentParameter(39, "Size", RuntimeHelpers.TypeCheck(12));
			__builder.AddComponentParameter(40, "Class", "nav__chev");
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.AddMarkupContent(41, "\n                ");
			__builder.OpenElement(42, "div");
			__builder.AddAttribute(43, "class", "nav__menu");
			sections = g.Items;
			for (int num = 0; num < sections.Length; num++)
			{
				var (text2, textContent2) = sections[num];
				__builder.OpenElement(44, "a");
				__builder.AddAttribute(45, "class", "nav__menulink " + (IsActive(text2) ? "is-active" : ""));
				__builder.AddAttribute(46, "href", text2);
				__builder.AddAttribute(47, "aria-current", IsActive(text2) ? "page" : null);
				__builder.AddAttribute(48, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)Close));
				__builder.AddContent(49, textContent2);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (_group != null)
		{
			__builder.OpenElement(50, "div");
			__builder.AddAttribute(51, "class", "nav__scrim");
			__builder.AddAttribute(52, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				_group = null;
			}));
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(53, "<span class=\"nav__spacer\"></span>\n\n    ");
		__builder.OpenElement(54, "div");
		__builder.AddAttribute(55, "class", "nav__end");
		__builder.OpenComponent<Button>(56);
		__builder.AddComponentParameter(57, "Weight", "quiet");
		__builder.AddComponentParameter(58, "Size", "sm");
		__builder.AddComponentParameter(59, "Icon", RuntimeHelpers.TypeCheck((_theme == "light") ? "moon" : "sun"));
		__builder.AddComponentParameter(60, "Title", RuntimeHelpers.TypeCheck((_theme == "light") ? "Switch to the dark board" : "Switch to the light board"));
		__builder.AddComponentParameter(61, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ToggleTheme)));
		__builder.CloseComponent();
		__builder.AddMarkupContent(62, "\n        ");
		__builder.AddContent(63, Account);
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private void Close()
	{
		_open = false;
		_group = null;
	}

	protected override void OnInitialized()
	{
		_path = Path();
		Nav.LocationChanged += OnNav;
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			string text = await ThemeInterop.GetAsync(JS);
			if (text != _theme)
			{
				_theme = text;
				StateHasChanged();
			}
		}
	}

	private async Task ToggleTheme()
	{
		_theme = ((_theme == "light") ? "dark" : "light");
		await ThemeInterop.SetAsync(JS, _theme);
	}

	private void OnNav(object? s, LocationChangedEventArgs e)
	{
		_path = Path();
		_open = false;
		_group = null;
		StateHasChanged();
	}

	private string Path()
	{
		string text = Nav.ToBaseRelativePath(Nav.Uri);
		int num = text.IndexOf('?');
		if (num >= 0)
		{
			text = text.Substring(0, num);
		}
		return "/" + text.TrimEnd('/');
	}

	private bool IsActive(string href)
	{
		if (href == "/")
		{
			string path = _path;
			return (path == "/" || path == "/test") ? true : false;
		}
		return _path.StartsWith(href, StringComparison.OrdinalIgnoreCase) && !Sections.Any(((string Href, string Label) s) => s.Href.Length > href.Length && s.Href.StartsWith(href, StringComparison.OrdinalIgnoreCase) && _path.StartsWith(s.Href, StringComparison.OrdinalIgnoreCase));
	}

	public void Dispose()
	{
		Nav.LocationChanged -= OnNav;
	}
}
