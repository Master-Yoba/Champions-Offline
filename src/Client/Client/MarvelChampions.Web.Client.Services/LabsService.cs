using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public sealed class LabsService
{
	public sealed class LabsStateDto
	{
		public bool Campaigns { get; set; } = true;
	}

	private const string StorageKey = "mc-labs";

	private const string CampaignsValue = "campaigns";

	private readonly IJSRuntime _js;

	private readonly HttpClient _http;

	private bool _optedIn;

	private bool _serverOpen = true;

	private bool _loaded;

	public bool Campaigns => true;

	public bool OptedIn => _optedIn;

	public bool ServerOpen => _serverOpen;

	public event Action? Changed;

	public LabsService(IJSRuntime js, HttpClient http, NavigationManager nav)
	{
		_js = js;
		_http = http;
		if (!(_js is IJSInProcessRuntime iJSInProcessRuntime))
		{
			return;
		}
		try
		{
			_optedIn = iJSInProcessRuntime.Invoke<bool>("mcLabs.get", Array.Empty<object>());
		}
		catch
		{
			try
			{
				string text = (nav.Uri.Contains("labs=campaigns") ? "campaigns" : (nav.Uri.Contains("labs=off") ? "" : null));
				if (text != null)
				{
					iJSInProcessRuntime.InvokeVoid("localStorage.setItem", "mc-labs", text);
				}
				_optedIn = iJSInProcessRuntime.Invoke<string>("localStorage.getItem", new object[1] { "mc-labs" }) == "campaigns";
			}
			catch
			{
				_optedIn = false;
			}
		}
	}

	public async Task LoadAsync()
	{
		if (_loaded)
		{
			return;
		}
		_loaded = true;
		try
		{
			LabsStateDto labsStateDto = await _http.GetFromJsonAsync<LabsStateDto>("api/labs");
			if (labsStateDto != null)
			{
				_serverOpen = labsStateDto.Campaigns;
			}
		}
		catch
		{
			_serverOpen = true;
		}
		Changed?.Invoke();
	}

	public async Task SetOptedInAsync(bool on)
	{
		_optedIn = on;
		try
		{
			await _js.InvokeVoidAsync("mcLabs.set", on);
		}
		catch
		{
			try
			{
				await _js.InvokeVoidAsync("localStorage.setItem", "mc-labs", on ? "campaigns" : "");
			}
			catch
			{
			}
		}
		Changed?.Invoke();
	}
}
