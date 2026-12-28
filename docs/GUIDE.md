# WebSocket and SignalR, step by step

Read this with the app open in two browser tabs. Each part says **what it is**, **where it is in the code**, and **what to try**.

## 1. The problem

With normal HTTP, the client asks and the server answers. The server cannot speak first.

So how does Sara see Ali's message at once?

| Way | How it works | Weak point |
|---|---|---|
| Polling | Ask "anything new?" every few seconds | Many empty requests, and it is late |
| Long polling | Ask, and the server holds the request until there is news | A new request for every message |
| Server-Sent Events (SSE) | One open HTTP response; the server keeps writing | Server to client only |
| **WebSocket** | One open connection; both sides send at any time | You manage a long-lived connection |

**Use real time when** the user must see a change within a second or so: chat, live quiz, games, notifications, dashboards.
**Do not use it when** a normal request or a refresh is enough. Loading a list is still a normal GET.

## 2. WebSocket

**Code:** [RawWebSocketEndpoint.cs](../src/SignalRPlayground.Api/Endpoints/RawWebSocketEndpoint.cs)

1. **Handshake.** The client sends a normal HTTP GET with `Upgrade: websocket`. The server answers `101 Switching Protocols`.
2. **Messages.** The same connection stays open, and both sides send text or binary messages.
3. **Close.** One side sends a close message with a code (1000 = normal), and the other side answers.

`ws://` is plain and `wss://` is encrypted, like `http` and `https`. Always use `wss` in production.

A WebSocket carries only text or bytes. It has no method names, groups, users or reconnect. You would write all of that yourself.

**Try:** press *Raw WebSocket echo*. In DevTools (F12) > Network > `ws`, look at Headers (the 101) and Messages.

## 3. SignalR

SignalR is a library on top. It gives you method calls, groups, users, reconnect and a fallback when WebSocket is blocked.

| | Raw WebSocket | SignalR |
|---|---|---|
| You send | Text or bytes | A method call with parameters |
| Send to a room | Write it yourself | `Clients.Group("room1")` |
| Reconnect | Write it yourself | `withAutomaticReconnect()` |
| If WebSocket is blocked | Fails | Falls back to SSE, then long polling |
| Client | Any WebSocket client | Needs a SignalR client library |

**How it connects:**

1. `POST /hub/negotiate`: the server returns a connection id, a token, and the transports it supports.
2. The client opens the best transport, normally WebSocket.
3. The client and server agree on the message format (JSON here).

**Try:** connect, then in DevTools > Network open `hub?name=...` > Messages. You see the real traffic:

```json
{"type":1,"target":"SendMessage","arguments":["hi"],"invocationId":"1"}
{"type":1,"target":"MessageReceived","arguments":["Ali","hi"]}
{"type":3,"invocationId":"1","result":null}
{"type":6}
```

Type 1 is a call, 3 is the answer to a call, and 6 is a ping.

## 4. The hub

**Code:** [GameHub.cs](../src/SignalRPlayground.Api/Realtime/GameHub.cs)

The hub is the meeting point. Its public methods are what a client can call.

- **A new hub object is created for every call.** Never keep state in its fields. Shared state is in [InMemoryRoomStore.cs](../src/SignalRPlayground.Infrastructure/InMemoryRoomStore.cs).
- **Every public method is open to every connected client.** Helpers must be `private`.
- **Always `await` your sends.** The hub object is gone after the method ends.

**Typed hub:** [IGameClient.cs](../src/SignalRPlayground.Api/Realtime/IGameClient.cs) lists what the server can call on the client. With `Hub<IGameClient>` you write `Clients.All.Announced(text)`. A wrong name does not compile. With a plain `Hub` you write `SendAsync("Anounced", text)`, and a typing mistake fails silently.

## 5. Connection and user

- **Connection** = one open line. One browser tab is one connection, with its own `ConnectionId`.
- **User** = the person. One user can have many connections (two tabs and a phone).
- A reconnect gives a **new** `ConnectionId`. Never save it in the database as the person's identity.

**Code:** `OnConnectedAsync` and `OnDisconnectedAsync` in `GameHub.cs`

SignalR takes the user from the `NameIdentifier` claim in the login token. You read it with `Context.UserIdentifier`.

`Context.Items` holds small data for one connection. Here it remembers the current room.

**Try:** log in as `Sara` in two tabs, then send a private message to `Sara` from a third tab as `Ali`. Both tabs get it.

## 6. Who receives the message?

| You write | Who gets it |
|---|---|
| `Clients.Caller` | Only the one who called |
| `Clients.Others` | Everybody except the caller |
| `Clients.All` | Everybody connected |
| `Clients.Group("room1")` | Everybody in the group |
| `Clients.OthersInGroup("room1")` | The group, except the caller |
| `Clients.User("Sara")` | Every connection of that user |
| `Clients.Client(id)` | One connection |

**Groups** are just names. They appear on the first join and vanish when empty. SignalR cannot tell you who is in a group, so keep your own list if you need it. A disconnected connection is removed automatically.

