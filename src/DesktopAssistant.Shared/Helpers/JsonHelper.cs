using System.Text.Json;
using System.Text.RegularExpressions;

namespace DesktopAssistant.Shared.Helpers;

/// <summary>
/// Utilities for JSON parsing and repair of malformed AI responses.
/// </summary>
public static partial class JsonHelper
{
    private static readonly JsonSerializerOptions LenientOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    /// <summary>
    /// Attempts to deserialize JSON, with fallback repair strategies.
    /// </summary>
    public static Result<T> SafeDeserialize<T>(string json) where T : class
    {
        if (string.IsNullOrWhiteSpace(json))
            return Result<T>.Failure("La respuesta JSON está vacía.");

        // Strategy 1: Direct deserialization
        try
        {
            var result = JsonSerializer.Deserialize<T>(json, LenientOptions);
            if (result is not null)
                return Result<T>.Success(result);
        }
        catch { /* try next strategy */ }

        // Strategy 2: Extract JSON from markdown code fences
        var extracted = ExtractJsonFromMarkdown(json);
        if (extracted is not null)
        {
            try
            {
                var result = JsonSerializer.Deserialize<T>(extracted, LenientOptions);
                if (result is not null)
                    return Result<T>.Success(result);
            }
            catch { /* try next strategy */ }
        }

        // Strategy 3: Find first { ... } block
        var braceBlock = ExtractFirstJsonObject(json);
        if (braceBlock is not null)
        {
            try
            {
                var result = JsonSerializer.Deserialize<T>(braceBlock, LenientOptions);
                if (result is not null)
                    return Result<T>.Success(result);
            }
            catch { /* try next strategy */ }
        }

        // Strategy 4: Attempt bracket balancing repair
        var repaired = RepairBrackets(braceBlock ?? json);
        try
        {
            var result = JsonSerializer.Deserialize<T>(repaired, LenientOptions);
            if (result is not null)
                return Result<T>.Success(result);
        }
        catch (Exception ex)
        {
            return Result<T>.Failure($"No se pudo parsear el JSON tras intentar reparación: {ex.Message}", ex);
        }

        return Result<T>.Failure("Todas las estrategias de parseo JSON fallaron.");
    }

    /// <summary>
    /// Serializes an object to indented JSON.
    /// </summary>
    public static string Serialize<T>(T obj)
    {
        return JsonSerializer.Serialize(obj, new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        });
    }

    private static string? ExtractJsonFromMarkdown(string text)
    {
        var match = JsonCodeFenceRegex().Match(text);
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    private static string? ExtractFirstJsonObject(string text)
    {
        int start = text.IndexOf('{');
        if (start < 0) return null;

        int depth = 0;
        bool inString = false;
        bool escaped = false;

        for (int i = start; i < text.Length; i++)
        {
            char c = text[i];

            if (escaped) { escaped = false; continue; }
            if (c == '\\' && inString) { escaped = true; continue; }
            if (c == '"') { inString = !inString; continue; }
            if (inString) continue;

            if (c == '{') depth++;
            else if (c == '}')
            {
                depth--;
                if (depth == 0)
                    return text[start..(i + 1)];
            }
        }

        // Return partial even if unbalanced for repair attempt
        return text[start..];
    }

    private static string RepairBrackets(string json)
    {
        int openBraces = 0, closeBraces = 0;
        int openBrackets = 0, closeBrackets = 0;
        bool inString = false;
        bool escaped = false;

        foreach (char c in json)
        {
            if (escaped) { escaped = false; continue; }
            if (c == '\\' && inString) { escaped = true; continue; }
            if (c == '"') { inString = !inString; continue; }
            if (inString) continue;

            switch (c)
            {
                case '{': openBraces++; break;
                case '}': closeBraces++; break;
                case '[': openBrackets++; break;
                case ']': closeBrackets++; break;
            }
        }

        var result = json;
        while (closeBrackets < openBrackets) { result += "]"; closeBrackets++; }
        while (closeBraces < openBraces) { result += "}"; closeBraces++; }

        return result;
    }

    [GeneratedRegex(@"```(?:json)?\s*\n?([\s\S]*?)\n?```", RegexOptions.Compiled)]
    private static partial Regex JsonCodeFenceRegex();
}
