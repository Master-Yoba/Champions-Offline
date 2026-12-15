using System;
using System.Threading.Tasks;

namespace MarvelChampions.Web.Client.Services;

public static class ApiRetryExtensions
{
	public static async Task<T?> ExecuteWithRetryAsync<T>(this Func<Task<T>> operation, int maxRetries = 3, int delayMilliseconds = 1000)
	{
		int retryCount = 0;
		int delay = delayMilliseconds;
		while (retryCount < maxRetries)
		{
			try
			{
				return await operation();
			}
			catch (Exception ex) when (retryCount < maxRetries - 1)
			{
				retryCount++;
				Console.WriteLine($"Retry {retryCount}/{maxRetries} after error: {ex.Message}");
				await Task.Delay(delay);
				delay *= 2;
			}
		}
		return await operation();
	}

	public static async Task ExecuteWithRetryAsync(this Func<Task> operation, int maxRetries = 3, int delayMilliseconds = 1000)
	{
		int retryCount = 0;
		int delay = delayMilliseconds;
		while (retryCount < maxRetries)
		{
			try
			{
				await operation();
				return;
			}
			catch (Exception ex) when (retryCount < maxRetries - 1)
			{
				retryCount++;
				Console.WriteLine($"Retry {retryCount}/{maxRetries} after error: {ex.Message}");
				await Task.Delay(delay);
				delay *= 2;
			}
		}
		await operation();
	}
}
