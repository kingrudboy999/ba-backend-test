package api

import (
	"encoding/json"
	"io"
	"net/http"
	"net/http/httptest"
	"strconv"
	"strings"
	"testing"
)

func do(t *testing.T, h http.Handler, method, path, body string) *httptest.ResponseRecorder {
	t.Helper()
	req := httptest.NewRequest(method, path, strings.NewReader(body))
	if body != "" {
		req.Header.Set("Content-Type", "application/json")
	}
	rec := httptest.NewRecorder()
	h.ServeHTTP(rec, req)
	return rec
}

func decode[T any](t *testing.T, rec *httptest.ResponseRecorder) T {
	t.Helper()
	var v T
	if err := json.NewDecoder(rec.Body).Decode(&v); err != nil {
		t.Fatalf("decode %q: %v", rec.Body.String(), err)
	}
	return v
}

func TestHealth(t *testing.T) {
	rec := do(t, New(), "GET", "/api/health", "")
	if rec.Code != 200 || strings.TrimSpace(rec.Body.String()) != `{"ok":true}` {
		t.Fatalf("%d %s", rec.Code, rec.Body)
	}
}

func TestCreateListDelete(t *testing.T) {
	h := New()
	rec := do(t, h, "POST", "/api/items", `{"name":"  Milk  "}`)
	if rec.Code != http.StatusCreated {
		t.Fatalf("create: %d %s", rec.Code, rec.Body)
	}
	it := decode[struct {
		ID   int
		Name string
	}](t, rec)
	if it.Name != "Milk" {
		t.Fatalf("name = %q", it.Name)
	}
	list := decode[[]map[string]any](t, do(t, h, "GET", "/api/items", ""))
	if len(list) != 1 {
		t.Fatalf("list = %v", list)
	}
	path := "/api/items/" + strconv.Itoa(it.ID)
	if rec := do(t, h, "DELETE", path, ""); rec.Code != http.StatusNoContent {
		t.Fatalf("delete: %d", rec.Code)
	}
	rec = do(t, h, "DELETE", path, "")
	if rec.Code != http.StatusNotFound || decode[map[string]string](t, rec)["error"] != "Not found" {
		t.Fatalf("second delete: %d", rec.Code)
	}
}

func TestInvalidInput(t *testing.T) {
	h := New()
	cases := []struct{ method, path, body, want string }{
		{"POST", "/api/items", `{"name":"   "}`, "name is required"},
		{"POST", "/api/items", `{}`, "name is required"},
		{"POST", "/api/items", `{oops`, "Invalid JSON"},
		{"DELETE", "/api/items/abc", "", "id must be a number"},
	}
	for _, c := range cases {
		rec := do(t, h, c.method, c.path, c.body)
		if rec.Code != http.StatusBadRequest || decode[map[string]string](t, rec)["error"] != c.want {
			t.Errorf("%s %s %s: %d %s", c.method, c.path, c.body, rec.Code, rec.Body)
		}
	}
}

func TestUnknownAPIRoute(t *testing.T) {
	rec := do(t, New(), "GET", "/api/nope", "")
	if rec.Code != http.StatusNotFound || decode[map[string]string](t, rec)["error"] != "Not found" {
		t.Fatalf("%d %s", rec.Code, rec.Body)
	}
}

func TestHomePageEscapesTheName(t *testing.T) {
	rec := do(t, New(), "GET", "/", "")
	body, _ := io.ReadAll(rec.Body)
	if rec.Code != 200 || !strings.Contains(string(body), "<h1>") {
		t.Fatalf("%d %s", rec.Code, body)
	}
	if strings.Contains(AppName, "<") && strings.Contains(string(body), AppName) {
		t.Fatal("the name must be HTML-escaped")
	}
}
