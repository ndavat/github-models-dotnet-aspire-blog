using GitHubModelsDemo.Api.Models;
using Microsoft.Extensions.AI;

namespace GitHubModelsDemo.Api.Services;

public sealed class BlogSummarizer(IChatClient chatClient, ILogger<BlogSummarizer> logger)
{
    private const int MaxContentLength = 12_000;

    private static readonly string[] CategoryNames = Enum.GetNames<Category>();

    /// <summary>
    /// Uses a plain text completion and maps the model's reply to a known category name.
    /// </summary>
    public async Task<string> SummarizeBlogAsync(string blogContent, CancellationToken cancellationToken = default)
    {
        var prompt = BuildPrompt(blogContent);

        var response = await chatClient.GetResponseAsync(prompt, cancellationToken: cancellationToken);
        var reply = response.Text;

        if (string.IsNullOrWhiteSpace(reply))
        {
            logger.LogWarning("The model returned an empty response. Falling back to '{Category}'.", Category.General);
            return nameof(Category.General);
        }

        foreach (var category in CategoryNames)
        {
            if (reply.Contains(category, StringComparison.OrdinalIgnoreCase))
            {
                return category;
            }
        }

        logger.LogWarning("Could not map model reply '{Reply}' to a category. Falling back to '{Category}'.", reply, Category.General);
        return nameof(Category.General);
    }

    /// <summary>
    /// Uses Microsoft.Extensions.AI structured output to map the model's JSON reply directly to <see cref="Category"/>.
    /// Requires a model that supports JSON schema structured output (for example xai/grok-3-mini on GitHub Models).
    /// </summary>
    public async Task<Category> ClassifyBlogAsync(string blogContent, CancellationToken cancellationToken = default)
    {
        var prompt = BuildPrompt(blogContent);

        var response = await chatClient.GetResponseAsync<Category>(prompt, cancellationToken: cancellationToken);

        return response.TryGetResult(out var category) ? category : Category.General;
    }

    private static string BuildPrompt(string blogContent)
    {
        var content = blogContent.Length <= MaxContentLength
            ? blogContent
            : blogContent[..MaxContentLength];

        return $"""
            You are a blog content assistant. Summarize the following blog post as one of the following categories:
            Technology, Business, Programming, Architecture, DevOps, Cloud, Security, General.
            Only those eight values are allowed. Be as concise as possible.
            I want a 1-word response with one of these options:
            Technology, Business, Programming, Architecture, DevOps, Cloud, Security, General.
            The blog content is:
            {content}
            """;
    }
}
