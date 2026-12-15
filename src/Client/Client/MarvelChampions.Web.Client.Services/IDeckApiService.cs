using System.Collections.Generic;
using System.Threading.Tasks;

namespace MarvelChampions.Web.Client.Services;

public interface IDeckApiService
{
	Task<List<SavedDeckDto>> GetDecksAsync();

	Task<SavedDeckDto?> GetDeckAsync(long deckId);

	Task<SavedDeckDto?> CreateDeckAsync(CreateDeckRequest request);

	Task<SavedDeckDto?> UpdateDeckAsync(long deckId, UpdateDeckRequest request);

	Task<bool> DeleteDeckAsync(long deckId);

	Task<ImportedDeckDto?> ImportFromMarvelCdbAsync(string deckIdOrUrl);
}
