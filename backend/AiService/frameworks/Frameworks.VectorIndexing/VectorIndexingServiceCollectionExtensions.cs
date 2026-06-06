using Frameworks.VectorIndexing.Abstractions;
using Frameworks.VectorIndexing.Embedding;
using Frameworks.VectorIndexing.Options;
using Frameworks.VectorIndexing.Qdrant;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Frameworks.VectorIndexing;

public static class VectorIndexingServiceCollectionExtensions
{
    public static IServiceCollection AddVectorIndexing(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<EmbeddingOptions>(configuration.GetSection(EmbeddingOptions.SectionName));
        services.Configure<QdrantOptions>(configuration.GetSection(QdrantOptions.SectionName));

        var embeddingOptions = configuration.GetSection(EmbeddingOptions.SectionName).Get<EmbeddingOptions>() ?? new EmbeddingOptions();
        var embeddingBaseUrl = embeddingOptions.BaseUrl.TrimEnd('/');
        if (embeddingOptions.UseOpenAiCompatibleApi || embeddingOptions.Provider.Equals("OpenAICompatible", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient<IEmbeddingProvider, OpenAiCompatibleEmbeddingProvider>(client =>
            {
                if (!string.IsNullOrWhiteSpace(embeddingBaseUrl))
                {
                    client.BaseAddress = new Uri(embeddingBaseUrl);
                }
            });
        }
        else
        {
            services.AddHttpClient<IEmbeddingProvider, OllamaEmbeddingProvider>(client =>
            {
                if (!string.IsNullOrWhiteSpace(embeddingBaseUrl))
                {
                    client.BaseAddress = new Uri(embeddingBaseUrl);
                }
            });
        }

        var qdrantOptions = configuration.GetSection(QdrantOptions.SectionName).Get<QdrantOptions>() ?? new QdrantOptions();
        services.AddHttpClient<IVectorStoreClient, QdrantVectorStoreClient>(client =>
        {
            if (!string.IsNullOrWhiteSpace(qdrantOptions.BaseUrl))
            {
                client.BaseAddress = new Uri(qdrantOptions.BaseUrl.TrimEnd('/'));
            }

            if (!string.IsNullOrWhiteSpace(qdrantOptions.ApiKey))
            {
                client.DefaultRequestHeaders.Add("api-key", qdrantOptions.ApiKey);
            }
        });

        return services;
    }
}