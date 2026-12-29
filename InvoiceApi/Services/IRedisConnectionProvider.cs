using StackExchange.Redis;
using System.Threading.Tasks;

namespace InvoiceApi.Services
{
    public interface IRedisConnectionProvider
    {
        Task<IConnectionMultiplexer> GetConnectionAsync();
    }
}
