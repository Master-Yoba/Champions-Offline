using System;

namespace MarvelChampions.Web.Client.Services;

public class ToastMessage
{
	public Guid Id { get; set; }

	public ToastType Type { get; set; }

	public string Title { get; set; } = string.Empty;

	public string Message { get; set; } = string.Empty;

	public DateTime CreatedAt { get; set; }
}
