using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace joi_gtk.Services;

/// <summary>
/// Emulator-only experiment one. It captures the desktop containing Stella and asks a
/// local Ollama vision model for a constrained text action. It deliberately has no
/// dependency on AtariAdventureSession or serial/Nano code.
/// </summary>
public static class AtariStellaPolicyTrial
{
    const string ActionPrompt = "You are observing one screenshot of the Atari 2600 game Adventure in Stella. " +
        "Suggest one conservative next joystick action. Do not claim an action was executed. " +
        "Return JSON only: {\"action\":\"NONE|UP|DOWN|LEFT|RIGHT|FIRE\",\"duration_ms\":0-250,\"reason\":\"short observation\"}. " +
        "Use NONE when uncertain.";

    public static void Run(string model, int decisions)
    {
        if (string.IsNullOrWhiteSpace(model)) throw new ArgumentException("Specify a local Ollama vision model, for example llava.", nameof(model));
        if (decisions < 1 || decisions > 60) throw new ArgumentOutOfRangeException(nameof(decisions), "Decision count must be between 1 and 60.");
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DISPLAY")) &&
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY")))
            throw new InvalidOperationException("Run this Stella trial from the graphical desktop session that is displaying Stella.");

        string directory = Path.Combine(AppContext.BaseDirectory, "logs", "atari-stella-trial", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(directory);
        using StreamWriter log = new(Path.Combine(directory, "trial.jsonl"), append: false, Encoding.UTF8) { AutoFlush = true };
        Write(log, "trial-start", new { model, decisions, actuator = "disabled", source = "Stella desktop screenshot" });
        Console.WriteLine($"ATARI_STELLA_TRIAL status=started model={model} decisions={decisions} relay=disabled log={directory}");

        using HttpClient client = new() { Timeout = TimeSpan.FromSeconds(45) };
        for (int index = 1; index <= decisions; index++)
        {
            string screenshot = Path.Combine(directory, $"screen-{index:D3}.jpg");
            CaptureDesktop(screenshot);
            string response = AskLocalModel(client, model, screenshot).GetAwaiter().GetResult();
            AtariTextAction action = ParseAction(response);
            Write(log, "proposed-action", new { decision = index, action.Action, action.DurationMilliseconds, action.Reason, rawResponse = response, relay = "disabled" });
            Console.WriteLine($"ATARI_STELLA_TRIAL decision={index} action={action.Action} duration_ms={action.DurationMilliseconds} relay=disabled reason={action.Reason}");
        }
        Write(log, "trial-stop", new { actuator = "disabled" });
        Console.WriteLine("ATARI_STELLA_TRIAL status=complete relay=disabled");
    }

    internal static AtariTextAction ParseAction(string response)
    {
        if (string.IsNullOrWhiteSpace(response)) return AtariTextAction.None("empty model response");
        int start = response.IndexOf('{'), end = response.LastIndexOf('}');
        if (start < 0 || end <= start) return AtariTextAction.None("model response was not JSON");
        try
        {
            using JsonDocument document = JsonDocument.Parse(response[start..(end + 1)]);
            JsonElement root = document.RootElement;
            string action = root.TryGetProperty("action", out JsonElement name) ? name.GetString()?.Trim().ToUpperInvariant() : null;
            string reason = root.TryGetProperty("reason", out JsonElement explanation) ? explanation.GetString()?.Trim() : "no reason supplied";
            int duration = root.TryGetProperty("duration_ms", out JsonElement milliseconds) && milliseconds.TryGetInt32(out int parsed) ? parsed : 0;
            if (action is not ("NONE" or "UP" or "DOWN" or "LEFT" or "RIGHT" or "FIRE")) return AtariTextAction.None("invalid action from model");
            if (duration < 0 || duration > 250) return AtariTextAction.None("invalid duration from model");
            if (action == "NONE") duration = 0;
            return new AtariTextAction(action, duration, reason ?? "no reason supplied");
        }
        catch (JsonException) { return AtariTextAction.None("invalid JSON from model"); }
    }

    static void CaptureDesktop(string path)
    {
        bool wayland = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"));
        using Process process = new() { StartInfo = new ProcessStartInfo { FileName = wayland ? "spectacle" : "import", RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true } };
        if (wayland)
        {
            // KDE Spectacle uses the Wayland screenshot portal; ImageMagick import cannot.
            process.StartInfo.ArgumentList.Add("--background"); process.StartInfo.ArgumentList.Add("--nonotify"); process.StartInfo.ArgumentList.Add("--fullscreen"); process.StartInfo.ArgumentList.Add("--output"); process.StartInfo.ArgumentList.Add(path);
        }
        else
        {
            process.StartInfo.ArgumentList.Add("-window"); process.StartInfo.ArgumentList.Add("root"); process.StartInfo.ArgumentList.Add("-quality"); process.StartInfo.ArgumentList.Add("85"); process.StartInfo.ArgumentList.Add(path);
        }
        if (!process.Start()) throw new InvalidOperationException($"Could not start {(wayland ? "Spectacle" : "ImageMagick")} screen capture.");
        string error = process.StandardError.ReadToEnd();
        if (!process.WaitForExit(15000) || process.ExitCode != 0 || !File.Exists(path)) throw new InvalidOperationException($"Stella screenshot capture failed using {(wayland ? "Spectacle/Wayland" : "ImageMagick/X11")}: {error.Trim()}");
    }

    static async Task<string> AskLocalModel(HttpClient client, string model, string screenshot)
    {
        string image = Convert.ToBase64String(await File.ReadAllBytesAsync(screenshot));
        string body = JsonSerializer.Serialize(new { model, prompt = ActionPrompt, images = new[] { image }, stream = false, format = "json", options = new { temperature = 0 } });
        using HttpResponseMessage response = await client.PostAsync("http://127.0.0.1:11434/api/generate", new StringContent(body, Encoding.UTF8, "application/json"));
        string result = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Local Ollama request failed: {(int)response.StatusCode} {result}");
        using JsonDocument document = JsonDocument.Parse(result);
        return document.RootElement.TryGetProperty("response", out JsonElement text) ? text.GetString() ?? string.Empty : string.Empty;
    }

    static void Write(StreamWriter log, string type, object payload) => log.WriteLine(JsonSerializer.Serialize(new { timestampUtc = DateTime.UtcNow, monotonicMilliseconds = Environment.TickCount64, type, payload }));
}

public sealed record AtariTextAction(string Action, int DurationMilliseconds, string Reason)
{
    public static AtariTextAction None(string reason) => new("NONE", 0, reason);
}
