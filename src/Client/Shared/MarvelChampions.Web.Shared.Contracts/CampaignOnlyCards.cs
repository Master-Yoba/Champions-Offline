using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class CampaignOnlyCards
{
	private static readonly (string Box, string[] Codes)[] Sets = new (string, string[])[8]
	{
		("The Rise of Red Skull", new string[12]
		{
			"04155", "04156", "04157", "04158", "04159", "04160", "04161", "04162", "04163", "04164",
			"04165", "04166"
		}),
		("Galaxy's Most Wanted", new string[28]
		{
			"16150", "16151", "16152", "16153", "16154", "16155", "16156", "16157", "16158", "16159",
			"16160", "16161", "16162", "16163", "16164", "16165", "16166", "16167", "16168", "16169",
			"16170", "16171", "16172", "16173", "16174", "16175", "16176", "16177"
		}),
		("The Mad Titan's Shadow", new string[14]
		{
			"21180", "21181", "21182", "21183", "21184", "21185", "21186", "21187", "21188", "21189",
			"21190", "21191", "21192", "21193"
		}),
		("Sinister Motives", new string[16]
		{
			"27174", "27175", "27176", "27177", "27178", "27179", "27180", "27181", "27182", "27183",
			"27184", "27185", "27186", "27187", "27188", "27189"
		}),
		("Mutant Genesis", new string[25]
		{
			"32171", "32172", "32173", "32174", "32175", "32176", "32177", "32178", "32179", "32180",
			"32181", "32182", "32183", "32184", "32185", "32186", "32187", "32188", "32189", "32190",
			"32191", "32192", "32193", "32194", "32195"
		}),
		("NeXt Evolution", new string[14]
		{
			"40190", "40191", "40192", "40193", "40194", "40195", "40196", "40197", "40198", "40199",
			"40200", "40201", "40202", "40203"
		}),
		("Age of Apocalypse", new string[6] { "45171", "45172", "45173", "45174", "45175", "45176" }),
		("Skrull Menace", new string[30]
		{
			"SMC01", "SMC02", "SMC03", "SMC04", "SMC05", "SMC06", "SMC07", "SMC08", "SMC09", "SMC10",
			"SMC11", "SMC12", "SMC13", "SMC14", "SMC15", "SMC16", "SMC17", "SMC18", "SMC19", "SMC20",
			"SMC21", "SMC22", "SMC23", "SMC24", "SMC25", "SMC26", "SOW03", "SOW04", "SOW05", "SOW06"
		})
	};

	private static readonly Dictionary<string, string> BoxByCode = Sets.SelectMany(((string Box, string[] Codes) s) => s.Codes.Select((string code) => (code: code, Box: s.Box))).ToDictionary(((string code, string Box) x) => x.code, ((string code, string Box) x) => x.Box, StringComparer.OrdinalIgnoreCase);

	public static bool IsCampaignOnly(string? cardId)
	{
		return BoxOf(cardId) != null;
	}

	public static string? BoxOf(string? cardId)
	{
		if (string.IsNullOrWhiteSpace(cardId))
		{
			return null;
		}
		string[] array = cardId.Split(',');
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim().TrimEnd(new char[6] { 'a', 'b', 'c', 'A', 'B', 'C' });
			if (text.Length > 0 && BoxByCode.TryGetValue(text, out string value))
			{
				return value;
			}
		}
		return null;
	}
}
