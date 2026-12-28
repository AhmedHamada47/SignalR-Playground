using Microsoft.AspNetCore.SignalR;
using SignalRPlayground.Game;
using SignalRPlayground.Realtime;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddSignalR(options =>
    {
        options.EnableDetailedErrors = builder.Environment.IsDevelopment(); // never in production
        options.KeepAliveInterval = TimeSpan.FromSeconds(15);     // server pings the client this often
        options.ClientTimeoutInterval = TimeSpan.FromSeconds(30); // no word from the client for this long = gone
        options.MaximumReceiveMessageSize = 32 * 1024;            // biggest message a client may send
        options.AddFilter<LoggingHubFilter>();                    // runs around every hub method
    });

builder.Services.AddSingleton<RoomStore>();                        // hubs are short-lived, so state lives here
builder.Services.AddSingleton<IUserIdProvider, NameUserIdProvider>();
builder.Services.AddHostedService<OnlineCountService>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// Browsers do NOT apply CORS to WebSockets, so the server must check the Origin itself.
var webSocketOptions = new WebSocketOptions();
webSocketOptions.AllowedOrigins.Add("http://localhost:5080");
app.UseWebSockets(webSocketOptions);

// 1) A raw WebSocket, with no SignalR. Compare it with the hub.
app.Map("/ws", RawWebSocketEndpoint.HandleAsync);

// 2) The SignalR hub.
app.MapHub<GameHub>("/hub");

// 3) A normal HTTP endpoint that pushes to connected clients, from OUTSIDE the hub.
app.MapPost("/announce", async (Announcement body, IHubContext<GameHub, IGameClient> hub) =>
{
    if (string.IsNullOrWhiteSpace(body.Text))
        return Results.BadRequest("Text is required.");

    await hub.Clients.All.Announced(body.Text);
    return Results.Accepted();
});

app.Run();

record Announcement(string Text);
