using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class KeyboardService : IDisposable
{
	private readonly IJSRuntime _jsRuntime;

	private Dictionary<string, Func<Task>> _keyHandlers = new Dictionary<string, Func<Task>>();

	private DotNetObjectReference<KeyboardService>? _objRef;

	public KeyboardService(IJSRuntime jsRuntime)
	{
		_jsRuntime = jsRuntime;
	}

	public async Task InitializeAsync()
	{
		_objRef = DotNetObjectReference.Create(this);
		await _jsRuntime.InvokeVoidAsync("keyboardInterop.initialize", _objRef);
	}

	public void RegisterHandler(string key, Func<Task> handler)
	{
		string key2 = NormalizeKey(key);
		_keyHandlers[key2] = handler;
	}

	public void UnregisterHandler(string key)
	{
		string key2 = NormalizeKey(key);
		_keyHandlers.Remove(key2);
	}

	public void ClearHandlers()
	{
		_keyHandlers.Clear();
	}

	[JSInvokable]
	public async Task OnKeyPress(string key, bool ctrlKey, bool shiftKey, bool altKey)
	{
		string keyCombo = BuildKeyCombo(key, ctrlKey, shiftKey, altKey);
		if (_keyHandlers.TryGetValue(keyCombo, out Func<Task> value))
		{
			try
			{
				await value();
			}
			catch (Exception ex)
			{
				Console.WriteLine("Error handling key press '" + keyCombo + "': " + ex.Message);
			}
		}
	}

	private string BuildKeyCombo(string key, bool ctrlKey, bool shiftKey, bool altKey)
	{
		List<string> list = new List<string>();
		if (ctrlKey)
		{
			list.Add("Ctrl");
		}
		if (shiftKey)
		{
			list.Add("Shift");
		}
		if (altKey)
		{
			list.Add("Alt");
		}
		list.Add(NormalizeKey(key));
		return string.Join("+", list);
	}

	private string NormalizeKey(string key)
	{
		return key.ToUpperInvariant() switch
		{
			" " => "Space",
			"ESCAPE" => "Escape",
			"ESC" => "Escape",
			"ENTER" => "Enter",
			"RETURN" => "Enter",
			"TAB" => "Tab",
			"ARROWUP" => "ArrowUp",
			"ARROWDOWN" => "ArrowDown",
			"ARROWLEFT" => "ArrowLeft",
			"ARROWRIGHT" => "ArrowRight",
			_ => key.ToUpperInvariant(),
		};
	}

	public void Dispose()
	{
		_objRef?.Dispose();
	}
}
