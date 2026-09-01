using System.Net.Http.Json;
using System.Text.Json;
using DesktopAssistant.Core.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DesktopAssistant.AI;

/// <summary>
/// HTTP client for the OpenRouter API with retry logic, timeouts, and error handling.
/// </summary>
public sealed class OpenRouterClient
{
    private readonly HttpClient _httpClient;
    private readonly AiSettings _settings;
    private readonly ILogger<OpenRouterClient> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public OpenRouterClient(HttpClient httpClient, IOptions<AiSettings> settings, ILogger<OpenRouterClient> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;

        _httpClient.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);
        _httpClient.DefaultRequestHeaders.Add("HTTP-Referer", "https://mireos.app");
        _httpClient.DefaultRequestHeaders.Add("X-Title", "Mireos Desktop Assistant");
    }

    /// <summary>
    /// Sends a chat completion request with exponential backoff retry.
    /// </summary>
    public async Task<string> SendChatCompletionAsync(
        List<OpenRouterMessage> messages,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            throw new InvalidOperationException(
                "OpenRouter no está configurado. Define la variable de entorno MIREOS_OPENROUTER_API_KEY y reinicia Mireos.");
        }

        if (!Uri.TryCreate(_settings.Endpoint, UriKind.Absolute, out var endpoint) ||
            endpoint.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException("El endpoint de OpenRouter debe ser una URL HTTPS válida.");
        }

        var request = new OpenRouterRequest
        {
            Model = _settings.Model,
            Messages = messages,
            Temperature = _settings.Temperature,
            MaxTokens = 2048,
            ResponseFormat = new OpenRouterResponseFormat { Type = "json_object" }
        };

        Exception? lastException = null;

        for (int attempt = 0; attempt <= _settings.MaxRetries; attempt++)
        {
            try
            {
                if (attempt > 0)
                {
                    var delay = TimeSpan.FromMilliseconds(Math.Pow(2, attempt) * 500);
                    _logger.LogInformation("Reintento {Attempt}/{Max} tras esperar {Delay}ms",
                        attempt, _settings.MaxRetries, delay.TotalMilliseconds);
                    await Task.Delay(delay, cancellationToken);
                }

                using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpoint)
                {
                    Content = JsonContent.Create(request, options: JsonOptions)
                };
                httpRequest.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _settings.ApiKey);

                using var httpResponse = await _httpClient.SendAsync(httpRequest, cancellationToken);

                var responseContent = await httpResponse.Content.ReadAsStringAsync(cancellationToken);

                if (!httpResponse.IsSuccessStatusCode)
                {
                    _logger.LogWarning("OpenRouter respondió con error HTTP {StatusCode}: {Body}",
                        (int)httpResponse.StatusCode, responseContent.Length > 200 ? responseContent[..200] : responseContent);

                    if ((int)httpResponse.StatusCode >= 500 || (int)httpResponse.StatusCode == 429)
                    {
                        lastException = new HttpRequestException($"HTTP {httpResponse.StatusCode}");
                        continue; // retry on server errors and rate limiting
                    }

                    var truncatedBody = responseContent.Length > 200 ? responseContent[..200] : responseContent;
                    throw new HttpRequestException(
                        $"OpenRouter error {httpResponse.StatusCode}: {truncatedBody}");
                }

                var apiResponse = JsonSerializer.Deserialize<OpenRouterResponse>(responseContent, JsonOptions);

                if (apiResponse?.Error is not null)
                {
                    throw new InvalidOperationException(
                        $"OpenRouter API error {apiResponse.Error.Code}: {apiResponse.Error.Message}");
                }

                var content = apiResponse?.Choices?.FirstOrDefault()?.Message?.Content;

                if (string.IsNullOrWhiteSpace(content))
                {
                    _logger.LogWarning("OpenRouter devolvió respuesta vacía");
                    throw new InvalidOperationException("La IA devolvió una respuesta vacía.");
                }

                if (apiResponse?.Usage is not null)
                {
                    _logger.LogDebug("Tokens usados: prompt={Prompt}, completion={Completion}, total={Total}",
                        apiResponse.Usage.PromptTokens, apiResponse.Usage.CompletionTokens, apiResponse.Usage.TotalTokens);
                }

                return content;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex) when (attempt < _settings.MaxRetries)
            {
                lastException = ex;
                _logger.LogWarning(ex, "Error en intento {Attempt} de llamada a OpenRouter", attempt + 1);
            }
        }

        throw new InvalidOperationException(
            $"Fallo tras {_settings.MaxRetries + 1} intentos de contactar con OpenRouter.",
            lastException);
    }
}
