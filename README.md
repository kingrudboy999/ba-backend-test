# Shop "Q" ${x} \u000a <b> é

A Go REST API with the standard library only (no dependencies): `net/http` routing, JSON errors, graceful shutdown
and tests.

The Build Apps sandbox has no Go toolchain, so this project is checked by GitHub Actions
(`.github/workflows/go.yml`): `gofmt`, `go vet`, `go test -race` and a Linux build of the server, uploaded as an
artifact. Put the project on GitHub from the Git panel (or ask the agent) and open the repository's Actions tab.

| | |
| --- | --- |
| Run | `go run ./cmd/server` (port `PORT`, default 8080) |
| Test | `go test ./...` |
| Build | `go build -o bin/server ./cmd/server` |

Routes: `GET /api/health`, `GET/POST /api/items`, `DELETE /api/items/{id}`. Every error is JSON: `{"error": "…"}`.

Layout: `cmd/server` starts the server, `internal/api` holds the routes and `internal/items` the example resource.
The items are kept in memory and reset when the server restarts; use a database for real data (for example
PostgreSQL with `DATABASE_URL`).
