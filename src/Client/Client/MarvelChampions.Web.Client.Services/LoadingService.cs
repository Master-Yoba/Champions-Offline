using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MarvelChampions.Web.Client.Services;

public class LoadingService
{
	private readonly ConcurrentDictionary<string, LoadingContext> _loadingContexts = new ConcurrentDictionary<string, LoadingContext>();

	public bool IsLoading => _loadingContexts.Any((KeyValuePair<string, LoadingContext> x) => x.Value.IsActive);

	public event Action? OnStateChanged;

	public LoadingContext? GetContext(string key)
	{
		if (!_loadingContexts.TryGetValue(key, out LoadingContext value))
		{
			return null;
		}
		return value;
	}

	public LoadingContext StartLoading(string key, string message = "Loading...", string? theme = null)
	{
		LoadingContext loadingContext = new LoadingContext
		{
			Key = key,
			Message = message,
			Theme = theme,
			IsActive = true,
			StartTime = DateTime.UtcNow
		};
		_loadingContexts[key] = loadingContext;
		OnStateChanged?.Invoke();
		return loadingContext;
	}

	public void UpdateMessage(string key, string message)
	{
		if (_loadingContexts.TryGetValue(key, out LoadingContext value))
		{
			value.Message = message;
			value.StatusMessages.Add($"[{DateTime.UtcNow:HH:mm:ss}] {message}");
			OnStateChanged?.Invoke();
		}
	}

	public void UpdateProgress(string key, int progress)
	{
		if (_loadingContexts.TryGetValue(key, out LoadingContext value))
		{
			value.Progress = progress;
			OnStateChanged?.Invoke();
		}
	}

	public void StopLoading(string key)
	{
		if (_loadingContexts.TryRemove(key, out LoadingContext value))
		{
			value.IsActive = false;
			OnStateChanged?.Invoke();
		}
	}

	public void StopAll()
	{
		_loadingContexts.Clear();
		OnStateChanged?.Invoke();
	}

	public async Task<T> WrapAsync<T>(string key, Func<Task<T>> operation, string message = "Processing...", string? theme = null)
	{
		StartLoading(key, message, theme);
		try
		{
			return await operation();
		}
		finally
		{
			StopLoading(key);
		}
	}

	public async Task WrapAsync(string key, Func<Task> operation, string message = "Processing...", string? theme = null)
	{
		StartLoading(key, message, theme);
		try
		{
			await operation();
		}
		finally
		{
			StopLoading(key);
		}
	}
}
