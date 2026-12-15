using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public static class AccountSettings
{
	public const int MaxJsonLength = 65536;

	public static readonly string[] Keys = new string[29]
	{
		"soundEnabled", "soundVolume", "gameVolume", "animationsEnabled", "mc-motion", "mc-beat-pace", "mc-ui", "mc-theme", "mc-mat", "mc-cards",
		"mc-card-lang", "mc-arena", "mc_table_mode", "mc-pile-view", "mc-home-hidden", "mc-show-custom", "mc-hero-picks", "accessibilitySettings", "handOverlaysEnabled", "hoverPreviewEnabled",
		"autoResolveEncounterCards", "askBeforeGameEnd", "mc-response-prefs", "mc.followActive", "mc-table-notices", "mc.watch.listMyGames", "deckbuilder.environment", "mc-labs", "mc-saved-scenarios"
	};

	private static readonly HashSet<string> KeySet = new HashSet<string>(Keys, StringComparer.Ordinal);

	public static bool IsSynced(string key)
	{
		return KeySet.Contains(key);
	}
}
