using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.Authorization;

namespace MarvelChampions.Web.Client.Services;

public class CustomAuthStateProvider : AuthenticationStateProvider
{
	private class AuthMeResponse
	{
		public bool Success { get; set; }

		public string? Message { get; set; }

		public UserInfo? User { get; set; }
	}

	private class UserInfo
	{
		public string Id { get; set; } = "";

		public string Email { get; set; } = "";

		public string? DisplayName { get; set; }

		public bool IsAdmin { get; set; }
	}

	private readonly HttpClient _http;

	private AuthenticationState? _cachedAuthState;

	private DateTime _cacheExpiry = DateTime.MinValue;

	private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30L);

	public CustomAuthStateProvider(HttpClient http)
	{
		_http = http;
	}

	public override async Task<AuthenticationState> GetAuthenticationStateAsync()
	{
		if (_cachedAuthState != null && DateTime.UtcNow < _cacheExpiry)
		{
			return _cachedAuthState;
		}
		try
		{
			HttpResponseMessage httpResponseMessage = await _http.GetAsync("api/auth/me");
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				AuthMeResponse authMeResponse = await httpResponseMessage.Content.ReadFromJsonAsync<AuthMeResponse>();
				if (authMeResponse != null && authMeResponse.Success && authMeResponse.User != null)
				{
					List<Claim> list = new List<Claim>
					{
						new Claim("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name", authMeResponse.User.DisplayName ?? authMeResponse.User.Email),
						new Claim("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress", authMeResponse.User.Email)
					};
					if (!string.IsNullOrEmpty(authMeResponse.User.Id))
					{
						list.Add(new Claim("http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier", authMeResponse.User.Id));
					}
					if (authMeResponse.User.IsAdmin)
					{
						list.Add(new Claim("http://schemas.microsoft.com/ws/2008/06/identity/claims/role", "Admin"));
					}
					ClaimsPrincipal user = new ClaimsPrincipal(new ClaimsIdentity(list, "cookie"));
					_cachedAuthState = new AuthenticationState(user);
					_cacheExpiry = DateTime.UtcNow.Add(CacheDuration);
					return _cachedAuthState;
				}
			}
		}
		catch (Exception ex)
		{
			Console.WriteLine("[Auth] Error checking auth state: " + ex.Message);
		}
		_cachedAuthState = new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
		_cacheExpiry = DateTime.UtcNow.Add(CacheDuration);
		return _cachedAuthState;
	}

	public void NotifyAuthenticationStateChanged()
	{
		_cachedAuthState = null;
		_cacheExpiry = DateTime.MinValue;
		NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
	}
}
