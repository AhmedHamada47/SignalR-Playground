using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.SignalR;
using SignalRPlayground.Game;

namespace SignalRPlayground.Realtime;

/// <summary>
/// Everything the CLIENT can call on the SERVER. Every public method is callable by any connected client.
/// A NEW hub object is created for every call, so never keep state in its fields.
/// </summary>
public class GameHub(RoomStore rooms) : Hub<IGameClient>
{
    private const string RoomKey = "room";
    private const int MaxTextLength = 500;

    private string PlayerName => Context.UserIdentifier!;

    // ---------- 1. Lifecycle ----------

    public override async Task OnConnectedAsync()
    {
        if (string.IsNullOrWhiteSpace(Context.UserIdentifier))
        {
            Context.Abort(); // no name = no connection
            return;
        }

        rooms.Connected(Context.ConnectionId);
        await Clients.Caller.OnlineCountChanged(rooms.OnlineCount); // the background job only sends CHANGES
        await base.OnConnectedAsync();
    }

    // Runs when the tab closes, the network drops or the client stops.
    // After a lost network it only runs once ClientTimeoutInterval has passed.
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await LeaveCurrentRoom();
        rooms.Disconnected(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    // ---------- 2. Groups ----------

    public async Task JoinRoom(string room)
    {
        if (string.IsNullOrWhiteSpace(room) || room.Length > 50)
            throw new HubException("Room name must be 1-50 characters.");

        await LeaveCurrentRoom();

        rooms.Join(room, Context.ConnectionId);
        Context.Items[RoomKey] = room; // Items lives as long as this connection
        await Groups.AddToGroupAsync(Context.ConnectionId, room);

        await Clients.OthersInGroup(room).PlayerJoined(PlayerName);
    }

    public Task LeaveRoom() => LeaveCurrentRoom();

    // ---------- 3. Chat: choosing who receives ----------

    public Task SendMessage(string text) =>
        Clients.Group(CurrentRoom()).MessageReceived(PlayerName, Clean(text));

    // Reaches EVERY tab and device this user has open, not just one connection.
    public Task SendPrivate(string toPlayer, string text) =>
        Clients.User(toPlayer).PrivateMessageReceived(PlayerName, Clean(text));

    // ---------- 4. Game: the server decides, then tells everybody ----------

    // The return value goes only to the caller. The event goes to the whole room.
    public async Task<GuessResult> Guess(int number)
    {
        var room = CurrentRoom();
        var result = rooms.Guess(room, number);

        await Clients.Group(room).GuessMade(PlayerName, number, result);
        return result;
    }

    // ---------- 5. Client results: the server asks a client and waits ----------

    public async Task<bool> NewRound()
    {
        var room = CurrentRoom();
        var opponent = rooms.FindOpponent(room, Context.ConnectionId);

        if (opponent is not null && !await OpponentAgrees(opponent))
            return false;

        rooms.StartRound(room);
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

        rooms.Leave(room, Context.ConnectionId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, room);
        await Clients.Group(room).PlayerLeft(PlayerName);
    }

    // The room comes from the server's memory, not from the client, so nobody can post to a room they never joined.
    // HubException is the only exception whose message is always sent to the client.
    private string CurrentRoom() =>
        Context.Items.TryGetValue(RoomKey, out var room) && room is string name
            ? name
            : throw new HubException("Join a room first.");

    private static string Clean(string text) =>
        string.IsNullOrWhiteSpace(text) || text.Length > MaxTextLength
            ? throw new HubException($"Text must be 1-{MaxTextLength} characters.")
            : text.Trim();
}
