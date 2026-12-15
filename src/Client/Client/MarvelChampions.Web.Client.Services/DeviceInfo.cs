namespace MarvelChampions.Web.Client.Services;

public class DeviceInfo
{
	public bool IsMobile { get; set; }

	public int DeviceMemory { get; set; } = 4;

	public int HardwareConcurrency { get; set; } = 4;

	public string ConnectionType { get; set; } = "4g";

	public bool PrefersReducedMotion { get; set; }

	public double ScreenResolution { get; set; } = 1.0;
}
