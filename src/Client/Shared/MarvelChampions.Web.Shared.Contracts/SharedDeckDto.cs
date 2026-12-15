using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class SharedDeckDto
{
	public string ShareCode { get; set; } = "";

	public Guid? DeckId { get; set; }

	public string Name { get; set; } = "";

	public string HeroName { get; set; } = "";

	public string Aspect { get; set; } = "";

	public string HeroImageUrl { get; set; } = "";

	public string OwnerName { get; set; } = "";

	public bool IsOwner { get; set; }

	public bool IsPrivate { get; set; }

	public int CountedCards { get; set; }

	public bool IsLegal { get; set; }

	public DateTime ModifiedAt { get; set; }

	public long DeckRef { get; set; }

	public List<IdentityFaceDto> Faces { get; set; } = new List<IdentityFaceDto>();

	public List<SharedDeckCardDto> SignatureCards { get; set; } = new List<SharedDeckCardDto>();

	public List<SharedDeckCardDto> Cards { get; set; } = new List<SharedDeckCardDto>();

	public string Notes { get; set; } = "";

	public List<string> KeyCardIds { get; set; } = new List<string>();

	public bool IsListed { get; set; }

	public bool ShowsOwnerName { get; set; }

	public int LikeCount { get; set; }

	public bool ViewerLiked { get; set; }

	public bool ViewerSaved { get; set; }

	public int CopyCount { get; set; }

	public SharedDeckRecordDto Record { get; set; } = new SharedDeckRecordDto();

	public SharedDeckOriginDto? CopiedFrom { get; set; }

	public string? OwnerSlug { get; set; }

	public List<SharedDeckSummaryDto> MoreFromHero { get; set; } = new List<SharedDeckSummaryDto>();

	public List<DeckChangeDto> Changes { get; set; } = new List<DeckChangeDto>();
}
