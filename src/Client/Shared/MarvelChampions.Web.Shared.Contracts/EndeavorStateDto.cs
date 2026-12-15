using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorStateDto
{
	public bool HasProfile { get; set; }

	public List<string> StarterHeroChoices { get; set; } = new List<string>();

	public List<EndeavorHeroDto> StarterHeroOptions { get; set; } = new List<EndeavorHeroDto>();

	public List<EndeavorHeroDto> SecondHeroOptions { get; set; } = new List<EndeavorHeroDto>();

	public List<EndeavorHeroDto> RecruitChoiceOptions { get; set; } = new List<EndeavorHeroDto>();

	public string? StarterHero { get; set; }

	public int Wins { get; set; }

	public int Losses { get; set; }

	public int MaxBand { get; set; }

	public int WinsAtMaxBand { get; set; }

	public int WinsForNextBand { get; set; }

	public bool AtMaxBand { get; set; }

	public List<string> UnlockedHeroes { get; set; } = new List<string>();

	public List<EndeavorHeroDto> UnlockedHeroOptions { get; set; } = new List<EndeavorHeroDto>();

	public string? NextHero { get; set; }

	public int WinsUntilNextHero { get; set; }

	public List<EndeavorVillainDto> UnlockedVillains { get; set; } = new List<EndeavorVillainDto>();

	public int TotalVillains { get; set; }

	public string? NextVillain { get; set; }

	public string? NextVillainId { get; set; }

	public int NextVillainMinRating { get; set; }

	public int ScenarioPoolSize { get; set; }

	public int ScenarioPoolTotal { get; set; }

	public int MaxCycle { get; set; }

	public string MaxCycleName { get; set; } = string.Empty;

	public string? NextCycleName { get; set; }

	public int LibraryCardCount { get; set; }

	public int LibraryCardTotal { get; set; }

	public List<EndeavorCardDto> BonusCards { get; set; } = new List<EndeavorCardDto>();

	public List<EndeavorCardDto> LastDrops { get; set; } = new List<EndeavorCardDto>();

	public int PendingRecruitments { get; set; }

	public List<string> RecruitChoices { get; set; } = new List<string>();

	public int RequisitionPoints { get; set; }

	public int WildcardRecruitCost { get; set; }

	public List<string> LadderHeroes { get; set; } = new List<string>();

	public List<EndeavorHeroDto> LadderHeroOptions { get; set; } = new List<EndeavorHeroDto>();

	public int ShopCardCost { get; set; }

	public List<EndeavorCardDto> ShopOffers { get; set; } = new List<EndeavorCardDto>();

	public string? ShopCycleName { get; set; }

	public List<EndeavorMilestoneDto> Milestones { get; set; } = new List<EndeavorMilestoneDto>();

	public List<string> LastMilestones { get; set; } = new List<string>();

	public bool IsClassic { get; set; }

	public bool AllowsCustomHeroes { get; set; }

	public List<EndeavorPoolDto> Pools { get; set; } = new List<EndeavorPoolDto>();

	public string? SalvagePool { get; set; }

	public int DirectBuyCost { get; set; }

	public int RecruitPackCards { get; set; }

	public int CrateCost { get; set; }

	public int CrateSize { get; set; }

	public int OpenPoolCardsLeft { get; set; }

	public List<EndeavorCardDto> CrateCards { get; set; } = new List<EndeavorCardDto>();

	public int VillainProgress { get; set; }

	public int VillainProgressNeeded { get; set; }

	public List<string> RecruitChoiceReasons { get; set; } = new List<string>();
}
