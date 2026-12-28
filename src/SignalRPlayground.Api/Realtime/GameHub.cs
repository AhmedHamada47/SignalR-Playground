using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using SignalRPlayground.Application;
using SignalRPlayground.Application.Abstractions;
using SignalRPlayground.Domain;

namespace SignalRPlayground.Api.Realtime;

/// <summary>
/// Everything the CLIENT can call on the SERVER. Every public method is callable by any logged-in client.
/// The hub stays thin: it asks GameService, then decides who is told.
/// A NEW hub object is created for every call, so never keep state in its fields.
/// </summary>
[Authorize] // no valid token = no connection
public class GameHub(GameService game, ChatService chat, IOnlineTracker online) : Hub<IGameClient>
{
    private const string RoomKey = "room";

    // From the token, never from a parameter, so nobody can pretend to be someone else.
    private string PlayerName => Context.UserIdentifier!;

    // ---------- 1. Lifecycle ----------

    public override async Task OnConnectedAsync()
    {
        online.Add(Context.ConnectionId);
        await Clients.Caller.OnlineCountChanged(online.Count); // the background job only sends CHANGES
        await base.OnConnectedAsync();
    }

    // Runs when the tab closes, the network drops or the client stops.
    // After a lost network it only runs once ClientTimeoutInterval has passed.
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await LeaveCurrentRoom();
        online.Remove(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    // ---------- 2. Groups ----------

    public async Task JoinRoom(string room)
    {
        game.CheckAccess(PlayerName, room); // a group is not security, so check first
        await LeaveCurrentRoom();

        game.Join(room, Context.ConnectionId);
        Context.Items[RoomKey] = room; // Items lives as long as this connection
        await Groups.AddToGroupAsync(Context.ConnectionId, room);

        await Clients.OthersInGroup(room).PlayerJoined(PlayerName);
    }

    public Task LeaveRoom() => LeaveCurrentRoom();

    // ---------- 3. Chat: choosing who receives ----------

    public async Task SendMessage(string text)
    {
        var room = CurrentRoom();
        var message = await chat.SaveAsync(room, PlayerName, text); // 1. save
        await Clients.Group(room).MessageReceived(message);         // 2. then push
    }

    // Reaches EVERY tab and device this user has open, not just one connection.
    // Not saved: if the other person is offline, the message is lost.
    public Task SendPrivate(string toPlayer, string text) =>
        Clients.User(toPlayer).PrivateMessageReceived(PlayerName, MessageText.Clean(text));

    // ---------- 4. Game: the server decides, then tells everybody ----------

    // The return value goes only to the caller. The event goes to the whole room.
    public async Task<GuessResult> Guess(int number)
    {
        var room = CurrentRoom();
        var result = game.Guess(room, Context.ConnectionId, number);

        await Clients.Group(room).GuessMade(PlayerName, number, result);
        return result;
    }

    // ---------- 5. Client results: the server asks a client and waits ----------

    public async Task<bool> NewRound()
    {
        var room = CurrentRoom();
        var opponent = game.FindOpponent(room, Context.ConnectionId);

        if (opponent is not null && !await OpponentAgrees(opponent))
            return false;

        // While we waited, this player may have left: other calls can run during a client result.
        if (!game.TryStartRound(room, Context.ConnectionId))
            return false;

        await Clients.Group(room).RoundStarted(PlayerName);
        return true;
    }

    private async Task<bool> OpponentAgrees(string connectionId)
    {
        // Always set a time limit: the other person may never answer.
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Context.ConnectionAborted);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));

        try
        {
            return await Clients.Client(connectionId).ConfirmNewRound(PlayerName, timeout.Token);
        }
        catch (Exception) when (!Context.ConnectionAborted.IsCancellationRequested)
        {
            return false; // timed out, left, or has no handler: treat it as "no"
        }
    }

    // ---------- 6. Streaming ----------

    // Server -> client: values arrive one by one instead of in one big answer.
    public async IAsyncEnumerable<int> Countdown(
        int from,
        [EnumeratorCancellation] CancellationToken cancellationToken) // cancelled if the client stops listening
    {
        for (var i = Math.Clamp(from, 0, 10); i >= 0; i--)
        {
            yield return i;
            await Task.Delay(500, cancellationToken);
        }
    }

    // Client -> server: the client sends pieces while the server is already reading them.
    public async Task<int> CountUploadedCharacters(IAsyncEnumerable<string> pieces)
    {
        var total = 0;
        await foreach (var piece in pieces)
            total += piece.Length;

        return total;
    }

    // ---------- Helpers (private, so clients cannot call them) ----------

    private async Task LeaveCurrentRoom()
    {
        if (!Context.Items.Remove(RoomKey, out var value) || value is not string room)
            return;

        game.Leave(room, Context.ConnectionId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, room);
        await Clients.Group(room).PlayerLeft(PlayerName);
    }

    // The room comes from the server's memory, not from the client, so nobody can post to a room they never joined.
    private string CurrentRoom() =>
        Context.Items.TryGetValue(RoomKey, out var room) && room is string name
            ? name
            : throw new GameRuleException("Join a room first.");
}
