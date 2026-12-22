package com.example.shopqxu000ab;

import static org.assertj.core.api.Assertions.assertThat;

import java.net.URI;
import java.net.http.HttpClient;
import java.net.http.HttpRequest;
import java.net.http.HttpResponse;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.boot.test.context.SpringBootTest.WebEnvironment;

/** Starts the real server on a free port and talks to it over HTTP. */
@SpringBootTest(webEnvironment = WebEnvironment.RANDOM_PORT)
class ApiTest {

    @Value("${local.server.port}")
    int port;

    private final HttpClient http = HttpClient.newHttpClient();

    private HttpResponse<String> send(String method, String path, String body) throws Exception {
        HttpRequest.Builder req = HttpRequest.newBuilder(URI.create("http://localhost:" + port + path))
                .header("Content-Type", "application/json")
                .method(method, body == null ? HttpRequest.BodyPublishers.noBody() : HttpRequest.BodyPublishers.ofString(body));
        return http.send(req.build(), HttpResponse.BodyHandlers.ofString());
    }

    @Test
    void answersTheHealthCheck() throws Exception {
        HttpResponse<String> res = send("GET", "/api/health", null);
        assertThat(res.statusCode()).isEqualTo(200);
        assertThat(res.body()).isEqualTo("{\"ok\":true}");
    }

    @Test
    void createsListsAndDeletesAnItem() throws Exception {
        HttpResponse<String> created = send("POST", "/api/items", "{\"name\":\"  Milk  \"}");
        assertThat(created.statusCode()).isEqualTo(201);
        assertThat(created.body()).contains("\"name\":\"Milk\"");
        String id = created.body().replaceAll(".*\"id\":(\\d+).*", "$1");

        assertThat(send("GET", "/api/items", null).body()).contains("\"id\":" + id);
        assertThat(send("DELETE", "/api/items/" + id, null).statusCode()).isEqualTo(204);
        HttpResponse<String> again = send("DELETE", "/api/items/" + id, null);
        assertThat(again.statusCode()).isEqualTo(404);
        assertThat(again.body()).isEqualTo("{\"error\":\"Not found\"}");
    }

    @Test
    void rejectsInvalidInput() throws Exception {
        assertError(send("POST", "/api/items", "{\"name\":\"   \"}"), 400, "name is required");
        assertError(send("POST", "/api/items", "{}"), 400, "name is required");
        assertError(send("POST", "/api/items", "{oops"), 400, "Invalid JSON");
        assertError(send("DELETE", "/api/items/abc", null), 400, "id must be a number");
    }

    @Test
    void answersUnknownApiRoutesWithJson404() throws Exception {
        assertError(send("GET", "/api/nope", null), 404, "Not found");
    }

    @Test
    void servesTheHomePage() throws Exception {
        HttpResponse<String> res = send("GET", "/", null);
        assertThat(res.statusCode()).isEqualTo(200);
        assertThat(res.body()).contains("<h1>");
    }

    private static void assertError(HttpResponse<String> res, int status, String message) {
        assertThat(res.statusCode()).isEqualTo(status);
        assertThat(res.body()).isEqualTo("{\"error\":\"" + message + "\"}");
    }
}
