using System;
using System.Globalization;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class CardMenu : ComponentBase, IDisposable
{
	private ElementReference _el;

	private CardMenuRequest? _placed;

	[Parameter]
	[EditorRequired]
	public CardMenuHost Host { get; set; }

	[Parameter]
	[EditorRequired]
	public CardPeek Peek { get; set; }

	[Parameter]
	public bool NumberKeys { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		CardMenuRequest m = Host.Current;
		if (m == null)
		{
			return;
		}
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "cmenu__scrim");
		__builder.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)Host.Close));
		__builder.AddAttribute(3, "oncontextmenu", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)Host.Close));
		__builder.AddEventPreventDefaultAttribute(4, "oncontextmenu", value: true);
		__builder.CloseElement();
		__builder.AddMarkupContent(5, "\n    ");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "cmenu");
		__builder.AddAttribute(8, "role", "menu");
		__builder.AddAttribute(9, "aria-label", m.Name);
		__builder.AddAttribute(10, "tabindex", "-1");
		__builder.AddAttribute(11, "style", "left:" + Px(m.X) + ";top:" + Px(m.Y));
		__builder.AddAttribute(12, "onkeydown", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)Key));
		__builder.AddElementReferenceCapture(13, (ElementReference __value) =>
		{
			_el = __value;
		});
		__builder.OpenElement(14, "div");
		__builder.AddAttribute(15, "class", "cmenu__head");
		__builder.OpenElement(16, "img");
		__builder.AddAttribute(17, "class", "cmenu__art " + (m.Wide ? "cmenu__art--wide" : ""));
		__builder.AddAttribute(18, "src", m.Art);
		__builder.AddAttribute(19, "alt");
		__builder.CloseElement();
		__builder.AddMarkupContent(20, "\n            ");
		__builder.OpenElement(21, "div");
		__builder.AddAttribute(22, "class", "cmenu__id");
		__builder.OpenElement(23, "div");
		__builder.AddAttribute(24, "class", "cmenu__name");
		__builder.AddAttribute(25, "translate", "no");
		__builder.AddContent(26, m.Name);
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(m.Subtitle))
		{
			__builder.OpenElement(27, "div");
			__builder.AddAttribute(28, "class", "cmenu__sub t-small t-ink-3");
			__builder.AddContent(29, m.Subtitle);
			__builder.CloseElement();
		}
		int? maxHealth;
		if (!m.Thwart.HasValue && !m.Scheme.HasValue && !m.Attack.HasValue)
		{
			maxHealth = m.MaxHealth;
			if (!maxHealth.HasValue || maxHealth.GetValueOrDefault() <= 0)
			{
				goto IL_04d9;
			}
		}
		__builder.OpenElement(30, "div");
		__builder.AddAttribute(31, "class", "cmenu__stats t-small");
		maxHealth = m.Thwart;
		if (maxHealth.HasValue)
		{
			int valueOrDefault = maxHealth.GetValueOrDefault();
			__builder.OpenElement(32, "span");
			__builder.AddMarkupContent(33, "<b class=\"cmenu__stat cmenu__stat--thw\">THW</b> ");
			__builder.AddContent(34, valueOrDefault);
			__builder.CloseElement();
		}
		maxHealth = m.Scheme;
		if (maxHealth.HasValue)
		{
			int valueOrDefault2 = maxHealth.GetValueOrDefault();
			__builder.OpenElement(35, "span");
			__builder.AddMarkupContent(36, "<b class=\"cmenu__stat cmenu__stat--thw\">SCH</b> ");
			__builder.AddContent(37, valueOrDefault2);
			__builder.CloseElement();
		}
		maxHealth = m.Attack;
		if (maxHealth.HasValue)
		{
			int valueOrDefault3 = maxHealth.GetValueOrDefault();
			__builder.OpenElement(38, "span");
			__builder.AddMarkupContent(39, "<b class=\"cmenu__stat cmenu__stat--atk\">ATK</b> ");
			__builder.AddContent(40, valueOrDefault3);
			__builder.CloseElement();
		}
		if (m.MaxHealth == int.MaxValue)
		{
			__builder.AddMarkupContent(41, "<span><b class=\"cmenu__stat cmenu__stat--hp\">HP</b> &infin;</span>");
		}
		else
		{
			maxHealth = m.MaxHealth;
			if (maxHealth.HasValue && maxHealth.GetValueOrDefault() > 0)
			{
				__builder.OpenElement(42, "span");
				__builder.AddMarkupContent(43, "<b class=\"cmenu__stat cmenu__stat--hp\">HP</b> ");
				__builder.AddContent(44, m.Health);
				__builder.AddContent(45, "/");
				__builder.AddContent(46, m.MaxHealth);
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		goto IL_04d9;
		IL_04d9:
		__builder.CloseElement();
		__builder.CloseElement();
		if (m.Statuses.Count > 0)
		{
			__builder.OpenElement(47, "div");
			__builder.AddAttribute(48, "class", "cmenu__group cmenu__statuses");
			foreach (CardMenuStatus status in m.Statuses)
			{
				__builder.OpenElement(49, "div");
				__builder.AddAttribute(50, "class", "cmenu__status");
				__builder.OpenComponent<StatusMarker>(51);
				__builder.AddComponentParameter(52, "Type", RuntimeHelpers.TypeCheck(status.Type));
				__builder.AddComponentParameter(53, "Count", RuntimeHelpers.TypeCheck(status.Count));
				__builder.AddComponentParameter(54, "Active", RuntimeHelpers.TypeCheck(status.Active));
				__builder.AddComponentParameter(55, "Named", RuntimeHelpers.TypeCheck(value: true));
				__builder.CloseComponent();
				__builder.AddMarkupContent(56, "\n                        ");
				__builder.OpenElement(57, "span");
				__builder.AddAttribute(58, "class", "t-small t-ink-2");
				__builder.AddContent(59, StatusMarker.Explain(status.Type, status.Count, status.Active));
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (m.Actions.Count > 0)
		{
			__builder.OpenElement(60, "div");
			__builder.AddAttribute(61, "class", "cmenu__group");
			__builder.OpenElement(62, "div");
			__builder.AddAttribute(63, "class", "cmenu__count t-tiny t-ink-3");
			__builder.AddContent(64, (m.Actions.Count == 1) ? "1 thing" : $"{m.Actions.Count} things");
			__builder.AddContent(65, " you can do now");
			__builder.CloseElement();
			for (int num = 0; num < m.Actions.Count; num++)
			{
				CardMenuAction a = m.Actions[num];
				int num2 = num + 1;
				__builder.OpenElement(66, "button");
				__builder.AddAttribute(67, "type", "button");
				__builder.AddAttribute(68, "role", "menuitem");
				__builder.AddAttribute(69, "class", "cmenu__item cmenu__item--act");
				__builder.AddAttribute(70, "title", a.Hint);
				__builder.AddAttribute(71, "data-spot-key", (num2 <= 9) ? num2.ToString() : null);
				__builder.AddAttribute(72, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Run(a)));
				__builder.OpenComponent<Glyph>(73);
				__builder.AddComponentParameter(74, "Name", RuntimeHelpers.TypeCheck(a.Glyph));
				__builder.AddComponentParameter(75, "Size", RuntimeHelpers.TypeCheck(14));
				__builder.CloseComponent();
				__builder.AddMarkupContent(76, "\n                        ");
				__builder.OpenElement(77, "span");
				__builder.AddContent(78, a.Label);
				__builder.CloseElement();
				if (num2 <= 9)
				{
					__builder.OpenElement(79, "kbd");
					__builder.AddAttribute(80, "class", "cmenu__key");
					__builder.AddContent(81, num2);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.OpenElement(82, "div");
		__builder.AddAttribute(83, "class", "cmenu__group cmenu__group--quiet");
		__builder.OpenElement(84, "button");
		__builder.AddAttribute(85, "type", "button");
		__builder.AddAttribute(86, "role", "menuitem");
		__builder.AddAttribute(87, "class", "cmenu__item");
		__builder.AddAttribute(88, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			Enlarge(m);
		}));
		__builder.AddMarkupContent(89, "<svg width=\"16\" height=\"16\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" aria-hidden=\"true\"><circle cx=\"11\" cy=\"11\" r=\"7\"></circle><path d=\"M20 20l-4-4M11 8v6M8 11h6\"></path></svg>\n                ");
		__builder.AddMarkupContent(90, "<span>Enlarge card</span>");
		__builder.CloseElement();
		if (CanFlip(m))
		{
			__builder.OpenElement(91, "button");
			__builder.AddAttribute(92, "type", "button");
			__builder.AddAttribute(93, "role", "menuitem");
			__builder.AddAttribute(94, "class", "cmenu__item");
			__builder.AddAttribute(95, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				OtherSide(m);
			}));
			__builder.AddMarkupContent(96, "<svg width=\"16\" height=\"16\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" aria-hidden=\"true\"><path d=\"M4 12a8 8 0 0 1 14-5l2 2M20 12a8 8 0 0 1-14 5l-2-2M20 4v5h-5M4 20v-5h5\"></path></svg>\n                    ");
			__builder.OpenElement(97, "span");
			__builder.AddContent(98, "Show other side");
			__builder.AddContent(99, string.IsNullOrEmpty(m.OtherSideName) ? "" : (" (" + m.OtherSideName + ")"));
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override void OnInitialized()
	{
		Host.Changed += Refresh;
	}

	public void Dispose()
	{
		Host.Changed -= Refresh;
	}

	private void Refresh()
	{
		InvokeAsync((Action)StateHasChanged);
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		CardMenuRequest current = Host.Current;
		if (current == null)
		{
			_placed = null;
		}
		else if (current != _placed)
		{
			_placed = current;
			try
			{
				await JS.InvokeVoidAsync("mcUi.placeMenu", _el);
			}
			catch
			{
			}
		}
	}

	private static string Px(double v)
	{
		return v.ToString("0", CultureInfo.InvariantCulture) + "px";
	}

	private async Task Key(KeyboardEventArgs e)
	{
		if (e.Key == "Escape")
		{
			Host.Close();
		}
		else
		{
			if (!NumberKeys)
			{
				return;
			}
			CardMenuRequest current = Host.Current;
			if (current != null && e.Key.Length == 1)
			{
				char c = e.Key[0];
				if (c >= '1' && c <= '9' && e.Key[0] - 49 < current.Actions.Count)
				{
					await Run(current.Actions[e.Key[0] - 49]);
				}
			}
		}
	}

	private async Task Run(CardMenuAction a)
	{
		Host.Close();
		await a.Run();
	}

	private static bool CanFlip(CardMenuRequest m)
	{
		CardPeek cardPeek = new CardPeek();
		cardPeek.SetFace(m.Art, m.NoFlip, m.FlipArt, m.ThirdSide);
		return cardPeek.CanFlip;
	}

	private void Enlarge(CardMenuRequest m)
	{
		Host.Close();
		Peek.SetFace(m.Art, m.NoFlip, m.FlipArt, m.ThirdSide);
		Peek.Pin(m.Art, m.Name, m.Wide);
	}

	private void OtherSide(CardMenuRequest m)
	{
		Host.Close();
		Peek.SetFace(m.Art, m.NoFlip, m.FlipArt, m.ThirdSide);
		Peek.Pin(m.Art, m.Name, m.Wide);
		Peek.Flip();
	}
}
