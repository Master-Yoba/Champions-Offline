using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public static class VillainArt
{
	private static readonly Dictionary<string, string> CardIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		["absorbing-man"] = "04076",
		["heart-of-shadow"] = "65057",
		["shadow-labyrinth"] = "65037",
		["apocalypse"] = "45101A",
		["baron-zemo"] = "50165A",
		["batroc"] = "50086A",
		["black-widow-villain"] = "50064",
		["bullseye"] = "60065",
		["hobgoblin"] = "6071A",
		["jigsaw"] = "6056A",
		["scorpion"] = "SCRP01.png",
		["kraven-the-hunter"] = "KRV01.png",
		["quicksilver-villain"] = "QSV001.png",
		["valkyrie-villain"] = "VKL001A.png",
		["last-call-at-josies"] = "60097",
		["witness-for-the-prosecution"] = "60065",
		["grid-down"] = "60076",
		["hostile-takeover"] = "60086",
		["the-sit-down"] = "6056A",
		["reign-of-terror"] = "6071A",
		["buy-bust"] = "SCRP01.png",
		["the-last-hunt"] = "KRV01.png",
		["collector-escape"] = "16080a",
		["collector-infiltrate"] = "16070",
		["crossbones"] = "04058",
		["dark-beast"] = "45118",
		["drang"] = "16058",
		["ebony-maw"] = "21071",
		["electro"] = "60076",
		["en-sabah-nur"] = "45184A",
		["enchantress"] = "55001",
		["hammerhead"] = "60086",
		["hela"] = "21136A",
		["hood"] = "24001",
		["juggernaut"] = "40118",
		["kang"] = "11001",
		["klaw"] = "01113",
		["loki"] = "21160",
		["magneto"] = "32138",
		["magog"] = "39001A",
		["mansion-attack"] = "32121A",
		["master-mold"] = "32109",
		["mister-sinister"] = "40136",
		["modok"] = "50103A",
		["mojo"] = "39022",
		["mutagen-formula"] = "02014",
		["mysterio"] = "27084",
		["nebula"] = "16088",
		["project-wideawake"] = "32084",
		["purple-man"] = "60097",
		["red-skull"] = "04125",
		["ronan"] = "16103",
		["sabretooth"] = "32060",
		["sandman"] = "27061",
		["spiral"] = "39012A",
		["stryfe"] = "40163",
		["taskmaster"] = "04093",
		["thanos"] = "21111",
		["thunderbolts"] = "50129A",
		["tower-defense"] = "21092",
		["ultron"] = "01134",
		["unus"] = "45059",
		["venom"] = "27073",
		["venom-goblin"] = "27113",
		["god-of-lies"] = "55027A",
		["kingpin"] = "60159A",
		["rhino"] = "01094",
		["risky-business"] = "02001B",
		["zola"] = "04109",
		["captain-america-villain"] = "56137",
		["captain-marvel-villain"] = "56092",
		["iron-man-villain"] = "56059",
		["she-hulk-villain"] = "57001",
		["spider-woman-villain"] = "56168",
		["vision-villain"] = "57040"
	};

	private static readonly string[] Marauders = new string[7] { "40070A", "40071A", "40072A", "40073A", "40074A", "40075A", "40076A" };

	private static readonly Dictionary<string, string[]> Faces = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
	{
		["sinister-six"] = new string[6] { "27094", "27095", "27096", "27097", "27098", "27099" },
		["four-horsemen"] = new string[4] { "45081A", "45082A", "45083A", "45084A" },
		["wrecking-crew"] = new string[4] { "07002", "07017", "07032", "07046" },
		["typhoid-mary"] = new string[2] { "60110A", "60110B" },
		["ravencroft-session"] = new string[2] { "60110A", "60110B" },
		["shadows-in-the-night"] = new string[6] { "65012A", "65013A", "65014A", "65015A", "65016A", "65017A" },
		["morlock-siege"] = Marauders,
		["on-the-run"] = Marauders
	};

	private const string CardArt = "/images/cards/";

	private static readonly Dictionary<string, string> Drawn = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	public static string? CardIdFor(string? villainId)
	{
		if (string.IsNullOrWhiteSpace(villainId) || !CardIds.TryGetValue(villainId, out string value))
		{
			return null;
		}
		return value;
	}

	public static string? For(string? villainId)
	{
		if (string.IsNullOrWhiteSpace(villainId))
		{
			return null;
		}
		if (!CardIds.TryGetValue(villainId, out string value))
		{
			if (!Faces.TryGetValue(villainId, out string[] value2) || value2.Length == 0)
			{
				return null;
			}
			if (!Drawn.TryGetValue(villainId, out value))
			{
				value = (Drawn[villainId] = value2[Random.Shared.Next(value2.Length)]);
			}
		}
		if (!value.Contains('.'))
		{
			return "/images/cards/" + value.ToUpperInvariant() + ".webp";
		}
		return "/images/cards/" + value;
	}
}
