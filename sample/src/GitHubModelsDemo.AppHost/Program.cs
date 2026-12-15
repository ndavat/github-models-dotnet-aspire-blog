using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var blogService = builder.AddExternalService(
    "dotnet-blog",
    "https://www.milanjovanovic.tech/blog");

var api = builder.AddProject<Projects.GitHubModelsDemo_Api>("github-models-demo")
    .WithReference(blogService);

// GitHub Models was retired on July 30, 2026, so the sample runs with a deterministic offline
// IChatClient by default. Set UseGitHubModels=true (for example as an environment variable) and
// provide a GitHub token via user secrets (Parameters:ai-model-gh-apikey) or GITHUB_TOKEN to wire
// up the original Aspire GitHub Models resource. The Aspire integration is [Obsolete] as of 13.5.
if (builder.Configuration.GetValue("UseGitHubModels", false))
{
    const string modelName = "xai/grok-3-mini";

#pragma warning disable CS0618
    var aiModel = builder.AddGitHubModel("ai-model", modelName);
#pragma warning restore CS0618

    api.WithReference(aiModel);
}

builder.Build().Run();
