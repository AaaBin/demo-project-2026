namespace ArchKata.Core.Interfaces;

/// <summary>
/// Service interface for LLM (Large Language Model) operations.
/// </summary>
public interface ILlmService
{
    /// <summary>
    /// Stream a chat completion response.
    /// </summary>
    /// <param name="systemPrompt">System prompt for the LLM</param>
    /// <param name="messages">Conversation history</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>Async enumerable of response chunks</returns>
    IAsyncEnumerable<string> StreamChatCompletionAsync(
        string systemPrompt,
        List<ChatMessage> messages,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Get a non-streaming chat completion response.
    /// </summary>
    Task<string> GetChatCompletionAsync(
        string systemPrompt,
        List<ChatMessage> messages,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents a chat message.
/// </summary>
public record ChatMessage(string Role, string Content);
