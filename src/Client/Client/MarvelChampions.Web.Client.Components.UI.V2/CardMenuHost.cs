using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public sealed class CardMenuHost
{
	public const int MinWidth = 900;

	public CardMenuRequest? Current { get; private set; }

	public Func<bool>? Blocked { get; set; }

	public event Action? Changed;

	public async Task<bool> TryOpen(IJSRuntime js, CardMenuRequest request)
	{
		if (Blocked?.Invoke() ?? false)
		{
			return false;
		}
		try
		{
			if (await JSRuntimeExtensions.InvokeAsync<double>(js, "mcUi.viewportWidth", Array.Empty<object>()) < 900.0)
			{
				return false;
			}
		}
		catch
		{
			return false;
		}
		Current = request;
		Changed?.Invoke();
		return true;
	}

	public void Close()
	{
		if (Current != null)
		{
			Current = null;
			Changed?.Invoke();
		}
	}
}
