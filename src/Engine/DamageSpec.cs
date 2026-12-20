namespace MarvelChampions.Local.Engine;

public enum DamageOrigin { Other, Basic, Ally, Ability, Enemy, Spillover }

public sealed record DamageSpec(DamageOrigin Origin, bool Ranged = false, bool Piercing = false,
    bool Overkill = false, bool IgnoreTough = false, bool Deferred = false, bool AdditionalTarget = false)
{
    internal bool Against => Origin is DamageOrigin.Basic or DamageOrigin.Ally or DamageOrigin.Ability;
    internal bool FromAttack => Origin != DamageOrigin.Other;

    internal void Validate()
    {
        if ((!Against && (Piercing || Ranged || Overkill || Deferred || AdditionalTarget)) ||
            (Against && IgnoreTough) || (Deferred && AdditionalTarget))
            throw new RuleViolation("Conflicting damage properties");
    }

    internal Effect Packet(string source, string target, int amount)
    {
        Validate();
        return new Effect(EffectKind.Damage,source,target,amount) { Damage = this };
    }

    // Schema 9 and unmigrated scripts. Replacement answers follow the keyword suffixes.
    internal static DamageSpec Decode(string? detail)
    {
        if (detail is null) return new(DamageOrigin.Other);
        var end = detail.IndexOf('|');
        if (end >= 0) detail = detail[..end];
        bool Strip(string suffix)
        {
            if (!detail.EndsWith(suffix, StringComparison.Ordinal)) return false;
            detail = detail[..^suffix.Length];
            return true;
        }
        var ranged = Strip("-ranged");
        var piercing = Strip("-piercing");
        var overkill = Strip("-overkill");
        var origin = detail switch
        {
            "attack" => DamageOrigin.Ability,
            "basic-attack" => DamageOrigin.Basic,
            "ally-attack" => DamageOrigin.Ally,
            "enemy-attack" => DamageOrigin.Enemy,
            "overkill" => DamageOrigin.Spillover,
            _ when detail.StartsWith("attack-", StringComparison.Ordinal) ||
                detail.Contains("-attack", StringComparison.Ordinal) => throw new RuleViolation("Unknown attack detail"),
            _ => DamageOrigin.Other
        };
        return new(origin, ranged, piercing, overkill, detail == "damage-ignoring-tough");
    }
}
