# SignalR Playground

A very small app for learning WebSocket and SignalR: a chat and a "guess the number" game. ASP.NET Core on .NET 10, with no database and no NuGet packages, in a small Clean Architecture.

## Run

You need the .NET 10 SDK. The test page also needs internet, because it loads the SignalR client from a CDN.

```powershell
dotnet run --project src/SignalRPlayground.Api
```

Open http://localhost:5080 in **two tabs**, with two different names.

**Learn:** read [docs/GUIDE.md](docs/GUIDE.md). It explains every concept and points to the code.

## Structure

```text
src/
  SignalRPlayground.Domain           game rules, no dependencies
  SignalRPlayground.Application      use cases and interfaces, no SignalR
  SignalRPlayground.Infrastructure   storage (in memory)
  SignalRPlayground.Api              SignalR, HTTP, test page, setup
docs/GUIDE.md                        every concept explained
```

`Api` > `Infrastructure` > `Application` > `Domain`: each layer only knows the ones after it.

| Start with | What it shows |
|---|---|
| `Api/Program.cs` | The setup |
| `Api/Realtime/GameHub.cs` | The hub: connect, groups, chat, game, client results, streaming |
| `Api/Realtime/IGameClient.cs` | What the server can call on the client |
| `Api/Realtime/SignalRGameNotifier.cs` | Pushing from outside the hub |
| `Api/Endpoints/RawWebSocketEndpoint.cs` | A plain WebSocket, to compare |
| `Application/GameService.cs` | What a player can do |
| `Domain/Room.cs` | The rules of the game |

> Demo only: there is no login, so anyone can use any name. Do not put it online as it is.
