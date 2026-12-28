using System.Text.Json.Serialization;
using Microsoft.AspNetCore.SignalR;
using SignalRPlayground.Api;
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

builder.Services.AddSingleton<IGameNotifier, SignalRGameNotifier>();
builder.Services.AddHostedService<OnlineCountService>();

// ---------- Login ----------
builder.Services.AddTokenLogin();

// ---------- Application and Infrastructure ----------
builder.Services.AddScoped<GameService>();
builder.Services.AddScoped<AnnouncementService>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddInfrastructure(
    builder.Configuration.GetConnectionString("Chat")!,
    builder.Configuration.GetSection("DemoUsers").Get<DemoUser[]>() ?? []); // no demo users outside Development

var app = builder.Build();
await app.Services.CreateDatabaseAsync();

app.UseDefaultFiles();
app.UseStaticFiles();

// Browsers do NOT apply CORS to WebSockets, so the server must check the Origin itself.
var webSocketOptions = new WebSocketOptions();
webSocketOptions.AllowedOrigins.Add("http://localhost:5080");
app.UseWebSockets(webSocketOptions);

app.UseAuthentication(); // who are you?
app.UseAuthorization();  // may you do this?

app.Map("/ws", RawWebSocketEndpoint.HandleAsync); // raw WebSocket, to compare
app.MapPost("/login", LoginEndpoint.Handle);
app.MapHub<GameHub>(HubTokenSetup.HubPath, options =>
    options.CloseOnAuthenticationExpiration = true); // login is only checked on connect, so close when the token ends
app.MapGet("/rooms/{room}/messages", MessagesEndpoint.HandleAsync).RequireAuthorization(); // load the past
app.MapPost("/announce", AnnouncementEndpoint.HandleAsync).RequireAuthorization();         // HTTP that pushes

app.Run();
