using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;

namespace MarvelChampions.Web.Client.Services;

public class CardDataApiService : ICardDataApiService
{
	private readonly HttpClient _httpClient;

	private List<HeroInfoDto>? _cachedHeroes;

	private List<VillainInfoDto>? _cachedVillains;

	private List<ModuleInfoDto>? _cachedModules;

	private List<CardPoolItemDto>? _cachedCardPool;

	public CardDataApiService(HttpClient httpClient)
	{
		_httpClient = httpClient;
	}

	public async Task<List<HeroInfoDto>> GetHeroesAsync()
	{
		if (_cachedHeroes != null)
		{
			return _cachedHeroes;
		}
		try
		{
			_cachedHeroes = await _httpClient.GetFromJsonAsync<List<HeroInfoDto>>("api/cards/heroes");
			return _cachedHeroes ?? new List<HeroInfoDto>();
		}
		catch
		{
			return new List<HeroInfoDto>();
		}
	}

	public async Task<List<VillainInfoDto>> GetVillainsAsync()
	{
		if (_cachedVillains != null)
		{
			return _cachedVillains;
		}
		try
		{
			_cachedVillains = await _httpClient.GetFromJsonAsync<List<VillainInfoDto>>("api/cards/villains");
			return _cachedVillains ?? new List<VillainInfoDto>();
		}
		catch
		{
			return new List<VillainInfoDto>();
		}
	}

	public async Task<List<ModuleInfoDto>> GetModulesAsync()
	{
		if (_cachedModules != null)
		{
			return _cachedModules;
		}
		try
		{
			_cachedModules = await _httpClient.GetFromJsonAsync<List<ModuleInfoDto>>("api/cards/modules");
			return _cachedModules ?? new List<ModuleInfoDto>();
		}
		catch
		{
			return new List<ModuleInfoDto>();
		}
	}

	public async Task<HeroInfoDto?> GetHeroAsync(string heroId)
	{
		try
		{
			return await _httpClient.GetFromJsonAsync<HeroInfoDto>("api/cards/heroes/" + heroId);
		}
		catch
		{
			return null;
		}
	}

	public async Task<VillainInfoDto?> GetVillainAsync(string villainId)
	{
		try
		{
			return await _httpClient.GetFromJsonAsync<VillainInfoDto>("api/cards/villains/" + villainId);
		}
		catch
		{
			return null;
		}
	}

	public async Task<List<CardPoolItemDto>> GetCardPoolAsync()
	{
		if (_cachedCardPool != null)
		{
			return _cachedCardPool;
		}
		try
		{
			_cachedCardPool = await _httpClient.GetFromJsonAsync<List<CardPoolItemDto>>("api/cards/cardpool");
			return _cachedCardPool ?? new List<CardPoolItemDto>();
		}
		catch
		{
			return new List<CardPoolItemDto>();
		}
	}

	public async Task<List<CardPoolItemDto>> GetCardsByAspectAsync(string aspect)
	{
		if (_cachedCardPool != null)
		{
			return _cachedCardPool.Where((CardPoolItemDto c) => c.Aspect.Equals(aspect, StringComparison.OrdinalIgnoreCase) || c.Aspect.Equals("Basic", StringComparison.OrdinalIgnoreCase)).ToList();
		}
		try
		{
			return (await _httpClient.GetFromJsonAsync<List<CardPoolItemDto>>("api/cards/cardpool/" + aspect)) ?? new List<CardPoolItemDto>();
		}
		catch
		{
			return new List<CardPoolItemDto>();
		}
	}
}
