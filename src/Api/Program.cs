using System.Text.Encodings.Web;
using System.Text.Json;
using Api.Items;
using Microsoft.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
builder.Services.AddSingleton<ItemStore>();

var app = builder.Build();

// Unexpected errors: logged on the server, answered as JSON without the details.
app.UseExceptionHandler(errors => errors.Run(async context =>
{
    var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    Log.UnhandledError(context.RequestServices.GetRequiredService<ILogger<Program>>(), error);
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new { error = "Internal server error" });
}));

app.MapGet("/", () => Results.Content(Pages.Home(), "text/html; charset=utf-8"));

app.MapGet("/api/health", () => Results.Ok(new { ok = true }));

app.MapGet("/api/items", (ItemStore store) => Results.Ok(store.List()));

// The body is parsed here, so every bad request gets the same JSON error format.
app.MapPost("/api/items", async (HttpRequest request, ItemStore store) =>
{
    CreateItem? body;
    try
    {
        body = await JsonSerializer.DeserializeAsync<CreateItem>(request.Body, JsonSerializerOptions.Web);
    }
    catch (JsonException)
    {
        return Errors.Of(StatusCodes.Status400BadRequest, "Invalid JSON");
    }
    try
    {
        var item = store.Create(body?.Name);
        return Results.Created($"/api/items/{item.Id}", item);
    }
    catch (ItemException e)
    {
        return Errors.Of(StatusCodes.Status400BadRequest, e.Message);
    }
});

app.MapDelete("/api/items/{id}", (string id, ItemStore store) =>
{
    if (!int.TryParse(id, out var number))
    {
        return Errors.Of(StatusCodes.Status400BadRequest, "id must be a number");
    }
    return store.Delete(number) ? Results.NoContent() : Errors.Of(StatusCodes.Status404NotFound, "Not found");
});

app.MapFallback("/api/{**path}", () => Errors.Of(StatusCodes.Status404NotFound, "Not found"));

await app.RunAsync();

/// <summary>The request body of POST /api/items.</summary>
internal sealed record CreateItem(string? Name);

internal static partial class Log
{
    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled error")]
    public static partial void UnhandledError(ILogger logger, Exception? exception);
}

internal static class Errors
{
    public static IResult Of(int status, string message) => Results.Json(new { error = message }, statusCode: status);
}

internal static class Pages
{
    /// <summary>The project name.</summary>
    public const string AppName = "Shop \"Q\" ${x} \\u000a <b> é";

    public static string Home()
    {
        var title = HtmlEncoder.Default.Encode(AppName);
        return $$"""
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>{{title}}</title></head>
            <body style="font-family: system-ui, sans-serif; max-width: 40rem; margin: 3rem auto; padding: 0 1rem; line-height: 1.5">
            <h1>{{title}}</h1>
            <p>An ASP.NET Core API. Routes:</p>
            <ul>
            <li><code>GET /api/health</code></li>
            <li><code>GET /api/items</code>, <code>POST /api/items</code> with <code>{"name": "…"}</code></li>
            <li><code>DELETE /api/items/{id}</code></li>
            </ul>
            </body>
            </html>
            """;
    }
}

/// <summary>Visible to the tests (WebApplicationFactory&lt;Program&gt;).</summary>
public partial class Program;
