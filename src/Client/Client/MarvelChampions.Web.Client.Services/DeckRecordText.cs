using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public static class DeckRecordText
{
	public readonly record struct Part(string Difficulty, int Wins, int Losses)
	{
		public int Games => Wins + Losses;

		public string Score => $"{Wins}–{Losses}";

		public string Title => $"{Wins} {((Wins == 1) ? "win" : "wins")}, {Losses} {((Losses == 1) ? "loss" : "losses")} on {Difficulty}";

		public override string ToString()
		{
			return Difficulty + " " + Score;
		}
	}

	public static List<Part> Parts(int standardWins, int standardLosses, int expertWins, int expertLosses)
	{
		List<Part> list = new List<Part>(2);
		if (standardWins + standardLosses > 0)
		{
			list.Add(new Part("Standard", standardWins, standardLosses));
		}
		if (expertWins + expertLosses > 0)
		{
			list.Add(new Part("Expert", expertWins, expertLosses));
		}
		return list;
	}

	public static string Line(int standardWins, int standardLosses, int expertWins, int expertLosses)
	{
		return string.Join(" · ", Parts(standardWins, standardLosses, expertWins, expertLosses));
	}
}
