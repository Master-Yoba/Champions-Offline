using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;

namespace MarvelChampions.Web.Client.Services;

public static class TableLauncher
{
	public static async Task<string?> OpenAsync(IGameApiService api, string name, string villainId, List<string> modules, string difficulty, string heroId, string? aspect, long? deckId, string? mainSchemeStage1, string? mainSchemeStage2, int friends, string? endeavorVtChallengeId = null, bool endeavorExpert = false, int endeavorStandardTier = 1, int endeavorExpertTier = 0, int? campaignRunId = null, string? ladderChallengeId = null, int ladderStandardLevel = 1, int ladderExpertLevel = 0, Dictionary<string, int>? deckSlots = null, Action<CreateGameRequest>? opened = null)
	{
		CreateGameRequest request = new CreateGameRequest
		{
			Name = name,
			MaxPlayers = Math.Clamp(1 + friends, 2, 4),
			VillainId = villainId,
			Difficulty = difficulty,
			ModuleIds = modules,
			HeroId = heroId,
			MarvelCdbDeckId = deckId,
			DeckSlots = deckSlots,
			Aspect = aspect,
			MainSchemeStage1 = mainSchemeStage1,
			MainSchemeStage2 = mainSchemeStage2,
			EndeavorVtChallengeId = endeavorVtChallengeId,
			EndeavorExpert = endeavorExpert,
			EndeavorStandardTier = endeavorStandardTier,
			EndeavorExpertTier = endeavorExpertTier,
			CampaignRunId = campaignRunId,
			LadderChallengeId = ladderChallengeId,
			LadderStandardLevel = ladderStandardLevel,
			LadderExpertLevel = ladderExpertLevel
		};
		GameSessionDto gameSessionDto = await api.CreateGameAsync(request);
		if (!string.IsNullOrEmpty(gameSessionDto?.Id))
		{
			opened?.Invoke(request);
		}
		return gameSessionDto?.Id;
	}
}
