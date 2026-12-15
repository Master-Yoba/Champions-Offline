using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Shared.Contracts;

public static class GameEnvironments
{
	public const int LimitedMaxExpansions = 3;

	public const int LimitedMaxHeroPacks = 4;

	public static readonly IReadOnlyList<GameProduct> Products = new List<GameProduct>
	{
		new GameProduct("core", "Core Set", ProductKind.Core, "01", 1193, InCurrent: true),
		new GameProduct("gob", "The Green Goblin", ProductKind.ScenarioPack, "02", 2049, InCurrent: false),
		new GameProduct("cap", "Captain America", ProductKind.HeroPack, "03", 3034, InCurrent: false),
		new GameProduct("trors", "The Rise of Red Skull", ProductKind.Expansion, "04", 4200, InCurrent: false),
		new GameProduct("msm", "Ms. Marvel", ProductKind.HeroPack, "05", 5033, InCurrent: false),
		new GameProduct("thor", "Thor", ProductKind.HeroPack, "06", 6034, InCurrent: false),
		new GameProduct("twc", "The Wrecking Crew", ProductKind.ScenarioPack, "07", 7059, InCurrent: false),
		new GameProduct("bkw", "Black Widow", ProductKind.HeroPack, "08", 8033, InCurrent: false),
		new GameProduct("drs", "Doctor Strange", ProductKind.HeroPack, "09", 9039, InCurrent: false),
		new GameProduct("hlk", "Hulk", ProductKind.HeroPack, "10", 10032, InCurrent: false),
		new GameProduct("toafk", "The Once and Future Kang", ProductKind.ScenarioPack, "11", 11051, InCurrent: false),
		new GameProduct("ant", "Ant-Man", ProductKind.HeroPack, "12", 12033, InCurrent: false),
		new GameProduct("wsp", "Wasp", ProductKind.HeroPack, "13", 13034, InCurrent: false),
		new GameProduct("qsv", "Quicksilver", ProductKind.HeroPack, "14", 14032, InCurrent: false),
		new GameProduct("scw", "Scarlet Witch", ProductKind.HeroPack, "15", 15031, InCurrent: false),
		new GameProduct("gmw", "The Galaxy's Most Wanted", ProductKind.Expansion, "16", 16187, InCurrent: false),
		new GameProduct("stld", "Star-Lord", ProductKind.HeroPack, "17", 17030, InCurrent: false),
		new GameProduct("gam", "Gamora", ProductKind.HeroPack, "18", 18031, InCurrent: false),
		new GameProduct("drax", "Drax", ProductKind.HeroPack, "19", 19032, InCurrent: false),
		new GameProduct("vnm", "Venom", ProductKind.HeroPack, "20", 20029, InCurrent: false),
		new GameProduct("mts", "The Mad Titan's Shadow", ProductKind.Expansion, "21", 21193, InCurrent: false),
		new GameProduct("nebu", "Nebula", ProductKind.HeroPack, "22", 22035, InCurrent: false),
		new GameProduct("warm", "War Machine", ProductKind.HeroPack, "23", 23035, InCurrent: false),
		new GameProduct("hood", "The Hood", ProductKind.ScenarioPack, "24", 24070, InCurrent: false),
		new GameProduct("valk", "Valkyrie", ProductKind.HeroPack, "25", 25036, InCurrent: false),
		new GameProduct("vision", "Vision", ProductKind.HeroPack, "26", 26036, InCurrent: false),
		new GameProduct("sm", "Sinister Motives", ProductKind.Expansion, "27", 27191, InCurrent: false),
		new GameProduct("nova", "Nova", ProductKind.HeroPack, "28", 28032, InCurrent: false),
		new GameProduct("ironheart", "Ironheart", ProductKind.HeroPack, "29", 29040, InCurrent: false),
		new GameProduct("spiderham", "Spider-Ham", ProductKind.HeroPack, "30", 30038, InCurrent: false),
		new GameProduct("spdr", "SP//dr", ProductKind.HeroPack, "31", 31037, InCurrent: false),
		new GameProduct("mut_gen", "Mutant Genesis", ProductKind.Expansion, "32", 32195, InCurrent: false),
		new GameProduct("cyclops", "Cyclops", ProductKind.HeroPack, "33", 33035, InCurrent: false),
		new GameProduct("phoenix", "Phoenix", ProductKind.HeroPack, "34", 34035, InCurrent: false),
		new GameProduct("wolv", "Wolverine", ProductKind.HeroPack, "35", 35037, InCurrent: false),
		new GameProduct("storm", "Storm", ProductKind.HeroPack, "36", 36039, InCurrent: false),
		new GameProduct("gambit", "Gambit", ProductKind.HeroPack, "37", 37035, InCurrent: false),
		new GameProduct("rogue", "Rogue", ProductKind.HeroPack, "38", 38035, InCurrent: false),
		new GameProduct("mojo", "MojoMania", ProductKind.ScenarioPack, "39", 39071, InCurrent: false),
		new GameProduct("next_evol", "NeXt Evolution", ProductKind.Expansion, "40", 40204, InCurrent: false),
		new GameProduct("psylocke", "Psylocke", ProductKind.HeroPack, "41", 41033, InCurrent: false),
		new GameProduct("angel", "Angel", ProductKind.HeroPack, "42", 42032, InCurrent: false),
		new GameProduct("x23", "X-23", ProductKind.HeroPack, "43", 43040, InCurrent: false),
		new GameProduct("deadpool", "Deadpool", ProductKind.HeroPack, "44", 44058, InCurrent: false),
		new GameProduct("aoa", "Age of Apocalypse", ProductKind.Expansion, "45", 45186, InCurrent: true),
		new GameProduct("iceman", "Iceman", ProductKind.HeroPack, "46", 46032, InCurrent: true),
		new GameProduct("jubilee", "Jubilee", ProductKind.HeroPack, "47", 47034, InCurrent: true),
		new GameProduct("ncrawler", "Nightcrawler", ProductKind.HeroPack, "48", 48038, InCurrent: true),
		new GameProduct("magneto", "Magneto", ProductKind.HeroPack, "49", 49042, InCurrent: true),
		new GameProduct("aos", "Agents of S.H.I.E.L.D.", ProductKind.Expansion, "50", 50193, InCurrent: true),
		new GameProduct("bp", "Black Panther", ProductKind.HeroPack, "51", 51042, InCurrent: true),
		new GameProduct("silk", "Silk", ProductKind.HeroPack, "52", 52038, InCurrent: true),
		new GameProduct("falcon", "Falcon", ProductKind.HeroPack, "53", 53042, InCurrent: true),
		new GameProduct("winter", "Winter Soldier", ProductKind.HeroPack, "54", 54037, InCurrent: true),
		new GameProduct("tt", "Trickster Takeover", ProductKind.ScenarioPack, "55", 55066, InCurrent: false),
		new GameProduct("cw", "Civil War", ProductKind.Expansion, "56", 56214, InCurrent: true),
		new GameProduct("synthezoid", "Synthezoid Smackdown", ProductKind.ScenarioPack, "57", 57077, InCurrent: false),
		new GameProduct("wonder_man", "Wonder Man", ProductKind.HeroPack, "58", 58034, InCurrent: true),
		new GameProduct("hercules", "Hercules", ProductKind.HeroPack, "59", 59045, InCurrent: true),
		new GameProduct("fne", "Fear No Evil", ProductKind.Expansion, "60", 60999, InCurrent: true),
		new GameProduct("jessica_jones", "Jessica Jones", ProductKind.HeroPack, "61", 61040, InCurrent: true),
		new GameProduct("luke_cage", "Luke Cage", ProductKind.HeroPack, "62", 62037, InCurrent: true),
		new GameProduct("elektra", "Elektra", ProductKind.HeroPack, "63", 63039, InCurrent: true),
		new GameProduct("iron_fist", "Iron Fist", ProductKind.HeroPack, "64", 64033, InCurrent: true)
	};

