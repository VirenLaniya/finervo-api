using Finervo.Application.Common.Interfaces;
using Microsoft.Extensions.Caching.Hybrid;
using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.Infrastructure.Caching
{
    internal sealed class CacheService(HybridCache cache) : ICacheService
    {
        private static readonly TimeSpan DefaultExpiration = TimeSpan.FromMinutes(5);

        public async Task<T> GetOrCreateAsync<T>(string key, Func<CancellationToken, ValueTask<T>> factory, TimeSpan? expiration = null, CancellationToken ct = default)
        {
            var options = new HybridCacheEntryOptions
            {
                Expiration = expiration ?? DefaultExpiration,   // L2 - Redis
                LocalCacheExpiration = TimeSpan.FromMinutes(1)  // L1 - Memory
            };

            return await cache.GetOrCreateAsync(key, factory, options, cancellationToken: ct);
        }

        public async Task RemoveAsync(string key, CancellationToken ct = default) =>
            await cache.RemoveAsync(key, ct);
    }
}
