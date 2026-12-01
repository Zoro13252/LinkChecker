# AGENTS.md

Single-project ASP.NET Core Web API (.NET 10) that stores URLs in PostgreSQL, checks them periodically, and alerts over Telegram and email. No test project, no CI.

## Commands

Run from this directory (the project/workspace root). The solution `RestAPI.slnx` is one level up, in `C:\Users\sherh\source\repos\RestAPI`:

- Build: `dotnet build`
- Run (HTTP, port 5109): `dotnet run --launch-profile http`
- Run (HTTPS, 7138): `dotnet run --launch-profile https`
- Apply migrations: `dotnet ef database update`
- Add migration: `dotnet ef migrations add <Name>`

Migrations are **not** applied at startup. There are no tests: verify changes with a build plus manual HTTP calls. Swagger UI exists only in Development at `/swagger`.

## Runtime gotchas

- `LinkMonitorWorker` starts with the app and every `Monitoring:CheckIntervalSeconds` (default 30s) sequentially GETs every row in `Links` where `IsActive = true`, sending an alert to every enabled channel (Telegram + email) for responses >= 400 or network errors. After each pass it persists `LastCheckedAt`/`LastStatusCode`. Alerts per URL are throttled by `Monitoring:AlertCooldownMinutes` (default 15 min) and the cooldown resets when the link recovers. Starting the app has live outbound side effects.
- Email alerts are off unless `Email:Enabled` is true. SMTP settings live in the `Email` section (`Host`, `Port`, `UseSsl`, `Username`, `Password`, `FromAddress`, `ToAddresses`); for Gmail use an app password. Addresses must be ASCII — Cyrillic look-alike letters in an address make `MailAddress` fail before SMTP. Sending a test email is a live outbound side effect.
- Telegram (WTelegramClient) login is interactive: the first send prompts on the console for the verification code and 2FA password. Config keys `Connect:API-ID`, `Connect:API-Hash`, `Connect:Phone-Number`, `Connect:Username` are in `appsettings.json`; the session is cached at `bin/WTelegram.session` (a manual delete of `bin` forces re-login; `dotnet clean` leaves it alone).
- PostgreSQL must be running (localhost:5432, db `restapi`). The connection string `ConnectionStrings:DataBase` is read in `Program.cs` and again in `DataBaseContext.OnConfiguring`.
- Committed `appsettings.json` has placeholders; real local secrets live in the gitignored `appsettings.Development.json` (loaded in Development).

## Endpoints

Routes are under `/links`:

- `POST /links/bulk` — body `{ rawText?, links? }`; parses, dedupes, inserts URLs. Returns `{ received, added, skipped }`.
- `GET /links/check` — status-checks all stored links (no alerts sent).
- `POST /links/test-tg?text=...` — sends a test Telegram message (`text` binds from the query string, not the body).
- `POST /links/test-email?text=...` — sends a test email; fails if `Email:Enabled` is false.
- `POST /links/test-notify?text=...` — sends through all enabled channels.

`RestAPI.http` has ready requests for these endpoints (port 5109).

## Code map

- `Program.cs` — DI wiring: Npgsql `DataBaseContext`, named `LinkChecker` HttpClient (timeout from config), `MonitoringOptions`/`EmailOptions`, and interface → implementation bindings (`ILinkService` → `LinkService` scoped, `ILinkChecker` → `HttpLinkChecker`, `INotificationChannel` → `TelegramNotificationService` + `EmailNotificationService`, `INotificationService` → `CompositeNotificationService`, `ILinkCheckService` → `LinkCheckService`), hosted `LinkMonitorWorker`, controllers, Swagger.
- `Controllers/LinksController.cs` — thin controller, depends only on `ILinkService` / `ILinkChecker` / `INotificationService` / `IEnumerable<INotificationChannel>`.
- `Application/Interfaces/` — `ILinkService`, `ILinkChecker`, `INotificationService`, `INotificationChannel`, `ILinkCheckService`.
- `Application/Services/LinkService.cs` — parsing + dedupe + DB inserts, active/all links, persisting check results.
- `Application/Services/LinkCheckService.cs` — check + alert with in-memory cooldown cache.
- `Application/Services/CompositeNotificationService.cs` — fans alerts out to every enabled channel and builds the alert text.
- `Application/Services/LinkParser1.cs` — static URL regex parser.
- `Application/Options/MonitoringOptions.cs` — interval, cooldown, request timeout (section `Monitoring`).
- `Application/Options/EmailOptions.cs` — SMTP settings (section `Email`).
- `Infrastructure/Http/HttpLinkChecker.cs` — HTTP status checks via `IHttpClientFactory` (no statics).
- `Infrastructure/Telegram/TelegramNotificationService.cs` — WTelegramClient sender (`INotificationChannel`).
- `Infrastructure/Email/EmailNotificationService.cs` — SMTP sender via `System.Net.Mail` (`INotificationChannel`).
- `Infrastructure/Data/DataBaseContext.cs` — EF Core context, `Links` table.
- `Workers/LinkMonitorWorker.cs` — background loop using interfaces only.
- `Migrations/` — EF Core/Npgsql, single `Links` table (`AddLinkMetadata` adds `CreatedAt`, `LastCheckedAt`, `LastStatusCode`, `IsActive`).

Code comments are in English; log messages and user-facing strings are in Russian.
