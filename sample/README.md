# GitHub Models + .NET Aspire Blog Demo

A working .NET 10 / .NET Aspire sample based on the interactive blog article in the repository root.

> **Important — GitHub Models retirement**
>
> GitHub Models was fully retired on July 30, 2026. The `models.github.ai` inference endpoint now answers every request with HTTP 200, `Content-Type: text/plain`, and a two-byte body `OK` — even with a valid personal access token. The `Aspire.Hosting.GitHub.Models` integration is also marked deprecated/obsolete as of Aspire 13.5.
>
> To keep this sample runnable out of the box, the API defaults to a deterministic offline `IChatClient` (`OfflineDemoChatClient`). The original GitHub Models wiring from the blog is still included and can be enabled with the `UseGitHubModels` setting described below.

## Solution layout

| Project | Purpose |
| --- | --- |
| `src/GitHubModelsDemo.AppHost` | .NET Aspire AppHost. Models the external blog service, wires the API project, and optionally adds the GitHub Models resource from the blog. |
| `src/GitHubModelsDemo.Api` | Minimal API with `BlogService` (typed `HttpClient` + **HtmlAgilityPack** `<article>` extraction), `BlogSummarizer` (`IChatClient.GetResponseAsync()` and structured `GetResponseAsync<Category>()`), and `OfflineDemoChatClient`. |
| `src/GitHubModelsDemo.ServiceDefaults` | Shared defaults: OpenTelemetry tracing/metrics/logging, health checks, service discovery, and HTTP resilience. |

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- No API key is needed for the default offline demo mode.

## Run with the Aspire AppHost

```bash
cd sample
dotnet run --project src/GitHubModelsDemo.AppHost
```

The Aspire dashboard starts at <http://localhost:15000> (the console prints a login URL). The `github-models-demo` resource row shows the API's URL.

### API endpoints

| Endpoint | Description |
| --- | --- |
| `GET /blog/{slug}` | Fetches `{Blog:BaseUrl}{slug}` (default `https://blog.cloudflare.com/{slug}`), extracts the `<article>` text with HtmlAgilityPack, and categorizes it with string-based `IChatClient.GetResponseAsync()`. |
| `GET /blog/{slug}/typed` | Uses strongly-typed `IChatClient.GetResponseAsync<Category>()` structured output. |
| `GET /blog/{slug}/extract` | Returns the extracted article length and a preview without calling the chat client. |
| `GET /health` | Aspire health check endpoint (includes the registered inference client health check when configured). |
| `GET /alive` | Aspire liveness endpoint. |

Example:

```bash
curl http://localhost:<api-port>/blog/programmable-flow-protection-ga
```

```json
{
  "slug": "programmable-flow-protection-ga",
  "category": "Security",
  "content": "UDPDeveloperseBPFMagic TransitUDPDecember 14, 2026..."
}
```

