#nullable enable
using InvoiceApi.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace InvoiceApi.Tests.Fakes
{
    public class FakeCacheService : ICacheService
    {
        private readonly Dictionary<string, object> _store = new Dictionary<string, object>();

        public Task<T?> GetAsync<T>(string key) where T : class
        {
            if (_store.TryGetValue(key, out var value) && value is T typedValue)
                return Task.FromResult<T?>(typedValue);

            return Task.FromResult<T?>(null);
        }

        public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null) where T : class
        {
            _store[key] = value;
            return Task.CompletedTask;
        }

        public Task RemoveAsync(string key)
        {
            _store.Remove(key);
            return Task.CompletedTask;
        }
    }
}
