using System.Net.WebSockets;

namespace SignalRPlayground.Api.Endpoints;

/// <summary>
/// An echo server on a plain WebSocket: what SignalR does for you underneath.
/// Note what is missing: no method names, no JSON, no groups, no reconnect. Only bytes.
/// </summary>
public static class RawWebSocketEndpoint
{
    public static async Task HandleAsync(HttpContext context)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        // The handshake: HTTP answers "101 Switching Protocols" and the connection stays open.
        using var socket = await context.WebSockets.AcceptWebSocketAsync();
        var buffer = new byte[4 * 1024];

        try
        {
            while (true) // one loop per client, alive as long as the connection is
            {
                var received = await socket.ReceiveAsync(buffer, context.RequestAborted);

                if (received.MessageType == WebSocketMessageType.Close)
                {
                    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Bye", context.RequestAborted);
                    return;
                }

                // A big message arrives in several parts; EndOfMessage marks the last one.
                await socket.SendAsync(
                    buffer.AsMemory(0, received.Count),
                    received.MessageType,
                    received.EndOfMessage,
                    context.RequestAborted);
            }
        }
        catch (Exception e) when (e is WebSocketException or OperationCanceledException)
        {
            // The client vanished without saying goodbye. Normal on the internet.
        }
    }
}
