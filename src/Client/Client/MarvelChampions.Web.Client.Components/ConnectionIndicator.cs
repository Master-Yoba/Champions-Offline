using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.SignalR.Client;

namespace MarvelChampions.Web.Client.Components;

public class ConnectionIndicator : ComponentBase, IDisposable
{
	private enum ConnectionState
	{
		Connected,
		Disconnected,
		Reconnecting,
		Connecting
	}

	private ConnectionState _connectionState = ConnectionState.Disconnected;

	[Inject]
	private GameHubService HubService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "connection-indicator d-flex align-items-center gap-2");
		switch (_connectionState)
		{
		case ConnectionState.Connected:
			__builder.AddMarkupContent(2, "<span class=\"status-dot bg-success\"></span>\n            ");
			__builder.AddMarkupContent(3, "<span class=\"connection-text text-success\">Connected</span>");
			break;
		case ConnectionState.Reconnecting:
			__builder.AddMarkupContent(4, "<span class=\"status-dot bg-warning pulse\"></span>\n            ");
			__builder.AddMarkupContent(5, "<span class=\"connection-text text-warning\">Reconnecting...</span>");
			break;
		case ConnectionState.Disconnected:
			__builder.AddMarkupContent(6, "<span class=\"status-dot bg-danger\"></span>\n            ");
			__builder.AddMarkupContent(7, "<span class=\"connection-text text-danger\">Disconnected</span>\n            ");
			__builder.OpenElement(8, "button");
			__builder.AddAttribute(9, "class", "btn btn-sm btn-outline-light ms-1");
			__builder.AddAttribute(10, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ReconnectAsync));
			__builder.AddMarkupContent(11, "\n                Retry\n            ");
			__builder.CloseElement();
			break;
		case ConnectionState.Connecting:
			__builder.AddMarkupContent(12, "<span class=\"status-dot bg-info pulse\"></span>\n            ");
			__builder.AddMarkupContent(13, "<span class=\"connection-text text-info\">Connecting...</span>");
			break;
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(14, "\n\n");
		__builder.AddMarkupContent(15, "<style>\n    .connection-indicator {\n        position: fixed;\n        top: 20px;\n        left: 20px;\n        background: linear-gradient(135deg, rgba(26, 26, 46, 0.95), rgba(22, 33, 62, 0.95));\n        border: 1px solid rgba(255, 215, 0, 0.3);\n        border-radius: 20px;\n        padding: 8px 16px;\n        font-size: 0.875rem;\n        box-shadow: 0 4px 12px rgba(0, 0, 0, 0.5);\n        z-index: 1500;\n        transition: all 0.3s ease;\n    }\n    \n    .connection-indicator:hover {\n        border-color: var(--marvel-gold);\n        box-shadow: 0 6px 16px rgba(255, 215, 0, 0.2);\n    }\n\n    .status-dot {\n        width: 10px;\n        height: 10px;\n        border-radius: 50%;\n        display: inline-block;\n        box-shadow: 0 0 10px currentColor;\n    }\n\n    .status-dot.pulse {\n        animation: pulse 1.5s infinite;\n    }\n\n    @keyframes pulse {\n        0% { \n            opacity: 1;\n            box-shadow: 0 0 10px currentColor;\n        }\n        50% { \n            opacity: 0.4;\n            box-shadow: 0 0 20px currentColor;\n        }\n        100% { \n            opacity: 1;\n            box-shadow: 0 0 10px currentColor;\n        }\n    }\n\n    .connection-text {\n        white-space: nowrap;\n        font-weight: 500;\n    }\n    \n    .connection-indicator button {\n        background: rgba(237, 29, 36, 0.2);\n        border: 1px solid var(--marvel-red);\n        color: #ff6b6b;\n        padding: 2px 8px;\n        font-size: 0.75rem;\n        transition: all 0.2s;\n    }\n    \n    .connection-indicator button:hover {\n        background: rgba(237, 29, 36, 0.3);\n        transform: scale(1.05);\n    }\n    \n    /* Success state */\n    .connection-indicator .bg-success {\n        background-color: #51cf66 !important;\n    }\n    \n    .connection-indicator .text-success {\n        color: #51cf66 !important;\n    }\n    \n    /* Warning state */\n    .connection-indicator .bg-warning {\n        background-color: #ffd43b !important;\n    }\n    \n    .connection-indicator .text-warning {\n        color: #ffd43b !important;\n    }\n    \n    /* Danger state */\n    .connection-indicator .bg-danger {\n        background-color: #ff6b6b !important;\n    }\n    \n    .connection-indicator .text-danger {\n        color: #ff6b6b !important;\n    }\n    \n    /* Info state */\n    .connection-indicator .bg-info {\n        background-color: #4dabf7 !important;\n    }\n    \n    .connection-indicator .text-info {\n        color: #4dabf7 !important;\n    }\n    \n    @media (max-width: 768px) {\n        .connection-indicator {\n            top: 10px;\n            left: 10px;\n            font-size: 0.75rem;\n            padding: 6px 12px;\n        }\n    }\n</style>");
	}

	protected override void OnInitialized()
	{
		HubService.OnConnected += HandleConnected;
		HubService.OnDisconnected += HandleDisconnected;
		HubService.OnReconnecting += HandleReconnecting;
		HubService.OnReconnected += HandleReconnected;
		UpdateConnectionState();
	}

	private void UpdateConnectionState()
	{
		_connectionState = HubService.ConnectionState switch
		{
			HubConnectionState.Connected => ConnectionState.Connected,
			HubConnectionState.Connecting => ConnectionState.Connecting,
			HubConnectionState.Reconnecting => ConnectionState.Reconnecting,
			_ => ConnectionState.Disconnected,
		};
	}

	private void HandleConnected()
	{
		_connectionState = ConnectionState.Connected;
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandleDisconnected(string? error)
	{
		_connectionState = ConnectionState.Disconnected;
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandleReconnecting()
	{
		_connectionState = ConnectionState.Reconnecting;
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandleReconnected(string? connectionId)
	{
		_connectionState = ConnectionState.Connected;
		InvokeAsync((Action)StateHasChanged);
	}

	private async Task ReconnectAsync()
	{
		_connectionState = ConnectionState.Connecting;
		StateHasChanged();
		try
		{
			await HubService.StartAsync();
		}
		catch (Exception)
		{
			_connectionState = ConnectionState.Disconnected;
			StateHasChanged();
		}
	}

	public void Dispose()
	{
		HubService.OnConnected -= HandleConnected;
		HubService.OnDisconnected -= HandleDisconnected;
		HubService.OnReconnecting -= HandleReconnecting;
		HubService.OnReconnected -= HandleReconnected;
	}
}
