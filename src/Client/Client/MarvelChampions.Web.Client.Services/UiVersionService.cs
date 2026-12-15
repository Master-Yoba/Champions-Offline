using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public sealed class UiVersionService
{
	private readonly IJSRuntime _js;

	private bool _resolved;

	public bool IsV2 { get; private set; } = true;

	public string Current
	{
		get
		{
			if (!IsV2)
			{
				return "v1";
			}
			return "v2";
		}
	}

	public UiVersionService(IJSRuntime js)
	{
		_js = js;
	}

	public void Initialize()
	{
		if (_resolved)
		{
			return;
		}
		_resolved = true;
		if (!(_js is IJSInProcessRuntime iJSInProcessRuntime))
		{
			return;
		}
		try
		{
			IsV2 = iJSInProcessRuntime.Invoke<string>("mcUi.current", Array.Empty<object>()) != "v1";
		}
		catch
		{
			IsV2 = true;
		}
	}

	public async Task SwitchToAsync(string version)
	{
		if ((version == "v1" || version == "v2") ? true : false)
		{
			await _js.InvokeVoidAsync("mcUi.set", version);
		}
	}
}
