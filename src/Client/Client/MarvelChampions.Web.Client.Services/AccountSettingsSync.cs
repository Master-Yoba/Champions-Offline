using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public sealed class AccountSettingsSync : IDisposable
{
	private readonly IJSRuntime _js;

	private readonly HttpClient _http;

	private readonly AuthenticationStateProvider _authState;

	private DotNetObjectReference<AccountSettingsSync>? _ref;

	public AccountSettingsSync(IJSRuntime js, HttpClient http, AuthenticationStateProvider authState)
	{
		_js = js;
		_http = http;
		_authState = authState;
		_authState.AuthenticationStateChanged += OnAuthStateChanged;
	}

	public async Task StartAsync()
	{
		_ = 3;
		try
		{
			ClaimsPrincipal user = (await _authState.GetAuthenticationStateAsync()).User;
			if (user != null && user.Identity?.IsAuthenticated == true)
			{
				AccountSettingsDto accountSettingsDto = await _http.GetFromJsonAsync<AccountSettingsDto>("api/user-preferences/settings");
				if (_ref == null)
				{
					_ref = DotNetObjectReference.Create(this);
				}
				string text = await JSRuntimeExtensions.InvokeAsync<string>(_js, "mcAccountSettings.start", new object[3]
				{
					_ref,
					AccountSettings.Keys,
					accountSettingsDto?.Settings
				});
				if (text != null)
				{
					await Push(text);
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("[Settings] Account settings not synced: " + ex.Message);
		}
	}

	[JSInvokable]
	public async Task Push(string settingsJson)
	{
		if (string.IsNullOrEmpty(settingsJson) || settingsJson.Length > 65536)
		{
			return;
		}
		try
		{
			await _http.PutAsJsonAsync("api/user-preferences/settings", new AccountSettingsDto
			{
				Settings = settingsJson
			});
		}
		catch
		{
		}
	}

	private async void OnAuthStateChanged(Task<AuthenticationState> task)
	{
		_ = 1;
		try
		{
			ClaimsPrincipal user = (await task).User;
			if (user == null || user.Identity?.IsAuthenticated != true)
			{
				await _js.InvokeVoidAsync("mcAccountSettings.stop");
			}
		}
		catch
		{
		}
	}

	public void Dispose()
	{
		_authState.AuthenticationStateChanged -= OnAuthStateChanged;
		_ref?.Dispose();
	}
}
