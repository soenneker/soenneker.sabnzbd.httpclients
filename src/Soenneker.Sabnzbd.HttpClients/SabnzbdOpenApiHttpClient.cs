using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.Sabnzbd.HttpClients.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.Sabnzbd.HttpClients;

/// <inheritdoc cref="ISabnzbdOpenApiHttpClient" />
public sealed class SabnzbdOpenApiHttpClient : ISabnzbdOpenApiHttpClient
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;
    private readonly bool _ownsCachedClient;

    private static readonly Uri _defaultBaseAddress = new("http://localhost:8080");

    public SabnzbdOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config) : this(httpClientCache, config, true)
    {
    }

    internal SabnzbdOpenApiHttpClient(IHttpClientCache httpClientCache, IConfiguration config, bool ownsCachedClient)
    {
        _httpClientCache = httpClientCache;
        _config = config;
        _ownsCachedClient = ownsCachedClient;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(nameof(SabnzbdOpenApiHttpClient), _config, static config =>
        {
            return new HttpClientOptions
            {
                BaseAddress = config.GetString("Sabnzbd:ClientBaseUrl") is { } url ? new Uri(url, UriKind.Absolute) : _defaultBaseAddress
            };
        }, cancellationToken);
    }

    public void Dispose()
    {
        if (_ownsCachedClient)
            _httpClientCache.RemoveSync(nameof(SabnzbdOpenApiHttpClient));
    }

    public ValueTask DisposeAsync()
    {
        return _ownsCachedClient
            ? _httpClientCache.Remove(nameof(SabnzbdOpenApiHttpClient))
            : ValueTask.CompletedTask;
    }
}