The default blog is the **Cloudflare Blog** (`https://blog.cloudflare.com/`). To target a different blog, change `Blog:BaseUrl` in `src/GitHubModelsDemo.Api/appsettings.json` (and the matching `AddExternalService("blog", ...)` URL in the AppHost for the dashboard's external service link). Any site whose post pages contain an `<article>` element works with the extractor.

You can also run the API standalone (defaults to <http://localhost:5080>):

```bash
cd sample
dotnet run --project src/GitHubModelsDemo.Api
```

### Offline demo chat client

When no `ai-model` connection string is configured, the API registers `OfflineDemoChatClient`:

- It implements `IChatClient` and scores the extracted blog text against keyword rules for the eight `Category` values.
- For text completions it replies with a single category name.
- For structured output requests (`GetResponseAsync<Category>()`) it replies with JSON (`{"data":"Architecture"}`) — the object wrapper Microsoft.Extensions.AI expects for non-object types such as enums — so the typed pipeline is exercised end-to-end without a network model call.

## Optional: original GitHub Models wiring from the blog

The AppHost still contains the tutorial's `AddGitHubModel("ai-model", "xai/grok-3-mini")` wiring (using Grok 3 Mini because it supports the structured JSON output required by `GetResponseAsync<Category>()`; `openai/gpt-4o-mini` fails on that call in the original tutorial). It is only enabled when `UseGitHubModels=true`.

1. Provide a GitHub token via User Secrets or the `GITHUB_TOKEN` environment variable:

   ```bash
   cd src/GitHubModelsDemo.AppHost
   dotnet user-secrets set "Parameters:ai-model-gh-apikey" "github_pat_YOUR_TOKEN"
   ```

   Or set `GITHUB_TOKEN` in your environment. The token needs the fine-grained **Models (read-only)** permission (`models:read`).

2. Run the AppHost with the flag enabled. This also adds a reference from the API to the `ai-model` resource, which injects the `ai-model` connection string (`Endpoint=...;Key=...;Model=...`):

   ```powershell
   $env:UseGitHubModels = "true"
   dotnet run --project src/GitHubModelsDemo.AppHost
   ```

   ```bash
   UseGitHubModels=true dotnet run --project src/GitHubModelsDemo.AppHost
   ```

> **Note:** Because GitHub Models is retired, chat requests to the original endpoint currently fail (GitHub returns `OK` as `text/plain`, which the Azure AI Inference SDK cannot deserialize as JSON). The code is retained to match the blog walkthrough and to show how the Aspire wiring works.

### Using a real model today

Any Azure AI Inference-compatible endpoint can be used by supplying a connection string instead of the AppHost resource, for example:

```bash
ConnectionStrings__ai-model="Endpoint=https://<your-resource>/;Key=<key>;Model=<deployment>" \
  dotnet run --project src/GitHubModelsDemo.Api
```

For Microsoft Foundry / GitHub Copilot / other OpenAI-compatible providers, replace the `AddAzureChatCompletionsClient(...).AddChatClient()` registration in `src/GitHubModelsDemo.Api/Program.cs` with the matching `IChatClient` registration; the rest of the app only depends on `IChatClient`.

## Mapping to the blog steps

1. **Add GitHub Models to AppHost** — `Aspire.Hosting.GitHub.Models` 13.5.4 in `GitHubModelsDemo.AppHost.csproj`; `builder.AddGitHubModel(...)` + `.WithReference(aiModel)` in `Program.cs` (opt-in via `UseGitHubModels=true`). Note that the catalog member in current packages is `GitHubModel.OpenAI.OpenAIGpt4oMini` rather than the blog's older `Gpt4oMini` name.
2. **Create & store the API key** — stored under `Parameters:ai-model-gh-apikey` in AppHost User Secrets (or `GITHUB_TOKEN`),
3. **Register the chat client** — `Aspire.Azure.AI.Inference` 13.6.5-preview + `AddAzureChatCompletionsClient("ai-model").AddChatClient()` in the API.
4. **Extract & summarize** — `BlogService` uses HtmlAgilityPack to select `//article` (with `//main` fallback) and strip scripts/navigation/forms; `BlogSummarizer` prompts the model for one of the eight categories.
5. **Strongly-typed enum responses** — `GetResponseAsync<Category>(prompt)` + `TryGetResult(out var category)`; model switched to `xai/grok-3-mini` for JSON schema structured output support.
6. **Distributed traces** — OpenTelemetry via ServiceDefaults; incoming requests, outgoing blog `HttpClient` calls, and chat client spans appear in the Aspire Dashboard.

## Troubleshooting

- **AppHost cannot find a development certificate** — the sample uses the HTTP launch profile with `ASPIRE_ALLOW_UNSECURED_TRANSPORT=true`, which is intended for local development only.
- **Chat endpoint returns a `JsonReaderException` starting with `'O'`** — the endpoint is returning `OK` plain text. That is the retired GitHub Models gateway response; use the default offline mode or a live provider.
