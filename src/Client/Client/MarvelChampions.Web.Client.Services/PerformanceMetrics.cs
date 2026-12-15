using System;

namespace MarvelChampions.Web.Client.Services;

public class PerformanceMetrics
{
	public double FPS { get; set; }

	public double MemoryUsageMB { get; set; }

	public double CPUUsage { get; set; }

	public int CacheHits { get; set; }

	public int CacheMisses { get; set; }

	public int DeviceScore { get; set; }

	public DateTime LastUpdated { get; set; }

	public double CacheHitRate
	{
		get
		{
			if (CacheHits + CacheMisses <= 0)
			{
				return 0.0;
			}
			return (double)CacheHits / (double)(CacheHits + CacheMisses) * 100.0;
		}
	}
}
