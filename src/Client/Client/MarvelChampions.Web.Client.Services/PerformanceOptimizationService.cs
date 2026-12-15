using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class PerformanceOptimizationService
{
	private readonly IJSRuntime _jsRuntime;

	private readonly Dictionary<string, object> _cache = new Dictionary<string, object>();

	private readonly Dictionary<string, DateTime> _cacheExpiry = new Dictionary<string, DateTime>();

	private readonly PerformanceMetrics _metrics = new PerformanceMetrics();

	private Timer? _gcTimer;

	private bool _lowPowerMode;

	private readonly Dictionary<string, CancellationTokenSource> _debounceTokens = new Dictionary<string, CancellationTokenSource>();

	private readonly Dictionary<string, DateTime> _throttleTimestamps = new Dictionary<string, DateTime>();

	public PerformanceMetrics Metrics => _metrics;

	public bool LowPowerMode => _lowPowerMode;

	public event Action<PerformanceMetrics>? OnMetricsUpdated;

	public event Action<bool>? OnLowPowerModeChanged;

	public PerformanceOptimizationService(IJSRuntime jsRuntime)
	{
		_jsRuntime = jsRuntime;
		InitializeAsync();
	}

	private async Task InitializeAsync()
	{
		_ = 1;
		try
		{
			await _jsRuntime.InvokeVoidAsync("performanceOptimizer.initialize", DotNetObjectReference.Create(this));
			_gcTimer = new Timer((object? _) =>
			{
				CleanupExpiredCache();
			}, null, TimeSpan.FromMinutes(1L), TimeSpan.FromMinutes(1L));
			await DetectDeviceCapabilities();
		}
		catch (Exception ex)
		{
			Console.WriteLine("Failed to initialize performance optimization: " + ex.Message);
		}
	}

	public T? GetFromCache<T>(string key)
	{
		if (_cache.TryGetValue(key, out object value) && !IsCacheExpired(key))
		{
			_metrics.CacheHits++;
			return (T)value;
		}
		_metrics.CacheMisses++;
		return default;
	}

	public void AddToCache<T>(string key, T value, TimeSpan? expiration = null)
	{
		_cache[key] = value;
		if (expiration.HasValue)
		{
			_cacheExpiry[key] = DateTime.UtcNow.Add(expiration.Value);
		}
		else
		{
			_cacheExpiry[key] = DateTime.UtcNow.AddMinutes(5.0);
		}
		if (_cache.Count > 100)
		{
			CleanupOldestCacheEntries();
		}
	}

	public void InvalidateCache(string? prefix = null)
	{
		if (string.IsNullOrEmpty(prefix))
		{
			_cache.Clear();
			_cacheExpiry.Clear();
			return;
		}
		foreach (string item in _cache.Keys.Where((string k) => k.StartsWith(prefix)).ToList())
		{
			_cache.Remove(item);
			_cacheExpiry.Remove(item);
		}
	}

	private bool IsCacheExpired(string key)
	{
		if (_cacheExpiry.TryGetValue(key, out var value))
		{
			return value < DateTime.UtcNow;
		}
		return false;
	}

	private void CleanupExpiredCache()
	{
		foreach (string item in (from kvp in _cacheExpiry
			where kvp.Value < DateTime.UtcNow
			select kvp.Key).ToList())
		{
			_cache.Remove(item);
			_cacheExpiry.Remove(item);
		}
	}

	private void CleanupOldestCacheEntries()
	{
		foreach (string item in (from kvp in _cacheExpiry.OrderBy((KeyValuePair<string, DateTime> kvp) => kvp.Value).Take(20)
			select kvp.Key).ToList())
		{
			_cache.Remove(item);
			_cacheExpiry.Remove(item);
		}
	}

	[JSInvokable]
	public void UpdateMetrics(double fps, double memory, double cpuUsage)
	{
		_metrics.FPS = fps;
		_metrics.MemoryUsageMB = memory;
		_metrics.CPUUsage = cpuUsage;
		_metrics.LastUpdated = DateTime.UtcNow;
		if (fps < 30.0 && !_lowPowerMode)
		{
			EnableLowPowerMode();
		}
		else if (fps > 50.0 && _lowPowerMode)
		{
			DisableLowPowerMode();
		}
		OnMetricsUpdated?.Invoke(_metrics);
	}

	public async Task OptimizeForDevice()
	{
		OptimizationDeviceInfo deviceInfo = await JSRuntimeExtensions.InvokeAsync<OptimizationDeviceInfo>(_jsRuntime, "performanceOptimizer.getDeviceInfo", Array.Empty<object>());
		if (deviceInfo.IsMobile)
		{
			await ApplyMobileOptimizations();
		}
		if (deviceInfo.IsLowEnd)
		{
			EnableLowPowerMode();
		}
		if (deviceInfo.HasTouch)
		{
			await EnableTouchOptimizations();
		}
	}

	private async Task DetectDeviceCapabilities()
	{
		try
		{
			DeviceCapabilities deviceCapabilities = await JSRuntimeExtensions.InvokeAsync<DeviceCapabilities>(_jsRuntime, "performanceOptimizer.detectCapabilities", Array.Empty<object>());
			_metrics.DeviceScore = deviceCapabilities.PerformanceScore;
			if (deviceCapabilities.PerformanceScore < 50)
			{
				EnableLowPowerMode();
			}
		}
		catch
		{
		}
	}

	private async Task ApplyMobileOptimizations()
	{
		await _jsRuntime.InvokeVoidAsync("performanceOptimizer.setAnimationQuality", "low");
		await _jsRuntime.InvokeVoidAsync("performanceOptimizer.setParticleQuality", "low");
		await _jsRuntime.InvokeVoidAsync("performanceOptimizer.enableLazyLoading");
	}

	private async Task EnableTouchOptimizations()
	{
		await _jsRuntime.InvokeVoidAsync("performanceOptimizer.enlargeTouchTargets");
		await _jsRuntime.InvokeVoidAsync("performanceOptimizer.enableSmoothScrolling");
	}

	public void EnableLowPowerMode()
	{
		if (!_lowPowerMode)
		{
			_lowPowerMode = true;
			ApplyLowPowerSettings();
			OnLowPowerModeChanged?.Invoke(obj: true);
		}
	}

	public void DisableLowPowerMode()
	{
		if (_lowPowerMode)
		{
			_lowPowerMode = false;
			ApplyNormalSettings();
			OnLowPowerModeChanged?.Invoke(obj: false);
		}
	}

	private async Task ApplyLowPowerSettings()
	{
		await _jsRuntime.InvokeVoidAsync("performanceOptimizer.setQuality", "low");
		await _jsRuntime.InvokeVoidAsync("performanceOptimizer.reduceAnimations");
		await _jsRuntime.InvokeVoidAsync("performanceOptimizer.disableParticles");
	}

	private async Task ApplyNormalSettings()
	{
		await _jsRuntime.InvokeVoidAsync("performanceOptimizer.setQuality", "high");
		await _jsRuntime.InvokeVoidAsync("performanceOptimizer.enableAnimations");
		await _jsRuntime.InvokeVoidAsync("performanceOptimizer.enableParticles");
	}

	public async Task BatchOperation<T>(IEnumerable<T> items, Func<T, Task> operation, int batchSize = 10)
	{
		IEnumerable<T[]> enumerable = items.Chunk(batchSize);
		foreach (T[] item in enumerable)
		{
			await Task.WhenAll(item.Select(operation));
			await Task.Delay(10);
		}
	}

	public async Task DebounceOperation(string key, Func<Task> operation, int delayMs = 300)
	{
		if (_debounceTokens.TryGetValue(key, out CancellationTokenSource value))
		{
			value.Cancel();
		}
		CancellationTokenSource newCts = new CancellationTokenSource();
		_debounceTokens[key] = newCts;
		try
		{
			await Task.Delay(delayMs, newCts.Token);
			if (!newCts.Token.IsCancellationRequested)
			{
				await operation();
			}
		}
		catch (TaskCanceledException)
		{
		}
	}

	public bool ShouldThrottle(string key, int intervalMs = 100)
	{
		if (!_throttleTimestamps.TryGetValue(key, out var value))
		{
			_throttleTimestamps[key] = DateTime.UtcNow;
			return false;
		}
		if ((DateTime.UtcNow - value).TotalMilliseconds >= (double)intervalMs)
		{
			_throttleTimestamps[key] = DateTime.UtcNow;
			return false;
		}
		return true;
	}

	public void RequestGarbageCollection()
	{
		if (_metrics.MemoryUsageMB > 500.0)
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
			GC.Collect();
		}
	}

	public async Task PreloadResources(List<string> urls)
	{
		await _jsRuntime.InvokeVoidAsync("performanceOptimizer.preloadResources", urls);
	}

	public void Dispose()
	{
		_gcTimer?.Dispose();
		foreach (CancellationTokenSource value in _debounceTokens.Values)
		{
			value.Cancel();
			value.Dispose();
		}
		_debounceTokens.Clear();
	}
}
