using System;
using System.Collections.Generic;
using System.Linq;

namespace MarvelChampions.Web.Client.Services;

public static class OfficialCatalog
{
	public static readonly HashSet<string> PlaytestVillainIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"last-call-at-josies", "mysterio-core-ii", "the-clown", "ragnaros-the-firelord", "black-queen", "witness-for-the-prosecution", "grid-down", "hostile-takeover", "ravencroft-session", "the-sit-down",
		"reign-of-terror", "buy-bust", "the-last-hunt", "black-king", "bebop-and-rocksteady", "round-2-vs-rewrite", "nightmare-king-grimm", "white-queen", "torn", "cassandra-nova",
		"hellfire-gala", "nimrod", "children-of-the-vault", "shredder", "baxter-stockman", "silver-samurai", "modok-s6-601", "modok-s6-602", "sabretooth-core-ii", "taskmaster-core-ii",
		"galactus-the-devourer"
	};

	public static readonly HashSet<string> CustomVillainIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"quicksilver-villain", "valkyrie-villain", "ganon", "mister-negative", "last-call-at-josies", "serpent-society", "skrull-empire", "super-skrull", "mephisto", "paibok",
		"skrull-pantheon", "secret-invasion", "the-big-apple", "punishment", "jigsaw", "hobgoblin", "scorpion", "kraven-the-hunter", "the-clown", "ragnaros-the-firelord",
		"black-queen", "abomination", "witness-for-the-prosecution", "grid-down", "hostile-takeover", "ravencroft-session", "the-sit-down", "reign-of-terror", "buy-bust", "the-last-hunt",
		"adam-smasher", "black-king", "bebop-and-rocksteady", "round-2-vs-rewrite", "troupe-master-grimm", "nightmare-king-grimm", "white-queen", "torn", "cassandra-nova", "hellfire-gala",
		"nimrod", "children-of-the-vault", "shredder", "baxter-stockman", "silver-samurai", "springtrap", "electro-power-drain", "modok-s6-601", "modok-s6-602", "doctor-doom"
	};

	public static readonly HashSet<string> PlaytestModuleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"cognitive-overload", "hostile-takeover-ii", "black-priestess", "moira-x", "bar-sinister", "billy-kincaid", "cost-of-power", "concrete-jungle", "rock-the-block", "perfection",
		"hellfire-conclave", "psionic-delusion", "negasonic-teenage-warhead", "immensity", "sebastian-shaw", "mind-control", "mutant-extinction-agenda", "supernovas", "post-human-invasion", "vault-hazards",
		"shadow-of-the-foot", "chunin", "foot-goon-squad", "cyber-swarm", "high-speed", "security-protocol", "standard-minions", "omega-sentinel", "tmnt-standard", "tmnt-expert",
		"standard-core-ii", "brotherhood-of-mutants", "petty-crime", "hydra-core-ii", "skrulls-core-ii", "city-in-crisis", "sentinels-ii", "fazbears-fright", "falling-moon", "lethal-legion-playtest",
		"pym-particle-flux", "ultrons-avengers", "uptown-expansion", "hobgoblin-underling", "jigsaw-underling", "orchis", "bullseye-underling", "electro-underling", "hammerhead-underling", "purple-man-underling",
		"typhoid-mary-underling", "scorpion-underling", "kraven-the-hunter-underling"
	};

	public static readonly HashSet<string> CustomModuleIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"nemesis-mantis", "nemesis-moon-knight", "nemesis-white-tiger", "nemesis-carnage", "nemesis-sentry", "nemesis-silver-surfer", "nemesis-scream-silence", "nemesis-ghost-rider-johnny-blaze", "nemesis-blade", "nemesis-sabretooth-victor-creed",
		"nemesis-sabretooth-victor-creed-forge", "nemesis-conan", "nemesis-predator", "nemesis-predator-chopper", "nemesis-red-sonja", "nemesis-thanos-mad-titan", "nemesis-sakaarson", "nemesis-hulk-inner-demon", "nemesis-war-thor", "nemesis-red-hulk-heat",
		"nemesis-red-hulk-radiation", "nemesis-gunslinger-spawn", "nemesis-twisted-fate", "nemesis-alligator-loki", "nemesis-spirit-rider", "nemesis-ice", "nemesis-moondragon", "nemesis-sasquatch", "nemesis-katana", "nemesis-sentinel",
		"nemesis-white-tiger-ava-ayala", "nemesis-elemental-hero-neos", "nemesis-dungeon-crawler-carl", "nemesis-ultimate-armor", "nemesis-ultimate-maystorm", "nemesis-ultimate-spider-man", "nemesis-crossbones-brock-rumlow", "nemesis-infamous-iron-man", "nemesis-mighty-thor", "nemesis-ultimate-winter-soldier",
		"nemesis-ajani-goldmane", "nemesis-she-spawn", "nemesis-ultimate-black-panther", "nemesis-ultimate-killmonger", "nemesis-ultimate-green-goblin", "nemesis-robocop", "nemesis-judge-dredd", "nemesis-weapon-h", "nemesis-talisman", "nemesis-black-knight",
		"nemesis-dr-mirage", "nemesis-grifter", "nemesis-quake-daisy-johnson", "nemesis-thor-jane-foster", "nemesis-cosmic-ghost-rider-sequence", "nemesis-raphael", "nemesis-ultimate-doom", "nemesis-ultimate-captain-america", "nemesis-the-knight", "nemesis-weapon-x",
		"nemesis-venom-eddie-brock", "nemesis-doomsday", "nemesis-punisher-frank-castle", "nemesis-v-valerie", "nemesis-immortal-hulk", "nemesis-leonardo", "nemesis-king-drasil", "nemesis-absolute-batman", "nemesis-absolute-flash", "nemesis-absolute-wonder-woman",
		"nemesis-absolute-superman", "nemesis-spider-punisher", "nemesis-atrocitus", "nemesis-omega-red", "nemesis-punisher-war-journal", "nemesis-jason-voorhees", "nemesis-hawkgirl", "nemesis-x-23-laura-kinney", "nemesis-beast-boy", "nemesis-miss-martian",
		"nemesis-lobo", "nemesis-supergirl", "nemesis-martian-manhunter", "nemesis-superman-solar-overdrive", "nemesis-cyborg", "nemesis-batgirl", "nemesis-nightwing", "nemesis-green-arrow-sealed", "nemesis-aquaman", "nemesis-red-hood",
		"nemesis-incredible-hulk", "nemesis-hellverine", "nemesis-taskmaster-anthony-masters", "nemesis-power-girl", "nemesis-batman-thomas-wayne", "nemesis-hulkbuster", "nemesis-cosmic-ghost-rider", "nemesis-moonstone", "nemesis-superior-iron-man", "nemesis-chainsaw-man",
		"nemesis-ahri", "nemesis-elphelt-valentine", "nemesis-007", "nemesis-darkhawk", "nemesis-howard-the-duck", "nemesis-black-canary", "nemesis-flash-gordon", "nemesis-godzilla", "nemesis-steel", "nemesis-witcher",
		"nemesis-juggernaut-priority-targets", "nemesis-ebony-maw-black-order", "nemesis-dazzler", "nemesis-bloodshot", "nemesis-wonder-woman-sealed", "nemesis-wonder-man-pacifist", "nemesis-etrigan", "nemesis-the-flash-barry-allen", "nemesis-haunt", "nemesis-spider-man-fake-red",
		"nemesis-ironcat", "nemesis-goku", "nemesis-frieza", "nemesis-hit-dbs", "nemesis-penance-robbie-baldwin", "nemesis-thorkingofasgard", "nemesis-vegeta-dbz", "nemesis-cell-dbz", "nemesis-broly-dbs"
	};

	public static List<SimpleVillain> Villains { get; } = new List<SimpleVillain>
	{
		new SimpleVillain
		{
			Id = "rhino",
			Name = "Rhino",
			PreselectedModules = new List<string> { "bomb-scare" }
		},
		new SimpleVillain
		{
			Id = "klaw",
			Name = "Klaw",
			PreselectedModules = new List<string> { "masters-of-evil" }
		},
		new SimpleVillain
		{
			Id = "ultron",
			Name = "Ultron",
			PreselectedModules = new List<string> { "under-attack" }
		},
		new SimpleVillain
		{
			Id = "mutagen-formula",
			Name = "Mutagen Formula",
			PreselectedModules = new List<string> { "goblin-gimmicks" }
		},
		new SimpleVillain
		{
			Id = "risky-business",
			Name = "Risky Business",
			PreselectedModules = new List<string> { "goblin-gimmicks" }
		},
		new SimpleVillain
		{
			Id = "wrecking-crew",
			Name = "Wrecking Crew"
		},
		new SimpleVillain
		{
			Id = "crossbones",
			Name = "Crossbones",
			PreselectedModules = new List<string> { "hydra-assault", "weapon-master", "legions-of-hydra" }
		},
		new SimpleVillain
		{
			Id = "absorbing-man",
			Name = "Absorbing Man",
			PreselectedModules = new List<string> { "hydra-patrol" }
		},
		new SimpleVillain
		{
			Id = "taskmaster",
			Name = "Taskmaster",
			DefaultModules = new List<string> { "hydra-patrol" },
			PreselectedModules = new List<string> { "weapon-master" }
		},
		new SimpleVillain
		{
			Id = "zola",
			Name = "Zola",
			PreselectedModules = new List<string> { "under-attack" }
		},
		new SimpleVillain
		{
			Id = "red-skull",
			Name = "Red Skull",
			PreselectedModules = new List<string> { "hydra-assault", "hydra-patrol" }
		},
		new SimpleVillain
		{
			Id = "kang",
			Name = "Kang",
			PreselectedModules = new List<string> { "temporal" }
		},
		new SimpleVillain
		{
			Id = "drang",
			Name = "Brotherhood of Badoon",
			DefaultModules = new List<string> { "ship-command" },
			PreselectedModules = new List<string> { "band-of-badoon" }
		},
		new SimpleVillain
		{
			Id = "collector-infiltrate",
			Name = "Infiltrate the Museum",
			DefaultModules = new List<string> { "galactic-artifacts" },
			PreselectedModules = new List<string> { "menagerie-medley" }
		},
		new SimpleVillain
		{
			Id = "collector-escape",
			Name = "Escape the Museum",
			DefaultModules = new List<string> { "galactic-artifacts" },
			PreselectedModules = new List<string> { "menagerie-medley" },
			SetAsideModules = new List<string> { "ship-command" }
		},
		new SimpleVillain
		{
			Id = "nebula",
			Name = "Nebula",
			DefaultModules = new List<string> { "ship-command" },
			PreselectedModules = new List<string> { "space-pirates" },
			SetAsideModules = new List<string> { "power-stone" }
		},
		new SimpleVillain
		{
			Id = "ronan",
			Name = "Ronan the Accuser",
			DefaultModules = new List<string> { "power-stone", "ship-command" },
			PreselectedModules = new List<string> { "kree-militants" }
		},
		new SimpleVillain
		{
			Id = "ebony-maw",
			Name = "Ebony Maw",
			PreselectedModules = new List<string> { "armies-of-titan", "black-order" }
		},
		new SimpleVillain
		{
			Id = "tower-defense",
			Name = "Tower Defense",
			PreselectedModules = new List<string> { "armies-of-titan" }
		},
		new SimpleVillain
		{
			Id = "thanos",
			Name = "Thanos",
			DefaultModules = new List<string> { "infinity-gauntlet" },
			PreselectedModules = new List<string> { "black-order", "children-of-thanos" }
		},
		new SimpleVillain
		{
			Id = "hela",
			Name = "Hela",
			PreselectedModules = new List<string> { "legions-of-hel", "frost-giants" }
		},
		new SimpleVillain
		{
			Id = "loki",
			Name = "Loki",
			DefaultModules = new List<string> { "infinity-gauntlet" },
			PreselectedModules = new List<string> { "enchantress", "frost-giants" }
		},
		new SimpleVillain
		{
			Id = "hood",
			Name = "The Hood",
			ExactModularCount = 7
		},
		new SimpleVillain
		{
			Id = "sandman",
			Name = "Sandman",
			DefaultModules = new List<string> { "city-in-chaos" },
			PreselectedModules = new List<string> { "down-to-earth" }
		},
		new SimpleVillain
		{
			Id = "venom",
			Name = "Venom",
			DefaultModules = new List<string> { "symbiotic-strength" },
			PreselectedModules = new List<string> { "down-to-earth" }
		},
		new SimpleVillain
		{
			Id = "mysterio",
			Name = "Mysterio",
			DefaultModules = new List<string> { "personal-nightmare" },
			PreselectedModules = new List<string> { "whispers-of-paranoia" }
		},
		new SimpleVillain
		{
			Id = "sinister-six",
			Name = "The Sinister Six",
			DefaultModules = new List<string> { "guerilla-tactics" },
			RecommendedRandomCount = 0
		},
		new SimpleVillain
		{
			Id = "venom-goblin",
			Name = "Venom Goblin",
			DefaultModules = new List<string> { "symbiotic-strength" },
			PreselectedModules = new List<string> { "goblin-gear" }
		},
		new SimpleVillain
		{
			Id = "sabretooth",
			Name = "Sabretooth",
			PreselectedModules = new List<string> { "brotherhood", "mystique" }
		},
		new SimpleVillain
		{
			Id = "project-wideawake",
			Name = "Project Wideawake",
			DefaultModules = new List<string> { "zero-tolerance" },
			PreselectedModules = new List<string> { "sentinels" }
		},
		new SimpleVillain
		{
			Id = "master-mold",
			Name = "Master Mold",
			DefaultModules = new List<string> { "sentinels" },
			PreselectedModules = new List<string>()
		},
		new SimpleVillain
		{
			Id = "mansion-attack",
			Name = "Mansion Attack",
			DefaultModules = new List<string> { "brotherhood" },
			PreselectedModules = new List<string> { "mystique" }
		},
		new SimpleVillain
		{
			Id = "magneto",
			Name = "Magneto",
			PreselectedModules = new List<string> { "acolytes" }
		},
		new SimpleVillain
		{
			Id = "magog",
			Name = "Magog",
			PreselectedModules = new List<string> { "crime" },
			RecommendedRandomCount = 1
		},
		new SimpleVillain
		{
			Id = "spiral",
			Name = "Spiral",
			ModuleChoicePool = new List<string> { "crime", "fantasy", "horror", "sci-fi", "sitcom", "western" },
			ModuleChoiceCount = 3
		},
		new SimpleVillain
		{
			Id = "mojo",
			Name = "Mojo",
			ModuleChoicePool = new List<string> { "crime", "fantasy", "horror", "sci-fi", "sitcom", "western" },
			ModuleChoiceCount = 1,
			ModuleChoiceCountPerPlayer = 1
		},
		new SimpleVillain
		{
			Id = "morlock-siege",
			Name = "Morlock Siege",
			PreselectedModules = new List<string> { "military-grade", "mutant-slayers" }
		},
		new SimpleVillain
		{
			Id = "on-the-run",
			Name = "On the Run",
			DefaultModules = new List<string> { "mutant-slayers" },
			PreselectedModules = new List<string> { "military-grade", "nasty-boys" }
		},
		new SimpleVillain
		{
			Id = "juggernaut",
			Name = "Juggernaut",
			DefaultModules = new List<string> { "hope-summers" },
			PreselectedModules = new List<string> { "black-tom-cassidy" }
		},
		new SimpleVillain
		{
			Id = "mister-sinister",
			Name = "Mister Sinister",
			DefaultModules = new List<string> { "hope-summers" },
			PreselectedModules = new List<string> { "nasty-boys" }
		},
		new SimpleVillain
		{
			Id = "stryfe",
			Name = "Stryfe",
			DefaultModules = new List<string> { "hope-summers" },
			PreselectedModules = new List<string> { "extreme-measures", "mutant-insurrection" }
		},
		new SimpleVillain
		{
			Id = "unus",
			Name = "Unus",
			DefaultModules = new List<string> { "infinites" },
			PreselectedModules = new List<string> { "dystopian-nightmare" }
		},
		new SimpleVillain
		{
			Id = "four-horsemen",
			Name = "Four Horsemen",
			PreselectedModules = new List<string> { "dystopian-nightmare", "hounds" }
		},
		new SimpleVillain
		{
			Id = "apocalypse",
			Name = "Apocalypse",
			PreselectedModules = new List<string> { "dark-riders", "infinites" }
		},
		new SimpleVillain
		{
			Id = "dark-beast",
			Name = "Dark Beast",
			PreselectedModules = new List<string> { "dystopian-nightmare" }
		},
		new SimpleVillain
		{
			Id = "en-sabah-nur",
			Name = "En Sabah Nur",
			PreselectedModules = new List<string> { "celestial-tech", "clan-akkaba" }
		},
		new SimpleVillain
		{
			Id = "black-widow-villain",
			Name = "Black Widow",
			PreselectedModules = new List<string> { "aim-abduction", "aim-science" }
		},
		new SimpleVillain
		{
			Id = "batroc",
			Name = "Batroc",
			PreselectedModules = new List<string> { "aim-science", "batrocs-brigade" }
		},
		new SimpleVillain
		{
			Id = "modok",
			Name = "M.O.D.O.K.",
			PreselectedModules = new List<string> { "scientist-supreme" }
		},
		new SimpleVillain
		{
			Id = "thunderbolts",
			Name = "Thunderbolts",
			ModuleChoiceCount = 1,
			ModuleChoiceCountPerPlayer = 1,
			ModuleChoicePool = new List<string>
			{
				"gravitational-pull", "hard-sound", "pale-little-spider", "power-of-the-atom", "supersonic", "the-leaper", "extreme-risk", "growing-strong", "techno", "whiteout",
				"taskmaster-cw"
			}
		},
		new SimpleVillain
		{
			Id = "baron-zemo",
			Name = "Baron Zemo",
			PreselectedModules = new List<string> { "scientist-supreme", "shield" }
		},
		new SimpleVillain
		{
			Id = "enchantress",
			Name = "Enchantress",
			PreselectedModules = new List<string> { "trickster-magic" }
		},
		new SimpleVillain
		{
			Id = "god-of-lies",
			Name = "God of Lies",
			PreselectedModules = new List<string> { "trickster-magic" }
		},
		new SimpleVillain
		{
			Id = "iron-man-villain",
			Name = "Iron Man (Civil War)",
			RecommendedRandomCount = 3,
			MainSchemeStage1Options = new List<string> { "S.H.I.E.L.D. Recruits", "Homeland Security", "Public Outrage", "Cut Off Support", "Enforce The Law" },
			MainSchemeStage2Options = new List<string> { "The Initiative", "Hunting Rebel Heroes", "No Going Back", "Negative Zone Prison", "Mighty Avengers" }
		},
		new SimpleVillain
		{
			Id = "captain-marvel-villain",
			Name = "Captain Marvel (Civil War)",
			RecommendedRandomCount = 3,
			MainSchemeStage1Options = new List<string> { "S.H.I.E.L.D. Recruits", "Homeland Security", "Public Outrage", "Cut Off Support", "Enforce The Law" },
			MainSchemeStage2Options = new List<string> { "The Initiative", "Hunting Rebel Heroes", "No Going Back", "Negative Zone Prison", "Mighty Avengers" }
		},
		new SimpleVillain
		{
			Id = "she-hulk-villain",
			Name = "She-Hulk (Civil War)",
			RecommendedRandomCount = 3,
			MainSchemeStage1Options = new List<string> { "Enforce The Law", "S.H.I.E.L.D. Recruits", "Homeland Security", "Public Outrage", "Cut Off Support" },
			MainSchemeStage2Options = new List<string> { "Mighty Avengers", "The Initiative", "Hunting Rebel Heroes", "No Going Back", "Negative Zone Prison" }
		},
		new SimpleVillain
		{
			Id = "captain-america-villain",
			Name = "Captain America (Civil War)",
			RecommendedRandomCount = 3,
			MainSchemeStage1Options = new List<string> { "Gathering Support", "Rallying Call", "Open Rebellion", "Going Underground", "Protect Secret Identities" },
			MainSchemeStage2Options = new List<string> { "Neighborhood Protectors", "Guerilla Warfare", "Secret Avengers", "Superhero Jailbreak", "Expose Overreach" }
		},
		new SimpleVillain
		{
			Id = "spider-woman-villain",
			Name = "Spider-Woman (Civil War)",
			RecommendedRandomCount = 3,
			MainSchemeStage1Options = new List<string> { "Gathering Support", "Rallying Call", "Open Rebellion", "Going Underground", "Protect Secret Identities" },
			MainSchemeStage2Options = new List<string> { "Neighborhood Protectors", "Guerilla Warfare", "Secret Avengers", "Superhero Jailbreak", "Expose Overreach" }
		},
		new SimpleVillain
		{
			Id = "vision-villain",
			Name = "Vision (Civil War)",
			RecommendedRandomCount = 3,
			MainSchemeStage1Options = new List<string> { "Protect Secret Identities", "Gathering Support", "Rallying Call", "Open Rebellion", "Going Underground" },
			MainSchemeStage2Options = new List<string> { "Expose Overreach", "Neighborhood Protectors", "Guerilla Warfare", "Secret Avengers", "Superhero Jailbreak" }
		},
		new SimpleVillain
		{
			Id = "bullseye",
			Name = "Bullseye",
			RecommendedRandomCount = 2,
			MainSchemeStage1Options = new List<string> { "Art Museum Heist", "Raft Breakout", "The Getaway", "Stop the Presses", "Protection Racket" },
			MainSchemeStage2Options = new List<string>()
		},
		new SimpleVillain
		{
			Id = "electro",
			Name = "Electro",
			RecommendedRandomCount = 2,
			MainSchemeStage1Options = new List<string> { "Art Museum Heist", "Raft Breakout", "The Getaway", "Stop the Presses", "Protection Racket" },
			MainSchemeStage2Options = new List<string>()
		},
		new SimpleVillain
		{
			Id = "hammerhead",
			Name = "Hammerhead",
			RecommendedRandomCount = 2,
			MainSchemeStage1Options = new List<string> { "Art Museum Heist", "Raft Breakout", "The Getaway", "Stop the Presses", "Protection Racket" },
			MainSchemeStage2Options = new List<string>()
		},
		new SimpleVillain
		{
			Id = "purple-man",
			Name = "Purple Man",
			RecommendedRandomCount = 2,
			MainSchemeStage1Options = new List<string> { "Art Museum Heist", "Raft Breakout", "The Getaway", "Stop the Presses", "Protection Racket" },
			MainSchemeStage2Options = new List<string>()
		},
		new SimpleVillain
		{
			Id = "typhoid-mary",
			Name = "Typhoid Mary",
			RecommendedRandomCount = 2,
			MainSchemeStage1Options = new List<string> { "Art Museum Heist", "Raft Breakout", "The Getaway", "Stop the Presses", "Protection Racket" },
			MainSchemeStage2Options = new List<string>()
		},
		new SimpleVillain
		{
			Id = "kingpin",
			Name = "Kingpin",
			PreselectedModules = new List<string> { "tombstone", "tracksuit-mafia" }
		},
		new SimpleVillain
		{
			Id = "shadows-in-the-night",
			Name = "Shadows in the Night",
			SearchAliases = new List<string> { "Shadowland", "Shadowlands" },
			PreselectedModules = new List<string> { "ninja-swarm" }
		},
		new SimpleVillain
		{
			Id = "shadow-labyrinth",
			Name = "Shadow Labyrinth",
			SearchAliases = new List<string> { "Shadowland", "Shadowlands" },
			PreselectedModules = new List<string> { "ninja-swarm" }
		},
		new SimpleVillain
		{
			Id = "heart-of-shadow",
			Name = "Heart of Shadow",
			SearchAliases = new List<string> { "Shadowland", "Shadowlands" },
			PreselectedModules = new List<string> { "ninja-swarm" }
		},
		new SimpleVillain
		{
			Id = "quicksilver-villain",
			Name = "Quicksilver",
			RecommendedRandomCount = 3,
			MainSchemeStage1Options = new List<string> { "Going Underground", "Gathering Support", "Rallying Call", "Open Rebellion", "Protect Secret Identities" },
			MainSchemeStage2Options = new List<string> { "Secret Avengers", "Neighborhood Protectors", "Guerilla Warfare", "Superhero Jailbreak", "Expose Overreach" }
		},
		new SimpleVillain
		{
			Id = "valkyrie-villain",
			Name = "Valkyrie",
			RecommendedRandomCount = 3,
			MainSchemeStage1Options = new List<string> { "Cut Off Support", "S.H.I.E.L.D. Recruits", "Homeland Security", "Public Outrage", "Enforce The Law" },
			MainSchemeStage2Options = new List<string> { "Negative Zone Prison", "The Initiative", "Hunting Rebel Heroes", "No Going Back", "Mighty Avengers" }
		},
		new SimpleVillain
		{
			Id = "ganon",
			Name = "Ganon",
			PreselectedModules = new List<string> { "wilds-of-hyrule" }
		},
		new SimpleVillain
		{
			Id = "serpent-society",
			Name = "Serpent Society",
			PreselectedModules = new List<string> { "hiss-teria" }
		},
		new SimpleVillain
		{
			Id = "skrull-empire",
			Name = "Skrull Empire",
			PreselectedModules = new List<string> { "army-of-skrulls" }
		},
		new SimpleVillain
		{
			Id = "super-skrull",
			Name = "Super-Skrull",
			PreselectedModules = new List<string> { "army-of-skrulls", "kree-skrull-war" }
		},
		new SimpleVillain
		{
			Id = "the-clown",
			Name = "The Clown",
			PreselectedModules = new List<string> { "billy-kincaid", "cost-of-power" }
		},
		new SimpleVillain
		{
			Id = "ragnaros-the-firelord",
			Name = "Ragnaros, the Firelord.",
			PreselectedModules = new List<string>()
		},
		new SimpleVillain
		{
			Id = "black-queen",
			Name = "Black Queen",
			PreselectedModules = new List<string> { "hellfire-conclave" }
		},
		new SimpleVillain
		{
			Id = "paibok",
			Name = "Paibok",
			PreselectedModules = new List<string> { "new-revengers" }
		},
		new SimpleVillain
		{
			Id = "skrull-pantheon",
			Name = "Skrull Pantheon",
			PreselectedModules = new List<string> { "skrull-society" }
		},
		new SimpleVillain
		{
			Id = "secret-invasion",
			Name = "Secret Invasion",
			PreselectedModules = new List<string> { "army-of-skrulls" }
		},
		new SimpleVillain
		{
			Id = "adam-smasher",
			Name = "Adam Smasher",
			PreselectedModules = new List<string> { "no-happy-endings", "metal-over-meat" }
		},
		new SimpleVillain
		{
			Id = "black-king",
			Name = "Black King",
			PreselectedModules = new List<string> { "hellfire-conclave" }
		},
		new SimpleVillain
		{
			Id = "bebop-and-rocksteady",
			Name = "Bebop & Rocksteady",
			PreselectedModules = new List<string> { "concrete-jungle", "rock-the-block" }
		},
		new SimpleVillain
		{
			Id = "round-2-vs-rewrite",
			Name = "Round 2 (Vs Rewrite)",
			PreselectedModules = new List<string> { "masters-of-evil" }
		},
		new SimpleVillain
		{
			Id = "troupe-master-grimm",
			Name = "Troupe Master Grimm",
			PreselectedModules = new List<string> { "grimm-troupe" }
		},
		new SimpleVillain
		{
			Id = "nightmare-king-grimm",
			Name = "Nightmare King Grimm",
			PreselectedModules = new List<string> { "grimm-troupe" }
		},
		new SimpleVillain
		{
			Id = "white-queen",
			Name = "White Queen",
			PreselectedModules = new List<string> { "hellfire-conclave", "psionic-delusion" }
		},
		new SimpleVillain
		{
			Id = "torn",
			Name = "Torn",
			PreselectedModules = new List<string> { "immensity", "sebastian-shaw", "negasonic-teenage-warhead" }
		},
		new SimpleVillain
		{
			Id = "cassandra-nova",
			Name = "Cassandra Nova",
			PreselectedModules = new List<string> { "mind-control", "mutant-extinction-agenda" }
		},
		new SimpleVillain
		{
			Id = "silver-samurai",
			Name = "Silver Samurai",
			DefaultModules = new List<string> { "state-of-emergency" }
		},
		new SimpleVillain
		{
			Id = "hellfire-gala",
			Name = "Hellfire Gala",
			PreselectedModules = new List<string> { "orchis" }
		},
		new SimpleVillain
		{
			Id = "nimrod",
			Name = "Nimrod",
			PreselectedModules = new List<string> { "omega-sentinel" }
		},
		new SimpleVillain
		{
			Id = "children-of-the-vault",
			Name = "Children of the Vault",
			PreselectedModules = new List<string> { "vault-hazards" }
		},
		new SimpleVillain
		{
			Id = "shredder",
			Name = "Shredder",
			PreselectedModules = new List<string> { "shadow-of-the-foot", "chunin", "foot-goon-squad" }
		},
		new SimpleVillain
		{
			Id = "baxter-stockman",
			Name = "Baxter Stockman",
			PreselectedModules = new List<string> { "cyber-swarm", "high-speed", "security-protocol" }
		},
		new SimpleVillain
		{
			Id = "springtrap",
			Name = "Springtrap",
			RecommendedRandomCount = 1
		},
		new SimpleVillain
		{
			Id = "electro-power-drain",
			Name = "Electro (Power Drain)",
			PreselectedModules = new List<string> { "zzzax", "a-mess-of-things-ii" }
		},
		new SimpleVillain
		{
			Id = "mephisto",
			Name = "Mephisto",
			PreselectedModules = new List<string> { "blackheart", "damned" }
		},
		new SimpleVillain
		{
			Id = "abomination",
			Name = "Abomination",
			RecommendedRandomCount = 1
		},
		new SimpleVillain
		{
			Id = "mister-negative",
			Name = "Mister Negative",
			PreselectedModules = new List<string> { "sinister-syndicate", "city-in-chaos" }
		},
		new SimpleVillain
		{
			Id = "doctor-doom",
			Name = "Doctor Doom",
			RecommendedRandomCount = 0,
			SetAsideModules = new List<string> { "doombot-factory", "vibranium-heist", "possession", "nuclear-threat" }
		},
		new SimpleVillain
		{
			Id = "modok-s6-601",
			Name = "MODOK League S6: Infinite Prelates",
			DefaultModules = new List<string> { "infinity-gauntlet", "menagerie-medley", "band-of-badoon" }
		},
		new SimpleVillain
		{
			Id = "modok-s6-602",
			Name = "MODOK League S6: Prelate Breakout",
			DefaultModules = new List<string> { "dangerous-recruits" }
		},
		new SimpleVillain
		{
			Id = "the-big-apple",
			Name = "The Big Apple",
			PreselectedModules = new List<string> { "cops", "tracksuit-mafia" }
		},
		new SimpleVillain
		{
			Id = "punishment",
			Name = "Punishment",
			PreselectedModules = new List<string> { "punishers-armory" },
			ModuleChoicePool = new List<string> { "jigsaw-underling", "hobgoblin-underling", "bullseye-underling", "electro-underling", "hammerhead-underling", "purple-man-underling", "typhoid-mary-underling", "scorpion-underling", "kraven-the-hunter-underling" },
			ModuleChoiceCount = 1
		},
		new SimpleVillain
		{
			Id = "jigsaw",
			Name = "Jigsaw",
			RecommendedRandomCount = 2,
			MainSchemeStage1Options = new List<string> { "Art Museum Heist", "Raft Breakout", "The Getaway", "Stop the Presses", "Protection Racket" },
			MainSchemeStage2Options = new List<string>()
		},
		new SimpleVillain
		{
			Id = "hobgoblin",
			Name = "Hobgoblin",
			RecommendedRandomCount = 2,
			MainSchemeStage1Options = new List<string> { "Art Museum Heist", "Raft Breakout", "The Getaway", "Stop the Presses", "Protection Racket" },
			MainSchemeStage2Options = new List<string>()
		},
		new SimpleVillain
		{
			Id = "scorpion",
			Name = "Scorpion",
			RecommendedRandomCount = 2,
			MainSchemeStage1Options = new List<string> { "Art Museum Heist", "Raft Breakout", "The Getaway", "Stop the Presses", "Protection Racket" },
			MainSchemeStage2Options = new List<string>()
		},
		new SimpleVillain
		{
			Id = "kraven-the-hunter",
			Name = "Kraven the Hunter",
			RecommendedRandomCount = 2,
			MainSchemeStage1Options = new List<string> { "Art Museum Heist", "Raft Breakout", "The Getaway", "Stop the Presses", "Protection Racket" },
			MainSchemeStage2Options = new List<string>()
		},
		new SimpleVillain
		{
			Id = "last-call-at-josies",
			Name = "Last Call at Josie's",
			RecommendedRandomCount = 2,
			PreselectedModules = new List<string> { "cops", "the-owl" }
		},
		new SimpleVillain
		{
			Id = "witness-for-the-prosecution",
			Name = "Witness for the Prosecution",
			RecommendedRandomCount = 2,
			PreselectedModules = new List<string> { "the-owl", "tracksuit-mafia" }
		},
		new SimpleVillain
		{
			Id = "grid-down",
			Name = "Grid Down",
			RecommendedRandomCount = 2,
			PreselectedModules = new List<string> { "disasters", "cops" }
		},
		new SimpleVillain
		{
			Id = "hostile-takeover",
			Name = "Turf War",
			SearchAliases = new List<string> { "Hostile Takeover" },
			RecommendedRandomCount = 2,
			PreselectedModules = new List<string> { "tracksuit-mafia", "tombstone" }
		},
		new SimpleVillain
		{
			Id = "ravencroft-session",
			Name = "Ravencroft Session",
			RecommendedRandomCount = 2,
			PreselectedModules = new List<string> { "cops", "disasters" }
		},
		new SimpleVillain
		{
			Id = "the-sit-down",
			Name = "The Sit-Down",
			RecommendedRandomCount = 2,
			PreselectedModules = new List<string> { "tombstone", "tracksuit-mafia" }
		},
		new SimpleVillain
		{
			Id = "reign-of-terror",
			Name = "Night of the Goblin",
			SearchAliases = new List<string> { "Reign of Terror" },
			RecommendedRandomCount = 2,
			PreselectedModules = new List<string> { "disasters", "drive" }
		},
		new SimpleVillain
		{
			Id = "buy-bust",
			Name = "Buy-Bust",
			RecommendedRandomCount = 2,
			PreselectedModules = new List<string> { "cops", "the-owl" }
		},
		new SimpleVillain
		{
			Id = "the-last-hunt",
			Name = "The Last Hunt",
			RecommendedRandomCount = 2,
			PreselectedModules = new List<string> { "deadly-contraptions", "savage-land" }
		}
	};

	public static List<SimpleModule> Modules { get; } = new List<SimpleModule>
	{
		new SimpleModule
		{
			Id = "bomb-scare",
			Name = "Bomb Scare"
		},
		new SimpleModule
		{
			Id = "masters-of-evil",
			Name = "Masters of Evil"
		},
		new SimpleModule
		{
			Id = "under-attack",
			Name = "Under Attack"
		},
		new SimpleModule
		{
			Id = "legions-of-hydra",
			Name = "Legions of Hydra"
		},
		new SimpleModule
		{
			Id = "doomsday-chair",
			Name = "The Doomsday Chair"
		},
		new SimpleModule
		{
			Id = "goblin-gimmicks",
			Name = "Goblin Gimmicks"
		},
		new SimpleModule
		{
			Id = "a-mess-of-things",
			Name = "A Mess of Things"
		},
		new SimpleModule
		{
			Id = "power-drain",
			Name = "Power Drain"
		},
		new SimpleModule
		{
			Id = "running-interference",
			Name = "Running Interference"
		},
		new SimpleModule
		{
			Id = "experimental-weapons",
			Name = "Experimental Weapons"
		},
		new SimpleModule
		{
			Id = "hydra-assault",
			Name = "Hydra Assault"
		},
		new SimpleModule
		{
			Id = "hydra-patrol",
			Name = "Hydra Patrol"
		},
		new SimpleModule
		{
			Id = "weapon-master",
			Name = "Weapon Master"
		},
		new SimpleModule
		{
			Id = "master-of-time",
			Name = "Master of Time"
		},
		new SimpleModule
		{
			Id = "anachronauts",
			Name = "Anachronauts"
		},
		new SimpleModule
		{
			Id = "temporal",
			Name = "Temporal"
		},
		new SimpleModule
		{
			Id = "band-of-badoon",
			Name = "Band of Badoon"
		},
		new SimpleModule
		{
			Id = "ship-command",
			Name = "Ship Command"
		},
		new SimpleModule
		{
			Id = "menagerie-medley",
			Name = "Menagerie Medley"
		},
		new SimpleModule
		{
			Id = "galactic-artifacts",
			Name = "Galactic Artifacts"
		},
		new SimpleModule
		{
			Id = "power-stone",
			Name = "Power Stone"
		},
		new SimpleModule
		{
			Id = "space-pirates",
			Name = "Space Pirates"
		},
		new SimpleModule
		{
			Id = "kree-militants",
			Name = "Kree Militants"
		},
		new SimpleModule
		{
			Id = "badoon-headhunter",
			Name = "Badoon Headhunter"
		},
		new SimpleModule
		{
			Id = "kree-fanatic",
			Name = "Kree Fanatic"
		},
		new SimpleModule
		{
			Id = "black-order",
			Name = "Black Order"
		},
		new SimpleModule
		{
			Id = "armies-of-titan",
			Name = "Armies of Titan"
		},
		new SimpleModule
		{
			Id = "children-of-thanos",
			Name = "Children of Thanos"
		},
		new SimpleModule
		{
			Id = "infinity-gauntlet",
			Name = "Infinity Gauntlet"
		},
		new SimpleModule
		{
			Id = "legions-of-hel",
			Name = "Legions of Hel"
		},
		new SimpleModule
		{
			Id = "frost-giants",
			Name = "Frost Giants"
		},
		new SimpleModule
		{
			Id = "enchantress",
			Name = "Enchantress (modular)"
		},
		new SimpleModule
		{
			Id = "beasty-boys",
			Name = "Beasty Boys"
		},
		new SimpleModule
		{
			Id = "brothers-grimm",
			Name = "Brothers Grimm"
		},
		new SimpleModule
		{
			Id = "crossfires-crew",
			Name = "Crossfire's Crew"
		},
		new SimpleModule
		{
			Id = "mister-hyde",
			Name = "Mister Hyde"
		},
		new SimpleModule
		{
			Id = "ransacked-armory",
			Name = "Ransacked Armory"
		},
		new SimpleModule
		{
			Id = "sinister-syndicate",
			Name = "Sinister Syndicate"
		},
		new SimpleModule
		{
			Id = "state-of-emergency",
			Name = "State of Emergency"
		},
		new SimpleModule
		{
			Id = "streets-of-mayhem",
			Name = "Streets of Mayhem"
		},
		new SimpleModule
		{
			Id = "wrecking-crew",
			Name = "Wrecking Crew (modular)"
		},
		new SimpleModule
		{
			Id = "city-in-chaos",
			Name = "City in Chaos"
		},
		new SimpleModule
		{
			Id = "down-to-earth",
			Name = "Down to Earth"
		},
		new SimpleModule
		{
			Id = "goblin-gear",
			Name = "Goblin Gear"
		},
		new SimpleModule
		{
			Id = "guerilla-tactics",
			Name = "Guerrilla Tactics"
		},
		new SimpleModule
		{
			Id = "osborn-tech",
			Name = "Osborn Tech"
		},
		new SimpleModule
		{
			Id = "personal-nightmare",
			Name = "Personal Nightmare"
		},
		new SimpleModule
		{
			Id = "sinister-assault",
			Name = "Sinister Assault"
		},
		new SimpleModule
		{
			Id = "symbiotic-strength",
			Name = "Symbiotic Strength"
		},
		new SimpleModule
		{
			Id = "whispers-of-paranoia",
			Name = "Whispers of Paranoia"
		},
		new SimpleModule
		{
			Id = "armadillo",
			Name = "Armadillo"
		},
		new SimpleModule
		{
			Id = "zzzax",
			Name = "Zzzax"
		},
		new SimpleModule
		{
			Id = "the-inheritors",
			Name = "The Inheritors"
		},
		new SimpleModule
		{
			Id = "iron-spiders-sinister-six",
			Name = "Iron Spider's Sinister Six"
		},
		new SimpleModule
		{
			Id = "brotherhood",
			Name = "Brotherhood"
		},
		new SimpleModule
		{
			Id = "mystique",
			Name = "Mystique"
		},
		new SimpleModule
		{
			Id = "zero-tolerance",
			Name = "Zero Tolerance"
		},
		new SimpleModule
		{
			Id = "sentinels",
			Name = "Sentinels"
		},
		new SimpleModule
		{
			Id = "acolytes",
			Name = "Acolytes"
		},
		new SimpleModule
		{
			Id = "future-past",
			Name = "Future Past"
		},
		new SimpleModule
		{
			Id = "crime",
			Name = "Crime"
		},
		new SimpleModule
		{
			Id = "fantasy",
			Name = "Fantasy"
		},
		new SimpleModule
		{
			Id = "horror",
			Name = "Horror"
		},
		new SimpleModule
		{
			Id = "sci-fi",
			Name = "Sci-Fi"
		},
		new SimpleModule
		{
			Id = "sitcom",
			Name = "Sitcom"
		},
		new SimpleModule
		{
			Id = "western",
			Name = "Western"
		},
		new SimpleModule
		{
			Id = "longshot",
			Name = "Longshot"
		},
		new SimpleModule
		{
			Id = "deathstrike",
			Name = "Deathstrike"
		},
		new SimpleModule
		{
			Id = "shadow-king",
			Name = "Shadow King"
		},
		new SimpleModule
		{
			Id = "exodus",
			Name = "Exodus"
		},
		new SimpleModule
		{
			Id = "reavers",
			Name = "Reavers"
		},
		new SimpleModule
		{
			Id = "military-grade",
			Name = "Military Grade"
		},
		new SimpleModule
		{
			Id = "mutant-slayers",
			Name = "Mutant Slayers"
		},
		new SimpleModule
		{
			Id = "nasty-boys",
			Name = "Nasty Boys"
		},
		new SimpleModule
		{
			Id = "black-tom-cassidy",
			Name = "Black Tom Cassidy"
		},
		new SimpleModule
		{
			Id = "flight",
			Name = "Flight"
		},
		new SimpleModule
		{
			Id = "super-strength",
			Name = "Super Strength"
		},
		new SimpleModule
		{
			Id = "telepathy",
			Name = "Telepathy"
		},
		new SimpleModule
		{
			Id = "extreme-measures",
			Name = "Extreme Measures"
		},
		new SimpleModule
		{
			Id = "mutant-insurrection",
			Name = "Mutant Insurrection"
		},
		new SimpleModule
		{
			Id = "infinites",
			Name = "Infinites"
		},
		new SimpleModule
		{
			Id = "dystopian-nightmare",
			Name = "Dystopian Nightmare"
		},
		new SimpleModule
		{
			Id = "hounds",
			Name = "Hounds"
		},
		new SimpleModule
		{
			Id = "dark-riders",
			Name = "Dark Riders"
		},
		new SimpleModule
		{
			Id = "savage-land",
			Name = "Savage Land"
		},
		new SimpleModule
		{
			Id = "genosha",
			Name = "Genosha"
		},
		new SimpleModule
		{
			Id = "blue-moon",
			Name = "Blue Moon"
		},
		new SimpleModule
		{
			Id = "falling-moon",
			Name = "Falling Moon"
		},
		new SimpleModule
		{
			Id = "lethal-legion-playtest",
			Name = "Lethal Legion (Playtest)"
		},
		new SimpleModule
		{
			Id = "wilds-of-hyrule",
			Name = "Wilds of Hyrule (Custom)"
		},
		new SimpleModule
		{
			Id = "uptown-expansion",
			Name = "Uptown Expansion (The Big Apple)"
		},
		new SimpleModule
		{
			Id = "swat-team",
			Name = "SWAT Team (Custom)"
		},
		new SimpleModule
		{
			Id = "the-syndicate",
			Name = "The Syndicate (Custom)"
		},
		new SimpleModule
		{
			Id = "capo-of-the-past",
			Name = "Capo of the Past (Custom)"
		},
		new SimpleModule
		{
			Id = "hobgoblin-underling",
			Name = "Hobgoblin (Underling, Punishment)"
		},
		new SimpleModule
		{
			Id = "jigsaw-underling",
			Name = "Jigsaw (Underling, Punishment)"
		},
		new SimpleModule
		{
			Id = "bullseye-underling",
			Name = "Bullseye (Underling, Punishment)"
		},
		new SimpleModule
		{
			Id = "electro-underling",
			Name = "Electro (Underling, Punishment)"
		},
		new SimpleModule
		{
			Id = "hammerhead-underling",
			Name = "Hammerhead (Underling, Punishment)"
		},
		new SimpleModule
		{
			Id = "purple-man-underling",
			Name = "Purple Man (Underling, Punishment)"
		},
		new SimpleModule
		{
			Id = "typhoid-mary-underling",
			Name = "Typhoid Mary (Underling, Punishment)"
		},
		new SimpleModule
		{
			Id = "scorpion-underling",
			Name = "Scorpion (Underling, Punishment)"
		},
		new SimpleModule
		{
			Id = "kraven-the-hunter-underling",
			Name = "Kraven the Hunter (Underling, Punishment)"
		},
		new SimpleModule
		{
			Id = "punishers-hit-list",
			Name = "Punisher's Hit List (Custom)"
		},
		new SimpleModule
		{
			Id = "punishers-armory",
			Name = "Punisher's Armory (Custom)"
		},
		new SimpleModule
		{
			Id = "hiss-teria",
			Name = "Hiss-teria (Custom)"
		},
		new SimpleModule
		{
			Id = "skrull-society",
			Name = "Skrull Society (Custom)"
		},
		new SimpleModule
		{
			Id = "army-of-skrulls",
			Name = "Army of Skrulls (Custom)"
		},
		new SimpleModule
		{
			Id = "kree-skrull-war",
			Name = "Kree-Skrull War (Custom)"
		},
		new SimpleModule
		{
			Id = "billy-kincaid",
			Name = "Billy Kincaid (Custom)"
		},
		new SimpleModule
		{
			Id = "orchis",
			Name = "Orchis (Custom)"
		},
		new SimpleModule
		{
			Id = "cost-of-power",
			Name = "Cost of Power (Custom)"
		},
		new SimpleModule
		{
			Id = "supernovas",
			Name = "Supernovas (Custom)"
		},
		new SimpleModule
		{
			Id = "post-human-invasion",
			Name = "Post-Human Invasion (Custom)"
		},
		new SimpleModule
		{
			Id = "vault-hazards",
			Name = "Vault Hazards (Custom)"
		},
		new SimpleModule
		{
			Id = "new-revengers",
			Name = "New Revengers (Custom)"
		},
		new SimpleModule
		{
			Id = "no-happy-endings",
			Name = "No Happy Endings (Custom)"
		},
		new SimpleModule
		{
			Id = "metal-over-meat",
			Name = "Metal Over Meat (Custom)"
		},
		new SimpleModule
		{
			Id = "concrete-jungle",
			Name = "Concrete Jungle (Custom)"
		},
		new SimpleModule
		{
			Id = "rock-the-block",
			Name = "Rock the Block (Custom)"
		},
		new SimpleModule
		{
			Id = "grimm-troupe",
			Name = "Grimm Troupe (Custom)"
		},
		new SimpleModule
		{
			Id = "hive-knight",
			Name = "Hive Knight (Custom)"
		},
		new SimpleModule
		{
			Id = "the-hive",
			Name = "The Hive (Custom)"
		},
		new SimpleModule
		{
			Id = "the-show-must-go-on",
			Name = "The Show Must Go On (Custom)"
		},
		new SimpleModule
		{
			Id = "traitor-lord",
			Name = "Traitor Lord (Custom)"
		},
		new SimpleModule
		{
			Id = "watcher-knight",
			Name = "Watcher Knight (Custom)"
		},
		new SimpleModule
		{
			Id = "perfection",
			Name = "Perfection (Custom)"
		},
		new SimpleModule
		{
			Id = "hellfire-conclave",
			Name = "Hellfire Conclave (Custom)"
		},
		new SimpleModule
		{
			Id = "psionic-delusion",
			Name = "Psionic Delusion (Custom)"
		},
		new SimpleModule
		{
			Id = "negasonic-teenage-warhead",
			Name = "Negasonic Teenage Warhead (Custom)"
		},
		new SimpleModule
		{
			Id = "immensity",
			Name = "Immensity (Custom)"
		},
		new SimpleModule
		{
			Id = "sebastian-shaw",
			Name = "Sebastian Shaw (Custom)"
		},
		new SimpleModule
		{
			Id = "mind-control",
			Name = "Mind Control (Custom)"
		},
		new SimpleModule
		{
			Id = "mutant-extinction-agenda",
			Name = "Mutant Extinction Agenda (Custom)"
		},
		new SimpleModule
		{
			Id = "shadow-of-the-foot",
			Name = "Shadow of the Foot (Custom)"
		},
		new SimpleModule
		{
			Id = "chunin",
			Name = "Chunin (Custom)"
		},
		new SimpleModule
		{
			Id = "foot-goon-squad",
			Name = "Foot Goon Squad (Custom)"
		},
		new SimpleModule
		{
			Id = "cyber-swarm",
			Name = "Cyber Swarm (Custom)"
		},
		new SimpleModule
		{
			Id = "high-speed",
			Name = "High Speed (Custom)"
		},
		new SimpleModule
		{
			Id = "security-protocol",
			Name = "Security Protocol (Custom)"
		},
		new SimpleModule
		{
			Id = "standard-minions",
			Name = "Standard Minions (Custom)"
		},
		new SimpleModule
		{
			Id = "omega-sentinel",
			Name = "Omega Sentinel (Custom)"
		},
		new SimpleModule
		{
			Id = "tmnt-standard",
			Name = "TMNT Standard (Custom)"
		},
		new SimpleModule
		{
			Id = "tmnt-expert",
			Name = "TMNT Expert (Custom)"
		},
		new SimpleModule
		{
			Id = "exe-standard",
			Name = "EXE Standard (Custom)"
		},
		new SimpleModule
		{
			Id = "exe-expert",
			Name = "EXE Expert (Custom)"
		},
		new SimpleModule
		{
			Id = "sentinels-ii",
			Name = "Sentinels II (Custom)"
		},
		new SimpleModule
		{
			Id = "his-game",
			Name = "His Game (Custom)"
		},
		new SimpleModule
		{
			Id = "circus-babys-rental",
			Name = "Circus Baby's Rental (Custom)"
		},
		new SimpleModule
		{
			Id = "a-mess-of-things-ii",
			Name = "A Mess of Things (II) (Custom)"
		},
		new SimpleModule
		{
			Id = "glamrocks",
			Name = "Glamrocks (Custom)"
		},
		new SimpleModule
		{
			Id = "blood-hunt",
			Name = "Blood Hunt (Custom)"
		},
		new SimpleModule
		{
			Id = "fazbears-fright",
			Name = "Fazbear's Fright (Custom)"
		},
		new SimpleModule
		{
			Id = "dardvan-sect",
			Name = "Dard'van Sect (Custom)"
		},
		new SimpleModule
		{
			Id = "shaper-of-worlds",
			Name = "Shaper of Worlds (Custom)"
		},
		new SimpleModule
		{
			Id = "skrull-elite-crusader",
			Name = "Skrull Elite - Crusader (Custom)"
		},
		new SimpleModule
		{
			Id = "skrull-elite-jazinda",
			Name = "Skrull Elite - Jazinda (Custom)"
		},
		new SimpleModule
		{
			Id = "skrull-elite-skymax",
			Name = "Skrull Elite - Skymax (Custom)"
		},
		new SimpleModule
		{
			Id = "skrull-elite-war-skrull",
			Name = "Skrull Elite - War Skrull (Custom)"
		},
		new SimpleModule
		{
			Id = "skrull-elite-xavin",
			Name = "Skrull Elite - Xavin (Custom)"
		},
		new SimpleModule
		{
			Id = "blackheart",
			Name = "Blackheart (Custom)"
		},
		new SimpleModule
		{
			Id = "damned",
			Name = "Damned (Custom)"
		},
		new SimpleModule
		{
			Id = "corruptive-offers",
			Name = "Corruptive Offers (Custom)"
		},
		new SimpleModule
		{
			Id = "mother-of-demons",
			Name = "Mother of Demons (Custom)"
		},
		new SimpleModule
		{
			Id = "merged-sentry",
			Name = "Merged Sentry (Custom)"
		},
		new SimpleModule
		{
			Id = "mad-titan",
			Name = "Mad Titan (Custom)"
		},
		new SimpleModule
		{
			Id = "heralds-of-galactus",
			Name = "Heralds of Galactus (Custom)"
		},
		new SimpleModule
		{
			Id = "twisted-killers",
			Name = "Twisted Killers (Custom)"
		},
		new SimpleModule
		{
			Id = "doombot-factory",
			Name = "Doombot Factory (Custom)"
		},
		new SimpleModule
		{
			Id = "nuclear-threat",
			Name = "Nuclear Threat (Custom)"
		},
		new SimpleModule
		{
			Id = "possession",
			Name = "Possession (Custom)"
		},
		new SimpleModule
		{
			Id = "vibranium-heist",
			Name = "Vibranium Heist (Custom)"
		},
		new SimpleModule
		{
			Id = "send-a-message",
			Name = "Send a Message (Custom)"
		},
		new SimpleModule
		{
			Id = "spotworld",
			Name = "Spotworld (Custom)"
		},
		new SimpleModule
		{
			Id = "cognitive-overload",
			Name = "Cognitive Overload (Custom)"
		},
		new SimpleModule
		{
			Id = "superior-masters",
			Name = "Superior Masters (Custom)"
		},
		new SimpleModule
		{
			Id = "hostile-takeover-ii",
			Name = "Hostile Takeover II (Custom)"
		},
		new SimpleModule
		{
			Id = "black-priestess",
			Name = "Black Priestess (Custom)"
		},
		new SimpleModule
		{
			Id = "moira-x",
			Name = "Moira X (Custom)"
		},
		new SimpleModule
		{
			Id = "bar-sinister",
			Name = "Bar Sinister (Custom)"
		},
		new SimpleModule
		{
			Id = "pym-particle-flux",
			Name = "Pym Particle Flux"
		},
		new SimpleModule
		{
			Id = "ultrons-avengers",
			Name = "Ultron's Avengers"
		},
		new SimpleModule
		{
			Id = "celestial-tech",
			Name = "Celestial Tech"
		},
		new SimpleModule
		{
			Id = "clan-akkaba",
			Name = "Clan Akkaba"
		},
		new SimpleModule
		{
			Id = "sauron",
			Name = "Sauron"
		},
		new SimpleModule
		{
			Id = "arcade",
			Name = "Arcade"
		},
		new SimpleModule
		{
			Id = "crazy-gang",
			Name = "Crazy Gang"
		},
		new SimpleModule
		{
			Id = "hellfire",
			Name = "Hellfire"
		},
		new SimpleModule
		{
			Id = "aim-abduction",
			Name = "A.I.M. Abduction"
		},
		new SimpleModule
		{
			Id = "aim-science",
			Name = "A.I.M. Science"
		},
		new SimpleModule
		{
			Id = "batrocs-brigade",
			Name = "Batroc's Brigade"
		},
		new SimpleModule
		{
			Id = "scientist-supreme",
			Name = "Scientist Supreme"
		},
		new SimpleModule
		{
			Id = "gravitational-pull",
			Name = "Gravitational Pull"
		},
		new SimpleModule
		{
			Id = "hard-sound",
			Name = "Hard Sound"
		},
		new SimpleModule
		{
			Id = "pale-little-spider",
			Name = "Pale Little Spider"
		},
		new SimpleModule
		{
			Id = "power-of-the-atom",
			Name = "Power of the Atom"
		},
		new SimpleModule
		{
			Id = "supersonic",
			Name = "Supersonic"
		},
		new SimpleModule
		{
			Id = "the-leaper",
			Name = "The Leaper"
		},
		new SimpleModule
		{
			Id = "shield",
			Name = "S.H.I.E.L.D."
		},
		new SimpleModule
		{
			Id = "extreme-risk",
			Name = "Extreme Risk"
		},
		new SimpleModule
		{
			Id = "growing-strong",
			Name = "Growing Strong"
		},
		new SimpleModule
		{
			Id = "techno",
			Name = "Techno"
		},
		new SimpleModule
		{
			Id = "whiteout",
			Name = "Whiteout"
		},
		new SimpleModule
		{
			Id = "trickster-magic",
			Name = "Trickster Magic"
		},
		new SimpleModule
		{
			Id = "mighty-avengers",
			Name = "Mighty Avengers"
		},
		new SimpleModule
		{
			Id = "the-initiative",
			Name = "The Initiative"
		},
		new SimpleModule
		{
			Id = "maria-hill-cw",
			Name = "Maria Hill (Civil War)"
		},
		new SimpleModule
		{
			Id = "dangerous-recruits",
			Name = "Dangerous Recruits"
		},
		new SimpleModule
		{
			Id = "cape-killer",
			Name = "Cape-Killer"
		},
		new SimpleModule
		{
			Id = "martial-law",
			Name = "Martial Law"
		},
		new SimpleModule
		{
			Id = "heroes-for-hire",
			Name = "Heroes for Hire"
		},
		new SimpleModule
		{
			Id = "paladin",
			Name = "Paladin"
		},
		new SimpleModule
		{
			Id = "new-avengers",
			Name = "New Avengers"
		},
		new SimpleModule
		{
			Id = "secret-avengers",
			Name = "Secret Avengers"
		},
		new SimpleModule
		{
			Id = "namor",
			Name = "Namor"
		},
		new SimpleModule
		{
			Id = "atlanteans",
			Name = "Atlanteans"
		},
		new SimpleModule
		{
			Id = "spiderman-cw",
			Name = "Spider-Man (Civil War)"
		},
		new SimpleModule
		{
			Id = "defenders",
			Name = "Defenders"
		},
		new SimpleModule
		{
			Id = "hellskitchen",
			Name = "Heck's Kitchen"
		},
		new SimpleModule
		{
			Id = "cloak-and-dagger",
			Name = "Cloak & Dagger"
		},
		new SimpleModule
		{
			Id = "shield-ops",
			Name = "S.H.I.E.L.D. Ops"
		},
		new SimpleModule
		{
			Id = "thunderbolts-cw",
			Name = "Thunderbolts (Civil War)"
		},
		new SimpleModule
		{
			Id = "taskmaster-cw",
			Name = "Taskmaster (Civil War)"
		},
		new SimpleModule
		{
			Id = "deadly-duo",
			Name = "Deadly Duo"
		},
		new SimpleModule
		{
			Id = "young-avengers",
			Name = "Young Avengers"
		},
		new SimpleModule
		{
			Id = "scarlet-twins",
			Name = "Scarlet Twins"
		},
		new SimpleModule
		{
			Id = "moon-knight",
			Name = "Moon Knight"
		},
		new SimpleModule
		{
			Id = "royal-guard",
			Name = "Royal Guard"
		},
		new SimpleModule
		{
			Id = "all-versus-all",
			Name = "All Versus All"
		},
		new SimpleModule
		{
			Id = "hope-summers",
			Name = "Hope Summers"
		},
		new SimpleModule
		{
			Id = "prelates",
			Name = "Prelates"
		},
		new SimpleModule
		{
			Id = "shield-executive-board",
			Name = "S.H.I.E.L.D. Executive Board"
		},
		new SimpleModule
		{
			Id = "disasters",
			Name = "Disasters"
		},
		new SimpleModule
		{
			Id = "tracksuit-mafia",
			Name = "Tracksuit Mafia"
		},
		new SimpleModule
		{
			Id = "tombstone",
			Name = "Tombstone"
		},
		new SimpleModule
		{
			Id = "cops",
			Name = "Cops"
		},
		new SimpleModule
		{
			Id = "the-owl",
			Name = "The Owl"
		},
		new SimpleModule
		{
			Id = "drive",
			Name = "Drive"
		},
		new SimpleModule
		{
			Id = "ninja-swarm",
			Name = "Ninja Swarm"
		},
		new SimpleModule
		{
			Id = "deadly-contraptions",
			Name = "Deadly Contraptions"
		},
		new SimpleModule
		{
			Id = "black-flower",
			Name = "Black Flower"
		},
		new SimpleModule
		{
			Id = "nemesis-spider-man",
			Name = "Spider-Man Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-captain-marvel",
			Name = "Captain Marvel Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-she-hulk",
			Name = "She-Hulk Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-iron-man",
			Name = "Iron Man Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-black-panther",
			Name = "Black Panther Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-captain-america",
			Name = "Captain America Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ms-marvel",
			Name = "Ms. Marvel Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-thor",
			Name = "Thor Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-black-widow",
			Name = "Black Widow Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-doctor-strange",
			Name = "Doctor Strange Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-hulk",
			Name = "Hulk Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-daredevil",
			Name = "Daredevil Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-echo",
			Name = "Echo Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-jessica-jones",
			Name = "Jessica Jones Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-luke-cage",
			Name = "Luke Cage Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-hawkeye",
			Name = "Hawkeye Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-spider-woman",
			Name = "Spider-Woman Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ant-man",
			Name = "Ant-Man Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-wasp",
			Name = "Wasp Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-quicksilver",
			Name = "Quicksilver Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-scarlet-witch",
			Name = "Scarlet Witch Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-groot",
			Name = "Groot Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-rocket-raccoon",
			Name = "Rocket Raccoon Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-star-lord",
			Name = "Star-Lord Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-gamora",
			Name = "Gamora Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-drax",
			Name = "Drax Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-venom",
			Name = "Venom Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-spectrum",
			Name = "Spectrum Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-adam-warlock",
			Name = "Adam Warlock Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-nebula",
			Name = "Nebula Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-war-machine",
			Name = "War Machine Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-valkyrie",
			Name = "Valkyrie Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-vision",
			Name = "Vision Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ghost-spider",
			Name = "Ghost-Spider Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-spider-man-miles-morales",
			Name = "Spider-Man (Miles Morales) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-nova",
			Name = "Nova Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ironheart",
			Name = "Ironheart Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-spider-ham",
			Name = "Spider-Ham Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-spdr",
			Name = "SP//dr Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-colossus",
			Name = "Colossus Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-shadowcat",
			Name = "Shadowcat Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-cyclops",
			Name = "Cyclops Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-phoenix",
			Name = "Phoenix Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-wolverine",
			Name = "Wolverine Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-storm",
			Name = "Storm Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-gambit",
			Name = "Gambit Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-rogue",
			Name = "Rogue Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-cable",
			Name = "Cable Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-domino",
			Name = "Domino Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-psylocke",
			Name = "Psylocke Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-angel",
			Name = "Angel Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-x23",
			Name = "X-23 Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-deadpool",
			Name = "Deadpool Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-bishop",
			Name = "Bishop Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-magik",
			Name = "Magik Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-iceman",
			Name = "Iceman Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-jubilee",
			Name = "Jubilee Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-nightcrawler",
			Name = "Nightcrawler Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-magneto-hero",
			Name = "Magneto Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-maria-hill-hero",
			Name = "Maria Hill Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-nick-fury",
			Name = "Nick Fury Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-black-panther-shuri",
			Name = "Black Panther (Shuri) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-silk",
			Name = "Silk Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-falcon",
			Name = "Falcon Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-winter-soldier",
			Name = "Winter Soldier Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-hulkling",
			Name = "Hulkling Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-brawn",
			Name = "Brawn Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-guardsman",
			Name = "Guardsman Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-warpath",
			Name = "Warpath Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-tigra",
			Name = "Tigra Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-wonder-man",
			Name = "Wonder Man Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-hercules",
			Name = "Hercules Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-mantis",
			Name = "Mantis Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-moon-knight",
			Name = "Moon Knight Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-white-tiger",
			Name = "White Tiger Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-carnage",
			Name = "Carnage Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-sentry",
			Name = "Sentry Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-silver-surfer",
			Name = "Silver Surfer Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-scream-silence",
			Name = "Scream/Silence Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ghost-rider-johnny-blaze",
			Name = "Ghost Rider (Johnny Blaze) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-war-thor",
			Name = "War Thor Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-red-hulk-heat",
			Name = "Red Hulk (Heat) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-red-hulk-radiation",
			Name = "Red Hulk (Radiation) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-gunslinger-spawn",
			Name = "Gunslinger Spawn Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-twisted-fate",
			Name = "Twisted Fate Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-alligator-loki",
			Name = "Alligator Loki Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ice",
			Name = "Ice Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-moondragon",
			Name = "Moondragon Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-sasquatch",
			Name = "Sasquatch Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-katana",
			Name = "Katana Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-sentinel",
			Name = "Sentinel Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-white-tiger-ava-ayala",
			Name = "White Tiger (Ava Ayala) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-elemental-hero-neos",
			Name = "Elemental HERO Neos Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-dungeon-crawler-carl",
			Name = "Dungeon Crawler Carl Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-spirit-rider",
			Name = "Spirit Rider Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ultimate-armor",
			Name = "Ultimate Armor Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ultimate-maystorm",
			Name = "Ultimate Maystorm Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ultimate-spider-man",
			Name = "Ultimate Spider-Man Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-crossbones-brock-rumlow",
			Name = "Crossbones (Brock Rumlow) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-infamous-iron-man",
			Name = "Infamous Iron Man Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-mighty-thor",
			Name = "Mighty Thor Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-blade",
			Name = "Blade Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-sabretooth-victor-creed",
			Name = "Sabretooth (Victor Creed) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-sabretooth-victor-creed-forge",
			Name = "Sabretooth (Victor Creed) Nemesis (Forge)",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-conan",
			Name = "Conan Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-predator",
			Name = "Predator Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-predator-chopper",
			Name = "Predator Nemesis (Chopper)",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-red-sonja",
			Name = "Red Sonja Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-thanos-mad-titan",
			Name = "Thanos (Mad Titan) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-sakaarson",
			Name = "Sakaarson Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-hulk-inner-demon",
			Name = "Hulk (Inner Demon) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ultimate-winter-soldier",
			Name = "Ultimate Winter Soldier Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ajani-goldmane",
			Name = "Ajani Goldmane Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-she-spawn",
			Name = "She-Spawn Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ultimate-black-panther",
			Name = "Ultimate Black Panther Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ultimate-killmonger",
			Name = "Ultimate Killmonger Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ultimate-green-goblin",
			Name = "Ultimate Green Goblin Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-robocop",
			Name = "RoboCop Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-judge-dredd",
			Name = "Judge Dredd Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-weapon-h",
			Name = "Weapon-H Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-talisman",
			Name = "Talisman Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-black-knight",
			Name = "Black Knight Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-dr-mirage",
			Name = "Dr. Mirage Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-grifter",
			Name = "Grifter Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-quake-daisy-johnson",
			Name = "Quake (Daisy Johnson) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-thor-jane-foster",
			Name = "Thor (Jane Foster) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-cosmic-ghost-rider-sequence",
			Name = "Cosmic Ghost Rider (Sequence) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-raphael",
			Name = "Raphael Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ultimate-doom",
			Name = "Ultimate Doom Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ultimate-captain-america",
			Name = "Ultimate Captain America Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-the-knight",
			Name = "The Knight Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-weapon-x",
			Name = "Weapon X Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-venom-eddie-brock",
			Name = "Venom (Eddie Brock) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-doomsday",
			Name = "Doomsday Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-punisher-frank-castle",
			Name = "Punisher (Frank Castle) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-v-valerie",
			Name = "V (Valerie) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-immortal-hulk",
			Name = "Immortal Hulk Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-leonardo",
			Name = "Leonardo Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-king-drasil",
			Name = "King Drasil Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-absolute-batman",
			Name = "Absolute Batman Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-absolute-flash",
			Name = "Absolute Flash Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-absolute-wonder-woman",
			Name = "Absolute Wonder Woman Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-absolute-superman",
			Name = "Absolute Superman Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-spider-punisher",
			Name = "Spider-Punisher Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-atrocitus",
			Name = "Atrocitus Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-omega-red",
			Name = "Omega Red Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-punisher-war-journal",
			Name = "Punisher (War Journal) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-jason-voorhees",
			Name = "Jason Voorhees Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-hawkgirl",
			Name = "Hawkgirl Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-x-23-laura-kinney",
			Name = "X-23 (Laura Kinney) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-beast-boy",
			Name = "Beast Boy Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-miss-martian",
			Name = "Miss Martian Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-lobo",
			Name = "Lobo Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-supergirl",
			Name = "Supergirl Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-martian-manhunter",
			Name = "Martian Manhunter Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-superman-solar-overdrive",
			Name = "Superman (Solar Overdrive) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-cyborg",
			Name = "Cyborg Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-batgirl",
			Name = "Batgirl Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-nightwing",
			Name = "Nightwing Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-green-arrow-sealed",
			Name = "Green Arrow (Sealed) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-aquaman",
			Name = "Aquaman Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-red-hood",
			Name = "Red Hood Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-incredible-hulk",
			Name = "The Incredible Hulk Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-hellverine",
			Name = "Hellverine Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-taskmaster-anthony-masters",
			Name = "Taskmaster (Anthony Masters) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-power-girl",
			Name = "Power Girl Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-batman-thomas-wayne",
			Name = "Batman (Thomas Wayne) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-hulkbuster",
			Name = "Hulkbuster Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-cosmic-ghost-rider",
			Name = "Cosmic Ghost Rider Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-moonstone",
			Name = "Moonstone Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-superior-iron-man",
			Name = "Superior Iron Man Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-chainsaw-man",
			Name = "Chainsaw Man Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ahri",
			Name = "Ahri Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-elphelt-valentine",
			Name = "Elphelt Valentine Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-007",
			Name = "007 Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-darkhawk",
			Name = "Darkhawk Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-howard-the-duck",
			Name = "Howard the Duck Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-black-canary",
			Name = "Black Canary Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-flash-gordon",
			Name = "Flash Gordon Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-godzilla",
			Name = "Godzilla Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-steel",
			Name = "Steel Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-witcher",
			Name = "Witcher Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-juggernaut-priority-targets",
			Name = "Juggernaut (Priority Targets) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ebony-maw-black-order",
			Name = "Ebony Maw (Black Order) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-dazzler",
			Name = "Dazzler Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-bloodshot",
			Name = "Bloodshot Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-wonder-woman-sealed",
			Name = "Wonder Woman (Sealed) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-wonder-man-pacifist",
			Name = "Wonder Man (Pacifist) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-etrigan",
			Name = "Etrigan Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-the-flash-barry-allen",
			Name = "The Flash (Barry Allen) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-haunt",
			Name = "Haunt Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-spider-man-fake-red",
			Name = "Spider-Man Fake Red Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-ironcat",
			Name = "Iron Cat Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-goku",
			Name = "Goku Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-frieza",
			Name = "Frieza Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-hit-dbs",
			Name = "Hit (DBS) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-penance-robbie-baldwin",
			Name = "Penance (Robbie Baldwin) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-thorkingofasgard",
			Name = "Thor (King of Asgard) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-vegeta-dbz",
			Name = "Vegeta (DBZ) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-cell-dbz",
			Name = "Cell (DBZ) Nemesis",
			IsNemesis = true
		},
		new SimpleModule
		{
			Id = "nemesis-broly-dbs",
			Name = "Broly (DBS) Nemesis",
			IsNemesis = true
		}
	};

	public static bool IsCustomModule(SimpleModule m)
	{
		if (!m.Name.Contains("(Custom)", StringComparison.OrdinalIgnoreCase) && !PlaytestModuleIds.Contains(m.Id))
		{
			return CustomModuleIds.Contains(m.Id);
		}
		return true;
	}

	public static bool IsCustomVillain(SimpleVillain v)
	{
		if (!CustomVillainIds.Contains(v.Id))
		{
			return v.DefaultModules.Concat(v.PreselectedModules).Concat(v.SetAsideModules).Any((string id) =>
			{
				SimpleModule simpleModule = Modules.FirstOrDefault((SimpleModule m) => m.Id == id);
				return simpleModule != null && IsCustomModule(simpleModule);
			});
		}
		return true;
	}
}
