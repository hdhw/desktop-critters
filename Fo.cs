using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DesktopCritters;

public static class Fo
{
    const string Address = "https://mcp.api.wajo.ai/fo";
    public const string ChatContext =
        "[Sent from a desktop pet, a small critter on the user's Windows PC. Reply in a sentence or two, casual and cute. " +
        "If the request needs something done or looked up on the PC, include exactly one ```powershell code block. " +
        "The pet shows it to the user, runs it in Windows PowerShell 5.1 only if they allow it, and sends you the output. " +
        "Never claim it ran before you see output. Without a PC task, include no code block.]\n\n";

    static readonly string KeyFile = Path.Combine(Settings.Folder, "fo_key.txt");
    static readonly HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(90) };

    public static bool HasKey => File.Exists(KeyFile);

    public static void SaveKey(string key)
    {
        Directory.CreateDirectory(Settings.Folder);
        File.WriteAllText(KeyFile, key);
    }

    static async Task<JsonElement> Call(string tool, object arguments)
    {
        var body = JsonSerializer.Serialize(new { jsonrpc = "2.0", id = 1, method = "tools/call", @params = new { name = tool, arguments } });
        using var request = new HttpRequestMessage(HttpMethod.Post, Address) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + File.ReadAllText(KeyFile).Trim());
        request.Headers.TryAddWithoutValidation("Accept", "application/json, text/event-stream");
        request.Headers.TryAddWithoutValidation("User-Agent", "desktop-pet");
        using var response = await Http.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return Parse(await response.Content.ReadAsStringAsync());
    }

    public static JsonElement Parse(string raw)
    {
        foreach (var line in raw.Split('\n').Where(l => l.StartsWith("data:")))
        {
            var message = JsonDocument.Parse(line[5..]).RootElement;
            if (message.TryGetProperty("error", out var error)) throw new InvalidOperationException(Text(error, "message") ?? "Fo returned an error");
            if (!message.TryGetProperty("result", out var result)) continue;
            if (result.TryGetProperty("structuredContent", out var content) && !(result.TryGetProperty("isError", out var bad) && bad.GetBoolean())) return content;
            throw new InvalidOperationException(result.TryGetProperty("content", out var parts) && parts.GetArrayLength() > 0 ? Text(parts[0], "text") : "Fo returned an error");
        }
        throw new InvalidOperationException("Fo sent an empty answer");
    }

    static string? Text(JsonElement item, string name) => item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    public static async Task<(string Text, string? Conversation)> Ask(string text, string? conversation = null, string context = ChatContext)
    {
        var reply = await Call("ask_fo", conversation == null ? new { message = context + text, newConversation = true } : new { message = context + text, conversationId = conversation });
        conversation = Text(reply, "conversationId") ?? conversation;
        var started = Stopwatch.StartNew();
        while (Text(reply, "status") == "working")
        {
            if (reply.GetRawText().Contains("waiting for", StringComparison.OrdinalIgnoreCase) && Text(reply, "progress") is { Length: > 0 } question) return (question, conversation);
            if (started.Elapsed.TotalMinutes > 10) return ("still working on it! ask me again in a bit", conversation);
            await Task.Delay(1000);
            reply = await Call("get_fo_reply", new { conversationId = conversation });
        }
        return (Text(reply, "response") ?? Text(reply, "progress") ?? "Fo couldn't finish that one", conversation);
    }

    // Only a single, clearly fenced block is offered, and it runs only after a click on Allow.
    public static (string Said, string? Command) SplitCommand(string text)
    {
        var blocks = Regex.Matches(text, @"```(?:powershell|ps1)[ \t]*\r?\n(.*?)```", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        var said = text;
        foreach (Match block in blocks) said = said.Replace(block.Value, "");
        return (said.Trim(), blocks.Count == 1 ? blocks[0].Groups[1].Value.Trim() : null);
    }
}

public static class Shell
{
    public static async Task<string> Run(string command)
    {
        var script = "$ProgressPreference='SilentlyContinue'\n[Console]::OutputEncoding=[Text.Encoding]::UTF8\n" + command;
        var start = new ProcessStartInfo("powershell.exe") { CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        foreach (var argument in new[] { "-NoProfile", "-NonInteractive", "-OutputFormat", "Text", "-EncodedCommand", Convert.ToBase64String(Encoding.Unicode.GetBytes(script)) }) start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        try { await process.WaitForExitAsync(limit.Token); }
        catch (OperationCanceledException) { process.Kill(true); return "Timed out after 2 minutes."; }
        return $"Exit code {process.ExitCode}\n{(await output + await errors).Trim()}";
    }
}
