using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;

namespace MarvelChampions.Web.Client.Services;

public class DeckBuilderApiService : IDeckBuilderApiService
{
	private readonly HttpClient _http;

	private DeckCatalogDto? _full;

	public DeckBuilderApiService(HttpClient http)
	{
		_http = http;
	}

	public async Task<DeckCatalogDto> GetCatalogAsync(bool endeavor)
	{
		if (!endeavor && _full != null)
		{
			return _full;
		}
		try
		{
			string requestUri = (endeavor ? "api/deck-builder/catalog/endeavor" : "api/deck-builder/catalog");
			DeckCatalogDto deckCatalogDto = (await _http.GetFromJsonAsync<DeckCatalogDto>(requestUri)) ?? new DeckCatalogDto();
			if (!endeavor)
			{
				_full = deckCatalogDto;
			}
			return deckCatalogDto;
		}
		catch (Exception)
		{
			return new DeckCatalogDto();
		}
	}

	public async Task<DeckLegalityDto?> ValidateAsync(DeckDraftDto draft, bool endeavor)
	{
		_ = 1;
		try
		{
			string requestUri = (endeavor ? "api/deck-builder/validate/endeavor" : "api/deck-builder/validate");
			HttpResponseMessage httpResponseMessage = await _http.PostAsJsonAsync(requestUri, draft);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				return null;
			}
			return await httpResponseMessage.Content.ReadFromJsonAsync<DeckLegalityDto>();
		}
		catch (Exception)
		{
			return null;
		}
	}

	public async Task<List<BuilderPreconDto>> GetPreconsAsync(string heroName)
	{
		try
		{
			return (await _http.GetFromJsonAsync<List<BuilderPreconDto>>("api/deck-builder/precons?hero=" + Uri.EscapeDataString(heroName))) ?? new List<BuilderPreconDto>();
		}
		catch (Exception)
		{
			return new List<BuilderPreconDto>();
		}
	}

	public async Task<BuilderImportDto> ImportAsync(long deckId)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _http.PostAsJsonAsync("api/deck-builder/import", new BuilderImportRequest
			{
				DeckId = deckId
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				return new BuilderImportDto
				{
					Error = "Couldn't reach the deck site. Try again in a moment."
				};
			}
			return (await httpResponseMessage.Content.ReadFromJsonAsync<BuilderImportDto>()) ?? new BuilderImportDto
			{
				Error = "The deck came back empty."
			};
		}
		catch (Exception)
		{
			return new BuilderImportDto
			{
				Error = "Couldn't reach the deck site. Try again in a moment."
			};
		}
	}

	public async Task<List<SavedDraftDto>> GetDecksAsync()
	{
		try
		{
			return (await _http.GetFromJsonAsync<List<SavedDraftDto>>("api/deck-builder/decks")) ?? new List<SavedDraftDto>();
		}
		catch (Exception)
		{
			return new List<SavedDraftDto>();
		}
	}

	public async Task<SavedDraftDto?> SaveAsync(Guid? id, DeckDraftDto draft)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _http.PostAsJsonAsync("api/deck-builder/decks", new SaveDraftRequest
			{
				Id = id,
				Draft = draft
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				return null;
			}
			return await httpResponseMessage.Content.ReadFromJsonAsync<SavedDraftDto>();
		}
		catch (Exception)
		{
			return null;
		}
	}

	public async Task<SavedDraftDto?> SetSharedAsync(Guid id, bool isPublic)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _http.PostAsJsonAsync($"api/deck-builder/decks/{id}/share", new
			{
				IsPublic = isPublic
			});
			return (!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<SavedDraftDto>());
		}
		catch (Exception)
		{
			return null;
		}
	}

	public async Task<SharedDeckDto?> GetAdminDeckAsync(Guid id)
	{
		try
		{
			return await _http.GetFromJsonAsync<SharedDeckDto>($"api/deck-builder/decks/{id}/page");
		}
		catch (Exception)
		{
			return null;
		}
	}

	public async Task<SharedDeckDto?> GetSharedAsync(string code)
	{
		try
		{
			return await _http.GetFromJsonAsync<SharedDeckDto>("api/deck-builder/shared/" + code);
		}
		catch (Exception)
		{
			return null;
		}
	}

	public async Task<SavedDraftDto?> CopySharedAsync(string code)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _http.PostAsJsonAsync("api/deck-builder/shared/" + code + "/copy", new { });
			return (!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<SavedDraftDto>());
		}
		catch (Exception)
		{
			return null;
		}
	}

	public Task<DeckReactionResultDto?> ToggleLikeAsync(string code)
	{
		return ReactAsync(code, "like");
	}

	public Task<DeckReactionResultDto?> ToggleSaveAsync(string code)
	{
		return ReactAsync(code, "save");
	}

	private async Task<DeckReactionResultDto?> ReactAsync(string code, string kind)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _http.PostAsJsonAsync("api/deck-builder/shared/" + Uri.EscapeDataString(code) + "/" + kind, new { });
			return (!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<DeckReactionResultDto>());
		}
		catch (Exception)
		{
			return null;
		}
	}

	public async Task<SharedDeckDto?> SetVisibilityAsync(Guid id, SetDeckVisibilityRequest request)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _http.PutAsJsonAsync($"api/deck-builder/decks/{id}/visibility", request);
			return (!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<SharedDeckDto>());
		}
		catch (Exception)
		{
			return null;
		}
	}

	public async Task<SharedDeckDto?> UpdateShowcaseAsync(string code, UpdateShowcaseRequest request)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _http.PutAsJsonAsync("api/deck-builder/shared/" + Uri.EscapeDataString(code) + "/showcase", request);
			return (!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<SharedDeckDto>());
		}
		catch (Exception)
		{
			return null;
		}
	}

	public async Task<SharedDeckPageDto?> GetShowcaseAsync(string? hero, string? aspect, string sort, string? query, bool saved, int skip)
	{
		List<string> list = new List<string>
		{
			"sort=" + Uri.EscapeDataString(sort),
			$"skip={skip}"
		};
		if (!string.IsNullOrWhiteSpace(hero))
		{
			list.Add("hero=" + Uri.EscapeDataString(hero));
		}
		if (!string.IsNullOrWhiteSpace(aspect))
		{
			list.Add("aspect=" + Uri.EscapeDataString(aspect));
		}
		if (!string.IsNullOrWhiteSpace(query))
		{
			list.Add("q=" + Uri.EscapeDataString(query.Trim()));
		}
		if (saved)
		{
			list.Add("saved=true");
		}
		try
		{
			return await _http.GetFromJsonAsync<SharedDeckPageDto>("api/deck-builder/shared?" + string.Join("&", list));
		}
		catch (Exception)
		{
			return null;
		}
	}

	public async Task<SavedDraftDto?> CopyAsync(Guid id)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _http.PostAsJsonAsync($"api/deck-builder/decks/{id}/copy", new { });
			return (!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<SavedDraftDto>());
		}
		catch (Exception)
		{
			return null;
		}
	}

	public async Task<bool> DeleteAsync(Guid id)
	{
		try
		{
			return (await _http.DeleteAsync($"api/deck-builder/decks/{id}")).IsSuccessStatusCode;
		}
		catch (Exception)
		{
			return false;
		}
	}
}
