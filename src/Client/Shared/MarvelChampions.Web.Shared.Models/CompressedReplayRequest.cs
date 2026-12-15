namespace MarvelChampions.Web.Shared.Models;

public class CompressedReplayRequest
{
	public string CompressedData { get; set; } = string.Empty;

	public int OriginalSizeBytes { get; set; }

	public ReplayMetadata Metadata { get; set; } = new ReplayMetadata();
}
