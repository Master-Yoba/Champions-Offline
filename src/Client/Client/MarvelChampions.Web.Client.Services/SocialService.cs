using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public class SocialService
{
	private readonly HttpClient _httpClient;

	private readonly IJSRuntime _jsRuntime;

	private readonly IToastService _toastService;

	private readonly GameHubService _gameHubService;

	private List<Friend> _friends = new List<Friend>();

	private List<FriendRequest> _pendingRequests = new List<FriendRequest>();

	private List<FriendRequest> _sentRequests = new List<FriendRequest>();

	private List<PlayerProfile> _recentPlayers = new List<PlayerProfile>();

	private Dictionary<string, PlayerStatus> _onlineStatus = new Dictionary<string, PlayerStatus>();

	private List<ChatMessage> _messages = new List<ChatMessage>();

	private Dictionary<string, List<ChatMessage>> _privateMessages = new Dictionary<string, List<ChatMessage>>();

	public event Action? OnFriendsUpdated;

	public event Action? OnFriendRequestReceived;

	public event Action? OnStatusUpdated;

	public event Action<ChatMessage>? OnMessageReceived;

	public event Action<string>? OnFriendOnline;

	public event Action<string>? OnFriendOffline;

	public SocialService(HttpClient httpClient, IJSRuntime jsRuntime, IToastService toastService, GameHubService gameHubService)
	{
		_httpClient = httpClient;
		_jsRuntime = jsRuntime;
		_toastService = toastService;
		_gameHubService = gameHubService;
		InitializeHubListeners();
	}

	private void InitializeHubListeners()
	{
	}

	private void HandleHubMessage(string message)
	{
		try
		{
			HubMessage hubMessage = JsonSerializer.Deserialize<HubMessage>(message);
			if (hubMessage != null)
			{
				switch (hubMessage.Type)
				{
				case "FriendOnline":
					HandleFriendOnline(hubMessage.Data);
					break;
				case "FriendOffline":
					HandleFriendOffline(hubMessage.Data);
					break;
				case "FriendRequest":
					HandleFriendRequest(hubMessage.Data);
					break;
				case "PrivateMessage":
					HandlePrivateMessage(hubMessage.Data);
					break;
				}
			}
		}
		catch
		{
		}
	}

	public async Task InitializeAsync(string userId)
	{
		await LoadFriends(userId);
		await LoadFriendRequests(userId);
		await LoadRecentPlayers(userId);
		await SubscribeToStatusUpdates();
	}

	public async Task<List<Friend>> GetFriendsAsync()
	{
		return _friends;
	}

	public List<Friend> GetOnlineFriends()
	{
		return _friends.Where((Friend f) => IsOnline(f.Id)).ToList();
	}

	public List<Friend> GetOfflineFriends()
	{
		return _friends.Where((Friend f) => !IsOnline(f.Id)).ToList();
	}

	public bool IsOnline(string userId)
	{
		if (_onlineStatus.ContainsKey(userId))
		{
			return _onlineStatus[userId].IsOnline;
		}
		return false;
	}

	public PlayerStatus GetStatus(string userId)
	{
		if (!_onlineStatus.ContainsKey(userId))
		{
			return new PlayerStatus
			{
				UserId = userId,
				IsOnline = false
			};
		}
		return _onlineStatus[userId];
	}

	public async Task<bool> SendFriendRequestAsync(string targetUserId, string targetUsername)
	{
		try
		{
			FriendRequest request = new FriendRequest
			{
				FromUserId = "current-user",
				FromUsername = "Current User",
				ToUserId = targetUserId,
				ToUsername = targetUsername,
				SentAt = DateTime.UtcNow,
				Status = FriendRequestStatus.Pending
			};
			if ((await _httpClient.PostAsJsonAsync("api/social/friend-request", request)).IsSuccessStatusCode)
			{
				_sentRequests.Add(request);
				_toastService.ShowSuccess("Friend request sent to " + targetUsername, "Request Sent");
				return true;
			}
		}
		catch (Exception ex)
		{
			_toastService.ShowError("Failed to send friend request: " + ex.Message, "Error");
		}
		return false;
	}

	public async Task<bool> AcceptFriendRequestAsync(string requestId)
	{
		try
		{
			if ((await _httpClient.PostAsync("api/social/friend-request/" + requestId + "/accept", null)).IsSuccessStatusCode)
			{
				FriendRequest friendRequest = _pendingRequests.FirstOrDefault((FriendRequest r) => r.Id == requestId);
				if (friendRequest != null)
				{
					_pendingRequests.Remove(friendRequest);
					_friends.Add(new Friend
					{
						Id = friendRequest.FromUserId,
						Username = friendRequest.FromUsername,
						FriendsSince = DateTime.UtcNow
					});
					OnFriendsUpdated?.Invoke();
					_toastService.ShowSuccess("You are now friends with " + friendRequest.FromUsername + "!", "Friend Added");
				}
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	public async Task<bool> DeclineFriendRequestAsync(string requestId)
	{
		try
		{
			if ((await _httpClient.PostAsync("api/social/friend-request/" + requestId + "/decline", null)).IsSuccessStatusCode)
			{
				_pendingRequests.RemoveAll((FriendRequest r) => r.Id == requestId);
				OnFriendsUpdated?.Invoke();
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	public async Task<bool> RemoveFriendAsync(string friendId)
	{
		try
		{
			if ((await _httpClient.DeleteAsync("api/social/friend/" + friendId)).IsSuccessStatusCode)
			{
				Friend friend = _friends.FirstOrDefault((Friend f) => f.Id == friendId);
				if (friend != null)
				{
					_friends.Remove(friend);
					OnFriendsUpdated?.Invoke();
					_toastService.ShowInfo(friend.Username + " removed from friends", "Friend Removed");
				}
				return true;
			}
		}
		catch
		{
		}
		return false;
	}

	public async Task SendPrivateMessageAsync(string toUserId, string message)
	{
		try
		{
			ChatMessage chatMessage = new ChatMessage
			{
				FromUserId = "current-user",
				FromUsername = "Current User",
				ToUserId = toUserId,
				Content = message,
				Timestamp = DateTime.UtcNow,
				IsPrivate = true
			};
			await _httpClient.PostAsJsonAsync("api/social/message", chatMessage);
			if (!_privateMessages.ContainsKey(toUserId))
			{
				_privateMessages[toUserId] = new List<ChatMessage>();
			}
			_privateMessages[toUserId].Add(chatMessage);
			OnMessageReceived?.Invoke(chatMessage);
		}
		catch
		{
		}
	}

	public List<ChatMessage> GetPrivateMessages(string userId)
	{
		if (!_privateMessages.ContainsKey(userId))
		{
			return new List<ChatMessage>();
		}
		return _privateMessages[userId];
	}

	public async Task<PlayerProfile?> GetPlayerProfileAsync(string userId)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/social/profile/" + userId);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return await httpResponseMessage.Content.ReadFromJsonAsync<PlayerProfile>();
			}
		}
		catch
		{
		}
		return null;
	}

	public async Task<List<PlayerProfile>> SearchPlayersAsync(string searchTerm)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/social/search?q=" + Uri.EscapeDataString(searchTerm));
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				return (await httpResponseMessage.Content.ReadFromJsonAsync<List<PlayerProfile>>()) ?? new List<PlayerProfile>();
			}
		}
		catch
		{
		}
		return new List<PlayerProfile>();
	}

	public List<FriendRequest> GetPendingRequests()
	{
		return _pendingRequests;
	}

	public List<FriendRequest> GetSentRequests()
	{
		return _sentRequests;
	}

	public List<PlayerProfile> GetRecentPlayers()
	{
		return _recentPlayers;
	}

	public async Task BlockPlayerAsync(string userId)
	{
		try
		{
			await _httpClient.PostAsync("api/social/block/" + userId, null);
			_toastService.ShowInfo("Player blocked", "Blocked");
		}
		catch
		{
		}
	}

	public async Task UnblockPlayerAsync(string userId)
	{
		try
		{
			await _httpClient.PostAsync("api/social/unblock/" + userId, null);
			_toastService.ShowInfo("Player unblocked", "Unblocked");
		}
		catch
		{
		}
	}

	public async Task InviteToGameAsync(string friendId, string gameId)
	{
		try
		{
			GameInvite value = new GameInvite
			{
				FromUserId = "current-user",
				ToUserId = friendId,
				GameId = gameId,
				SentAt = DateTime.UtcNow
			};
			await _httpClient.PostAsJsonAsync("api/social/game-invite", value);
			_toastService.ShowSuccess("Game invite sent!", "Invited");
		}
		catch
		{
		}
	}

	private async Task LoadFriends(string userId)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/social/friends/" + userId);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				_friends = (await httpResponseMessage.Content.ReadFromJsonAsync<List<Friend>>()) ?? new List<Friend>();
				OnFriendsUpdated?.Invoke();
			}
		}
		catch
		{
		}
	}

	private async Task LoadFriendRequests(string userId)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/social/friend-requests/" + userId);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				FriendRequestsDto friendRequestsDto = await httpResponseMessage.Content.ReadFromJsonAsync<FriendRequestsDto>();
				if (friendRequestsDto != null)
				{
					_pendingRequests = friendRequestsDto.Received;
					_sentRequests = friendRequestsDto.Sent;
				}
			}
		}
		catch
		{
		}
	}

	private async Task LoadRecentPlayers(string userId)
	{
		_ = 1;
		try
		{
			HttpResponseMessage httpResponseMessage = await _httpClient.GetAsync("api/social/recent-players/" + userId);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				_recentPlayers = (await httpResponseMessage.Content.ReadFromJsonAsync<List<PlayerProfile>>()) ?? new List<PlayerProfile>();
			}
		}
		catch
		{
		}
	}

	private async Task SubscribeToStatusUpdates()
	{
		try
		{
			await Task.CompletedTask;
		}
		catch
		{
		}
	}

	private void HandleFriendOnline(string? data)
	{
		if (string.IsNullOrEmpty(data))
		{
			return;
		}
		PlayerStatus status = JsonSerializer.Deserialize<PlayerStatus>(data);
		if (status != null)
		{
			_onlineStatus[status.UserId] = status;
			OnFriendOnline?.Invoke(status.UserId);
			OnStatusUpdated?.Invoke();
			Friend friend = _friends.FirstOrDefault((Friend f) => f.Id == status.UserId);
			if (friend != null)
			{
				_toastService.ShowInfo(friend.Username + " is now online", "Friend Online");
			}
		}
	}

	private void HandleFriendOffline(string? data)
	{
		if (!string.IsNullOrEmpty(data))
		{
			string userId = data;
			if (_onlineStatus.ContainsKey(userId))
			{
				_onlineStatus[userId].IsOnline = false;
				_onlineStatus[userId].LastSeen = DateTime.UtcNow;
			}
			OnFriendOffline?.Invoke(userId);
			OnStatusUpdated?.Invoke();
			Friend friend = _friends.FirstOrDefault((Friend f) => f.Id == userId);
			if (friend != null)
			{
				_toastService.ShowInfo(friend.Username + " went offline", "Friend Offline");
			}
		}
	}

	private void HandleFriendRequest(string? data)
	{
		if (!string.IsNullOrEmpty(data))
		{
			FriendRequest friendRequest = JsonSerializer.Deserialize<FriendRequest>(data);
			if (friendRequest != null)
			{
				_pendingRequests.Add(friendRequest);
				OnFriendRequestReceived?.Invoke();
				_toastService.ShowInfo("Friend request from " + friendRequest.FromUsername, "New Request");
			}
		}
	}

	private void HandlePrivateMessage(string? data)
	{
		if (string.IsNullOrEmpty(data))
		{
			return;
		}
		ChatMessage chatMessage = JsonSerializer.Deserialize<ChatMessage>(data);
		if (chatMessage != null)
		{
			if (!_privateMessages.ContainsKey(chatMessage.FromUserId))
			{
				_privateMessages[chatMessage.FromUserId] = new List<ChatMessage>();
			}
			_privateMessages[chatMessage.FromUserId].Add(chatMessage);
			OnMessageReceived?.Invoke(chatMessage);
			_toastService.ShowInfo("Message from " + chatMessage.FromUsername, "New Message");
		}
	}
}
