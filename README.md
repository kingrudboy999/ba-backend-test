# Shop "Q" ${x} \u000a <b> é

A Rust REST API with axum and tokio: typed routes, shared state, JSON errors, graceful shutdown and tests.

The Build Apps sandbox has no Rust toolchain, so this project is checked by GitHub Actions
(`.github/workflows/rust.yml`): `cargo fmt --check`, `cargo clippy` (warnings are errors), `cargo test` and a
release build of the server, uploaded as an artifact. Put the project on GitHub from the Git panel (or ask the
agent) and open the repository's Actions tab.

| | |
| --- | --- |
| Run | `cargo run` (port `PORT`, default 8080) |
| Test | `cargo test` |
| Build | `cargo build --release` → `target/release/server` |

Routes: `GET /api/health`, `GET/POST /api/items`, `DELETE /api/items/{id}`. Every error is JSON: `{"error": "…"}`.

Layout: `src/main.rs` starts the server, `src/app.rs` holds the routes and their tests, `src/items.rs` the example
resource. The items are kept in memory and reset when the server restarts; use a database for real data (for
example PostgreSQL with `sqlx` and `DATABASE_URL`). Commit `Cargo.lock` after the first build so every build uses
the same dependency versions.