**A group is not security.** Check on the server that the user may join.

## 7. Four ways to exchange data

| Direction | Example | Code |
|---|---|---|
| Client calls server | `connection.invoke("Guess", 50)` | `Guess` |
| Server calls client | `Clients.Group(room).GuessMade(...)` | `Guess` |
| Server asks client and waits | `await Clients.Client(id).ConfirmNewRound(...)` | `NewRound` |
| Streaming, both ways | `IAsyncEnumerable<T>` | `Countdown`, `CountUploadedCharacters` |

- `invoke` waits for the result or the error. `send` does not wait, so you never learn about a server error.
- When the server waits for a client, **always set a time limit**. This app uses 10 seconds, and no answer means "no".
- Use streaming when results come piece by piece. For one normal answer, use a return value.

## 8. Sending from outside the hub

This is what real projects need most: something happens in a controller, service or background job, and the clients must know.

You cannot create a hub yourself. Inject `IHubContext<GameHub, IGameClient>`:

- **The one place that uses it:** [SignalRGameNotifier.cs](../src/SignalRPlayground.Api/Realtime/SignalRGameNotifier.cs)
- **From HTTP:** `POST /announce`, through [AnnouncementService.cs](../src/SignalRPlayground.Application/AnnouncementService.cs)
- **From a background job:** [OnlineCountService.cs](../src/SignalRPlayground.Api/Realtime/OnlineCountService.cs)

The other two only know the interface `IGameNotifier`, not SignalR. That makes them easy to test and to reuse.

There is no `Caller` here, because no client made a call.

**The normal pattern in a real app:**

1. The client sends a normal HTTP request.
2. The server checks it and saves it in the database.
3. **After** the save succeeds, the server pushes an event through your notifier interface.

**Try:** press *HTTP announce to all* and watch every tab.

## 9. When the connection breaks

