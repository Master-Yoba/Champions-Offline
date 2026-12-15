using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class PublicChallengesResponse
{
	public List<ChallengeLinkDto> Challenges { get; set; } = new List<ChallengeLinkDto>();

	public int TotalCount { get; set; }

	public int Page { get; set; }

	public int PageSize { get; set; }

	public int TotalPages { get; set; }
}
