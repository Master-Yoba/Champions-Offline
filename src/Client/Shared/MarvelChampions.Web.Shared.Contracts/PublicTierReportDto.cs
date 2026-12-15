using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class PublicTierReportDto
{
	public int Games { get; set; }

	public DateTime BuiltAtUtc { get; set; }

	public int MinimumGames { get; set; }

	public List<PublicTierListDto> Lists { get; set; } = new List<PublicTierListDto>();
}
