using System.Text.Json.Nodes;

namespace NexusRelay;

/// <summary>
/// The Codex interface labels the relay reads, in every language Codex ships (CodexLabels.json, written by
/// scripts/codex-labels.ps1 from the installed app). A label with a variable keeps it as <c>{name}</c>.
/// Until 1.18.0 only the French and English texts were known: with any other interface language the project's
/// "new chat" button was never found and a wake for a new topic timed out.
/// </summary>
public static class CodexLabels
{
    private static readonly JsonObject Table = Load();
    private static JsonObject Load()
    {
        using var stream = typeof(CodexLabels).Assembly.GetManifestResourceStream("NexusRelay.CodexLabels.json")!;
        return JsonNode.Parse(stream)!.AsObject();
    }
    /// <summary>Every translation of a label.</summary>
    public static string[] All(string key) => Table[key]!.AsArray().Select(text => text!.ToString()).ToArray();
    /// <summary>Every translation of a label that carries a name (a project, a mode).</summary>
    public static string[] For(string key, string name) => All(key).Select(text => text.Replace("{name}", name, StringComparison.Ordinal)).ToArray();
    /// <summary>The name a label carries, or null when the text is not that label in any language.</summary>
    public static string? Name(string key, string? label)
    {
        if (string.IsNullOrEmpty(label)) return null;
        string? name = null; int fixedLength = -1;
        foreach (var (before, after) in Parts(key))
        {
            // The most specific template wins: « X: "{name}" » over « X: {name} ».
            if (before.Length + after.Length <= fixedLength || label.Length <= before.Length + after.Length) continue;
            if (!label.StartsWith(before, StringComparison.Ordinal) || !label.EndsWith(after, StringComparison.Ordinal)) continue;
            name = label[before.Length..^after.Length]; fixedLength = before.Length + after.Length;
        }
        return name;
    }
    /// <summary>Every translation of a label, as a JavaScript array.</summary>
    public static string Js(string key) => System.Text.Json.JsonSerializer.Serialize(All(key), RelayJsonContext.Default.StringArray);
    /// <summary>JavaScript test of a text <c>s</c>: is it this label, in any language, with some name?</summary>
    public static string JsMatch(string key) =>
        "[" + string.Join(",", Parts(key).Select(part => $"[{AppTransport.Quote(part.Before)},{AppTransport.Quote(part.After)}]")) + "].some(([a,b])=>s.length>a.length+b.length&&s.startsWith(a)&&s.endsWith(b))";
    private static IEnumerable<(string Before, string After)> Parts(string key) =>
        All(key).Select(text => text.Split("{name}")).Where(parts => parts.Length == 2).Select(parts => (parts[0], parts[1]));
}
