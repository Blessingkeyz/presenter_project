using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace BiblePresenter.App.Services;

/// <summary>Talks to Groq's OpenAI-compatible chat API. Beacon AI uses it for song formatting and Bible reference suggestions.</summary>
public sealed class GroqService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(60) };
    private const string Endpoint = "https://api.groq.com/openai/v1/chat/completions";
    private const string DefaultModel = "openai/gpt-oss-120b";

    /// <summary>Sends one system + user message and returns the reply text. Asks Groq for a JSON object when <paramref name="jsonMode"/> is true.</summary>
    public async Task<string> CompleteAsync(string apiKey, string systemPrompt, string userPrompt, bool jsonMode = true, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
            throw new GroqException("No Groq API key is set. Open Settings and paste your Groq API key in the Beacon AI section.");

        var payload = new Dictionary<string, object?>
        {
            ["model"] = DefaultModel,
            ["temperature"] = 0.2,
            ["messages"] = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };
        if (jsonMode)
            payload["response_format"] = new { type = "json_object" };

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        HttpResponseMessage response;
        try
        {
            response = await Http.SendAsync(request, ct);
        }
        catch (HttpRequestException)
        {
            throw new GroqException("Could not reach Groq. Check your internet connection and try again.");
        }
        catch (TaskCanceledException)
        {
            throw new GroqException("Groq did not answer in time. Try again.");
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode)
            {
                var status = (int)response.StatusCode;
                var message = ReadErrorMessage(body);
                if (status == 401)
                    throw new GroqException("Groq rejected the API key. Check the key in Settings.");
                if (status == 429)
                    throw new GroqException("Groq's free limit is reached for now. Wait a minute and try again.");
                if (status == 400 && message.Contains("model", StringComparison.OrdinalIgnoreCase))
                    throw new GroqException($"The Groq model \"{DefaultModel}\" is not available right now: {message}");
                throw new GroqException($"Groq error ({status}): {message}");
            }

            try
            {
                using var doc = JsonDocument.Parse(body);
                var content = doc.RootElement.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString();
                if (string.IsNullOrWhiteSpace(content))
                    throw new GroqException("Groq returned an empty answer. Try again.");
                return content;
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or IndexOutOfRangeException)
            {
                throw new GroqException("Groq's answer could not be read. Try again.");
            }
        }
    }

    /// <summary>Short call used by the Settings Test button to check that the key works.</summary>
    public Task<string> TestKeyAsync(string apiKey, CancellationToken ct = default)
        => CompleteAsync(apiKey, "Reply with JSON only: {\"ok\":true}", "Test", jsonMode: true, ct);

    /// <summary>Pulls the JSON object out of a reply, even if the model wrapped it in code fences or added words around it.</summary>
    public static string ExtractJson(string content)
    {
        var start = content.IndexOf('{');
        var end = content.LastIndexOf('}');
        if (start < 0 || end <= start)
            throw new JsonException("Reply did not contain a JSON object.");
        return content[start..(end + 1)];
    }

    private static string ReadErrorMessage(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var error) &&
                error.TryGetProperty("message", out var message) &&
                message.GetString() is { Length: > 0 } text)
                return text;
        }
        catch (JsonException)
        {
        }

        return body.Length > 200 ? body[..200] : body;
    }
}

public sealed class GroqException : Exception
{
    public GroqException(string message) : base(message)
    {
    }
}
