using System.Text.Json;
using MicroservicoPedidos.Domain.Entities;
using MicroservicoPedidos.Domain.Interfaces;
using Microsoft.Extensions.Caching.Distributed;

namespace Pedidos.Infrastructure.Caching;

public class PedidoRedisCache(IDistributedCache cache) : IPedidoCache
{
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(10);
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    private static string CacheKey(Guid id) => $"pedidos:{id}";

    public async Task<Pedido?> ObterAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var json = await cache.GetStringAsync(CacheKey(id), cancellationToken);
        return json is null ? null : JsonSerializer.Deserialize<Pedido>(json, JsonOptions);
    }

    public Task DefinirAsync(Pedido pedido, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(pedido, JsonOptions);
        return cache.SetStringAsync(CacheKey(pedido.Id), json, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = DefaultTtl
        }, cancellationToken);
    }

    public Task RemoverAsync(Guid id, CancellationToken cancellationToken = default) =>
        cache.RemoveAsync(CacheKey(id), cancellationToken);
}
