using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;
using SignalRPlayground.Api.Endpoints;
using SignalRPlayground.Api.Realtime;
using SignalRPlayground.Application;
using SignalRPlayground.Application.Abstractions;
using SignalRPlayground.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ---------- SignalR ----------
builder.Services
    .AddSignalR(options =>
    {
        options.EnableDetailedErrors = builder.Environment.IsDevelopment(); // never in production
        options.KeepAliveInterval = TimeSpan.FromSeconds(15);     // server pings the client this often
        options.ClientTimeoutInterval = TimeSpan.FromSeconds(30); // no word from the client for this long = gone
        options.MaximumReceiveMessageSize = 32 * 1024;            // a bigger message CLOSES the connection
        options.AddFilter<LoggingHubFilter>();                    // filters run around every hub method
        options.AddFilter<GameRuleFilter>();
    })
    .AddJsonProtocol(options => // send "Higher", not 0
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddSingleton<IUserIdProvider, NameUserIdProvider>();
builder.Services.AddSingleton<IGameNotifier, SignalRGameNotifier>();
builder.Services.AddHostedService<OnlineCountService>();

// ---------- Application and Infrastructure ----------
builder.Services.AddScoped<GameService>();
builder.Services.AddScoped<AnnouncementService>();
builder.Services.AddSingleton<IRoomStore, InMemoryRoomStore>(); // hubs are short-lived, so state lives here
builder.Services.AddSingleton<IOnlineTracker, InMemoryOnlineTracker>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// Browsers do NOT apply CORS to WebSockets, so the server must check the Origin itself.
var webSocketOptions = new WebSocketOptions();
webSocketOptions.AllowedOrigins.Add("http://localhost:5080");
app.UseWebSockets(webSocketOptions);

app.Map("/ws", RawWebSocketEndpoint.HandleAsync);            // 1) raw WebSocket, to compare
app.MapHub<GameHub>("/hub");                                 // 2) the SignalR hub
app.MapPost("/announce", AnnouncementEndpoint.HandleAsync);  // 3) normal HTTP that pushes to clients

app.Run();
