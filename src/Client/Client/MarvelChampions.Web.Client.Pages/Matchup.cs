using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[Authorize(Roles = "Admin")]
[Route("/admin/matchup")]
public class Matchup : ComponentBase
{
	private sealed record AspectDef(string Name, string Color);

	private sealed class HeroSlot
	{
		public string Name = "";

		public string Aspect = "Aggression";
	}

	private static readonly AspectDef[] Aspects = new AspectDef[6]
	{
		new AspectDef("Aggression", "#E05A4C"),
		new AspectDef("Justice", "#D9A441"),
		new AspectDef("Leadership", "#6E9FD4"),
		new AspectDef("Protection", "#5FB37E"),
		new AspectDef("'Pool", "#E36FB0"),
		new AspectDef("Basic", "#A8A29A")
	};

	private static readonly string[] Difficulties = new string[6] { "Standard", "Standard II", "Standard III", "Expert", "Expert II", "Heroic" };

	private static readonly string[] DefaultTable = new string[4] { "Captain America", "Spider-Man", "Black Widow", "Iron Man" };

	private static readonly string[] DefaultAspects = new string[4] { "Aggression", "Justice", "Protection", "Leadership" };

	private CardLibraryIndexDto? index;

	private readonly List<HeroSlot> slots = new List<HeroSlot>();

	private int players = 1;

	private string villainId = "";

	private string difficulty = "Expert";

	private string caption = "";

	private string moduleFilter = "";

	private readonly List<string> selectedModules = new List<string>();

	private readonly Dictionary<string, string?> heroArt = new Dictionary<string, string>();

	private readonly Dictionary<string, List<string?>> villainStages = new Dictionary<string, List<string>>();

	private readonly Dictionary<string, bool> setWide = new Dictionary<string, bool>();

	private bool rendering;

	private bool copied;

	private bool ready;

