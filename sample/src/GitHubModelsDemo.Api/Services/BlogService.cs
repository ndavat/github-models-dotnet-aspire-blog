using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace GitHubModelsDemo.Api.Services;

public sealed partial class BlogService(HttpClient httpClient, ILogger<BlogService> logger)
{
    public async Task<string> GetBlogContentAsync(string slug, CancellationToken cancellationToken = default)
    {
        var requestPath = Uri.EscapeDataString(slug);

        using var response = await httpClient.GetAsync(requestPath, cancellationToken);
        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync(cancellationToken);

        var document = new HtmlDocument();
        document.LoadHtml(html);

        // Select the <article> node and fall back to <main> for pages without one.
        var article = document.DocumentNode.SelectSingleNode("//article")
            ?? document.DocumentNode.SelectSingleNode("//main")
            ?? throw new InvalidOperationException(
                $"Could not find an <article> or <main> element at '{httpClient.BaseAddress}{requestPath}'.");

        // Strip navigation, scripts, styles, ads and other non-article markup.
        var noiseNodes = article.SelectNodes(
            ".//script|.//style|.//noscript|.//nav|.//aside|.//form|.//svg|.//iframe|.//button");

        foreach (var node in noiseNodes?.ToArray() ?? [])
        {
            node.Remove();
        }

        var text = HtmlEntity.DeEntitize(article.InnerText);
        text = WhitespaceRegex().Replace(text, " ").Trim();

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException(
                $"The article at '{httpClient.BaseAddress}{requestPath}' did not contain any readable text.");
        }

        logger.LogInformation(
            "Extracted {CharacterCount} characters from blog post '{Slug}'.",
            text.Length,
            slug);

        return text;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
