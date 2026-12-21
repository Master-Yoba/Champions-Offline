using System.Text.RegularExpressions;
namespace MarvelChampions.Local.Engine;

// Keywords from the Rules Reference glossary (docs/rules/rules-reference-v1.8.glossary.json).
public enum Keyword
{
    Alliance, Assault, Guard, Hinder, Incite, Linked, Overkill, Patrol, Peril, Permanent, Piercing,
    Quickstrike, Ranged, Requirement, Restricted, Retaliate, Setup, Stalwart, Steady, Surge, TeamUp, Teamwork,
    Temporary, Toughness, Uses, Victory, Villainous, Vulnerable,
}

public sealed record KeywordValue(Keyword Kind, int Value = 0, string? Detail = null);

// Structured rules text parsed from MarvelCDB card text: printed keywords and play limits.
// AttachTo: the "Attach to …" target phrase, if the card attaches as it enters play.
public sealed record PrintedRules(IReadOnlyList<KeywordValue> Keywords, int MaxPerPlayer, bool HeroFormOnly, string? AttachTo = null)
{
    public static readonly PrintedRules None = new([], 0, false);
    public bool Has(Keyword k) => Keywords.Any(x => x.Kind == k);
    public KeywordValue? Get(Keyword k) => Keywords.FirstOrDefault(x => x.Kind == k);
}

public static partial class KeywordParser
{
    // Keywords whose rules the engine implements. A supported card with any other keyword is
    // refused at catalog load, so a missing rule fails loudly instead of being ignored.
    public static readonly IReadOnlySet<Keyword> Implemented = new HashSet<Keyword> { Guard, Keyword.Incite, Overkill, Quickstrike, Retaliate, Surge, Toughness, Uses, Keyword.Restricted, Keyword.Setup, Keyword.Permanent, Keyword.Villainous, Keyword.TeamUp, Keyword.Hinder, Keyword.Patrol, Keyword.Stalwart, Keyword.Peril, Keyword.Victory, Keyword.Alliance, Keyword.Steady, Keyword.Requirement, Keyword.Teamwork, Keyword.Temporary, Keyword.Assault, Keyword.Linked, Keyword.Vulnerable };
    private const Keyword Guard = Keyword.Guard, Overkill = Keyword.Overkill, Quickstrike = Keyword.Quickstrike, Retaliate = Keyword.Retaliate, Surge = Keyword.Surge, Toughness = Keyword.Toughness, Uses = Keyword.Uses;

    // The Detail of a value printed with the per-player icon ("Hinder 2[per_hero]").
    public const string PerPlayer = "per_hero";
    // Reminder text in italics; Oppressive Armada's lacks its opening parenthesis.
    [GeneratedRegex(@"<i>(\(.*?\)|[^(<]*?\))</i>")] private static partial Regex Reminder();
    [GeneratedRegex(@"<[^>]+>")] private static partial Regex Tags();
    [GeneratedRegex(@"^Uses \((\d+) ([\w-]+) counters?\)$", RegexOptions.IgnoreCase)] private static partial Regex UsesPattern();
    // Victory can be negative (Jubilee: "Victory -1").
    [GeneratedRegex(@"^(Hinder|Incite|Retaliate|Victory|Peril) (-?\d+)(\[per_hero\])?$", RegexOptions.IgnoreCase)] private static partial Regex Valued();
    [GeneratedRegex(@"^Max (\d+) per (player|deck|enemy|round|ally|scheme)$", RegexOptions.IgnoreCase)] private static partial Regex MaxPattern();
    [GeneratedRegex(@"^(Linked|Team-Up) \((.+)\)$", RegexOptions.IgnoreCase)] private static partial Regex NamedPattern();
    // Teamwork ([[ACOLYTE]]): its trait, as the trait is written on cards ("Acolyte").
    [GeneratedRegex(@"^Teamwork \(\[\[(.+)\]\]\)$", RegexOptions.IgnoreCase)] private static partial Regex TeamworkPattern();
    // Requirement ([energy] [mental] [physical]): the resources that must be spent while paying (Sinister Motives).
    [GeneratedRegex(@"^Requirement \(((?:\[(?:energy|mental|physical|wild)\]\s*)+)\)$", RegexOptions.IgnoreCase)] private static partial Regex RequirementPattern();
    // Play restrictions that share keyword lines but carry no keyword ("Attach to an enemy.").
    [GeneratedRegex(@"^(Attach to .+|Play under any player's control)$", RegexOptions.IgnoreCase)] private static partial Regex Neutral();

