namespace MarvelChampions.Web.Client.Services;

public class DeviceCapabilities
{
	public int PerformanceScore { get; set; }

	public bool SupportsWebGL { get; set; }

	public bool SupportsWebAudio { get; set; }

	public int MaxTextureSize { get; set; }

	public int DeviceMemory { get; set; }
}
