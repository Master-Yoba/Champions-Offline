using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class PublicProfileDto
{
	public string Slug { get; set; } = "";

	public string DisplayName { get; set; } = "";

	public string? Bio { get; set; }

	public DateTime JoinedAt { get; set; }

	public int TotalWins { get; set; }

	public int TotalGames { get; set; }

	public double WinRate { get; set; }

	public int CurrentStreak { get; set; }

	public List<HeroRecordDto> HeroRecords { get; set; } = new List<HeroRecordDto>();

	public List<PersonalBestDto> PersonalBests { get; set; } = new List<PersonalBestDto>();

	public List<RecentGameDto> RecentGames { get; set; } = new List<RecentGameDto>();

	public bool IsPrivate { get; set; }

	public NameplateDto? Nameplate { get; set; }

	public List<NameplateSubjectDto> HeroTiers { get; set; } = new List<NameplateSubjectDto>();

	public List<NameplateSubjectDto> VillainTiers { get; set; } = new List<NameplateSubjectDto>();
}
