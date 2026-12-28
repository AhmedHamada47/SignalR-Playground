# SignalR Playground

A very small app for learning WebSocket and SignalR: a chat and a "guess the number" game. ASP.NET Core on .NET 10, in a small Clean Architecture. It has token login, room permissions, and saved messages in a SQLite file. The only NuGet package is EF Core for SQLite.

## Run

You need the .NET 10 SDK. The test page also needs internet, because it loads the SignalR client from a CDN.

```powershell
dotnet run --project src/SignalRPlayground.Api
```

Open http://localhost:5080 in **two tabs** and log in as two different users.

| User | Rooms |
|---|---|
| Ali, Sara | room1, room2 |
| Omar | room2 only |

The demo passwords are in `src/SignalRPlayground.Api/appsettings.Development.json`. The database file `playground.db` is created on the first run; delete it to start fresh.

**Learn:** start with the lesson at http://localhost:5080/learn.html while the app runs. Then use [docs/GUIDE.md](docs/GUIDE.md) for details and links to the code.

## Structure

```text
src/
  SignalRPlayground.Domain           game rules and messages, no dependencies
  SignalRPlayground.Application      use cases and interfaces, no SignalR
  SignalRPlayground.Infrastructure   storage: memory and SQLite
  SignalRPlayground.Api              SignalR, HTTP, login, test page, setup
docs/GUIDE.md                        every concept explained
```

`Api` > `Infrastructure` > `Application` > `Domain`: each layer only knows the ones after it.

| Start with | What it shows |
|---|---|
| `Api/Program.cs` | The setup |
| `Api/Realtime/GameHub.cs` | The hub: connect, groups, chat, game, client results, streaming |
| `Api/Realtime/IGameClient.cs` | What the server can call on the client |
| `Api/Realtime/SignalRGameNotifier.cs` | Pushing from outside the hub |
| `Api/HubTokenSetup.cs` | Login for a WebSocket |
| `Application/ChatService.cs` | Save first, then push; load what was missed |
| `Api/Endpoints/RawWebSocketEndpoint.cs` | A plain WebSocket, to compare |
| `Application/GameService.cs` | What a player can do |
| `Domain/Room.cs` | The rules of the game |

> Demo only: the users and passwords are fixed and readable. Do not put it online as it is. See part 12 of the guide.
