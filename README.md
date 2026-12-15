# How to Add AI to Your .NET App Using GitHub Models & .NET Aspire

An interactive blog article and live browser playground based on Milan Jovanović's video tutorial: [**How to Add AI to Your .NET App Using GitHub Models (In Minutes!)**](https://youtu.be/CK7OObIEUOk).

👉 **[Read the Interactive Blog Article & Try the Live Demo](./index.html)** *(served as the root page when published with GitHub Pages)*

---

## What's Inside

- **`index.html`** — Self-contained interactive blog article featuring:
  - Step-by-step .NET Aspire + GitHub Models + `Microsoft.Extensions.AI` implementation guide
  - Interactive `secrets.json` generator for `Parameters:{resourceName}-gh-apikey`
  - **Try-It-Yourself Playground** to test sample or custom blog HTML, switch between `openai/gpt-4o-mini` and `xai/grok-3-mini`, reproduce the `GetResponseAsync<Category>()` structured-output behavior, and inspect simulated **HtmlAgilityPack** extraction and **.NET Aspire** distributed traces

---

## Step-by-Step Implementation Summary

1. **Add GitHub Models to .NET Aspire AppHost**
   - Install `Aspire.Hosting.GitHub.Models --prerelease`
   - Register the model with `builder.AddGitHubModel("ai-model", GitHubModel.OpenAI.Gpt4oMini)` and wire `.WithReference(aiModel)`
2. **Create & Store a GitHub Personal Access Token**
   - Generate a Fine-Grained PAT with **Models (Read-only)** (`models:read`) permission
   - Store it in AppHost User Secrets under `Parameters:ai-model-gh-apikey`
3. **Register `IChatClient` in Your API Project**
   - Install `Aspire.Azure.AI.Inference --prerelease`
   - Call `builder.AddAzureChatCompletionsClient("ai-model").AddChatClient();`
4. **Extract & Summarize Blog Content**
   - Fetch HTML via a typed `HttpClient`, extract `<article>` text with `HtmlAgilityPack`, and classify into one of 8 categories via `IChatClient.GetResponseAsync()`
5. **Strongly-Typed Enum Responses**
   - Switch to `xai/grok-3-mini` when using `chatClient.GetResponseAsync<Category>(prompt)` to map JSON structured output directly to a C# `enum`
6. **Inspect Distributed Traces**
   - View incoming HTTP requests, outgoing blog fetches, LLM prompts, completions, latency, and token usage in the .NET Aspire Dashboard

---

## Deploying to GitHub Pages

1. Create a new repository on GitHub and upload the contents of this folder (`index.html`, `README.md`, `.gitignore`, `LICENSE`).
2. Go to **Settings → Pages**.
3. Under **Build and deployment → Source**, select **Deploy from a branch**.
4. Choose **`main`** (or your default branch) and **`/ (root)`**, then click **Save**.
5. Your interactive blog article will be live at `https://<your-username>.github.io/<your-repo-name>/`.