**Keep-alive.** The server pings every 15 seconds. If the server hears nothing from a client for 30 seconds, it treats the client as gone. (The 30 seconds start at the client's first ping. SignalR clients ping by themselves; a hand-written client must do it too.) So after a lost network, `OnDisconnectedAsync` can come late. "Online" is always a best guess.

**Reconnect.** `withAutomaticReconnect([0, 2000, 5000, 10000])` tries four times, then `onclose` runs. It does not retry if the very first `start()` fails.

**After a reconnect you must:**

1. Join your groups again, because it is a new connection. See `onreconnected` in [index.html](../src/SignalRPlayground.Api/wwwroot/index.html).
2. Load what you missed. SignalR does **not** store messages for offline clients.

**How this app loads missed messages:**

1. `SendMessage` saves to the database **first**, then pushes. Every message gets an `Id` that always grows.
2. The page remembers the last `Id` it showed.
3. After a reconnect it joins the room, then calls `GET /rooms/room1/messages?after=42`, until nothing is left.
4. **Join first, then load.** The other way round, a message sent in between is lost. Now a message can arrive twice, so the page skips an `Id` it already showed.

**Code:** [ChatService.cs](../src/SignalRPlayground.Application/ChatService.cs), [MessagesEndpoint.cs](../src/SignalRPlayground.Api/Endpoints/MessagesEndpoint.cs), and `joinAndCatchUp` in the page.

Only room messages are saved. Private messages and game events are not.

SignalR keeps the order of messages on one connection, but it does not promise delivery. Important data belongs in the database; the push only says "something changed".

**Try:** stop the server, then start it again within about 15 seconds. The page reconnects and joins the room again. Then close the tab, let the other player write something, and log in again: the messages are there.

*Stateful reconnect* (.NET 8 and later) keeps a small buffer so a very short break loses nothing. It does not survive a server restart, so you still need step 2.

## 10. Many clients at the same moment

Calls from **one** connection run one at a time by default. Calls from **different** connections run together. So shared state needs protection.

**Exception:** while a hub method waits for a client's answer (a client result), other calls from the same connection can run. So check again after the wait. In `NewRound`, the player may have left the room in the meantime, and `TryStartRound` checks that.

`InMemoryRoomStore` uses one `lock` around short work, and never sends or awaits inside it. With a database, use a transaction or a concurrency check instead.

**The server decides.** The secret number never leaves the server; clients get only "Higher" or "Lower". In a quiz, never send the correct answer with the question, because anyone can read it in DevTools.

## 11. Errors and filters

- `HubException`: its message always reaches the client. Use it for expected problems, such as "Join a room first."
- Any other exception: the client gets a general message, unless `EnableDetailedErrors` is on. Keep that off in production.
- An error in a hub method does not close the connection. A message over the size limit (32 KB here) **does** close it.
- [LoggingHubFilter.cs](../src/SignalRPlayground.Api/Realtime/LoggingHubFilter.cs) runs around every hub method, like middleware.
- [GameRuleFilter.cs](../src/SignalRPlayground.Api/Realtime/GameRuleFilter.cs) turns our own `GameRuleException` into a `HubException`, so the inner layers do not need SignalR.

## 12. Security

**How login works here:**

1. `POST /login` checks the name and password and returns a token. See [LoginEndpoint.cs](../src/SignalRPlayground.Api/Endpoints/LoginEndpoint.cs).
2. Normal requests send it in a header: `Authorization: Bearer <token>`.
3. A browser cannot add that header to a WebSocket. So the SignalR client has `accessTokenFactory`, which puts the token in the URL as `access_token`.
4. The server accepts a token from the URL for `/hub` **only**. See [HubTokenSetup.cs](../src/SignalRPlayground.Api/HubTokenSetup.cs). Keep that URL out of your logs.

This app uses ASP.NET Core's built-in bearer token. **With JWT it is the same idea:** use `AddJwtBearer`, and read the token in the same `OnMessageReceived` event.

**What this app does:**

- [x] `[Authorize]` on the hub. The name comes from the token, never from a parameter.
- [x] Room permission is checked in **both** places: `JoinRoom` and `GET /rooms/{room}/messages`. Checking only one leaves a hole.
- [x] Login is checked only when connecting. `CloseOnAuthenticationExpiration` closes the connection when the token ends (1 hour). Then log in again.
- [x] Text length and message size are limited.
- [x] CORS does not protect WebSockets, so `AllowedOrigins` in `Program.cs` checks the `Origin`.
- [x] The page shows user text with `textContent`, never `innerHTML`.

**Still missing. Do not put this app online without:**

- [ ] Real accounts with hashed passwords, for example ASP.NET Core Identity. The demo users are in `appsettings.Development.json` with readable passwords.
- [ ] A limit on how often a client may log in and call the hub.
- [ ] HTTPS.

Room permission is checked when joining. If you take away someone's right later, also remove their connections from the group.

**Try:** log in as Omar and join `room1`. The server refuses.

## 13. More than one server

Groups and connections live in the memory of **one** server. With two servers, a message sent on server A does not reach clients on server B.

| Need | Solution |
|---|---|
| One server | Nothing. Keep it simple |
| Several servers | A Redis backplane, or Azure SignalR Service |
| Several servers without Azure SignalR | Also sticky sessions, so a client always returns to the same server |

`InMemoryRoomStore` would also have to move to Redis or a database.

**Making it faster, in this order:** send less often, send only to the people who need it, send small messages. After that, MessagePack (a smaller binary format) can help.

## 14. Common mistakes

| Mistake | Do this |
|---|---|
| State in hub fields | A singleton service, Redis or a database |
| Creating the hub with `new` | Inject `IHubContext` |
| Forgetting to rejoin groups after a reconnect | Join in `onreconnected` |
| Calling `on(...)` after `start()` | Register handlers first |
| Trusting a name or room from the client | Take it from the login and the server's own state |
| Using SignalR for everything | Use HTTP for loading and saving; use SignalR for "it changed" |
| Pushing before the database save | Save first, then push |
| Loading history before joining the group | Join first, then load, and skip duplicates |

## 15. Where the code lives (Clean Architecture)

| Project | What is inside | It may use |
|---|---|---|
| `Domain` | The game rules: `Room`, `GuessResult` | Nothing |
| `Application` | What the app can do (`GameService`, `ChatService`, `AnnouncementService`) and the interfaces it needs | Domain |
| `Infrastructure` | How data is stored: rooms in memory, messages in SQLite | Application |
| `Api` | SignalR, HTTP, login, the test page and the setup | Application, Infrastructure |

**The one rule:** inner layers never know the outer ones. `Domain` and `Application` have no SignalR in them.

**Follow one guess:** `GameHub.Guess` > `GameService.Guess` > `InMemoryRoomStore.Guess` > `Room.Guess`, and then the hub tells the room.

**What you gain:** to keep rooms in Redis, write a new `IRoomStore` and change one line in `InfrastructureSetup.cs`. The hub and the rules stay the same.

**Keep the hub thin.** A hub is like a controller: it receives the call, asks a service, and chooses who gets the news.

For an app this small, four projects are more than you need. They are here to show the structure of a bigger one.

## 16. Learn it in this order

1. Run the app, open two tabs, and press every button.
2. Read `Program.cs`, then `IGameClient.cs`, then `GameHub.cs` from top to bottom. After that, `GameService.cs` and `Room.cs`.
3. Follow one message in DevTools: `SendMessage` goes out, `MessageReceived` comes back.
4. Stop and start the server, and watch the reconnect.
5. Build something yourself: a "Sara is typing..." message. You need one hub method, one line in `IGameClient`, and one `connection.on`. Which `Clients` choice fits best? (Answer: `OthersInGroup`.)

## Before you start your real task

- What event happened, and who must know?
- Is the group one room, one class or one user? Who may join?
- What does a client load after a reconnect?
- What if the same event arrives twice, or never?
- Will there be one server or more?
