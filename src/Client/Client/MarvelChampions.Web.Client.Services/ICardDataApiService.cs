using System.Collections.Generic;
using System.Threading.Tasks;

namespace MarvelChampions.Web.Client.Services;

public interface ICardDataApiService
{
	Task<List<HeroInfoDto>> GetHeroesAsync();

	Task<List<VillainInfoDto>> GetVillainsAsync();

	Task<List<ModuleInfoDto>> GetModulesAsync();

	Task<HeroInfoDto?> GetHeroAsync(string heroId);

	Task<VillainInfoDto?> GetVillainAsync(string villainId);

	Task<List<CardPoolItemDto>> GetCardPoolAsync();

	Task<List<CardPoolItemDto>> GetCardsByAspectAsync(string aspect);
}
