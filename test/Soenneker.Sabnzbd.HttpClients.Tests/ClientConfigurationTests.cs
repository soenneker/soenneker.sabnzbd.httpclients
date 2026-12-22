using Microsoft.Extensions.DependencyInjection;
using Soenneker.Sabnzbd.HttpClients.Registrars;
using Soenneker.Sabnzbd.HttpClients.Abstract;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Utils.HttpClientCache;

namespace Soenneker.Sabnzbd.HttpClients.Tests;

public sealed class ClientConfigurationTests
{
    [Test]
    public async Task DisposingAScopePreservesTheSharedClient(CancellationToken cancellationToken)
    {
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection().Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(config);
        services.AddSabnzbdOpenApiHttpClientAsScoped();
        await using var provider = services.BuildServiceProvider();
        await using var remaining = provider.CreateAsyncScope();
        var owner = remaining.ServiceProvider.GetRequiredService<ISabnzbdOpenApiHttpClient>();
        var client = await owner.Get(cancellationToken);
        using (var scope = provider.CreateScope())
        {
            var other = scope.ServiceProvider.GetRequiredService<ISabnzbdOpenApiHttpClient>();
            if (!ReferenceEquals(client, await other.Get(cancellationToken)))
                throw new InvalidOperationException("Expected a shared client across scopes.");
        }

        if (!ReferenceEquals(client, await owner.Get(cancellationToken)))
            throw new InvalidOperationException("Scope disposal evicted the shared client.");
        client.CancelPendingRequests();
    }

    [Test]
    public async Task CachedClientAndNewProviderUseIndependentSettings(CancellationToken cancellationToken)
    {
        using var cache = new HttpClientCache();
        IConfiguration config = new ConfigurationBuilder().AddInMemoryCollection().Build();

        await using var first = new SabnzbdOpenApiHttpClient(cache, config);
        var original = await first.Get(cancellationToken);
        if (original.BaseAddress != new Uri("http://localhost:8080"))
            throw new InvalidOperationException("Unexpected initial endpoint.");

        config["Sabnzbd:ClientBaseUrl"] = "https://override.invalid/api/";
        if (!ReferenceEquals(original, await first.Get(cancellationToken)))
            throw new InvalidOperationException("The cached client changed.");

        using var secondCache = new HttpClientCache();
        await using var second = new SabnzbdOpenApiHttpClient(secondCache, config);
        var client = await second.Get(cancellationToken);
        if (ReferenceEquals(original, client) || client.BaseAddress != new Uri("https://override.invalid/api/"))
            throw new InvalidOperationException("New provider did not use the configured endpoint.");
    }
}
