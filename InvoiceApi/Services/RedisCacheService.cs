#nullable enable
using InvoiceApi.Settings;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace InvoiceApi.Services
{
    public class RedisCacheService : ICacheService
    {
        private readonly IRedisConnectionProvider _provider;
        private readonly RedisSettings _settings;

        public RedisCacheService(IRedisConnectionProvider provider, IOptions<RedisSettings> options)
        {
            _provider = provider;
            _settings = options.Value;
        }

        private async Task<IDatabase> GetDatabaseAsync()
        {
            var connection = await _provider.GetConnectionAsync();
            return connection.GetDatabase();
        }

        public async Task<T?> GetAsync<T>(string key) where T : class
        {
            try
            {
                var db = await GetDatabaseAsync();
                var value = await db.StringGetAsync(key);

                if (!value.HasValue)
                    return null;
                return JsonSerializer.Deserialize<T>(value.ToString());

            }
            catch (RedisException)
            {
                return null;
            }
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null) where T : class
        {
            try
            {
                var db = await GetDatabaseAsync();
                var json = JsonSerializer.Serialize(value);
                var ttl = expiration ?? TimeSpan.FromMinutes(_settings.CacheExpirationMinutes);

                await db.StringSetAsync(key, json, ttl);
            }
            catch (RedisException)
            {
            }
        }

        public async Task RemoveAsync(string key)
        {
            try
            {
                var db = await GetDatabaseAsync();
                await db.KeyDeleteAsync(key);
            }
            catch (RedisException)
            {
            }
        }
    }
}