using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Puppy.Models;
using Puppy.Models.Dto.ChatDto;
using Puppy.Repositories.Interfaces;

namespace Puppy.Hubs;

// Client events:
//   "ReceiveMessage" (roomId, ShortMessagesDto) — to everyone who joined the room
//   "ChatUpdated"    (roomId)                   — to both room members, for the chat list
[Authorize]
public class ChatHub(IChatRepository chatRepository) : Hub
{
    private int CurrentUserId => Convert.ToInt32(Context.User?.Identity?.Name);

    public static string UserGroup(int userId) => $"user-{userId}";

    public override async Task OnConnectedAsync()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(CurrentUserId));
        await base.OnConnectedAsync();
    }

    public async Task JoinRoom(string roomId)
    {
        var room = await chatRepository.GetRoomById(roomId);
        if (room == null || (room.User1.Id != CurrentUserId && room.User2.Id != CurrentUserId))
            throw new HubException("Room not found");

        await Groups.AddToGroupAsync(Context.ConnectionId, roomId);
    }

    public Task LeaveRoom(string roomId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, roomId);

    public async Task<ShortMessagesDto> SendMessage(string roomId, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            throw new HubException("Message is empty");

        var room = await chatRepository.GetRoomById(roomId);
        if (room == null || (room.User1.Id != CurrentUserId && room.User2.Id != CurrentUserId))
            throw new HubException("Room not found");

        var created = await chatRepository.CreateMessage(roomId, CurrentUserId, new SendMessageDto { Message = message });
        return await BroadcastMessage(Clients, room, created!);
    }

    public static async Task<ShortMessagesDto> BroadcastMessage(IHubClients<IClientProxy> clients, BiggestRoomDto room, ChatMessage message)
    {
        var dto = new ShortMessagesDto
        {
            Id = message.Id,
            UserId = message.UserId,
            Message = message.Message,
            Timestamp = message.Timestamp,
            IsRead = message.IsRead
        };
        await clients.Group(room.RoomId!).SendAsync("ReceiveMessage", room.RoomId, dto);
        await clients.Groups(UserGroup(room.User1.Id), UserGroup(room.User2.Id)).SendAsync("ChatUpdated", room.RoomId);
        return dto;
    }
}
