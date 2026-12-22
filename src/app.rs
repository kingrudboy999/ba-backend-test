//! The HTTP routes.

use std::sync::{Arc, Mutex};

use axum::{
    Json, Router,
    body::Bytes,
    extract::{Path, State},
    http::StatusCode,
    response::{Html, IntoResponse, Response},
    routing::{delete, get},
};
use serde_json::{Value, json};

use crate::items::{ItemError, Store};

type Shared = Arc<Mutex<Store>>;

/// The project name (from Cargo.toml).
pub const APP_NAME: &str = env!("CARGO_PKG_DESCRIPTION");

/// The API with its own empty store.
pub fn router() -> Router {
    let state: Shared = Arc::default();
    Router::new()
        .route("/", get(home))
        .route("/api/health", get(|| async { Json(json!({ "ok": true })) }))
        .route("/api/items", get(list_items).post(create_item))
        .route("/api/items/{id}", delete(delete_item))
        .fallback(|| async { error(StatusCode::NOT_FOUND, "Not found") })
        .with_state(state)
}

fn error(status: StatusCode, message: &str) -> Response {
    (status, Json(json!({ "error": message }))).into_response()
}

fn item_error(e: ItemError) -> Response {
    let status = if e == ItemError::NotFound {
        StatusCode::NOT_FOUND
    } else {
        StatusCode::BAD_REQUEST
    };
    error(status, e.message())
}

async fn list_items(State(store): State<Shared>) -> Response {
    Json(store.lock().unwrap().list()).into_response()
}

// The body is read as bytes and parsed here, so every bad request gets the same JSON error format.
async fn create_item(State(store): State<Shared>, body: Bytes) -> Response {
    let Ok(value) = serde_json::from_slice::<Value>(&body) else {
        return error(StatusCode::BAD_REQUEST, "Invalid JSON");
    };
    let name = value.get("name").and_then(Value::as_str).unwrap_or("");
    match store.lock().unwrap().create(name) {
        Ok(item) => (StatusCode::CREATED, Json(item)).into_response(),
        Err(e) => item_error(e),
    }
}

async fn delete_item(State(store): State<Shared>, Path(id): Path<String>) -> Response {
    let Ok(id) = id.parse::<u64>() else {
        return error(StatusCode::BAD_REQUEST, "id must be a number");
    };
    match store.lock().unwrap().delete(id) {
        Ok(()) => StatusCode::NO_CONTENT.into_response(),
        Err(e) => item_error(e),
    }
}

fn escape_html(s: &str) -> String {
    s.chars()
        .map(|c| match c {
            '&' => "&amp;".to_string(),
            '<' => "&lt;".to_string(),
            '>' => "&gt;".to_string(),
            '"' => "&quot;".to_string(),
            '\'' => "&#39;".to_string(),
            c => c.to_string(),
        })
        .collect()
}

async fn home() -> Html<String> {
    let name = escape_html(APP_NAME);
    Html(format!(
        r#"<!doctype html>
<html lang="en">
<head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{name}</title></head>
<body style="font-family: system-ui, sans-serif; max-width: 40rem; margin: 3rem auto; padding: 0 1rem; line-height: 1.5">
<h1>{name}</h1>
<p>A Rust API with axum. Routes:</p>
<ul>
<li><code>GET /api/health</code></li>
<li><code>GET /api/items</code>, <code>POST /api/items</code> with <code>{{"name": "…"}}</code></li>
<li><code>DELETE /api/items/{{id}}</code></li>
</ul>
</body>
</html>
"#
    ))
}

#[cfg(test)]
mod tests {
    use super::*;
    use axum::body::Body;
    use axum::http::Request;
    use http_body_util::BodyExt;
    use tower::ServiceExt;

    async fn call(app: &Router, method: &str, uri: &str, body: &str) -> (StatusCode, String) {
        let req = Request::builder()
            .method(method)
            .uri(uri)
            .header("content-type", "application/json")
            .body(Body::from(body.to_string()))
            .unwrap();
        let res = app.clone().oneshot(req).await.unwrap();
        let status = res.status();
        let bytes = res.into_body().collect().await.unwrap().to_bytes();
        (status, String::from_utf8(bytes.to_vec()).unwrap())
    }

    fn json(text: &str) -> Value {
        serde_json::from_str(text).unwrap()
    }

    #[tokio::test]
    async fn health() {
        let (status, body) = call(&router(), "GET", "/api/health", "").await;
        assert_eq!(status, StatusCode::OK);
        assert_eq!(json(&body), json!({ "ok": true }));
    }

    #[tokio::test]
    async fn create_list_delete() {
        let app = router();
        let (status, body) = call(&app, "POST", "/api/items", r#"{"name":"  Milk  "}"#).await;
        assert_eq!(status, StatusCode::CREATED);
        let item = json(&body);
        assert_eq!(item["name"], "Milk");
        let (_, list) = call(&app, "GET", "/api/items", "").await;
        assert_eq!(json(&list).as_array().unwrap().len(), 1);
        let path = format!("/api/items/{}", item["id"]);
        assert_eq!(
            call(&app, "DELETE", &path, "").await.0,
            StatusCode::NO_CONTENT
        );
        let (status, body) = call(&app, "DELETE", &path, "").await;
        assert_eq!(status, StatusCode::NOT_FOUND);
        assert_eq!(json(&body)["error"], "Not found");
    }

    #[tokio::test]
    async fn invalid_input() {
        let app = router();
        for (method, uri, body, want) in [
            (
                "POST",
                "/api/items",
                r#"{"name":"   "}"#,
                "name is required",
            ),
            ("POST", "/api/items", "{}", "name is required"),
            ("POST", "/api/items", "{oops", "Invalid JSON"),
            ("DELETE", "/api/items/abc", "", "id must be a number"),
        ] {
            let (status, text) = call(&app, method, uri, body).await;
            assert_eq!(status, StatusCode::BAD_REQUEST, "{method} {uri} {body}");
            assert_eq!(json(&text)["error"], want);
        }
    }

    #[tokio::test]
    async fn unknown_api_route() {
        let (status, body) = call(&router(), "GET", "/api/nope", "").await;
        assert_eq!(status, StatusCode::NOT_FOUND);
        assert_eq!(json(&body)["error"], "Not found");
    }

    #[tokio::test]
    async fn home_page_escapes_the_name() {
        let (status, body) = call(&router(), "GET", "/", "").await;
        assert_eq!(status, StatusCode::OK);
        assert!(body.contains(&format!("<h1>{}</h1>", escape_html(APP_NAME))));
    }
}
