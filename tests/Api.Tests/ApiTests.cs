using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Api.Tests;

public class ApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static async Task<string?> ErrorOf(HttpResponseMessage res)
    {
        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return doc.RootElement.GetProperty("error").GetString();
    }

    private Task<HttpResponseMessage> PostRaw(string json) =>
        _client.PostAsync("/api/items", new StringContent(json, Encoding.UTF8, "application/json"), TestContext.Current.CancellationToken);

    [Fact]
    public async Task AnswersTheHealthCheck()
    {
        var res = await _client.GetAsync("/api/health", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal("{\"ok\":true}", await res.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CreatesListsAndDeletesAnItem()
    {
        var created = await PostRaw("{\"name\":\"  Milk  \"}");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var item = await created.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("Milx", item.GetProperty("name").GetString());
        var id = item.GetProperty("id").GetInt32();

        var list = await _client.GetFromJsonAsync<JsonElement>("/api/items", TestContext.Current.CancellationToken);
        Assert.Contains(list.EnumerateArray(), it => it.GetProperty("id").GetInt32() == id);

        var deleted = await _client.DeleteAsync($"/api/items/{id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        var again = await _client.DeleteAsync($"/api/items/{id}", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
        Assert.Equal("Not found", await ErrorOf(again));
    }

    [Theory]
    [InlineData("{\"name\":\"   \"}", "name is required")]
    [InlineData("{}", "name is required")]
    [InlineData("{oops", "Invalid JSON")]
    public async Task RejectsInvalidInput(string body, string error)
    {
        var res = await PostRaw(body);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal(error, await ErrorOf(res));
    }

    [Fact]
    public async Task RejectsANonNumericId()
    {
        var res = await _client.DeleteAsync("/api/items/abc", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
        Assert.Equal("id must be a number", await ErrorOf(res));
    }

    [Fact]
    public async Task AnswersUnknownApiRoutesWithJson404()
    {
        var res = await _client.GetAsync("/api/nope", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
        Assert.Equal("Not found", await ErrorOf(res));
    }

    [Fact]
    public async Task ServesTheHomePage()
    {
        var html = await _client.GetStringAsync("/", TestContext.Current.CancellationToken);
        Assert.Contains("<h1>", html, StringComparison.Ordinal);
    }
}
