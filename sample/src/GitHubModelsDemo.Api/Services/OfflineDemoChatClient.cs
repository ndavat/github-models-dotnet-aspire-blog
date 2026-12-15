using System.Runtime.CompilerServices;
using System.Text.Json;
using GitHubModelsDemo.Api.Models;
using Microsoft.Extensions.AI;

namespace GitHubModelsDemo.Api.Services;

/// <summary>
/// Deterministic, offline <see cref="IChatClient"/> used when no model connection string is configured.
/// It keeps the sample runnable end-to-end locally even though GitHub Models was retired on July 30, 2026.
/// </summary>
public sealed class OfflineDemoChatClient : IChatClient
{
    private static readonly (Category Category, string[] Keywords)[] Rules =
    [
        (Category.Architecture,
            ["architecture", "vertical slice", "layered", "module boundar", "bounded context", "monolith", "microservice"]),
        (Category.DevOps,
            ["docker", "kubernetes", "ci/cd", "pipeline", "deploy", "devops", "terraform", "github actions", "vps"]),
        (Category.Cloud,
            ["azure", "aws", "cloud", "serverless", "container"]),
        (Category.Security,
            ["security", "authentication", "authorization", "oauth", "jwt", "encrypt", "vulnerab", "ddos", "firewall", "attack", "bot", "mitigation"]),
        (Category.Business,
            ["business", "startup", "revenue", "pricing", "market", "customer", "sales"]),
        (Category.Programming,
            ["c#", "csharp", ".net", "dotnet", "ef core", "entity framework", "programming", "api", "typescript", "javascript"]),
        (Category.Technology,
            ["artificial intelligence", "ai", "llm", "machine learning", "agent", "github models", "openai"])
    ];

    public Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var prompt = string.Join("\n", messages.Select(message => message.Text));
        var category = Classify(prompt);

        // Structured-output callers (GetResponseAsync<Category>) ask for JSON. Microsoft.Extensions.AI
        // wraps non-object types such as enums in a "data" property when using JSON schema output.
        var wantsJson = options?.ResponseFormat is not null;
        var reply = wantsJson
            ? JsonSerializer.Serialize(new { data = category.ToString() })
            : category.ToString();

        var response = new ChatResponse(new ChatMessage(ChatRole.Assistant, reply))
        {
            ModelId = nameof(OfflineDemoChatClient),
            FinishReason = ChatFinishReason.Stop
        };

        return Task.FromResult(response);
    }

    public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var response = await GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);

        yield return new ChatResponseUpdate(ChatRole.Assistant, response.Text)
        {
            ModelId = response.ModelId,
            FinishReason = ChatFinishReason.Stop
        };
    }

    public object? GetService(Type serviceType, object? serviceKey = null)
    {
        ArgumentNullException.ThrowIfNull(serviceType);

        return serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;
    }

    public void Dispose()
    {
    }

    internal static Category Classify(string prompt)
    {
        // Ignore the instruction preamble in the summarizer prompt and score only the blog content.
        const string contentMarker = "The blog content is:";
        var markerIndex = prompt.IndexOf(contentMarker, StringComparison.Ordinal);
        var content = markerIndex >= 0
            ? prompt[(markerIndex + contentMarker.Length)..]
            : prompt;

        var bestCategory = Category.General;
        var bestScore = 0;

        foreach (var (category, keywords) in Rules)
        {
            var score = keywords.Sum(keyword => CountOccurrences(content, keyword));
            if (score > bestScore)
            {
                bestCategory = category;
                bestScore = score;
            }
        }

        return bestCategory;
    }

    private static int CountOccurrences(string text, string keyword)
    {
        var count = 0;
        var index = 0;

        while ((index = text.IndexOf(keyword, index, StringComparison.OrdinalIgnoreCase)) >= 0)
        {
            var end = index + keyword.Length;
            var startsAtWordBoundary = index == 0 || !char.IsLetterOrDigit(text[index - 1]);
            var endsAtWordBoundary = end >= text.Length || !char.IsLetterOrDigit(text[end]);

            if (startsAtWordBoundary && endsAtWordBoundary)
            {
                count++;
            }

            index = end;
        }

        return count;
    }
}
