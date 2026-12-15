using System;
using MarvelChampions.Web.Shared.Contracts;

namespace MarvelChampions.Web.Client.Services;

public class SaveDraftRequest
{
	public Guid? Id { get; set; }

	public DeckDraftDto? Draft { get; set; }
}