    private static readonly Dictionary<string, Keyword> Plain = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Alliance"] = Keyword.Alliance, ["Assault"] = Keyword.Assault, ["Guard"] = Keyword.Guard, ["Overkill"] = Keyword.Overkill,
        ["Patrol"] = Keyword.Patrol, ["Peril"] = Keyword.Peril, ["Permanent"] = Keyword.Permanent, ["Piercing"] = Keyword.Piercing,
        ["Quickstrike"] = Keyword.Quickstrike, ["Ranged"] = Keyword.Ranged, ["Restricted"] = Keyword.Restricted, ["Setup"] = Keyword.Setup,
        ["Stalwart"] = Keyword.Stalwart, ["Steady"] = Keyword.Steady, ["Surge"] = Keyword.Surge, ["Team-Up"] = Keyword.TeamUp,
        ["Teamwork"] = Keyword.Teamwork, ["Temporary"] = Keyword.Temporary, ["Toughness"] = Keyword.Toughness,
        ["Villainous"] = Keyword.Villainous, ["Vulnerable"] = Keyword.Vulnerable,
    };

    // A line counts as a keyword line only when every sentence on it is a keyword or a play
    // limit, so ability text such as "the attack gains overkill" is not mistaken for one.
    public static PrintedRules Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return PrintedRules.None;
        var keywords = new List<KeywordValue>(); var maxPerPlayer = 0; var heroOnly = false; string? attachTo = null;
        foreach (var raw in Regex.Replace(text, @"(Uses \(\d+ [\w-]+ counters?\)\.)\s+(?=<b>)", "$1\n").Split('\n'))
        {
            var line = Tags().Replace(Reminder().Replace(raw, ""), "").Trim();
            if (line.Length == 0) continue;
            var sentences = Sentences(line);
            // A standalone form restriction remains a restriction when another sentence on
            // its line is constant ability text (Boundless Rage).
            heroOnly |= sentences.Any(sentence=>sentence.TrimEnd('.').Equals("Hero form only",StringComparison.OrdinalIgnoreCase));
            var parsed = new List<KeywordValue>(); var lineMax = 0; var lineHero = false; string? lineAttach = null; var ok = true;
            foreach (var sentence in sentences.Select(x => x.TrimEnd('.')))
            {
                // Reminder text printed without italics (Spider-Woman's Hydra Regular: "Incite 1. (When …)").
                if (sentence.StartsWith('(') && sentence.EndsWith(')')) continue;
                if (Plain.TryGetValue(sentence, out var k)) parsed.Add(new(k));
                else if (UsesPattern().Match(sentence) is { Success: true } u) parsed.Add(new(Keyword.Uses, int.Parse(u.Groups[1].Value), u.Groups[2].Value.ToLowerInvariant()));
                else if (Valued().Match(sentence) is { Success: true } v) parsed.Add(new(Enum.Parse<Keyword>(v.Groups[1].Value, true), int.Parse(v.Groups[2].Value), v.Groups[3].Success ? PerPlayer : null));
                else if (RequirementPattern().Match(sentence) is { Success: true } r)
                    parsed.Add(new(Keyword.Requirement, 0, string.Join(',', Regex.Matches(r.Groups[1].Value, @"\[(\w+)\]").Select(x => char.ToUpperInvariant(x.Groups[1].Value[0]) + x.Groups[1].Value[1..].ToLowerInvariant()))));
                else if (TeamworkPattern().Match(sentence) is { Success: true } tw) parsed.Add(new(Keyword.Teamwork, 0, string.Join(' ', tw.Groups[1].Value.Split(' ').Select(w => w.Length == 0 ? w : char.ToUpperInvariant(w[0]) + w[1..].ToLowerInvariant()))));
                else if (NamedPattern().Match(sentence) is { Success: true } n) parsed.Add(new(n.Groups[1].Value.StartsWith('L') ? Keyword.Linked : Keyword.TeamUp, 0, n.Groups[2].Value));
                else if (MaxPattern().Match(sentence) is { Success: true } m) { if (m.Groups[2].Value.Equals("player", StringComparison.OrdinalIgnoreCase)) lineMax = int.Parse(m.Groups[1].Value); }
                else if (sentence.Equals("Hero form only", StringComparison.OrdinalIgnoreCase)) lineHero = true;
                else if (Neutral().Match(sentence) is { Success: true } n2) { if (n2.Value.StartsWith("Attach to ", StringComparison.OrdinalIgnoreCase)) lineAttach = n2.Value[10..]; }
                else { ok = false; break; }
            }
            // Keywords printed at the start of a line of ability text count ("Permanent. Setup. The first player controls the
            // Milano."); a line with only some keyword sentences elsewhere does not.
            if (!ok) { if (parsed.Count > 0 && parsed.Count == ParsedPrefix(sentences)) keywords.AddRange(parsed); continue; }
            keywords.AddRange(parsed); if (lineMax > 0) maxPerPlayer = lineMax; heroOnly |= lineHero; attachTo ??= lineAttach;
        }
        return new(keywords, maxPerPlayer, heroOnly, attachTo);
    }

    // How many sentences at the start of a line are keywords (plain or valued), before any other sentence.
    private static int ParsedPrefix(List<string> sentences) =>
        sentences.Select(x => x.TrimEnd('.')).TakeWhile(x => Plain.ContainsKey(x) || Valued().IsMatch(x) || NamedPattern().IsMatch(x) || TeamworkPattern().IsMatch(x)).Count();
    // Split on ". " outside parentheses, so a Team-Up name containing "Ms." stays whole.
    private static List<string> Sentences(string line)
    {
        var result = new List<string>(); var depth = 0; var start = 0;
        for (var i = 0; i < line.Length; i++)
        {
            if (line[i] == '(') depth++;
            else if (line[i] == ')') depth = Math.Max(0, depth - 1);
            else if (line[i] == '.' && depth == 0 && (i + 1 == line.Length || line[i + 1] == ' '))
            { result.Add(line[start..i].Trim()); start = i + 1; }
        }
        if (start < line.Length && line[start..].Trim() is { Length: > 0 } rest) result.Add(rest);
        return result.Where(x => x.Length > 0).ToList();
    }
}
