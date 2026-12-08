using System;
using System.Collections.Generic;
using System.Text;

namespace Finervo.Application.Common.Interfaces
{
    public interface ICacheService
    {
        /// <summary>
        /// Returns the cached value, or runs the factory, caches the result and returns it.
        /// </summary>
        Task<T> GetOrCreateAsync<T>(
                string key,
                Func<CancellationToken, ValueTask<T>> factory,
                TimeSpan? expiration = null,
                CancellationToken ct = default
            );

        Task RemoveAsync(string key, CancellationToken ct = default);
    }
}
