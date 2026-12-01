using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;

namespace NexusRelay;

/// <summary>
/// Antigravity's official Conversation Management API (Antigravity 2.35.0, 23/11/2026; its built-in "conversations"
/// skill): `product.v1.ConversationService` over Connect HTTP+JSON on the running language server. Antigravity gives
/// its address and CSRF token to the scripts and plugins it starts, the relay's registered sidecar included
/// (`ANTIGRAVITY_LS_ADDRESS`, `ANTIGRAVITY_CSRF_TOKEN`). It replaces the relay's clicks through Antigravity's debugging
/// port: Google's terms allow the unmodified harness "through its supported interfaces" only.
/// </summary>
public static class AntigravityConversations
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private static string? Address => Environment.GetEnvironmentVariable("ANTIGRAVITY_LS_ADDRESS")?.Trim() is { Length: > 0 } address ? address : null;
    private static string? Token => Environment.GetEnvironmentVariable("ANTIGRAVITY_CSRF_TOKEN")?.Trim() is { Length: > 0 } token ? token : null;
    /// <summary>True inside a process Antigravity started (its sidecar), where the API address and token are given.</summary>
    public static bool Available => Address is not null && Token is not null;
    /// <summary>The request a call sends: method URL and JSON body (the token is added as a header, never logged).</summary>
    public static (Uri Url, string Body) Request(string address, string method, JsonObject body)
        => (new Uri($"http://{address}/product.v1.ConversationService/{method}"), body.ToJsonString());
    public static JsonObject Call(string method, JsonObject body)
    {
        if (Address is not string address || Token is not string token) throw new RelayError("Antigravity Conversation API unavailable outside Antigravity's sidecar");
        var (url, json) = Request(address, method, body);
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        request.Headers.Add("Connect-Protocol-Version", "1");
        request.Headers.Add("x-antigravity-csrf-token", token);
        using var response = Http.Send(request);
        string text = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
        if (!response.IsSuccessStatusCode) throw new RelayError($"Antigravity Conversation API {method} failed ({(int)response.StatusCode})");
        return JsonNode.Parse(text) as JsonObject ?? throw new RelayError($"Antigravity Conversation API {method} answer unreadable");
    }
    /// <summary>Archives a conversation (its transcript is kept); true once the answer shows it archived.</summary>
    public static bool Archive(string id)
    {
        var answer = Call("UpdateConversation", new() { ["conversationId"] = id, ["annotations"] = new JsonObject { ["archived"] = true } });
        return (answer["conversation"] ?? answer)?["annotations"]?["archived"]?.GetValue<bool>() == true;
    }
}
