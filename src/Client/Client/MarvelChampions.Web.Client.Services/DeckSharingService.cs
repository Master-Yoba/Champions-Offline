using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class DeckSharingService
{
	private readonly HttpClient _httpClient;

	private readonly IJSRuntime _jsRuntime;

	private readonly IToastService _toastService;

	private readonly IDeckApiService _deckApiService;

	private List<SharedDeck> _publicDecks = new List<SharedDeck>();

	private List<SharedDeck> _mySharedDecks = new List<SharedDeck>();

	private List<SharedDeck> _favoriteDecks = new List<SharedDeck>();

	private Dictionary<string, DeckRating> _myRatings = new Dictionary<string, DeckRating>();

	private Dictionary<string, List<DeckComment>> _deckComments = new Dictionary<string, List<DeckComment>>();

	public event Action? OnDecksUpdated;

	public event Action<string>? OnDeckRated;

	public event Action<string>? OnCommentAdded;

	public DeckSharingService(HttpClient httpClient, IJSRuntime jsRuntime, IToastService toastService, IDeckApiService deckApiService)
	{
		_httpClient = httpClient;
		_jsRuntime = jsRuntime;
		_toastService = toastService;
		_deckApiService = deckApiService;
	}

	public async Task InitializeAsync(string userId)
	{
		await LoadPublicDecks();
		await LoadMySharedDecks(userId);
		await LoadFavoriteDecks(userId);
		await LoadMyRatings(userId);
	}

	public async Task<SharedDeck?> ShareDeckAsync(DeckShareRequest request)
	{
		_ = 2;
		try
		{
			if (string.IsNullOrEmpty(request.DeckId) && request.DeckList == null)
			{
				_toastService.ShowError("No deck provided to share", "Error");
				return null;
			}
			SharedDeck value = new SharedDeck
			{
				Id = Guid.NewGuid().ToString(),
				DeckId = request.DeckId,
				Name = request.Name,
				Description = request.Description,
				HeroName = request.HeroName,
				AspectName = request.AspectName,
				AuthorId = request.AuthorId,
				AuthorName = request.AuthorName,
				DeckList = request.DeckList,
				Tags = request.Tags,
				Difficulty = request.Difficulty,
				IsPublic = request.IsPublic,
				CreatedAt = DateTime.UtcNow,
				UpdatedAt = DateTime.UtcNow,
				Version = 1,
				Statistics = new DeckStatistics()
			};
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsJsonAsync("api/decks/share", value);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				SharedDeck created = await httpResponseMessage.Content.ReadFromJsonAsync<SharedDeck>();
				if (created != null)
				{
					_mySharedDecks.Add(created);
					if (created.IsPublic)
					{
						_publicDecks.Insert(0, created);
					}
					OnDecksUpdated?.Invoke();
					_toastService.ShowSuccess("Deck '" + created.Name + "' shared successfully!", "Deck Shared");
					string text = $"{JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "eval", new object[1] { "window.location.origin" })}/deck/{created.Id}";
					await _jsRuntime.InvokeVoidAsync("navigator.clipboard.writeText", text);
					_toastService.ShowInfo("Share link copied to clipboard!", "Link Copied");
					return created;
				}
			}
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Failed to share deck: " + ex.Message, "Error");
		}
		return null;
	}

	public async Task<bool> UpdateSharedDeckAsync(string deckId, DeckUpdateRequest update)
	{
		_ = 1;
		try
		{
			if ((await _httpClient.PutAsJsonAsync("api/decks/share/" + deckId, update)).IsSuccessStatusCode)
			{
				await RefreshDeck(deckId);
				_toastService.ShowSuccess("Deck updated successfully!", "Updated");
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	public async Task<bool> DeleteSharedDeckAsync(string deckId)
	{
		try
		{
			if ((await _httpClient.DeleteAsync("api/decks/share/" + deckId)).IsSuccessStatusCode)
			{
				_mySharedDecks.RemoveAll((SharedDeck d) => d.Id == deckId);
				_publicDecks.RemoveAll((SharedDeck d) => d.Id == deckId);
				_favoriteDecks.RemoveAll((SharedDeck d) => d.Id == deckId);
				OnDecksUpdated?.Invoke();
				_toastService.ShowSuccess("Deck deleted successfully!", "Deleted");
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	public async Task<SharedDeck?> GetDeckAsync(string deckId)
	{
		try
		{
			SharedDeck sharedDeck = _publicDecks.FirstOrDefault((SharedDeck d) => d.Id == deckId) ?? _mySharedDecks.FirstOrDefault((SharedDeck d) => d.Id == deckId) ?? _favoriteDecks.FirstOrDefault((SharedDeck d) => d.Id == deckId);
			if (sharedDeck != null && (DateTime.UtcNow - sharedDeck.LastFetched).TotalMinutes < 5.0)
			{
				return sharedDeck;
			}
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/decks/share/" + deckId);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				SharedDeck deck = await httpResponseMessage.Content.ReadFromJsonAsync<SharedDeck>();
				if (deck != null)
				{
					deck.LastFetched = DateTime.UtcNow;
					deck.Statistics.Views++;
					await LoadDeckComments(deckId);
					return deck;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public async Task<bool> RateDeckAsync(string deckId, int rating)
	{
		if (rating < 1 || rating > 5)
		{
			return false;
		}
		try
		{
			DeckRating ratingRequest = new DeckRating
			{
				DeckId = deckId,
				UserId = "current-user",
				Rating = rating,
				RatedAt = DateTime.UtcNow
			};
			if ((await _httpClient.PostAsJsonAsync("api/decks/" + deckId + "/rate", ratingRequest)).IsSuccessStatusCode)
			{
				_myRatings[deckId] = ratingRequest;
				await RefreshDeck(deckId);
				OnDeckRated?.Invoke(deckId);
				_toastService.ShowSuccess("Rating submitted!", "Rated");
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	public async Task<bool> AddCommentAsync(string deckId, string comment)
	{
		if (string.IsNullOrWhiteSpace(comment))
		{
			return false;
		}
		try
		{
			DeckComment deckComment = new DeckComment
			{
				Id = Guid.NewGuid().ToString(),
				DeckId = deckId,
				UserId = "current-user",
				UserName = "Current User",
				Content = comment,
				PostedAt = DateTime.UtcNow
			};
			if ((await _httpClient.PostAsJsonAsync("api/decks/" + deckId + "/comment", deckComment)).IsSuccessStatusCode)
			{
				if (!_deckComments.ContainsKey(deckId))
				{
					_deckComments[deckId] = new List<DeckComment>();
				}
				_deckComments[deckId].Insert(0, deckComment);
				OnCommentAdded?.Invoke(deckId);
				_toastService.ShowSuccess("Comment added!", "Posted");
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	public async Task<bool> FavoriteDeckAsync(string deckId)
	{
		try
		{
			if ((await _httpClient.PostAsync("api/decks/" + deckId + "/favorite", null)).IsSuccessStatusCode)
			{
				SharedDeck sharedDeck = await GetDeckAsync(deckId);
				if (sharedDeck != null && !_favoriteDecks.Any((SharedDeck d) => d.Id == deckId))
				{
					_favoriteDecks.Add(sharedDeck);
					sharedDeck.Statistics.Favorites++;
					OnDecksUpdated?.Invoke();
					_toastService.ShowSuccess("Deck added to favorites!", "Favorited");
				}
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	public async Task<bool> UnfavoriteDeckAsync(string deckId)
	{
		try
		{
			if ((await _httpClient.DeleteAsync("api/decks/" + deckId + "/favorite")).IsSuccessStatusCode)
			{
				_favoriteDecks.RemoveAll((SharedDeck d) => d.Id == deckId);
				SharedDeck sharedDeck = _publicDecks.FirstOrDefault((SharedDeck d) => d.Id == deckId);
				if (sharedDeck != null)
				{
					sharedDeck.Statistics.Favorites = Math.Max(0, sharedDeck.Statistics.Favorites - 1);
				}
				OnDecksUpdated?.Invoke();
				_toastService.ShowInfo("Deck removed from favorites", "Unfavorited");
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	public async Task<DeckCloneResult?> CloneDeckAsync(string deckId)
	{
		_ = 2;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.PostAsync("api/decks/" + deckId + "/clone", null);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				DeckCloneResult result = await httpResponseMessage.Content.ReadFromJsonAsync<DeckCloneResult>();
				if (result != null)
				{
					_toastService.ShowSuccess("Deck cloned! New deck ID: " + result.NewDeckId, "Cloned");
					SharedDeck sharedDeck = await GetDeckAsync(deckId);
					if (sharedDeck != null)
					{
						sharedDeck.Statistics.Clones++;
					}
					return result;
				}
			}
		}
		catch
		{
		}
		return null;
	}

	public async Task<List<SharedDeck>> SearchDecksAsync(DeckSearchCriteria criteria)
	{
		_ = 1;
		try
		{
			string text = BuildSearchQuery(criteria);
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/decks/search?" + text);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return (await httpResponseMessage.Content.ReadFromJsonAsync<List<SharedDeck>>()) ?? new List<SharedDeck>();
			}
		}
		catch
		{
		}
		return new List<SharedDeck>();
	}

	public List<SharedDeck> GetPublicDecks(DeckSortOption sortBy = DeckSortOption.Newest)
	{
		return SortDecks(_publicDecks, sortBy);
	}

	public List<SharedDeck> GetMySharedDecks()
	{
		return _mySharedDecks.OrderByDescending((SharedDeck d) => d.UpdatedAt).ToList();
	}

	public List<SharedDeck> GetFavoriteDecks()
	{
		return _favoriteDecks.OrderByDescending((SharedDeck d) => d.UpdatedAt).ToList();
	}

	public List<SharedDeck> GetTrendingDecks()
	{
		DateTime cutoff = DateTime.UtcNow.AddDays(-7.0);
		return (from d in _publicDecks
			where d.CreatedAt >= cutoff
			orderby d.Statistics.GetTrendingScore() descending
			select d).Take(10).ToList();
	}

	public List<SharedDeck> GetTopRatedDecks()
	{
		return (from d in _publicDecks
			where d.Statistics.RatingCount >= 5
			orderby d.Statistics.AverageRating descending, d.Statistics.RatingCount descending
			select d).Take(10).ToList();
	}

	public DeckRating? GetMyRating(string deckId)
	{
		if (!_myRatings.ContainsKey(deckId))
		{
			return null;
		}
		return _myRatings[deckId];
	}

	public List<DeckComment> GetDeckComments(string deckId)
	{
		if (!_deckComments.ContainsKey(deckId))
		{
			return new List<DeckComment>();
		}
		return _deckComments[deckId];
	}

	public bool IsFavorite(string deckId)
	{
		return _favoriteDecks.Any((SharedDeck d) => d.Id == deckId);
	}

	public bool IsMyDeck(string deckId)
	{
		return _mySharedDecks.Any((SharedDeck d) => d.Id == deckId);
	}

	private async Task LoadPublicDecks()
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/decks/public?limit=100");
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				_publicDecks = (await httpResponseMessage.Content.ReadFromJsonAsync<List<SharedDeck>>()) ?? new List<SharedDeck>();
				OnDecksUpdated?.Invoke();
			}
		}
		catch
		{
		}
	}

	private async Task LoadMySharedDecks(string userId)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/decks/user/" + userId);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				_mySharedDecks = (await httpResponseMessage.Content.ReadFromJsonAsync<List<SharedDeck>>()) ?? new List<SharedDeck>();
			}
		}
		catch
		{
		}
	}

	private async Task LoadFavoriteDecks(string userId)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/decks/favorites/" + userId);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				_favoriteDecks = (await httpResponseMessage.Content.ReadFromJsonAsync<List<SharedDeck>>()) ?? new List<SharedDeck>();
			}
		}
		catch
		{
		}
	}

	private async Task LoadMyRatings(string userId)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/decks/ratings/" + userId);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				List<DeckRating> source = (await httpResponseMessage.Content.ReadFromJsonAsync<List<DeckRating>>()) ?? new List<DeckRating>();
				_myRatings = source.ToDictionary((DeckRating r) => r.DeckId);
			}
		}
		catch
		{
		}
	}

	private async Task LoadDeckComments(string deckId)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/decks/" + deckId + "/comments");
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				List<DeckComment> value = (await httpResponseMessage.Content.ReadFromJsonAsync<List<DeckComment>>()) ?? new List<DeckComment>();
				_deckComments[deckId] = value;
			}
		}
		catch
		{
		}
	}

	private async Task RefreshDeck(string deckId)
	{
		SharedDeck sharedDeck = await GetDeckAsync(deckId);
		if (sharedDeck != null)
		{
			UpdateDeckInList(_publicDecks, sharedDeck);
			UpdateDeckInList(_mySharedDecks, sharedDeck);
			UpdateDeckInList(_favoriteDecks, sharedDeck);
			OnDecksUpdated?.Invoke();
		}
	}

	private void UpdateDeckInList(List<SharedDeck> list, SharedDeck updatedDeck)
	{
		int num = list.FindIndex((SharedDeck d) => d.Id == updatedDeck.Id);
		if (num >= 0)
		{
			list[num] = updatedDeck;
		}
	}

	private List<SharedDeck> SortDecks(List<SharedDeck> decks, DeckSortOption sortBy)
	{
		return sortBy switch
		{
			DeckSortOption.Newest => decks.OrderByDescending((SharedDeck d) => d.CreatedAt).ToList(),
			DeckSortOption.MostViewed => decks.OrderByDescending((SharedDeck d) => d.Statistics.Views).ToList(),
			DeckSortOption.MostFavorited => decks.OrderByDescending((SharedDeck d) => d.Statistics.Favorites).ToList(),
			DeckSortOption.MostCloned => decks.OrderByDescending((SharedDeck d) => d.Statistics.Clones).ToList(),
			DeckSortOption.HighestRated => decks.OrderByDescending((SharedDeck d) => d.Statistics.AverageRating).ToList(),
			DeckSortOption.Trending => decks.OrderByDescending((SharedDeck d) => d.Statistics.GetTrendingScore()).ToList(),
			_ => decks,
		};
	}

	private string BuildSearchQuery(DeckSearchCriteria criteria)
	{
		List<string> list = new List<string>();
		if (!string.IsNullOrWhiteSpace(criteria.SearchTerm))
		{
			list.Add("q=" + Uri.EscapeDataString(criteria.SearchTerm));
		}
		if (!string.IsNullOrWhiteSpace(criteria.HeroFilter))
		{
			list.Add("hero=" + Uri.EscapeDataString(criteria.HeroFilter));
		}
		if (!string.IsNullOrWhiteSpace(criteria.AspectFilter))
		{
			list.Add("aspect=" + Uri.EscapeDataString(criteria.AspectFilter));
		}
		if (criteria.DifficultyFilter.HasValue)
		{
			list.Add($"difficulty={criteria.DifficultyFilter}");
		}
		if (criteria.MinRating.HasValue)
		{
			list.Add($"minRating={criteria.MinRating}");
		}
		List<string>? tags = criteria.Tags;
		if (tags != null && tags.Any())
		{
			list.Add("tags=" + string.Join(",", criteria.Tags));
		}
		list.Add($"sort={criteria.SortBy}");
		list.Add($"limit={criteria.Limit}");
		list.Add($"offset={criteria.Offset}");
		return string.Join("&", list);
	}
}
