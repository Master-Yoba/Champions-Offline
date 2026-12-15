using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Client.Services;

public static class CreatorCatalog
{
	public sealed record Campaign(string Id, string Title, string ArtVillainId);

	public sealed record Creator(string Slug, string Name, string[] Heroes, string[] Villains, string[] Sets, Campaign[] Campaigns, string? HubUrl = null, string? HubLabel = null);

	private static readonly string[] None = Array.Empty<string>();

	private static readonly Campaign[] NoCampaigns = Array.Empty<Campaign>();

	public static readonly IReadOnlyList<Creator> All = new Creator[58]
	{
		new Creator("kajislav", "Kajislav", new string[5] { "Guardsman", "Talisman", "Armored Spidey", "Doctor Druid", "Red Guardian" }, new string[6] { "serpent-society", "skrull-empire", "super-skrull", "paibok", "skrull-pantheon", "secret-invasion" }, new string[12]
		{
			"hiss-teria", "skrull-society", "army-of-skrulls", "kree-skrull-war", "new-revengers", "dardvan-sect", "shaper-of-worlds", "skrull-elite-crusader", "skrull-elite-jazinda", "skrull-elite-skymax",
			"skrull-elite-war-skrull", "skrull-elite-xavin"
		}, NoCampaigns),
		new Creator("neptune", "Neptune", new string[3] { "Sentry", "Silver Surfer", "Carnage" }, new string[1] { "mephisto" }, new string[8] { "merged-sentry", "mad-titan", "heralds-of-galactus", "twisted-killers", "blackheart", "damned", "corruptive-offers", "mother-of-demons" }, NoCampaigns),
		new Creator("andy-n", "Andy N", new string[1] { "White Tiger" }, new string[1] { "mister-negative" }, new string[2] { "send-a-message", "spotworld" }, NoCampaigns),
		new Creator("jotf2609", "JOTF2609", None, new string[1] { "abomination" }, None, NoCampaigns),
		new Creator("longshot", "Longshot", new string[1] { "Brawn" }, new string[2] { "scorpion", "kraven-the-hunter" }, None, NoCampaigns),
		new Creator("boomguy", "boomguy", None, new string[2] { "quicksilver-villain", "valkyrie-villain" }, None, NoCampaigns),
		new Creator("marshmallow-thunder", "Marshmallow Thunder", new string[1] { "Warpath" }, None, None, NoCampaigns),
		new Creator("bluehg", "BlueHG", new string[3] { "Mantis", "Moondragon", "Cosmic Ghost Rider" }, None, None, NoCampaigns),
		new Creator("designhacker", "Designhacker", new string[5] { "Moon Knight", "Wonder Man (Pacifist)", "Juggernaut (Priority Targets)", "Sasquatch", "Darkhawk" }, new string[1] { "doctor-doom" }, new string[4] { "doombot-factory", "nuclear-threat", "possession", "vibranium-heist" }, NoCampaigns),
		new Creator("swept", "Swept", new string[2] { "Ghost Rider (Johnny Blaze)", "Red Hulk (Radiation)" }, None, None, NoCampaigns),
		new Creator("ironpaddle", "Iron Paddle", new string[1] { "Blade" }, None, None, NoCampaigns),
		new Creator("rycoran", "RyCoRan", new string[15]
		{
			"Sabretooth (Victor Creed)", "Conan", "Predator", "Red Sonja", "Katana", "Morbius", "007", "Howard the Duck", "Ash (Army of Darkness)", "Batman 66",
			"Godzilla", "Black Canary", "Witcher", "Flash Gordon", "Steel"
		}, None, None, NoCampaigns),
		new Creator("t-wrecks", "T-Wrecks", new string[11]
		{
			"Sentinel", "Absolute Flash", "Absolute Batman", "Absolute Wonder Woman", "Absolute Superman", "Absolute Catwoman", "Spider-Punisher", "Omega Red", "Punisher (War Journal)", "Cosmic Ghost Rider (Sequence)",
			"Jason Voorhees"
		}, None, None, NoCampaigns),
		new Creator("mozilla552", "mozilla552", new string[1] { "White Tiger (Ava Ayala)" }, None, None, NoCampaigns),
		new Creator("cogahan", "Cogahan", new string[1] { "Elemental HERO Neos" }, None, None, NoCampaigns),
		new Creator("kaza", "Kaza", new string[1] { "Dungeon Crawler Carl" }, None, None, NoCampaigns),
		new Creator("karmi", "Karmi", new string[7] { "Sakaarson", "Ice", "Black Knight", "Quake (Daisy Johnson)", "Dr. Mirage", "Grifter", "Bloodshot" }, None, None, NoCampaigns),
		new Creator("rainy", "Rainy", new string[6] { "Red Hulk (Heat)", "Black Panther (Kinetic)", "Iron Man Model 42", "Spider-Man (Webs)", "Hulk (Big Guy)", "Thor (Jane Foster)" }, None, None, NoCampaigns),
		new Creator("bloodaemon", "Bloodaemon", new string[1] { "Hulk (Reckless Rage)" }, None, None, NoCampaigns),
		new Creator("the-s-factor", "The S Factor", new string[4] { "Hulk (Inner Demon)", "Weapon-H", "Gambit (Master of Cards)", "Ouro Kronii (Warden of Time)" }, new string[3] { "springtrap", "electro-power-drain", "round-2-vs-rewrite" }, new string[8] { "his-game", "circus-babys-rental", "a-mess-of-things-ii", "glamrocks", "exe-standard", "exe-expert", "fazbears-fright", "superior-masters" }, NoCampaigns),
		new Creator("epic", "Epic", new string[1] { "Immortal Hulk" }, None, None, NoCampaigns),
		new Creator("ripper3", "Ripper3", new string[3] { "War Thor", "Alligator Loki", "Scarlet Spider" }, None, None, NoCampaigns),
		new Creator("es", "ES", new string[13]
		{
			"Batman", "Aquaman", "John Constantine (Hellblazer)", "Zatanna", "Red Hood", "Nightwing", "Green Arrow (Sealed)", "Batgirl", "Etrigan", "Cyborg",
			"Superman (Solar Overdrive)", "Wonder Woman (Sealed)", "The Flash (Barry Allen)"
		}, None, None, NoCampaigns),
		new Creator("diellan-and-ruvyn", "Diellan & Ruvyn", None, new string[1] { "ganon" }, new string[1] { "wilds-of-hyrule" }, NoCampaigns),
		new Creator("mcdc", "MC/DC 2026 team", None, new string[4] { "the-big-apple", "punishment", "hobgoblin", "jigsaw" }, new string[5] { "punishers-armory", "punishers-hit-list", "swat-team", "the-syndicate", "capo-of-the-past" }, new Campaign[1]
		{
			new Campaign("mcdc-2026", "MC/DC 2026", "punishment")
		}, "/mcdc", "MC/DC 2026 page"),
		new Creator("yazan-rogg", "Yazan-Rogg", None, None, None, new Campaign[1]
		{
			new Campaign("winter-soldier", "Captain America: The Winter Soldier", "batroc")
		}),
		new Creator("atlas", "Atlas", new string[1] { "Thanos (Mad Titan)" }, None, None, NoCampaigns),
		new Creator("stranger-danger", "Stranger Danger!", new string[1] { "Scream/Silence" }, None, None, NoCampaigns),
		new Creator("niemandsumpex", "NiemandSumpex", new string[1] { "Mighty Thor" }, None, None, NoCampaigns),
		new Creator("smooth", "Smooth", new string[1] { "Spirit Rider" }, None, None, NoCampaigns),
		new Creator("cptscorp", "CptScorp", new string[1] { "Elsa Bloodstone" }, None, None, NoCampaigns),
		new Creator("lucas-gutierrez", "Lucas Gutierrez", None, new string[1] { "ragnaros-the-firelord" }, None, NoCampaigns),
		new Creator("misssugarpink", "MissSugarPink", new string[11]
		{
			"The Punisher", "Gunslinger Spawn", "Twisted Fate", "Judge Dredd", "Medieval Spawn", "RoboCop", "She-Spawn", "Haunt", "Rebecca", "V (Valerie)",
			"Spawn"
		}, new string[2] { "the-clown", "adam-smasher" }, new string[4] { "billy-kincaid", "cost-of-power", "no-happy-endings", "metal-over-meat" }, NoCampaigns),
		new Creator("monkyng", "Mon'Kyng", new string[2] { "Cloak", "Dagger" }, None, None, NoCampaigns),
		new Creator("aquatama", "AquaTama", new string[2] { "Infamous Iron Man", "King Drasil" }, None, None, NoCampaigns),
		new Creator("oxtapuss", "Oxtapuss", new string[1] { "Ebony Maw (Black Order)" }, None, None, NoCampaigns),
		new Creator("dipsome", "Dipsome", new string[15]
		{
			"Ultimate Green Goblin", "Ultimate Spider-Man", "Ultimate Winter Soldier", "Ultimate Armor", "Ultimate Maystorm", "Ultimate Black Panther", "Ultimate Killmonger", "Ultimate Doom", "Ultimate Captain America", "Ultimate Wind Rider",
			"The Knight", "Hornet", "Marvel Girl", "Sunspot", "Ultimate She-Hulk"
		}, new string[9] { "black-king", "black-queen", "troupe-master-grimm", "nightmare-king-grimm", "white-queen", "cassandra-nova", "hellfire-gala", "nimrod", "torn" }, new string[22]
		{
			"grimm-troupe", "hive-knight", "the-hive", "the-show-must-go-on", "traitor-lord", "watcher-knight", "perfection", "hellfire-conclave", "psionic-delusion", "mind-control",
			"mutant-extinction-agenda", "orchis", "omega-sentinel", "cognitive-overload", "hostile-takeover-ii", "black-priestess", "moira-x", "bar-sinister", "sentinels-ii", "negasonic-teenage-warhead",
			"immensity", "sebastian-shaw"
		}, NoCampaigns),
		new Creator("jakxin", "jakxin", new string[1] { "Moonstone" }, None, None, NoCampaigns),
		new Creator("dipsome-and-jotf2609", "Dipsome & JOTF2609", None, new string[1] { "children-of-the-vault" }, new string[3] { "supernovas", "post-human-invasion", "vault-hazards" }, NoCampaigns),
		new Creator("pebokun", "pebokun", new string[1] { "Spider-Man Fake Red" }, None, None, NoCampaigns),
		new Creator("dreadheart", "Dreadheart", new string[14]
		{
			"Weapon X", "Venom (Eddie Brock)", "Doomsday", "Skaar (Son of Hulk)", "Freddy Krueger", "Preacher (Jesse Custer)", "Penance (Robbie Baldwin)", "Thor (King of Asgard)", "Cell (DBZ)", "Frieza (DBZ)",
			"Goku (DBZ)", "Vegeta (DBZ)", "Broly (DBS)", "Hit (DBS)"
		}, None, None, NoCampaigns),
		new Creator("inkwire", "Inkwire", new string[8] { "Leonardo", "Raphael", "Michelangelo", "Slash", "Shinobi Batman", "Donatello", "Alopex", "Ash (Army of Darkness)" }, new string[3] { "bebop-and-rocksteady", "shredder", "baxter-stockman" }, new string[10] { "concrete-jungle", "rock-the-block", "shadow-of-the-foot", "chunin", "foot-goon-squad", "cyber-swarm", "high-speed", "security-protocol", "tmnt-standard", "tmnt-expert" }, NoCampaigns),
		new Creator("lord-havok", "Lord_Havok", new string[7] { "Dazzler", "Velocity", "Mary Marvel", "Amanda Waller", "The Incredible Hulk", "Hellverine", "Taskmaster (Anthony Masters)" }, None, None, NoCampaigns),
		new Creator("lokyord", "Lokyord", new string[2] { "Crossbones (Brock Rumlow)", "Mister Negative (Martin Li)" }, None, new string[1] { "standard-minions" }, NoCampaigns),
		new Creator("prometheus", "Prometheus", new string[1] { "Beast" }, None, None, NoCampaigns),
		new Creator("cosmic-stratus", "Cosmic Stratus", new string[1] { "Shang-Chi" }, None, None, NoCampaigns),
		new Creator("berettabeast", "BerettaBeast", new string[11]
		{
			"Superman", "Red Robin", "Martian Manhunter", "Atrocitus", "Batman Beyond", "Lobo", "Miss Martian", "Beast Boy", "X-23 (Laura Kinney)", "Hawkgirl",
			"Supergirl"
		}, None, None, NoCampaigns),
		new Creator("southy", "Southy", new string[1] { "Ajani Goldmane" }, None, None, NoCampaigns),
		new Creator("herowannabe", "Herowannabe", new string[1] { "Hulkbuster" }, None, None, NoCampaigns),
		new Creator("lordmalik", "LordMalik", new string[2] { "Veemon", "Punisher (Frank Castle)" }, None, None, NoCampaigns),
		new Creator("mcbober", "Mcbober", new string[2] { "Batman (Thomas Wayne)", "Power Girl" }, None, None, NoCampaigns),
		new Creator("bubblegum-bitch", "Bubblegum bitch", new string[3] { "Elphelt Valentine", "Chainsaw Man", "Ahri" }, None, None, NoCampaigns),
		new Creator("hankery-dankery", "Hankery Dankery", new string[1] { "Ben 10" }, None, None, NoCampaigns),
		new Creator("r-tim-morris", "R. Tim Morris", new string[1] { "Jack of Hearts" }, None, None, NoCampaigns),
		new Creator("merlin", "merlin", new string[1] { "Superior Iron Man" }, None, None, NoCampaigns),
		new Creator("levi", "Levi", new string[1] { "Iron Cat" }, None, None, NoCampaigns),
		new Creator("champion-of-krakoa", "Champion of Krakoa", new string[1] { "Link (Thor Reskin)" }, None, new string[1] { "blood-hunt" }, NoCampaigns),
		new Creator("fakecanadian", "FakeCanadian", None, new string[1] { "silver-samurai" }, None, NoCampaigns)
	};

	public static string? HeroCreator(string? heroName)
	{
		if (!string.IsNullOrEmpty(heroName))
		{
			return All.FirstOrDefault((Creator c) => c.Heroes.Contains(heroName, StringComparer.OrdinalIgnoreCase))?.Name;
		}
		return null;
	}

	public static string? VillainCreator(string? villainId)
	{
		if (!string.IsNullOrEmpty(villainId))
		{
			return All.FirstOrDefault((Creator c) => c.Villains.Contains(villainId, StringComparer.OrdinalIgnoreCase))?.Name;
		}
		return null;
	}

	public static string? SetCreator(string? setId)
	{
		if (!string.IsNullOrEmpty(setId))
		{
			return All.FirstOrDefault((Creator c) => c.Sets.Contains(setId, StringComparer.OrdinalIgnoreCase))?.Name;
		}
		return null;
	}

	public static string? By(string? creator)
	{
		if (creator != null)
		{
			return "by " + creator;
		}
		return null;
	}

	public static Creator? Find(string? slug)
	{
		return All.FirstOrDefault((Creator c) => string.Equals(c.Slug, slug, StringComparison.OrdinalIgnoreCase));
	}
}
