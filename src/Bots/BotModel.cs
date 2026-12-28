using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using MarvelChampions.Local.Engine;

namespace MarvelChampions.Local.Bots;

public enum BotFocus
{
    Balanced,
    Threat,
    Villain,
    Minions,
    Protect,
}

public sealed record BotSettings(IReadOnlyDictionary<int, BotFocus> FocusBySeat)
{
    public static readonly BotSettings Default = new(new Dictionary<int, BotFocus>());

    public BotFocus FocusFor(int seatIndex) =>
        FocusBySeat.TryGetValue(seatIndex, out var focus) ? focus : BotFocus.Balanced;

    public static BotSettings Uniform(BotFocus focus, int seats = 4)
    {
        var map = new Dictionary<int, BotFocus>();
        for (var i = 0; i < seats; i++) map[i] = focus;
        return new(map);
    }

    public static bool TryParseFocus(string? text, out BotFocus focus)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            focus = BotFocus.Balanced;
            return true;
        }
        return Enum.TryParse(text.Trim(), ignoreCase: true, out focus);
    }
}

public interface IBot
{
    string Name { get; }
    Command Decide(GameEngine engine, GameState state, BotSettings settings);
}

// Deterministic tie-breaking derived strictly from (game seed, revision, acting seat, salt).
// Never reads GameState.Random and never carries mutable state between moves.
public static class BotTieBreaker
{
    public static ulong Hash(uint seed, long revision, int seat, int salt = 0)
    {
        Span<byte> buf = stackalloc byte[20];
        BinaryPrimitives.WriteUInt32LittleEndian(buf[0..4], seed);
        BinaryPrimitives.WriteInt64LittleEndian(buf[4..12], revision);
        BinaryPrimitives.WriteInt32LittleEndian(buf[12..16], seat);
        BinaryPrimitives.WriteInt32LittleEndian(buf[16..20], salt);
        Span<byte> digest = stackalloc byte[32];
        SHA256.HashData(buf, digest);
        return BinaryPrimitives.ReadUInt64LittleEndian(digest[0..8]);
    }

    public static ulong Hash(uint seed, long revision, int seat, string tag)
    {
        var tagBytes = Encoding.UTF8.GetBytes(tag);
        var buf = new byte[16 + tagBytes.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(buf.AsSpan(0, 4), seed);
        BinaryPrimitives.WriteInt64LittleEndian(buf.AsSpan(4, 8), revision);
        BinaryPrimitives.WriteInt32LittleEndian(buf.AsSpan(12, 4), seat);
        tagBytes.CopyTo(buf, 16);
        Span<byte> digest = stackalloc byte[32];
        SHA256.HashData(buf, digest);
        return BinaryPrimitives.ReadUInt64LittleEndian(digest[0..8]);
    }

    public static int NextInt(uint seed, long revision, int seat, int salt, int maxExclusive)
    {
        if (maxExclusive <= 1) return 0;
        return (int)(Hash(seed, revision, seat, salt) % (ulong)maxExclusive);
    }
}
