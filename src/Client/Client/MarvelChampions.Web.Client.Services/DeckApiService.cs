using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace MarvelChampions.Web.Client.Services;

public class DeckApiService : IDeckApiService
{
	private readonly HttpClient _httpClient;

	private readonly IToastService _toastService;

	public DeckApiService(HttpClient httpClient, IToastService toastService)
	{
		_httpClient = httpClient;
		_toastService = toastService;
	}

	public async Task<List<SavedDeckDto>> GetDecksAsync()
	{
		try
		{
			return (await _httpClient.GetFromJsonAsync<List<SavedDeckDto>>("api/decks")) ?? new List<SavedDeckDto>();
		}
		catch (HttpRequestException)
		{
			_toastService.ShowError("Unable to connect to server.", "Connection Error");
			return new List<SavedDeckDto>();
		}
		catch
		{
			return new List<SavedDeckDto>();
		}
	}

	public async Task<SavedDeckDto?> GetDeckAsync(long deckId)
	{
		try
		{
			return await _httpClient.GetFromJsonAsync<SavedDeckDto>($"api/decks/{deckId}");
		}
		catch
		{
			return null;
		}
	}

	public async Task<SavedDeckDto?> CreateDeckAsync(CreateDeckRequest request)
	{
		_ = 2;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsJsonAsync("api/decks", request);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				_toastService.ShowSuccess("Deck '" + request.Name + "' saved successfully!");
				return await httpResponseMessage.Content.ReadFromJsonAsync<SavedDeckDto>();
			}
			string message = await httpResponseMessage.Content.ReadAsStringAsync();
			_toastService.ShowError(message, "Save Failed");
			return null;
		}
		catch (HttpRequestException)
		{
			_toastService.ShowError("Unable to connect to server.", "Connection Error");
			return null;
		}
		catch (Exception ex2)
		{
			_toastService.ShowError(ex2.Message, "Error");
			return null;
		}
	}

	public async Task<SavedDeckDto?> UpdateDeckAsync(long deckId, UpdateDeckRequest request)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.PutAsJsonAsync($"api/decks/{deckId}", request);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				_toastService.ShowSuccess("Deck updated successfully!");
				return await httpResponseMessage.Content.ReadFromJsonAsync<SavedDeckDto>();
			}
			_toastService.ShowError("Failed to update deck.", "Update Failed");
			return null;
		}
		catch
		{
			return null;
		}
	}

	public async Task<bool> DeleteDeckAsync(long deckId)
	{
		try
		{
			if ((await _httpClient.DeleteAsync($"api/decks/{deckId}")).IsSuccessStatusCode)
			{
				_toastService.ShowSuccess("Deck deleted.");
				return true;
			}
			return false;
		}
		catch
		{
			return false;
		}
	}

	public async Task<ImportedDeckDto?> ImportFromMarvelCdbAsync(string deckIdOrUrl)
	{
		_ = 2;
		try
		{
			if (!MarvelCdbDeckInput.TryExtractDeckId(deckIdOrUrl, out var deckId))
			{
				_toastService.ShowError("Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).", "Import Failed");
				return null;
			}
			string deckId2 = deckId.ToString();
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsJsonAsync("api/decks/import", new
			{
				DeckId = deckId2
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				ImportedDeckDto importedDeckDto = await httpResponseMessage.Content.ReadFromJsonAsync<ImportedDeckDto>();
				if (importedDeckDto != null)
				{
					_toastService.ShowSuccess("Imported '" + importedDeckDto.Name + "' successfully!");
				}
				return importedDeckDto;
			}
			string text = await httpResponseMessage.Content.ReadAsStringAsync();
			_toastService.ShowError(string.IsNullOrEmpty(text) ? "Failed to import deck." : text, "Import Failed");
			return null;
		}
		catch (HttpRequestException)
		{
			_toastService.ShowError("Unable to connect to server.", "Connection Error");
			return null;
		}
		catch (Exception ex2)
		{
			_toastService.ShowError(ex2.Message, "Import Error");
			return null;
		}
	}

	private string? ExtractDeckId(string input)
	{
		if (!MarvelCdbDeckInput.TryExtractDeckId(input, out var deckId))
		{
			return null;
		}
		return deckId.ToString();
	}
}
