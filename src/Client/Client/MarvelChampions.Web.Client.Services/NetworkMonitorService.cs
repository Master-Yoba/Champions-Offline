using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class NetworkMonitorService : IDisposable
{
	private class NetworkMetric
	{
		public DateTime Timestamp { get; set; }

		public int Latency { get; set; }

		public bool Success { get; set; }
	}

	private readonly IJSRuntime _jsRuntime;

	private readonly IToastService _toastService;

	private Timer? _pingTimer;

	private bool _isOnline = true;

	private bool _disposed;

	private int _reconnectAttempts;

	private DateTime _lastSuccessfulPing = DateTime.UtcNow;

	private readonly Queue<NetworkMetric> _metrics = new Queue<NetworkMetric>();

	private const int MAX_METRICS = 100;

	public bool IsOnline => _isOnline;

	public int Latency { get; private set; }

	public double PacketLoss { get; private set; }

	public NetworkQuality Quality { get; private set; } = NetworkQuality.Good;

	public event Action<NetworkStatus>? OnNetworkStatusChanged;

	public event Action<NetworkQuality>? OnQualityChanged;

	public NetworkMonitorService(IJSRuntime jsRuntime, IToastService toastService)
	{
		_jsRuntime = jsRuntime;
		_toastService = toastService;
		InitializeAsync();
	}

	private async Task InitializeAsync()
	{
		try
		{
			await _jsRuntime.InvokeVoidAsync("networkMonitor.initialize", DotNetObjectReference.Create(this));
			_pingTimer = new Timer(async (object? _) =>
			{
				await CheckNetworkHealth();
			}, null, TimeSpan.Zero, TimeSpan.FromSeconds(5L));
		}
		catch (Exception ex)
		{
			Console.WriteLine("Failed to initialize network monitor: " + ex.Message);
		}
	}

	[JSInvokable]
	public void HandleOnlineStatusChange(bool isOnline)
	{
		_isOnline = isOnline;
		if (isOnline)
		{
			_reconnectAttempts = 0;
			_toastService.ShowSuccess("Connection restored! \ud83c\udf89", "Network Status");
			OnNetworkStatusChanged?.Invoke(NetworkStatus.Connected);
		}
		else
		{
			_toastService.ShowError("Connection lost. Attempting to reconnect...", "Network Status");
			OnNetworkStatusChanged?.Invoke(NetworkStatus.Disconnected);
			AttemptReconnection();
		}
	}

	private async Task CheckNetworkHealth()
	{
		if (!_isOnline)
		{
			return;
		}
		try
		{
			DateTime startTime = DateTime.UtcNow;
			bool success = await PingServer();
			int latency = (int)(DateTime.UtcNow - startTime).TotalMilliseconds;
			UpdateMetrics(new NetworkMetric
			{
				Timestamp = DateTime.UtcNow,
				Latency = latency,
				Success = success
			});
			Latency = latency;
			_lastSuccessfulPing = DateTime.UtcNow;
			List<NetworkMetric> list = _metrics.TakeLast(20).ToList();
			if (list.Any())
			{
				PacketLoss = (double)list.Count((NetworkMetric m) => !m.Success) / (double)list.Count * 100.0;
			}
			NetworkQuality quality = Quality;
			Quality = DetermineQuality(latency, PacketLoss);
			if (Quality != quality)
			{
				OnQualityChanged?.Invoke(Quality);
				NotifyQualityChange(Quality, quality);
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("Network health check failed: " + ex.Message);
			if ((DateTime.UtcNow - _lastSuccessfulPing).TotalSeconds > 30.0)
			{
				HandleOnlineStatusChange(isOnline: false);
			}
		}
	}

	private async Task<bool> PingServer()
	{
		try
		{
			return await JSRuntimeExtensions.InvokeAsync<bool>(_jsRuntime, "networkMonitor.pingServer", Array.Empty<object>());
		}
		catch
		{
			return false;
		}
	}

	private NetworkQuality DetermineQuality(int latency, double packetLoss)
	{
		if (packetLoss > 10.0 || latency > 500)
		{
			return NetworkQuality.Poor;
		}
		if (packetLoss > 5.0 || latency > 200)
		{
			return NetworkQuality.Fair;
		}
		if (packetLoss > 2.0 || latency > 100)
		{
			return NetworkQuality.Good;
		}
		return NetworkQuality.Excellent;
	}

	private void NotifyQualityChange(NetworkQuality newQuality, NetworkQuality oldQuality)
	{
		string message = newQuality switch
		{
			NetworkQuality.Excellent => "Network connection is excellent! \ud83d\ude80",
			NetworkQuality.Good => "Network connection is stable",
			NetworkQuality.Fair => "Network connection is experiencing some latency",
			NetworkQuality.Poor => "Poor network connection detected. Game may lag.",
			_ => "Network status unknown",
		};
		if (newQuality > oldQuality)
		{
			_toastService.ShowSuccess(message, "Network Quality");
		}
		else if (newQuality == NetworkQuality.Poor)
		{
			_toastService.ShowWarning(message, "Network Quality");
		}
		else
		{
			_toastService.ShowInfo(message, "Network Quality");
		}
	}

	private async Task AttemptReconnection()
	{
		while (!_isOnline && _reconnectAttempts < 10)
		{
			_reconnectAttempts++;
			await Task.Delay(Math.Min(_reconnectAttempts * 1000, 10000));
			if (await PingServer())
			{
				HandleOnlineStatusChange(isOnline: true);
				break;
			}
			if (_reconnectAttempts == 3)
			{
				_toastService.ShowWarning("Still trying to reconnect... Please check your internet connection.", "Network Status");
			}
		}
		if (_reconnectAttempts >= 10)
		{
			_toastService.ShowError("Unable to reconnect. Please refresh the page when your connection is restored.", "Network Status");
		}
	}

	private void UpdateMetrics(NetworkMetric metric)
	{
		_metrics.Enqueue(metric);
		while (_metrics.Count > 100)
		{
			_metrics.Dequeue();
		}
	}

	public NetworkStatistics GetStatistics()
	{
		List<NetworkMetric> list = _metrics.ToList();
		if (!list.Any())
		{
			return new NetworkStatistics();
		}
		return new NetworkStatistics
		{
			AverageLatency = (int)list.Average((NetworkMetric m) => m.Latency),
			MinLatency = list.Min((NetworkMetric m) => m.Latency),
			MaxLatency = list.Max((NetworkMetric m) => m.Latency),
			PacketLoss = (double)list.Count((NetworkMetric m) => !m.Success) / (double)list.Count * 100.0,
			Uptime = (_isOnline ? 100 : 0),
			CurrentQuality = Quality
		};
	}

	public async Task<bool> TestConnection()
	{
		try
		{
			bool flag = await PingServer();
			if (flag)
			{
				_toastService.ShowSuccess("Connection test successful!", "Network Test");
			}
			else
			{
				_toastService.ShowError("Connection test failed. Please check your network.", "Network Test");
			}
			return flag;
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Connection test error: " + ex.Message, "Network Test");
			return false;
		}
	}

	public void Dispose()
	{
		if (!_disposed)
		{
			_pingTimer?.Dispose();
			_disposed = true;
		}
	}
}
