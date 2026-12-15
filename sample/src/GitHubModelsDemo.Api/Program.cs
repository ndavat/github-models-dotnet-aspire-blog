using GitHubModelsDemo.Api.Services;
using Microsoft.Extensions.AI;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Reads the "ai-model" connection string injected by the Aspire AppHost and registers
// Microsoft.Extensions.AI's IChatClient with OpenTelemetry tracing enabled.
// GitHub Models was retired on July 30, 2026. When no "ai-model" connection string is supplied
// (the default for this sample), fall back to a deterministic offline IChatClient so every
// endpoint still works end-to-end. Point the connection string at any Azure AI Inference
// compatible endpoint (for example Microsoft Foundry) to use a real model.
var useOfflineDemoClient = string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("ai-model"));

if (useOfflineDemoClient)
{
    builder.Services.AddSingleton<IChatClient>(new OfflineDemoChatClient());
}
else
{
    builder.AddAzureChatCompletionsClient("ai-model")
        .AddChatClient();
}

builder.Services.AddHttpClient<BlogService>(client =>
{
    var baseUrl = builder.Configuration["Blog:BaseUrl"] ?? "https://www.milanjovanovic.tech/blog/";
    if (!baseUrl.EndsWith('/'))
    {
        baseUrl += "/";
    }

    client.BaseAddress = new Uri(baseUrl);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("GitHubModelsDemo/1.0");
});

builder.Services.AddSingleton<BlogSummarizer>();

var app = builder.Build();

if (useOfflineDemoClient)
{
    app.Logger.LogInformation(
        "No 'ai-model' connection string configured. Using {ChatClient} for deterministic local responses.",
        nameof(OfflineDemoChatClient));
}

app.MapDefaultEndpoints();

app.MapGet("/", () => Results.Ok(new
{
    name = "GitHub Models + .NET Aspire Blog Demo",
    chatClient = useOfflineDemoClient ? nameof(OfflineDemoChatClient) : "AzureAIInferenceChatClient",
    endpoints = new[]
    {
        "GET /blog/{slug} - extract a blog post and summarize it with IChatClient.GetResponseAsync()",
        "GET /blog/{slug}/typed - classify the post with strongly-typed IChatClient.GetResponseAsync<Category>()",
        "GET /blog/{slug}/extract - extract the article text without calling the model",
        "GET /health - health check"
    }
}));

app.MapGet("/blog/{slug}", async (
    string slug,
    BlogService blogService,
    BlogSummarizer blogSummarizer,
    CancellationToken cancellationToken) =>
{
    var content = await blogService.GetBlogContentAsync(slug, cancellationToken);
    var category = await blogSummarizer.SummarizeBlogAsync(content, cancellationToken);

    return Results.Ok(new
    {
        slug,
        category,
        content = Truncate(content, 50) + "..."
    });
});

app.MapGet("/blog/{slug}/typed", async (
    string slug,
    BlogService blogService,
    BlogSummarizer blogSummarizer,
    CancellationToken cancellationToken) =>
{
    var content = await blogService.GetBlogContentAsync(slug, cancellationToken);
    var category = await blogSummarizer.ClassifyBlogAsync(content, cancellationToken);

    return Results.Ok(new
    {
        slug,
        category = category.ToString(),
        content = Truncate(content, 50) + "..."
    });
});

app.MapGet("/blog/{slug}/extract", async (
    string slug,
    BlogService blogService,
    CancellationToken cancellationToken) =>
{
    var content = await blogService.GetBlogContentAsync(slug, cancellationToken);

    return Results.Ok(new
    {
        slug,
        length = content.Length,
        preview = Truncate(content, 500)
    });
});

app.Run();

static string Truncate(string value, int maxLength) =>
    value.Length <= maxLength ? value : value[..maxLength];
