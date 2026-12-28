# SignalR Playground

A very small app for learning WebSocket and SignalR: a chat and a "guess the number" game. ASP.NET Core on .NET 10, with no database and no NuGet packages.

## Run

You need the .NET 10 SDK. The test page also needs internet, because it loads the SignalR client from a CDN.

```powershell
dotnet run
```

Open http://localhost:5080 in **two tabs**, with two different names.

**Learn:** read [docs/GUIDE.md](docs/GUIDE.md). It explains every concept and points to the code.

## Files

| File | What it shows |
|---|---|
| `Program.cs` | Setup, and pushing from an HTTP endpoint |
| `Realtime/GameHub.cs` | The hub: connect, groups, chat, game, client results, streaming |
| `Realtime/IGameClient.cs` | What the server can call on the client |
| `Realtime/NameUserIdProvider.cs` | Which user a connection belongs to |
| `Realtime/OnlineCountService.cs` | Pushing from a background job |
| `Realtime/LoggingHubFilter.cs` | Code around every hub call |
| `Realtime/RawWebSocketEndpoint.cs` | A plain WebSocket, to compare |
| `Game/RoomStore.cs` | Shared state, safe for many clients |
| `wwwroot/index.html` | The test page |

> Demo only: there is no login, so anyone can use any name. Do not put it online as it is.
