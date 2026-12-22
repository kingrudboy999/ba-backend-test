# Shop "Q" ${x} \u000a <b> é

A Java REST API with Spring Boot 4 (Spring MVC) on Java 21: controllers, a service with dependency injection, one
JSON error format and tests that start the real server.

The Build Apps sandbox has no Java or Maven, so this project is checked by GitHub Actions
(`.github/workflows/spring.yml`): `mvn verify` compiles with warnings as errors, runs the tests and builds
`target/app.jar`, uploaded as an artifact. Put the project on GitHub from the Git panel (or ask the agent) and open
the repository's Actions tab.

| | |
| --- | --- |
| Run | `mvn spring-boot:run` (port `PORT`, default 8080) |
| Test | `mvn test` |
| Build | `mvn verify` → `java -jar target/app.jar` |

Routes: `GET /api/health`, `GET/POST /api/items`, `DELETE /api/items/{id}`. Every error is JSON: `{"error": "…"}`.

Layout: `Application.java` starts the app, `items/` holds the example resource (controller, service, record) and
`ApiErrors.java` the error format. The project name shown on the home page is in
`src/main/resources/app-name.txt`. The items are kept in memory and reset when the server restarts; use a database
for real data (for example PostgreSQL with Spring Data JPA). Needs JDK 21 and Maven 3.9 or newer.
