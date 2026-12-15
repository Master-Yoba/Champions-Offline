using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components;

public class DemoAnalyticsDashboard : ComponentBase, IDisposable
{
	private class ActivityLog
	{
		public DateTime Timestamp { get; set; }

		public string Message { get; set; } = "";
	}

	private class MetricSnapshot
	{
		public DateTime Timestamp { get; set; }

		public double FPS { get; set; }

		public double Memory { get; set; }

		public double CPU { get; set; }

		public int Latency { get; set; }
	}

	private bool _isMinimized;

	private bool _showCharts;

	private Timer? _updateTimer;

	private PerformanceMetrics _performanceMetrics = new PerformanceMetrics();

	private List<ActivityLog> _recentActivities = new List<ActivityLog>();

	private int _playerCount;

	private int _currentTurn;

	private string _gameDuration = "00:00";

	private int _totalActions;

	private DateTime _gameStartTime = DateTime.UtcNow;

	private List<MetricSnapshot> _metricHistory = new List<MetricSnapshot>();

	[Parameter]
	public bool IsVisible { get; set; } = true;

	[Parameter]
	public string GameId { get; set; } = "";

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private GameStateService GameState { get; set; }

	[Inject]
	private NetworkMonitorService Network { get; set; }

	[Inject]
	private PerformanceOptimizationService Performance { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (IsVisible)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "analytics-dashboard " + (_isMinimized ? "minimized" : "expanded"));
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "dashboard-header");
			__builder.AddAttribute(4, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleMinimize));
			__builder.AddMarkupContent(5, "<h5><i class=\"bi bi-graph-up\"></i> Demo Analytics\n            </h5>\n            ");
			__builder.OpenElement(6, "button");
			__builder.AddAttribute(7, "class", "btn btn-sm btn-link text-white");
			__builder.OpenElement(8, "i");
			__builder.AddAttribute(9, "class", "bi " + (_isMinimized ? "bi-chevron-down" : "bi-chevron-up"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (!_isMinimized)
			{
				__builder.OpenElement(10, "div");
				__builder.AddAttribute(11, "class", "dashboard-content");
				__builder.OpenElement(12, "div");
				__builder.AddAttribute(13, "class", "metric-section");
				__builder.AddMarkupContent(14, "<h6>Performance</h6>\n                    ");
				__builder.OpenElement(15, "div");
				__builder.AddAttribute(16, "class", "metrics-grid");
				__builder.OpenElement(17, "div");
				__builder.AddAttribute(18, "class", "metric");
				__builder.AddMarkupContent(19, "<span class=\"metric-label\">FPS</span>\n                            ");
				__builder.OpenElement(20, "span");
				__builder.AddAttribute(21, "class", "metric-value " + GetFPSClass(_performanceMetrics.FPS));
				__builder.AddContent(22, _performanceMetrics.FPS);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(23, "\n                        ");
				__builder.OpenElement(24, "div");
				__builder.AddAttribute(25, "class", "metric");
				__builder.AddMarkupContent(26, "<span class=\"metric-label\">Memory</span>\n                            ");
				__builder.OpenElement(27, "span");
				__builder.AddAttribute(28, "class", "metric-value");
				__builder.AddContent(29, _performanceMetrics.MemoryUsageMB);
				__builder.AddMarkupContent(30, " MB\n                            ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(31, "\n                        ");
				__builder.OpenElement(32, "div");
				__builder.AddAttribute(33, "class", "metric");
				__builder.AddMarkupContent(34, "<span class=\"metric-label\">CPU</span>\n                            ");
				__builder.OpenElement(35, "span");
				__builder.AddAttribute(36, "class", "metric-value " + GetCPUClass(_performanceMetrics.CPUUsage));
				__builder.AddContent(37, _performanceMetrics.CPUUsage.ToString("F0"));
				__builder.AddMarkupContent(38, "%\n                            ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(39, "\n                        ");
				__builder.OpenElement(40, "div");
				__builder.AddAttribute(41, "class", "metric");
				__builder.AddMarkupContent(42, "<span class=\"metric-label\">Cache Hit</span>\n                            ");
				__builder.OpenElement(43, "span");
				__builder.AddAttribute(44, "class", "metric-value");
				__builder.AddContent(45, _performanceMetrics.CacheHitRate.ToString("F0"));
				__builder.AddMarkupContent(46, "%\n                            ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				if (Performance.LowPowerMode)
				{
					__builder.AddMarkupContent(47, "<div class=\"alert alert-warning mt-2 mb-0 p-1\"><small><i class=\"bi bi-battery-half\"></i> Low Power Mode Active</small></div>");
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(48, "\n                \n                \n                ");
				__builder.OpenElement(49, "div");
				__builder.AddAttribute(50, "class", "metric-section");
				__builder.AddMarkupContent(51, "<h6>Network</h6>\n                    ");
				__builder.OpenElement(52, "div");
				__builder.AddAttribute(53, "class", "metrics-grid");
				__builder.OpenElement(54, "div");
				__builder.AddAttribute(55, "class", "metric");
				__builder.AddMarkupContent(56, "<span class=\"metric-label\">Status</span>\n                            ");
				__builder.OpenElement(57, "span");
				__builder.AddAttribute(58, "class", "metric-value " + GetNetworkClass(Network.IsOnline));
				__builder.AddContent(59, Network.IsOnline ? "Online" : "Offline");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(60, "\n                        ");
				__builder.OpenElement(61, "div");
				__builder.AddAttribute(62, "class", "metric");
				__builder.AddMarkupContent(63, "<span class=\"metric-label\">Latency</span>\n                            ");
				__builder.OpenElement(64, "span");
				__builder.AddAttribute(65, "class", "metric-value " + GetLatencyClass(Network.Latency));
				__builder.AddContent(66, Network.Latency);
				__builder.AddMarkupContent(67, " ms\n                            ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(68, "\n                        ");
				__builder.OpenElement(69, "div");
				__builder.AddAttribute(70, "class", "metric");
				__builder.AddMarkupContent(71, "<span class=\"metric-label\">Quality</span>\n                            ");
				__builder.OpenElement(72, "span");
				__builder.AddAttribute(73, "class", "metric-value " + GetQualityClass(Network.Quality));
				__builder.AddContent(74, Network.Quality);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(75, "\n                        ");
				__builder.OpenElement(76, "div");
				__builder.AddAttribute(77, "class", "metric");
				__builder.AddMarkupContent(78, "<span class=\"metric-label\">Loss</span>\n                            ");
				__builder.OpenElement(79, "span");
				__builder.AddAttribute(80, "class", "metric-value " + GetPacketLossClass(Network.PacketLoss));
				__builder.AddContent(81, Network.PacketLoss.ToString("F1"));
				__builder.AddMarkupContent(82, "%\n                            ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(83, "\n                \n                \n                ");
				__builder.OpenElement(84, "div");
				__builder.AddAttribute(85, "class", "metric-section");
				__builder.AddMarkupContent(86, "<h6>Game Session</h6>\n                    ");
				__builder.OpenElement(87, "div");
				__builder.AddAttribute(88, "class", "metrics-grid");
				__builder.OpenElement(89, "div");
				__builder.AddAttribute(90, "class", "metric");
				__builder.AddMarkupContent(91, "<span class=\"metric-label\">Players</span>\n                            ");
				__builder.OpenElement(92, "span");
				__builder.AddAttribute(93, "class", "metric-value");
				__builder.AddContent(94, _playerCount);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(95, "\n                        ");
				__builder.OpenElement(96, "div");
				__builder.AddAttribute(97, "class", "metric");
				__builder.AddMarkupContent(98, "<span class=\"metric-label\">Turn</span>\n                            ");
				__builder.OpenElement(99, "span");
				__builder.AddAttribute(100, "class", "metric-value");
				__builder.AddContent(101, _currentTurn);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(102, "\n                        ");
				__builder.OpenElement(103, "div");
				__builder.AddAttribute(104, "class", "metric");
				__builder.AddMarkupContent(105, "<span class=\"metric-label\">Duration</span>\n                            ");
				__builder.OpenElement(106, "span");
				__builder.AddAttribute(107, "class", "metric-value");
				__builder.AddContent(108, _gameDuration);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(109, "\n                        ");
				__builder.OpenElement(110, "div");
				__builder.AddAttribute(111, "class", "metric");
				__builder.AddMarkupContent(112, "<span class=\"metric-label\">Actions</span>\n                            ");
				__builder.OpenElement(113, "span");
				__builder.AddAttribute(114, "class", "metric-value");
				__builder.AddContent(115, _totalActions);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(116, "\n                \n                \n                ");
				__builder.OpenElement(117, "div");
				__builder.AddAttribute(118, "class", "metric-section");
				__builder.AddMarkupContent(119, "<h6>Live Activity</h6>\n                    ");
				__builder.OpenElement(120, "div");
				__builder.AddAttribute(121, "class", "activity-feed");
				foreach (ActivityLog item in _recentActivities.TakeLast(5).Reverse())
				{
					__builder.OpenElement(122, "div");
					__builder.AddAttribute(123, "class", "activity-item");
					__builder.OpenElement(124, "span");
					__builder.AddAttribute(125, "class", "activity-time");
					__builder.AddContent(126, item.Timestamp.ToString("HH:mm:ss"));
					__builder.CloseElement();
					__builder.AddMarkupContent(127, "\n                                ");
					__builder.OpenElement(128, "span");
					__builder.AddAttribute(129, "class", "activity-text");
					__builder.AddContent(130, item.Message);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				if (_showCharts)
				{
					__builder.AddMarkupContent(131, "<div class=\"metric-section\"><h6>Performance History</h6>\n                        <div class=\"chart-container\"><canvas id=\"performance-chart\"></canvas></div></div>");
				}
				__builder.OpenElement(132, "div");
				__builder.AddAttribute(133, "class", "dashboard-controls");
				__builder.OpenElement(134, "button");
				__builder.AddAttribute(135, "class", "btn btn-sm btn-outline-light");
				__builder.AddAttribute(136, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ToggleCharts));
				__builder.AddMarkupContent(137, "<i class=\"bi bi-bar-chart\"></i> ");
				__builder.AddContent(138, _showCharts ? "Hide" : "Show");
				__builder.AddMarkupContent(139, " Charts\n                    ");
				__builder.CloseElement();
				__builder.AddMarkupContent(140, "\n                    ");
				__builder.OpenElement(141, "button");
				__builder.AddAttribute(142, "class", "btn btn-sm btn-outline-light");
				__builder.AddAttribute(143, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ExportMetrics));
				__builder.AddMarkupContent(144, "<i class=\"bi bi-download\"></i> Export\n                    ");
				__builder.CloseElement();
				__builder.AddMarkupContent(145, "\n                    ");
				__builder.OpenElement(146, "button");
				__builder.AddAttribute(147, "class", "btn btn-sm btn-outline-light");
				__builder.AddAttribute(148, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ResetMetrics));
				__builder.AddMarkupContent(149, "<i class=\"bi bi-arrow-clockwise\"></i> Reset\n                    ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(150, "<style>\n    .analytics-dashboard {\n        position: fixed;\n        top: 10px;\n        right: 10px;\n        width: 350px;\n        background: rgba(26, 26, 46, 0.95);\n        border: 2px solid rgba(255, 215, 0, 0.3);\n        border-radius: 10px;\n        z-index: 1000;\n        transition: all 0.3s ease;\n        backdrop-filter: blur(10px);\n        box-shadow: 0 10px 30px rgba(0, 0, 0, 0.5);\n    }\n    \n    .analytics-dashboard.minimized {\n        width: 200px;\n    }\n    \n    .dashboard-header {\n        background: linear-gradient(90deg, rgba(255, 215, 0, 0.2), rgba(237, 29, 36, 0.2));\n        padding: 10px 15px;\n        border-radius: 8px 8px 0 0;\n        cursor: pointer;\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        user-select: none;\n    }\n    \n    .dashboard-header h5 {\n        margin: 0;\n        color: #FFD700;\n        font-size: 14px;\n        font-weight: bold;\n    }\n    \n    .dashboard-content {\n        padding: 15px;\n        max-height: 600px;\n        overflow-y: auto;\n    }\n    \n    .metric-section {\n        margin-bottom: 20px;\n        padding-bottom: 15px;\n        border-bottom: 1px solid rgba(255, 255, 255, 0.1);\n    }\n    \n    .metric-section:last-child {\n        border-bottom: none;\n        margin-bottom: 0;\n        padding-bottom: 0;\n    }\n    \n    .metric-section h6 {\n        color: #999;\n        font-size: 11px;\n        text-transform: uppercase;\n        letter-spacing: 1px;\n        margin-bottom: 10px;\n    }\n    \n    .metrics-grid {\n        display: grid;\n        grid-template-columns: repeat(2, 1fr);\n        gap: 10px;\n    }\n    \n    .metric {\n        background: rgba(255, 255, 255, 0.05);\n        border-radius: 5px;\n        padding: 8px;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n    }\n    \n    .metric-label {\n        font-size: 10px;\n        color: #999;\n        text-transform: uppercase;\n        margin-bottom: 4px;\n    }\n    \n    .metric-value {\n        font-size: 18px;\n        font-weight: bold;\n        color: #fff;\n    }\n    \n    .metric-value.good {\n        color: #4CAF50;\n    }\n    \n    .metric-value.warning {\n        color: #FFC107;\n    }\n    \n    .metric-value.danger {\n        color: #F44336;\n    }\n    \n    .metric-value.excellent {\n        color: #00BCD4;\n    }\n    \n    .activity-feed {\n        max-height: 100px;\n        overflow-y: auto;\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 5px;\n        padding: 8px;\n    }\n    \n    .activity-item {\n        display: flex;\n        gap: 8px;\n        font-size: 11px;\n        margin-bottom: 4px;\n        padding-bottom: 4px;\n        border-bottom: 1px solid rgba(255, 255, 255, 0.05);\n    }\n    \n    .activity-item:last-child {\n        border-bottom: none;\n        margin-bottom: 0;\n        padding-bottom: 0;\n    }\n    \n    .activity-time {\n        color: #666;\n        flex-shrink: 0;\n    }\n    \n    .activity-text {\n        color: #ccc;\n        overflow: hidden;\n        text-overflow: ellipsis;\n        white-space: nowrap;\n    }\n    \n    .chart-container {\n        height: 150px;\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 5px;\n        padding: 10px;\n    }\n    \n    .dashboard-controls {\n        display: flex;\n        gap: 5px;\n        margin-top: 10px;\n    }\n    \n    .dashboard-controls .btn {\n        flex: 1;\n        font-size: 11px;\n        padding: 4px 8px;\n    }\n    \n    /* Custom scrollbar */\n    .dashboard-content::-webkit-scrollbar,\n    .activity-feed::-webkit-scrollbar {\n        width: 4px;\n    }\n    \n    .dashboard-content::-webkit-scrollbar-track,\n    .activity-feed::-webkit-scrollbar-track {\n        background: rgba(255, 255, 255, 0.05);\n        border-radius: 2px;\n    }\n    \n    .dashboard-content::-webkit-scrollbar-thumb,\n    .activity-feed::-webkit-scrollbar-thumb {\n        background: rgba(255, 215, 0, 0.3);\n        border-radius: 2px;\n    }\n    \n    /* Mobile responsive */\n    @media (max-width: 768px) {\n        .analytics-dashboard {\n            width: 300px;\n            top: 5px;\n            right: 5px;\n        }\n        \n        .analytics-dashboard.minimized {\n            width: 150px;\n        }\n        \n        .dashboard-content {\n            max-height: 400px;\n        }\n    }\n</style>\n\n\n");
		__builder.AddMarkupContent(151, "<script>\n    window.analyticsCharts = {\n        chart: null,\n        \n        initialize: function(canvasId) {\n            const canvas = document.getElementById(canvasId);\n            if (!canvas) return;\n            \n            const ctx = canvas.getContext('2d');\n            \n            // Simple line chart implementation\n            this.chart = {\n                canvas: canvas,\n                ctx: ctx,\n                data: {\n                    labels: [],\n                    fps: [],\n                    memory: [],\n                    cpu: []\n                }\n            };\n            \n            this.draw();\n        },\n        \n        update: function(labels, fps, memory, cpu) {\n            if (!this.chart) return;\n            \n            this.chart.data = {\n                labels: labels,\n                fps: fps,\n                memory: memory,\n                cpu: cpu\n            };\n            \n            this.draw();\n        },\n        \n        draw: function() {\n            if (!this.chart) return;\n            \n            const ctx = this.chart.ctx;\n            const canvas = this.chart.canvas;\n            const data = this.chart.data;\n            \n            // Clear canvas\n            ctx.clearRect(0, 0, canvas.width, canvas.height);\n            \n            // Set up dimensions\n            const width = canvas.width;\n            const height = canvas.height;\n            const padding = 20;\n            const graphWidth = width - padding * 2;\n            const graphHeight = height - padding * 2;\n            \n            // Draw axes\n            ctx.strokeStyle = '#444';\n            ctx.beginPath();\n            ctx.moveTo(padding, padding);\n            ctx.lineTo(padding, height - padding);\n            ctx.lineTo(width - padding, height - padding);\n            ctx.stroke();\n            \n            if (data.fps.length === 0) return;\n            \n            // Draw FPS line\n            this.drawLine(ctx, data.fps, graphWidth, graphHeight, padding, '#4CAF50', 60);\n            \n            // Draw Memory line\n            this.drawLine(ctx, data.memory, graphWidth, graphHeight, padding, '#2196F3', 500);\n            \n            // Draw CPU line\n            this.drawLine(ctx, data.cpu, graphWidth, graphHeight, padding, '#FF9800', 100);\n        },\n        \n        drawLine: function(ctx, data, width, height, padding, color, maxValue) {\n            ctx.strokeStyle = color;\n            ctx.lineWidth = 2;\n            ctx.beginPath();\n            \n            for (let i = 0; i < data.length; i++) {\n                const x = padding + (i / (data.length - 1)) * width;\n                const y = padding + height - (data[i] / maxValue) * height;\n                \n                if (i === 0) {\n                    ctx.moveTo(x, y);\n                } else {\n                    ctx.lineTo(x, y);\n                }\n            }\n            \n            ctx.stroke();\n        }\n    };\n    \n    window.downloadJson = function(json, filename) {\n        const blob = new Blob([json], { type: 'application/json' });\n        const url = URL.createObjectURL(blob);\n        const a = document.createElement('a');\n        a.href = url;\n        a.download = filename;\n        document.body.appendChild(a);\n        a.click();\n        document.body.removeChild(a);\n        URL.revokeObjectURL(url);\n    };\n</script>");
	}

	protected override async Task OnInitializedAsync()
	{
		Performance.OnMetricsUpdated += HandlePerformanceUpdate;
		Network.OnNetworkStatusChanged += HandleNetworkChange;
		Network.OnQualityChanged += HandleQualityChange;
		_updateTimer = new Timer(async (object? _) =>
		{
			await UpdateMetrics();
		}, null, TimeSpan.Zero, TimeSpan.FromSeconds(1L));
		if (_showCharts)
		{
			await InitializeCharts();
		}
		LogActivity("Analytics dashboard initialized");
	}

	private void HandlePerformanceUpdate(PerformanceMetrics metrics)
	{
		_performanceMetrics = metrics;
		_metricHistory.Add(new MetricSnapshot
		{
			Timestamp = DateTime.UtcNow,
			FPS = metrics.FPS,
			Memory = metrics.MemoryUsageMB,
			CPU = metrics.CPUUsage,
			Latency = Network.Latency
		});
		if (_metricHistory.Count > 60)
		{
			_metricHistory.RemoveAt(0);
		}
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandleNetworkChange(NetworkStatus status)
	{
		LogActivity($"Network status: {status}");
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandleQualityChange(NetworkQuality quality)
	{
		LogActivity($"Network quality: {quality}");
		InvokeAsync((Action)StateHasChanged);
	}

	private async Task UpdateMetrics()
	{
		if (GameState.CurrentState != null)
		{
			_playerCount = GameState.CurrentState.Players?.Count ?? 0;
			_currentTurn = GameState.CurrentState.TurnNumber;
			_totalActions = GameState.CurrentState.AvailableActions?.Count ?? 0;
		}
		TimeSpan timeSpan = DateTime.UtcNow - _gameStartTime;
		_gameDuration = $"{(int)timeSpan.TotalMinutes:00}:{timeSpan.Seconds:00}";
		if (_showCharts && _metricHistory.Any())
		{
			await UpdateCharts();
		}
		await InvokeAsync((Action)StateHasChanged);
	}

	private void LogActivity(string message)
	{
		_recentActivities.Add(new ActivityLog
		{
			Timestamp = DateTime.UtcNow,
			Message = message
		});
		if (_recentActivities.Count > 20)
		{
			_recentActivities.RemoveAt(0);
		}
	}

	private void ToggleMinimize()
	{
		_isMinimized = !_isMinimized;
	}

	private async Task ToggleCharts()
	{
		_showCharts = !_showCharts;
		if (_showCharts)
		{
			await Task.Delay(100);
			await InitializeCharts();
		}
	}

	private async Task InitializeCharts()
	{
		await JS.InvokeVoidAsync("analyticsCharts.initialize", "performance-chart");
	}

	private async Task UpdateCharts()
	{
		string[] array = _metricHistory.Select((MetricSnapshot m) => m.Timestamp.ToString("HH:mm:ss")).ToArray();
		double[] array2 = _metricHistory.Select((MetricSnapshot m) => m.FPS).ToArray();
		double[] array3 = _metricHistory.Select((MetricSnapshot m) => m.Memory).ToArray();
		double[] array4 = _metricHistory.Select((MetricSnapshot m) => m.CPU).ToArray();
		await JS.InvokeVoidAsync("analyticsCharts.update", array, array2, array3, array4);
	}

	private async Task ExportMetrics()
	{
		string text = JsonSerializer.Serialize(new
		{
			Timestamp = DateTime.UtcNow,
			Performance = _performanceMetrics,
			Network = new { Network.IsOnline, Network.Latency, Network.Quality, Network.PacketLoss },
			Game = new
			{
				PlayerCount = _playerCount,
				Turn = _currentTurn,
				Duration = _gameDuration,
				Actions = _totalActions
			},
			History = _metricHistory,
			Activities = _recentActivities
		}, new JsonSerializerOptions
		{
			WriteIndented = true
		});
		await JS.InvokeVoidAsync("downloadJson", text, $"analytics-{DateTime.UtcNow:yyyyMMdd-HHmmss}.json");
		LogActivity("Metrics exported");
	}

	private void ResetMetrics()
	{
		_metricHistory.Clear();
		_recentActivities.Clear();
		_totalActions = 0;
		_gameStartTime = DateTime.UtcNow;
		LogActivity("Metrics reset");
	}

	private string GetFPSClass(double fps)
	{
		if (!(fps >= 50.0))
		{
			if (!(fps >= 30.0))
			{
				if (!(fps >= 20.0))
				{
					return "danger";
				}
				return "warning";
			}
			return "good";
		}
		return "excellent";
	}

	private string GetCPUClass(double cpu)
	{
		if (!(cpu <= 30.0))
		{
			if (!(cpu <= 60.0))
			{
				if (!(cpu <= 80.0))
				{
					return "danger";
				}
				return "warning";
			}
			return "good";
		}
		return "excellent";
	}

	private string GetNetworkClass(bool online)
	{
		if (!online)
		{
			return "danger";
		}
		return "good";
	}

	private string GetLatencyClass(int latency)
	{
		if (latency > 50)
		{
			if (latency > 150)
			{
				if (latency > 300)
				{
					return "danger";
				}
				return "warning";
			}
			return "good";
		}
		return "excellent";
	}

	private string GetQualityClass(NetworkQuality quality)
	{
		return quality switch
		{
			NetworkQuality.Excellent => "excellent",
			NetworkQuality.Good => "good",
			NetworkQuality.Fair => "warning",
			NetworkQuality.Poor => "danger",
			_ => "warning",
		};
	}

	private string GetPacketLossClass(double loss)
	{
		if (!(loss <= 1.0))
		{
			if (!(loss <= 5.0))
			{
				if (!(loss <= 10.0))
				{
					return "danger";
				}
				return "warning";
			}
			return "good";
		}
		return "excellent";
	}

	public void Dispose()
	{
		_updateTimer?.Dispose();
		Performance.OnMetricsUpdated -= HandlePerformanceUpdate;
		Network.OnNetworkStatusChanged -= HandleNetworkChange;
		Network.OnQualityChanged -= HandleQualityChange;
	}
}
