using System;

namespace MarvelChampions.Web.Client.Services;

public class ToastService : IToastService
{
	public event Action<ToastMessage>? OnToastAdded;

	public event Action<Guid>? OnToastRemoved;

	public void ShowSuccess(string message, string? title = null)
	{
		Show(ToastType.Success, message, title ?? "Success");
	}

	public void ShowError(string message, string? title = null)
	{
		Show(ToastType.Error, message, title ?? "Error");
	}

	public void ShowWarning(string message, string? title = null)
	{
		Show(ToastType.Warning, message, title ?? "Warning");
	}

	public void ShowInfo(string message, string? title = null)
	{
		Show(ToastType.Info, message, title ?? "Info");
	}

	public void Remove(Guid id)
	{
		OnToastRemoved?.Invoke(id);
	}

	private void Show(ToastType type, string message, string title)
	{
		ToastMessage obj = new ToastMessage
		{
			Id = Guid.NewGuid(),
			Type = type,
			Title = title,
			Message = message,
			CreatedAt = DateTime.UtcNow
		};
		OnToastAdded?.Invoke(obj);
	}
}
