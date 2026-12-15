using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class PerformanceService
{
	private readonly IJSRuntime _jsRuntime;

	private readonly AnimationService _animationService;

	private readonly SoundService _soundService;

	private bool _isLowEndDevice;

	private bool _reducedMotion;

	private readonly Dictionary<string, Stopwatch> _timers = new Dictionary<string, Stopwatch>();

	private readonly Queue<double> _frameRates = new Queue<double>();

	private const int FRAME_RATE_SAMPLES = 30;

	private readonly Dictionary<string, CancellationTokenSource> _debouncers = new Dictionary<string, CancellationTokenSource>();

	public bool IsLowEndDevice => _isLowEndDevice;

	public bool ReducedMotion => _reducedMotion;

	public PerformanceService(IJSRuntime jsRuntime, AnimationService animationService, SoundService soundService)
	{
		_jsRuntime = jsRuntime;
		_animationService = animationService;
		_soundService = soundService;
		InitializeAsync();
	}

	private async Task InitializeAsync()
	{
		_ = 2;
		try
		{
			await DetectDeviceCapabilities();
			await CheckUserPreferences();
			if (_isLowEndDevice)
			{
				await ApplyLowEndOptimizations();
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Failed to initialize performance service: " + ex.Message);
		}
	}

	private async Task DetectDeviceCapabilities()
	{
		try
		{
			DeviceInfo deviceInfo = await JSRuntimeExtensions.InvokeAsync<DeviceInfo>(_jsRuntime, "performanceHelpers.getDeviceInfo", Array.Empty<object>());
			_isLowEndDevice = deviceInfo.IsMobile && (deviceInfo.DeviceMemory < 4 || deviceInfo.HardwareConcurrency < 4 || deviceInfo.ConnectionType == "slow-2g" || deviceInfo.ConnectionType == "2g");
			_reducedMotion = deviceInfo.PrefersReducedMotion;
			Console.WriteLine($"Device detected - Mobile: {deviceInfo.IsMobile}, Memory: {deviceInfo.DeviceMemory}GB, Cores: {deviceInfo.HardwareConcurrency}, Low-end: {_isLowEndDevice}");
		}
		catch
		{
			_isLowEndDevice = false;
		}
	}

	private async Task CheckUserPreferences()
	{
		string text = await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "performanceMode" });
		if (text == "low")
		{
			_isLowEndDevice = true;
		}
		else if (text == "high")
		{
			_isLowEndDevice = false;
		}
	}

	public async Task ApplyLowEndOptimizations()
	{
		Console.WriteLine("Applying low-end device optimizations...");
		await _animationService.SetEnabled(enabled: false);
		_soundService.Volume = 0.3f;
		await _jsRuntime.InvokeVoidAsync("document.body.classList.add", "low-performance-mode");
		await _jsRuntime.InvokeVoidAsync("performanceHelpers.setQuality", "low");
	}

	public async Task SetPerformanceMode(PerformanceMode mode)
	{
		switch (mode)
		{
		case PerformanceMode.Low:
			_isLowEndDevice = true;
			await ApplyLowEndOptimizations();
			break;
		case PerformanceMode.Normal:
			_isLowEndDevice = false;
			await RestoreNormalPerformance();
			break;
		case PerformanceMode.High:
			_isLowEndDevice = false;
			await EnableHighPerformance();
			break;
		}
		await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "performanceMode", mode.ToString().ToLower());
	}

	private async Task RestoreNormalPerformance()
	{
		await _animationService.SetEnabled(enabled: true);
		_soundService.Volume = 0.5f;
		await _jsRuntime.InvokeVoidAsync("document.body.classList.remove", "low-performance-mode");
		await _jsRuntime.InvokeVoidAsync("performanceHelpers.setQuality", "normal");
	}

	private async Task EnableHighPerformance()
	{
		await _animationService.SetEnabled(enabled: true);
		_soundService.Volume = 1f;
		await _jsRuntime.InvokeVoidAsync("document.body.classList.remove", "low-performance-mode");
		await _jsRuntime.InvokeVoidAsync("performanceHelpers.setQuality", "high");
	}

	public void StartTimer(string operation)
	{
		_timers[operation] = Stopwatch.StartNew();
	}

	public double StopTimer(string operation)
	{
		if (_timers.TryGetValue(operation, out Stopwatch value))
		{
			value.Stop();
			long elapsedMilliseconds = value.ElapsedMilliseconds;
			_timers.Remove(operation);
			if (elapsedMilliseconds > 100)
			{
				Console.WriteLine($"Performance warning: {operation} took {elapsedMilliseconds}ms");
			}
			return elapsedMilliseconds;
		}
		return 0.0;
	}

	public async Task MonitorFrameRate()
	{
		double item = await JSRuntimeExtensions.InvokeAsync<double>(_jsRuntime, "performanceHelpers.getFrameRate", Array.Empty<object>());
		_frameRates.Enqueue(item);
		if (_frameRates.Count > 30)
		{
			_frameRates.Dequeue();
		}
		if (_frameRates.Count >= 30)
		{
			double num = _frameRates.Average();
			if (num < 30.0 && !_isLowEndDevice)
			{
				Console.WriteLine($"Low frame rate detected: {num:F1} FPS. Enabling optimizations.");
				_isLowEndDevice = true;
				await ApplyLowEndOptimizations();
			}
		}
	}

	public async Task<long> GetMemoryUsage()
	{
		try
		{
			return await JSRuntimeExtensions.InvokeAsync<long>(_jsRuntime, "performanceHelpers.getMemoryUsage", Array.Empty<object>());
		}
		catch
		{
			return 0L;
		}
	}

	public async Task RunGarbageCollection()
	{
		GC.Collect();
		GC.WaitForPendingFinalizers();
		GC.Collect();
		await _jsRuntime.InvokeVoidAsync("performanceHelpers.clearCaches");
	}

	public async Task DebounceAsync(string key, int delayMs, Func<Task> action)
	{
		if (_debouncers.TryGetValue(key, out CancellationTokenSource cts))
		{
			cts.Cancel();
		}
		cts = new CancellationTokenSource();
		_debouncers[key] = cts;
		try
		{
			await Task.Delay(delayMs, cts.Token);
			if (!cts.Token.IsCancellationRequested)
			{
				await action();
			}
		}
		catch (TaskCanceledException)
		{
		}
		finally
		{
			_debouncers.Remove(key);
		}
	}
}
