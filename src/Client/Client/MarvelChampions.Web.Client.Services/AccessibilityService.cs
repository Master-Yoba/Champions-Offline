using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class AccessibilityService
{
	private readonly IJSRuntime _jsRuntime;

	private AccessibilitySettings _settings = new AccessibilitySettings();

	private bool _isInitialized;

	public AccessibilitySettings Settings => _settings;

	public event Action<AccessibilitySettings>? OnSettingsChanged;

	public AccessibilityService(IJSRuntime jsRuntime)
	{
		_jsRuntime = jsRuntime;
		InitializeAsync();
	}

	private async Task InitializeAsync()
	{
		_ = 2;
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(_jsRuntime, "localStorage.getItem", new object[1] { "accessibilitySettings" });
			if (!string.IsNullOrEmpty(text))
			{
				_settings = JsonSerializer.Deserialize<AccessibilitySettings>(text) ?? new AccessibilitySettings();
			}
			await _jsRuntime.InvokeVoidAsync("accessibilityManager.initialize", DotNetObjectReference.Create(this));
			await ApplySettings(_settings);
			_isInitialized = true;
		}
		catch (Exception ex)
		{
			Console.WriteLine("Failed to initialize accessibility service: " + ex.Message);
		}
	}

	public async Task UpdateSettings(AccessibilitySettings newSettings)
	{
		_settings = newSettings;
		string text = JsonSerializer.Serialize(_settings);
		await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "accessibilitySettings", text);
		await ApplySettings(_settings);
		OnSettingsChanged?.Invoke(_settings);
		Console.WriteLine("Accessibility settings updated");
	}

	private async Task ApplySettings(AccessibilitySettings settings)
	{
		if (_isInitialized || settings == _settings)
		{
			if (settings.ScreenReaderEnabled)
			{
				await _jsRuntime.InvokeVoidAsync("accessibilityManager.enableScreenReader");
			}
			if (!settings.HighContrastMode)
			{
				await _jsRuntime.InvokeVoidAsync("accessibilityManager.disableHighContrast");
			}
			else
			{
				await _jsRuntime.InvokeVoidAsync("accessibilityManager.setHighContrast", settings.ContrastLevel);
			}
			await _jsRuntime.InvokeVoidAsync("accessibilityManager.setFontSize", settings.FontSize);
			if (!settings.ReduceMotion)
			{
				await _jsRuntime.InvokeVoidAsync("accessibilityManager.enableMotion");
			}
			else
			{
				await _jsRuntime.InvokeVoidAsync("accessibilityManager.reduceMotion");
			}
			if (settings.ColorBlindMode != ColorBlindMode.None)
			{
				await _jsRuntime.InvokeVoidAsync("accessibilityManager.setColorBlindMode", settings.ColorBlindMode.ToString());
			}
			if (settings.KeyboardNavigationEnabled)
			{
				await _jsRuntime.InvokeVoidAsync("accessibilityManager.enableKeyboardNav");
			}
			if (settings.EnhancedFocusIndicators)
			{
				await _jsRuntime.InvokeVoidAsync("accessibilityManager.enhanceFocusIndicators");
			}
			if (settings.SoundCuesEnabled)
			{
				await _jsRuntime.InvokeVoidAsync("accessibilityManager.enableSoundCues");
			}
		}
	}

	public async Task Announce(string message, AnnouncementPriority priority = AnnouncementPriority.Polite)
	{
		if (_settings.ScreenReaderEnabled)
		{
			await _jsRuntime.InvokeVoidAsync("accessibilityManager.announce", message, priority.ToString().ToLower());
		}
	}

	public async Task AnnounceGameAction(string action, string details = "")
	{
		if (_settings.ScreenReaderEnabled)
		{
			string message = (string.IsNullOrEmpty(details) ? action : (action + ". " + details));
			await Announce(message, AnnouncementPriority.Assertive);
		}
	}

	public async Task AnnounceCard(string cardName, string cardType, int? cost = null, string? description = null)
	{
		if (_settings.ScreenReaderEnabled)
		{
			string text = cardName + ", " + cardType;
			if (cost.HasValue)
			{
				text += $", Cost: {cost}";
			}
			if (!string.IsNullOrEmpty(description))
			{
				text = text + ". " + description;
			}
			await Announce(text);
		}
	}

	public async Task SetFocus(string elementId)
	{
		await _jsRuntime.InvokeVoidAsync("accessibilityManager.setFocus", elementId);
	}

	public async Task TrapFocus(string containerId)
	{
		await _jsRuntime.InvokeVoidAsync("accessibilityManager.trapFocus", containerId);
	}

	public async Task ReleaseFocusTrap()
	{
		await _jsRuntime.InvokeVoidAsync("accessibilityManager.releaseFocusTrap");
	}

	public async Task<bool> IsKeyboardNavActive()
	{
		return await JSRuntimeExtensions.InvokeAsync<bool>(_jsRuntime, "accessibilityManager.isKeyboardNavActive", Array.Empty<object>());
	}

	public async Task NavigateToNextElement()
	{
		await _jsRuntime.InvokeVoidAsync("accessibilityManager.navigateNext");
	}

	public async Task NavigateToPreviousElement()
	{
		await _jsRuntime.InvokeVoidAsync("accessibilityManager.navigatePrevious");
	}

	public async Task HighlightElement(string elementId, int durationMs = 2000)
	{
		if (_settings.VisualCuesEnabled)
		{
			await _jsRuntime.InvokeVoidAsync("accessibilityManager.highlightElement", elementId, durationMs);
		}
	}

	public async Task<SystemAccessibilityPreferences> GetSystemPreferences()
	{
		return await JSRuntimeExtensions.InvokeAsync<SystemAccessibilityPreferences>(_jsRuntime, "accessibilityManager.getSystemPreferences", Array.Empty<object>());
	}

	public async Task ApplySystemPreferences()
	{
		SystemAccessibilityPreferences systemAccessibilityPreferences = await GetSystemPreferences();
		_settings.ReduceMotion = systemAccessibilityPreferences.PrefersReducedMotion;
		_settings.HighContrastMode = systemAccessibilityPreferences.PrefersHighContrast;
		await UpdateSettings(_settings);
	}

	[JSInvokable]
	public void OnKeyboardShortcut(string action)
	{
		switch (action)
		{
		case "toggleHighContrast":
			ToggleHighContrast();
			break;
		case "increaseFontSize":
			IncreaseFontSize();
			break;
		case "decreaseFontSize":
			DecreaseFontSize();
			break;
		case "toggleScreenReader":
			ToggleScreenReader();
			break;
		}
	}

	public async Task ToggleHighContrast()
	{
		_settings.HighContrastMode = !_settings.HighContrastMode;
		await UpdateSettings(_settings);
	}

	public async Task IncreaseFontSize()
	{
		if (_settings.FontSize < FontSize.ExtraLarge)
		{
			_settings.FontSize++;
			await UpdateSettings(_settings);
		}
	}

	public async Task DecreaseFontSize()
	{
		if (_settings.FontSize > FontSize.Small)
		{
			_settings.FontSize--;
			await UpdateSettings(_settings);
		}
	}

	public async Task ToggleScreenReader()
	{
		_settings.ScreenReaderEnabled = !_settings.ScreenReaderEnabled;
		await UpdateSettings(_settings);
	}
}
