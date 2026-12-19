using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RP.Rag.Application.Agents;
using RP.Rag.Application.Conversations;
using RP.Rag.Application.Guardrails;
using RP.Rag.Application.Tracing;
using RP.Rag.Infrastructure.Agents;
using RP.Rag.Infrastructure.Agents.Providers.OpenAiCompatible;
using RP.Rag.Infrastructure.Ask;
using RP.Rag.Infrastructure.Conversations;
using RP.Rag.Infrastructure.Data;
using RP.Rag.Infrastructure.DeepSeeks;
using RP.Rag.Infrastructure.Layas;
using RP.Rag.Infrastructure.Ollama;
using RP.Rag.Infrastructure.Search;
using RP.Rag.Infrastructure.SeedData;
using RP.Rag.Infrastructure.Shopping;
using RP.Rag.Infrastructure.Tracing;
using RP.Rag.Application.Shopping;
using RP.RAG.Application.Ask;
using RP.RAG.Application.Catalog;
using RP.RAG.Application.Embeddings;
using RP.RAG.Application.Search;
using RP.RAG.Infrastructure.Ask;
using RP.RAG.Infrastructure.Catalog;
using RP.RAG.Infrastructure.Data.Interceptors;
using RP.RAG.Infrastructure.Elastic;
using RP.RAG.Infrastructure.Embeddings;
using RP.RAG.Infrastructure.Search;

