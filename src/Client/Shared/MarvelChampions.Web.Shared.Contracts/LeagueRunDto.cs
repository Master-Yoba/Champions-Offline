using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class LeagueRunDto
{
	public Guid Id { get; set; }

	public Guid RoundId { get; set; }

	public string UserId { get; set; } = "";

	public string DisplayName { get; set; } = "";

	public string GameSessionId { get; set; } = "";

	public int RunNumber { get; set; }

	public string HeroId { get; set; } = "";

	public string Aspect { get; set; } = "";

	public string HeroName { get; set; } = "";

	public string AspectName { get; set; } = "";

	public bool Won { get; set; }

	public int Turns { get; set; }

	public int VillainStage { get; set; }

	public int VillainHpRemaining { get; set; }

	public int MainSchemeStage { get; set; }

	public int ThreatTotal { get; set; }

	public int HeroHpRemaining { get; set; }

	public int MaxHeroHp { get; set; }

	public decimal WinScore { get; set; }

	public decimal VillainScore { get; set; }

	public decimal SchemeScore { get; set; }

	public decimal TurnScore { get; set; }

	public decimal HeroScore { get; set; }

	public decimal XpScore { get; set; }

	public decimal TotalScore { get; set; }

	public DateTime CompletedAt { get; set; }
}
