using System;

namespace MarvelChampions.Web.Client.Services;

public class FriendRequest
{
	public string Id { get; set; } = Guid.NewGuid().ToString();

	public string FromUserId { get; set; } = "";

	public string FromUsername { get; set; } = "";

	public string ToUserId { get; set; } = "";

	public string ToUsername { get; set; } = "";

	public DateTime SentAt { get; set; }

	public FriendRequestStatus Status { get; set; }

	public string? Message { get; set; }
}