namespace RP.RAG.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is not configured.");

        services.AddSingleton<ProductSyncInterceptor>();

        services.AddDbContextFactory<RpRagDbContext>((sp, options) =>
        {
            options.AddInterceptors(sp.GetRequiredService<ProductSyncInterceptor>());

            options.UseNpgsql(
                connectionString,
                npgsql =>
                {
                    npgsql.UseVector();
                    npgsql.MigrationsAssembly(typeof(RpRagDbContext).Assembly.FullName);
                });
        });

        services.AddScoped<RpRagDbContext>(sp =>
            sp.GetRequiredService<IDbContextFactory<RpRagDbContext>>().CreateDbContext());

        services.AddOptions<ElasticsearchOptions>()
            .BindConfiguration(ElasticsearchOptions.SectionName)
            .ValidateOnStart();

        services.AddSingleton<ElasticsearchClientFactory>();
        services.AddSingleton<ProductIndex>();

        services.AddScoped<ProductElasticIndexer>();
        services.AddScoped<ILexicalSearch, LexicalSearchService>();
        services.AddScoped<ISemanticSearch, SemanticSearchService>();
        services.AddScoped<IHybridSearch, HybridSearchService>();
        services.AddScoped<IProductCatalogService, ProductCatalogService>();
        services.AddScoped<IShoppingService, ShoppingService>();
        services.AddScoped<IAgentToolExecutor, ShoppingAgentToolExecutor>();

        // Laya input guardrail only
        services.AddOptions<LayaOptions>()
            .BindConfiguration(LayaOptions.SectionName)
            .Validate(o => Uri.TryCreate(o.Url, UriKind.Absolute, out _), "Laya:Url must be an absolute URL.")
            .Validate(o => o.RequestTimeoutSeconds > 0, "Laya:RequestTimeoutSeconds must be positive.")
            .Validate(o => o.JailbreakThreshold is >= 0 and <= 1, "Laya:JailbreakThreshold must be between 0 and 1.")
            .Validate(o => o.PromptInjectionThreshold is >= 0 and <= 1, "Laya:PromptInjectionThreshold must be between 0 and 1.")
            .Validate(o => o.OutOfScopeThreshold is >= 0 and <= 1, "Laya:OutOfScopeThreshold must be between 0 and 1.")
            .Validate(o => o.PolicyViolationThreshold is >= 0 and <= 1, "Laya:PolicyViolationThreshold must be between 0 and 1.")
            .Validate(o => o.JailbreakWeight > 0, "Laya:JailbreakWeight must be positive.")
            .Validate(o => o.PromptInjectionWeight > 0, "Laya:PromptInjectionWeight must be positive.")
            .Validate(o => o.OutOfScopeWeight > 0, "Laya:OutOfScopeWeight must be positive.")
            .Validate(o => o.PolicyViolationWeight > 0, "Laya:PolicyViolationWeight must be positive.")
            .ValidateOnStart();

        services.AddHttpClient(ServiceKeys.Laya, (sp, http) =>
        {
            var opts = sp.GetRequiredService<IOptions<LayaOptions>>().Value;

            http.BaseAddress = new Uri(opts.Url.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(opts.RequestTimeoutSeconds);

            if (!string.IsNullOrWhiteSpace(opts.ApiKey))
            {
                http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", opts.ApiKey);
            }
        });

        services.AddScoped<IPromptGuardrail, LayaPromptGuardrail>();




        services.AddSingleton<CategoryTokenIndexCache>();
        services.AddScoped<CategoryTokenIndexBuilder>();
        services.AddHostedService<CategoryTokenIndexWarmupService>();
        services.AddHostedService<ConversationDistillationWorker>();

        // Ollama
        services.AddOptions<OllamaOptions>()
            .BindConfiguration(OllamaOptions.SectionName)
            .ValidateOnStart();

        services.AddHttpClient(ServiceKeys.Ollama, (sp, http) =>
        {
            var opts = sp.GetRequiredService<IOptions<OllamaOptions>>().Value;
            http.BaseAddress = new Uri(opts.Url.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(opts.RequestTimeoutSeconds);
        });

        services.AddScoped<IEmbeddingGenerator, OllamaEmbeddingGenerator>();

        // DeepSeek
        services.AddOptions<DeepSeekOptions>()
            .BindConfiguration(DeepSeekOptions.SectionName)
            .Validate(o => Uri.TryCreate(o.Url, UriKind.Absolute, out _), "DeepSeek:Url must be an absolute URL.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.GenerationModel), "DeepSeek:GenerationModel is required.")
            .Validate(o => o.Temperature is >= 0 and <= 2, "DeepSeek:Temperature must be between 0 and 2.")
            .Validate(o => o.RequestTimeoutSeconds is >= 5 and <= 300, "DeepSeek:RequestTimeoutSeconds must be between 5 and 300.")
            .Validate(o => o.MaxTokens > 0, "DeepSeek:MaxTokens must be positive.")
            .ValidateOnStart();

        services.AddHttpClient(ServiceKeys.DeepSeek, (sp, http) =>
        {
            var opts = sp.GetRequiredService<IOptions<DeepSeekOptions>>().Value;
            http.BaseAddress = new Uri(opts.Url.TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(opts.RequestTimeoutSeconds);
            if (!string.IsNullOrWhiteSpace(opts.ApiKey))
            {
                http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", opts.ApiKey);
            }
        });

        // Keyed answer generators
        services.AddKeyedScoped<IAnswerGenerator, OllamaAnswerGenerator>(ServiceKeys.Ollama);
        services.AddKeyedScoped<IAnswerGenerator, DeepSeekAnswerGenerator>(ServiceKeys.DeepSeek);

        // Generation provider selection
        services.AddOptions<GenerationOptions>()
            .BindConfiguration(GenerationOptions.SectionName)
            .Validate(
                o => string.Equals(o.Provider, "Ollama", StringComparison.OrdinalIgnoreCase) ||
                     string.Equals(o.Provider, "DeepSeek", StringComparison.OrdinalIgnoreCase),
                "Generation:Provider must be 'Ollama' or 'DeepSeek'.")
            .ValidateOnStart();

        services.AddScoped<IAnswerGeneratorResolver, AnswerGeneratorResolver>();

        services.AddOptions<AskOptions>()
            .BindConfiguration(AskOptions.SectionName);

        services.AddOptions<ConversationOptions>()
            .BindConfiguration(ConversationOptions.SectionName)
            .Validate(o => o.RecentMessages > 0, "ConversationMemory:RecentMessages must be positive.")
            .Validate(o => o.DistillAfterMessageCount > 0, "ConversationMemory:DistillAfterMessageCount must be positive.")
            .Validate(o => o.MaxDistilledMemoryCharacters > 0, "ConversationMemory:MaxDistilledMemoryCharacters must be positive.")
            .Validate(o => o.MaxSemanticFacts > 0, "ConversationMemory:MaxSemanticFacts must be positive.")
            .Validate(o => o.MaxEpisodes > 0, "ConversationMemory:MaxEpisodes must be positive.")
            .ValidateOnStart();

        services.AddSingleton<PromptBuilder>();
        services.AddScoped<IConversationMemoryService, ConversationMemoryService>();
        services.AddScoped<IUserMemoryService, UserMemoryService>();

        services.AddOptions<TracingOptions>()
            .BindConfiguration(TracingOptions.SectionName);
        services.AddScoped<IAssistantTraceService, AssistantTraceService>();
        // Provider-neutral Agent orchestration with an OpenAI-compatible Chat Completions adapter.
        services.AddOptions<AgentOptions>()
            .BindConfiguration(AgentOptions.SectionName)
            .ValidateOnStart();
        services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<AgentOptions>, AgentOptionsValidator>();

        services.AddOptions<OpenAiCompatibleOptions>()
            .BindConfiguration(OpenAiCompatibleOptions.SectionName)
            .Validate(o => string.IsNullOrWhiteSpace(o.BaseUrl) || Uri.TryCreate(o.BaseUrl, UriKind.Absolute, out _), "OpenAiCompatible:BaseUrl must be an absolute URL.")
            .Validate(o => o.TimeoutSeconds is >= 5 and <= 300, "OpenAiCompatible:TimeoutSeconds must be between 5 and 300.")
            .Validate(o => o.MaxTokens > 0, "OpenAiCompatible:MaxTokens must be positive.")
            .Validate(o => o.Temperature is >= 0 and <= 2, "OpenAiCompatible:Temperature must be between 0 and 2.")
            .ValidateOnStart();

        services.AddHttpClient<IAgentModel, OpenAiCompatibleAgentModel>((sp, http) =>
        {
            var opts = sp.GetRequiredService<IOptions<OpenAiCompatibleOptions>>().Value;
            if (Uri.TryCreate(opts.BaseUrl, UriKind.Absolute, out var baseUri))
                http.BaseAddress = new Uri(baseUri.ToString().TrimEnd('/') + "/");
            http.Timeout = TimeSpan.FromSeconds(opts.TimeoutSeconds);
            if (!string.IsNullOrWhiteSpace(opts.ApiKey))
                http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", opts.ApiKey);
        });

        services.AddScoped<IAgentOrchestrator, AgentOrchestrator>();

        services.AddScoped<IAskService, AskService>();

        services.AddScoped<SeedLoader>();

        services.AddHostedService<OllamaWarmupHostedService>();

        return services;
    }
}


