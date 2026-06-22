using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using ArchKata.Core.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;

namespace ArchKata.Infrastructure.LLM;

/// <summary>
/// LiteLLM proxy client implementation with retry and circuit breaker.
/// </summary>
public class LiteLLMService : ILlmService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<LiteLLMService> _logger;
    private readonly string _baseUrl;
    private readonly string _apiKey;
    private readonly string _defaultModel;
    private readonly ResiliencePipeline _resiliencePipeline;

    public LiteLLMService(
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<LiteLLMService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _baseUrl = configuration["LiteLLM:BaseUrl"] ?? "http://localhost:4000";
        _apiKey = configuration["LiteLLM:ApiKey"] ?? "sk-1234";
        _defaultModel = configuration["LiteLLM:DefaultModel"] ?? "gpt-4o-mini";

        // Configure resilience pipeline with retry and circuit breaker
        _resiliencePipeline = new ResiliencePipelineBuilder()
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                Delay = TimeSpan.FromSeconds(1),
                BackoffType = DelayBackoffType.Exponential,
                OnRetry = args =>
                {
                    _logger.LogWarning("Retry attempt {AttemptNumber} after {Duration}ms due to: {Exception}",
                        args.AttemptNumber, args.RetryDelay.TotalMilliseconds, args.Outcome.Exception?.Message);
                    return ValueTask.CompletedTask;
                }
            })
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = 0.5,
                MinimumThroughput = 10,
                SamplingDuration = TimeSpan.FromSeconds(30),
                BreakDuration = TimeSpan.FromSeconds(30),
                OnOpened = args =>
                {
                    _logger.LogError("Circuit breaker opened due to failures");
                    return ValueTask.CompletedTask;
                },
                OnClosed = args =>
                {
                    _logger.LogInformation("Circuit breaker closed, resuming normal operation");
                    return ValueTask.CompletedTask;
                }
            })
            .Build();
    }

    public async IAsyncEnumerable<string> StreamChatCompletionAsync(
        string systemPrompt,
        List<ChatMessage> messages,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var allMessages = new List<ChatMessage>
        {
            new("system", systemPrompt)
        };
        allMessages.AddRange(messages);

        var requestBody = new
        {
            model = _defaultModel,
            messages = allMessages.Select(m => new { role = m.Role, content = m.Content }).ToList(),
            stream = true
        };

        var request = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/chat/completions")
        {
            Headers = { { "Authorization", $"Bearer {_apiKey}" } },
            Content = JsonContent.Create(requestBody)
        };

        var response = await _resiliencePipeline.ExecuteAsync(
            async token => await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token),
            cancellationToken);

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        string? line;
        while ((line = await reader.ReadLineAsync(cancellationToken)) != null && !cancellationToken.IsCancellationRequested)
        {
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data: "))
                continue;

            var data = line.Substring(6).Trim();
            if (data == "[DONE]")
                break;

            string? token = null;
            try
            {
                var json = JsonDocument.Parse(data);
                var delta = json.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("delta");

                if (delta.TryGetProperty("content", out var content))
                {
                    token = content.GetString();
                }
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Failed to parse SSE chunk: {Data}", data);
            }

            if (!string.IsNullOrEmpty(token))
            {
                yield return token;
            }
        }
    }

    public async Task<string> GetChatCompletionAsync(
        string systemPrompt,
        List<ChatMessage> messages,
        CancellationToken cancellationToken = default)
    {
        var allMessages = new List<ChatMessage>
        {
            new("system", systemPrompt)
        };
        allMessages.AddRange(messages);

        var requestBody = new
        {
            model = _defaultModel,
            messages = allMessages.Select(m => new { role = m.Role, content = m.Content }).ToList(),
            stream = false
        };

        var response = await _resiliencePipeline.ExecuteAsync(
            async token =>
            {
                var request = new HttpRequestMessage(HttpMethod.Post, $"{_baseUrl}/chat/completions")
                {
                    Headers = { { "Authorization", $"Bearer {_apiKey}" } },
                    Content = JsonContent.Create(requestBody)
                };

                var httpResponse = await _httpClient.SendAsync(request, token);
                httpResponse.EnsureSuccessStatusCode();
                
                return await httpResponse.Content.ReadFromJsonAsync<LLMResponse>(cancellationToken: token);
            },
            cancellationToken);

        if (response?.Choices == null || response.Choices.Count == 0)
        {
            throw new InvalidOperationException("No response from LLM");
        }

        return response.Choices[0].Message.Content;
    }

    private class LLMResponse
    {
        public List<Choice> Choices { get; set; } = new();
    }

    private class Choice
    {
        public Message Message { get; set; } = new();
    }

    private class Message
    {
        public string Content { get; set; } = string.Empty;
    }
}
