using System;

namespace MarvelChampions.Web.Client.Services;

public interface IToastService
{
	event Action<ToastMessage>? OnToastAdded;

	event Action<Guid>? OnToastRemoved;

	void ShowSuccess(string message, string? title = null);

	void ShowError(string message, string? title = null);

	void ShowWarning(string message, string? title = null);

	void ShowInfo(string message, string? title = null);

	void Remove(Guid id);
}
