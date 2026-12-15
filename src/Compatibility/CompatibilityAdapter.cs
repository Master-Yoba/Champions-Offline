using System.Text.Json;

namespace MarvelChampions.Local.Compatibility;

// Repository-owned adapter seam. These are NOT the original client's wire DTOs.
// Keep unknown payloads intact until reviewed samples establish their schema.
public sealed record CompatibilityRequest(string Method, string Path, JsonElement? Body, string? Owner = null)
{
    public long? ExpectedRevision { get; init; }
    // The query string, decoded (G4 History filters); empty when there is none.
    public IReadOnlyDictionary<string, string> Query { get; init; } = new Dictionary<string, string>();
    // The signed-in profile's display name (G4 History rows), when there is one.
    public string? OwnerName { get; init; }
}
public sealed record CompatibilityReply(int StatusCode, JsonElement Payload);

public interface ICompatibilityAdapter
{
    ValueTask<CompatibilityReply> HandleAsync(CompatibilityRequest request, CancellationToken cancellationToken);
}

public sealed class PendingEvidenceAdapter : ICompatibilityAdapter
{
    public ValueTask<CompatibilityReply> HandleAsync(CompatibilityRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new CompatibilityReply(501, JsonSerializer.SerializeToElement(new
        {
            type = "urn:marvel-local:protocol-pending",
            title = "Compatibility endpoint awaits observed protocol",
            status = 501,
            milestone = "M3-prep",
            path = request.Path,
            requiredEvidence = new[] { "OBS-001", "OBS-002" },
            gameplayImplemented = false
        })));
    }
}

// Event payloads remain opaque: preserve casing, enum representation, nulls and order.
public sealed record ClientEvent(string Name, JsonElement Payload);
public interface IClientEventSink
{
    Task SendAsync(string connectionId, IReadOnlyList<ClientEvent> events, CancellationToken cancellationToken);
}
