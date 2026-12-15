namespace MarvelChampions.Web.Client.Services;

public class NetworkStatistics
{
	public int AverageLatency { get; set; }

	public int MinLatency { get; set; }

	public int MaxLatency { get; set; }

	public double PacketLoss { get; set; }

	public double Uptime { get; set; }

	public NetworkQuality CurrentQuality { get; set; }
}
