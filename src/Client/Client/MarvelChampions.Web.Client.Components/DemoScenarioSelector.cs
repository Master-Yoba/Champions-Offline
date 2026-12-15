using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components;

public class DemoScenarioSelector : ComponentBase
{
	[Parameter]
	public EventCallback<DemoScenario> OnScenarioSelected { get; set; }

	[Parameter]
	public bool ShowCustomButton { get; set; } = true;

	private List<DemoScenario> Scenarios { get; set; } = new List<DemoScenario>();

	private DemoScenario? SelectedScenario { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private DemoScenarioService DemoService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "demo-selector-container");
		__builder.AddMarkupContent(2, "<h3 class=\"demo-header\">\ud83c\udfae Demo Scenarios</h3>\n    ");
		__builder.AddMarkupContent(3, "<p class=\"demo-subtitle\">Pre-configured scenarios perfect for demonstrations</p>\n    \n    ");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "scenario-grid");
		foreach (DemoScenario scenario in Scenarios)
		{
			__builder.OpenElement(6, "div");
			__builder.AddAttribute(7, "class", "scenario-card " + ((SelectedScenario?.Id == scenario.Id) ? "selected" : ""));
			__builder.AddAttribute(8, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SelectScenario(scenario);
			}));
			__builder.OpenElement(9, "div");
			__builder.AddAttribute(10, "class", "scenario-header");
			__builder.OpenElement(11, "h4");
			__builder.AddAttribute(12, "class", "scenario-name");
			__builder.AddContent(13, scenario.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(14, "\n                    ");
			__builder.OpenElement(15, "div");
			__builder.AddAttribute(16, "class", "difficulty-stars");
			for (int num = 0; num < 5; num++)
			{
				__builder.OpenElement(17, "span");
				__builder.AddAttribute(18, "class", "star " + ((num < scenario.DifficultyRating) ? "filled" : ""));
				__builder.AddMarkupContent(19, "⭐");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(20, "\n                \n                ");
			__builder.OpenElement(21, "p");
			__builder.AddAttribute(22, "class", "scenario-description");
			__builder.AddContent(23, scenario.Description);
			__builder.CloseElement();
			__builder.AddMarkupContent(24, "\n                \n                ");
			__builder.OpenElement(25, "div");
			__builder.AddAttribute(26, "class", "scenario-details");
			__builder.OpenElement(27, "div");
			__builder.AddAttribute(28, "class", "detail-row");
			__builder.AddMarkupContent(29, "<span class=\"detail-icon\">\ud83d\udd70\ufe0f</span>\n                        ");
			__builder.OpenElement(30, "span");
			__builder.AddAttribute(31, "class", "detail-text");
			__builder.AddContent(32, scenario.EstimatedTime);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(33, "\n                    ");
			__builder.OpenElement(34, "div");
			__builder.AddAttribute(35, "class", "detail-row");
			__builder.AddMarkupContent(36, "<span class=\"detail-icon\">\ud83d\udc65</span>\n                        ");
			__builder.OpenElement(37, "span");
			__builder.AddAttribute(38, "class", "detail-text");
			__builder.AddContent(39, scenario.Heroes.Length);
			__builder.AddContent(40, " player");
			__builder.AddContent(41, (scenario.Heroes.Length > 1) ? "s" : "");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(42, "\n                    ");
			__builder.OpenElement(43, "div");
			__builder.AddAttribute(44, "class", "detail-row");
			__builder.AddMarkupContent(45, "<span class=\"detail-icon\">\ud83c\udfaf</span>\n                        ");
			__builder.OpenElement(46, "span");
			__builder.AddAttribute(47, "class", "detail-text");
			__builder.AddContent(48, scenario.RecommendedFor);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(49, "\n                \n                ");
			__builder.OpenElement(50, "div");
			__builder.AddAttribute(51, "class", "scenario-setup");
			__builder.OpenElement(52, "div");
			__builder.AddAttribute(53, "class", "setup-heroes");
			__builder.AddMarkupContent(54, "<strong>Heroes:</strong>");
			HeroSetup[] heroes = scenario.Heroes;
			foreach (HeroSetup heroSetup in heroes)
			{
				__builder.OpenElement(55, "span");
				__builder.AddAttribute(56, "class", "hero-tag " + heroSetup.Aspect);
				__builder.AddContent(57, GetHeroDisplayName(heroSetup.HeroId));
				__builder.AddContent(58, " (");
				__builder.AddContent(59, heroSetup.Aspect);
				__builder.AddContent(60, ")");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(61, "\n                    ");
			__builder.OpenElement(62, "div");
			__builder.AddAttribute(63, "class", "setup-villain");
			__builder.AddMarkupContent(64, "<strong>Villain:</strong> ");
			__builder.AddContent(65, GetVillainDisplayName(scenario.VillainId));
			__builder.AddContent(66, " (");
			__builder.AddContent(67, scenario.Difficulty);
			__builder.AddMarkupContent(68, ")\n                    ");
			__builder.CloseElement();
			if (scenario.Modules.Any())
			{
				__builder.OpenElement(69, "div");
				__builder.AddAttribute(70, "class", "setup-modules");
				__builder.AddMarkupContent(71, "<strong>Modules:</strong> ");
				__builder.AddContent(72, string.Join(", ", scenario.Modules.Select(GetModuleDisplayName)));
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(73, "\n                \n                ");
			__builder.OpenElement(74, "button");
			__builder.AddAttribute(75, "class", "btn btn-primary launch-button");
			__builder.AddAttribute(76, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => LaunchScenario(scenario)));
			__builder.AddEventStopPropagationAttribute(77, "onclick", value: true);
			__builder.AddMarkupContent(78, "\n                    \ud83d\ude80 Launch Scenario\n                ");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (ShowCustomButton)
		{
			__builder.OpenElement(79, "div");
			__builder.AddAttribute(80, "class", "custom-game-section");
			__builder.OpenElement(81, "button");
			__builder.AddAttribute(82, "class", "btn btn-secondary");
			__builder.AddAttribute(83, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CreateCustomGame));
			__builder.AddMarkupContent(84, "\n                \ud83c\udfb2 Create Custom Game\n            ");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(85, "\n\n");
		__builder.AddMarkupContent(86, "<style>\n    .demo-selector-container {\n        padding: 20px;\n        max-width: 1400px;\n        margin: 0 auto;\n    }\n    \n    .demo-header {\n        color: var(--marvel-gold);\n        text-align: center;\n        font-size: 2rem;\n        margin-bottom: 10px;\n    }\n    \n    .demo-subtitle {\n        text-align: center;\n        color: #aaa;\n        margin-bottom: 30px;\n    }\n    \n    .scenario-grid {\n        display: grid;\n        grid-template-columns: repeat(auto-fill, minmax(350px, 1fr));\n        gap: 20px;\n        margin-bottom: 30px;\n    }\n    \n    .scenario-card {\n        background: linear-gradient(135deg, rgba(26, 26, 46, 0.95), rgba(22, 33, 62, 0.95));\n        border: 2px solid rgba(255, 215, 0, 0.3);\n        border-radius: 12px;\n        padding: 20px;\n        cursor: pointer;\n        transition: all 0.3s ease;\n        display: flex;\n        flex-direction: column;\n        gap: 15px;\n    }\n    \n    .scenario-card:hover {\n        border-color: var(--marvel-gold);\n        transform: translateY(-5px);\n        box-shadow: 0 10px 30px rgba(255, 215, 0, 0.2);\n    }\n    \n    .scenario-card.selected {\n        border-color: var(--marvel-red);\n        box-shadow: 0 0 20px rgba(237, 29, 36, 0.4);\n    }\n    \n    .scenario-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n    }\n    \n    .scenario-name {\n        color: var(--marvel-gold);\n        margin: 0;\n        font-size: 1.3rem;\n    }\n    \n    .difficulty-stars {\n        display: flex;\n        gap: 2px;\n    }\n    \n    .star {\n        opacity: 0.3;\n        font-size: 0.9rem;\n    }\n    \n    .star.filled {\n        opacity: 1;\n    }\n    \n    .scenario-description {\n        color: #ddd;\n        margin: 0;\n        font-size: 0.95rem;\n    }\n    \n    .scenario-details {\n        display: flex;\n        flex-direction: column;\n        gap: 5px;\n        padding: 10px;\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 8px;\n    }\n    \n    .detail-row {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n        font-size: 0.9rem;\n    }\n    \n    .detail-icon {\n        width: 20px;\n    }\n    \n    .detail-text {\n        color: #bbb;\n    }\n    \n    .scenario-setup {\n        display: flex;\n        flex-direction: column;\n        gap: 8px;\n        font-size: 0.85rem;\n        padding: 10px;\n        background: rgba(0, 0, 0, 0.2);\n        border-radius: 8px;\n    }\n    \n    .setup-heroes, .setup-villain, .setup-modules {\n        display: flex;\n        flex-wrap: wrap;\n        align-items: center;\n        gap: 5px;\n    }\n    \n    .hero-tag {\n        display: inline-block;\n        padding: 2px 8px;\n        border-radius: 4px;\n        font-size: 0.8rem;\n        font-weight: bold;\n        color: white;\n    }\n    \n    .hero-tag.aggression { background: #ff6b6b; }\n    .hero-tag.justice { background: #ffd43b; color: #333; }\n    .hero-tag.leadership { background: #4dabf7; }\n    .hero-tag.protection { background: #51cf66; }\n    \n    .launch-button {\n        width: 100%;\n        padding: 10px;\n        background: linear-gradient(45deg, var(--marvel-red), var(--marvel-blue));\n        border: 2px solid var(--marvel-gold);\n        color: white;\n        font-weight: bold;\n        border-radius: 8px;\n        cursor: pointer;\n        transition: all 0.3s;\n    }\n    \n    .launch-button:hover {\n        transform: scale(1.05);\n        box-shadow: 0 5px 15px rgba(237, 29, 36, 0.4);\n    }\n    \n    .custom-game-section {\n        text-align: center;\n        margin-top: 30px;\n    }\n    \n    .btn-secondary {\n        padding: 12px 30px;\n        background: rgba(255, 215, 0, 0.1);\n        border: 2px solid var(--marvel-gold);\n        color: var(--marvel-gold);\n        font-weight: bold;\n        border-radius: 8px;\n        cursor: pointer;\n        transition: all 0.3s;\n    }\n    \n    .btn-secondary:hover {\n        background: rgba(255, 215, 0, 0.2);\n        transform: scale(1.05);\n    }\n    \n    @media (max-width: 768px) {\n        .scenario-grid {\n            grid-template-columns: 1fr;\n        }\n    }\n</style>");
	}

	protected override void OnInitialized()
	{
		Scenarios = DemoService.GetDemoScenarios();
	}

	private void SelectScenario(DemoScenario scenario)
	{
		SelectedScenario = scenario;
	}

	private async Task LaunchScenario(DemoScenario scenario)
	{
		if (OnScenarioSelected.HasDelegate)
		{
			await OnScenarioSelected.InvokeAsync(scenario);
			return;
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>
		{
			["scenario"] = scenario.Id,
			["villain"] = scenario.VillainId,
			["difficulty"] = scenario.Difficulty
		};
		if (scenario.Heroes.Length != 0)
		{
			dictionary["hero"] = scenario.Heroes[0].HeroId;
			dictionary["aspect"] = scenario.Heroes[0].Aspect;
			if (scenario.Heroes[0].DeckId.HasValue)
			{
				dictionary["deckId"] = scenario.Heroes[0].DeckId.Value.ToString();
			}
		}
		string text = string.Join("&", dictionary.Select((KeyValuePair<string, string> kvp) => kvp.Key + "=" + Uri.EscapeDataString(kvp.Value)));
		Navigation.NavigateTo("/game?" + text);
	}

	private void CreateCustomGame()
	{
		Navigation.NavigateTo("/");
	}

	private string GetHeroDisplayName(string heroId)
	{
		return heroId switch
		{
			"spider-man" => "Spider-Man",
			"iron-man" => "Iron Man",
			"captain-marvel" => "Captain Marvel",
			"black-panther" => "Black Panther",
			"she-hulk" => "She-Hulk",
			"captain-america" => "Captain America",
			"ghost-spider" => "Ghost-Spider",
			_ => heroId.Replace("-", " ").Replace("_", " "),
		};
	}

	private string GetVillainDisplayName(string villainId)
	{
		return villainId switch
		{
			"rhino" => "Rhino",
			"klaw" => "Klaw",
			"ultron" => "Ultron",
			"green-goblin-mutagen-formula" => "Green Goblin (Mutagen)",
			"green-goblin-risky-business" => "Green Goblin (Risky)",
			_ => villainId.Replace("-", " ").Replace("_", " "),
		};
	}

	private string GetModuleDisplayName(string moduleId)
	{
		return moduleId switch
		{
			"under-attack" => "Under Attack",
			"masters-of-evil" => "Masters of Evil",
			"legions-of-hydra" => "Legions of Hydra",
			"the-doomsday-chair" => "Doomsday Chair",
			"running-interference" => "Running Interference",
			_ => moduleId.Replace("-", " ").Replace("_", " "),
		};
	}
}
