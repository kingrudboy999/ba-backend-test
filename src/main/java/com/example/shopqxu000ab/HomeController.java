package com.example.shopqxu000ab;

import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.util.Map;
import org.springframework.core.io.ClassPathResource;
import org.springframework.http.MediaType;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RestController;
import org.springframework.web.util.HtmlUtils;

@RestController
public class HomeController {

    /** The project name, read as plain text (src/main/resources/app-name.txt), so no character in it is special. */
    private final String appName;

    public HomeController() throws IOException {
        this.appName = new ClassPathResource("app-name.txt").getContentAsString(StandardCharsets.UTF_8).strip();
    }

    @GetMapping("/api/health")
    public Map<String, Boolean> health() {
        return Map.of("ok", true);
    }

    @GetMapping(value = "/", produces = MediaType.TEXT_HTML_VALUE)
    public String home() {
        String title = HtmlUtils.htmlEscape(appName);
        return """
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>%s</title></head>
            <body style="font-family: system-ui, sans-serif; max-width: 40rem; margin: 3rem auto; padding: 0 1rem; line-height: 1.5">
            <h1>%s</h1>
            <p>A Spring Boot API. Routes:</p>
            <ul>
            <li><code>GET /api/health</code></li>
            <li><code>GET /api/items</code>, <code>POST /api/items</code> with <code>{"name": "…"}</code></li>
            <li><code>DELETE /api/items/{id}</code></li>
            </ul>
            </body>
            </html>
            """.formatted(title, title);
    }
}
