# Shop "Q" ${x} \u000a <b> é

A C# REST API with ASP.NET Core minimal APIs on .NET 10 (LTS): dependency injection, JSON errors and tests with
xUnit and `WebApplicationFactory`.

The Build Apps sandbox has no .NET SDK, so this project is checked by GitHub Actions
(`.github/workflows/dotnet.yml`): `dotnet format`, a Release build with warnings as errors, `dotnet test` and
`dotnet publish`, uploaded as an artifact. Put the project on GitHub from the Git panel (or ask the agent) and
open the repository's Actions tab.

| | |
| --- | --- |
| Run | `dotnet run --project src/Api` (port `PORT`, default 8080) |
| Test | `dotnet test --solution Api.slnx` |
| Publish | `dotnet publish src/Api -c Release -o publish` |

Routes: `GET /api/health`, `GET/POST /api/items`, `DELETE /api/items/{id}`. Every error is JSON: `{"error": "…"}`.

Layout: `src/Api/Program.cs` holds the routes, `src/Api/Items/` the example resource and `tests/Api.Tests/` the
unit and HTTP tests. The items are kept in memory and reset when the server restarts; use a database for real data
(for example PostgreSQL with Entity Framework Core).
