# AGENTS.md

Single-project ASP.NET Core Web API (.NET 10) that stores URLs in PostgreSQL, checks them periodically, and alerts over Telegram. No test project, no CI.

## Commands

Run from this directory (the project/workspace root). The solution `RestAPI.slnx` is one level up, in `C:\Users\sherh\source\repos\RestAPI`:

- Build: `dotnet build`
- Run (HTTP, port 5109): `dotnet run --launch-profile http`
- Run (HTTPS, 7138): `dotnet run --launch-profile https`
- Apply migrations: `dotnet ef database update`
- Add migration: `dotnet ef migrations add <Name>`

Migrations are **not** applied at startup. There are no tests: verify changes with a build plus manual HTTP calls. Swagger UI exists only in Development at `/swagger`.

## Runtime gotchas

- `WorkersForResponse` starts with the app and every 30s sequentially GETs every row in `Links`, sending a Telegram message for each response >= 400. Starting the app has live outbound side effects.
- Telegram (WTelegramClient) login is interactive: the first send prompts on the console for the verification code and 2FA password. Config keys `Connect:API-ID`, `Connect:API-Hash`, `Connect:Phone-Number`, `Connect:Username` are in `appsettings.json`; the session is cached at `bin/WTelegram.session` (a manual delete of `bin` forces re-login; `dotnet clean` leaves it alone).
- PostgreSQL must be running (localhost:5432, db `restapi`). The connection string `ConnectionStrings:DataBase` is read in `Program.cs` and again in `DataBaseContext.OnConfiguring`.
- Committed `appsettings.json` has placeholders; real local secrets live in the gitignored `appsettings.Development.json` (loaded in Development).

## Endpoints

The controller uses `[Route("[controller]")]`, so routes are under `/Get`:

- `POST /Get/bulk` — body `{ rawText?, links? }`; parses, dedupes, inserts URLs.
- `GET /Get/checkUrl` — status-checks all stored links.
- `POST /Get/test-tg?text=...` — sends a test Telegram message (`text` binds from the query string, not the body).

`RestAPI.http` has ready requests for these endpoints (port 5109).

## Code map

- `Program.cs` — DI wiring: Npgsql `DataBaseContext`, `HttpClient`, singleton `ISendMessage` → `MessageInTG`, hosted `WorkersForResponse`, controllers, Swagger.
- `Controllers/GetController.cs` — the only controller.
- `Services/LinkParser1.cs` — static URL regex parser.
- `Services/ResponseSecondService.cs` — static, sequential HTTP status checks.
- `Workers/WorkersForResponse.cs` — background loop (30s delay).
- `Migrations/` — EF Core/Npgsql, single `Links` table.

Comments, logs, and user-facing messages are in Russian; keep that style.
