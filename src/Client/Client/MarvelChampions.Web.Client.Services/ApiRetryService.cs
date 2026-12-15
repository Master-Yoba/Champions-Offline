using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Polly;
using Polly.CircuitBreaker;

namespace MarvelChampions.Web.Client.Services;

public class ApiRetryService
{
	private readonly HttpClient _httpClient;

	private readonly IToastService _toastService;

	private readonly IAsyncPolicy<HttpResponseMessage> _retryPolicy;

	private readonly Dictionary<string, DateTime> _failureTracking = new Dictionary<string, DateTime>();

	private readonly SemaphoreSlim _rateLimiter = new SemaphoreSlim(3, 3);

	public ApiRetryService(HttpClient httpClient, IToastService toastService)
	{
		_httpClient = httpClient;
		_toastService = toastService;
		_retryPolicy = Policy.HandleResult((HttpResponseMessage r) => r.StatusCode == HttpStatusCode.RequestTimeout || r.StatusCode == HttpStatusCode.ServiceUnavailable).Or<HttpRequestException>().Or<TaskCanceledException>()
			.WaitAndRetryAsync(3, (int retryAttempt) => TimeSpan.FromSeconds(Math.Pow(2.0, retryAttempt)), (DelegateResult<HttpResponseMessage> outcome, TimeSpan timespan, int retryCount, Context context) =>
			{
				object value = (context.TryGetValue("endpoint", out var value2) ? value2 : "unknown");
				Console.WriteLine($"Retry {retryCount} after {timespan}s for {value}");
				if (retryCount == 2)
				{
					_toastService.ShowWarning("Connection issues detected. Retrying...");
				}
			})
			.WrapAsync(Policy.HandleResult((HttpResponseMessage r) => r.StatusCode == HttpStatusCode.ServiceUnavailable).CircuitBreakerAsync(3, TimeSpan.FromSeconds(30L), (DelegateResult<HttpResponseMessage> result, TimeSpan duration) =>
			{
				_toastService.ShowError($"Service temporarily unavailable. Retrying in {duration.TotalSeconds}s...");
			}, () =>
			{
				_toastService.ShowSuccess("Connection restored!");
			}));
	}

	public async Task<T?> GetWithRetryAsync<T>(string endpoint, CancellationToken cancellationToken = default(CancellationToken))
	{
		await _rateLimiter.WaitAsync(cancellationToken);
		try
		{
			Context context = new Context { ["endpoint"] = endpoint };
			HttpResponseMessage httpResponseMessage = await _retryPolicy.ExecuteAsync(async (Context ctx, CancellationToken ct) => await _httpClient.GetAsync(endpoint, ct), context, cancellationToken);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return JsonSerializer.Deserialize<T>(await httpResponseMessage.Content.ReadAsStringAsync(cancellationToken), new JsonSerializerOptions
				{
					PropertyNameCaseInsensitive = true
				});
			}
			RecordFailure(endpoint);
			HandleErrorResponse(httpResponseMessage, endpoint);
			return default;
		}
		catch (BrokenCircuitException)
		{
			Console.WriteLine("Circuit breaker open for " + endpoint);
			_toastService.ShowError("Service is currently unavailable. Please try again later.");
			return default;
		}
		catch (TaskCanceledException)
		{
			Console.WriteLine("Request timeout for " + endpoint);
			_toastService.ShowError("Request timed out. Please check your connection.");
			return default;
		}
		catch (Exception ex3)
		{
			Console.WriteLine("Unexpected error for " + endpoint + ": " + ex3.Message);
			_toastService.ShowError("An unexpected error occurred. Please try again.");
			return default;
		}
		finally
		{
			_rateLimiter.Release();
		}
	}

	public async Task<TResponse?> PostWithRetryAsync<TRequest, TResponse>(string endpoint, TRequest data, CancellationToken cancellationToken = default(CancellationToken))
	{
		await _rateLimiter.WaitAsync(cancellationToken);
		try
		{
			Context context = new Context { ["endpoint"] = endpoint };
			string body = JsonSerializer.Serialize(data);
			HttpResponseMessage httpResponseMessage = await _retryPolicy.ExecuteAsync(async (Context ctx, CancellationToken ct) => await _httpClient.PostAsync(endpoint, new StringContent(body, Encoding.UTF8, "application/json"), ct), context, cancellationToken);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return JsonSerializer.Deserialize<TResponse>(await httpResponseMessage.Content.ReadAsStringAsync(cancellationToken), new JsonSerializerOptions
				{
					PropertyNameCaseInsensitive = true
				});
			}
			if (httpResponseMessage.StatusCode == HttpStatusCode.Conflict)
			{
				string value = (await httpResponseMessage.Content.ReadAsStringAsync(cancellationToken)).Trim().Trim('"');
				if (string.IsNullOrWhiteSpace(value))
				{
				}
			}
			else
			{
				RecordFailure(endpoint);
				HandleErrorResponse(httpResponseMessage, endpoint);
			}
			return default;
		}
		catch (Exception ex)
		{
			Console.WriteLine("POST error for " + endpoint + ": " + ex.Message);
			_toastService.ShowError("Failed to send data. Please try again.");
			return default;
		}
		finally
		{
			_rateLimiter.Release();
		}
	}

	private void HandleErrorResponse(HttpResponseMessage response, string endpoint)
	{
		string text = response.StatusCode switch
		{
			HttpStatusCode.NotFound => "The requested resource was not found.",
			HttpStatusCode.Unauthorized => "You are not authorized. Please log in again.",
			HttpStatusCode.Forbidden => "You don't have permission to access this resource.",
			HttpStatusCode.BadRequest => "Invalid request. Please check your input.",
			HttpStatusCode.InternalServerError => "Server error. Please try again later.",
			HttpStatusCode.ServiceUnavailable => "Service is temporarily unavailable.",
			HttpStatusCode.TooManyRequests => "Too many requests. Please slow down.",
			_ => $"Request failed with status {response.StatusCode}",
		};
		Console.WriteLine($"API Error for {endpoint}: {response.StatusCode} - {text}");
		if (response.StatusCode == HttpStatusCode.Unauthorized || response.StatusCode == HttpStatusCode.Forbidden)
		{
			_toastService.ShowError(text);
		}
	}

	private void RecordFailure(string endpoint)
	{
		_failureTracking[endpoint] = DateTime.UtcNow;
		DateTime cutoff = DateTime.UtcNow.AddMinutes(-5.0);
		foreach (string item in (from kvp in _failureTracking
			where kvp.Value < cutoff
			select kvp.Key).ToList())
		{
			_failureTracking.Remove(item);
		}
	}

	public bool IsEndpointHealthy(string endpoint)
	{
		if (_failureTracking.TryGetValue(endpoint, out var value))
		{
			return (DateTime.UtcNow - value).TotalMinutes > 1.0;
		}
		return true;
	}

	public void ResetCircuitBreaker()
	{
		_failureTracking.Clear();
		Console.WriteLine("Circuit breaker reset");
	}
}
