using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Shared.Validation;

public class DeckValidator
{
	private const int MinimumDeckSize = 40;

	private const int MaximumDeckSize = 50;

	private const int DefaultMaxCopies = 3;

	private const int UniqueCardMaxCopies = 1;

	public ValidationResult Validate(DeckDto deck, HeroDto? hero)
	{
		ValidationResult validationResult = new ValidationResult
		{
			IsValid = true
		};
		if (hero == null)
		{
			validationResult.AddError("NO_HERO", "A hero must be selected");
		}
		else
		{
			ValidateSignatureCards(deck, hero, validationResult);
		}
		ValidateDeckSize(deck, hero, validationResult);
		ValidateCopyLimits(deck, validationResult);
		ValidateAspectRestrictions(deck, hero, validationResult);
		return validationResult;
	}

	private void ValidateSignatureCards(DeckDto deck, HeroDto hero, ValidationResult result)
	{
		if (hero.SignatureCards == null || !hero.SignatureCards.Any())
		{
			return;
		}
		foreach (CardDto signatureCard in hero.SignatureCards)
		{
			if (!deck.Slots.ContainsKey(signatureCard.CardId))
			{
				result.AddError("MISSING_SIGNATURE", "Missing required signature card: " + signatureCard.Name, signatureCard.CardId);
			}
		}
	}

	private void ValidateDeckSize(DeckDto deck, HeroDto? hero, ValidationResult result)
	{
		HashSet<string> signatureCardIds = hero?.SignatureCards?.Select((CardDto c) => c.CardId).ToHashSet() ?? new HashSet<string>();
		int num = deck.Slots.Where((KeyValuePair<string, int> s) => !signatureCardIds.Contains(s.Key)).Sum((KeyValuePair<string, int> s) => s.Value);
		if (num < 40)
		{
			result.AddError("DECK_TOO_SMALL", $"Deck must contain at least {40} aspect/basic cards. Current: {num}");
		}
		if (num > 50)
		{
			result.AddWarning("DECK_LARGE", $"Deck contains {num} cards, which may reduce consistency", "Consider reducing to 40-45 cards");
		}
	}

	private void ValidateCopyLimits(DeckDto deck, ValidationResult result)
	{
		foreach (KeyValuePair<string, int> slot in deck.Slots)
		{
			CardDto cardDto = deck.Cards.FirstOrDefault((DeckCardDto c) => c.Card.CardId == slot.Key)?.Card;
			if (cardDto != null)
			{
				int num = (cardDto.Unique ? 1 : ((cardDto.MaxPerDeck > 0) ? cardDto.MaxPerDeck : 3));
				if (slot.Value > num)
				{
					result.AddError("EXCEEDS_COPY_LIMIT", $"{cardDto.Name} exceeds maximum copies ({slot.Value}/{num})", slot.Key);
				}
			}
		}
	}

	private void ValidateAspectRestrictions(DeckDto deck, HeroDto? hero, ValidationResult result)
	{
		HashSet<string> signatureCardIds = hero?.SignatureCards?.Select((CardDto c) => c.CardId).ToHashSet() ?? new HashSet<string>();
		List<string> list = (from c in deck.Cards
			where !string.IsNullOrEmpty(c.Card.Aspect) && c.Card.Aspect != "Basic" && !signatureCardIds.Contains(c.Card.CardId)
			select c.Card.Aspect).Distinct().ToList();
		int num = ((!(hero?.Name == "Spider-Woman")) ? 1 : 2);
		if (list.Count > num)
		{
			result.AddError("TOO_MANY_ASPECTS", $"Deck contains {list.Count} aspects ({string.Join(", ", list)}). {hero?.Name ?? "This hero"} can only use {num}");
		}
		deck.Aspects = list;
	}
}
