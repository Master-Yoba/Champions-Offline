using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components;

public class FriendsList : ComponentBase, IDisposable
{
	private bool IsExpanded;

	private string activeTab = "friends";

	private List<Friend> friends = new List<Friend>();

	private List<Friend> onlineFriends = new List<Friend>();

	private List<Friend> offlineFriends = new List<Friend>();

	private List<FriendRequest> pendingRequests = new List<FriendRequest>();

	private List<FriendRequest> sentRequests = new List<FriendRequest>();

	private List<PlayerProfile> recentPlayers = new List<PlayerProfile>();

	private List<PlayerProfile> searchResults = new List<PlayerProfile>();

	private string searchQuery = "";

	private Friend? selectedFriend;

	private bool ShowChatWindow;

	private string currentMessage = "";

	private ElementReference chatContainer;

	[Parameter]
	public EventCallback<Friend> OnFriendSelected { get; set; }

	[Parameter]
	public string? CurrentGameId { get; set; }

	private int OnlineFriendsCount => onlineFriends.Count;

	private int PendingRequestsCount => pendingRequests.Count;

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private SocialService SocialService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "friends-panel " + (IsExpanded ? "expanded" : "collapsed"));
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "friends-header");
		__builder.AddAttribute(4, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleExpanded));
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "header-content");
		__builder.AddMarkupContent(7, "<i class=\"fas fa-users\"></i>\n            ");
		__builder.AddMarkupContent(8, "<span>Friends</span>");
		if (OnlineFriendsCount > 0)
		{
			__builder.OpenElement(9, "span");
			__builder.AddAttribute(10, "class", "online-count");
			__builder.AddContent(11, OnlineFriendsCount);
			__builder.CloseElement();
		}
		if (PendingRequestsCount > 0)
		{
			__builder.OpenElement(12, "span");
			__builder.AddAttribute(13, "class", "request-badge");
			__builder.AddContent(14, PendingRequestsCount);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(15, "\n        ");
		__builder.OpenElement(16, "i");
		__builder.AddAttribute(17, "class", "fas fa-chevron-" + (IsExpanded ? "down" : "up"));
		__builder.CloseElement();
		__builder.CloseElement();
		if (IsExpanded)
		{
			__builder.OpenElement(18, "div");
			__builder.AddAttribute(19, "class", "friends-tabs");
			__builder.OpenElement(20, "button");
			__builder.AddAttribute(21, "class", "tab " + ((activeTab == "friends") ? "active" : ""));
			__builder.AddAttribute(22, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab("friends");
			}));
			__builder.AddMarkupContent(23, "\n                Friends (");
			__builder.AddContent(24, friends.Count);
			__builder.AddMarkupContent(25, ")\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(26, "\n            ");
			__builder.OpenElement(27, "button");
			__builder.AddAttribute(28, "class", "tab " + ((activeTab == "requests") ? "active" : ""));
			__builder.AddAttribute(29, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab("requests");
			}));
			__builder.AddMarkupContent(30, "\n                Requests \n");
			if (PendingRequestsCount > 0)
			{
				__builder.OpenElement(31, "span");
				__builder.AddAttribute(32, "class", "badge");
				__builder.AddContent(33, PendingRequestsCount);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(34, "\n            ");
			__builder.OpenElement(35, "button");
			__builder.AddAttribute(36, "class", "tab " + ((activeTab == "recent") ? "active" : ""));
			__builder.AddAttribute(37, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab("recent");
			}));
			__builder.AddMarkupContent(38, "\n                Recent\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(39, "\n            ");
			__builder.OpenElement(40, "button");
			__builder.AddAttribute(41, "class", "tab " + ((activeTab == "search") ? "active" : ""));
			__builder.AddAttribute(42, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab("search");
			}));
			__builder.AddMarkupContent(43, "<i class=\"fas fa-search\"></i>");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(44, "div");
			__builder.AddAttribute(45, "class", "friends-content");
			if (activeTab == "friends")
			{
				__builder.OpenElement(46, "div");
				__builder.AddAttribute(47, "class", "friends-list");
				if (onlineFriends.Any())
				{
					__builder.OpenElement(48, "div");
					__builder.AddAttribute(49, "class", "friend-section");
					__builder.OpenElement(50, "h4");
					__builder.AddContent(51, "Online (");
					__builder.AddContent(52, onlineFriends.Count);
					__builder.AddContent(53, ")");
					__builder.CloseElement();
					foreach (Friend friend in onlineFriends)
					{
						__builder.OpenElement(54, "div");
						__builder.AddAttribute(55, "class", "friend-item online");
						__builder.AddAttribute(56, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SelectFriend(friend);
						}));
						__builder.OpenElement(57, "div");
						__builder.AddAttribute(58, "class", "friend-avatar");
						if (!string.IsNullOrEmpty(friend.AvatarUrl))
						{
							__builder.OpenElement(59, "img");
							__builder.AddAttribute(60, "src", friend.AvatarUrl);
							__builder.AddAttribute(61, "alt", friend.Username);
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(62, "div");
							__builder.AddAttribute(63, "class", "avatar-placeholder");
							__builder.AddContent(64, friend.Username[0]);
							__builder.CloseElement();
						}
						__builder.AddMarkupContent(65, "<span class=\"status-indicator online\"></span>");
						__builder.CloseElement();
						__builder.AddMarkupContent(66, "\n                                    ");
						__builder.OpenElement(67, "div");
						__builder.AddAttribute(68, "class", "friend-info");
						__builder.OpenElement(69, "div");
						__builder.AddAttribute(70, "class", "friend-name");
						__builder.AddContent(71, friend.Username);
						__builder.CloseElement();
						__builder.AddMarkupContent(72, "\n                                        ");
						__builder.OpenElement(73, "div");
						__builder.AddAttribute(74, "class", "friend-status");
						__builder.AddContent(75, GetPlayerActivity(friend.Id));
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(76, "\n                                    ");
						__builder.OpenElement(77, "div");
						__builder.AddAttribute(78, "class", "friend-actions");
						if (!string.IsNullOrEmpty(friend.CurrentGameId))
						{
							__builder.OpenElement(79, "button");
							__builder.AddAttribute(80, "class", "action-btn");
							__builder.AddAttribute(81, "title", "Spectate Game");
							__builder.AddEventStopPropagationAttribute(82, "onclick", value: true);
							__builder.AddAttribute(83, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								SpectateGame(friend.CurrentGameId);
							}));
							__builder.AddMarkupContent(84, "<i class=\"fas fa-eye\"></i>");
							__builder.CloseElement();
						}
						__builder.OpenElement(85, "button");
						__builder.AddAttribute(86, "class", "action-btn");
						__builder.AddAttribute(87, "title", "Send Message");
						__builder.AddEventStopPropagationAttribute(88, "onclick", value: true);
						__builder.AddAttribute(89, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							OpenChat(friend);
						}));
						__builder.AddMarkupContent(90, "<i class=\"fas fa-comment\"></i>");
						__builder.CloseElement();
						__builder.AddMarkupContent(91, "\n                                        ");
						__builder.OpenElement(92, "button");
						__builder.AddAttribute(93, "class", "action-btn");
						__builder.AddAttribute(94, "title", "Invite to Game");
						__builder.AddEventStopPropagationAttribute(95, "onclick", value: true);
						__builder.AddAttribute(96, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => InviteToGame(friend)));
						__builder.AddMarkupContent(97, "<i class=\"fas fa-gamepad\"></i>");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (offlineFriends.Any())
				{
					__builder.OpenElement(98, "div");
					__builder.AddAttribute(99, "class", "friend-section");
					__builder.OpenElement(100, "h4");
					__builder.AddContent(101, "Offline (");
					__builder.AddContent(102, offlineFriends.Count);
					__builder.AddContent(103, ")");
					__builder.CloseElement();
					foreach (Friend friend2 in offlineFriends)
					{
						__builder.OpenElement(104, "div");
						__builder.AddAttribute(105, "class", "friend-item offline");
						__builder.AddAttribute(106, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SelectFriend(friend2);
						}));
						__builder.OpenElement(107, "div");
						__builder.AddAttribute(108, "class", "friend-avatar");
						if (!string.IsNullOrEmpty(friend2.AvatarUrl))
						{
							__builder.OpenElement(109, "img");
							__builder.AddAttribute(110, "src", friend2.AvatarUrl);
							__builder.AddAttribute(111, "alt", friend2.Username);
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(112, "div");
							__builder.AddAttribute(113, "class", "avatar-placeholder");
							__builder.AddContent(114, friend2.Username[0]);
							__builder.CloseElement();
						}
						__builder.AddMarkupContent(115, "<span class=\"status-indicator offline\"></span>");
						__builder.CloseElement();
						__builder.AddMarkupContent(116, "\n                                    ");
						__builder.OpenElement(117, "div");
						__builder.AddAttribute(118, "class", "friend-info");
						__builder.OpenElement(119, "div");
						__builder.AddAttribute(120, "class", "friend-name");
						__builder.AddContent(121, friend2.Username);
						__builder.CloseElement();
						__builder.AddMarkupContent(122, "\n                                        ");
						__builder.OpenElement(123, "div");
						__builder.AddAttribute(124, "class", "friend-status");
						__builder.AddContent(125, "Last seen ");
						__builder.AddContent(126, GetLastSeenText(friend2.Id));
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(127, "\n                                    ");
						__builder.OpenElement(128, "div");
						__builder.AddAttribute(129, "class", "friend-actions");
						__builder.OpenElement(130, "button");
						__builder.AddAttribute(131, "class", "action-btn");
						__builder.AddAttribute(132, "title", "View Profile");
						__builder.AddEventStopPropagationAttribute(133, "onclick", value: true);
						__builder.AddAttribute(134, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							ViewProfile(friend2);
						}));
						__builder.AddMarkupContent(135, "<i class=\"fas fa-user\"></i>");
						__builder.CloseElement();
						__builder.AddMarkupContent(136, "\n                                        ");
						__builder.OpenElement(137, "button");
						__builder.AddAttribute(138, "class", "action-btn");
						__builder.AddAttribute(139, "title", "Remove Friend");
						__builder.AddEventStopPropagationAttribute(140, "onclick", value: true);
						__builder.AddAttribute(141, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => RemoveFriend(friend2)));
						__builder.AddMarkupContent(142, "<i class=\"fas fa-user-times\"></i>");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (!friends.Any())
				{
					__builder.AddMarkupContent(143, "<div class=\"empty-state\"><i class=\"fas fa-user-friends fa-2x\"></i>\n                            <p>No friends yet</p>\n                            <p class=\"hint\">Search for players to add as friends!</p></div>");
				}
				__builder.CloseElement();
			}
			else if (activeTab == "requests")
			{
				__builder.OpenElement(144, "div");
				__builder.AddAttribute(145, "class", "requests-list");
				if (pendingRequests.Any())
				{
					__builder.OpenElement(146, "div");
					__builder.AddAttribute(147, "class", "request-section");
					__builder.AddMarkupContent(148, "<h4>Pending Requests</h4>");
					foreach (FriendRequest request in pendingRequests)
					{
						__builder.OpenElement(149, "div");
						__builder.AddAttribute(150, "class", "request-item");
						__builder.OpenElement(151, "div");
						__builder.AddAttribute(152, "class", "request-info");
						__builder.OpenElement(153, "div");
						__builder.AddAttribute(154, "class", "request-from");
						__builder.AddContent(155, request.FromUsername);
						__builder.CloseElement();
						__builder.AddMarkupContent(156, "\n                                        ");
						__builder.OpenElement(157, "div");
						__builder.AddAttribute(158, "class", "request-time");
						__builder.AddContent(159, GetTimeAgo(request.SentAt));
						__builder.CloseElement();
						if (!string.IsNullOrEmpty(request.Message))
						{
							__builder.OpenElement(160, "div");
							__builder.AddAttribute(161, "class", "request-message");
							__builder.AddContent(162, request.Message);
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.AddMarkupContent(163, "\n                                    ");
						__builder.OpenElement(164, "div");
						__builder.AddAttribute(165, "class", "request-actions");
						__builder.OpenElement(166, "button");
						__builder.AddAttribute(167, "class", "btn btn-accept");
						__builder.AddAttribute(168, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => AcceptRequest(request)));
						__builder.AddMarkupContent(169, "<i class=\"fas fa-check\"></i>");
						__builder.CloseElement();
						__builder.AddMarkupContent(170, "\n                                        ");
						__builder.OpenElement(171, "button");
						__builder.AddAttribute(172, "class", "btn btn-decline");
						__builder.AddAttribute(173, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DeclineRequest(request)));
						__builder.AddMarkupContent(174, "<i class=\"fas fa-times\"></i>");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (sentRequests.Any())
				{
					__builder.OpenElement(175, "div");
					__builder.AddAttribute(176, "class", "request-section");
					__builder.AddMarkupContent(177, "<h4>Sent Requests</h4>");
					foreach (FriendRequest sentRequest in sentRequests)
					{
						__builder.OpenElement(178, "div");
						__builder.AddAttribute(179, "class", "request-item sent");
						__builder.OpenElement(180, "div");
						__builder.AddAttribute(181, "class", "request-info");
						__builder.OpenElement(182, "div");
						__builder.AddAttribute(183, "class", "request-to");
						__builder.AddContent(184, "To: ");
						__builder.AddContent(185, sentRequest.ToUsername);
						__builder.CloseElement();
						__builder.AddMarkupContent(186, "\n                                        ");
						__builder.OpenElement(187, "div");
						__builder.AddAttribute(188, "class", "request-time");
						__builder.AddContent(189, GetTimeAgo(sentRequest.SentAt));
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(190, "\n                                    ");
						__builder.AddMarkupContent(191, "<div class=\"request-status\"><span class=\"badge pending\">Pending</span></div>");
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (!pendingRequests.Any() && !sentRequests.Any())
				{
					__builder.AddMarkupContent(192, "<div class=\"empty-state\"><i class=\"fas fa-inbox fa-2x\"></i>\n                            <p>No friend requests</p></div>");
				}
				__builder.CloseElement();
			}
			else if (activeTab == "recent")
			{
				__builder.OpenElement(193, "div");
				__builder.AddAttribute(194, "class", "recent-players-list");
				__builder.AddMarkupContent(195, "<h4>Recently Played With</h4>");
				foreach (PlayerProfile player in recentPlayers)
				{
					__builder.OpenElement(196, "div");
					__builder.AddAttribute(197, "class", "player-item");
					__builder.OpenElement(198, "div");
					__builder.AddAttribute(199, "class", "player-info");
					__builder.OpenElement(200, "div");
					__builder.AddAttribute(201, "class", "player-name");
					__builder.AddContent(202, player.Username);
					__builder.CloseElement();
					__builder.AddMarkupContent(203, "\n                                ");
					__builder.OpenElement(204, "div");
					__builder.AddAttribute(205, "class", "player-stats");
					__builder.OpenElement(206, "span");
					__builder.AddContent(207, "Rating: ");
					__builder.AddContent(208, player.Rating);
					__builder.CloseElement();
					__builder.AddMarkupContent(209, "\n                                    ");
					__builder.OpenElement(210, "span");
					__builder.AddContent(211, "Win Rate: ");
					__builder.AddContent(212, player.WinRate.ToString("P0"));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(213, "\n                            ");
					__builder.OpenElement(214, "div");
					__builder.AddAttribute(215, "class", "player-actions");
					if (!IsFriend(player.Id))
					{
						__builder.OpenElement(216, "button");
						__builder.AddAttribute(217, "class", "btn btn-add");
						__builder.AddAttribute(218, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => AddFriend(player)));
						__builder.AddMarkupContent(219, "<i class=\"fas fa-user-plus\"></i>");
						__builder.CloseElement();
					}
					__builder.OpenElement(220, "button");
					__builder.AddAttribute(221, "class", "btn btn-view");
					__builder.AddAttribute(222, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						ViewPlayerProfile(player);
					}));
					__builder.AddMarkupContent(223, "<i class=\"fas fa-user\"></i>");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (!recentPlayers.Any())
				{
					__builder.AddMarkupContent(224, "<div class=\"empty-state\"><i class=\"fas fa-history fa-2x\"></i>\n                            <p>No recent players</p>\n                            <p class=\"hint\">Play some games to see players here!</p></div>");
				}
				__builder.CloseElement();
			}
			else if (activeTab == "search")
			{
				__builder.OpenElement(225, "div");
				__builder.AddAttribute(226, "class", "search-section");
				__builder.OpenElement(227, "div");
				__builder.AddAttribute(228, "class", "search-box");
				__builder.OpenElement(229, "input");
				__builder.AddAttribute(230, "type", "text");
				__builder.AddAttribute(231, "placeholder", "Search players...");
				__builder.AddAttribute(232, "onkeyup", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)OnSearchKeyUp));
				__builder.AddAttribute(233, "value", BindConverter.FormatValue(searchQuery));
				__builder.AddAttribute(234, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					searchQuery = __value;
				}, searchQuery));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.AddMarkupContent(235, "\n                        ");
				__builder.OpenElement(236, "button");
				__builder.AddAttribute(237, "class", "search-btn");
				__builder.AddAttribute(238, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SearchPlayers));
				__builder.AddMarkupContent(239, "<i class=\"fas fa-search\"></i>");
				__builder.CloseElement();
				__builder.CloseElement();
				if (searchResults.Any())
				{
					__builder.OpenElement(240, "div");
					__builder.AddAttribute(241, "class", "search-results");
					foreach (PlayerProfile player2 in searchResults)
					{
						__builder.OpenElement(242, "div");
						__builder.AddAttribute(243, "class", "search-result-item");
						__builder.OpenElement(244, "div");
						__builder.AddAttribute(245, "class", "player-avatar");
						if (!string.IsNullOrEmpty(player2.AvatarUrl))
						{
							__builder.OpenElement(246, "img");
							__builder.AddAttribute(247, "src", player2.AvatarUrl);
							__builder.AddAttribute(248, "alt", player2.Username);
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(249, "div");
							__builder.AddAttribute(250, "class", "avatar-placeholder");
							__builder.AddContent(251, player2.Username[0]);
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.AddMarkupContent(252, "\n                                    ");
						__builder.OpenElement(253, "div");
						__builder.AddAttribute(254, "class", "player-info");
						__builder.OpenElement(255, "div");
						__builder.AddAttribute(256, "class", "player-name");
						__builder.AddContent(257, player2.Username);
						__builder.CloseElement();
						__builder.AddMarkupContent(258, "\n                                        ");
						__builder.OpenElement(259, "div");
						__builder.AddAttribute(260, "class", "player-details");
						__builder.OpenElement(261, "span");
						__builder.AddContent(262, "Rating: ");
						__builder.AddContent(263, player2.Rating);
						__builder.CloseElement();
						__builder.AddMarkupContent(264, "\n                                            ");
						__builder.OpenElement(265, "span");
						__builder.AddContent(266, player2.TotalGames);
						__builder.AddContent(267, " games");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(268, "\n                                    ");
						__builder.OpenElement(269, "div");
						__builder.AddAttribute(270, "class", "player-actions");
						if (!IsFriend(player2.Id))
						{
							__builder.OpenElement(271, "button");
							__builder.AddAttribute(272, "class", "btn btn-add");
							__builder.AddAttribute(273, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => AddFriend(player2)));
							__builder.AddMarkupContent(274, "<i class=\"fas fa-user-plus\"></i> Add\n                                            ");
							__builder.CloseElement();
						}
						else
						{
							__builder.AddMarkupContent(275, "<span class=\"already-friends\"><i class=\"fas fa-check\"></i> Friends\n                                            </span>");
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				else if (!string.IsNullOrWhiteSpace(searchQuery))
				{
					__builder.AddMarkupContent(276, "<div class=\"empty-state\"><i class=\"fas fa-search fa-2x\"></i>\n                            <p>No players found</p>\n                            <p class=\"hint\">Try a different search term</p></div>");
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (ShowChatWindow && selectedFriend != null)
		{
			__builder.OpenElement(277, "div");
			__builder.AddAttribute(278, "class", "chat-window");
			__builder.OpenElement(279, "div");
			__builder.AddAttribute(280, "class", "chat-header");
			__builder.OpenElement(281, "span");
			__builder.AddContent(282, selectedFriend.Username);
			__builder.CloseElement();
			__builder.AddMarkupContent(283, "\n                ");
			__builder.OpenElement(284, "button");
			__builder.AddAttribute(285, "class", "close-btn");
			__builder.AddAttribute(286, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseChat));
			__builder.AddMarkupContent(287, "<i class=\"fas fa-times\"></i>");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(288, "\n            ");
			__builder.OpenElement(289, "div");
			__builder.AddAttribute(290, "class", "chat-messages");
			__builder.AddElementReferenceCapture(291, (ElementReference __value) =>
			{
				chatContainer = __value;
			});
			foreach (ChatMessage chatMessage in GetChatMessages(selectedFriend.Id))
			{
				__builder.OpenElement(292, "div");
				__builder.AddAttribute(293, "class", "chat-message " + ((chatMessage.FromUserId == "current-user") ? "sent" : "received"));
				__builder.OpenElement(294, "span");
				__builder.AddAttribute(295, "class", "message-content");
				__builder.AddContent(296, chatMessage.Content);
				__builder.CloseElement();
				__builder.AddMarkupContent(297, "\n                        ");
				__builder.OpenElement(298, "span");
				__builder.AddAttribute(299, "class", "message-time");
				__builder.AddContent(300, chatMessage.Timestamp.ToString("HH:mm"));
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(301, "\n            ");
			__builder.OpenElement(302, "div");
			__builder.AddAttribute(303, "class", "chat-input");
			__builder.OpenElement(304, "input");
			__builder.AddAttribute(305, "type", "text");
			__builder.AddAttribute(306, "placeholder", "Type a message...");
			__builder.AddAttribute(307, "onkeyup", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)OnChatKeyUp));
			__builder.AddAttribute(308, "value", BindConverter.FormatValue(currentMessage));
			__builder.AddAttribute(309, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				currentMessage = __value;
			}, currentMessage));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(310, "\n                ");
			__builder.OpenElement(311, "button");
			__builder.AddAttribute(312, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SendMessage));
			__builder.AddMarkupContent(313, "<i class=\"fas fa-paper-plane\"></i>");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(314, "\n\n");
		__builder.AddMarkupContent(315, "<style>\n    .friends-panel {\n        position: fixed;\n        right: 0;\n        bottom: 0;\n        width: 320px;\n        background: linear-gradient(135deg, #1a1a2e 0%, #16213e 100%);\n        border: 2px solid rgba(255, 215, 0, 0.3);\n        border-bottom: none;\n        border-right: none;\n        border-top-left-radius: 10px;\n        color: white;\n        z-index: 999;\n        transition: all 0.3s;\n    }\n\n    .friends-panel.collapsed {\n        height: 50px;\n    }\n\n    .friends-panel.expanded {\n        height: 500px;\n    }\n\n    .friends-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 12px 15px;\n        background: rgba(255, 215, 0, 0.1);\n        cursor: pointer;\n        border-top-left-radius: 10px;\n    }\n\n    .header-content {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n    }\n\n    .online-count {\n        background: #28a745;\n        padding: 2px 8px;\n        border-radius: 10px;\n        font-size: 0.8rem;\n    }\n\n    .request-badge {\n        background: #ED1D24;\n        padding: 2px 8px;\n        border-radius: 10px;\n        font-size: 0.8rem;\n    }\n\n    .friends-tabs {\n        display: flex;\n        border-bottom: 1px solid rgba(255, 255, 255, 0.1);\n    }\n\n    .tab {\n        flex: 1;\n        padding: 8px;\n        background: transparent;\n        border: none;\n        color: #aaa;\n        cursor: pointer;\n        transition: all 0.3s;\n    }\n\n    .tab.active {\n        color: #FFD700;\n        background: rgba(255, 215, 0, 0.1);\n    }\n\n    .tab .badge {\n        background: #ED1D24;\n        padding: 1px 5px;\n        border-radius: 10px;\n        font-size: 0.7rem;\n        margin-left: 5px;\n    }\n\n    .friends-content {\n        height: calc(100% - 95px);\n        overflow-y: auto;\n        padding: 10px;\n    }\n\n    .friend-section h4 {\n        color: #FFD700;\n        font-size: 0.9rem;\n        margin: 10px 0;\n    }\n\n    .friend-item {\n        display: flex;\n        align-items: center;\n        padding: 10px;\n        background: rgba(255, 255, 255, 0.05);\n        border-radius: 8px;\n        margin-bottom: 5px;\n        cursor: pointer;\n        transition: all 0.3s;\n    }\n\n    .friend-item:hover {\n        background: rgba(255, 255, 255, 0.1);\n    }\n\n    .friend-avatar {\n        position: relative;\n        margin-right: 10px;\n    }\n\n    .friend-avatar img,\n    .avatar-placeholder {\n        width: 40px;\n        height: 40px;\n        border-radius: 50%;\n    }\n\n    .avatar-placeholder {\n        background: linear-gradient(135deg, #ED1D24, #FFD700);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-weight: bold;\n    }\n\n    .status-indicator {\n        position: absolute;\n        bottom: 0;\n        right: 0;\n        width: 12px;\n        height: 12px;\n        border-radius: 50%;\n        border: 2px solid #1a1a2e;\n    }\n\n    .status-indicator.online {\n        background: #28a745;\n    }\n\n    .status-indicator.offline {\n        background: #6c757d;\n    }\n\n    .friend-info {\n        flex: 1;\n    }\n\n    .friend-name {\n        font-weight: bold;\n        margin-bottom: 2px;\n    }\n\n    .friend-status {\n        font-size: 0.8rem;\n        color: #aaa;\n    }\n\n    .friend-actions {\n        display: flex;\n        gap: 5px;\n    }\n\n    .action-btn {\n        width: 30px;\n        height: 30px;\n        border: none;\n        background: rgba(255, 255, 255, 0.1);\n        color: white;\n        border-radius: 50%;\n        cursor: pointer;\n        transition: all 0.3s;\n    }\n\n    .action-btn:hover {\n        background: rgba(255, 215, 0, 0.3);\n    }\n\n    /* Request Styles */\n    .request-item {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 10px;\n        background: rgba(255, 255, 255, 0.05);\n        border-radius: 8px;\n        margin-bottom: 8px;\n    }\n\n    .request-actions {\n        display: flex;\n        gap: 5px;\n    }\n\n    .btn {\n        padding: 5px 10px;\n        border: none;\n        border-radius: 5px;\n        cursor: pointer;\n        transition: all 0.3s;\n    }\n\n    .btn-accept {\n        background: #28a745;\n        color: white;\n    }\n\n    .btn-decline {\n        background: #dc3545;\n        color: white;\n    }\n\n    .btn-add {\n        background: #007bff;\n        color: white;\n    }\n\n    /* Search Styles */\n    .search-box {\n        display: flex;\n        margin-bottom: 15px;\n    }\n\n    .search-box input {\n        flex: 1;\n        padding: 8px;\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 215, 0, 0.3);\n        color: white;\n        border-radius: 5px 0 0 5px;\n    }\n\n    .search-btn {\n        padding: 8px 15px;\n        background: #FFD700;\n        color: #1a1a2e;\n        border: none;\n        border-radius: 0 5px 5px 0;\n        cursor: pointer;\n    }\n\n    .search-result-item {\n        display: flex;\n        align-items: center;\n        padding: 10px;\n        background: rgba(255, 255, 255, 0.05);\n        border-radius: 8px;\n        margin-bottom: 8px;\n    }\n\n    .player-avatar {\n        margin-right: 10px;\n    }\n\n    .player-info {\n        flex: 1;\n    }\n\n    .player-details {\n        font-size: 0.8rem;\n        color: #aaa;\n    }\n\n    .already-friends {\n        color: #28a745;\n        padding: 5px 10px;\n    }\n\n    /* Chat Window */\n    .chat-window {\n        position: absolute;\n        bottom: 50px;\n        right: 330px;\n        width: 300px;\n        height: 400px;\n        background: linear-gradient(135deg, #1a1a2e 0%, #16213e 100%);\n        border: 2px solid #FFD700;\n        border-radius: 10px;\n        display: flex;\n        flex-direction: column;\n    }\n\n    .chat-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 10px;\n        background: rgba(255, 215, 0, 0.1);\n        border-top-left-radius: 10px;\n        border-top-right-radius: 10px;\n    }\n\n    .chat-messages {\n        flex: 1;\n        overflow-y: auto;\n        padding: 10px;\n    }\n\n    .chat-message {\n        margin-bottom: 10px;\n        padding: 8px;\n        border-radius: 8px;\n        max-width: 80%;\n    }\n\n    .chat-message.sent {\n        background: #007bff;\n        margin-left: auto;\n        text-align: right;\n    }\n\n    .chat-message.received {\n        background: rgba(255, 255, 255, 0.1);\n    }\n\n    .message-time {\n        font-size: 0.7rem;\n        opacity: 0.7;\n        display: block;\n        margin-top: 2px;\n    }\n\n    .chat-input {\n        display: flex;\n        padding: 10px;\n        border-top: 1px solid rgba(255, 255, 255, 0.1);\n    }\n\n    .chat-input input {\n        flex: 1;\n        padding: 8px;\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 215, 0, 0.3);\n        color: white;\n        border-radius: 5px 0 0 5px;\n    }\n\n    .chat-input button {\n        padding: 8px 15px;\n        background: #FFD700;\n        color: #1a1a2e;\n        border: none;\n        border-radius: 0 5px 5px 0;\n        cursor: pointer;\n    }\n\n    .empty-state {\n        text-align: center;\n        padding: 30px;\n        color: #666;\n    }\n\n    .empty-state i {\n        color: #FFD700;\n        margin-bottom: 10px;\n    }\n\n    .hint {\n        font-size: 0.8rem;\n        margin-top: 5px;\n    }\n\n    /* Scrollbar */\n    .friends-content::-webkit-scrollbar,\n    .chat-messages::-webkit-scrollbar {\n        width: 6px;\n    }\n\n    .friends-content::-webkit-scrollbar-track,\n    .chat-messages::-webkit-scrollbar-track {\n        background: rgba(255, 255, 255, 0.05);\n    }\n\n    .friends-content::-webkit-scrollbar-thumb,\n    .chat-messages::-webkit-scrollbar-thumb {\n        background: rgba(255, 215, 0, 0.3);\n        border-radius: 3px;\n    }\n\n    @media (max-width: 768px) {\n        .friends-panel {\n            width: 100%;\n            left: 0;\n            right: 0;\n        }\n\n        .chat-window {\n            right: 0;\n            left: 0;\n            width: calc(100% - 20px);\n            margin: 0 10px;\n        }\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		await LoadFriends();
		SocialService.OnFriendsUpdated += OnFriendsUpdated;
		SocialService.OnFriendRequestReceived += OnFriendRequestReceived;
		SocialService.OnStatusUpdated += OnStatusUpdated;
		SocialService.OnMessageReceived += OnMessageReceived;
		SocialService.OnFriendOnline += OnFriendOnline;
		SocialService.OnFriendOffline += OnFriendOffline;
		await SocialService.InitializeAsync("current-user");
	}

	private async Task LoadFriends()
	{
		friends = await SocialService.GetFriendsAsync();
		onlineFriends = SocialService.GetOnlineFriends();
		offlineFriends = SocialService.GetOfflineFriends();
		pendingRequests = SocialService.GetPendingRequests();
		sentRequests = SocialService.GetSentRequests();
		recentPlayers = SocialService.GetRecentPlayers();
		StateHasChanged();
	}

	private void ToggleExpanded()
	{
		IsExpanded = !IsExpanded;
	}

	private void SetTab(string tab)
	{
		activeTab = tab;
	}

	private bool IsFriend(string userId)
	{
		return friends.Any((Friend f) => f.Id == userId);
	}

	private void SelectFriend(Friend friend)
	{
		selectedFriend = friend;
		OnFriendSelected.InvokeAsync(friend);
	}

	private void OpenChat(Friend friend)
	{
		selectedFriend = friend;
		ShowChatWindow = true;
	}

	private void CloseChat()
	{
		ShowChatWindow = false;
		selectedFriend = null;
	}

	private async Task SendMessage()
	{
		if (!string.IsNullOrWhiteSpace(currentMessage) && selectedFriend != null)
		{
			await SocialService.SendPrivateMessageAsync(selectedFriend.Id, currentMessage);
			currentMessage = "";
			await JSRuntime.InvokeVoidAsync("eval", "document.querySelector('.chat-messages').scrollTop = document.querySelector('.chat-messages').scrollHeight");
		}
	}

	private async Task OnChatKeyUp(KeyboardEventArgs e)
	{
		if (e.Key == "Enter")
		{
			await SendMessage();
		}
	}

	private async Task OnSearchKeyUp(KeyboardEventArgs e)
	{
		if (e.Key == "Enter")
		{
			await SearchPlayers();
		}
	}

	private async Task SearchPlayers()
	{
		if (!string.IsNullOrWhiteSpace(searchQuery))
		{
			searchResults = await SocialService.SearchPlayersAsync(searchQuery);
		}
	}

	private async Task AddFriend(PlayerProfile player)
	{
		await SocialService.SendFriendRequestAsync(player.Id, player.Username);
		await LoadFriends();
	}

	private async Task AcceptRequest(FriendRequest request)
	{
		await SocialService.AcceptFriendRequestAsync(request.Id);
		await LoadFriends();
	}

	private async Task DeclineRequest(FriendRequest request)
	{
		await SocialService.DeclineFriendRequestAsync(request.Id);
		await LoadFriends();
	}

	private async Task RemoveFriend(Friend friend)
	{
		await SocialService.RemoveFriendAsync(friend.Id);
		await LoadFriends();
	}

	private async Task InviteToGame(Friend friend)
	{
		if (!string.IsNullOrEmpty(CurrentGameId))
		{
			await SocialService.InviteToGameAsync(friend.Id, CurrentGameId);
		}
	}

	private void SpectateGame(string gameId)
	{
		Navigation.NavigateTo("/game/" + gameId + "?spectate=true");
	}

	private void ViewProfile(Friend friend)
	{
		Navigation.NavigateTo("/profile/" + friend.Id);
	}

	private void ViewPlayerProfile(PlayerProfile player)
	{
		Navigation.NavigateTo("/profile/" + player.Id);
	}

	private List<ChatMessage> GetChatMessages(string userId)
	{
		return SocialService.GetPrivateMessages(userId);
	}

	private string GetPlayerActivity(string userId)
	{
		return SocialService.GetStatus(userId).CurrentActivity ?? "Online";
	}

	private string GetLastSeenText(string userId)
	{
		PlayerStatus status = SocialService.GetStatus(userId);
		return GetTimeAgo(status.LastSeen);
	}

	private string GetTimeAgo(DateTime dateTime)
	{
		TimeSpan timeSpan = DateTime.UtcNow - dateTime;
		if (timeSpan.TotalMinutes < 1.0)
		{
			return "just now";
		}
		if (timeSpan.TotalMinutes < 60.0)
		{
			return $"{(int)timeSpan.TotalMinutes}m ago";
		}
		if (timeSpan.TotalHours < 24.0)
		{
			return $"{(int)timeSpan.TotalHours}h ago";
		}
		if (timeSpan.TotalDays < 7.0)
		{
			return $"{(int)timeSpan.TotalDays}d ago";
		}
		return dateTime.ToString("MMM dd");
	}

	private void OnFriendsUpdated()
	{
		InvokeAsync((Func<Task>)LoadFriends);
	}

	private void OnFriendRequestReceived()
	{
		InvokeAsync((Func<Task>)LoadFriends);
	}

	private void OnStatusUpdated()
	{
		InvokeAsync(() =>
		{
			onlineFriends = SocialService.GetOnlineFriends();
			offlineFriends = SocialService.GetOfflineFriends();
			StateHasChanged();
		});
	}

	private void OnMessageReceived(ChatMessage message)
	{
		InvokeAsync((Action)StateHasChanged);
	}

	private void OnFriendOnline(string userId)
	{
		InvokeAsync((Func<Task>)LoadFriends);
	}

	private void OnFriendOffline(string userId)
	{
		InvokeAsync((Func<Task>)LoadFriends);
	}

	public void Dispose()
	{
		SocialService.OnFriendsUpdated -= OnFriendsUpdated;
		SocialService.OnFriendRequestReceived -= OnFriendRequestReceived;
		SocialService.OnStatusUpdated -= OnStatusUpdated;
		SocialService.OnMessageReceived -= OnMessageReceived;
		SocialService.OnFriendOnline -= OnFriendOnline;
		SocialService.OnFriendOffline -= OnFriendOffline;
	}
}