	private static readonly Dictionary<string, GameProduct> ByCode = Products.ToDictionary((GameProduct p) => p.Code, StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, GameProduct> ByPrefix = Products.ToDictionary((GameProduct p) => p.Prefix, StringComparer.Ordinal);

	private static readonly Dictionary<string, string> Exceptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { ["10098"] = "trors" };

	public static GameProduct? Product(string? code)
	{
		if (code == null || !ByCode.TryGetValue(code, out GameProduct value))
		{
			return null;
		}
		return value;
	}

	public static string? ProductOf(string? cardId)
	{
		if (string.IsNullOrWhiteSpace(cardId))
		{
			return null;
		}
		string text = new string(cardId.Trim().TakeWhile(char.IsDigit).ToArray());
		if (text.Length != 5)
		{
			return null;
		}
		if (Exceptions.TryGetValue(text, out string value))
		{
			return value;
		}
		if (!ByPrefix.TryGetValue(text.Substring(0, 2), out GameProduct value2))
		{
			return null;
		}
		if (!int.TryParse(text, out var result) || result > value2.LastNumber)
		{
			return null;
		}
		return value2.Code;
	}

	public static List<string> ProductsOf(IEnumerable<string> cardIds)
	{
		return (from p in cardIds.Select(ProductOf)
			where p != null
			select (p)).Distinct().ToList();
	}

	public static string Label(GameEnvironment environment)
	{
		return environment switch
		{
			GameEnvironment.Current => "Current",
			GameEnvironment.Limited => "Limited",
			_ => "Legacy",
		};
	}

	public static HashSet<string>? AllowedProducts(GameEnvironment environment, IEnumerable<string>? limitedChoices)
	{
		switch (environment)
		{
		case GameEnvironment.Current:
			return (from p in Products
				where p.InCurrent
				select p.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
		case GameEnvironment.Limited:
		{
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "core" };
			{
				foreach (string item in limitedChoices ?? Enumerable.Empty<string>())
				{
					GameProduct gameProduct = Product(item);
					bool flag = gameProduct != null;
					if (flag)
					{
						ProductKind kind = gameProduct.Kind;
						bool flag2 = (uint)(kind - 1) <= 1u;
						flag = flag2;
					}
					if (flag)
					{
						hashSet.Add(gameProduct.Code);
					}
				}
				return hashSet;
			}
		}
		default:
			return null;
		}
	}

	public static bool Allows(HashSet<string>? allowed, IEnumerable<string> products)
	{
		if (allowed != null)
		{
			return products.Any(allowed.Contains);
		}
		return true;
	}

	public static string? LimitedChoiceProblem(IEnumerable<string>? choices)
	{
		List<GameProduct> source = (from p in (choices ?? Enumerable.Empty<string>()).Select(Product)
			where p != null
			select (p)).Distinct().ToList();
		int num = source.Count((GameProduct p) => p.Kind == ProductKind.Expansion);
		int num2 = source.Count((GameProduct p) => p.Kind == ProductKind.HeroPack);
		if (num > 3)
		{
			return $"A Limited Environment uses up to {3} campaign or scenario expansions; {num} are chosen.";
		}
		if (num2 > 4)
		{
			return $"A Limited Environment uses up to {4} hero packs; {num2} are chosen.";
		}
		return null;
	}
}
