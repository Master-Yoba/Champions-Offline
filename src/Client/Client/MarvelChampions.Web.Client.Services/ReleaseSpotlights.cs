using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.Home.V2.Spotlights;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Services;

public static class ReleaseSpotlights
{
	public sealed record Spotlight(string Key, string Title, Type Component, string Summary, string ArtCode, string Name, string Eyebrow, string Theme)
	{
		public bool IsCustom
		{
			get
			{
				if (!Eyebrow.StartsWith("Custom", StringComparison.OrdinalIgnoreCase))
				{
					return Eyebrow.StartsWith("Fan ", StringComparison.OrdinalIgnoreCase);
				}
				return true;
			}
		}
	}

	private static readonly OneShot? NewestOneShot = OneShotCatalog.All.FirstOrDefault();

	public static readonly IReadOnlyList<Spotlight> All = new Spotlight[84]
	{
		new Spotlight("dreadheart-dec10", "8 heroes from Dreadheart are here", typeof(DreadheartDec10Spotlight), "Goku, Vegeta, Frieza, Cell, Broly, Hit, Penance and Thor (King of Asgard).", "GKU1A.png", "Dreadheart", "Custom heroes · by Dreadheart", "dreadheart"),
		new Spotlight("dazzler", "Dazzler is here", typeof(DazzlerSpotlight), "Lord_Havok's Alison Blaire builds a Setlist of Songs, plus a pack of Song cards for any hero.", "DZL0A.png", "Dazzler", "Custom hero and cards · by Lord_Havok and jakxin", "dazzler"),
		new Spotlight("misssugarpink-dec8", "Haunt, V and the Cops and Jobbers pack are here", typeof(MissSugarPinkDec8Spotlight), "2 heroes with precons and nemesis sets, and 31 Officer and Judge cards.", "HNT0A.png", "MissSugarPink", "Custom heroes and cards · by MissSugarPink", "misssugarpink"),
		new Spotlight("leonardo", "Leonardo is here", typeof(LeonardoSpotlight), "Inkwire's Turtle readies a Weapon every round and pays with his Katanas.", "LEO0A.png", "Leonardo", "Custom hero · by Inkwire", "leonardo"),
		new Spotlight("ebony-maw-black-order", "Ebony Maw is here", typeof(EbonyMawSpotlight), "Oxtapuss's Black Order hero. Spells go off when their last invocation counter comes off.", "EBM0A.png", "Ebony Maw", "Custom hero · by Oxtapuss", "ebonymaw"),
		new Spotlight("immortal-hulk", "Immortal Hulk is here", typeof(ImmortalHulkSpotlight), "Epic's Bruce Banner. Devil Hulk only comes out when Time of Day turns to night.", "IMH0B.png", "Immortal Hulk", "Custom hero · by Epic", "immortalhulk"),
		new Spotlight("iron-cat", "Iron Cat is here", typeof(IronCatSpotlight), "Levi's Felicia Hardy, with Tamara Blake as an ally her events exhaust and ready.", "ICT1A.png", "Iron Cat", "Custom hero · by Levi", "ironcat"),
		new Spotlight("king-drasil", "King Drasil is here", typeof(KingDrasilSpotlight), "AquaTama's ally hero with 13 Royal Knights that tuck under him instead of leaving play.", "KDR0A.png", "King Drasil", "Custom hero · by AquaTama", "kingdrasil"),
		new Spotlight("spider-man-fake-red", "Spider-Man Fake Red is here", typeof(SpiderManFakeRedSpotlight), "pebokun's Yu Onomae. Clear \"You're my hero\" and Peter Parker joins as an ally.", "SFR0A.png", "Spider-Man Fake Red", "Custom hero · by pebokun", "fakered"),
		new Spotlight("designhacker-dec8", "2 heroes from Designhacker are here", typeof(DesignhackerDec8Spotlight), "Juggernaut (Priority Targets) and Wonder Man (Pacifist), each with a precon and a nemesis set.", "JGP0A.png", "Designhacker", "Custom heroes · by Designhacker", "designhackerdec8"),
		new Spotlight("blood-hunt", "Blood Hunt is here", typeof(BloodHuntSpotlight), "Champion of Krakoa's modular set. Vampire minions heal under Darkforce Skies, and a possessed Blade hunts you.", "BHT01.png", "Blood Hunt", "Custom modular set · by Champion of Krakoa", "bloodhunt"),
		new Spotlight("dipsome-cards", "19 Ultimate cards from Dipsome are here", typeof(DipsomeCardsSpotlight), "Aspect and basic cards for Earth-6160 heroes, from Thor to Ultimate Avengers.", "DPSX02.png", "Dipsome Ultimate player cards", "Custom player cards · by Dipsome", "ultimates2"),
		new Spotlight("niemandsumpex-cards", "12 Asgard cards from NiemandSumpex are here", typeof(NiemandSumpexCardsSpotlight), "Lady Sif, the Warriors Three and their weapons, and Thor's goats.", "MTHX07.png", "NiemandSumpex player cards", "Custom player cards · by NiemandSumpex", "mightythor"),
		new Spotlight("ripper3-cards", "Little Rascals is here", typeof(Ripper3CardsSpotlight), "Ripper3's Team-Up for Alligator Loki and Honey Badger. Stun and confuse the villain.", "AGLX01.png", "Little Rascals", "Custom player card · by Ripper3", "gatorloki"),
		new Spotlight("rycoran-dec5", "9 heroes from RyCoRan are here", typeof(RyCoRanSpotlight), "007, Ash, Batman 66, Black Canary, Flash Gordon, Godzilla, Howard the Duck, Steel and The Witcher, plus 4 player cards.", "GDZ0A.png", "RyCoRan", "Custom heroes and cards · by RyCoRan", "rycoran"),
		new Spotlight("the-s-factor-dec5", "1 scenario, 7 sets and a hero from The S Factor are here", typeof(TheSFactorDec5Spotlight), "Electro (Power Drain), 7 modular sets, Ouro Kronii and a Captain America ally.", "ELC01.png", "The S Factor", "Custom scenario and hero · by The S Factor", "sfactor"),
		new Spotlight("darkhawk", "Darkhawk is here", typeof(DarkhawkSpotlight), "Designhacker's Chris Powell, switching between Configuration modes.", "DHK01A.png", "Darkhawk", "Custom hero · by Designhacker", "darkhawk"),
		new Spotlight("bloodshot", "Bloodshot is here", typeof(BloodshotSpotlight), "Karmi's hero with no hit points. Damage eats his deck instead.", "BLSH0A.png", "Bloodshot", "Custom hero · by Karmi", "bloodshot"),
		new Spotlight("bubblegum-bitch-dec5", "3 heroes from Bubblegum bitch are here", typeof(BubblegumBitchSpotlight), "Ahri, Chainsaw Man and Elphelt Valentine.", "CSM0A.png", "Bubblegum bitch", "Custom heroes · by Bubblegum bitch", "bubblegum"),
		new Spotlight("es-dc-dec5", "10 DC heroes from ES are here", typeof(EsDcHeroesSpotlight), "Superman (Solar Overdrive), Wonder Woman (Sealed), The Flash (Barry Allen), Etrigan, Cyborg, Batgirl, Nightwing, Green Arrow (Sealed), Red Hood and Aquaman.", "NWG0A.png", "ES", "Custom heroes · by ES", "esdc"),
		new Spotlight("cosmic-ghost-rider-bluehg", "BlueHG's Cosmic Ghost Rider is here", typeof(CosmicGhostRiderBlueHgSpotlight), "Francis Castle. Spend matching resources to hit a minion or clear a side scheme.", "CGB0A.png", "Cosmic Ghost Rider", "Custom hero · by BlueHG", "cgrbluehg"),
		new Spotlight("elsa-bloodstone", "Elsa Bloodstone is here", typeof(ElsaBloodstoneSpotlight), "CptScorp's monster hunter, with her own Monster deck and 3 guns.", "ELB0A.png", "Elsa Bloodstone", "Custom hero · by CptScorp", "elsa"),
		new Spotlight("moonstone", "Moonstone is here", typeof(MoonstoneSpotlight), "jakxin's Karla Sofen, and 7 player cards for Thunderbolts decks.", "MOON0A.png", "Moonstone", "Custom hero and cards · by jakxin", "moonstone"),
		new Spotlight("superior-iron-man", "Superior Iron Man is here", typeof(SuperiorIronManSpotlight), "merlin's Tony Stark. Hurt your own side for wild resources.", "SUI0A.png", "Superior Iron Man", "Custom hero · by merlin", "superiorim"),
		new Spotlight("venomized", "The Venomized aspect is here", typeof(VenomizedSpotlight), "ekAugust's 35-card symbiote aspect for any hero, with Weakness cards in your deck.", "VNM06.png", "Venomized aspect", "Custom aspect · by ekAugust", "venomized"),
		new Spotlight("dipsome-dec4", "3 more heroes from Dipsome are here", typeof(DipsomeDec4Spotlight), "Ultimate Doom, Ultimate Captain America and The Knight, each with a precon and a nemesis set.", "UDM0A.png", "Dipsome", "Custom heroes · by Dipsome", "ultimates2"),
		new Spotlight("punisher-lordmalik", "Punisher (Frank Castle) is here", typeof(LordMalikPunisherSpotlight), "LordMalik's Frank Castle. Take 3 damage to draw a card, and put defeated minions in the victory display.", "LMP0A.png", "Punisher (Frank Castle)", "Custom hero · by LordMalik", "lmpunisher"),
		new Spotlight("pebokun-cards", "2 Spider-Man cards from pebokun are here", typeof(PebokunCardsSpotlight), "Yu Onomae and Giving the Suit Back, for Web-Warrior decks.", "SFRX2.png", "Yu Onomae and Giving the Suit Back", "Custom player cards · by pebokun", "pebokun"),
		new Spotlight("cosmic-ghost-rider-sequence", "Cosmic Ghost Rider (Sequence) is here", typeof(CosmicGhostRiderSequenceSpotlight), "T-Wrecks's Frank Castle. Line up Sequence upgrades and fire them as Cosmic or Hellfire.", "CGS0A.png", "Cosmic Ghost Rider (Sequence)", "Custom hero · by T-Wrecks", "cgrsequence"),
		new Spotlight("raphael", "Raphael is here", typeof(RaphaelSpotlight), "Inkwire's custom hero. Attacks give him rage counters, and rage pays like a physical resource.", "RAF0A.png", "Raphael", "Custom hero · by Inkwire", "raphael"),
		new Spotlight("dreadheart-nov30", "4 heroes from Dreadheart are here", typeof(DreadheartSpotlight), "Skaar (Son of Hulk), Venom (Eddie Brock), Weapon X and Doomsday, each built on its own counters.", "SKR1A.png", "Dreadheart", "Custom heroes · by Dreadheart", "dreadheart"),
		new Spotlight("t-wrecks-nov30", "T-Wrecks's new content is here", typeof(TWrecksSpotlight), "5 Absolute heroes, Jason Voorhees, Omega Red, 2 Punishers and 3 player cards.", "ABT0A.png", "T-Wrecks", "Custom heroes and cards · by T-Wrecks", "twrecks"),
		new Spotlight("berettabeast-nov30", "8 heroes from BerettaBeast are here", typeof(BerettaBeastSpotlight), "Hawkgirl, X-23 (Laura Kinney), Beast Boy, Miss Martian, Lobo, Supergirl, Martian Manhunter and Atrocitus.", "HWG0A.png", "BerettaBeast", "Custom heroes · by BerettaBeast", "berettabeast"),
		new Spotlight("mcbober-nov30", "Power Girl and Batman (Thomas Wayne) are here", typeof(McboberSpotlight), "Mcbober's Power Girl, and a Batman who plays cards off his own Tactic deck.", "PWG0A.png", "Power Girl and Batman", "Custom heroes · by Mcbober", "mcbober"),
		new Spotlight("lord-havok-nov30", "3 heroes from Lord_Havok are here", typeof(LordHavokSpotlight), "Hellverine, Taskmaster (Anthony Masters) and The Incredible Hulk.", "TIH0A.png", "Lord_Havok", "Custom heroes · by Lord_Havok", "lordhavok"),
		new Spotlight("hulkbuster", "Hulkbuster is here", typeof(HulkbusterSpotlight), "Herowannabe's custom hero. 5 hit points, and his MK-XLIV armor takes the damage for him.", "HBK0A.png", "Hulkbuster", "Custom hero · by Herowannabe", "hulkbuster"),
		new Spotlight("custom-gamma", "The Custom Gamma Aspect is here", typeof(CustomGammaSpotlight), "PDF's 19 cards for Gamma heroes, and Gamma Transfusion to give any hero the trait.", "PDFG01.png", "Custom Gamma Aspect", "Custom player cards · by PDF", "gamma"),
		new Spotlight("talisman", "Talisman is here", typeof(TalismanSpotlight), "Kajislav's custom hero. Spend cards onto the Spell Board, then cast them as one spell.", "TLS0A.png", "Talisman", "Custom hero · by Kajislav", "talisman"),
		new Spotlight("ultimates-2", "4 more Ultimate heroes are here", typeof(Ultimates2Spotlight), "Dipsome's Ultimate Winter Soldier, Ultimate Black Panther, Ultimate Killmonger and Ultimate Green Goblin.", "UGG0A.png", "More Ultimate heroes", "Custom heroes · by Dipsome", "ultimates2"),
		new Spotlight("misssugarpink-nov27", "MissSugarPink's new content is here", typeof(MissSugarPinkSpotlight), "She-Spawn, RoboCop and Judge Dredd, the Adam Smasher scenario and the Justice Expansion Pack.", "JDR0A.png", "MissSugarPink", "Custom heroes, scenario and cards · by MissSugarPink", "misssugarpink"),
		new Spotlight("the-s-factor-nov27", "Gambit (Master of Cards) and Weapon-H are here", typeof(TheSFactorHeroesSpotlight), "The S Factor's card-throwing Gambit and the rage-fed Weapon-H.", "WPH0A.png", "Gambit and Weapon-H", "Custom heroes · by The S Factor", "sfactor"),
		new Spotlight("ajani-goldmane", "Ajani Goldmane is here", typeof(AjaniGoldmaneSpotlight), "Southy's custom hero. Inspiring Leader gives an ally +1 THW and +1 ATK, +2 THW or +2 ATK for the round.", "AJN0A.png", "Ajani Goldmane", "Custom hero · by Southy", "ajani"),
		new Spotlight("shared-decks", "Share your decks", typeof(SharedDecksSpotlight), "Every deck has its own page. Send the link, or list it on Shared decks. Custom heroes too.", "SAK0A.png", "Shared decks", "Decks", "decks"),
		new Spotlight("infamous-iron-man", "Infamous Iron Man is here", typeof(InfamousIronManSpotlight), "AquaTama's custom hero. Doom in the armor, building counters on his Tech upgrades with every basic power.", "IIM0A.png", "Infamous Iron Man", "Custom hero · by AquaTama", "infamousironman"),
		new Spotlight("mighty-thor", "Mighty Thor is here", typeof(MightyThorSpotlight), "NiemandSumpex's custom hero. Jane Foster lifts Mjolnir, and her cards hit harder when Thor's own resource pays for them.", "MTH0A.png", "Mighty Thor", "Custom hero · by NiemandSumpex", "mightythor"),
		new Spotlight("crossbones", "Crossbones is here", typeof(CrossbonesSpotlight), "Lokyord's custom hero. Arsenal exhausts his Weapon and Item upgrades to boost each basic power.", "CRB0A.png", "Crossbones", "Custom hero · by Lokyord", "crossbones"),
		new Spotlight("ultimates", "3 Ultimate heroes are here", typeof(UltimatesSpotlight), "Dipsome's Ultimate Spider-Man, Ultimate Armor and Ultimate Maystorm, from Earth-6160.", "USM0A.png", "Ultimate heroes", "Custom heroes · by Dipsome", "ultimates"),
		new Spotlight("cas-15", "CAS Cycle 15 is here", typeof(CasCycle15Spotlight), "8 custom heroes and Designhacker's Doctor Doom, the community spotlight sets for cycle 15.", "DDM01.png", "CAS Cycle 15", "Custom heroes and scenario · 9 designers", "cas15"),
		new Spotlight("sakaarson", "Sakaarson is here", typeof(SakaarsonSpotlight), "Karmi's custom hero. Every card he discards builds rage toward a free Attack event.", "SAK0A.png", "Sakaarson", "Custom hero · by Karmi", "sakaarson"),
		new Spotlight("hulk-inner-demon", "Hulk (Inner Demon) is here", typeof(HulkInnerDemonSpotlight), "The S Factor's custom Hulk. Rage builds on Bruce Banner until Hulk takes over.", "HID0A.png", "Hulk (Inner Demon)", "Custom hero · by The S Factor", "hulkdemon"),
		new Spotlight("ganon", "Ganon is here", typeof(GanonSpotlight), "Diellan & Ruvyn's custom scenario. 3 main schemes at once, and each one he completes becomes a piece of the Triforce.", "GAN01.png", "Ganon", "Custom scenario · by Diellan & Ruvyn", "ganon"),
		new Spotlight("skrull-menace", "Skrull Menace is here", typeof(SkrullMenaceSpotlight), "Kajislav's 5-scenario campaign. Win Skrulls over to your side between games.", "SIN01B.png", "Skrull Menace", "Custom campaign · by Kajislav", "skrull"),
		new Spotlight("thanos-mad-titan", "Thanos (Mad Titan) is here", typeof(ThanosMadTitanSpotlight), "Atlas's custom hero. Resolve all 6 Infinity Stones in one phase and the villain is defeated.", "TMT0A.png", "Thanos (Mad Titan)", "Custom hero · by Atlas", "thanos"),
		new Spotlight("blade", "Blade is here", typeof(BladeSpotlight), "Iron Paddle's custom hero. His upgrades are spent for big effects, and Slayer shuffles them back in.", "BLD0A.png", "Blade", "Custom hero · by Iron Paddle", "blade"),
		new Spotlight("sabretooth-victor-creed", "Sabretooth (Victor Creed) is here", typeof(SabretoothVictorCreedSpotlight), "RyCoRan's custom hero. His cards discard from the encounter deck and hit harder for every icon.", "SBT0A.png", "Sabretooth (Victor Creed)", "Custom hero · by RyCoRan", "sabretooth"),
		new Spotlight("conan", "Conan is here", typeof(ConanSpotlight), "RyCoRan's custom hero. Thief or Barbarian, he fills The Cimmerian with Crom counters until he becomes King Conan.", "CON0B.png", "Conan", "Custom hero · by RyCoRan", "conan"),
		new Spotlight("predator", "Predator is here", typeof(PredatorSpotlight), "RyCoRan's custom hero. He marks one minion at a time with Infralocked, and every kill cloaks him.", "PRD0A.png", "Predator", "Custom hero · by RyCoRan", "predator"),
		new Spotlight("red-sonja", "Red Sonja is here", typeof(RedSonjaSpotlight), "RyCoRan's custom hero. She exhausts her weapons to play events for less, from any aspect.", "RSJ0A.png", "Red Sonja", "Custom hero · by RyCoRan", "redsonja"),
		new Spotlight("hulk-reckless-rage", "Hulk (Reckless Rage) is here", typeof(HulkRecklessRageSpotlight), "Bloodaemon's custom Hulk. Damage turns Bruce Banner into Hulk, and Hulk readies or draws when he's hit.", "HRR0A.png", "Hulk (Reckless Rage)", "Custom hero · by Bloodaemon", "hulkrage"),
		new Spotlight("spirit-rider", "Spirit Rider is here", typeof(SpiritRiderSpotlight), "Smooth's custom hero. Spell cards tucked under her resolve their Special ability a second time.", "SPR0A.png", "Spirit Rider", "Custom hero · by Smooth", "spiritrider"),
		new Spotlight("gunslinger-spawn", "Gunslinger Spawn is here", typeof(GunslingerSpawnSpotlight), "MissSugarPink's custom hero. Blood counters load his Revolvers, and each one spent gives an attack piercing.", "GSS0A.png", "Gunslinger Spawn", "Custom hero · by MissSugarPink", "gunslinger"),
		new Spotlight("twisted-fate", "Twisted Fate is here", typeof(TwistedFateSpotlight), "MissSugarPink's custom hero. The card on Loaded Dice decides what his Action does.", "TWF0A.png", "Twisted Fate", "Custom hero · by MissSugarPink", "twistedfate"),
		new Spotlight("alligator-loki", "Alligator Loki is here", typeof(AlligatorLokiSpotlight), "Ripper3's custom hero. He bites an enemy and holds on, and it gets -1 SCH and -1 ATK until it activates.", "AGL0A.png", "Alligator Loki", "Custom hero · by Ripper3", "gatorloki"),
		new Spotlight("red-hulk-heat", "Red Hulk (Heat) is here", typeof(RedHulkHeatSpotlight), "Rainy's custom hero. Every attack that hurts him adds heat, and heat is retaliate.", "RHH0A.png", "Red Hulk (Heat)", "Custom hero · by Rainy", "redhulkheat"),
		new Spotlight("red-hulk-radiation", "Red Hulk (Radiation) is here", typeof(RedHulkRadiationSpotlight), "Swept's custom hero. His attacks charge Gamma Emission, and decimate carries extra damage to the next enemy.", "RHR0A.png", "Red Hulk (Radiation)", "Custom hero · by Swept", "redhulkrad"),
		new Spotlight("war-thor", "War Thor is here", typeof(WarThorSpotlight), "Ripper3's custom hero. Volstagg takes up Ultimate Mjolnir, and Storm of Reckoning hits every enemy engaged with him.", "WTH0A.png", "War Thor", "Custom hero · by Ripper3", "warthor"),
		new Spotlight("ghost-rider-johnny-blaze", "Ghost Rider (Johnny Blaze) is here", typeof(GhostRiderJohnnyBlazeSpotlight), "Swept's custom hero. His ATK is the number of card types in the encounter discard pile.", "GRK0A.png", "Ghost Rider (Johnny Blaze)", "Custom hero · by Swept", "ghostrider"),
		new Spotlight("scream-silence", "Scream/Silence is here", typeof(ScreamSilenceSpotlight), "Stranger Danger!'s custom hero. Hell-Mark deals damage, removes threat or heals, in either form.", "SCS0A.png", "Scream/Silence", "Custom hero · by Stranger Danger!", "scream"),
		new Spotlight("elektra", "Elektra is here", typeof(ElektraSpotlight), "Villainous basic powers and her own Ninja deck.", "63001A.png", "Elektra", "Hero pack · Fear No Evil", "elektra"),
		new Spotlight("iron-fist", "Iron Fist is here", typeof(IronFistSpotlight), "Every card he plays gives him chi to spend on Techniques.", "64001A.png", "Iron Fist", "Hero pack · Fear No Evil", "ironfist"),
		new Spotlight("silver-surfer", "Silver Surfer is here", typeof(SilverSurferSpotlight), "Neptune's custom hero. Wild resources make any player's events stronger.", "SLV0A.png", "Silver Surfer", "Custom hero · by Neptune", "silversurfer"),
		new Spotlight("sentry", "Sentry is here", typeof(SentrySpotlight), "Neptune's custom hero. Balance counters cut his event costs and call the Void.", "SNT0A.png", "Sentry", "Custom hero · by Neptune", "sentry"),
		new Spotlight("carnage", "Carnage is here", typeof(CarnageSpotlight), "Neptune's custom hero. Defeat an enemy every round, or Carnage turns on himself.", "CRN0A.png", "Carnage", "Custom hero · by Neptune", "carnage"),
		new Spotlight("mephisto", "Mephisto is here", typeof(MephistoSpotlight), "Neptune's custom scenario. Take his Bargains and watch your deck slip into Damnation.", "MPH01.png", "Mephisto", "Custom scenario · by Neptune", "mephisto"),
		new Spotlight("kraven-the-hunter", "Kraven the Hunter is here", typeof(KravenSpotlight), "Longshot's Underling, with traps that make you Hunted.", "KRV01.png", "Kraven the Hunter", "Custom Underling · by Longshot", "kraven"),
		new Spotlight("skrull-empire", "Skrull Empire is here", typeof(SkrullEmpireSpotlight), "Kajislav's custom scenario, with Skrull Society and Army of Skrulls.", "SKE01.png", "Skrull Empire", "Custom scenario · by Kajislav", "skrull"),
		new Spotlight("white-tiger", "White Tiger is here", typeof(WhiteTigerSpotlight), "Andy N's custom hero. Physical events tucked under the Amulets of Power raise her ATK.", "WTG0A.png", "White Tiger", "Custom hero · by Andy N", "whitetiger"),
		new Spotlight("valkyrie", "Valkyrie is here", typeof(ValkyrieSpotlight), "boomguy's Registration leader. Her attacks go to your Death-Glow ally with overkill.", "VKL001A.png", "Valkyrie", "Custom Civil War leader · by boomguy", "valkyrie"),
		new Spotlight("one-shots", "FFG's weekly one-shots", typeof(OneShotSpotlight), NewestOneShot?.Name + ": " + NewestOneShot?.Summary, VillainArt.CardIdFor(NewestOneShot?.ArtVillainId) ?? "60065", "Weekly one-shots", "FFG weekly one-shot", "oneshot"),
		new Spotlight("quicksilver", "Quicksilver is here", typeof(QuicksilverSpotlight), "boomguy's Civil War leader. He activates twice against you.", "QSV001.png", "Quicksilver", "Custom Civil War leader · by boomguy", "quicksilver"),
		new Spotlight("scorpion", "Scorpion is here", typeof(ScorpionSpotlight), "Longshot's Underling, with 6 Tail attachments.", "SCRP01.png", "Scorpion", "Custom Underling · by Longshot", "scorpion"),
		new Spotlight("mister-negative", "Mister Negative is here", typeof(MisterNegativeSpotlight), "Andy N's custom scenario, with Send a Message and Spotworld.", "MNEG01.png", "Mister Negative", "Custom scenario · by Andy N", "negative"),
		new Spotlight("shadowland", "Shadowland is here", typeof(ShadowlandSpotlight), "Three scenarios against the Hand, plus Ninja Swarm.", "65057", "Shadowland", "Scenario pack · Fear No Evil", "shadowland"),
		new Spotlight("mcdc", "MC/DC 2026 is here", typeof(MCDCSpotlight), "The fan event's scenarios, villains and four-battle campaign.", "6086A", "MC/DC 2026", "Fan event content · by the MC/DC team", "mcdc")
	};

	public static string ArtUrl(string artCode)
	{
		if (!artCode.Contains('.'))
		{
			return "/images/cards/" + artCode.ToUpperInvariant() + ".webp";
		}
		return "/images/cards/" + artCode;
	}

	public static Spotlight? Find(string? key)
	{
		return All.FirstOrDefault((Spotlight s) => string.Equals(s.Key, key, StringComparison.OrdinalIgnoreCase));
	}
}
