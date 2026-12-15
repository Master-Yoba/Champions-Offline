using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;

namespace MarvelChampions.Web.Client.Services;

public interface IDeckBuilderApiService
{
	Task<DeckCatalogDto> GetCatalogAsync(bool endeavor);

	Task<DeckLegalityDto?> ValidateAsync(DeckDraftDto draft, bool endeavor);

	Task<BuilderImportDto> ImportAsync(long deckId);

	Task<List<BuilderPreconDto>> GetPreconsAsync(string heroName);

	Task<List<SavedDraftDto>> GetDecksAsync();

	Task<SavedDraftDto?> SaveAsync(Guid? id, DeckDraftDto draft);

	Task<bool> DeleteAsync(Guid id);

	Task<SavedDraftDto?> SetSharedAsync(Guid id, bool isPublic);

	Task<SharedDeckDto?> GetSharedAsync(string code);

	Task<SharedDeckDto?> GetAdminDeckAsync(Guid id);

	Task<SavedDraftDto?> CopySharedAsync(string code);

	Task<DeckReactionResultDto?> ToggleLikeAsync(string code);

	Task<DeckReactionResultDto?> ToggleSaveAsync(string code);

	Task<SharedDeckDto?> UpdateShowcaseAsync(string code, UpdateShowcaseRequest request);

	Task<SharedDeckDto?> SetVisibilityAsync(Guid id, SetDeckVisibilityRequest request);

	Task<SharedDeckPageDto?> GetShowcaseAsync(string? hero, string? aspect, string sort, string? query, bool saved, int skip);

	Task<SavedDraftDto?> CopyAsync(Guid id);
}
