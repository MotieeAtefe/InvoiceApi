using InvoiceApi.Settings;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System.Threading;
using System.Threading.Tasks;

namespace InvoiceApi.Services
{
    public class RedisConnectionProvider : IRedisConnectionProvider
    {
        private readonly RedisSettings _settings;
        private  IConnectionMultiplexer _connection;
        private readonly SemaphoreSlim _semaphore = new SemaphoreSlim(1, 1);
        public RedisConnectionProvider(IOptions<RedisSettings> options)
        {
            _settings = options.Value;
        }
        public async Task<IConnectionMultiplexer> GetConnectionAsync()
        {
            if (_connection != null)
                return _connection;
            await _semaphore.WaitAsync();

            try
            {
                if (_connection == null)
                {
                    var option = ConfigurationOptions.Parse(_settings.ConnectionString);
                    option.AbortOnConnectFail = false;
                    _connection = await ConnectionMultiplexer.ConnectAsync(option);
                }
                return _connection;
            }
            finally
            {
                _semaphore.Release();
            }




        }
    }
}