	private IEnumerable<SimpleModule> FilteredModules => from m in OfficialCatalog.Modules
		where string.IsNullOrWhiteSpace(moduleFilter) || m.Name.Contains(moduleFilter, StringComparison.OrdinalIgnoreCase)
		orderby m.Name
		select m;

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "Matchup image - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page mu");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner");
		__builder.AddMarkupContent(8, "<header class=\"mu-head\"><div class=\"page__eyebrow\">For videos and posts</div>\n            <h1 class=\"mu-h1\">Matchup image</h1>\n            <p class=\"mu-lede\">Pick the heroes, the villain and the sets. The image is drawn from the cards, ready for a YouTube thumbnail at 2560&times;1440.</p></header>");
		if (index == null)
		{
			__builder.AddMarkupContent(9, "<div class=\"clx-skel clx-skel--hero\"></div>");
		}
		else
		{
			__builder.OpenElement(10, "div");
			__builder.AddAttribute(11, "class", "mu-grid");
			__builder.OpenElement(12, "div");
			__builder.AddAttribute(13, "class", "mu-controls");
			__builder.OpenElement(14, "section");
			__builder.AddAttribute(15, "class", "mu-side");
			__builder.AddMarkupContent(16, "<div class=\"mu-side__k\">Table</div>\n                        ");
			__builder.OpenElement(17, "label");
			__builder.AddAttribute(18, "class", "mu-field");
			__builder.AddMarkupContent(19, "<span>Players</span>\n                            ");
			__builder.OpenElement(20, "select");
			__builder.AddAttribute(21, "value", BindConverter.FormatValue(players));
			__builder.AddAttribute(22, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((int __value) =>
			{
				players = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)PlayersChanged);
			}, players), players));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(23, "option");
			__builder.AddAttribute(24, "value", "1");
			__builder.AddContent(25, "Solo");
			__builder.CloseElement();
			__builder.AddMarkupContent(26, "\n                                ");
			__builder.OpenElement(27, "option");
			__builder.AddAttribute(28, "value", "2");
			__builder.AddContent(29, "2 players");
			__builder.CloseElement();
			__builder.AddMarkupContent(30, "\n                                ");
			__builder.OpenElement(31, "option");
			__builder.AddAttribute(32, "value", "3");
			__builder.AddContent(33, "3 players");
			__builder.CloseElement();
			__builder.AddMarkupContent(34, "\n                                ");
			__builder.OpenElement(35, "option");
			__builder.AddAttribute(36, "value", "4");
			__builder.AddContent(37, "4 players");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(38, "\n                        ");
			__builder.OpenElement(39, "label");
			__builder.AddAttribute(40, "class", "mu-field");
			__builder.AddMarkupContent(41, "<span>Caption <span class=\"t-ink-3\">(optional, top right)</span></span>\n                            ");
			__builder.OpenElement(42, "input");
			__builder.AddAttribute(43, "type", "text");
			__builder.AddAttribute(44, "maxlength", "40");
			__builder.AddAttribute(45, "placeholder", "Episode 12");
			__builder.AddAttribute(46, "value", BindConverter.FormatValue(caption));
			__builder.AddAttribute(47, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
			{
				caption = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)Redraw);
			}, caption), caption));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			for (int num = 0; num < players && num < slots.Count; num++)
			{
				int slot = num;
				__builder.OpenElement(48, "section");
				__builder.AddAttribute(49, "class", "mu-side mu-side--hero");
				__builder.OpenElement(50, "div");
				__builder.AddAttribute(51, "class", "mu-side__k");
				__builder.AddContent(52, (players == 1) ? "Hero" : $"Hero {slot + 1}");
				__builder.AddContent(53, (slot == 0 && players > 1) ? " (the face of the left side)" : "");
				__builder.CloseElement();
				__builder.AddMarkupContent(54, "\n                            ");
				__builder.OpenElement(55, "label");
				__builder.AddAttribute(56, "class", "mu-field");
				__builder.AddMarkupContent(57, "<span>Hero</span>\n                                ");
				__builder.OpenElement(58, "select");
				__builder.AddAttribute(59, "value", slots[slot].Name);
				__builder.AddAttribute(60, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) => HeroChanged(slot, e.Value?.ToString() ?? string.Empty)));
				foreach (CardLibraryEntryDto item in index.Heroes.OrderBy((CardLibraryEntryDto h) => h.Name))
				{
					__builder.OpenElement(61, "option");
					__builder.AddAttribute(62, "value", item.Name);
					__builder.AddContent(63, item.Name);
					__builder.AddContent(64, string.IsNullOrEmpty(item.Subtitle) ? "" : (" - " + item.Subtitle));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(65, "\n                            ");
				__builder.OpenElement(66, "div");
				__builder.AddAttribute(67, "class", "mu-field");
				__builder.AddMarkupContent(68, "<span>Aspect</span>\n                                ");
				__builder.OpenElement(69, "div");
				__builder.AddAttribute(70, "class", "mu-aspects");
				AspectDef[] aspects = Aspects;
				foreach (AspectDef a in aspects)
				{
					__builder.OpenElement(71, "button");
					__builder.AddAttribute(72, "type", "button");
					__builder.AddAttribute(73, "class", "mu-aspect " + ((slots[slot].Aspect == a.Name) ? "is-on" : ""));
					__builder.AddAttribute(74, "style", "--asp:" + a.Color);
					__builder.AddAttribute(75, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetAspect(slot, a.Name)));
					__builder.AddContent(76, a.Name);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(77, "section");
			__builder.AddAttribute(78, "class", "mu-side mu-side--villain");
			__builder.AddMarkupContent(79, "<div class=\"mu-side__k\">Villain</div>\n                        ");
			__builder.OpenElement(80, "label");
			__builder.AddAttribute(81, "class", "mu-field");
			__builder.AddMarkupContent(82, "<span>Scenario</span>\n                            ");
			__builder.OpenElement(83, "select");
			__builder.AddAttribute(84, "value", BindConverter.FormatValue(villainId));
			__builder.AddAttribute(85, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
			{
				villainId = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)VillainChanged);
			}, villainId), villainId));
			__builder.SetUpdatesAttributeName("value");
			foreach (CardLibraryEntryDto item2 in index.Villains.OrderBy((CardLibraryEntryDto v) => v.Name))
			{
				__builder.OpenElement(86, "option");
				__builder.AddAttribute(87, "value", item2.Id);
				__builder.AddContent(88, item2.Name);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(89, "\n                        ");
			__builder.OpenElement(90, "label");
			__builder.AddAttribute(91, "class", "mu-field");
			__builder.AddMarkupContent(92, "<span>Difficulty</span>\n                            ");
			__builder.OpenElement(93, "select");
			__builder.AddAttribute(94, "value", BindConverter.FormatValue(difficulty));
			__builder.AddAttribute(95, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
			{
				difficulty = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)Redraw);
			}, difficulty), difficulty));
			__builder.SetUpdatesAttributeName("value");
			string[] difficulties = Difficulties;
			foreach (string text in difficulties)
			{
				__builder.OpenElement(96, "option");
				__builder.AddAttribute(97, "value", text);
				__builder.AddContent(98, text);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(99, "\n                        ");
			__builder.OpenElement(100, "div");
			__builder.AddAttribute(101, "class", "mu-field");
			__builder.OpenElement(102, "span");
			__builder.AddContent(103, "Modular sets ");
			__builder.OpenElement(104, "span");
			__builder.AddAttribute(105, "class", "t-ink-3");
			__builder.AddContent(106, "(");
			__builder.AddContent(107, selectedModules.Count);
			__builder.AddContent(108, " of 4)");
			__builder.CloseElement();
			__builder.CloseElement();
			if (selectedModules.Count > 0)
			{
				__builder.OpenElement(109, "div");
				__builder.AddAttribute(110, "class", "mu-chips");
				foreach (string id in selectedModules)
				{
					__builder.OpenElement(111, "button");
					__builder.AddAttribute(112, "type", "button");
					__builder.AddAttribute(113, "class", "mu-chip");
					__builder.AddAttribute(114, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleModule(id)));
					__builder.AddAttribute(115, "title", "Remove");
					__builder.AddContent(116, ModuleName(id));
					__builder.AddContent(117, " ");
					__builder.AddMarkupContent(118, "<span aria-hidden=\"true\">&times;</span>");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.OpenElement(119, "input");
			__builder.AddAttribute(120, "type", "search");
			__builder.AddAttribute(121, "class", "mu-filter");
			__builder.AddAttribute(122, "placeholder", "Find a set");
			__builder.AddAttribute(123, "value", BindConverter.FormatValue(moduleFilter));
			__builder.AddAttribute(124, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				moduleFilter = __value;
			}, moduleFilter));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(125, "\n                            ");
			__builder.OpenElement(126, "div");
			__builder.AddAttribute(127, "class", "mu-mods");
			foreach (SimpleModule m in FilteredModules)
			{
				bool flag = selectedModules.Contains(m.Id);
				__builder.OpenElement(128, "label");
				__builder.AddAttribute(129, "class", "mu-mod " + (flag ? "is-on" : ""));
				__builder.OpenElement(130, "input");
				__builder.AddAttribute(131, "type", "checkbox");
				__builder.AddAttribute(132, "checked", flag);
				__builder.AddAttribute(133, "disabled", !flag && selectedModules.Count >= 4);
				__builder.AddAttribute(134, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () => ToggleModule(m.Id)));
				__builder.CloseElement();
				__builder.AddMarkupContent(135, "\n                                        ");
				__builder.OpenElement(136, "span");
				__builder.AddContent(137, m.Name);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(138, "\n\n                ");
			__builder.OpenElement(139, "div");
			__builder.AddAttribute(140, "class", "mu-stage");
			__builder.OpenElement(141, "div");
			__builder.AddAttribute(142, "class", "mu-preview " + (rendering ? "is-busy" : ""));
			__builder.AddMarkupContent(143, "<canvas id=\"mu-canvas\" width=\"2560\" height=\"1440\" aria-label=\"Matchup preview\"></canvas>");
			__builder.CloseElement();
			__builder.AddMarkupContent(144, "\n                    ");
			__builder.OpenElement(145, "div");
			__builder.AddAttribute(146, "class", "mu-actions");
			__builder.OpenComponent<Button>(147);
			__builder.AddComponentParameter(148, "Weight", "primary");
			__builder.AddComponentParameter(149, "Size", "lg");
			__builder.AddComponentParameter(150, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Download)));
			__builder.AddComponentParameter(151, "Class", "mu-bolt-btn");
			__builder.AddAttribute(152, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(153, "Download PNG");
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(154, "\n                        ");
			__builder.OpenComponent<Button>(155);
			__builder.AddComponentParameter(156, "Weight", "standard");
			__builder.AddComponentParameter(157, "Size", "lg");
			__builder.AddComponentParameter(158, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Copy)));
			__builder.AddAttribute(159, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(160, copied ? "Copied" : "Copy image");
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(161, "\n                        ");
			__builder.AddMarkupContent(162, "<span class=\"mu-note\">2560&times;1440 - the art is the app's card images; cards without one on file show face down.</span>");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private string ModuleName(string id)
	{
		return OfficialCatalog.Modules.FirstOrDefault((SimpleModule m) => m.Id == id)?.Name ?? id;
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			index = await Http.GetFromJsonAsync<CardLibraryIndexDto>("api/library");
		}
		catch
		{
			index = new CardLibraryIndexDto();
		}
		if (index != null)
		{
			slots.Add(NewSlot(0));
			villainId = index.Villains.FirstOrDefault((CardLibraryEntryDto v) => v.Id == "red-skull")?.Id ?? index.Villains.FirstOrDefault()?.Id ?? "";
			DefaultModules();
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (ready || index == null)
		{
			return;
		}
		ready = true;
		await LoadVillainStages();
		foreach (string selectedModule in selectedModules)
		{
			await LoadSetShape(selectedModule);
		}
		foreach (HeroSlot slot in slots)
		{
			await LoadHeroArt(slot.Name);
		}
		await Redraw();
	}

	private HeroSlot NewSlot(int i)
	{
		HashSet<string> taken = slots.Select((HeroSlot s) => s.Name).ToHashSet();
		string name = DefaultTable.Skip(i).Concat(DefaultTable).FirstOrDefault((string n) => !taken.Contains(n) && index.Heroes.Any((CardLibraryEntryDto h) => h.Name == n)) ?? index.Heroes.Select((CardLibraryEntryDto h) => h.Name).FirstOrDefault((string n) => !taken.Contains(n)) ?? "";
		return new HeroSlot
		{
			Name = name,
			Aspect = DefaultAspects[i % DefaultAspects.Length]
		};
	}

	private async Task PlayersChanged()
	{
		while (slots.Count < players)
		{
			slots.Add(NewSlot(slots.Count));
		}
		while (slots.Count > players)
		{
			slots.RemoveAt(slots.Count - 1);
		}
		foreach (HeroSlot slot in slots)
		{
			await LoadHeroArt(slot.Name);
		}
		await Redraw();
	}

	private void DefaultModules()
	{
		selectedModules.Clear();
		SimpleVillain simpleVillain = OfficialCatalog.Villains.FirstOrDefault((SimpleVillain v) => v.Id == villainId);
		if (simpleVillain == null)
		{
			return;
		}
		foreach (string id in simpleVillain.DefaultModules.Concat(simpleVillain.PreselectedModules))
		{
			if (!selectedModules.Contains(id) && selectedModules.Count < 4 && OfficialCatalog.Modules.Any((SimpleModule m) => m.Id == id))
			{
				selectedModules.Add(id);
			}
		}
	}

	private async Task LoadHeroArt(string name)
	{
		if (string.IsNullOrEmpty(name) || heroArt.ContainsKey(name))
		{
			return;
		}
		string art = index?.Heroes.FirstOrDefault((CardLibraryEntryDto h) => h.Name == name)?.ImageUrl;
		try
		{
			CardLibraryCardDto cardLibraryCardDto = (await Http.GetFromJsonAsync<CardLibraryDetailDto>("api/library/hero?name=" + Uri.EscapeDataString(name)))?.Sections.FirstOrDefault()?.Cards.FirstOrDefault((CardLibraryCardDto c) => !string.IsNullOrEmpty(c.ImageUrl));
			if (cardLibraryCardDto != null)
			{
				art = cardLibraryCardDto.ImageUrl;
			}
		}
		catch
		{
		}
		heroArt[name] = art;
	}

	private async Task HeroChanged(int slot, string name)
	{
		slots[slot].Name = name;
		await LoadHeroArt(name);
		await Redraw();
	}

	private async Task SetAspect(int slot, string name)
	{
		slots[slot].Aspect = name;
		await Redraw();
	}

	private async Task VillainChanged()
	{
		DefaultModules();
		await LoadVillainStages();
		foreach (string selectedModule in selectedModules)
		{
			await LoadSetShape(selectedModule);
		}
		await Redraw();
	}

	private async Task LoadVillainStages()
	{
		if (string.IsNullOrEmpty(villainId) || villainStages.ContainsKey(villainId))
		{
			return;
		}
		List<string?> stages = new List<string>();
		try
		{
			CardLibraryDetailDto cardLibraryDetailDto = await Http.GetFromJsonAsync<CardLibraryDetailDto>("api/library/villain/" + Uri.EscapeDataString(villainId));
			CardLibrarySectionDto cardLibrarySectionDto = cardLibraryDetailDto?.Sections.FirstOrDefault((CardLibrarySectionDto s) => s.Title == "Villain") ?? cardLibraryDetailDto?.Sections.FirstOrDefault();
			if (cardLibrarySectionDto != null)
			{
				stages = (from c in cardLibrarySectionDto.Cards
					where !string.IsNullOrEmpty(c.ImageUrl)
					select c.ImageUrl).ToList();
			}
		}
		catch
		{
		}
		villainStages[villainId] = stages;
	}

	private string? VillainStageArt(CardLibraryEntryDto? villain)
	{
		if (!villainStages.TryGetValue(villainId, out List<string> value) || value.Count == 0)
		{
			return villain?.ImageUrl;
		}
		if (!difficulty.StartsWith("Expert", StringComparison.OrdinalIgnoreCase) || value.Count <= 1)
		{
			return value[0];
		}
		return value[1];
	}

	private async Task ToggleModule(string id)
	{
		if (!selectedModules.Remove(id))
		{
			if (selectedModules.Count >= 4)
			{
				return;
			}
			selectedModules.Add(id);
			await LoadSetShape(id);
		}
		await Redraw();
	}

	private async Task LoadSetShape(string id)
	{
		if (setWide.ContainsKey(id))
		{
			return;
		}
		bool wide = false;
		try
		{
			wide = CardShape.IsWide(((await Http.GetFromJsonAsync<CardLibraryDetailDto>("api/library/set/" + Uri.EscapeDataString(id)))?.Sections.SelectMany((CardLibrarySectionDto s) => s.Cards).FirstOrDefault((CardLibraryCardDto c) => !string.IsNullOrEmpty(c.ImageUrl)))?.Type);
		}
		catch
		{
		}
		setWide[id] = wide;
	}

	private object HeroSpec(HeroSlot slot)
	{
		AspectDef aspectDef = Aspects.First((AspectDef x) => x.Name == slot.Aspect);
		string value;
		return new
		{
			name = slot.Name,
			art = (heroArt.TryGetValue(slot.Name, out value) ? value : index?.Heroes.FirstOrDefault((CardLibraryEntryDto h) => h.Name == slot.Name)?.ImageUrl),
			aspect = ((slot.Aspect == "Basic") ? null : new
			{
				name = aspectDef.Name,
				color = aspectDef.Color
			})
		};
	}

	private async Task Redraw()
	{
		if (index == null || !ready || slots.Count == 0)
		{
			return;
		}
		rendering = true;
		copied = false;
		CardLibraryEntryDto cardLibraryEntryDto = index.Villains.FirstOrDefault((CardLibraryEntryDto v) => v.Id == villainId);
		var anon = new
		{
			hero = HeroSpec(slots[0]),
			others = slots.Skip(1).Select(HeroSpec).ToList(),
			villain = new
			{
				name = (cardLibraryEntryDto?.Name ?? ""),
				art = VillainStageArt(cardLibraryEntryDto)
			},
			difficulty = difficulty,
			players = players,
			caption = caption,
			modules = selectedModules.Select((string id) => new
			{
				name = ModuleName(id),
				art = index.Sets.FirstOrDefault((CardLibraryEntryDto s) => s.Id == id)?.ImageUrl,
				wide = (setWide.TryGetValue(id, out var value) & value)
			}).ToList(),
			scale = 2
		};
		try
		{
			await JS.InvokeVoidAsync("mcMatchup.render", "mu-canvas", anon);
		}
		catch
		{
		}
		rendering = false;
	}

	private async Task Download()
	{
		string text = $"{Slug(slots[0].Name)}-{Slug(slots[0].Aspect)}-vs-{Slug(villainId)}-{Slug(difficulty)}.png";
		await JS.InvokeVoidAsync("mcMatchup.download", "mu-canvas", text);
	}

	private async Task Copy()
	{
		try
		{
			copied = await JSRuntimeExtensions.InvokeAsync<bool>(JS, "mcMatchup.copy", new object[1] { "mu-canvas" });
		}
		catch
		{
			copied = false;
		}
	}

	private static string Slug(string s)
	{
		return new string((from c in s.ToLowerInvariant()
			select (!char.IsLetterOrDigit(c)) ? '-' : c).ToArray()).Trim('-');
	}
}
