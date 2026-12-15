using System.Collections.Generic;

namespace MarvelChampions.Web.Client.Services;

public class FriendRequestsDto
{
	public List<FriendRequest> Received { get; set; } = new List<FriendRequest>();

	public List<FriendRequest> Sent { get; set; } = new List<FriendRequest>();
}
