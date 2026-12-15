using System;
using System.Text.RegularExpressions;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public static class PhaseStep
{
	public static string Text(PendingDecisionDto? decision)
	{
		if (decision != null)
		{
			int? encounterRevealIndex = decision.EncounterRevealIndex;
			if (encounterRevealIndex.HasValue)
			{
				int valueOrDefault = encounterRevealIndex.GetValueOrDefault();
				int? encounterRevealTotal = decision.EncounterRevealTotal;
				if (encounterRevealTotal.HasValue)
				{
					int valueOrDefault2 = encounterRevealTotal.GetValueOrDefault();
					return $"Encounter card {valueOrDefault} of {valueOrDefault2}";
				}
			}
		}
		return Text(decision?.VillainPhaseStepType, decision?.Prompt);
	}

	public static string Text(string? stepType, string? fallbackPrompt)
	{
		if (string.IsNullOrWhiteSpace(stepType))
		{
			return string.IsNullOrWhiteSpace(fallbackPrompt) ? "The villain acts" : fallbackPrompt;
		}
		return stepType switch
		{
			"VillainActivates" => "The villain activates",
			"MinionActivates" => "The minions activate",
			"DealEncounterCard" => "Encounter cards are dealt",
			"EncounterCardRevealed" => "Encounter card revealed",
			"PlayerDraws" => "Players draw back up",
			"ReadyAll" => "Everything readies",
			_ => Humanise(stepType),
		};
	}

	private static string Humanise(string token)
	{
		string text = Regex.Replace(token, "(?<!^)([A-Z])", " $1");
		if (text.Length != 0)
		{
			ReadOnlySpan<char> readOnlySpan = new ReadOnlySpan<char>(char.ToUpperInvariant(text[0]));
			string text2 = text;
			return string.Concat(readOnlySpan, text2.Substring(1, text2.Length - 1).ToLowerInvariant());
		}
		return token;
	}
}
